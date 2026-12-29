using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.EntitySystem;
using Timberborn.MechanicalSystem;
using Timberborn.SingletonSystem;
using Timberborn.TemplateSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.WorkSystem;
using Timberborn.Workshops;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>Counts what every workshop makes, with or without a motor. For test runs only.</summary>
    public sealed class WorkshopMeter : BaseComponent, IAwakableComponent, IFinishedStateListener, IRegisteredComponent
    {
        private Manufactory _workshop;

        public Manufactory Workshop => _workshop;

        /// <summary>Recipe cycles since the last report, the motor's share included.</summary>
        public double Cycles { get; set; }

        public void Awake() => _workshop = GetComponent<Manufactory>();

        public void OnEnterFinishedState() => _workshop.ProductionProgressed += OnProgressed;

        public void OnExitFinishedState() => _workshop.ProductionProgressed -= OnProgressed;

        private void OnProgressed(object sender, ProductionProgressedEventArgs e) => Cycles += e.ProductionProgressChange;
    }

    /// <summary>Writes one block of lines to Player.log for every full day, so nobody has to count by hand. Changes nothing in the game.
    /// Off unless the file BeaverEngineeringReport.txt stands beside Player.log when the game starts, so that it costs nothing in normal play.</summary>
    public sealed class TestReport : ITickableSingleton, IPostLoadableSingleton
    {
        private const string Mark = "[BeaverEngineering] ";

        /// <summary>Read once per game start, so everything that depends on it agrees.</summary>
        internal static readonly bool IsOn = File.Exists(Path.Combine(Application.persistentDataPath, "BeaverEngineeringReport.txt"));

        private readonly EntityComponentRegistry _registry;
        private readonly MechanicalGraphRegistry _graphs;
        private readonly MotorCrew _crew;
        private readonly IDayNightCycle _time;
        private int _day = -1;
        private double _hours;
        private double _supply;
        private double _demand;
        private double _unserved;
        private double _shortHours;

        public TestReport(EntityComponentRegistry registry, MechanicalGraphRegistry graphs, MotorCrew crew, IDayNightCycle time)
        {
            _registry = registry;
            _graphs = graphs;
            _crew = crew;
            _time = time;
        }

        public void PostLoad() => Debug.Log(Mark + "loaded, day " + _time.DayNumber);

        public void Tick()
        {
            if (_day < 0) _day = _time.DayNumber;
            if (_time.DayNumber != _day)
            {
                try
                {
                    Write();
                }
                catch (Exception error)
                {
                    Debug.LogWarning(Mark + "report failed: " + error);
                }

                _day = _time.DayNumber;
            }

            Sample();
        }

        private void Sample()
        {
            double hours = _time.FixedDeltaTimeInHours;
            var anyShort = false;
            foreach (var graph in _graphs.MechanicalGraphs)
            {
                if (graph.PowerDemand <= 0 && graph.PowerSupply <= 0) continue;
                _supply += graph.PowerSupply * hours;
                _demand += graph.PowerDemand * hours;
                if (graph.PowerDemand <= 0 || graph.PowerEfficiency >= .999f) continue;
                anyShort = true;
                _unserved += graph.PowerDemand * (1 - graph.PowerEfficiency) * hours;
            }

            _hours += hours;
            if (anyShort) _shortHours += hours;
        }

        private void Write()
        {
            var text = new StringBuilder();
            var workers = _registry.GetAll<Worker>().ToList();
            var beavers = workers.Where(worker => worker.WorkerType == "Beaver").ToList();
            Line(text, $"day {_day}, measured {N(_hours)} h; adult beavers {beavers.Count} ({beavers.Count(worker => !worker.Employed)} without a job), bots {workers.Count - beavers.Count}");
            Line(text, $"power: made {N(_supply)} hph, asked {N(_demand)} hph, missing {N(_unserved)} hph, some grid short for {N(_shortHours)} h");
            foreach (var graph in _graphs.MechanicalGraphs)
            {
                if (graph.BatteryCapacity > 0) Line(text, $"battery grid: {graph.BatteryCharge}/{graph.BatteryCapacity} hph in {graph.Batteries.Count} batteries");
            }

            foreach (var group in _registry.GetEnabled<Workplace>().GroupBy(Name).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                Line(text, $"jobs: {group.Key} x{group.Count()}, workers {group.Sum(place => place.NumberOfAssignedWorkers)} of {group.Sum(place => place.MaxWorkers)}");
            }

            foreach (var meter in _registry.GetAll<WorkshopMeter>())
            {
                if (meter.Cycles <= 0) continue;
                var motor = _crew.Of(meter.Workshop);
                var place = meter.GetComponent<Workplace>();
                Line(text, $"workshop: {Name(meter)} at {At(meter)}, {meter.Workshop.CurrentRecipe?.Id}, workers {(place ? place.NumberOfAssignedWorkers : 0)}, cycles {N(meter.Cycles)}"
                    + (motor ? $", motor {N(motor.Speed)}x" : ", no motor"));
                meter.Cycles = 0;
            }

            foreach (var motor in _registry.GetEnabled<Motor>())
            {
                Line(text, $"motor: {N(motor.Speed)}x at {At(motor)}, added {N(motor.CyclesAdded)} cycles and used {N(motor.PowerUsed)} hph since loading"
                    + $", {motor.Points} points, now {motor.State}");
            }

            Line(text, $"motor points: {_crew.Used} used of {_crew.Available}; {_crew.Electricians} electricians give {_crew.FromElectricians}, settlement limit {_crew.Limit}; {_crew.MotorsWaiting} motors wait");
            Debug.Log(text.ToString());
            _hours = _supply = _demand = _unserved = _shortHours = 0;
        }

        private static void Line(StringBuilder text, string line) => text.Append(Mark).Append(line).Append('\n');

        private static string Name(BaseComponent component) => component.GetComponent<TemplateSpec>()?.TemplateName ?? component.Name;

        private static string At(BaseComponent component)
        {
            var place = component.GetComponent<BlockObject>().Coordinates;
            return $"{place.x},{place.y},{place.z}";
        }

        private static string N(double number) => number.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
