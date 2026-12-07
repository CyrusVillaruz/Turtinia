using Turtinia.Interfaces;
using UnityEngine;

namespace Turtinia.Combat
{
    // The player as the BulletManager sees them: found by tag, hitbox capsule axis, and the damage call.
    internal sealed class PlayerBulletTarget
    {
        private const float DAMAGE = 1f;                    // GDD: every enemy or boss projectile deals 1 damage.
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

        // Player hitbox axis (a vertical segment) in world space, refreshed by RefreshShape.
        public float AxisX { get; private set; }
        public float AxisZ { get; private set; }
        public float AxisBottomY { get; private set; }
        public float AxisTopY { get; private set; }
        public float HitRadius { get; private set; }

        // Finds the player if needed and caches the components used for hits. Searches at most twice a second.
        public void EnsureBound()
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

        // GDD: the hitbox is a capsule at 80% of the model, so hitboxScale is 0.8.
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

        // Returns true if the player took the hit. False means the player was invulnerable (or already dead).
        // The call still reaches PlayerHealth when invulnerable, so the existing perfect dodge check keeps working.
        public bool TryDamage(Vector3 hitDirection, float knockbackDistance)
        {
            if (_playerDamageable == null || !_playerDamageable.HasTakenDamage(DAMAGE)) return false;

            _playerKnockbackable?.Knockback(hitDirection, knockbackDistance);
            return true;
        }
    }
}
