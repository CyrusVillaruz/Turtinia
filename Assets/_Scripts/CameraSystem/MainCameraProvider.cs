using UnityEngine;

namespace Turtinia.CameraSystem
{
    // Retrieves the main camera after loading scenes asynchronously.
    public static class MainCameraProvider
    {
        private static Camera _cached;

        public static Camera Current
        {
            get
            {
                if (!_cached || !_cached.isActiveAndEnabled)
                {
                    _cached = Camera.main;
                }
                return _cached;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _cached = null;
    }
}
