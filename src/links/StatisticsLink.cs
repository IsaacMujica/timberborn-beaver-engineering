using System;
using System.Linq;
using Timberborn.EntitySystem;
using Timberborn.Localization;
using Timberborn.MechanicalSystem;
using Timberborn.SingletonSystem;
using Timberborn.Workshops;
using UnityEngine.UIElements;

namespace BeaverEngineering
{
    /// <summary>Our part of the Manage settlement window, for players who have Better Statistics. It also opens the door for other mods to ask about motors.</summary>
    public sealed class StatisticsLink : ILoadableSingleton, IUnloadableSingleton
    {
        private const string Workplaces = "BatchControl.Workplaces";
        private const string Power = "BatchControl.Mechanical";
        private const string Id = "BeaverEngineering.";
        private const long Refresh = 1000;
        private static readonly PowerRank[] Ranks = { PowerRank.Vital, PowerRank.Normal, PowerRank.Spare };
        private static readonly string[] Entries = { "Motor", "HeldBack", "Rank", "Asks", "Times", "Summary" };
        private readonly MotorCrew _crew;
        private readonly PlantMap _plants;
        private readonly GridTowers _towers;
        private readonly ILoc _loc;

        public StatisticsLink(MotorCrew crew, PlantMap plants, GridTowers towers, ILoc loc)
        {
            _crew = crew;
            _plants = plants;
            _towers = towers;
            _loc = loc;
        }

        public void Load()
        {
            Api.Motors.Crew = _crew;
            BetterStatisticsLink.AddFilter(Id + "Motor", Text("Motor"), Text("Motor.Tip"), entity => MotorOf(entity), tab => tab == Workplaces);
            BetterStatisticsLink.AddFilter(Id + "HeldBack", Text("HeldBack"), Text("HeldBack.Tip"), IsHeldBack, IsOurs);
            BetterStatisticsLink.AddFilterChoice(Id + "Rank", Text("Rank"), Ranks.Select(rank => _loc.T("BeaverEngineering.Statistics.Rank." + rank)).ToArray(),
                (entity, picked) => Member(entity) is { } member && member.Rank == Ranks[picked], IsOurs);
            BetterStatisticsLink.AddSorter(Id + "Asks", Text("Asks"), entity => entity.TryGetComponent<MechanicalNode>(out var node) ? node.Actuals.PowerInput : (IComparable)null, IsOurs);
            BetterStatisticsLink.AddRowDetail(Id + "Times", MakeTimes, UpdateTimes, tab => tab == Workplaces);
            BetterStatisticsLink.AddAboveList(Id + "Summary", MakeSummary, tab => tab == Power);
        }

        public void Unload()
        {
            Api.Motors.Crew = null;
            foreach (var entry in Entries) BetterStatisticsLink.Remove(Id + entry);
        }

        private static bool IsOurs(string tab) => tab == Workplaces || tab == Power;

        private static GridMember Member(EntityComponent entity) => entity.TryGetComponent<GridMember>(out var member) && member.UsesPower ? member : null;

        private static bool IsHeldBack(EntityComponent entity) => Member(entity) is { IsCut: true };

        private Motor MotorOf(EntityComponent entity) => entity.TryGetComponent<Manufactory>(out var workshop) ? _crew.Of(workshop) : null;

        private string Text(string key) => _loc.T("BeaverEngineering.Statistics." + key);

        private static VisualElement MakeTimes(EntityComponent entity)
        {
            var label = new Label();
            label.AddToClassList("text--default");
            return label;
        }

        /// <summary>How many times the work a workshop does now. Empty without a motor.</summary>
        private void UpdateTimes(EntityComponent entity, VisualElement element)
        {
            var motor = MotorOf(entity);
            ((Label)element).text = motor ? "×" + (motor.Working ? motor.Speed : 1).ToString("0") : "";
        }

        private VisualElement MakeSummary()
        {
            var label = new Label();
            label.AddToClassList("text--default");
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginLeft = label.style.marginRight = 10;
            label.schedule.Execute(() => UpdateSummary(label)).Every(Refresh);
            UpdateSummary(label);
            return label;
        }

        private void UpdateSummary(Label label)
        {
            var text = "";
            if (_crew.Motors.Count > 0)
            {
                text = _loc.T("BeaverEngineering.Statistics.Motors", _crew.Motors.Count(motor => motor.Working), _crew.Motors.Count, _crew.Used);
            }

            int plants = 0, running = 0, waiting = 0;
            foreach (var plant in _plants.Plants())
            {
                if (plant.Generators.Count == 0) continue;
                plants++;
                running += plant.Running;
                waiting += plant.Waiting;
            }

            if (plants > 0) text = Add(text, _loc.T("BeaverEngineering.Statistics.Plants", plants, running.ToString("N0"), waiting.ToString("N0")));
            if (_towers.Any) text = Add(text, _loc.T("BeaverEngineering.Statistics.Held", _towers.BuildingsCut, _towers.PowerCut.ToString("N0")));
            label.text = text;
            label.style.display = text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static string Add(string text, string line) => text.Length == 0 ? line : text + "\n" + line;
    }
}
