using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.BlockingSystem;
using Timberborn.EntitySystem;
using Timberborn.Localization;
using Timberborn.SingletonSystem;
using Timberborn.StatusSystem;
using Timberborn.TemplateSystem;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>Whether a building stands side by side with one of the buildings it needs.</summary>
    public sealed class TouchesRules
    {
        private static readonly Vector3Int[] Sides = { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0) };
        private readonly IBlockService _blocks;

        public TouchesRules(IBlockService blocks) => _blocks = blocks;

        /// <summary>A building that is being taken away still stands in the block service, so it is named to be left out.</summary>
        internal bool Fits(BlockObject building, BeaverEngineeringTouchesSpec spec, bool finishedOnly, BlockObject leaving = null)
        {
            foreach (var tile in building.PositionedBlocks.GetFoundationCoordinates())
            {
                foreach (var side in Sides)
                {
                    foreach (var other in _blocks.GetObjectsAt(tile + side))
                    {
                        if (other == building || other == leaving || (finishedOnly && !other.IsFinished)) continue;
                        if (other.GetComponent<TemplateSpec>() is { } template && IsWanted(template, spec)) return true;
                    }
                }
            }

            return false;
        }

        internal static bool IsWanted(TemplateSpec template, BeaverEngineeringTouchesSpec spec)
        {
            foreach (var name in spec.TemplateNames)
            {
                if (template.IsNamed(name)) return true;
            }

            return false;
        }
    }

    public sealed class TouchesValidator : IBlockObjectValidator
    {
        private readonly TouchesRules _rules;
        private readonly ILoc _loc;

        public TouchesValidator(TouchesRules rules, ILoc loc)
        {
            _rules = rules;
            _loc = loc;
        }

        public bool IsValid(BlockObject blockObject, out string errorMessage)
        {
            errorMessage = null;
            // Only a preview can still be refused; a building that already stands keeps its place.
            if (!blockObject.IsPreview) return true;
            var spec = blockObject.GetComponent<BeaverEngineeringTouchesSpec>();
            var valid = spec == null || _rules.Fits(blockObject, spec, false);
            if (!valid) errorMessage = _loc.T(spec.ErrorLocKey);
            return valid;
        }
    }

    /// <summary>Stops a finished building while its neighbour is missing, and says so.</summary>
    public sealed class Touches : BaseComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener
    {
        private readonly TouchesRules _rules;
        private readonly EventBus _events;
        private readonly ILoc _loc;
        private BlockableObject _blockable;
        private BlockObject _blockObject;
        private BeaverEngineeringTouchesSpec _spec;
        private StatusToggle _status;

        public Touches(TouchesRules rules, EventBus events, ILoc loc)
        {
            _rules = rules;
            _events = events;
            _loc = loc;
        }

        public void Awake()
        {
            _blockable = GetComponent<BlockableObject>();
            _blockObject = GetComponent<BlockObject>();
            _spec = GetComponent<BeaverEngineeringTouchesSpec>();
            var text = _loc.T(_spec.ErrorLocKey);
            _status = StatusToggle.CreateNormalStatusWithAlertAndFloatingIcon("NothingToDo", text, text);
        }

        public void InitializeEntity() => GetComponent<StatusSubject>().RegisterStatus(_status);

        public void OnEnterFinishedState()
        {
            _events.Register(this);
            Check(null);
        }

        public void OnExitFinishedState()
        {
            _events.Unregister(this);
            _status.Deactivate();
            _blockable.Unblock(this);
        }

        [OnEvent]
        public void OnEnteredFinishedState(EnteredFinishedStateEvent e)
        {
            if (Concerns(e.BlockObject)) Check(null);
        }

        [OnEvent]
        public void OnExitedFinishedState(ExitedFinishedStateEvent e)
        {
            if (Concerns(e.BlockObject)) Check(e.BlockObject);
        }

        private bool Concerns(BlockObject other) => other.GetComponent<TemplateSpec>() is { } template && TouchesRules.IsWanted(template, _spec);

        private void Check(BlockObject leaving)
        {
            var fits = _rules.Fits(_blockObject, _spec, true, leaving);
            if (fits) _blockable.Unblock(this);
            else _blockable.Block(this);
            _status.Toggle(!fits);
        }
    }
}
