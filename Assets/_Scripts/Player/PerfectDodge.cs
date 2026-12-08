using System;
using Turtinia.Combat;
using Turtinia.Combat.Bullets;
using Turtinia.Events;
using Turtinia.Interfaces;
using UnityEngine;

namespace Turtinia.Player
{
    public class PerfectDodge : MonoBehaviour
    {
        [Tooltip("A projectile this close opens the window, in units.")]
        [SerializeField] private float _triggerRange = 5f;
        [Tooltip("How long the window stays open in seconds.")]
        [SerializeField] private float _window = 0.15f;
        [SerializeField, Range(0f, 1f)] private float _refundFraction = 1f;
        [Tooltip("Invulnerability granted by a successful dodge, in seconds.")]
        [SerializeField] private float _successInvulnerabilitySeconds = 1f;

        // TODO: Create perfect dodge channel for VFX when performing a perfect dodge.
        // [SerializeField] private EventChannel _onPerfectDodge;

        private PlayerDodge _dodge;
        private PlayerHealth _health;
        private ResourceHub _hub;
        private bool _wasBulletInRange;
        private float _windowEndsAt = float.NegativeInfinity;
        private float _windowOpenedAt = float.NegativeInfinity;

        public event Action OnPerfectDodge;

        public bool IsBulletInRange => _wasBulletInRange;
        public bool IsWindowOpen => Time.time <= _windowEndsAt;
        public float WindowSecondsLeft => Mathf.Max(0f, _windowEndsAt - Time.time);
        public float LastWindowOpenedTime => _windowOpenedAt;

        private void Awake()
        {
            _dodge = GetComponent<PlayerDodge>();
            _health = GetComponent<PlayerHealth>();
            _hub = GetComponent<ResourceHub>();
        }

        private void OnEnable()
        {
            _dodge.OnDodgeStarted += OnDodgeStarted;
        }

        private void OnDisable()
        {
            _dodge.OnDodgeStarted -= OnDodgeStarted;
            _wasBulletInRange = false;
            _windowEndsAt = float.NegativeInfinity;
        }

        private void Update()
        {
            BulletManager bulletManager = BulletManager.Instance;
            if (bulletManager == null)
            {
                _wasBulletInRange = false;
                return;
            }

            int newBulletCount = bulletManager.CountBulletsNearPlayer(_triggerRange, out int bulletsInRangeCount);
            if (newBulletCount > 0)
            {
                _windowOpenedAt = Time.time;
                _windowEndsAt = Time.time + _window;
            }
            _wasBulletInRange = bulletsInRangeCount > 0;
        }

        private void OnDodgeStarted()
        {
            if (Time.time > _windowEndsAt) return;

            _windowEndsAt = float.NegativeInfinity;
            foreach (ResourceCost cost in _dodge.Costs)
            {
                if (_hub.TryGet(cost.Type, out IResource pool))
                {
                    pool.Restore(cost.Amount * _refundFraction);
                }
            }

            _health.GrantInvulnerability(_successInvulnerabilitySeconds);
            OnPerfectDodge?.Invoke();
            // if (_onPerfectDodge != null)
            // {
            //     _onPerfectDodge.Invoke(new Empty());
            // }
        }
    }
}
