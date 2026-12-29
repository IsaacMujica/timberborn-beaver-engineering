using System;
using System.Collections.Generic;
using Timberborn.Beavers;
using Timberborn.Bots;
using Timberborn.SingletonSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.Workshops;

namespace BeaverEngineering
{
    /// <summary>
    /// Shares the electricians' motor points between all motors of the settlement, oldest motor first, and keeps one motor to a workshop.
    /// It only works when something changed: a worker, a motor, a setting, or the morning's head count.
    /// </summary>
    public sealed class MotorCrew : ILoadableSingleton, IUnloadableSingleton, ITickableSingleton
    {
        // The settlement limit: 80 points up to 60 beavers and bots, one fewer for each extra one, never under 40.
        private const int MostPoints = 80;
        private const int LeastPoints = 40;
        private const int FullPointsUpTo = 60;
        private readonly EventBus _events;
        private readonly BeaverPopulation _beavers;
        private readonly BotPopulation _bots;
        private readonly List<ElectriciansHall> _halls = new List<ElectriciansHall>();
        private readonly List<Motor> _motors = new List<Motor>();
        private readonly Dictionary<Manufactory, Motor> _byWorkshop = new Dictionary<Manufactory, Motor>();
        private bool _changed = true;
        private bool _countHeads = true;

        public MotorCrew(EventBus events, BeaverPopulation beavers, BotPopulation bots)
        {
            _events = events;
            _beavers = beavers;
            _bots = bots;
        }

        public IReadOnlyList<Motor> Motors => _motors;

        public int Electricians { get; private set; }

        /// <summary>What the electricians at work can keep running.</summary>
        public int FromElectricians { get; private set; }

        /// <summary>The part of it that comes from experience, with Beaver Library.</summary>
        public int FromExperience { get; private set; }

        /// <summary>What the settlement may use at most, by its size. Counted each morning.</summary>
        public int Limit { get; private set; }

        public int Used { get; private set; }

        /// <summary>Motors that want points and get none.</summary>
        public int MotorsWaiting { get; private set; }

        public int PointsWaiting { get; private set; }

        public int Available => Math.Min(EngineeringSettings.NeedElectricians ? FromElectricians : int.MaxValue,
            EngineeringSettings.SettlementLimit ? Limit : int.MaxValue);

        public void Load()
        {
            _events.Register(this);
            EngineeringSettings.Changed += Changed;
        }

        public void Unload() => EngineeringSettings.Changed -= Changed;

        [OnEvent]
        public void OnDaytimeStart(DaytimeStartEvent e)
        {
            _countHeads = true;
            _changed = true;
        }

        public void Tick()
        {
            if (!_changed) return;
            _changed = false;
            if (_countHeads)
            {
                _countHeads = false;
                Limit = LimitFor(_beavers.NumberOfBeavers + _bots.NumberOfBots);
            }

            Share();
        }

        internal static int LimitFor(int heads) => Math.Clamp(MostPoints - Math.Max(0, heads - FullPointsUpTo), LeastPoints, MostPoints);

        internal void Changed() => _changed = true;

        internal void Add(ElectriciansHall hall)
        {
            _halls.Add(hall);
            Changed();
        }

        internal void Remove(ElectriciansHall hall)
        {
            _halls.Remove(hall);
            Changed();
        }

        internal void Add(Motor motor)
        {
            _motors.Add(motor);
            Changed();
        }

        internal void Remove(Motor motor)
        {
            _motors.Remove(motor);
            Changed();
        }

        internal bool TryClaim(Manufactory workshop, Motor motor)
        {
            if (_byWorkshop.TryGetValue(workshop, out var current) && current && current != motor) return false;
            _byWorkshop[workshop] = motor;
            return true;
        }

        internal void Release(Manufactory workshop, Motor motor)
        {
            if (!ReferenceEquals(workshop, null) && _byWorkshop.TryGetValue(workshop, out var current) && current == motor) _byWorkshop.Remove(workshop);
        }

        internal Motor Of(Manufactory workshop) => _byWorkshop.TryGetValue(workshop, out var motor) && motor ? motor : null;

        private void Share()
        {
            Electricians = FromElectricians = FromExperience = 0;
            foreach (var hall in _halls)
            {
                Electricians += hall.Electricians;
                FromElectricians += hall.Points;
                FromExperience += hall.PointsFromExperience;
            }

            GiveOrder();
            Used = MotorsWaiting = PointsWaiting = 0;
            foreach (var motor in _motors)
            {
                if (!motor.Asks)
                {
                    motor.GivePoints(false);
                    continue;
                }

                // A motor too big for what is left waits, and a smaller, newer one may still run.
                var enough = motor.Points <= Available - Used;
                if (enough)
                {
                    Used += motor.Points;
                }
                else
                {
                    MotorsWaiting++;
                    PointsWaiting += motor.Points;
                }

                motor.GivePoints(enough);
            }
        }

        private void GiveOrder()
        {
            var last = 0;
            var missing = false;
            foreach (var motor in _motors)
            {
                last = Math.Max(last, motor.Order);
                missing |= motor.Order == 0;
            }

            if (missing)
            {
                foreach (var motor in _motors)
                {
                    if (motor.Order == 0) motor.Order = ++last;
                }
            }

            _motors.Sort((a, b) => a.Order.CompareTo(b.Order));
        }
    }
}
