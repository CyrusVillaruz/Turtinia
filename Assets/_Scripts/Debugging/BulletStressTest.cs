using Turtinia.Combat;
using Turtinia.Combat.Bullets;
using UnityEngine;
using UnityEngine.Serialization;

namespace Turtinia.Debugging
{
    public class BulletStressTest : MonoBehaviour
    {
        [SerializeField] private BulletTypeDefinition _bulletType;
        [SerializeField, Min(1)] private int _targetBulletCount = 2000;
        [SerializeField, Min(1)] private int _bulletsPerRing = 40;
        [SerializeField, Min(0.02f)] private float _ringInterval = 0.1f;
        [FormerlySerializedAs("_speed")]
        [SerializeField, Min(0.1f)] private float _bulletSpeed = 4f;
        [FormerlySerializedAs("_lifetime")]
        [SerializeField, Min(0.1f)] private float _bulletLifetime = 10f;
        [Tooltip("Height above this object's position that the bullets fly at.")]
        [FormerlySerializedAs("_height")]
        [SerializeField] private float _bulletHeight = 1.3f;
        [SerializeField] private bool _isFiring = true;

        private float _nextRingTime;
        private float _ringRotationDegrees;
        private float _smoothedFps = 60f;

        private void Update()
        {
            _smoothedFps = Mathf.Lerp(_smoothedFps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);

            BulletManager manager = BulletManager.Instance;
            if (!_isFiring || _bulletType == null || manager == null) return;
            if (Time.time < _nextRingTime || manager.ActiveBulletCount + _bulletsPerRing > _targetBulletCount) return;

            _nextRingTime = Time.time + _ringInterval;
            _ringRotationDegrees += 7f;

            Vector3 ringCenter = transform.position + Vector3.up * _bulletHeight;
            for (int bulletIndex = 0; bulletIndex < _bulletsPerRing; bulletIndex++)
            {
                float angleRadians = (_ringRotationDegrees + bulletIndex * 360f / _bulletsPerRing) * Mathf.Deg2Rad;
                Vector3 direction = new(Mathf.Sin(angleRadians), 0f, Mathf.Cos(angleRadians));
                manager.Fire(_bulletType, ringCenter, direction, _bulletSpeed, _bulletLifetime);
            }
        }

        private void OnGUI()
        {
            BulletManager manager = BulletManager.Instance;
            GUILayout.BeginArea(new Rect(10f, 10f, 260f, 140f), GUI.skin.box);
            GUILayout.Label(manager == null ? "No BulletManager in scene" : $"Bullets: {manager.ActiveBulletCount} / {_targetBulletCount}");
            GUILayout.Label($"FPS: {_smoothedFps:0}");
            _isFiring = GUILayout.Toggle(_isFiring, "Firing");
            if (GUILayout.Button("Clear all bullets") && manager != null)
            {
                manager.ClearAllBullets();
            }
            GUILayout.EndArea();
        }
    }
}
