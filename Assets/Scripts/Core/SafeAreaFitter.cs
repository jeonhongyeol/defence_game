using UnityEngine;

namespace AstralGuardians.Core
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;

        private void Awake() { _rect = GetComponent<RectTransform>(); Apply(); }
        private void Update() { if (_lastSafeArea != Screen.safeArea) Apply(); }

        private void Apply()
        {
            Rect sa = Screen.safeArea;
            _lastSafeArea = sa;
            Vector2 min = sa.position;
            Vector2 max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            _rect.anchorMin = min;
            _rect.anchorMax = max;
        }
    }
}
