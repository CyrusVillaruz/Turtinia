using Turtinia.CameraSystem;
using Turtinia.Interfaces;
using Turtinia.Player;
using Turtinia.SceneManagement;
using UnityEngine;
using UnityEngine.Serialization;

namespace Turtinia.Level
{
    public class MagicCircle : MonoBehaviour, IInteractable
    {
        [Tooltip("GroupName of the scene group on the Bootstrapper's SceneLoader.")]
        [FormerlySerializedAs("_sceneName")]
        [SerializeField] private string _sceneGroupName;
        [SerializeField] private GameObject _textPrompt;

        private PlayerInteractor _interactor;
        private static Camera _cam => MainCameraProvider.Current;
        private bool _loading;

        private string TargetGroup => string.IsNullOrEmpty(_sceneGroupName) ? gameObject.name : _sceneGroupName;

        private void Awake()
        {
            _textPrompt.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerInteractor interactor = other.GetComponent<PlayerInteractor>();
            if (!interactor) return;

            _interactor = interactor;
            _interactor.SetCurrent(this);
            _textPrompt.SetActive(true);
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
            if (_loading) return;

            SceneLoader loader = SceneLoader.Instance;
            if (!loader)
            {
                Debug.LogError("No SceneLoader found.", this);
                return;
            }

            _loading = loader.TryLoadSceneGroup(TargetGroup);
        }

        private void LateUpdate()
        {
            if (!_interactor || !_cam) return;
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