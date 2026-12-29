using System.Collections.Generic;
using BuildingKit;
using Timberborn.EntitySystem;
using Timberborn.Localization;
using Timberborn.Workshops;
using static BeaverEngineering.Numbers;

namespace BeaverEngineering
{
    /// <summary>The words that the window of a motor and the window of its workshop share.</summary>
    public sealed class MotorWords
    {
        private readonly ILoc _loc;

        public MotorWords(ILoc loc) => _loc = loc;

        internal string T(string key, params object[] values) => string.Format(_loc.T("BeaverEngineering.Motor." + key), values);

        internal static string Name(Timberborn.BaseComponentSystem.BaseComponent building) => building.GetComponent<LabeledEntity>().DisplayName;

        /// <summary>The state in one or two words: green while it works, yellow while it waits, red when the player has to do something.</summary>
        internal string Head(MotorState state) => Lines.Head(T("Head." + state), Colour(state));

        /// <summary>Why it is in that state, and what to do about it. Nothing to explain while it works.</summary>
        internal string Reason(Motor motor)
        {
            var state = motor.State;
            return state == MotorState.Working ? "" : T(state.ToString(), motor.Workshop ? Name(motor.Workshop) : "");
        }

        private static string Colour(MotorState state)
        {
            switch (state)
            {
                case MotorState.Working:
                    return Lines.Good;
                case MotorState.Paused:
                case MotorState.Held:
                case MotorState.StockFull:
                case MotorState.KeepsStock:
                case MotorState.Waiting:
                    return Lines.Attention;
                default:
                    return Lines.Bad;
            }
        }
    }

    /// <summary>What a motor does: its state, its workshop, the work it adds, and its power and motor points.</summary>
    public sealed class MotorFragment : TextFragment<Motor>
    {
        private readonly MotorWords _words;
        private readonly MotorCrew _crew;
        private readonly List<string> _lines = new List<string>();

        public MotorFragment(MotorWords words, MotorCrew crew)
        {
            _words = words;
            _crew = crew;
        }

        protected override string GetText(Motor motor)
        {
            _lines.Clear();
            _lines.Add(_words.Head(motor.State));
            var reason = _words.Reason(motor);
            if (reason.Length > 0) _lines.Add(reason);
            if (motor.Workshop) AddNumbers(motor);
            return string.Join("\n", _lines);
        }

        private void AddNumbers(Motor motor)
        {
            _lines.Add(_words.T("Row.Workshop", MotorWords.Name(motor.Workshop)));
            _lines.Add(_words.T("Row.Work", N(motor.SpeedNow), N(motor.SpeedHere)));
            _lines.Add(_words.T("Row.Power", N(motor.PowerNow), N(motor.PowerWhenWorking)));
            _lines.Add(_words.T("Row.Points", N(motor.Points), N(motor.Places)));
            if (_crew.Available != int.MaxValue) _lines.Add(_words.T("Row.AllPoints", N(_crew.Used), N(_crew.Available)));
        }
    }

    /// <summary>In the window of a workshop with a motor at its side: what the motor does for it.</summary>
    public sealed class WorkshopMotorFragment : TextFragment<Manufactory>
    {
        private readonly MotorWords _words;
        private readonly MotorCrew _crew;

        public WorkshopMotorFragment(MotorWords words, MotorCrew crew)
        {
            _words = words;
            _crew = crew;
        }

        protected override bool IsVisible(Manufactory workshop) => workshop.Enabled && _crew.Of(workshop);

        protected override string GetText(Manufactory workshop)
        {
            var motor = _crew.Of(workshop);
            var head = _words.T("Workshop.Head", MotorWords.Name(motor), _words.Head(motor.State));
            return motor.State == MotorState.Working
                ? head + "\n" + _words.T("Workshop.Work", N(motor.SpeedNow)) + "\n" + _words.T("Workshop.Power", N(motor.PowerNow))
                : head + "\n" + _words.Reason(motor);
        }
    }
}
