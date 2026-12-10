using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace REmind.Gameplay
{
    /// <summary>
    /// Developer readout for tuning the Storm gauge, not game HUD.
    /// GameplaySessionState adds it in the editor and development builds only.
    /// F3 hides or shows it. Draws nothing unless the active rule is Storm.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameplaySessionState))]
    public sealed class StormGaugeDebugOverlay : MonoBehaviour
    {
        [SerializeField] private bool visible = true;

        private GameplaySessionState sessionState;
        private GUIStyle style;

        private void Awake()
        {
            sessionState = GetComponent<GameplaySessionState>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame)
            {
                visible = !visible;
            }
        }

        private void OnGUI()
        {
            // OnGUI also runs for layout and input events; build text once.
            if (!visible || !sessionState ||
                Event.current.type != EventType.Repaint)
            {
                return;
            }

            StormGauge gauge = sessionState.StormGauge;
            if (gauge == null) return;

            style ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                richText = false,
                wordWrap = false,
            };
            style.fontSize = Mathf.Max(13, Screen.height / 50);
            style.normal.textColor = Color.white;

            GUIContent content = new GUIContent(Format(gauge));
            Vector2 size = style.CalcSize(content);
            GUI.Box(new Rect(12f, 12f, size.x, size.y), content, style);
        }

        private static string Format(StormGauge gauge)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;
            string last = gauge.LastJudgement.HasValue
                ? gauge.LastJudgement.Value + "  " +
                    gauge.LastAppliedDelta.ToString("+0.00;-0.00;0.00", culture) +
                    (gauge.LastJudgement.Value == JudgeResult.Miss
                        ? "  (x" + gauge.LastMissMultiplier.ToString("0.00",
                            culture) + ")"
                        : string.Empty)
                : "-";
            return "STORM GAUGE  [F3]\n" +
                "Value      " + gauge.Value.ToString("0.00", culture) + " / " +
                    gauge.MaxValue.ToString("0.##", culture) +
                    (gauge.IsLowHealth ? "  LOW" : string.Empty) + "\n" +
                "Drain/s    " + gauge.DrainPerSecond.ToString("0.000", culture) +
                    "  (length x" +
                    gauge.Scale.LengthScale.ToString("0.00", culture) + ")\n" +
                "Note scale x" + gauge.Scale.NoteScale.ToString("0.00", culture) +
                    "\n" +
                "Last       " + last + "\n" +
                "Miss mult  x" +
                    gauge.CurrentMissMultiplier.ToString("0.00", culture);
        }
    }
}
