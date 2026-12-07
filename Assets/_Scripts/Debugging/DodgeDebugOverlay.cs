using Turtinia.Player;
using UnityEngine;

namespace Turtinia.Debugging
{
    public class DodgeDebugOverlay : MonoBehaviour
    {
        private PerfectDodge _perfectDodge;
        private PlayerDodge _dodge;
        private PlayerHealth _health;

        private float _lastDodgeTime = float.NegativeInfinity;
        private float _lastSuccessTime = float.NegativeInfinity;
        private float _lastDodgeSecondsAfterBulletEntered;

        private void Awake()
        {
            _perfectDodge = GetComponent<PerfectDodge>();
            _dodge = GetComponent<PlayerDodge>();
            _health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            _dodge.OnDodgeStarted += HandleDodgeStarted;
            _perfectDodge.OnPerfectDodge += HandlePerfectDodge;
        }

        private void OnDisable()
        {
            _dodge.OnDodgeStarted -= HandleDodgeStarted;
            _perfectDodge.OnPerfectDodge -= HandlePerfectDodge;
        }

        private void HandleDodgeStarted()
        {
            _lastDodgeTime = Time.time;
            _lastDodgeSecondsAfterBulletEntered = Time.time - _perfectDodge.LastWindowOpenedTime;
        }

        private void HandlePerfectDodge()
        {
            _lastSuccessTime = Time.time;
        }

        private void OnGUI()
        {
            const float AREA_WIDTH = 300f;
            GUILayout.BeginArea(new Rect(Screen.width - AREA_WIDTH - 10f, 10f, AREA_WIDTH, 120f), GUI.skin.box);

            GUILayout.Label($"Bullet within range: {(_perfectDodge.IsBulletInRange ? "yes" : "no")}");
            GUILayout.Label(_perfectDodge.IsWindowOpen
                ? $"Window: OPEN ({_perfectDodge.WindowSecondsLeft:0.00} s left)"
                : "Window: closed");
            GUILayout.Label($"Invulnerable: {(_health.IsInvulnerable ? "yes" : "no")}");

            if (float.IsNegativeInfinity(_lastDodgeTime))
            {
                GUILayout.Label("Last dodge: none yet");
            }
            else
            {
                bool didSucceed = Mathf.Approximately(_lastSuccessTime, _lastDodgeTime);
                string timing = float.IsInfinity(_lastDodgeSecondsAfterBulletEntered)
                    ? "no bullet had come close"
                    : $"{_lastDodgeSecondsAfterBulletEntered:0.00} s after a bullet came in range";
                GUILayout.Label($"Last dodge: {(didSucceed ? "SUCCESS" : "plain")}, {timing}");
            }

            GUILayout.EndArea();
        }
    }
}
