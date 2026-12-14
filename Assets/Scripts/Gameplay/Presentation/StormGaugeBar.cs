using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// Play-screen bar for the Storm gauge. Hidden unless the active rule is
    /// Storm. Placeholder look: plain rectangles built here, so the scene only
    /// holds the bar's rect. Replace with authored art when it exists.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class StormGaugeBar : MonoBehaviour
    {
        [SerializeField] private GameplaySessionState sessionState;
        [SerializeField] private Color backColor = new Color(0f, 0f, 0f, 0.6f);
        [SerializeField] private Color fillColor = new Color(0.35f, 0.8f, 1f, 1f);
        [Tooltip("Fill color at or below the low-health threshold.")]
        [SerializeField] private Color lowColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField] private Color markerColor = new Color(1f, 1f, 1f, 0.8f);

        private GameObject visuals;
        private RectTransform fill;
        private Image fillImage;
        private RectTransform marker;

        private void Awake()
        {
            RectTransform back = CreateRect("Visuals", transform, backColor,
                out _);
            visuals = back.gameObject;
            fill = CreateRect("Fill", back, fillColor, out fillImage);
            marker = CreateRect("Low Marker", back, markerColor, out _);
            marker.sizeDelta = new Vector2(2f, 0f);
            visuals.SetActive(false);
        }

        private void LateUpdate()
        {
            StormGauge gauge = sessionState ? sessionState.StormGauge : null;
            if (visuals.activeSelf != (gauge != null))
            {
                visuals.SetActive(gauge != null);
            }
            if (gauge == null) return;

            fill.anchorMax = new Vector2(
                Mathf.Clamp01((float)(gauge.Value / gauge.MaxValue)), 1f);
            fillImage.color = gauge.IsLowHealth ? lowColor : fillColor;
            float low = Mathf.Clamp01(
                (float)(gauge.LowHealthThreshold / gauge.MaxValue));
            marker.anchorMin = new Vector2(low, 0f);
            marker.anchorMax = new Vector2(low, 1f);
        }

        private RectTransform CreateRect(string childName, Transform parent,
            Color color, out Image image)
        {
            var child = new GameObject(childName, typeof(RectTransform),
                typeof(Image));
            // The canvas camera only draws this object's layer.
            child.layer = gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image = child.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }
    }
}
