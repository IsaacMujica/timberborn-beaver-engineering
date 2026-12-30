using System;
using System.Collections.Generic;
using System.Globalization;
using BuildingKit;
using Timberborn.Goods;
using Timberborn.Localization;
using Timberborn.MechanicalSystem;
using static BeaverEngineering.Numbers;

namespace BeaverEngineering
{
    internal static class Numbers
    {
        internal static string N(double number) => number.ToString("#,0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>The electricians' overview: motor points, motors that wait, and the power of every grid with a motor on it.</summary>
    public sealed class HallFragment : TextFragment<ElectriciansHall>
    {
        private readonly ILoc _loc;
        private readonly MotorCrew _crew;
        private readonly HashSet<MechanicalGraph> _grids = new HashSet<MechanicalGraph>();

        public HallFragment(ILoc loc, MotorCrew crew)
        {
            _loc = loc;
            _crew = crew;
        }

        protected override string GetText(ElectriciansHall hall)
        {
            var lines = new List<string>();
            if (_crew.Available == int.MaxValue) lines.Add(T("Free", _crew.Used));
            else lines.Add(T("Points", _crew.Used, _crew.Available));
            if (EngineeringSettings.NeedElectricians) lines.Add(T("Electricians", _crew.Electricians, _crew.FromElectricians));
            if (EngineeringSettings.NeedElectricians && _crew.FromExperience > 0) lines.Add(T("Experts", _crew.FromExperience));
            if (EngineeringSettings.SettlementLimit) lines.Add(T("Limit", _crew.Limit));
            if (_crew.MotorsWaiting > 0) lines.Add(T("Waiting", _crew.MotorsWaiting, _crew.PointsWaiting));
            AddPower(lines);
            return string.Join("\n", lines);
        }

        private void AddPower(List<string> lines)
        {
            _grids.Clear();
            var shortOfPower = 0;
            var beavers = 0f;
            foreach (var motor in _crew.Motors)
            {
                if (motor.Grid != null) _grids.Add(motor.Grid);
                if (motor.ShortOfPower) shortOfPower++;
                beavers += motor.BeaversWorth;
            }

            if (beavers >= 1) lines.Add(T("Work", Math.Round(beavers)));

            long asked = 0, made = 0, charge = 0, missing = 0;
            foreach (var grid in _grids)
            {
                asked += grid.PowerDemand;
                made += grid.PowerSupply;
                charge += grid.BatteryCharge;
                // Batteries fill the gap first; only what they can't give is missing.
                if (grid.BatteryCharge <= 0) missing += Math.Max(0, grid.PowerDemand - grid.PowerSupply);
            }

            if (_grids.Count == 0) return;
            lines.Add(T("Power", asked, made));
            if (missing > 0) lines.Add(T("Missing", missing, shortOfPower));
            else if (asked > made && charge > 0) lines.Add(T("Batteries", charge, Math.Round((double)charge / (asked - made), 1)));
        }

        private string T(string key, double first, double second = 0) => string.Format(_loc.T("BeaverEngineering.Hall." + key), N(first), N(second));
    }

    /// <summary>The game's own panel shows this battery. This adds how long all batteries of the grid last together.</summary>
    public sealed class BatteryFragment : TextFragment<StackBattery>
    {
        private const double MostHours = 999;
        private readonly ILoc _loc;

        public BatteryFragment(ILoc loc) => _loc = loc;

        protected override bool IsVisible(StackBattery battery) => battery.IsFinished && battery.Grid != null;

        protected override string GetText(StackBattery battery)
        {
            var grid = battery.Grid;
            var first = T("Grid", grid.BatteryCharge, grid.BatteryCapacity);
            double spare = grid.PowerSupply - grid.PowerDemand;
            if (spare < 0 && grid.BatteryCharge > 0) return first + "\n" + T("Empty", Hours(grid.BatteryCharge / -spare), -spare);
            if (spare > 0 && grid.BatteryCharge < grid.BatteryCapacity) return first + "\n" + T("Full", Hours((grid.BatteryCapacity - grid.BatteryCharge) / spare), spare);
            return first + "\n" + T("Rests");
        }

        private static double Hours(double hours) => Math.Round(Math.Min(hours, MostHours), hours < 10 ? 1 : 0);

        private string T(string key, double first = 0, double second = 0) => string.Format(_loc.T("BeaverEngineering.Battery." + key), N(first), N(second));
    }

    public sealed class DamWheelFragment : TextFragment<DamWheel>
    {
        private readonly ILoc _loc;

        public DamWheelFragment(ILoc loc) => _loc = loc;

        protected override string GetText(DamWheel wheel) => string.Format(_loc.T("BeaverEngineering.DamWheel.Flow"), N(wheel.Flow));
    }

    /// <summary>A fuel generator, or any other building of a power plant. Batteries and fuel have the game's own panels.</summary>
    public sealed class PlantFragment : TextFragment<PlantPart>
    {
        private readonly ILoc _loc;
        private readonly IGoodService _goods;
        private readonly List<string> _lines = new List<string>();

        public PlantFragment(ILoc loc, IGoodService goods)
        {
            _loc = loc;
            _goods = goods;
        }

        protected override bool IsVisible(PlantPart part) => part.Generator ? part.Generator.Enabled : part.Plant != null;

        protected override string GetText(PlantPart part)
        {
            _lines.Clear();
            if (part.Generator) AddGenerator(part.Generator);
            else AddPlant(part);
            return string.Join("\n", _lines);
        }

        private void AddGenerator(LoadFollower generator)
        {
            _lines.Add(T("Generator.Load", N(generator.Share * 100)));
            var badwater = generator.GetComponent<BadwaterEngine>();
            if (badwater) AddBadwater(badwater);
            else if (!generator.HasOperator) _lines.Add(T("Generator.NoOperator"));
            var plant = generator.Plant;
            if (generator.GasCapacity > 0) _lines.Add(T("Generator.Gas", N(Math.Round(generator.Gas)), N(generator.GasCapacity)));
            if (plant == null) return;
            if (plant.ExtraPower > 0) _lines.Add(T("Generator.Repair", N(plant.ExtraPower * 100)));
            if (generator.Boils) AddSavings(plant);
            AddParts(generator);
        }

        private void AddParts(LoadFollower generator)
        {
            if (generator.ExtraPower > 0) _lines.Add(T("Generator.PartPower", N(generator.ExtraPower)));
            if (generator.FuelSaved > 0) _lines.Add(T("Generator.PartFuel", N(Math.Round(generator.FuelSaved * 100))));
            if (generator.WithoutOperator > 0 && EngineeringSettings.NeedOperators) _lines.Add(T("Generator.PartOperator", N(generator.WithoutOperator)));
            if (generator.GuardsHealth) _lines.Add(T("Generator.PartHealth"));
            _lines.Add(T("Generator.PartPlaces", N(generator.Parts.Count), N(generator.PartPlaces)));
        }

        private void AddBadwater(BadwaterEngine engine)
        {
            _lines.Add(T("Badwater.Contamination", N(Math.Round(engine.Contamination * 100))));
            if (!engine.HasWorker) _lines.Add(T("Badwater.NoWorker"));
            if (engine.IsRisky) _lines.Add(T("Badwater.Risk"));
        }

        private void AddSavings(Plant plant)
        {
            if (plant.LogsSaved > 0) _lines.Add(T("Plant.LogsSaved", N(plant.LogsSaved * 100)));
            if (plant.WaterSaved > 0) _lines.Add(T("Plant.WaterSaved", N(plant.WaterSaved * 100)));
        }

        private void AddPlant(PlantPart part)
        {
            var plant = part.Plant;
            _lines.Add(T("Plant.Generators", N(plant.Generators.Count), N(plant.Running)));
            if (EngineeringSettings.NeedOperators)
            {
                _lines.Add(plant.HasControlHall ? T("Plant.Operators", N(plant.Operators), N(plant.Operated)) : T("Plant.NoHall"));
                if (plant.WithoutOperator > 0) _lines.Add(T("Plant.WithoutOperator", N(plant.WithoutOperator)));
                if (plant.Waiting > 0) _lines.Add(T("Plant.Waiting", N(plant.Waiting)));
            }

            AddSavings(plant);
            if (plant.ExtraPower > 0) _lines.Add(T("Generator.Repair", N(plant.ExtraPower * 100)));
            var store = part.GetComponent<PlantStore>();
            if (store) AddStock(store);
        }

        private void AddStock(PlantStore store)
        {
            foreach (var good in store.Spec.Goods)
            {
                if (!_goods.HasGood(good.Id)) continue;
                var name = _goods.GetGood(good.Id).PluralDisplayName.Value;
                var amount = store.Inventory.AmountInStock(good.Id);
                _lines.Add(store.Wants(good.Id) || amount > 0 ? T("Plant.Stock", name, N(amount), N(good.Amount)) : T("Plant.NotBurned", name));
            }
        }

        private string T(string key, params object[] values) => string.Format(_loc.T("BeaverEngineering." + key), values);
    }

    /// <summary>What a part does for the generator behind it, or why it does nothing now.</summary>
    public sealed class GeneratorPartFragment : TextFragment<GeneratorPart>
    {
        private readonly ILoc _loc;

        public GeneratorPartFragment(ILoc loc) => _loc = loc;

        protected override bool IsVisible(GeneratorPart part) => part.Enabled;

        protected override string GetText(GeneratorPart part)
        {
            if (!part.Generator) return Lines.Head(T("Needs." + part.Spec.Kind), Lines.Bad);
            var first = T("AttachedTo", MotorWords.Name(part.Generator));
            if (!part.HasGoods) return first + "\n" + Lines.Head(T("NoGoods"), Lines.Bad);
            if (!part.Works) return first + "\n" + Lines.Head(T("Paused"), Lines.Attention);
            return first + "\n" + (IsBusy(part) ? Lines.Head(T("Works." + part.Spec.Kind), Lines.Good) : Lines.Head(T("Waits." + part.Spec.Kind), Lines.Attention));
        }

        private static bool IsBusy(GeneratorPart part)
        {
            var heat = part.GetComponent<HeatRoom>();
            return heat ? heat.IsWarm : part.Generator.Share > 0;
        }

        private string T(string key, params object[] values) => string.Format(_loc.T("BeaverEngineering.Part." + key), values);
    }
}
