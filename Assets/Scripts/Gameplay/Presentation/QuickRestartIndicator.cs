using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>Bar that fills while the quick restart key is held; hidden when idle.</summary>
    [DisallowMultipleComponent]
    public sealed class QuickRestartIndicator : MonoBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private RectTransform fill;

        /// <param name="progress">0 hides the bar, 1 is a full bar.</param>
        public void SetProgress(float progress)
        {
            bool show = progress > 0f;
            if (visual.activeSelf != show) visual.SetActive(show);
            if (show) fill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        }
    }
}
