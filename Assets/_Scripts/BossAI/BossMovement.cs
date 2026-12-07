using UnityEngine;

namespace Turtinia.BossAI
{
    public class BossMovement : MonoBehaviour
    {
        private const float ARRIVAL_TOLERANCE_METRES = 0.1f;
        private const float MIN_DIRECTION_SQUARED = 0.0001f;

        [Tooltip("Where the boss returns to on phase change. Must not be a child of the boss. Leave empty to use the position the boss starts at.")]
        [SerializeField] private Transform _originPoint;

        [Tooltip("Keeps the boss inside the arena. Leave empty for no limit.")]
        [SerializeField] private Transform _arenaCenter;
        [SerializeField, Min(0f)] private float _arenaRadius = 30f;

        public Vector3 OriginPosition { get; private set; }

        private void Awake()
        {
            OriginPosition = _originPoint != null ? _originPoint.position : transform.position;
        }

        public void MoveToward(Vector3 destination, float speedMetresPerSecond)
        {
            Vector3 position = transform.position;
            Vector3 flatDestination = new(destination.x, position.y, destination.z);
            Vector3 newPosition = Vector3.MoveTowards(position, flatDestination, speedMetresPerSecond * Time.deltaTime);
            transform.position = ClampToArena(newPosition);
        }

        public bool HasReached(Vector3 destination)
        {
            Vector3 offset = destination - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= ARRIVAL_TOLERANCE_METRES * ARRIVAL_TOLERANCE_METRES;
        }

        public void SnapTo(Vector3 destination)
        {
            transform.position = new Vector3(destination.x, transform.position.y, destination.z);
        }

        public void FaceTarget(Transform target, float turnSpeedDegreesPerSecond)
        {
            if (target == null) return;

            Vector3 directionToTarget = target.position - transform.position;
            directionToTarget.y = 0f;
            if (directionToTarget.sqrMagnitude < MIN_DIRECTION_SQUARED) return;

            Quaternion targetRotation = Quaternion.LookRotation(directionToTarget, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation,
                turnSpeedDegreesPerSecond * Time.deltaTime);
        }

        public Vector3 GetPointAtDistanceFrom(Vector3 anchorPosition, float distanceMetres)
        {
            Vector3 awayFromAnchor = transform.position - anchorPosition;
            awayFromAnchor.y = 0f;
            if (awayFromAnchor.sqrMagnitude < MIN_DIRECTION_SQUARED)
            {
                awayFromAnchor = -transform.forward;
                awayFromAnchor.y = 0f;
            }
            awayFromAnchor.Normalize();

            Vector3 point = anchorPosition + awayFromAnchor * distanceMetres;
            point.y = transform.position.y;
            return ClampToArena(point);
        }

        public float GetFlatDistanceTo(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        public Vector3 ClampToArena(Vector3 position)
        {
            if (_arenaCenter == null || _arenaRadius <= 0f) return position;

            Vector3 centerPosition = _arenaCenter.position;
            Vector3 offsetFromCenter = position - centerPosition;
            offsetFromCenter.y = 0f;
            if (offsetFromCenter.sqrMagnitude <= _arenaRadius * _arenaRadius) return position;

            Vector3 clampedOffset = offsetFromCenter.normalized * _arenaRadius;
            return new Vector3(centerPosition.x + clampedOffset.x, position.y, centerPosition.z + clampedOffset.z);
        }
    }
}
