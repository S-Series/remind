using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>Frames per second in the top-left corner, refreshed twice a second.</summary>
    public sealed class FpsOverlay : MonoBehaviour
    {
        private int frames;
        private float elapsed;
        private string text = string.Empty;
        private GUIStyle style;

        private void Update()
        {
            frames++;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < 0.5f) return;
            text = Mathf.RoundToInt(frames / elapsed) + " FPS";
            frames = 0;
            elapsed = 0f;
        }

        private void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                normal = { textColor = Color.white },
            };
            GUI.Label(new Rect(10, 6, 160, 28), text, style);
        }
    }
}
