using Turtinia.Player;
using Turtinia.SceneManagement;
using Unity.Cinemachine;
using UnityEngine;

namespace Turtinia.Level
{
    public class PlayerSpawnPoint : MonoBehaviour
    {
        [Tooltip("Apply this transform's Y rotation to the player.")]
        [SerializeField] private bool _applyRotation = true;

        private SceneLoader _loader;

        private void OnEnable()
        {
            _loader = SceneLoader.Instance;
            if (_loader)
            {
                _loader.Manager.OnSceneGroupLoaded += PlacePlayer;
            }
        }

        private void Start()
        {
            if (!_loader)
            {
                PlacePlayer();
            }
        }

        private void OnDisable()
        {
            if (_loader)
            {
                _loader.Manager.OnSceneGroupLoaded -= PlacePlayer;
            }
            _loader = null;
        }

        private void PlacePlayer()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (!player)
            {
                Debug.LogWarning("PlayerSpawnPoint: no PlayerController found.", this);
                return;
            }

            Transform playerTransform = player.transform;
            Vector3 delta = transform.position - playerTransform.position;

            CharacterController controller = player.GetComponent<CharacterController>();
            bool wasEnabled = controller && controller.enabled;
            if (wasEnabled) controller.enabled = false;

            playerTransform.position = transform.position;
            if (_applyRotation)
            {
                playerTransform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            }

            if (wasEnabled) controller.enabled = true;

            CinemachineCore.OnTargetObjectWarped(playerTransform, delta);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
            Gizmos.DrawLine(transform.position + Vector3.up, transform.position + Vector3.up + transform.forward);
        }
    }
}
