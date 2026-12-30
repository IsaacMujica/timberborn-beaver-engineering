using System.Collections.Immutable;
using Timberborn.BlueprintSystem;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>A battery of a fixed size that needs no free air below it, so it can be stacked.</summary>
    public sealed record BeaverEngineeringStackBatterySpec : ComponentSpec
    {
        /// <summary>Horsepower hours.</summary>
        [Serialize] public int Capacity { get; init; }
    }

    /// <summary>Every ground tile must stand on one of these buildings. Unlike the stock rule, they may be several pieces.</summary>
    public sealed record BeaverEngineeringStandsOnSpec : ComponentSpec
    {
        [Serialize] public ImmutableArray<string> TemplateNames { get; init; }

        /// <summary>True: the piece ends one level below. False: it is a flat floor in the same tiles.</summary>
        [Serialize] public bool OneLevelBelow { get; init; }

        [Serialize] public string ErrorLocKey { get; init; }
    }

    /// <summary>A flat floor that can't be taken away while something stands on it.</summary>
    public sealed record BeaverEngineeringMachineFloorSpec : ComponentSpec;

    /// <summary>A dam section: solid sides, a low sill in the middle, and a wheel in the opening above the sill.</summary>
    public sealed record BeaverEngineeringDamWheelSpec : ComponentSpec
    {
        /// <summary>Cells that stop water.</summary>
        [Serialize] public ImmutableArray<Vector3Int> WallCells { get; init; }

        /// <summary>Cells whose flow turns the wheel. The river runs along the building's own Y direction.</summary>
        [Serialize] public ImmutableArray<Vector3Int> FlowCells { get; init; }

        /// <summary>Slower water than this doesn't turn it (same meaning as the stock wheel's MinRequiredOutflow).</summary>
        [Serialize] public float LeastFlow { get; init; }
    }

    /// <summary>A fuel generator whose output follows what the grid needs. Used together with the game's GoodConsumingBuildingSpec.</summary>
    public sealed record BeaverEngineeringLoadFollowerSpec : ComponentSpec
    {
        /// <summary>Burns logs and water, so a boiler and a cooling tower help it.</summary>
        [Serialize] public bool Boils { get; init; }

        /// <summary>Makes gas from food, so it can carry a gas dome.</summary>
        [Serialize] public bool Ferments { get; init; }

        /// <summary>How many parts can stand against it.</summary>
        [Serialize] public int PartPlaces { get; init; }
    }

    /// <summary>It only works side by side with one of these buildings.</summary>
    public sealed record BeaverEngineeringTouchesSpec : ComponentSpec
    {
        [Serialize] public ImmutableArray<string> TemplateNames { get; init; }

        [Serialize] public string ErrorLocKey { get; init; }
    }
}
