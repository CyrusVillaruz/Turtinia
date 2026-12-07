using System;
using TMPro;
using Turtinia.CameraSystem;
using Turtinia.Combat;
using UnityEngine;
using UnityEngine.Events;

namespace Turtinia.Puzzles
{
    public class GatewayOrb : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float _maxHealth = 1f;
        [SerializeField] private TMP_Text _orderLabel;
        [SerializeField] private bool _isLabelFacingCamera = true;
        [SerializeField] private UnityEvent _onDestroyed;
        [SerializeField] private UnityEvent _onRegenerated;

        private float _health;
        private static Camera _cam => MainCameraProvider.Current;

        public bool IsDestroyed { get; private set; }

        public event Action<GatewayOrb> OnOrbDestroyed;

        private void OnEnable()
        {
            IsDestroyed = false;
            _health = _maxHealth;
        }

        private void LateUpdate()
        {
            if (!_isLabelFacingCamera || !_orderLabel || !_orderLabel.gameObject.activeInHierarchy || !_cam) return;
            _orderLabel.transform.rotation = _cam.transform.rotation;
        }

        public bool HasTakenDamage(float damage)
        {
            if (IsDestroyed || damage <= 0f) return false;

            _health -= damage;
            if (_health > 0f) return true;

            IsDestroyed = true;
            _onDestroyed.Invoke();
            OnOrbDestroyed?.Invoke(this);
            gameObject.SetActive(false);
            return true;
        }

        public void Regenerate()
        {
            if (!IsDestroyed) return;

            gameObject.SetActive(true);
            _onRegenerated.Invoke();
        }

        public void ShowOrderNumber(int orderNumber)
        {
            if (!_orderLabel) return;

            _orderLabel.text = orderNumber.ToString();
            _orderLabel.gameObject.SetActive(true);
        }

        public void HideOrderNumber()
        {
            if (_orderLabel)
            {
                _orderLabel.gameObject.SetActive(false);
            }
        }
    }
}
