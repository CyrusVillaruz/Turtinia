using System.Collections.Generic;
using TMPro;
using Turtinia.BossAI;
using UnityEngine;
using UnityEngine.UI;

namespace Turtinia.UI
{
    public class BossHealthBarUI : MonoBehaviour
    {
        [Header("Main Components")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _fill;
        [SerializeField] private TMP_Text _nameLabel;

        [Header("Thresholds")]
        [SerializeField] private RectTransform _barArea;
        [SerializeField] private RectTransform _thresholdLinePrefab;

        [Header("Stars")]
        [SerializeField] private RectTransform _starContainer;
        [SerializeField] private GameObject _starPrefab;

        [Header("Visuals")]
        [SerializeField] private Color _normalColor = new(0.8f, 0.15f, 0.15f);
        [SerializeField] private Color _invulnerableColor = new(0.55f, 0.55f, 0.55f);
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.5f;
        [SerializeField, Min(0f)] private float _hideDelayAfterDefeatSeconds;

        private struct ThresholdLine
        {
            public float HealthFraction;
            public GameObject LineObject;
        }

        private BossController _boss;
        private BossHealth _health;
        private readonly List<GameObject> _stars = new();
        private readonly List<ThresholdLine> _thresholdLines = new();
        private float _targetAlpha;
        private float _hideAtUnscaledTime = float.PositiveInfinity;
        private bool _isReady;

        private void Awake()
        {
            if (_group == null || _fill == null)
            {
                Debug.LogError("BossHealthBarUI: assign the Canvas Group and the Fill image.", this);
                enabled = false;
                return;
            }

            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillOrigin = (int)Image.OriginHorizontal.Left;

            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            _isReady = true;
        }

        private void OnEnable()
        {
            if (!_isReady) return;

            BossController.OnEncounterStarted += HandleEncounterStarted;
            BossController.OnEncounterEnded += HandleEncounterEnded;

            if (BossController.Current != null)
            {
                HandleEncounterStarted(BossController.Current);
            }
        }

        private void OnDisable()
        {
            BossController.OnEncounterStarted -= HandleEncounterStarted;
            BossController.OnEncounterEnded -= HandleEncounterEnded;
            Unbind();
        }

        private void Update()
        {
            if (_health != null)
            {
                _fill.color = _health.IsInvulnerable ? _invulnerableColor : _normalColor;
            }

            if (_hideAtUnscaledTime <= Time.unscaledTime)
            {
                _targetAlpha = 0f;
                _hideAtUnscaledTime = float.PositiveInfinity;
            }

            _group.alpha = Mathf.MoveTowards(_group.alpha, _targetAlpha, Time.unscaledDeltaTime / _fadeSeconds);
        }

        private void HandleEncounterStarted(BossController boss)
        {
            Bind(boss);
            _targetAlpha = 1f;
            _hideAtUnscaledTime = float.PositiveInfinity;
        }

        public void OnBossDefeated()
        {
            _hideAtUnscaledTime = Time.unscaledTime + _hideDelayAfterDefeatSeconds;
        }

        private void HandleEncounterEnded(BossController boss)
        {
            if (boss != _boss || boss.State == BossState.Defeated) return;

            _targetAlpha = 0f;
            _hideAtUnscaledTime = float.PositiveInfinity;
        }

        private void Bind(BossController boss)
        {
            if (boss == null || boss.Health == null) return;
            if (boss == _boss) return;

            Unbind();
            _boss = boss;
            _health = boss.Health;
            _health.OnBarChanged += HandleBarChanged;
            _health.OnHealthChanged += HandleHealthChanged;

            if (_nameLabel != null && boss.Definition != null)
            {
                _nameLabel.text = boss.Definition.DisplayName;
            }

            RebuildStars();
            RebuildThresholdLines();
            HandleHealthChanged(_health.CurrentHealth, _health.MaxHealth);
        }

        private void Unbind()
        {
            if (_health != null)
            {
                _health.OnBarChanged -= HandleBarChanged;
                _health.OnHealthChanged -= HandleHealthChanged;
            }
            _health = null;
            _boss = null;
        }

        private void HandleBarChanged(int barIndex, int barCount)
        {
            RebuildStars();
            RebuildThresholdLines();
        }

        private void HandleHealthChanged(float currentHealth, float maxHealth)
        {
            _fill.fillAmount = maxHealth > 0f ? currentHealth / maxHealth : 0f;
            UpdateThresholdLineVisibility();
        }

        private void RebuildStars()
        {
            foreach (GameObject star in _stars)
            {
                if (star != null) Destroy(star);
            }
            _stars.Clear();

            if (_starPrefab == null || _starContainer == null || _health == null) return;

            for (int starIndex = 0; starIndex < _health.PhasesRemaining; starIndex++)
            {
                _stars.Add(Instantiate(_starPrefab, _starContainer));
            }
        }

        private void RebuildThresholdLines()
        {
            foreach (ThresholdLine line in _thresholdLines)
            {
                if (line.LineObject != null) Destroy(line.LineObject);
            }
            _thresholdLines.Clear();

            if (_health == null || _barArea == null || _thresholdLinePrefab == null) return;

            BossHealthBarDefinition bar = _health.CurrentBar;
            if (bar == null) return;

            float lineWidth = _thresholdLinePrefab.sizeDelta.x;
            foreach (BossSubPhase subPhase in bar.SubPhases)
            {
                if (subPhase == null || subPhase.Attacks.Count == 0) continue;

                RectTransform line = Instantiate(_thresholdLinePrefab, _barArea, false);
                line.anchorMin = new Vector2(subPhase.HealthFraction, 0f);
                line.anchorMax = new Vector2(subPhase.HealthFraction, 1f);
                line.pivot = new Vector2(0.5f, 0.5f);
                line.anchoredPosition = Vector2.zero;
                line.sizeDelta = new Vector2(lineWidth, 0f);

                _thresholdLines.Add(new ThresholdLine
                {
                    HealthFraction = subPhase.HealthFraction,
                    LineObject = line.gameObject
                });
            }

            UpdateThresholdLineVisibility();
        }

        private void UpdateThresholdLineVisibility()
        {
            if (_health == null) return;

            foreach (ThresholdLine line in _thresholdLines)
            {
                if (line.LineObject != null)
                {
                    line.LineObject.SetActive(_health.HealthFraction > line.HealthFraction);
                }
            }
        }
    }
}
