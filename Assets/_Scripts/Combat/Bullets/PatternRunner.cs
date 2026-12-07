using System.Collections;
using UnityEngine;

namespace Turtinia.Combat.Bullets
{
    public class PatternRunner : MonoBehaviour
    {
        private const float MIN_BURST_INTERVAL = 0.02f;
        private const int MAX_BURSTS_PER_FRAME = 4;

        [Tooltip("Where bullets come from. Defaults to this transform.")]
        [SerializeField] private Transform _muzzle;

        [Tooltip("What AtPlayer patterns aim at. Defaults to the player found by the BulletManager.")]
        [SerializeField] private Transform _aimTarget;

        [Tooltip("Height of this object's pivot above the ground, in metres. 0 if the pivot is at the feet, " +
                 "about 1 if it is at the centre of a 2 m tall body.")]
        [SerializeField, Min(0f)] private float _pivotHeightAboveGround;

        [Tooltip("The pattern an enemy fires when its behaviour tree uses the Fire Attack Pattern node.")]
        [SerializeField] private PatternDefinition _attackPattern;

        [Tooltip("Draws the warning shape before a pattern fires. Found on this object automatically if left empty.")]
        [SerializeField] private PatternIndicator _indicator;

        [Header("Testing")]
        [Tooltip("If set, this pattern plays as soon as the scene starts.")]
        [SerializeField] private PatternDefinition _autoPlayPattern;
        [SerializeField, Min(0f)] private float _autoPlayTelegraphSeconds = 1f;
        [SerializeField, Min(0.1f)] private float _autoPlayFiringSeconds = 5f;
        [SerializeField, Min(0f)] private float _autoPlayCooldownSeconds = 3f;
        [Tooltip("Repeat warning, firing and cooldown forever. If off, pattern fires forever after one warning.")]
        [SerializeField] private bool _repeatAutoPlay = true;

        private PatternDefinition _activePattern;
        private PatternDefinition _patternWaitingForTelegraph;
        private float _telegraphSecondsLeft;
        private float _secondsUntilNextBurst;
        private int _burstsFiredCount;

        private PatternDefinition _lockedPattern;
        private float _lockedAimAngle;
        private bool _hasLockedAim;

        private bool _hasWarnedAboutManager;

        public bool IsPlaying => _activePattern != null;
        public bool IsTelegraphing => _patternWaitingForTelegraph != null;
        public PatternDefinition ActivePattern => _activePattern;
        public PatternDefinition AttackPattern => _attackPattern;

        private Transform MuzzleTransform => _muzzle != null ? _muzzle : transform;

        private void Awake()
        {
            if (_indicator == null)
            {
                TryGetComponent(out _indicator);
            }
        }

        private void Start()
        {
            if (_autoPlayPattern != null)
            {
                StartCoroutine(AutoPlayRoutine());
            }
        }

        private void OnDisable()
        {
            StopPattern();
        }
        
        public void SetAimTarget(Transform aimTarget)
        {
            _aimTarget = aimTarget;
        }

        public void BeginTelegraph(PatternDefinition pattern, float seconds)
        {
            if (pattern == null || pattern.BulletType == null) return;

            _lockedPattern = pattern;
            _lockedAimAngle = ComputeAimAngle(pattern, BulletManager.Instance);
            _hasLockedAim = true;

            if (_indicator != null)
            {
                _indicator.Show(pattern, MuzzleTransform, _pivotHeightAboveGround, _lockedAimAngle, seconds);
            }
        }

        public void PlayWithTelegraph(PatternDefinition pattern, float telegraphSeconds)
        {
            StopPattern();
            if (pattern == null) return;

            if (telegraphSeconds <= 0f)
            {
                PlayPattern(pattern);
                return;
            }

            BeginTelegraph(pattern, telegraphSeconds);
            _patternWaitingForTelegraph = pattern;
            _telegraphSecondsLeft = telegraphSeconds;
        }

        public void PlayPattern(PatternDefinition pattern)
        {
            if (pattern == null)
            {
                StopPattern();
                return;
            }

            _patternWaitingForTelegraph = null;
            _activePattern = pattern;
            _secondsUntilNextBurst = 0f;
            _burstsFiredCount = 0;

            if (_indicator != null)
            {
                _indicator.Hide();
            }
        }

        public void StopPattern()
        {
            _activePattern = null;
            _patternWaitingForTelegraph = null;
            _hasLockedAim = false;

            if (_indicator != null)
            {
                _indicator.Hide();
            }
        }

        private void Update()
        {
            if (_patternWaitingForTelegraph != null)
            {
                _telegraphSecondsLeft -= Time.deltaTime;
                if (_telegraphSecondsLeft <= 0f)
                {
                    PlayPattern(_patternWaitingForTelegraph);
                }
                return;
            }

            if (_activePattern == null) return;

            _secondsUntilNextBurst -= Time.deltaTime;

            int burstsFiredThisFrame = 0;
            while (_secondsUntilNextBurst <= 0f && burstsFiredThisFrame < MAX_BURSTS_PER_FRAME)
            {
                FireBurst(_activePattern);
                burstsFiredThisFrame++;
                _secondsUntilNextBurst += Mathf.Max(_activePattern.BurstInterval, MIN_BURST_INTERVAL);
            }

            if (_secondsUntilNextBurst < 0f)
            {
                _secondsUntilNextBurst = 0f;
            }
        }

        public void FireBurst(PatternDefinition pattern)
        {
            if (pattern == null || pattern.BulletType == null) return;

            BulletManager manager = BulletManager.Instance;
            if (manager == null)
            {
                if (!_hasWarnedAboutManager)
                {
                    _hasWarnedAboutManager = true;
                    Debug.LogWarning("PatternRunner: no BulletManager in the scene, so nothing can be fired.", this);
                }
                return;
            }

            Vector3 muzzlePosition = MuzzleTransform.position;
            float groundHeightY = muzzlePosition.y - _pivotHeightAboveGround;
            float bulletHeightY = pattern.SpawnHeight == PatternHeight.Chest
                ? groundHeightY + manager.ChestHeight
                : groundHeightY + pattern.BulletType.Size.y * 0.5f;

            // Use the aim locked by the warning if there is one, so the burst goes where the indicator showed.
            float aimAngle = _hasLockedAim && _lockedPattern == pattern
                ? _lockedAimAngle
                : ComputeAimAngle(pattern, manager);
            _hasLockedAim = false;

            float baseAngle = aimAngle + _burstsFiredCount * pattern.AngleStepPerBurst;

            int bulletCount = Mathf.Max(1, pattern.BulletsPerBurst);
            for (int bulletIndex = 0; bulletIndex < bulletCount; bulletIndex++)
            {
                Vector3 direction;
                Vector3 spawnPosition = new(muzzlePosition.x, bulletHeightY, muzzlePosition.z);

                if (pattern.BurstLayout == PatternLayout.Angular)
                {
                    direction = AngleToDirection(baseAngle + pattern.GetAngleOffset(bulletIndex));
                    spawnPosition += direction * pattern.SpawnRadius;
                }
                else
                {
                    direction = AngleToDirection(baseAngle);
                    Vector3 rightDirection = new(direction.z, 0f, -direction.x);
                    spawnPosition += direction * pattern.SpawnRadius + rightDirection * pattern.GetSidewaysOffset(bulletIndex);
                }

                manager.Fire(pattern.BulletType, spawnPosition, direction, pattern.BulletSpeed, pattern.BulletLifetime);
            }

            _burstsFiredCount++;
        }

        private IEnumerator AutoPlayRoutine()
        {
            while (true)
            {
                PlayWithTelegraph(_autoPlayPattern, _autoPlayTelegraphSeconds);
                if (!_repeatAutoPlay) yield break;

                yield return new WaitForSeconds(_autoPlayTelegraphSeconds + _autoPlayFiringSeconds);
                StopPattern();
                yield return new WaitForSeconds(_autoPlayCooldownSeconds);
            }
        }
        
        private float ComputeAimAngle(PatternDefinition pattern, BulletManager manager)
        {
            float aimAngle = pattern.StartAngle;

            if (pattern.AimMode == PatternAim.AtPlayer)
            {
                aimAngle += BearingToTarget(manager);
            }
            if (pattern.InaccuracyDegrees > 0f)
            {
                aimAngle += Random.Range(-pattern.InaccuracyDegrees, pattern.InaccuracyDegrees);
            }
            return aimAngle;
        }

        private float BearingToTarget(BulletManager manager)
        {
            Transform muzzle = MuzzleTransform;
            Transform target = _aimTarget;
            if (target == null && manager != null)
            {
                target = manager.Player;
            }
            if (target == null)
            {
                return muzzle.eulerAngles.y;
            }

            Vector3 vectorToTarget = target.position - muzzle.position;
            if (vectorToTarget.x * vectorToTarget.x + vectorToTarget.z * vectorToTarget.z < 0.0001f)
            {
                return muzzle.eulerAngles.y;
            }
            return Mathf.Atan2(vectorToTarget.x, vectorToTarget.z) * Mathf.Rad2Deg;
        }

        private static Vector3 AngleToDirection(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }
    }
}
