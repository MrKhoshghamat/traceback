using UnityEngine;

namespace Traceback.Presentation
{
    // Guarantees a camera exists so the screen is cleared even though all UI is drawn by an overlay canvas.
    public static class CameraBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureCamera()
        {
            if (Camera.main != null || Camera.allCamerasCount > 0)
            {
                return;
            }

            var go = new GameObject("TracebackCamera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Background;
            cam.cullingMask = 0;
        }
    }
}
