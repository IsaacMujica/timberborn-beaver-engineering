using System;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.MechanicalSystem;
using Timberborn.Persistence;
using Timberborn.WorldPersistence;

namespace BeaverEngineering
{
    /// <summary>Stores a fixed amount of power. The charge is kept in this building, so it is saved here and is lost when it is removed.</summary>
    public sealed class StackBattery : BaseComponent, IAwakableComponent, IFinishedStateListener, IPersistentEntity, IBattery, IMachine
    {
        private static readonly ComponentKey StackBatteryKey = new ComponentKey("BeaverEngineering.StackBattery");
        private static readonly PropertyKey<float> ChargeKey = new PropertyKey<float>("Charge");
        private MechanicalNode _node;
        private BeaverEngineeringStackBatterySpec _spec;
        private double _charge;
        private double _chargeBefore;

        public double Charge => _charge;

        /// <summary>Its wheel turns while power goes in or comes out. Asked once a tick.</summary>
        public float Pace
        {
            get
            {
                var moved = Math.Abs(_charge - _chargeBefore) > .01;
                _chargeBefore = _charge;
                return moved ? 1 : 0;
            }
        }

        public int Capacity => _spec.Capacity;

        public bool IsFinished { get; private set; }

        public MechanicalGraph Grid => _node.Graph;

        public void Awake()
        {
            _node = GetComponent<MechanicalNode>();
            _spec = GetComponent<BeaverEngineeringStackBatterySpec>();
        }

        public void OnEnterFinishedState()
        {
            IsFinished = true;
            _node.SetNominalBatteryCapacity(_spec.Capacity);
            Report();
        }

        public void OnExitFinishedState() => IsFinished = false;

        public void ModifyCharge(float chargeDelta)
        {
            _charge = Math.Clamp(_charge + chargeDelta, 0, _spec.Capacity);
            Report();
        }

        public void Save(IEntitySaver entitySaver)
        {
            if (_charge > 0) entitySaver.GetComponent(StackBatteryKey).Set(ChargeKey, (float)_charge);
        }

        public void Load(IEntityLoader entityLoader)
        {
            if (entityLoader.TryGetComponent(StackBatteryKey, out var loader)) _charge = Math.Clamp(loader.Get(ChargeKey), 0, _spec.Capacity);
        }

        private void Report() => _node.SetNominalBatteryCharge((int)Math.Ceiling(_charge));
    }
}
