using System;
using System.Collections.Generic;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockingSystem;
using Timberborn.BlockSystem;
using Timberborn.GoodConsumingBuildingSystem;
using Timberborn.SingletonSystem;
using Timberborn.TickSystem;
using Timberborn.WorkSystem;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>Everything on machine floors that touch each other, or that corridors join.</summary>
    public sealed class Plant
    {
        internal readonly List<LoadFollower> Generators = new List<LoadFollower>();
        internal readonly List<PlantPart> Parts = new List<PlantPart>();

        public int Operators { get; internal set; }

        public bool HasControlHall { get; internal set; }

        /// <summary>Horsepower that the operators can keep running.</summary>
        public int Operated { get; internal set; }

        /// <summary>Horsepower of the generators that have an operator.</summary>
        public int Running { get; internal set; }

        /// <summary>Horsepower that a drip minder or a steam governor keeps running without one.</summary>
        public int WithoutOperator { get; internal set; }

        /// <summary>Horsepower of the generators that wait for one.</summary>
        public int Waiting { get; internal set; }

        public float LogsSaved { get; internal set; }

        public float WaterSaved { get; internal set; }

        /// <summary>The best repair shop counts, not their sum.</summary>
        public float ExtraPower
        {
            get
            {
                var most = 0f;
                foreach (var part in Parts)
                {
                    if (part.Spec.ExtraPower > most && part.IsStaffed && part.HasGoods) most = part.Spec.ExtraPower;
                }

                return most;
            }
        }
    }

    /// <summary>One building of a plant. It tells the map when something about it changes.</summary>
    public sealed class PlantPart : BaseComponent, IAwakableComponent, IFinishedStateListener
    {
        private readonly PlantMap _map;
        private Workplace _workplace;
        private BlockableObject _blockable;
        private GoodConsumingBuilding _goods;

        public PlantPart(PlantMap map) => _map = map;

        public BeaverEngineeringPlantPartSpec Spec { get; private set; }

        public BlockObject BlockObject { get; private set; }

        public LoadFollower Generator { get; private set; }

        /// <summary>Only of pieces that join others.</summary>
        internal HashSet<Vector3Int> Tiles { get; } = new HashSet<Vector3Int>();

        public GasDome Dome { get; private set; }

        /// <summary>Null while it stands on no machine floor.</summary>
        public Plant Plant { get; internal set; }

        public bool IsActive => _blockable.IsUnblocked;

        public int Workers => _workplace && IsActive ? _workplace.NumberOfAssignedWorkers : 0;

        public bool IsStaffed => Workers > 0;

        public bool HasGoods => !_goods || _goods.CanUse;

        public void Awake()
        {
            Spec = GetComponent<BeaverEngineeringPlantPartSpec>();
            BlockObject = GetComponent<BlockObject>();
            Generator = GetComponent<LoadFollower>();
            Dome = GetComponent<GasDome>();
            _workplace = GetComponent<Workplace>();
            _blockable = GetComponent<BlockableObject>();
            _goods = GetComponent<GoodConsumingBuilding>();
        }

        public void OnEnterFinishedState()
        {
            _blockable.ObjectBlocked += OnChanged;
            _blockable.ObjectUnblocked += OnChanged;
            if (_workplace)
            {
                _workplace.WorkerAssigned += OnWorkersChanged;
                _workplace.WorkerUnassigned += OnWorkersChanged;
            }

            _map.Add(this);
        }

        public void OnExitFinishedState()
        {
            _blockable.ObjectBlocked -= OnChanged;
            _blockable.ObjectUnblocked -= OnChanged;
            if (_workplace)
            {
                _workplace.WorkerAssigned -= OnWorkersChanged;
                _workplace.WorkerUnassigned -= OnWorkersChanged;
            }

            _map.Remove(this);
            Plant = null;
        }

        private void OnChanged(object sender, EventArgs e) => _map.Changed();

        private void OnWorkersChanged(object sender, WorkerChangedEventArgs e) => _map.Changed();
    }

    /// <summary>
    /// Finds out which pieces form one plant and which generators have an operator. It only works after something was built,
    /// removed, paused or staffed, at most once a tick.
    /// </summary>
    public sealed class PlantMap : ILoadableSingleton, IUnloadableSingleton, ITickableSingleton
    {
        private static readonly Vector3Int[] Sides = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0) };
        private readonly IBlockService _blocks;
        private readonly List<PlantPart> _parts = new List<PlantPart>();
        private readonly Dictionary<Vector3Int, List<PlantPart>> _ground = new Dictionary<Vector3Int, List<PlantPart>>();
        private readonly Queue<PlantPart> _open = new Queue<PlantPart>();
        private bool _changed = true;

        public PlantMap(IBlockService blocks) => _blocks = blocks;

        /// <summary>After each new look at the plants.</summary>
        public event Action Updated;

        public void Load() => EngineeringSettings.Changed += Changed;

        public void Unload() => EngineeringSettings.Changed -= Changed;

        internal void Changed() => _changed = true;

        internal void Add(PlantPart part)
        {
            _parts.Add(part);
            Changed();
        }

        internal void Remove(PlantPart part)
        {
            _parts.Remove(part);
            if (part.Generator) part.Generator.SetPlant(null, false, null);
            Changed();
        }

        public void Tick()
        {
            if (!_changed) return;
            _changed = false;
            JoinFloors();
            foreach (var part in _parts)
            {
                if (!part.Spec.Joins && !part.Dome) part.Plant = PlantUnder(part);
                part.Plant?.Parts.Add(part);
            }

            GiveOrder();
            foreach (var plant in Plants()) Staff(plant);
            Updated?.Invoke();
        }

        private void JoinFloors()
        {
            _ground.Clear();
            foreach (var part in _parts)
            {
                part.Plant = null;
                if (!part.Spec.Joins) continue;
                part.Tiles.Clear();
                AddTiles(part);
                foreach (var tile in part.Tiles)
                {
                    if (!_ground.TryGetValue(tile, out var here)) _ground[tile] = here = new List<PlantPart>(1);
                    here.Add(part);
                }
            }

            foreach (var first in _parts)
            {
                if (!first.Spec.Joins || first.Plant != null) continue;
                var plant = new Plant();
                Take(first, plant);
                while (_open.Count > 0)
                {
                    foreach (var tile in _open.Dequeue().Tiles)
                    {
                        TakeAll(tile, plant);
                        foreach (var side in Sides) TakeAll(tile + side, plant);
                    }
                }
            }
        }

        /// <summary>Where a piece touches its neighbours. A bridge counts as standing where the buildings under its ends stand.</summary>
        private void AddTiles(PlantPart part)
        {
            foreach (var tile in part.BlockObject.PositionedBlocks.GetFoundationCoordinates())
            {
                if (!part.Spec.OnRoofs)
                {
                    part.Tiles.Add(tile);
                    continue;
                }

                foreach (var below in _blocks.GetObjectsWithComponentAt<PlantPart>(tile - new Vector3Int(0, 0, 1)))
                {
                    if (below.Spec.OnRoofs || !below.BlockObject.IsFinished) continue;
                    part.Tiles.UnionWith(below.BlockObject.PositionedBlocks.GetFoundationCoordinates());
                }
            }
        }

        private void TakeAll(Vector3Int tile, Plant plant)
        {
            if (!_ground.TryGetValue(tile, out var here)) return;
            foreach (var part in here)
            {
                if (part.Plant == null) Take(part, plant);
            }
        }

        private void Take(PlantPart part, Plant plant)
        {
            part.Plant = plant;
            _open.Enqueue(part);
        }

        private Plant PlantUnder(PlantPart part)
        {
            foreach (var tile in part.BlockObject.PositionedBlocks.GetFoundationCoordinates())
            {
                if (_ground.TryGetValue(tile, out var here)) return here[0].Plant;
            }

            return null;
        }

        internal IEnumerable<Plant> Plants()
        {
            var seen = new HashSet<Plant>();
            foreach (var part in _parts)
            {
                if (part.Plant != null && seen.Add(part.Plant)) yield return part.Plant;
            }
        }

        /// <summary>Older generators get their operators first; the number is saved with the generator.</summary>
        private void GiveOrder()
        {
            var last = 0;
            foreach (var part in _parts)
            {
                if (part.Generator) last = Math.Max(last, part.Generator.Order);
            }

            foreach (var part in _parts)
            {
                if (part.Generator && part.Generator.Order == 0) part.Generator.Order = ++last;
            }
        }

        private void Staff(Plant plant)
        {
            var extra = 0;
            foreach (var part in plant.Parts)
            {
                if (part.Generator) plant.Generators.Add(part.Generator);
                if (!part.IsActive) continue;
                plant.LogsSaved = Math.Max(plant.LogsSaved, part.Spec.LogsSaved);
                plant.WaterSaved = Math.Max(plant.WaterSaved, part.Spec.WaterSaved);
                if (part.Spec.PowerPerOperator == 0) continue;
                if (!part.Spec.NeedsControlHall) plant.HasControlHall = true;
                plant.Operators += part.Workers;
                extra += part.Workers * part.Spec.PowerPerOperator;
            }

            plant.Operated = plant.HasControlHall ? extra : 0;
            plant.Generators.Sort((a, b) => a.Order.CompareTo(b.Order));
            var left = EngineeringSettings.NeedOperators ? plant.Operated : int.MaxValue;
            foreach (var generator in plant.Generators)
            {
                var staffed = true;
                if (generator.NeedsOperator && generator.IsActive)
                {
                    // One too big for what is left waits, and a smaller, newer one may still run.
                    var alone = generator.WithoutOperator;
                    var needed = generator.NominalPower - alone;
                    staffed = needed <= left;
                    if (staffed)
                    {
                        left -= needed;
                        plant.WithoutOperator += alone;
                        plant.Running += generator.NominalPower;
                    }
                    else
                    {
                        plant.Waiting += generator.NominalPower;
                    }
                }

                generator.SetPlant(plant, staffed, DomesOn(generator));
            }
        }

        private List<GasDome> DomesOn(LoadFollower generator)
        {
            List<GasDome> domes = null;
            if (!generator.Ferments) return null;
            var blocks = generator.GetComponent<BlockObject>().PositionedBlocks;
            foreach (var part in _parts)
            {
                if (!part.Dome) continue;
                foreach (var tile in part.BlockObject.PositionedBlocks.GetFoundationCoordinates())
                {
                    if (!blocks.TryGetBlock(tile - new Vector3Int(0, 0, 1), out _)) break;
                    (domes ??= new List<GasDome>()).Add(part.Dome);
                    break;
                }
            }

            return domes;
        }
    }
}
