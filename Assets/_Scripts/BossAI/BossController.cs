using System;
using Turtinia.Combat.Bullets;
using UnityEngine;

namespace Turtinia.BossAI
{
    [RequireComponent(typeof(BossHealth), typeof(BossMovement))]
    public class BossController : MonoBehaviour
    {
        [SerializeField] private BossDefinition _definition;

        [Tooltip("Fires emissions with an empty emitter ID. Found on this object if left empty.")]
        [SerializeField] private PatternRunner _bodyRunner;
        [SerializeField] private Transform _target;
        [SerializeField, Min(0f)] private float _turnSpeedDegreesPerSecond = 360f;
        
        // TODO: Move trigger for boss fight to end of a Dialogue via Dialogue System.
        [SerializeField] private bool _shouldBeginOnStart = true;

        [SerializeField] private EventChannel _onBossDefeated;

        private BossHealth _health;
        private BossMovement _movement;
        private bool _isReady;

        private BossPatternPlayer _patternPlayer;
        private readonly BossAttackSelector _attackSelector = new();

        private BossState _state = BossState.Idle;
        private float _stateElapsedSeconds;
        private BossAttack _currentAttack;
        private Vector3 _repositionDestination;
        private Transform _resolvedTarget;
        private bool _hasWarnedAboutNoAttacks;

        public BossState State => _state;
        public BossAttack CurrentAttack => _currentAttack;
        public float StateElapsedSeconds => _stateElapsedSeconds;
        public int ActiveSubPhaseIndex => _attackSelector.ActiveSubPhaseIndex;
        public BossDefinition Definition => _definition;
        public BossHealth Health => _health;

        public event Action<BossState> OnStateChanged;
        public event Action<BossAttack> OnAttackStarted;
        public event Action<int> OnSubPhaseChanged;

        // Reference for HUD UI to find without using direct reference.
        public static BossController Current { get; private set; }
        public static event Action<BossController> OnEncounterStarted;
        public static event Action<BossController> OnEncounterEnded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            OnEncounterStarted = null;
            OnEncounterEnded = null;
        }

        private Transform Target
        {
            get
            {
                if (_target != null) return _target;
                if (_resolvedTarget == null && BulletManager.Instance != null)
                {
                    _resolvedTarget = BulletManager.Instance.Player;
                }
                return _resolvedTarget;
            }
        }

        private void Awake()
        {
            _health = GetComponent<BossHealth>();
            _movement = GetComponent<BossMovement>();

            if (_bodyRunner == null)
            {
                TryGetComponent(out _bodyRunner);
            }

            if (_definition == null || _definition.HealthBarCount == 0)
            {
                Debug.LogError("BossController: assign a Boss Definition with at least one health bar.", this);
                enabled = false;
                return;
            }

            if (_onBossDefeated == null)
            {
                Debug.LogWarning("BossController: no On Boss Defeated channel is assigned.", this);
            }

            _patternPlayer = new BossPatternPlayer(this, _bodyRunner);
            _health.Initialize(_definition);
            _health.SetInvulnerable(true);
            _isReady = true;
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.OnBarDepleted += HandleBarDepleted;
                _health.OnHealthChanged += HandleHealthChanged;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnBarDepleted -= HandleBarDepleted;
                _health.OnHealthChanged -= HandleHealthChanged;
            }
            ReleaseCurrent();
        }

        private void Start()
        {
            if (_shouldBeginOnStart)
            {
                BeginEncounter();
            }
        }

        public void BeginEncounter()
        {
            if (!_isReady || _state != BossState.Idle) return;

            PrepareForNewAttackCycle();
            EnterState(BossState.Intro);

            Current = this;
            OnEncounterStarted?.Invoke(this);
        }
        
        // TODO: hook to the Retry system when it's implemented.
        public void ResetEncounterKeepingHealth()
        {
            if (!_isReady || _state == BossState.Idle || _state == BossState.Defeated) return;

            if (_health.IsDepleted && _health.HasNextBar)
            {
                _health.AdvanceToNextPhase();
            }

            PrepareForNewAttackCycle();
            _movement.SnapTo(_movement.OriginPosition);
            EnterState(BossState.Intro);
        }

        private void Update()
        {
            if (_state == BossState.Idle || _state == BossState.Defeated) return;

            _movement.FaceTarget(Target, _turnSpeedDegreesPerSecond);
            _stateElapsedSeconds += Time.deltaTime;

            switch (_state)
            {
                case BossState.Intro:
                    if (_stateElapsedSeconds >= _definition.IntroSeconds)
                    {
                        _health.SetInvulnerable(false);
                        BeginNextAttack();
                    }
                    break;

                case BossState.Reposition:
                    UpdateReposition();
                    break;

                case BossState.Telegraph:
                    if (_stateElapsedSeconds >= _definition.TelegraphSeconds)
                    {
                        StartFiring();
                    }
                    break;

                case BossState.Firing:
                    if (_stateElapsedSeconds >= _definition.FiringSeconds)
                    {
                        StartCooldown();
                    }
                    break;

                case BossState.Cooldown:
                    if (_stateElapsedSeconds >= _definition.CooldownSeconds)
                    {
                        BeginNextAttack();
                    }
                    break;

                case BossState.PhaseChange:
                    UpdateBarChange();
                    break;

                case BossState.ThresholdChange:
                    if (_stateElapsedSeconds >= _definition.ThresholdChangeSeconds)
                    {
                        BeginNextAttack();
                    }
                    break;
            }
        }

        private void BeginNextAttack()
        {
            _currentAttack = _attackSelector.PickNext(_health.CurrentBar, _health.HealthFraction,
                out bool hasSubPhaseChanged, out bool hasRangeChanged);

            if (hasSubPhaseChanged)
            {
                OnSubPhaseChanged?.Invoke(_attackSelector.ActiveSubPhaseIndex);
            }

            if (_currentAttack == null)
            {
                if (!_hasWarnedAboutNoAttacks)
                {
                    _hasWarnedAboutNoAttacks = true;
                    Debug.LogWarning($"BossController: no attack with a pattern in health bar {_health.BarIndex + 1} " +
                                     $"of {_definition.name}. The boss will idle.", this);
                }
                EnterState(BossState.Cooldown);
                return;
            }

            if (hasRangeChanged)
            {
                _repositionDestination = ComputeRangeDestination(_currentAttack.RangeTier);
                EnterState(BossState.Reposition);
            }
            else
            {
                BeginTelegraph();
            }
        }

        private void UpdateReposition()
        {
            _movement.MoveToward(_repositionDestination, _definition.RepositionSpeed);

            bool hasWaitedMinimum = _stateElapsedSeconds >= _definition.RangeChangeExtraDelaySeconds;
            bool isInRange = Target == null ||
                             BossDefinition.IsWithinRange(_currentAttack.RangeTier, _movement.GetFlatDistanceTo(Target.position));
            bool hasRunOutOfTime = _stateElapsedSeconds >= _definition.MaxRepositionSeconds;

            if ((hasWaitedMinimum && isInRange) || hasRunOutOfTime)
            {
                BeginTelegraph();
            }
        }

        private void BeginTelegraph()
        {
            EnterState(BossState.Telegraph);
            _patternPlayer.BeginTelegraph(_currentAttack, _definition.TelegraphSeconds);

            OnAttackStarted?.Invoke(_currentAttack);
        }

        private void StartFiring()
        {
            EnterState(BossState.Firing);
            _patternPlayer.StartFiring();
        }

        private void StartCooldown()
        {
            _patternPlayer.StopAll();
            EnterState(BossState.Cooldown);
        }

        private void HandleHealthChanged(float currentHealth, float maxHealth)
        {
            bool isInAttackCycle = _state == BossState.Reposition || _state == BossState.Telegraph ||
                                   _state == BossState.Firing || _state == BossState.Cooldown;
            if (!isInAttackCycle || _health.IsDepleted) return;

            if (!_attackSelector.HasReachedNewSubPhase(_health.CurrentBar, _health.HealthFraction)) return;

            _patternPlayer.StopAll();
            ClearAllBullets();
            EnterState(BossState.ThresholdChange);
        }

        private void HandleBarDepleted()
        {
            _patternPlayer.StopAll();
            ClearAllBullets();
            _health.SetInvulnerable(true);

            if (_health.HasNextBar)
            {
                EnterState(BossState.PhaseChange);
            }
            else
            {
                EnterState(BossState.Defeated);
                ReleaseCurrent();
                if (_onBossDefeated != null)
                {
                    _onBossDefeated.Invoke(new Empty());
                }
            }
        }

        private void UpdateBarChange()
        {
            _movement.MoveToward(_movement.OriginPosition, _definition.ReturnSpeed);
            if (_stateElapsedSeconds < _definition.PhaseChangeInvulSeconds) return;

            _movement.SnapTo(_movement.OriginPosition);
            _health.AdvanceToNextPhase();
            _health.SetInvulnerable(false);

            ResetAttackProgress();
            BeginNextAttack();
        }

        private void ReleaseCurrent()
        {
            if (Current != this) return;

            Current = null;
            OnEncounterEnded?.Invoke(this);
        }

        private void PrepareForNewAttackCycle()
        {
            _patternPlayer.StopAll();
            ClearAllBullets();
            ResetAttackProgress();
            _health.SetInvulnerable(true);
        }

        private void ResetAttackProgress()
        {
            _currentAttack = null;
            _attackSelector.Reset();
        }

        private void EnterState(BossState newState)
        {
            _state = newState;
            _stateElapsedSeconds = 0f;
            OnStateChanged?.Invoke(newState);
        }

        private static void ClearAllBullets()
        {
            if (BulletManager.Instance != null)
            {
                BulletManager.Instance.ClearAllBullets();
            }
        }

        private Vector3 ComputeRangeDestination(BossRangeTier tier)
        {
            Transform target = Target;
            if (target == null) return transform.position;

            return _movement.GetPointAtDistanceFrom(target.position, _definition.GetPreferredDistance(tier));
        }
    }
}
