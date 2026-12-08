using Turtinia.Interfaces;
using UnityEngine;

namespace Turtinia.Combat.Bullets
{
    internal sealed class PlayerBulletTarget
    {
        private const float DAMAGE = 1f;
        private const string PLAYER_TAG = "Player";
        private const float SEARCH_INTERVAL_SECONDS = 0.5f;

        private Transform _player;
        private Transform _playerWithCachedComponents;
        private CharacterController _characterController;
        private IDamageable _playerDamageable;
        private IKnockbackable _playerKnockbackable;
        private float _nextPlayerSearchTime;

        public PlayerBulletTarget(Transform assignedPlayer)
        {
            _player = assignedPlayer;
        }

        public Transform PlayerTransform => _player;
        public bool HasPlayer => _player != null;
        public bool CanBeHit => _player != null && _playerDamageable != null;
        public float AxisX { get; private set; }
        public float AxisZ { get; private set; }
        public float AxisBottomY { get; private set; }
        public float AxisTopY { get; private set; }
        public float HitRadius { get; private set; }

        public void CachePlayer()
        {
            if (_player == null)
            {
                _playerWithCachedComponents = null;
                if (Time.unscaledTime < _nextPlayerSearchTime) return;
                _nextPlayerSearchTime = Time.unscaledTime + SEARCH_INTERVAL_SECONDS;

                GameObject taggedPlayer = GameObject.FindGameObjectWithTag(PLAYER_TAG);
                if (taggedPlayer == null) return;
                _player = taggedPlayer.transform;
            }

            if (_player != _playerWithCachedComponents)
            {
                _playerWithCachedComponents = _player;
                _player.TryGetComponent(out _characterController);
                _playerDamageable = _player.GetComponentInParent<IDamageable>();
                _playerKnockbackable = _player.GetComponentInParent<IKnockbackable>();
            }
        }

        public void RefreshShape(float hitboxScale)
        {
            Vector3 capsuleCenter;
            float capsuleRadius;
            float capsuleHeight;
            if (_characterController != null)
            {
                capsuleCenter = _player.TransformPoint(_characterController.center);
                capsuleRadius = _characterController.radius;
                capsuleHeight = _characterController.height;
            }
            else
            {
                capsuleCenter = _player.position;
                capsuleRadius = 0.5f;
                capsuleHeight = 2f;
            }

            capsuleRadius *= hitboxScale;
            capsuleHeight *= hitboxScale;
            float halfAxisLength = Mathf.Max(0f, capsuleHeight * 0.5f - capsuleRadius);

            AxisX = capsuleCenter.x;
            AxisZ = capsuleCenter.z;
            AxisBottomY = capsuleCenter.y - halfAxisLength;
            AxisTopY = capsuleCenter.y + halfAxisLength;
            HitRadius = capsuleRadius;
        }

        public bool TryDamage(Vector3 hitDirection, float knockbackDistance)
        {
            if (_playerDamageable == null || !_playerDamageable.HasTakenDamage(DAMAGE)) return false;

            _playerKnockbackable?.Knockback(hitDirection, knockbackDistance);
            return true;
        }
    }
}
