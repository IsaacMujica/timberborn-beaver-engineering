using System;
using System.Collections.Generic;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockingSystem;
using Timberborn.BlockSystem;
using Timberborn.EntitySystem;
using Timberborn.GoodConsumingBuildingSystem;
using Timberborn.Goods;
using Timberborn.InventorySystem;
using Timberborn.Localization;
using Timberborn.MechanicalSystem;
using Timberborn.Persistence;
using Timberborn.StatusSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.WorldPersistence;

namespace BeaverEngineering
{
    /// <summary>What a fuel generator can give besides its fuel, from 0 to 1. The badwater engines have one.</summary>
    public interface IGeneratorStrength
    {
        float Strength { get; }

        /// <summary>Told each tick what share of its full power the generator gives.</summary>
        void Use(float share);
    }

    /// <summary>
    /// A fuel generator that runs at 0, 25, 50, 75 or 100%, as much as the grid needs. The game's own generator is only on or off.
    /// Fuel is burned by the game's part, which this one lets work for the same share of the time.
    /// </summary>
    public sealed class LoadFollower : TickableComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener, IPersistentEntity, IMachine
    {
        private const float MostExtraGas = .25f;
        private static readonly ComponentKey GeneratorKey = new ComponentKey("BeaverEngineering.Generator");
        private static readonly PropertyKey<int> OrderKey = new PropertyKey<int>("Order");
        private readonly GeneratorLoads _loads;
        private readonly GeneratorParts _attached;
        private readonly IDayNightCycle _time;
        private readonly ILoc _loc;
        private readonly Dictionary<string, float> _saved = new Dictionary<string, float>();
        private readonly List<string> _savedGoods = new List<string>();
        private BlockableObject _blockable;
        private GoodConsumingBuilding _fuel;
        private GoodConsumingToggle _toggle;
        private BeaverEngineeringLoadFollowerSpec _spec;
        private MechanicalNodeSpec _nodeSpec;
        private IGeneratorStrength _strength;
        private StatusToggle _noOperator;
        private List<GasDome> _domes;
        private bool _hasOperator = true;
        private float _burned;

        public LoadFollower(GeneratorLoads loads, GeneratorParts attached, IDayNightCycle time, ILoc loc)
        {
            _loads = loads;
            _attached = attached;
            _time = time;
            _loc = loc;
        }

        public MechanicalNode Node { get; private set; }

        /// <summary>The plant it stands in, or null before the first look at the floors.</summary>
        public Plant Plant { get; private set; }

        public int NominalPower => _nodeSpec.PowerOutput;

        /// <summary>What it can give now: less in thin badwater, more with a repair shop or a firebox.</summary>
        public int FullPower => (int)(_nodeSpec.PowerOutput * Strength * Bonus) + ExtraPower;

        /// <summary>From 0 to 1, in quarters.</summary>
        public float Share { get; private set; }

        public float Pace => Share;

        public bool Boils => _spec.Boils;

        public bool Ferments => _spec.Ferments;

        public int PartPlaces => _spec.PartPlaces;

        /// <summary>Finished parts with their back against this generator.</summary>
        internal List<GeneratorPart> Parts { get; } = new List<GeneratorPart>();

        /// <summary>Horsepower from parts that burn their own fuel. A repair shop doesn't raise it.</summary>
        public int ExtraPower
        {
            get
            {
                var extra = 0;
                foreach (var part in Parts)
                {
                    if (part.Spec.ExtraPower > 0 && part.Works) extra += part.Spec.ExtraPower;
                }

                return extra;
            }
        }

        /// <summary>Share of its own fuel that parts save. Each covers some of its power.</summary>
        public float FuelSaved
        {
            get
            {
                var saved = 0f;
                var most = 0f;
                foreach (var part in Parts)
                {
                    if (part.Spec.FuelSaved <= 0 || !part.Works) continue;
                    saved += part.Spec.FuelSaved * part.Spec.CoversPower / NominalPower;
                    most = part.Spec.FuelSaved;
                }

                return Math.Min(saved, most);
            }
        }

        /// <summary>Horsepower of this generator that runs without an operator.</summary>
        public int WithoutOperator
        {
            get
            {
                var covered = 0;
                var most = 0;
                foreach (var part in Parts)
                {
                    if (part.Spec.Kind != GeneratorParts.Operator || !part.Works) continue;
                    covered += part.Spec.CoversPower;
                    most = GeneratorParts.MostWithoutOperator(this, part.Spec);
                }

                return Math.Min(covered, most);
            }
        }

        public bool GuardsHealth
        {
            get
            {
                foreach (var part in Parts)
                {
                    if (part.Spec.Kind == GeneratorParts.Health && part.Works) return true;
                }

                return false;
            }
        }

        /// <summary>The badwater engines have a worker of their own.</summary>
        public bool NeedsOperator => !IsBadwaterEngine;

        public bool IsBadwaterEngine => _strength != null;

        public bool HasOperator => _hasOperator;

        public bool IsActive => _blockable.IsUnblocked;

        public bool HasFuel => _fuel.CanUse;

        /// <summary>Place in the queue for operators. 0 until the plant map gives one.</summary>
        public int Order { get; internal set; }

        public bool CanRun => IsActive && _hasOperator && Strength > 0 && (_fuel.CanUse || Gas > 0);

        public GoodConsumingBuilding Fuel => _fuel;

        public double Gas
        {
            get
            {
                var gas = 0d;
                if (_domes != null)
                {
                    foreach (var dome in _domes) gas += dome.Gas;
                }

                return gas;
            }
        }

        public int GasCapacity
        {
            get
            {
                var most = 0;
                if (_domes != null)
                {
                    foreach (var dome in _domes) most += dome.Capacity;
                }

                return most;
            }
        }

        private float Strength => _strength?.Strength ?? 1;

        private float Bonus => 1 + (Plant?.ExtraPower ?? 0);

        public void Awake()
        {
            _spec = GetComponent<BeaverEngineeringLoadFollowerSpec>();
            _blockable = GetComponent<BlockableObject>();
            _fuel = GetComponent<GoodConsumingBuilding>();
            Node = GetComponent<MechanicalNode>();
            _nodeSpec = GetComponent<MechanicalNodeSpec>();
            _strength = GetComponent<IGeneratorStrength>();
            _toggle = _fuel.GetGoodConsumingToggle();
            _toggle.PauseConsumption();
            _noOperator = StatusToggle.CreateNormalStatusWithAlertAndFloatingIcon("NoUnemployed",
                _loc.T("BeaverEngineering.Status.NoOperator"), _loc.T("BeaverEngineering.Status.NoOperator.Short"), .5f);
            DisableComponent();
        }

        public void InitializeEntity() => GetComponent<StatusSubject>().RegisterStatus(_noOperator);

        public void Save(IEntitySaver entitySaver)
        {
            if (Order > 0) entitySaver.GetComponent(GeneratorKey).Set(OrderKey, Order);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (entityLoader.TryGetComponent(GeneratorKey, out var loader)) Order = loader.Get(OrderKey);
        }

        public void OnEnterFinishedState()
        {
            EnableComponent();
            Node.SetOutputMultiplier(0);
            _loads.Add(this);
            _attached.Add(this);
            if (_spec.Boils) _fuel.Inventory.InventoryStockChanged += OnStockChanged;
        }

        public void OnExitFinishedState()
        {
            _loads.Remove(this);
            _attached.Remove(this);
            Parts.Clear();
            if (_spec.Boils) _fuel.Inventory.InventoryStockChanged -= OnStockChanged;
            Share = 0;
            _toggle.PauseConsumption();
            _noOperator.Deactivate();
            DisableComponent();
        }

        internal void SetPlant(Plant plant, bool hasOperator, List<GasDome> domes)
        {
            Plant = plant;
            _hasOperator = hasOperator;
            _domes = domes;
            _noOperator.Toggle(Enabled && plant != null && !hasOperator);
        }

        public override void Tick()
        {
            Share = CanRun && Node.Graph != null ? _loads.ShareFor(Node.Graph) : 0;
            Node.SetOutputMultiplier(Share * (Strength * Bonus + (float)ExtraPower / _nodeSpec.PowerOutput));
            _strength?.Use(Share);
            var burn = Share * Strength;
            if (_domes != null && IsActive && _hasOperator) burn = UseDomes(burn);
            // Last, so that a dome is not filled with what was saved.
            burn *= 1 - FuelSaved;
            _burned += burn;
            if (burn > 0 && _burned >= 1)
            {
                _burned -= 1;
                _toggle.ResumeConsumption();
            }
            else
            {
                _toggle.PauseConsumption();
            }

            GiveBack();
        }

        /// <summary>With food in stock some extra gas goes up into the domes. Without food the domes feed the generator.</summary>
        private float UseDomes(float burn)
        {
            var full = _nodeSpec.PowerOutput * _time.FixedDeltaTimeInHours;
            if (!_fuel.CanUse)
            {
                var needed = (double)burn * full;
                foreach (var dome in _domes)
                {
                    var part = Math.Min(needed, dome.Gas);
                    dome.Change(-part);
                    needed -= part;
                }

                return 0;
            }

            var extra = Math.Min(1 - burn, MostExtraGas);
            if (extra <= 0) return burn;
            foreach (var dome in _domes)
            {
                if (dome.Room <= 0) continue;
                dome.Change((double)extra * full);
                return burn + extra;
            }

            return burn;
        }

        /// <summary>The game burns each good at a fixed pace. A boiler or a cooling tower saves a share of it, which is put back whole.</summary>
        private void OnStockChanged(object sender, InventoryStockChangedEventArgs e)
        {
            if (Plant == null || e.StockChangeType != StockChangeType.Consumed || e.GoodAmount.Amount >= 0) return;
            var good = e.GoodAmount.GoodId;
            var share = good == "Log" ? Plant.LogsSaved : good == "Water" ? Plant.WaterSaved : 0;
            if (share <= 0) return;
            if (!_saved.TryGetValue(good, out var before)) _savedGoods.Add(good);
            _saved[good] = before - e.GoodAmount.Amount * share;
        }

        private void GiveBack()
        {
            foreach (var good in _savedGoods)
            {
                if (_saved[good] < 1 || _fuel.Inventory.UnreservedCapacity(good) < 1) continue;
                _saved[good] -= 1;
                _fuel.Inventory.GiveExisting(new GoodAmount(good, 1));
            }
        }
    }

    /// <summary>Splits what a grid still needs evenly over its load-following generators.</summary>
    public sealed class GeneratorLoads
    {
        private const int Steps = 4;
        private readonly List<LoadFollower> _generators = new List<LoadFollower>();

        internal void Add(LoadFollower generator) => _generators.Add(generator);

        internal void Remove(LoadFollower generator) => _generators.Remove(generator);

        internal float ShareFor(MechanicalGraph graph)
        {
            // Empty batteries take all there is, as with the game's own generators.
            if (graph.BatteryCharge < graph.BatteryCapacity) return 1;
            if (graph.PowerDemand <= 0) return 0;
            Count(graph, out var made, out var possible);
            return Share(graph.PowerDemand - (graph.PowerSupply - made), possible);
        }

        /// <summary>Power that the grid's fuel generators could still add.</summary>
        internal int Spare(MechanicalGraph graph)
        {
            Count(graph, out var made, out var possible);
            return Math.Max(0, possible - made);
        }

        private void Count(MechanicalGraph graph, out int made, out int possible)
        {
            made = possible = 0;
            foreach (var generator in _generators)
            {
                if (generator.Node.Graph != graph) continue;
                made += generator.Node.Actuals.PowerOutput;
                if (generator.CanRun) possible += generator.FullPower;
            }
        }

        /// <summary>The smallest quarter that covers the need.</summary>
        public static float Share(int needed, int possible)
        {
            if (needed <= 0 || possible <= 0) return 0;
            return Math.Min(Steps, (int)Math.Ceiling((double)needed * Steps / possible)) / (float)Steps;
        }
    }
}
