using Turtinia.BossAI;
using Turtinia.Combat.Bullets;
using UnityEngine;

namespace Turtinia.Debugging
{
    public class BossDebugOverlay : MonoBehaviour
    {
        [SerializeField] private Vector2 _screenPosition = new(10f, 10f);

        private BossController _controller;

        private void Awake()
        {
            _controller = GetComponent<BossController>();
        }

        private void OnGUI()
        {
            if (_controller == null || _controller.Health == null) return;

            BossHealth health = _controller.Health;
            BossAttack attack = _controller.CurrentAttack;
            int bulletCount = BulletManager.Instance != null ? BulletManager.Instance.ActiveBulletCount : 0;
            string subPhaseText = _controller.ActiveSubPhaseIndex == BossHealthBarDefinition.NO_SUB_PHASE
                ? "none"
                : (_controller.ActiveSubPhaseIndex + 1).ToString();

            string text =
                $"Boss: {_controller.State} ({_controller.StateElapsedSeconds:0.0} s)\n" +
                $"Bar {health.BarIndex + 1} of {health.BarCount}: {health.CurrentHealth:0} / {health.MaxHealth:0} " +
                $"({health.HealthFraction:P0}){(health.IsInvulnerable ? " INVULNERABLE" : string.Empty)}\n" +
                $"Threshold in effect: {subPhaseText}\n" +
                $"Attack: {(attack != null ? $"{attack.Name} ({attack.RangeTier})" : "none")}\n" +
                $"Bullets: {bulletCount}";

            GUI.Box(new Rect(_screenPosition.x, _screenPosition.y, 380f, 100f), text);
        }
    }
}
