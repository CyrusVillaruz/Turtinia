using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Turtinia.Puzzles
{
    public class GatewayPuzzle : MonoBehaviour
    {
        [SerializeField] private PuzzleMode _mode = PuzzleMode.Sequential;
        [Tooltip("Sequential: the order the orbs must be destroyed in. " +
                 "Non-sequential: any order.")]
        [SerializeField] private GatewayOrb[] _orbs;
        [Tooltip("Sequential only: seconds between a wrong hit and the orbs coming back")]
        [SerializeField, Min(0f)] private float _wrongOrderResetDelaySeconds = 1f;
        [SerializeField] private UnityEvent _onSolved;
        [Tooltip("Raised on a wrong hit in a sequential puzzle. For a buzzer sound or effect.")]
        [SerializeField] private UnityEvent _onWrongOrder;
        
        // TODO: hook to audio for sound effects.
        [SerializeField] private EventChannel _onSolvedChannel;

        private int _nextOrbIndex;
        private bool _isResetting;

        public bool IsSolved { get; private set; }

        public event Action OnSolved;

        private void Awake()
        {
            if (_orbs == null || _orbs.Length == 0)
            {
                Debug.LogWarning("GatewayPuzzle: no orbs assigned.", this);
                _orbs = Array.Empty<GatewayOrb>();
            }

            for (int orbIndex = 0; orbIndex < _orbs.Length; orbIndex++)
            {
                if (_orbs[orbIndex] == null)
                {
                    Debug.LogWarning($"GatewayPuzzle: orb {orbIndex} is missing.", this);
                    continue;
                }

                if (_mode == PuzzleMode.Sequential)
                {
                    _orbs[orbIndex].ShowOrderNumber(orbIndex + 1);
                }
                else
                {
                    _orbs[orbIndex].HideOrderNumber();
                }
            }
        }

        private void OnEnable()
        {
            foreach (GatewayOrb orb in _orbs)
            {
                if (orb != null)
                {
                    orb.OnOrbDestroyed += HandleOrbDestroyed;
                }
            }
        }

        private void OnDisable()
        {
            foreach (GatewayOrb orb in _orbs)
            {
                if (orb != null)
                {
                    orb.OnOrbDestroyed -= HandleOrbDestroyed;
                }
            }
            StopAllCoroutines();
            _isResetting = false;
        }

        private void HandleOrbDestroyed(GatewayOrb orb)
        {
            if (IsSolved || _isResetting) return;

            if (_mode == PuzzleMode.NonSequential)
            {
                if (AreAllOrbsDestroyed())
                {
                    Solve();
                }
                return;
            }

            if (orb == _orbs[_nextOrbIndex])
            {
                _nextOrbIndex++;
                if (_nextOrbIndex >= _orbs.Length)
                {
                    Solve();
                }
            }
            else
            {
                StartCoroutine(ResetAfterWrongOrder());
            }
        }

        private IEnumerator ResetAfterWrongOrder()
        {
            _isResetting = true;
            _onWrongOrder.Invoke();

            yield return new WaitForSeconds(_wrongOrderResetDelaySeconds);

            foreach (GatewayOrb orb in _orbs)
            {
                if (orb != null)
                {
                    orb.Regenerate();
                }
            }
            _nextOrbIndex = 0;
            _isResetting = false;
        }

        private bool AreAllOrbsDestroyed()
        {
            foreach (GatewayOrb orb in _orbs)
            {
                if (orb != null && !orb.IsDestroyed) return false;
            }
            return true;
        }

        private void Solve()
        {
            IsSolved = true;
            _onSolved.Invoke();
            OnSolved?.Invoke();
            if (_onSolvedChannel)
            {
                _onSolvedChannel.Invoke(new Empty());
            }
        }

        [ContextMenu("Debug: Solve Now")]
        private void DebugSolve()
        {
            if (!IsSolved)
            {
                Solve();
            }
        }
    }
}
