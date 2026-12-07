using System;
using UnityEngine;
using UnityEngine.Events;

namespace Turtinia.Level
{
    public class GuardGroup : MonoBehaviour
    {
        [SerializeField] private GameObject[] _guards;
        [SerializeField, Min(0.05f)] private float _checkIntervalSeconds = 0.25f;
        [SerializeField] private UnityEvent _onCleared;

        private float _nextCheckTime;

        public bool IsCleared { get; private set; }

        public event Action OnCleared;

        private void Awake()
        {
            if (_guards == null || _guards.Length == 0)
            {
                Debug.LogWarning("GuardGroup: no guards assigned.", this);
            }
        }

        private void Update()
        {
            if (IsCleared || Time.time < _nextCheckTime) return;
            _nextCheckTime = Time.time + _checkIntervalSeconds;

            if (AreAllGuardsGone())
            {
                Clear();
            }
        }

        private bool AreAllGuardsGone()
        {
            if (_guards == null) return true;

            foreach (GameObject guard in _guards)
            {
                if (guard != null && guard.activeInHierarchy) return false;
            }
            return true;
        }

        private void Clear()
        {
            IsCleared = true;
            _onCleared.Invoke();
            OnCleared?.Invoke();
        }

        // Instantly flag Guard Group as cleared for debugging.
        [ContextMenu("Debug: Clear Now")]
        private void DebugClear()
        {
            if (!IsCleared)
            {
                Clear();
            }
        }
    }
}
