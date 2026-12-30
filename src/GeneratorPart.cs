using System.Collections.Generic;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockingSystem;
using Timberborn.BlockSystem;
using Timberborn.EntityPanelSystem;
using Timberborn.EntitySystem;
using Timberborn.GoodConsumingBuildingSystem;
using Timberborn.Localization;
using Timberborn.StatusSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.Workshops;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>
    /// A building with its back against one generator that improves only that one. It rests, and says so, when the generator is gone.
    /// What it uses up is burned by the game's own part, for the share of the time that it is needed.
    /// </summary>
    public sealed class GeneratorPart : TickableComponent, IAwakableComponent, IInitializableEntity, IUnfinishedStateListener, IFinishedStateListener, IMachine
    {
        private readonly GeneratorParts _parts;
        private readonly ILoc _loc;
        private BlockableObject _blockable;
        private GoodConsumingBuilding _goods;
        private GoodConsumingToggle _toggle;
        private StatusToggle _alone;
        private float _used;
        private bool _worked;

        public GeneratorPart(GeneratorParts parts, ILoc loc)
        {
            _parts = parts;
            _loc = loc;
        }

        public BeaverEngineeringGeneratorPartSpec Spec { get; private set; }

        public BlockObject BlockObject { get; private set; }

        /// <summary>The generator behind it, or null.</summary>
        public LoadFollower Generator { get; private set; }

        public bool HasGoods => !_goods || _goods.CanUse;

        /// <summary>It is attached, not paused, and has what it uses up. It helps now, if the generator runs.</summary>
        public bool Works => Generator && _blockable.IsUnblocked && HasGoods;

        public float Pace => Works ? Generator.Share : 0;

        public void Awake()
        {
            Spec = GetComponent<BeaverEngineeringGeneratorPartSpec>();
            BlockObject = GetComponent<BlockObject>();
            _blockable = GetComponent<BlockableObject>();
            _goods = GetComponent<GoodConsumingBuilding>();
            if (_goods)
            {
                _toggle = _goods.GetGoodConsumingToggle();
                _toggle.PauseConsumption();
            }

            var text = _loc.T("BeaverEngineering.Part.Needs." + Spec.Kind);
            _alone = StatusToggle.CreateNormalStatusWithAlertAndFloatingIcon("NothingToDo", text, text);
            DisableComponent();
        }

        public void InitializeEntity() => GetComponent<StatusSubject>().RegisterStatus(_alone);

        public void OnEnterUnfinishedState() => _parts.Add(this);

        public void OnExitUnfinishedState() => _parts.Remove(this);

        public void OnEnterFinishedState()
        {
            _parts.Add(this);
            EnableComponent();
        }

        public void OnExitFinishedState()
        {
            _parts.Remove(this);
            SetGenerator(null);
            _alone.Deactivate();
            _blockable.Unblock(this);
            _toggle?.PauseConsumption();
            DisableComponent();
        }

        internal void SetGenerator(LoadFollower generator)
        {
            Generator = generator;
            if (generator) _blockable.Unblock(this);
            else _blockable.Block(this);
            _alone.Toggle(!generator);
        }

        public override void Tick()
        {
            var works = Works;
            if (works != _worked)
            {
                _worked = works;
                // The plant counts again which generators need an operator.
                if (Spec.Kind == GeneratorParts.Operator) _parts.OperatorsChanged();
            }

            if (_toggle != null) UseGoods();
        }

        private void UseGoods()
        {
            if (Spec.Kind != GeneratorParts.Operator || EngineeringSettings.NeedOperators) _used += Pace;
            if (_used >= 1)
            {
                _used -= 1;
                _toggle.ResumeConsumption();
            }
            else
            {
                _toggle.PauseConsumption();
            }
        }
    }

    /// <summary>A workshop without power that uses the heat of the generator behind it. It stays warm for a while, so that a grid whose need goes up and down
    /// doesn't send its beaver in and out.</summary>
    public sealed class HeatRoom : TickableComponent, IAwakableComponent, IFinishedStateListener, IManufactoryLimiter
    {
        private const float StaysWarmHours = .5f;
        private readonly IDayNightCycle _time;
        private GeneratorPart _part;
        private BeaverEngineeringHeatRoomSpec _spec;
        private float _warmHours;

        public HeatRoom(IDayNightCycle time) => _time = time;

        public bool IsWarm => _warmHours > 0;

        public void Awake()
        {
            _part = GetComponent<GeneratorPart>();
            _spec = GetComponent<BeaverEngineeringHeatRoomSpec>();
            DisableComponent();
        }

        public void OnEnterFinishedState() => EnableComponent();

        public void OnExitFinishedState() => DisableComponent();

        public override void Tick()
        {
            if (_part.Generator && _part.Generator.Share >= _spec.LeastShare) _warmHours = StaysWarmHours;
            else if (_warmHours > 0) _warmHours -= _time.FixedDeltaTimeInHours;
        }

        public float ProductionEfficiency() => IsWarm ? 1 : 0;

        public float MaxProductionProgressChange(float expectedProductionProgressChange) => 1;
    }

    /// <summary>Which part stands at which generator, and whether there is room for one more.</summary>
    public sealed class GeneratorParts : ITickableSingleton
    {
        internal const string Power = "Power", Fuel = "Fuel", Operator = "Operator", Heat = "Heat", Health = "Health";
        private readonly IBlockService _blocks;
        private readonly PlantMap _plants;
        private readonly List<GeneratorPart> _standing = new List<GeneratorPart>();
        private readonly List<LoadFollower> _generators = new List<LoadFollower>();
        private bool _changed;

        public GeneratorParts(IBlockService blocks, PlantMap plants)
        {
            _blocks = blocks;
            _plants = plants;
        }

        internal void Add(GeneratorPart part)
        {
            _standing.Add(part);
            _changed = true;
        }

        internal void Remove(GeneratorPart part)
        {
            _standing.Remove(part);
            _changed = true;
        }

        internal void Add(LoadFollower generator)
        {
            _generators.Add(generator);
            _changed = true;
        }

        internal void Remove(LoadFollower generator)
        {
            _generators.Remove(generator);
            _changed = true;
        }

        internal void OperatorsChanged() => _plants.Changed();

        public void Tick()
        {
            if (!_changed) return;
            _changed = false;
            foreach (var generator in _generators) generator.Parts.Clear();
            foreach (var part in _standing)
            {
                if (!part.BlockObject.IsFinished) continue;
                var generator = Behind(part.BlockObject, true);
                if (generator && !_generators.Contains(generator)) generator = null;
                if (generator && !Fits(part.Spec, generator)) generator = null;
                part.SetGenerator(generator);
                if (generator) generator.Parts.Add(part);
            }

            _plants.Changed();
        }

        /// <summary>The generator that touches the whole back of a building, or null.</summary>
        internal LoadFollower Behind(BlockObject building, bool finishedOnly)
        {
            LoadFollower found = null;
            var size = building.GetComponent<BlockObjectSpec>().Size;
            for (var x = 0; x < size.x; x++)
            {
                LoadFollower here = null;
                foreach (var generator in _blocks.GetObjectsWithComponentAt<LoadFollower>(building.TransformCoordinates(new Vector3Int(x, size.y, 0))))
                {
                    if (!finishedOnly || generator.GetComponent<BlockObject>().IsFinished) here = generator;
                }

                if (!here || (found && found != here)) return null;
                found = here;
            }

            return found;
        }

        /// <summary>Badwater engines have a worker of their own and burn little, so only the health part helps them. A boiler house already saves logs.</summary>
        internal static bool Fits(BeaverEngineeringGeneratorPartSpec part, LoadFollower generator) =>
            part.Kind == Health ? generator.IsBadwaterEngine : !generator.IsBadwaterEngine && (part.Kind != Fuel || !generator.Boils);

        /// <summary>Why a part can't be placed here, as the end of a text's name, or null.</summary>
        internal string Refusal(BlockObject building, BeaverEngineeringGeneratorPartSpec spec)
        {
            var generator = Behind(building, false);
            if (!generator || !Fits(spec, generator)) return "Needs." + spec.Kind;
            var block = generator.GetComponent<BlockObject>();
            // The game's DoorstepCoordinates are the tile behind the door, inside the building.
            if (block.HasEntrance && Covers(building, block.PositionedEntrance.Coordinates)) return "Door";
            int places = 0, same = 0;
            foreach (var part in _standing)
            {
                if (part.BlockObject == building || Behind(part.BlockObject, false) != generator) continue;
                places++;
                if (part.Spec.Kind == spec.Kind) same++;
            }

            if (same >= Most(spec, generator)) return "Enough";
            return places >= generator.PartPlaces ? "Full" : null;
        }

        private static bool Covers(BlockObject building, Vector3Int tile)
        {
            foreach (var own in building.PositionedBlocks.GetAllCoordinates())
            {
                if (own == tile) return true;
            }

            return false;
        }

        /// <summary>How many of one kind still add something.</summary>
        private static int Most(BeaverEngineeringGeneratorPartSpec spec, LoadFollower generator)
        {
            switch (spec.Kind)
            {
                case Fuel:
                    return Mathf.CeilToInt((float)generator.NominalPower / spec.CoversPower);
                case Operator:
                    return Mathf.CeilToInt((float)MostWithoutOperator(generator, spec) / spec.CoversPower);
                case Power:
                    return int.MaxValue;
                default:
                    return 1;
            }
        }

        /// <summary>A small generator can run without anybody, a larger one up to its half.</summary>
        internal static int MostWithoutOperator(LoadFollower generator, BeaverEngineeringGeneratorPartSpec spec) =>
            generator.NominalPower <= spec.CoversPower ? generator.NominalPower : generator.NominalPower / 2;
    }

    public sealed class GeneratorPartValidator : IBlockObjectValidator
    {
        private readonly GeneratorParts _parts;
        private readonly ILoc _loc;

        public GeneratorPartValidator(GeneratorParts parts, ILoc loc)
        {
            _parts = parts;
            _loc = loc;
        }

        public bool IsValid(BlockObject blockObject, out string errorMessage)
        {
            errorMessage = null;
            // Only a preview can still be refused; a part that already stands keeps its place.
            if (!blockObject.IsPreview) return true;
            var spec = blockObject.GetComponent<BeaverEngineeringGeneratorPartSpec>();
            var refusal = spec == null ? null : _parts.Refusal(blockObject, spec);
            if (refusal != null) errorMessage = _loc.T("BeaverEngineering.Part." + refusal);
            return refusal == null;
        }
    }

    /// <summary>Says in the toolbar which generator a part needs, and how many of them help.</summary>
    public sealed class GeneratorPartDescriber : BaseComponent, IEntityDescriber
    {
        private const int AfterTheDescription = 200;
        private readonly ILoc _loc;

        public GeneratorPartDescriber(ILoc loc) => _loc = loc;

        public IEnumerable<EntityDescription> DescribeEntity()
        {
            // A finished part says what it does now, in its own window.
            if (GetComponent<BlockObject>().IsFinished) yield break;
            var kind = GetComponent<BeaverEngineeringGeneratorPartSpec>().Kind;
            yield return EntityDescription.CreateTextSection(Lines.Head(_loc.T("BeaverEngineering.Part.Needs." + kind), Lines.Attention), AfterTheDescription);
            yield return EntityDescription.CreateTextSection(_loc.T("BeaverEngineering.Part.Places." + kind), AfterTheDescription + 1);
        }
    }
}
