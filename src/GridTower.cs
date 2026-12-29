using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.Automation;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockingSystem;
using Timberborn.BlockSystem;
using Timberborn.DuplicationSystem;
using Timberborn.MechanicalSystem;
using Timberborn.Persistence;
using Timberborn.ResourceCountingSystem;
using Timberborn.SingletonSystem;
using Timberborn.TemplateSystem;
using Timberborn.TickSystem;
using Timberborn.TimeSystem;
using Timberborn.WorldPersistence;

namespace BeaverEngineering
{
    /// <summary>What the grid tower may stop when power runs short: Spare buildings first, Vital ones never.</summary>
    public enum PowerRank
    {
        Vital,
        Normal,
        Spare,
    }

    /// <summary>The settlement's order of importance and its stock marks. Every grid tower uses the same ones; saved with the town.</summary>
    public sealed class GridRules : ISaveableSingleton, ILoadableSingleton
    {
        public const string Other = "Other";
        private const char Between = ';';
        private const char Is = '=';
        private static readonly SingletonKey RulesKey = new SingletonKey("BeaverEngineering.GridRules");
        private static readonly PropertyKey<string> RanksKey = new PropertyKey<string>("Ranks");
        private static readonly PropertyKey<int> StopAtKey = new PropertyKey<int>("StopAt");
        private static readonly PropertyKey<int> KeepKey = new PropertyKey<int>("Keep");
        private static readonly PropertyKey<string> GoodsKey = new PropertyKey<string>("Goods");
        private const int PercentBeforeRestart = 30;
        private const float AmountBeforeRestart = .6f;
        private static readonly int[] StopSteps = { 60, 70, 80, 90, 0 };
        private static readonly int[] KeepSteps = { 0, 25, 50, 100, 200 };
        private readonly ISingletonLoader _loader;
        private readonly Dictionary<string, GoodMark> _goods = new Dictionary<string, GoodMark>();

        private readonly Dictionary<string, PowerRank> _ranks = new Dictionary<string, PowerRank>
        {
            ["Water"] = PowerRank.Vital, ["Food"] = PowerRank.Vital, ["Wood"] = PowerRank.Normal, ["Metal"] = PowerRank.Normal,
            ["Science"] = PowerRank.Normal, ["Wellbeing"] = PowerRank.Spare, ["Landscaping"] = PowerRank.Spare, ["Monuments"] = PowerRank.Spare,
            [Other] = PowerRank.Normal,
        };

        public GridRules(ISingletonLoader loader)
        {
            _loader = loader;
            Groups = _ranks.Keys.ToArray();
        }

        /// <summary>The game's toolbar groups that hold powered buildings, in toolbar order.</summary>
        public IReadOnlyList<string> Groups { get; }

        /// <summary>A motor rests while the town's stores hold this share of its product. 0: never.</summary>
        public int StopAtPercent { get; private set; } = 80;

        /// <summary>A motor leaves at least this many of each of its materials for builders.</summary>
        public int Keep { get; private set; }

        /// <summary>The player's own mark for one good. The default when there is none.</summary>
        public GoodMark MarkOf(string good) => _goods.TryGetValue(good, out var mark) ? mark : GoodMark.None;

        public IEnumerable<string> MarkedGoods => _goods.Keys;

        public void SetMark(string good, GoodMark mark)
        {
            if (mark == GoodMark.None) _goods.Remove(good);
            else _goods[good] = mark;
        }

        /// <summary>Whether a motor can rest. Once it rests, it waits until the stock is clearly lower, so that it doesn't start and stop all the time.</summary>
        public bool IsEnough(string good, ResourceCount stock, bool resting)
        {
            var mark = MarkOf(good);
            if (mark.StopAmount > 0) return stock.StockpiledStock >= mark.StopAmount * (resting ? AmountBeforeRestart : 1);
            var percent = mark.StopPercent ?? StopAtPercent;
            return percent > 0 && stock.InputOutputCapacity > 0 && stock.FillRate >= (percent - (resting ? PercentBeforeRestart : 0)) / 100f;
        }

        public int KeepOf(string good) => MarkOf(good).Keep ?? Keep;

        public PowerRank RankOf(string group) => _ranks[group];

        public string GroupOf(string toolGroup) => _ranks.ContainsKey(toolGroup) ? toolGroup : Other;

        public void Next(string group) => _ranks[group] = After(_ranks[group]);

        public void NextStop() => StopAtPercent = After(StopSteps, StopAtPercent);

        public void NextKeep() => Keep = After(KeepSteps, Keep);

        public static PowerRank After(PowerRank rank) => rank == PowerRank.Spare ? PowerRank.Vital : rank + 1;

        public void Save(ISingletonSaver singletonSaver)
        {
            var saver = singletonSaver.GetSingleton(RulesKey);
            saver.Set(RanksKey, string.Join(Between, _ranks.Select(pair => $"{pair.Key}{Is}{pair.Value}")));
            saver.Set(StopAtKey, StopAtPercent);
            saver.Set(KeepKey, Keep);
            if (_goods.Count > 0) saver.Set(GoodsKey, string.Join(Between, _goods.Select(pair => $"{pair.Key}{Is}{pair.Value}")));
        }

        public void Load()
        {
            if (!_loader.TryGetSingleton(RulesKey, out var loader)) return;
            foreach (var pair in loader.Get(RanksKey).Split(Between))
            {
                var parts = pair.Split(Is);
                if (parts.Length == 2 && _ranks.ContainsKey(parts[0]) && Enum.TryParse<PowerRank>(parts[1], out var rank)) _ranks[parts[0]] = rank;
            }

            StopAtPercent = loader.Get(StopAtKey);
            Keep = loader.Get(KeepKey);
            if (!loader.Has(GoodsKey)) return;
            foreach (var pair in loader.Get(GoodsKey).Split(Between))
            {
                var parts = pair.Split(Is);
                if (parts.Length == 2) SetMark(parts[0], GoodMark.Read(parts[1]));
            }
        }

        private static int After(int[] steps, int now) => steps[(Array.IndexOf(steps, now) + 1) % steps.Length];
    }

    /// <summary>On every building that uses power. The player may give one building its own rank; copying a building copies it.</summary>
    public sealed class GridMember : BaseComponent, IAwakableComponent, IFinishedStateListener, IPersistentEntity, IDuplicable<GridMember>
    {
        // Its group is Wellbeing, but sick beavers need it.
        private const string DecontaminationPod = "DecontaminationPod.";
        private static readonly ComponentKey MemberKey = new ComponentKey("BeaverEngineering.GridMember");
        private static readonly PropertyKey<int> RankKey = new PropertyKey<int>("Rank");
        private readonly GridRules _rules;
        private readonly GridTowers _towers;
        private BlockableObject _blockable;
        private Automatable _automatable;
        private Motor _motor;
        private PowerRank? _ownRank;
        private bool _isVital;

        public GridMember(GridRules rules, GridTowers towers)
        {
            _rules = rules;
            _towers = towers;
        }

        public MechanicalNode Node { get; private set; }

        public bool UsesPower { get; private set; }

        public string Group { get; private set; }

        public bool IsMotor => _motor;

        public bool HasOwnRank => _ownRank.HasValue;

        /// <summary>A motor is as important as its workshop.</summary>
        public PowerRank Rank => _ownRank ?? (_isVital ? PowerRank.Vital
            : _motor && _motor.Workshop && _motor.Workshop.TryGetComponent<GridMember>(out var workshop) ? workshop.Rank : _rules.RankOf(Group));

        public bool IsCut { get; private set; }

        /// <summary>What it used when the tower stopped it.</summary>
        public int PowerWhenCut { get; private set; }

        /// <summary>Paused by the player or run by the player's own signals: hands off.</summary>
        internal bool CanCut => !IsCut && _blockable.IsUnblocked && !(_automatable && _automatable.IsAutomated);

        public void Awake()
        {
            Node = GetComponent<MechanicalNode>();
            _blockable = GetComponent<BlockableObject>();
            _automatable = GetComponent<Automatable>();
            _motor = GetComponent<Motor>();
            UsesPower = GetComponent<MechanicalNodeSpec>().PowerInput > 0 && _blockable;
            Group = _rules.GroupOf(GetComponent<PlaceableBlockObjectSpec>()?.ToolGroupId ?? GridRules.Other);
            _isVital = GetComponent<TemplateSpec>().TemplateName.StartsWith(DecontaminationPod, StringComparison.Ordinal);
        }

        public void OnEnterFinishedState()
        {
            if (UsesPower) _towers.Add(this);
        }

        public void OnExitFinishedState()
        {
            if (!UsesPower) return;
            Return();
            _towers.Remove(this);
        }

        /// <summary>From the group's rank to an own one, through all three, and back to the group's.</summary>
        public void NextRank()
        {
            if (!_ownRank.HasValue) _ownRank = PowerRank.Vital;
            else if (_ownRank == PowerRank.Spare) _ownRank = null;
            else _ownRank = GridRules.After(_ownRank.Value);
        }

        internal void Cut(int power)
        {
            IsCut = true;
            PowerWhenCut = power;
            if (_motor) _motor.Held = true;
            else _blockable.Block(this);
        }

        internal void Return()
        {
            if (!IsCut) return;
            IsCut = false;
            if (_motor) _motor.Held = false;
            else _blockable.Unblock(this);
        }

        public void DuplicateFrom(GridMember source) => _ownRank = source._ownRank;

        public void Save(IEntitySaver entitySaver)
        {
            if (_ownRank.HasValue) entitySaver.GetComponent(MemberKey).Set(RankKey, (int)_ownRank.Value);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (entityLoader.TryGetComponent(MemberKey, out var loader)) _ownRank = (PowerRank)Math.Clamp(loader.Get(RankKey), 0, (int)PowerRank.Spare);
        }
    }

    /// <summary>
    /// Watches every grid that has a tower. It stops only as many buildings as the shortage needs, and never while batteries can still help.
    /// Without a tower nothing here runs.
    /// </summary>
    public sealed class GridTowers : ITickableSingleton
    {
        private const float HoursBetweenLooks = .1f;
        private const float HoursBeforeReturn = 1f;
        private const float LowBattery = .2f;
        private const float GoodBattery = .4f;
        private const float SurplusToReturn = 1.1f;
        private readonly IDayNightCycle _time;
        private readonly GeneratorLoads _loads;
        private readonly List<GridMember> _members = new List<GridMember>();
        private readonly List<GridTower> _towers = new List<GridTower>();
        private readonly HashSet<MechanicalGraph> _seen = new HashSet<MechanicalGraph>();
        private readonly List<GridMember> _choice = new List<GridMember>();
        private float _hours;

        public GridTowers(IDayNightCycle time, GeneratorLoads loads)
        {
            _time = time;
            _loads = loads;
        }

        public bool Any => _towers.Count > 0;

        public int BuildingsCut => _towers.Sum(tower => tower.BuildingsCut);

        public int PowerCut => _towers.Sum(tower => tower.PowerCut);

        internal void Add(GridMember member) => _members.Add(member);

        internal void Remove(GridMember member) => _members.Remove(member);

        internal void Add(GridTower tower) => _towers.Add(tower);

        internal void Remove(GridTower tower)
        {
            _towers.Remove(tower);
            if (!Any) ReturnUnwatched();
        }

        /// <summary>A second tower on the same grid does nothing.</summary>
        internal bool IsFirst(GridTower tower)
        {
            foreach (var other in _towers)
            {
                if (other.Grid == tower.Grid && other.IsActive) return other == tower;
            }

            return false;
        }

        public void Tick()
        {
            if (!Any) return;
            _hours += _time.FixedDeltaTimeInHours;
            if (_hours < HoursBetweenLooks) return;
            _seen.Clear();
            foreach (var tower in _towers)
            {
                if (tower.IsActive && tower.Grid != null && _seen.Add(tower.Grid)) Look(tower, _hours);
                else tower.Report(0, 0);
            }

            _hours = 0;
            ReturnUnwatched();
        }

        /// <summary>A building that lost its tower, or moved to another grid, works again.</summary>
        private void ReturnUnwatched()
        {
            foreach (var member in _members)
            {
                if (member.IsCut && (!Any || !_seen.Contains(member.Node.Graph))) member.Return();
            }
        }

        private void Look(GridTower tower, float hours)
        {
            var grid = tower.Grid;
            tower.HoursSinceCut += hours;
            var level = grid.BatteryCapacity > 0 ? (float)grid.BatteryCharge / grid.BatteryCapacity : 0;
            var free = grid.PowerSupply + _loads.Spare(grid) - grid.PowerDemand;
            if (free < 0 && level < LowBattery) Cut(tower, -free);
            else if (tower.HoursSinceCut >= HoursBeforeReturn) Return(grid, free, level);
            Count(tower);
        }

        private void Cut(GridTower tower, int missing)
        {
            _choice.Clear();
            foreach (var member in _members)
            {
                if (member.Node.Graph == tower.Grid && member.CanCut && member.Node.Actuals.PowerInput > 0 && member.Rank != PowerRank.Vital) _choice.Add(member);
            }

            // Spare before Normal, motors before workshops, and the largest first so that few buildings stop.
            _choice.Sort((a, b) =>
            {
                var order = b.Rank.CompareTo(a.Rank);
                if (order == 0) order = b.IsMotor.CompareTo(a.IsMotor);
                return order != 0 ? order : b.Node.Actuals.PowerInput.CompareTo(a.Node.Actuals.PowerInput);
            });
            foreach (var member in _choice)
            {
                if (missing <= 0) break;
                var power = member.Node.Actuals.PowerInput;
                member.Cut(power);
                missing -= power;
                tower.HoursSinceCut = 0;
            }
        }

        /// <summary>One building at a time, the most important first, so the grid can answer before the next one.</summary>
        private void Return(MechanicalGraph grid, int free, float level)
        {
            GridMember best = null;
            foreach (var member in _members)
            {
                if (!member.IsCut || member.Node.Graph != grid) continue;
                if (best == null || member.Rank < best.Rank || (member.Rank == best.Rank && !member.IsMotor && best.IsMotor)) best = member;
            }

            if (best != null && (level >= GoodBattery || free >= best.PowerWhenCut * SurplusToReturn || best.Rank == PowerRank.Vital)) best.Return();
        }

        private void Count(GridTower tower)
        {
            int buildings = 0, power = 0;
            foreach (var member in _members)
            {
                if (!member.IsCut || member.Node.Graph != tower.Grid) continue;
                buildings++;
                power += member.PowerWhenCut;
            }

            tower.Report(buildings, power);
        }
    }

    /// <summary>The building. Its signal is on while it holds something back, so the player's own automation can react.</summary>
    public sealed class GridTower : BaseComponent, IAwakableComponent, IFinishedStateListener, ISamplingTransmitter
    {
        private readonly GridTowers _towers;
        private MechanicalNode _node;
        private BlockableObject _blockable;
        private Automator _automator;
        private bool _finished;

        public GridTower(GridTowers towers) => _towers = towers;

        public MechanicalGraph Grid => _node.Graph;

        public bool IsActive => _finished && _blockable.IsUnblocked;

        public bool IsFinished => _finished;

        public bool IsFirst => _towers.IsFirst(this);

        public int BuildingsCut { get; private set; }

        public int PowerCut { get; private set; }

        internal float HoursSinceCut { get; set; }

        public void Awake()
        {
            _node = GetComponent<MechanicalNode>();
            _blockable = GetComponent<BlockableObject>();
            _automator = GetComponent<Automator>();
        }

        public void OnEnterFinishedState()
        {
            _finished = true;
            _towers.Add(this);
        }

        public void OnExitFinishedState()
        {
            _finished = false;
            Report(0, 0);
            _towers.Remove(this);
        }

        public void Sample() => _automator.SetState(BuildingsCut > 0);

        internal void Report(int buildings, int power)
        {
            BuildingsCut = buildings;
            PowerCut = power;
        }
    }
}
