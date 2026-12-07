using UnityEngine;

namespace Turtinia.Combat.Bullets
{
    [DefaultExecutionOrder(100)]
    public class BulletManager : MonoBehaviour
    {
        public static BulletManager Instance { get; private set; }

        [Header("Capacity")]
        [Tooltip("Hard limit. Bullets fired beyond it are dropped.")]
        [SerializeField, Min(1)] private int _maxBullets = 4000;

        [Header("Player")]
        [Tooltip("Leave empty to find the object tagged Player automatically.")]
        [SerializeField] private Transform _player;
        [SerializeField, Range(0.1f, 1f)] private float _playerHitboxScale = 0.8f;
        [SerializeField] private float _knockbackDistance = 1f;
        [SerializeField] private bool _shouldDestroyBulletsOnInvulHit = true;

        [Header("Level geometry")]
        [SerializeField] private LayerMask _levelMask;
        [Tooltip("Each bullet checks for geometry once every this many frames, to save time.")]
        [SerializeField, Min(1)] private int _wallCheckInterval = 3;

        [Header("Heights")]
        [Tooltip("Height above the ground of chest-height bullets.")]
        [SerializeField] private float _chestHeight = 1.3f;

        private Bullet[] _bullets;
        private int _activeBulletCount;
        private int _totalBulletsFired;
        private bool _hasWarnedAboutCapacity;

        private BulletRenderer _bulletRenderer;
        private PlayerBulletTarget _playerBulletTarget;

        public int ActiveBulletCount => _activeBulletCount;
        public float ChestHeight => _chestHeight;

        public Transform Player
        {
            get
            {
                if (_playerBulletTarget == null) return null;
                _playerBulletTarget.EnsureBound();
                return _playerBulletTarget.PlayerTransform;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("Another BulletManager already exists. Destroying this one.", this);
                Destroy(this);
                return;
            }

            Instance = this;
            _bullets = new Bullet[_maxBullets];
            _bulletRenderer = new BulletRenderer(_maxBullets, gameObject.layer);
            _playerBulletTarget = new PlayerBulletTarget(_player);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            _bulletRenderer?.Release();
        }

        public bool Fire(BulletTypeDefinition bulletType, Vector3 position, Vector3 direction, float speed, float lifetime)
        {
            if (bulletType == null || lifetime <= 0f || _bullets == null) return false;

            if (_activeBulletCount >= _bullets.Length)
            {
                if (!_hasWarnedAboutCapacity)
                {
                    _hasWarnedAboutCapacity = true;
                    Debug.LogWarning($"BulletManager is full ({_bullets.Length} bullets). New bullets are dropped. " +
                                     "Raise Max Bullets or fire fewer.", this);
                }
                return false;
            }

            int bulletTypeIndex = _bulletRenderer.GetTypeIndex(bulletType);
            if (_bulletRenderer[bulletTypeIndex].UsesBoxHitbox)
            {
                direction.y = 0f;
            }
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();

            _bullets[_activeBulletCount++] = new Bullet
            {
                Position = position,
                Direction = direction,
                Speed = speed,
                RemainingLifetime = lifetime,
                BulletTypeIndex = bulletTypeIndex,
                LastWallCheckPosition = position,
                WallCheckFrameOffset = _totalBulletsFired++ % Mathf.Max(1, _wallCheckInterval)
            };
            return true;
        }

        public void ClearAllBullets()
        {
            _activeBulletCount = 0;
        }
        
        public bool AnyBulletWithin(float rangeMetres)
        {
            if (_playerBulletTarget == null) return false;

            _playerBulletTarget.EnsureBound();
            if (!_playerBulletTarget.HasPlayer) return false;

            _playerBulletTarget.RefreshShape(_playerHitboxScale);
            float reachMetres = _playerBulletTarget.HitRadius + rangeMetres;
            for (int bulletIndex = 0; bulletIndex < _activeBulletCount; bulletIndex++)
            {
                if (BulletHitTest.IsWithin(_bullets[bulletIndex], _bulletRenderer[_bullets[bulletIndex].BulletTypeIndex],
                        _playerBulletTarget.AxisX, _playerBulletTarget.AxisZ,
                        _playerBulletTarget.AxisBottomY, _playerBulletTarget.AxisTopY, reachMetres))
                {
                    return true;
                }
            }
            return false;
        }
        
        public int CountBulletsNearPlayer(float rangeMetres, out int totalWithinRange)
        {
            totalWithinRange = 0;
            if (_playerBulletTarget == null) return 0;

            _playerBulletTarget.EnsureBound();
            if (!_playerBulletTarget.HasPlayer) return 0;

            _playerBulletTarget.RefreshShape(_playerHitboxScale);
            float reachMetres = _playerBulletTarget.HitRadius + rangeMetres;
            int newlyWithinCount = 0;
            for (int bulletIndex = 0; bulletIndex < _activeBulletCount; bulletIndex++)
            {
                ref Bullet bullet = ref _bullets[bulletIndex];
                bool isWithin = BulletHitTest.IsWithin(bullet, _bulletRenderer[bullet.BulletTypeIndex],
                    _playerBulletTarget.AxisX, _playerBulletTarget.AxisZ,
                    _playerBulletTarget.AxisBottomY, _playerBulletTarget.AxisTopY, reachMetres);

                if (isWithin)
                {
                    totalWithinRange++;
                    if (!bullet.HasEnteredDodgeRange)
                    {
                        bullet.HasEnteredDodgeRange = true;
                        newlyWithinCount++;
                    }
                }
                else
                {
                    bullet.HasEnteredDodgeRange = false;
                }
            }
            return newlyWithinCount;
        }

        public bool AnyBulletWithin(Vector3 point, float rangeMetres)
        {
            for (int bulletIndex = 0; bulletIndex < _activeBulletCount; bulletIndex++)
            {
                if (BulletHitTest.IsWithin(_bullets[bulletIndex], _bulletRenderer[_bullets[bulletIndex].BulletTypeIndex],
                        point.x, point.z, point.y, point.y, rangeMetres))
                {
                    return true;
                }
            }
            return false;
        }

        private void Update()
        {
            if (_bullets == null) return;

            _playerBulletTarget.EnsureBound();
            if (_activeBulletCount == 0) return;

            float deltaTime = Time.deltaTime;
            bool canHitPlayer = _playerBulletTarget.CanBeHit;
            if (_playerBulletTarget.HasPlayer)
            {
                _playerBulletTarget.RefreshShape(_playerHitboxScale);
            }

            bool shouldCheckWalls = _levelMask.value != 0;
            int wallCheckInterval = Mathf.Max(1, _wallCheckInterval);
            int currentFrame = Time.frameCount;
            bool hasDamagedPlayer = false;
            bool hasCalledTakeDamage = false;

            for (int bulletIndex = _activeBulletCount - 1; bulletIndex >= 0; bulletIndex--)
            {
                ref Bullet bullet = ref _bullets[bulletIndex];
                BulletTypeRuntime bulletType = _bulletRenderer[bullet.BulletTypeIndex];

                bullet.RemainingLifetime -= deltaTime;
                if (bullet.RemainingLifetime <= 0f)
                {
                    RemoveBulletAt(bulletIndex);
                    continue;
                }

                bullet.Position += bullet.Direction * (bullet.Speed * deltaTime);

                if (shouldCheckWalls && (currentFrame + bullet.WallCheckFrameOffset) % wallCheckInterval == 0)
                {
                    bool isBlocked = HitsLevel(bullet, bulletType);
                    bullet.LastWallCheckPosition = bullet.Position;
                    if (isBlocked)
                    {
                        RemoveBulletAt(bulletIndex);
                        continue;
                    }
                }

                if (!canHitPlayer || hasDamagedPlayer) continue;
                if (!BulletHitTest.IsWithin(bullet, bulletType, _playerBulletTarget.AxisX, _playerBulletTarget.AxisZ,
                        _playerBulletTarget.AxisBottomY, _playerBulletTarget.AxisTopY, _playerBulletTarget.HitRadius))
                {
                    continue;
                }

                // The bullet touches the player.
                if (!hasCalledTakeDamage)
                {
                    hasCalledTakeDamage = true;
                    if (_playerBulletTarget.TryDamage(bullet.Direction, _knockbackDistance))
                    {
                        hasDamagedPlayer = true;
                        RemoveBulletAt(bulletIndex);
                        continue;
                    }
                }

                // Player is invulnerable (or dead), deal no damage.
                if (_shouldDestroyBulletsOnInvulHit)
                {
                    RemoveBulletAt(bulletIndex);
                }
            }
        }

        private void LateUpdate()
        {
            if (_activeBulletCount == 0) return;
            _bulletRenderer.Draw(_bullets, _activeBulletCount);
        }

        private void RemoveBulletAt(int bulletIndex)
        {
            _activeBulletCount--;
            if (bulletIndex != _activeBulletCount)
            {
                _bullets[bulletIndex] = _bullets[_activeBulletCount];
            }
        }

        // True when a level collider lies between where the bullet was at its last check and where it is now.
        // A single ray from the centre: very wide bullets can clip a wall corner before they are removed.
        private bool HitsLevel(in Bullet bullet, BulletTypeRuntime bulletType)
        {
            Vector3 movement = bullet.Position - bullet.LastWallCheckPosition;
            float distance = movement.magnitude;
            if (distance < 0.0001f) return false;

            return Physics.Raycast(bullet.LastWallCheckPosition, movement / distance,
                distance + bulletType.WallProbeDistance, _levelMask, QueryTriggerInteraction.Ignore);
        }
    }
}
