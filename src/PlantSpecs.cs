using System.Collections.Immutable;
using Timberborn.BlueprintSystem;

namespace BeaverEngineering
{
    /// <summary>A piece of a power plant.</summary>
    public sealed record BeaverEngineeringPlantPartSpec : ComponentSpec
    {
        /// <summary>Floors, corridors and corner rooms: pieces side by side join into one plant. All others belong to the plant they stand on.</summary>
        [Serialize] public bool Joins { get; init; }

        /// <summary>A bridge: it joins what the buildings under its ends belong to.</summary>
        [Serialize] public bool OnRoofs { get; init; }

        /// <summary>Horsepower that one beaver with a job here can keep running. 0: no operators.</summary>
        [Serialize] public int PowerPerOperator { get; init; }

        /// <summary>A crew room only adds places to a control hall.</summary>
        [Serialize] public bool NeedsControlHall { get; init; }

        /// <summary>Share of the logs that boiled water generators of the plant save.</summary>
        [Serialize] public float LogsSaved { get; init; }

        /// <summary>Share of the water that they save.</summary>
        [Serialize] public float WaterSaved { get; init; }

        /// <summary>Extra power of the plant's fuel generators while this building has a worker and its goods.</summary>
        [Serialize] public float ExtraPower { get; init; }
    }

    /// <summary>A workplace of the plant: its beavers work inside, as at the game's power wheels.</summary>
    public sealed record BeaverEngineeringPlantWorkplaceSpec : ComponentSpec;

    /// <summary>Stands on the roof of a fermenting generator and keeps gas for it.</summary>
    public sealed record BeaverEngineeringGasDomeSpec : ComponentSpec
    {
        /// <summary>Horsepower hours.</summary>
        [Serialize] public int Capacity { get; init; }
    }

    /// <summary>Keeps fuel for the generators of its plant and hands it out without haulers.</summary>
    public sealed record BeaverEngineeringPlantStoreSpec : ComponentSpec
    {
        [Serialize] public ImmutableArray<PlantStoreGood> Goods { get; init; }
    }

    public sealed record PlantStoreGood
    {
        [Serialize] public string Id { get; init; }

        [Serialize] public int Amount { get; init; }
    }

    /// <summary>A generator that drinks badwater through its own pipe while its one worker is at work.</summary>
    public sealed record BeaverEngineeringBadwaterEngineSpec : ComponentSpec
    {
        /// <summary>Cubic metres an hour at full power.</summary>
        [Serialize] public float BadwaterPerHour { get; init; }

        /// <summary>Chance for each hour of work that a beaver falls ill. 0.003125 is the game's lowest level of work accidents.</summary>
        [Serialize] public float IllnessChancePerHour { get; init; }
    }

    /// <summary>Stands with its back against one generator and helps only that one.</summary>
    public sealed record BeaverEngineeringGeneratorPartSpec : ComponentSpec
    {
        /// <summary>Power, Fuel, Operator, Heat or Health.</summary>
        [Serialize] public string Kind { get; init; }

        /// <summary>Horsepower on top of the generator's own, burned from its own fuel.</summary>
        [Serialize] public int ExtraPower { get; init; }

        /// <summary>Share of the fuel that it saves, for as much of the generator's power as it covers.</summary>
        [Serialize] public float FuelSaved { get; init; }

        /// <summary>Horsepower that one of these looks after: with less fuel, or without an operator.</summary>
        [Serialize] public int CoversPower { get; init; }
    }

    /// <summary>A workshop that runs on the heat of the generator behind it.</summary>
    public sealed record BeaverEngineeringHeatRoomSpec : ComponentSpec
    {
        /// <summary>Share of its full power that the generator has to give.</summary>
        [Serialize] public float LeastShare { get; init; }
    }

    /// <summary>Stops the least important buildings of its grid when power runs short.</summary>
    public sealed record BeaverEngineeringGridTowerSpec : ComponentSpec;
}
