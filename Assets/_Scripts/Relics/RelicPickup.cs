using Turtinia.CameraSystem;
using Turtinia.Interfaces;
using Turtinia.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Turtinia.Relics
{
    public class RelicPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private RelicDefinition _relic;
        [SerializeField] private GameObject _textPrompt;
        [Tooltip("Raised when the relic is taken, before this object is hidden. For effects and sound.")]
        [SerializeField] private UnityEvent _onObtained;
        [SerializeField] private bool _isHiddenOnceObtained = true;

        private PlayerInteractor _interactor;
        private bool _isObtained;
        private static Camera _cam => MainCameraProvider.Current;

        private void Awake()
        {
            if (_textPrompt)
            {
                _textPrompt.SetActive(false);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isObtained) return;

            PlayerInteractor interactor = other.GetComponent<PlayerInteractor>();
            if (!interactor) return;

            _interactor = interactor;
            _interactor.SetCurrent(this);
            if (_textPrompt)
            {
                _textPrompt.SetActive(true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_interactor && other.GetComponent<PlayerInteractor>() == _interactor)
            {
                Deselect();
            }
        }

        private void OnDisable() => Deselect();

        public void Interact(GameObject interactor)
        {
            if (_isObtained) return;
            if (!_relic)
            {
                Debug.LogWarning("RelicPickup: no relic assigned.", this);
                return;
            }
            if (!interactor.TryGetComponent(out RelicInventory inventory))
            {
                Debug.LogWarning("RelicPickup: the player has no RelicInventory.", this);
                return;
            }

            inventory.TryObtain(_relic);
            _isObtained = true;
            _onObtained.Invoke();
            Deselect();

            if (_isHiddenOnceObtained)
            {
                gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!_interactor || !_textPrompt || !_cam) return;
            _textPrompt.transform.rotation = _cam.transform.rotation;
        }

        private void Deselect()
        {
            if (_interactor)
            {
                _interactor.ClearCurrent(this);
            }
            _interactor = null;
            if (_textPrompt)
            {
                _textPrompt.SetActive(false);
            }
        }
    }
}
