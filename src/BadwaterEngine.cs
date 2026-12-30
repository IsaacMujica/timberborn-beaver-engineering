using Timberborn.BaseComponentSystem;
using Timberborn.BeaverContaminationSystem;
using Timberborn.Common;
using Timberborn.NeedApplication;
using Timberborn.TimeSystem;
using Timberborn.WaterBuildings;
using Timberborn.WorkSystem;
using Timberborn.Workshops;

namespace BeaverEngineering
{
    /// <summary>
    /// Drinks badwater through the game's pump pipe. The dirtier the water, the more power, as with the game's badwater pumps.
    /// It runs while its worker works. A beaver has a small chance each hour to fall ill as if it had touched badwater; bots can't.
    /// </summary>
    public sealed class BadwaterEngine : BaseComponent, IAwakableComponent, IGeneratorStrength
    {
        private const float LeastContamination = .01f;
        private readonly IDayNightCycle _time;
        private readonly IRandomNumberGenerator _random;
        private readonly EffectProbabilityService _effects;
        private BeaverEngineeringBadwaterEngineSpec _spec;
        private WaterInput _water;
        private Workshop _workshop;
        private Workplace _workplace;
        private float _hours;
        private LoadFollower _generator;

        public BadwaterEngine(IDayNightCycle time, IRandomNumberGenerator random, EffectProbabilityService effects)
        {
            _time = time;
            _random = random;
            _effects = effects;
        }

        public float Contamination => _water.IsUnderwater ? _water.ContaminationPercentage : 0;

        public bool HasWorker => _workshop.CurrentlyWorking;

        /// <summary>Beavers can fall ill here: the setting is on, the game was not started without injuries, and no screen or cabin protects them.</summary>
        public bool IsRisky => EngineeringSettings.BadwaterIllness && _effects.CanApplyEffects && !_generator.GuardsHealth;

        public float Strength
        {
            get
            {
                if (!HasWorker) return 0;
                var contamination = Contamination;
                return contamination < LeastContamination ? 0 : contamination;
            }
        }

        public void Awake()
        {
            _spec = GetComponent<BeaverEngineeringBadwaterEngineSpec>();
            _water = GetComponent<WaterInput>();
            _workshop = GetComponent<Workshop>();
            _workplace = GetComponent<Workplace>();
            _generator = GetComponent<LoadFollower>();
        }

        public void Use(float share)
        {
            var hours = _time.FixedDeltaTimeInHours;
            if (share > 0)
            {
                var needed = _spec.BadwaterPerHour * hours * share * Contamination;
                if (needed > 0 && _water.DemandContaminatedWaterAmount(needed) >= needed) _water.RemoveContaminatedWater(needed);
            }

            if (!HasWorker) return;
            _hours += hours;
            if (_hours < 1) return;
            _hours -= 1;
            if (IsRisky) MayFallIll();
        }

        private void MayFallIll()
        {
            foreach (var worker in _workplace.AssignedWorkers)
            {
                var incubator = worker.GetComponent<ContaminationIncubator>();
                var illness = worker.GetComponent<Contaminable>();
                if (!incubator || !illness || illness.IsContaminated || incubator.IsIncubating) continue;
                if (_random.CheckProbability(_spec.IllnessChancePerHour)) incubator.StartIncubation();
            }
        }
    }
}
