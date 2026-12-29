using System;
using System.Collections.Generic;
using System.Linq;
using BuildingKit;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockingSystem;
using Timberborn.BlockSystem;
using Timberborn.Goods;
using Timberborn.InventorySystem;
using Timberborn.TemplateInstantiation;
using Timberborn.TickSystem;

namespace BeaverEngineering
{
    /// <summary>
    /// Fuel for the whole plant in one place. It asks haulers only for what the plant's generators burn, and fills the
    /// generators itself. They keep their own small stock, as every building in the game does.
    /// </summary>
    public sealed class PlantStore : TickableComponent, IAwakableComponent, IFinishedStateListener, IGoodDisallower
    {
        private const int TicksBetweenRounds = 25;
        private readonly PlantMap _map;
        private readonly HashSet<string> _wanted = new HashSet<string>();
        private readonly HashSet<string> _before = new HashSet<string>();
        private BlockableObject _blockable;
        private PlantPart _part;
        private int _nextRound;

        public PlantStore(PlantMap map) => _map = map;

        public event EventHandler<DisallowedGoodsChangedEventArgs> DisallowedGoodsChanged;

        public BeaverEngineeringPlantStoreSpec Spec { get; private set; }

        public Inventory Inventory { get; private set; }

        public void Awake()
        {
            Spec = GetComponent<BeaverEngineeringPlantStoreSpec>();
            _part = GetComponent<PlantPart>();
            _blockable = GetComponent<BlockableObject>();
            DisableComponent();
        }

        public bool Wants(string good) => _wanted.Contains(good);

        internal void InitializeInventory(Inventory inventory) => Inventory = inventory;

        /// <summary>A good that is no longer burned here may stay until it is used up, but no more of it is brought.</summary>
        public int AllowedAmount(string goodId) => _wanted.Contains(goodId) ? int.MaxValue : Inventory ? Inventory.AmountInStock(goodId) : 0;

        public void OnEnterFinishedState()
        {
            EnableComponent();
            Inventory.Enable();
            _map.Updated += FindWanted;
        }

        public void OnExitFinishedState()
        {
            _map.Updated -= FindWanted;
            Inventory.Disable();
            DisableComponent();
        }

        public override void Tick()
        {
            if (--_nextRound > 0) return;
            _nextRound = TicksBetweenRounds;
            if (_part.Plant == null || !_blockable.IsUnblocked) return;
            foreach (var generator in _part.Plant.Generators)
            {
                foreach (var fuel in generator.Fuel.ConsumedGoods) Fill(generator.Fuel.Inventory, fuel.GoodId);
            }
        }

        private void Fill(Inventory target, string good)
        {
            if (!_wanted.Contains(good) || !target.Enabled) return;
            var amount = Math.Min(Inventory.UnreservedAmountInStock(good), target.UnreservedCapacity(good));
            if (amount <= 0) return;
            Inventory.TakeExisting(new GoodAmount(good, amount));
            target.GiveExisting(new GoodAmount(good, amount));
        }

        private void FindWanted()
        {
            _before.Clear();
            _before.UnionWith(_wanted);
            _wanted.Clear();
            if (_part.Plant != null)
            {
                foreach (var generator in _part.Plant.Generators)
                {
                    foreach (var fuel in generator.Fuel.ConsumedGoods) _wanted.Add(fuel.GoodId);
                }
            }

            foreach (var good in Spec.Goods)
            {
                if (_wanted.Contains(good.Id) != _before.Contains(good.Id))
                    DisallowedGoodsChanged?.Invoke(this, new DisallowedGoodsChangedEventArgs(good.Id));
            }
        }
    }

    internal sealed class PlantStoreInventory : IDedicatedDecoratorInitializer<PlantStore, Inventory>
    {
        private readonly InventoryInitializerFactory _factory;
        private readonly IGoodService _goods;

        public PlantStoreInventory(InventoryInitializerFactory factory, IGoodService goods)
        {
            _factory = factory;
            _goods = goods;
        }

        public void Initialize(PlantStore subject, Inventory decorator)
        {
            var limits = subject.GetComponent<BeaverEngineeringPlantStoreSpec>().Goods.Select(good => new GoodAmount(good.Id, good.Amount));
            OwnStore.Fill(_factory, _goods, decorator, "BeaverEngineering.PlantStore", limits, subject);
            subject.InitializeInventory(decorator);
        }
    }
}
