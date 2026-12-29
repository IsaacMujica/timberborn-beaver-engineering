using System;
using System.Collections.Generic;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.EntitySystem;
using Timberborn.MechanicalSystem;
using Timberborn.TickSystem;
using Timberborn.WaterSystem;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>The stock water wheel reads only the lowest level, and the stock dam has one height for all its tiles, so this section does both itself.</summary>
    public sealed class DamWheel : TickableComponent, IRegisteredComponent, IAwakableComponent, IFinishedStateListener, IFinishedPostLoadStateListener, IMachine
    {
        private readonly IWaterService _water;
        private readonly IThreadSafeWaterMap _map;
        private readonly List<Vector3Int> _walls = new List<Vector3Int>();
        private readonly List<Vector3Int> _flows = new List<Vector3Int>();
        private BlockObject _blockObject;
        private MechanicalNode _node;
        private BeaverEngineeringDamWheelSpec _spec;
        private Vector2 _direction;

        public DamWheel(IWaterService water, IThreadSafeWaterMap map)
        {
            _water = water;
            _map = map;
        }

        /// <summary>Average flow over the wheel, in cubic metres per second.</summary>
        public float Flow { get; private set; }

        public float Pace => Flow;

        public void Awake()
        {
            _blockObject = GetComponent<BlockObject>();
            _node = GetComponent<MechanicalNode>();
            _spec = GetComponent<BeaverEngineeringDamWheelSpec>();
            DisableComponent();
        }

        public void OnEnterFinishedState()
        {
            var along = _blockObject.TransformCoordinates(new Vector3Int(0, 1, 0)) - _blockObject.TransformCoordinates(Vector3Int.zero);
            _direction = new Vector2(along.x, along.y);
            foreach (var cell in _spec.FlowCells) _flows.Add(_blockObject.TransformCoordinates(cell));
            foreach (var cell in _spec.WallCells)
            {
                var place = _blockObject.TransformCoordinates(cell);
                _walls.Add(place);
                _water.AddFullObstacle(place);
            }

            _node.SetOutputMultiplier(0);
        }

        public void OnExitFinishedState()
        {
            foreach (var place in _walls) _water.RemoveFullObstacle(place);
            _walls.Clear();
            _flows.Clear();
        }

        public void OnEnterFinishedPostLoadState() => EnableComponent();

        public void OnExitFinishedPostLoadState() => DisableComponent();

        public override void Tick()
        {
            var sum = 0f;
            foreach (var cell in _flows)
            {
                if (!_map.CellIsUnderwater(cell)) continue;
                var flow = Vector2.Dot(_map.WaterFlowDirection(cell), _direction);
                if (Math.Abs(flow) > _spec.LeastFlow) sum += flow;
            }

            Flow = Math.Abs(sum / _flows.Count);
            _node.SetOutputMultiplier(Flow);
        }
    }
}
