using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.ConstructionSites;
using Timberborn.EntitySystem;
using Timberborn.Localization;
using Timberborn.SingletonSystem;
using Timberborn.StatusSystem;
using Timberborn.TemplateSystem;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>The stock rule for "must stand on" accepts one building below, in the same tiles. Large modules cover several floor pieces.</summary>
    public sealed class StandsOnRules
    {
        private readonly IBlockService _blocks;

        public StandsOnRules(IBlockService blocks) => _blocks = blocks;

        internal bool Fits(BlockObject building, BeaverEngineeringStandsOnSpec spec, bool finishedOnly)
        {
            foreach (var tile in building.PositionedBlocks.GetFoundationCoordinates())
            {
                if (!Find(spec.OneLevelBelow ? tile - new Vector3Int(0, 0, 1) : tile, spec, finishedOnly)) return false;
            }

            return true;
        }

        internal bool AnyModuleOn(BlockObject floor)
        {
            foreach (var tile in floor.PositionedBlocks.GetAllCoordinates())
            {
                foreach (var other in _blocks.GetObjectsAt(tile))
                {
                    if (other != floor && other.GetComponent<BeaverEngineeringStandsOnSpec>() is { OneLevelBelow: false }) return true;
                }
            }

            return false;
        }

        private bool Find(Vector3Int tile, BeaverEngineeringStandsOnSpec spec, bool finishedOnly)
        {
            foreach (var other in _blocks.GetObjectsAt(tile))
            {
                if (finishedOnly && !other.IsFinished) continue;
                var template = other.GetComponent<TemplateSpec>();
                if (template == null) continue;
                foreach (var name in spec.TemplateNames)
                {
                    if (template.IsNamed(name)) return true;
                }
            }

            return false;
        }
    }

    public sealed class StandsOnValidator : IBlockObjectValidator
    {
        private readonly StandsOnRules _rules;
        private readonly ILoc _loc;

        public StandsOnValidator(StandsOnRules rules, ILoc loc)
        {
            _rules = rules;
            _loc = loc;
        }

        public bool IsValid(BlockObject blockObject, out string errorMessage)
        {
            errorMessage = null;
            // Only a preview can still be refused; a building that already stands keeps its place.
            if (!blockObject.IsPreview) return true;
            var spec = blockObject.GetComponent<BeaverEngineeringStandsOnSpec>();
            var valid = spec == null || _rules.Fits(blockObject, spec, false);
            if (!valid) errorMessage = _loc.T(spec.ErrorLocKey);
            return valid;
        }
    }

    /// <summary>The site waits until every piece it stands on is finished.</summary>
    public sealed class StandsOnSite : BaseComponent, IAwakableComponent, IInitializableEntity, IUnfinishedStateListener, IConstructionSiteValidator
    {
        private readonly StandsOnRules _rules;
        private readonly EventBus _events;
        private BlockObject _blockObject;
        private BeaverEngineeringStandsOnSpec _spec;
        private readonly ILoc _loc;
        private StatusToggle _waits;

        public StandsOnSite(StandsOnRules rules, EventBus events, ILoc loc)
        {
            _loc = loc;
            _rules = rules;
            _events = events;
        }

        public event EventHandler ValidationStateChanged;

        public bool IsValid { get; private set; }

        public bool IsModelValid => true;

        public void Awake()
        {
            _blockObject = GetComponent<BlockObject>();
            _spec = GetComponent<BeaverEngineeringStandsOnSpec>();
            _waits = StatusToggle.CreateNormalStatusWithFloatingIcon("NothingToDo", _loc.T("BeaverEngineering.WaitsForBase"));
        }

        public void InitializeEntity() => GetComponent<StatusSubject>().RegisterStatus(_waits);

        public void OnEnterUnfinishedState()
        {
            _events.Register(this);
            Validate();
        }

        public void OnExitUnfinishedState()
        {
            _events.Unregister(this);
            _waits.Deactivate();
        }

        [OnEvent]
        public void OnEnteredFinishedState(EnteredFinishedStateEvent e)
        {
            if (!IsValid && e.BlockObject != _blockObject) Validate();
        }

        public void Validate()
        {
            var before = IsValid;
            IsValid = _rules.Fits(_blockObject, _spec, true);
            _waits.Toggle(!IsValid);
            if (before != IsValid) ValidationStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public sealed class MachineFloor : BaseComponent, IAwakableComponent, IBlockObjectDeletionBlocker
    {
        private readonly StandsOnRules _rules;
        private BlockObject _blockObject;

        public MachineFloor(StandsOnRules rules) => _rules = rules;

        public bool NoForcedDelete => false;

        public bool IsStackedDeletionBlocked => false;

        public bool IsDeletionBlocked => _rules.AnyModuleOn(_blockObject);

        public string ReasonLocKey => "BeaverEngineering.FloorInUse";

        public void Awake() => _blockObject = GetComponent<BlockObject>();
    }
}
