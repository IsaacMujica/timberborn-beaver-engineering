using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Timberborn.BaseComponentSystem;
using Timberborn.BlockSystem;
using Timberborn.BlueprintSystem;
using Timberborn.SingletonSystem;
using Timberborn.TickSystem;
using Timberborn.TimbermeshAnimations;
using Timberborn.TimeSystem;
using UnityEngine;

namespace BeaverEngineering
{
    /// <summary>The model of this building has a wheel, a drum or a weight that moves with its work.</summary>
    public sealed record BeaverEngineeringMovingPartsSpec : ComponentSpec
    {
        /// <summary>True: the animation goes from an empty to a full battery. False: it goes round and round.</summary>
        [Serialize] public bool ShowsCharge { get; init; }
    }

    /// <summary>Parts of a battery's model that show its charge. They have no animation, so their wheel can go on turning by itself.</summary>
    public sealed record BeaverEngineeringChargePartsSpec : ComponentSpec
    {
        [Serialize] public ImmutableArray<ChargePartSpec> Parts { get; init; }
    }

    /// <summary>The model is drawn full. This is how an empty one differs, in the axes of the model.</summary>
    public sealed record ChargePartSpec
    {
        [Serialize] public string Name { get; init; }

        [Serialize] public Vector3 EmptyMove { get; init; }

        /// <summary>Degrees around the axis that points at the player from the front.</summary>
        [Serialize] public float EmptyTurn { get; init; }

        [Serialize] public Vector3 EmptySize { get; init; }
    }

    /// <summary>A part of a building that knows how fast its machine runs now: 0 stands still, 1 is full speed.</summary>
    public interface IMachine
    {
        float Pace { get; }
    }

    public sealed class MovingParts : TickableComponent, IAwakableComponent, IFinishedStateListener
    {
        private const float LastPicture = .989f; // the last of the 96 pictures; after it the game would blend back to the first
        private const float SlowestPace = .15f;
        private readonly NonlinearAnimationManager _time;
        private IAnimator _animator;
        private IMachine _machine;
        private StackBattery _battery;
        private readonly EventBus _events;
        private float _pace;

        public MovingParts(NonlinearAnimationManager time, EventBus events)
        {
            _time = time;
            _events = events;
        }

        public void Awake()
        {
            _machine = GetComponent<IMachine>();
            _battery = GetComponent<BeaverEngineeringMovingPartsSpec>().ShowsCharge ? GetComponent<StackBattery>() : null;
            DisableComponent();
        }

        public void OnEnterFinishedState()
        {
            _animator = GetComponentInChildren<IAnimator>(true);
            if (_animator == null) return;
            if (_machine == null && !_battery)
            {
                // Nothing says how fast it runs. The building works all the same, with a model that stands still.
                Debug.LogWarning($"BeaverEngineering: {Name} has moving parts, but no machine that moves them");
                _animator.Enabled = false;
                _animator = null;
                return;
            }

            _events.Register(this);
            EnableComponent();
        }

        public void OnExitFinishedState()
        {
            if (_animator == null) return;
            _events.Unregister(this);
            _animator.Enabled = false;
            DisableComponent();
        }

        public override void Tick()
        {
            if (_battery)
            {
                _animator.SetTime(_animator.AnimationLength * LastPicture * (float)(_battery.Charge / _battery.Capacity));
                return;
            }

            _pace = _machine.Pace;
            _animator.Enabled = _pace > 0;
            SetSpeed();
        }

        /// <summary>A paused game has no ticks, so the wheels have to hear of it.</summary>
        [OnEvent]
        public void OnCurrentSpeedChanged(CurrentSpeedChangedEvent speedChanged)
        {
            if (!_battery) SetSpeed();
        }

        private void SetSpeed() => _animator.Speed = Mathf.Clamp(_pace, SlowestPace, 1.5f) * _time.SpeedMultiplier;
    }

    /// <summary>Water that rises and falls, a spring that tightens, a pointer: placed by the charge, and only when it changed enough to be seen.</summary>
    public sealed class ChargeParts : TickableComponent, IAwakableComponent, IFinishedStateListener
    {
        private const float LeastChange = .002f;
        private readonly List<(Transform Part, Vector3 Place, ChargePartSpec Spec)> _parts = new List<(Transform, Vector3, ChargePartSpec)>();
        private StackBattery _battery;
        private float _shown = -1;

        public void Awake()
        {
            _battery = GetComponent<StackBattery>();
            DisableComponent();
        }

        public void OnEnterFinishedState()
        {
            _parts.Clear();
            foreach (var spec in GetComponent<BeaverEngineeringChargePartsSpec>().Parts)
            {
                foreach (var part in GameObject.GetComponentsInChildren<Transform>(true))
                {
                    if (part.name == spec.Name) _parts.Add((part, part.localPosition, spec));
                }
            }

            _shown = -1;
            Show();
            EnableComponent();
        }

        public void OnExitFinishedState() => DisableComponent();

        public override void Tick() => Show();

        private void Show()
        {
            var charge = (float)(_battery.Charge / _battery.Capacity);
            if (Mathf.Abs(charge - _shown) < LeastChange) return;
            _shown = charge;
            var empty = 1 - charge;
            foreach (var (part, place, spec) in _parts)
            {
                part.localPosition = place + spec.EmptyMove * empty;
                part.localRotation = Quaternion.AngleAxis(spec.EmptyTurn * empty, Vector3.forward);
                part.localScale = Vector3.Lerp(Vector3.one, spec.EmptySize, empty);
            }
        }
    }
}
