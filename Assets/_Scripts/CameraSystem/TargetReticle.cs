using UnityEngine;

namespace Turtinia.CameraSystem
{
    public class TargetReticle : MonoBehaviour
    {
        [SerializeField] private TargetFinder _targetFinder;
        [SerializeField] private RectTransform _crosshair;
        [SerializeField] private RectTransform _lockReticle;
        [SerializeField] private Vector3 _worldOffset = Vector3.zero;
        private static Camera _cam => MainCameraProvider.Current;
        private Canvas _rootCanvas;
        private RectTransform _reticleParent;

        private void LateUpdate()
        {
            Transform target = _targetFinder.CurrentTarget;
            bool locked = _targetFinder.Mode != LockMode.FreeLook && target && _cam;

            SetVisible(_crosshair, !locked);

            if (!locked)
            {
                SetVisible(_lockReticle, false);
                return;
            }

            Vector3 screen = _cam.WorldToScreenPoint(target.position + _worldOffset);
            bool inFront = screen.z > 0f;

            SetVisible(_lockReticle, inFront);
            if (!inFront) return;

            _lockReticle.position = new Vector3(screen.x, screen.y, 0f);
        }

        private static void SetVisible(RectTransform element, bool visible)
        {
            if (element.gameObject.activeSelf != visible)
            {
                element.gameObject.SetActive(visible);
            }
        }
    }
}