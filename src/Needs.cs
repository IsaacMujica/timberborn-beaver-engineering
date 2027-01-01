using System.Collections.Generic;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.EntityPanelSystem;
using Timberborn.Localization;
using Timberborn.MechanicalSystem;
using static BeaverEngineering.Numbers;

namespace BeaverEngineering
{
    /// <summary>Says in the toolbar and in a building's window what has to stand below or beside it, before anybody tries to place it.</summary>
    public sealed class NeedsDescriber : BaseComponent, IEntityDescriber
    {
        private const int AfterTheDescription = 200;
        private readonly ILoc _loc;

        public NeedsDescriber(ILoc loc) => _loc = loc;

        public IEnumerable<EntityDescription> DescribeEntity()
        {
            // A finished building has what it needs.
            if (GetComponent<BlockObject>().IsFinished) yield break;
            var key = GetComponent<BeaverEngineeringStandsOnSpec>()?.ErrorLocKey ?? GetComponent<BeaverEngineeringTouchesSpec>()?.ErrorLocKey;
            if (key != null) yield return EntityDescription.CreateTextSection(Lines.Head(_loc.T(key), Lines.Attention), AfterTheDescription);
        }
    }

    /// <summary>The numbers of a motor, one to a line.</summary>
    public sealed class MotorDescriber : BaseComponent, IEntityDescriber
    {
        private const int AfterTheDescription = 200;
        private readonly ILoc _loc;

        public MotorDescriber(ILoc loc) => _loc = loc;

        public IEnumerable<EntityDescription> DescribeEntity()
        {
            // A finished motor says what it does now, in its own window.
            if (GetComponent<BlockObject>().IsFinished) yield break;
            var spec = GetComponent<BeaverEngineeringMotorSpec>();
            yield return EntityDescription.CreateTextSection(string.Join("\n",
                string.Format(_loc.T("BeaverEngineering.Motor.Tool.Work"), N(spec.Speed)),
                string.Format(_loc.T("BeaverEngineering.Motor.Tool.Power"), N(spec.PowerFactor), N(spec.LeastPowerPerPlace * (spec.PowerFactor - 1))),
                string.Format(_loc.T("BeaverEngineering.Motor.Tool.Points"), N(spec.PointsPerPlace))), AfterTheDescription);
        }
    }

    /// <summary>
    /// Machine Floor only fills the lowest layer of its tiles, as the game's own Impermeable Floor does, so the game would lay it under a path or a building
    /// that is already there. The floor comes first here; paths and machines go on it afterwards.
    /// </summary>
    public sealed class FloorFirstValidator : IBlockObjectValidator
    {
        private readonly List<BlockObject> _here = new List<BlockObject>();
        private readonly IBlockService _blocks;
        private readonly PreviewBlockService _previews;
        private readonly ILoc _loc;

        public FloorFirstValidator(IBlockService blocks, PreviewBlockService previews, ILoc loc)
        {
            _blocks = blocks;
            _previews = previews;
            _loc = loc;
        }

        public bool IsValid(BlockObject blockObject, out string errorMessage)
        {
            errorMessage = null;
            // Only a preview can still be refused; floor that already lies under something keeps its place.
            if (!blockObject.IsPreview || blockObject.GetComponent<BeaverEngineeringMachineFloorSpec>() == null) return true;
            foreach (var tile in blockObject.PositionedBlocks.GetAllCoordinates())
            {
                // A dragged area offers a floor at every tile. The game checks them one after another and shows each
                // one it accepted, so refusing what overlaps an accepted one lays the pieces side by side.
                foreach (var other in _previews.GetPreviewsAt(tile))
                {
                    if (other == blockObject || other.GetComponent<BeaverEngineeringMachineFloorSpec>() == null) continue;
                    errorMessage = _loc.T("BeaverEngineering.FloorFirst");
                    return false;
                }

                // A block without occupation, as the road through a gatehouse, stays free.
                _here.Clear();
                _blocks.GetIntersectingObjectsAt(tile, BlockOccupations.All, _here);
                foreach (var other in _here)
                {
                    if (other == blockObject || other.Overridable) continue;
                    errorMessage = _loc.T("BeaverEngineering.FloorFirst");
                    return false;
                }
            }

            return true;
        }
    }
}
