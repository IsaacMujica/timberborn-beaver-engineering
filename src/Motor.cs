using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.EntitySystem;
using Timberborn.GameDistricts;
using Timberborn.Localization;
using Timberborn.MechanicalSystem;
using Timberborn.Persistence;
using Timberborn.ResourceCountingSystem;
using Timberborn.StatusSystem;
using Timberborn.TemplateSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.WorkSystem;
using Timberborn.Workshops;
using Timberborn.WorldPersistence;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>What a motor is doing, in the order in which its panel explains it.</summary>
    public enum MotorState
    {
        NoWorkshop,
        SecondMotor,
        OwnPace,
        Bots,
        Science,
        Paused,
        NoElectricians,
        Held,
        StockFull,
        KeepsStock,
        Waiting,
        Working,
    }

    /// <summary>
    /// Listens to the workshop's own progress event and adds the extra share through the game's public production method.
    /// The extra work is added in the motor's own tick, never inside the event, so the motor can't call itself.
    /// Pausing it, by hand or by an automation signal, stops the extra work and the extra power; the beavers go on.
    /// </summary>
    public sealed class Motor : TickableComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener, IPersistentEntity, IRegisteredComponent, IMachine
    {
        private const int TicksBetweenSearches = 20;
        private const float IdleHours = .25f;
        private const string BeaverType = "Beaver";
        private static readonly string[] GrowingHouses = { "WarmHouse", "LogVat" };
        private const int MostSteps = 24;
        private const float Tiny = .00001f;
        private const float ShortEfficiency = .95f;
        private const float ShortHoursBeforeAlert = 1f;
        private static readonly ComponentKey MotorKey = new ComponentKey("BeaverEngineering.Motor");
        private static readonly PropertyKey<int> OrderKey = new PropertyKey<int>("Order");
        private readonly IBlockService _blocks;
        private readonly IDayNightCycle _time;
        private readonly MotorCrew _crew;
        private readonly ILoc _loc;
        private readonly GridTowers _towers;
        private readonly GridRules _rules;
        private BlockObject _blockObject;
        private MechanicalNode _node;
        private MechanicalNodeSpec _nodeSpec;
        private BeaverEngineeringMotorSpec _spec;
        private Workplace _workplace;
        private WorkplaceWorkerType _workerType;
        private int _searchIn;
        private float _idleHours = IdleHours;
        private double _pending;
        private float _lastChange;
        private bool _adding;
        private bool _hasPoints;
        private bool _ownPace;
        private bool _asked;
        private float _shortHours;
        private MotorState _stockMark = MotorState.Working;
        private DistrictBuilding _district;
        private StatusToggle _noElectricians;
        private StatusToggle _shortOfPower;

        public Motor(IBlockService blocks, IDayNightCycle time, MotorCrew crew, ILoc loc, GridTowers towers, GridRules rules)
        {
            _blocks = blocks;
            _time = time;
            _crew = crew;
            _loc = loc;
            _towers = towers;
            _rules = rules;
        }

        public Manufactory Workshop { get; private set; }

        /// <summary>A second motor on one workshop does nothing.</summary>
        public bool SecondMotor { get; private set; }

        public float Speed => _spec.Speed;

        public bool Working { get; private set; }

        /// <summary>How many times their usual work the beavers do now. Less than Speed when power is short.</summary>
        public float SpeedNow => Working ? 1 + (SpeedHere - 1) * _node.PowerEfficiency : 1;

        /// <summary>The same at full power. Below Speed when these beavers are experts, because a motor doesn't multiply their experience.</summary>
        public float SpeedHere => _workplace ? 1 + (_spec.Speed - 1) * LibraryLink.WithoutExpertise(_workplace) : _spec.Speed;

        /// <summary>The work it adds now, counted in beavers.</summary>
        public float BeaversWorth => Working ? (SpeedNow - 1) * _workplace.NumberOfAssignedWorkers : 0;

        public float PowerNow => Working ? Mathf.Round(PowerWhenWorking * _node.PowerEfficiency) : 0;

        /// <summary>Worker places of its workshop.</summary>
        public int Places => _workplace ? _workplace.MaxWorkers : 0;

        public float Pace => Working ? _node.PowerEfficiency : 0;

        /// <summary>Place in the queue for electricians: older motors have a lower number. 0 until the crew gives one.</summary>
        public int Order { get; internal set; }

        public int Points { get; private set; }

        public MechanicalGraph Grid => _node.Graph;

        /// <summary>The grid tower holds it back until there is power again. Its points stay with it.</summary>
        public bool Held { get; internal set; }

        /// <summary>The power has been short for an hour while the beavers were working.</summary>
        public bool ShortOfPower => _shortHours >= ShortHoursBeforeAlert;

        public MotorState State =>
            SecondMotor ? MotorState.SecondMotor
            : !Workshop ? MotorState.NoWorkshop
            : _ownPace ? MotorState.OwnPace
            : _workerType.WorkerType != BeaverType ? MotorState.Bots
            : MakesScience ? MotorState.Science
            : !_node.Active ? MotorState.Paused
            : !_hasPoints ? MotorState.NoElectricians
            : Held ? MotorState.Held
            : _stockMark != MotorState.Working ? _stockMark
            : Working ? MotorState.Working : MotorState.Waiting;

        /// <summary>Whether it should get motor points. A paused motor leaves its points to others.</summary>
        internal bool Asks => Workshop && _node.Active && _workerType.WorkerType == BeaverType && !_ownPace && !MakesScience;

        private bool MakesScience => Workshop.HasCurrentRecipe && Workshop.CurrentRecipe.ProducedSciencePoints > 0;

        /// <summary>Finished items the motor added, in recipe cycles. Counted since the save was loaded.</summary>
        public double CyclesAdded { get; private set; }

        /// <summary>Horsepower hours used since the save was loaded.</summary>
        public double PowerUsed { get; private set; }

        public int PowerWhenWorking { get; private set; }

        public void Awake()
        {
            _blockObject = GetComponent<BlockObject>();
            _node = GetComponent<MechanicalNode>();
            _nodeSpec = GetComponent<MechanicalNodeSpec>();
            _spec = GetComponent<BeaverEngineeringMotorSpec>();
            _noElectricians = StatusToggle.CreateNormalStatusWithAlertAndFloatingIcon("NoUnemployed",
                _loc.T("BeaverEngineering.Status.NoElectricians"), _loc.T("BeaverEngineering.Status.NoElectricians.Short"), .5f);
            _shortOfPower = StatusToggle.CreateNormalStatusWithAlertAndFloatingIcon("NoPower",
                _loc.T("BeaverEngineering.Status.ShortOfPower"), _loc.T("BeaverEngineering.Status.ShortOfPower.Short"));
            DisableComponent();
        }

        public void InitializeEntity()
        {
            var statuses = GetComponent<StatusSubject>();
            statuses.RegisterStatus(_noElectricians);
            statuses.RegisterStatus(_shortOfPower);
        }

        public void Save(IEntitySaver entitySaver)
        {
            if (Order > 0) entitySaver.GetComponent(MotorKey).Set(OrderKey, Order);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (entityLoader.TryGetComponent(MotorKey, out var loader)) Order = loader.Get(OrderKey);
        }

        public void OnEnterFinishedState()
        {
            EnableComponent();
            _node.SetInputMultiplier(0);
            _crew.Add(this);
            Search();
        }

        public void OnExitFinishedState()
        {
            Leave();
            _crew.Remove(this);
            GivePoints(false);
            _shortHours = 0;
            _shortOfPower.Deactivate();
            DisableComponent();
        }

        internal void GivePoints(bool enough)
        {
            _hasPoints = enough;
            _noElectricians.Toggle(Enabled && Asks && !enough);
        }

        public override void Tick()
        {
            if (--_searchIn <= 0) Search();
            var hours = _time.FixedDeltaTimeInHours;
            PowerUsed += (double)_node.Actuals.PowerInput * _node.PowerEfficiency * hours;
            _idleHours += hours;
            // No demand while the bench is empty, as in stock workshops.
            var asks = Asks;
            if (asks != _asked)
            {
                _asked = asks;
                _crew.Changed();
            }

            Working = asks && _hasPoints && !Held && _stockMark == MotorState.Working && _idleHours < IdleHours;
            _node.SetInputMultiplier(Working ? (float)PowerWhenWorking / _nodeSpec.PowerInput : 0);
            WatchPower(hours);
            AddWork();
        }

        /// <summary>An alert only while beavers work: nobody misses the power at night.</summary>
        private void WatchPower(float hours)
        {
            if (!Working || _node.PowerEfficiency >= ShortEfficiency) _shortHours = 0;
            else _shortHours += hours;
            _shortOfPower.Toggle(ShortOfPower);
        }

        private void Search()
        {
            _searchIn = TicksBetweenSearches;
            var found = Find();
            if (found != Workshop || !found) Leave();
            SecondMotor = false;
            if (found && Workshop == found) CheckStock();
            if (!found || Workshop == found) return;
            if (!_crew.TryClaim(found, this))
            {
                SecondMotor = true;
                return;
            }

            Workshop = found;
            _workplace = found.GetComponent<Workplace>();
            _workerType = found.GetComponent<WorkplaceWorkerType>();
            _district = found.GetComponent<DistrictBuilding>();
            _ownPace = GoesAtItsOwnPace(found);
            Points = _workplace.MaxWorkers * _spec.PointsPerPlace;
            var alone = Math.Max(found.GetComponent<MechanicalNodeSpec>()?.PowerInput ?? 0, _workplace.MaxWorkers * _spec.LeastPowerPerPlace);
            PowerWhenWorking = Mathf.CeilToInt(alone * (_spec.PowerFactor - 1));
            Workshop.ProductionProgressed += OnProgressed;
        }

        /// <summary>The stock marks of the grid tower: no extra work for a store that is nearly full, or with materials that builders need.</summary>
        private void CheckStock()
        {
            var wasFull = _stockMark == MotorState.StockFull;
            _stockMark = MotorState.Working;
            var district = _district ? _district.District : null;
            if (!_towers.Any || !district || !Workshop.HasCurrentRecipe) return;
            var counter = district.GetComponent<DistrictResourceCounter>();
            var recipe = Workshop.CurrentRecipe;
            if (recipe.Products.Length > 0)
            {
                var full = true;
                foreach (var product in recipe.Products) full &= _rules.IsEnough(product.Id, counter.GetResourceCount(product.Id), wasFull);

                if (full)
                {
                    _stockMark = MotorState.StockFull;
                    return;
                }
            }

            foreach (var ingredient in recipe.Ingredients)
            {
                if (counter.GetResourceCount(ingredient.Id).StockpiledStock >= _rules.KeepOf(ingredient.Id)) continue;
                _stockMark = MotorState.KeepsStock;
                return;
            }
        }

        /// <summary>The finished workshop touching the motor's back.</summary>
        private Manufactory Find()
        {
            var size = GetComponent<BlockObjectSpec>().Size;
            for (var x = 0; x < size.x; x++)
            {
                foreach (var workshop in _blocks.GetObjectsWithComponentAt<Manufactory>(_blockObject.TransformCoordinates(new Vector3Int(x, size.y, 0))))
                {
                    if (workshop.Enabled && workshop.HasComponent<Workplace>()) return workshop;
                }
            }

            return null;
        }

        /// <summary>Heat dries wood no faster for a motor, and plants grow no faster: the heat rooms here, and buildings of other mods where plants grow or wood soaks.</summary>
        private static bool GoesAtItsOwnPace(Manufactory workshop)
        {
            if (workshop.HasComponent<HeatRoom>()) return true;
            var name = workshop.GetComponent<TemplateSpec>()?.TemplateName ?? "";
            foreach (var growing in GrowingHouses)
            {
                if (name.Contains(growing)) return true;
            }

            return false;
        }

        private void Leave()
        {
            if (!ReferenceEquals(Workshop, null))
            {
                Workshop.ProductionProgressed -= OnProgressed;
                _crew.Release(Workshop, this);
            }

            Workshop = null;
            _workplace = null;
            _workerType = null;
            _district = null;
            _stockMark = MotorState.Working;
            Points = 0;
            _pending = 0;
        }

        private void OnProgressed(object sender, ProductionProgressedEventArgs e)
        {
            if (_adding)
            {
                _lastChange += e.ProductionProgressChange;
                return;
            }

            if (e.ProductionProgressChange <= 0) return;
            var share = BeaverShare();
            if (share <= 0 || _ownPace || MakesScience) return;
            _idleHours = 0;
            if (!Working || !_node.ActiveAndPowered) return;
            // The beavers do their own work with all their experience, and the motor adds to the rest of it.
            var extra = SpeedHere - 1;
            _pending = Math.Min(MostSteps, _pending + (double)e.ProductionProgressChange * extra * share * _node.PowerEfficiency);
        }

        /// <summary>Motors help beavers, not bots.</summary>
        private float BeaverShare()
        {
            var beavers = 0;
            var all = 0;
            foreach (var worker in _workplace.AssignedWorkers)
            {
                all++;
                if (worker.WorkerType == BeaverType) beavers++;
            }

            return all == 0 ? 0 : (float)beavers / all;
        }

        /// <summary>The game cuts each call at one finished item and drops the rest, so the extra is added in steps that end on the item.</summary>
        private void AddWork()
        {
            if (_pending <= Tiny) return;
            var efficiency = 1f;
            _adding = true;
            try
            {
                for (var step = 0; step < MostSteps && _pending > Tiny; step++)
                {
                    // Out of goods, full, or without power: the bench waits, and so does the motor. Nothing is saved up.
                    if (!Workshop || !Workshop.IsReadyToProduce)
                    {
                        _pending = 0;
                        return;
                    }

                    var missing = Math.Max(1 - Workshop.ProductionProgress, Tiny);
                    var wanted = (float)Math.Min(_pending, missing);
                    _lastChange = 0;
                    Workshop.IncreaseProductionProgress(wanted * Workshop.CurrentRecipe.CycleDurationInHours / efficiency);
                    if (_lastChange <= 0) return;
                    CyclesAdded += _lastChange;
                    _pending = Math.Max(0, _pending - _lastChange);
                    // The game slows the call by the workshop's own power. Its beavers were already slowed once, so ask for more next time.
                    if (_lastChange < wanted * .99f) efficiency = Mathf.Clamp(efficiency * _lastChange / wanted, .01f, 1f);
                }
            }
            finally
            {
                _adding = false;
            }
        }
    }
}
