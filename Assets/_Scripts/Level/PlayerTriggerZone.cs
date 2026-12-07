using Turtinia.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Turtinia.Level
{
    public class PlayerTriggerZone : MonoBehaviour
    {
        [SerializeField] private PlayerTriggerMode _fireOn = PlayerTriggerMode.OnExit;
        [Tooltip("On Exit: fire only when player leaves on the side the blue arrow points to. " +
                 "Prevents case of stepping in and out the way the player came in.")]
        [SerializeField] private bool _isExitSideChecked = true;
        [SerializeField] private bool _firesOnlyOnce = true;
        [SerializeField] private UnityEvent _onTriggered;
        // TODO: hook event channel to audio for sound effects.
        [SerializeField] private EventChannel _onTriggeredChannel;

        private int _playerColliderCount;
        private bool _hasFired;

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayer(other)) return;

            _playerColliderCount++;
            if (_playerColliderCount == 1 && _fireOn == PlayerTriggerMode.OnEnter)
            {
                Fire();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayer(other) || _playerColliderCount == 0) return;

            _playerColliderCount--;
            if (_playerColliderCount > 0 || _fireOn != PlayerTriggerMode.OnExit) return;
            if (_isExitSideChecked && !IsOnForwardSide(other.transform.position)) return;

            Fire();
        }

        private void OnDisable() => _playerColliderCount = 0;

        private static bool IsPlayer(Collider other) => other.GetComponentInParent<PlayerController>() != null;

        private bool IsOnForwardSide(Vector3 playerPosition)
        {
            Vector3 offsetFromZone = playerPosition - transform.position;
            offsetFromZone.y = 0f;
            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            return Vector3.Dot(offsetFromZone, flatForward) > 0f;
        }

        private void Fire()
        {
            if (_firesOnlyOnce && _hasFired) return;

            _hasFired = true;
            _onTriggered.Invoke();
            if (_onTriggeredChannel)
            {
                _onTriggeredChannel.Invoke(new Empty());
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, transform.forward * 2f);
        }
    }
}
