using System;
using System.Collections;
using Turtinia.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace Turtinia.Player
{
    public class PlayerDodge : MonoBehaviour
    {
        [SerializeField] private ResourceCost[] _resourceCosts;
        [SerializeField] private float _distance = 3f;
        [Tooltip("How long the dash takes, in seconds. A plain dodge gives no invulnerability (GDD); only a dodge inside the PerfectDodge window does.")]
        [FormerlySerializedAs("_iFrameDuration")]
        [SerializeField] private float _dashDuration = 0.15f;
        [SerializeField] private float _cooldown = 0.2f;

        private CharacterController _controller;
        private PlayerController _playerController;
        private ResourceHub _hub;
        private float _nextDodgeTime;

        public event Action OnDodgeStarted;
        public bool IsDodging { get; private set; }
        public float DodgeStartTime { get; private set; }
        public ResourceCost[] Costs => _resourceCosts;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _playerController = GetComponent<PlayerController>();
            _hub = GetComponent<ResourceHub>();
        }

        public void OnDodge(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                TryDodge();
            }
        }

        private void TryDodge()
        {
            if (IsDodging || Time.time < _nextDodgeTime) return;
            if (!_hub.TryConsume(_resourceCosts)) return;

            Vector3 direction = _playerController.MoveDirection;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = transform.forward;
            }

            DodgeStartTime = Time.time;
            OnDodgeStarted?.Invoke();
            StartCoroutine(DodgeRoutine(direction.normalized));
        }

        private IEnumerator DodgeRoutine(Vector3 direction)
        {
            IsDodging = true;
            _playerController.IsMovementLocked = true;
            transform.rotation = Quaternion.LookRotation(direction);

            Vector3 total = direction * _distance;
            float elapsed = 0f;
            while (elapsed < _dashDuration)
            {
                float dt = Mathf.Min(Time.deltaTime, _dashDuration - elapsed);
                _controller.Move(total * (dt / _dashDuration));
                elapsed += dt;
                yield return null;
            }

            EndDodge();
        }

        private void EndDodge()
        {
            IsDodging = false;
            _playerController.IsMovementLocked = false;
            _nextDodgeTime = Time.time + _cooldown;
        }

        private void OnDisable()
        {
            if (IsDodging)
            {
                EndDodge();
            }
        }
    }
}