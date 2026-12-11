using UnityEngine;

namespace Traceback.Presentation
{
    // Fits this RectTransform to Screen.safeArea and follows changes of the safe area or resolution.
    public sealed class SafeArea : MonoBehaviour
    {
        private RectTransform _rt;
        private Rect _lastSafe;
        private int _lastWidth;
        private int _lastHeight;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafe || Screen.width != _lastWidth || Screen.height != _lastHeight)
            {
                Apply();
            }
        }

        private void Apply()
        {
            if (_rt == null)
            {
                _rt = (RectTransform)transform;
            }

            _lastSafe = Screen.safeArea;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            if (_lastWidth <= 0 || _lastHeight <= 0)
            {
                return;
            }

            Vector2 min = _lastSafe.position;
            Vector2 max = _lastSafe.position + _lastSafe.size;
            min.x /= _lastWidth;
            min.y /= _lastHeight;
            max.x /= _lastWidth;
            max.y /= _lastHeight;
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
