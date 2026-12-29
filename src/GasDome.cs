using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.Persistence;
using Timberborn.WorldPersistence;

namespace BeaverEngineering
{
    /// <summary>
    /// The game fixes a building's fuel stock in its template, so the dome can't make it larger. It keeps gas instead:
    /// the generator below makes more than it needs while it has food, and lives on the dome when its food has run out.
    /// </summary>
    public sealed class GasDome : BaseComponent, IAwakableComponent, IPersistentEntity
    {
        private static readonly ComponentKey GasDomeKey = new ComponentKey("BeaverEngineering.GasDome");
        private static readonly PropertyKey<float> GasKey = new PropertyKey<float>("Gas");
        private double _gas;

        public int Capacity { get; private set; }

        /// <summary>Horsepower hours.</summary>
        public double Gas => _gas;

        public double Room => Capacity - _gas;

        public void Awake() => Capacity = GetComponent<BeaverEngineeringGasDomeSpec>().Capacity;

        internal void Change(double amount) => _gas = Math.Clamp(_gas + amount, 0, Capacity);

        public void Save(IEntitySaver entitySaver)
        {
            if (_gas > 0) entitySaver.GetComponent(GasDomeKey).Set(GasKey, (float)_gas);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (entityLoader.TryGetComponent(GasDomeKey, out var loader)) _gas = Math.Clamp(loader.Get(GasKey), 0, Capacity);
        }
    }
}
