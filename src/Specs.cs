using Timberborn.BlueprintSystem;

namespace BeaverEngineering
{
    /// <summary>A motor that multiplies the work of the beavers in the workshop behind it.</summary>
    public sealed record BeaverEngineeringMotorSpec : ComponentSpec
    {
        /// <summary>Total work with the motor running: 2 or 4 times.</summary>
        [Serialize] public float Speed { get; init; }

        /// <summary>Total power use with the motor running, as a multiple of what the workshop uses alone.</summary>
        [Serialize] public float PowerFactor { get; init; }

        /// <summary>A workshop counts as using at least this much for each worker place.</summary>
        [Serialize] public int LeastPowerPerPlace { get; init; }

        /// <summary>Motor points for each worker place of the workshop.</summary>
        [Serialize] public int PointsPerPlace { get; init; }
    }

    /// <summary>A workplace whose beavers keep motors running.</summary>
    public sealed record BeaverEngineeringElectriciansHallSpec : ComponentSpec
    {
        [Serialize] public int PointsPerElectrician { get; init; }
    }
}
