using Bindito.Core;
using BuildingKit;
using Timberborn.Automation;
using Timberborn.BlockSystem;
using Timberborn.Carrying;
using Timberborn.Emptying;
using Timberborn.EntityPanelSystem;
using Timberborn.MechanicalSystem;
using Timberborn.ModManagerScene;
using Timberborn.Stockpiles;
using Timberborn.TemplateInstantiation;
using Timberborn.WorkSystem;
using Timberborn.Workshops;

namespace BeaverEngineering
{
    public sealed class BeaverEngineeringStarter : IModStarter
    {
        internal static string ModPath { get; private set; }

        public void StartMod(IModEnvironment modEnvironment) => ModPath = modEnvironment.ModPath;
    }

    [Context("Game")]
    public sealed class EngineeringConfigurator : Configurator
    {
        protected override void Configure()
        {
            Bind<MotorCrew>().AsSingleton();
            Bind<MotorWords>().AsSingleton();
            Bind<MotorFragment>().AsSingleton();
            Bind<WorkshopMotorFragment>().AsSingleton();
            Bind<NeedsDescriber>().AsTransient();
            Bind<MotorDescriber>().AsTransient();
            Bind<MovingParts>().AsTransient();
            Bind<ChargeParts>().AsTransient();
            Bind<PlateLook>().AsSingleton();
            Bind<CarriedPlates>().AsTransient();
            Bind<PiledPlates>().AsTransient();
            Bind<HallFragment>().AsSingleton();
            Bind<Motor>().AsTransient();
            Bind<ElectriciansHall>().AsTransient();
            Bind<PlantFragment>().AsSingleton();
            Bind<DamWheelFragment>().AsSingleton();
            Bind<StandsOnRules>().AsSingleton();
            Bind<TouchesRules>().AsSingleton();
            Bind<GeneratorLoads>().AsSingleton();
            Bind<StackBattery>().AsTransient();
            Bind<StandsOnSite>().AsTransient();
            Bind<MachineFloor>().AsTransient();
            Bind<MotorMarker>().AsTransient();
            Bind<DamWheel>().AsTransient();
            Bind<Touches>().AsTransient();
            Bind<LoadFollower>().AsTransient();
            Bind<PlantMap>().AsSingleton();
            Bind<PlantPart>().AsTransient();
            Bind<GasDome>().AsTransient();
            Bind<PlantStore>().AsTransient();
            Bind<PlantStoreInventory>().AsSingleton();
            Bind<BadwaterEngine>().AsTransient();
            Bind<GeneratorParts>().AsSingleton();
            Bind<GeneratorPart>().AsTransient();
            Bind<HeatRoom>().AsTransient();
            Bind<GeneratorPartDescriber>().AsTransient();
            Bind<GeneratorPartFragment>().AsSingleton();
            Bind<GridRules>().AsSingleton();
            Bind<GridTowers>().AsSingleton();
            Bind<GridMember>().AsTransient();
            Bind<GridTower>().AsTransient();
            Bind<GridTowerFragment>().AsSingleton();
            Bind<GridMemberFragment>().AsSingleton();
            Bind<BatteryFragment>().AsSingleton();
            Bind<StatisticsLink>().AsSingleton();
            if (TestReport.IsOn)
            {
                Bind<TestReport>().AsSingleton();
                Bind<WorkshopMeter>().AsTransient();
            }

            MultiBind<IBlockObjectValidator>().To<StandsOnValidator>().AsSingleton();
            MultiBind<IBlockObjectValidator>().To<TouchesValidator>().AsSingleton();
            MultiBind<IBlockObjectValidator>().To<GeneratorPartValidator>().AsSingleton();
            MultiBind<IBlockObjectValidator>().To<FloorFirstValidator>().AsSingleton();
            MultiBind<TemplateModule>().ToProvider<Templates>().AsSingleton();
            MultiBind<EntityPanelModule>().ToProvider<Panels>().AsSingleton();
            OptionalModSettings.Install(BeaverEngineeringStarter.ModPath, Install);
        }

        private sealed class Templates : IProvider<TemplateModule>
        {
            private readonly PlantStoreInventory _storeInventory;

            public Templates(PlantStoreInventory storeInventory) => _storeInventory = storeInventory;

            public TemplateModule Get()
            {
                var builder = new TemplateModule.Builder();
                builder.AddDecorator<BeaverEngineeringMotorSpec, Motor>();
                builder.AddDecorator<BeaverEngineeringMotorSpec, MotorMarker>();
                builder.AddDecorator<BeaverEngineeringElectriciansHallSpec, ElectriciansHall>();
                // The same two the game gives to its power wheels: work inside, or wait inside.
                builder.AddDecorator<BeaverEngineeringElectriciansHallSpec, WorkWorkplaceBehavior>();
                builder.AddDecorator<BeaverEngineeringElectriciansHallSpec, WaitInsideIdlyWorkplaceBehavior>();
                builder.AddDecorator<BeaverEngineeringStackBatterySpec, StackBattery>();
                builder.AddDecorator<BeaverEngineeringStandsOnSpec, StandsOnSite>();
                builder.AddDecorator<BeaverEngineeringMachineFloorSpec, MachineFloor>();
                builder.AddDecorator<BeaverEngineeringDamWheelSpec, DamWheel>();
                builder.AddDecorator<BeaverEngineeringTouchesSpec, Touches>();
                builder.AddDecorator<BeaverEngineeringLoadFollowerSpec, LoadFollower>();
                builder.AddDecorator<BeaverEngineeringPlantPartSpec, PlantPart>();
                builder.AddDecorator<BeaverEngineeringPlantWorkplaceSpec, WorkWorkplaceBehavior>();
                builder.AddDecorator<BeaverEngineeringPlantWorkplaceSpec, WaitInsideIdlyWorkplaceBehavior>();
                builder.AddDecorator<BeaverEngineeringGasDomeSpec, GasDome>();
                builder.AddDecorator<BeaverEngineeringBadwaterEngineSpec, BadwaterEngine>();
                builder.AddDecorator<BeaverEngineeringGeneratorPartSpec, GeneratorPart>();
                builder.AddDecorator<BeaverEngineeringGeneratorPartSpec, GeneratorPartDescriber>();
                builder.AddDecorator<BeaverEngineeringHeatRoomSpec, HeatRoom>();
                builder.AddDecorator<MechanicalBuilding, GridMember>();
                builder.AddDecorator<BeaverEngineeringGridTowerSpec, GridTower>();
                // Every building that sends a signal needs this one: the game's signal panel reads the colour of its light and crashes without it.
                builder.AddDecorator<GridTower, AutomatorIlluminator>();
                builder.AddDecorator<BeaverEngineeringStandsOnSpec, NeedsDescriber>();
                builder.AddDecorator<BeaverEngineeringTouchesSpec, NeedsDescriber>();
                builder.AddDecorator<BeaverEngineeringMotorSpec, MotorDescriber>();
                builder.AddDecorator<BeaverEngineeringMovingPartsSpec, MovingParts>();
                builder.AddDecorator<BeaverEngineeringChargePartsSpec, ChargeParts>();
                builder.AddDecorator<GoodCarrier, CarriedPlates>();
                builder.AddDecorator<Stockpile, PiledPlates>();
                AddStore(builder);
                if (TestReport.IsOn) builder.AddDecorator<Manufactory, WorkshopMeter>();
                return builder.Build();
            }

            /// <summary>The same haulers' jobs that the game gives to a building that takes goods in.</summary>
            private void AddStore(TemplateModule.Builder builder)
            {
                builder.AddDecorator<BeaverEngineeringPlantStoreSpec, PlantStore>();
                builder.AddDedicatedDecorator(_storeInventory);
                builder.AddDecorator<PlantStore, FillInputHaulBehaviorProvider>();
                // The game gives a hauler's job and its provider together. A provider without its job
                // hands a hauler an empty job, and the game crashes. Emptiable brings two more providers.
                builder.AddDecorator<PlantStore, FillInputWorkplaceBehavior>();
                builder.AddDecorator<PlantStore, EmptyInventoriesWorkplaceBehavior>();
                builder.AddDecorator<PlantStore, RemoveUnwantedStockWorkplaceBehavior>();
                builder.AddDecorator<PlantStore, Emptiable>();
                builder.AddDecorator<PlantStore, AutoEmptiable>();
            }
        }

        private sealed class Panels : IProvider<EntityPanelModule>
        {
            private readonly MotorFragment _motor;
            private readonly WorkshopMotorFragment _workshop;
            private readonly HallFragment _hall;
            private readonly PlantFragment _plant;
            private readonly GeneratorPartFragment _part;

            private readonly DamWheelFragment _wheel;
            private readonly GridTowerFragment _tower;
            private readonly GridMemberFragment _member;
            private readonly BatteryFragment _battery;

            public Panels(MotorFragment motor, WorkshopMotorFragment workshop, HallFragment hall, PlantFragment plant, GeneratorPartFragment part, DamWheelFragment wheel, GridTowerFragment tower, GridMemberFragment member, BatteryFragment battery)
            {
                _battery = battery;
                _wheel = wheel;
                _tower = tower;
                _member = member;
                _plant = plant;
                _part = part;
                _motor = motor;
                _workshop = workshop;
                _hall = hall;
            }

            public EntityPanelModule Get()
            {
                var builder = new EntityPanelModule.Builder();
                builder.AddMiddleFragment(_motor);
                builder.AddMiddleFragment(_workshop);
                builder.AddMiddleFragment(_hall);
                builder.AddMiddleFragment(_plant);
                builder.AddMiddleFragment(_part);
                builder.AddMiddleFragment(_wheel);
                builder.AddMiddleFragment(_tower);
                builder.AddMiddleFragment(_battery);
                builder.AddBottomFragment(_member);
                return builder.Build();
            }
        }
    }

    [Context("MainMenu")]
    public sealed class EngineeringMenuConfigurator : Configurator
    {
        protected override void Configure() => OptionalModSettings.Install(BeaverEngineeringStarter.ModPath, Install);
    }
}
