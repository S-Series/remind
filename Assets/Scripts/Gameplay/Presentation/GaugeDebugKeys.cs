using UnityEngine;
using UnityEngine.InputSystem;

namespace REmind.Gameplay
{
    /// <summary>
    /// Developer keys for moving the gauge by hand, for testing with an
    /// unfinished chart. GameplaySessionState adds it in the editor and
    /// development builds only. Page Up raises, Page Down lowers, Home
    /// holds the gauge where it is so later misses cannot pull it down; the
    /// same buttons are in the component's context menu.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameplaySessionState))]
    public sealed class GaugeDebugKeys : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float step = 10f;

        private GameplaySessionState sessionState;
        // Value the gauge is pinned to while holding; null when not holding.
        private double? held;
        private bool restoring;

        private void Awake()
        {
            sessionState = GetComponent<GameplaySessionState>();
        }

        private void OnEnable() => sessionState.StateChanged += RestoreHeld;
        private void OnDisable() => sessionState.StateChanged -= RestoreHeld;

        // Runs right after each judgement, before the song can end on it.
        private void RestoreHeld()
        {
            if (!held.HasValue || restoring ||
                sessionState.CurrentHealth == held.Value) return;
            restoring = true;
            try { sessionState.DebugAddHealth(held.Value - sessionState.CurrentHealth); }
            finally { restoring = false; }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.pageUpKey.wasPressedThisFrame) Raise();
            if (keyboard.pageDownKey.wasPressedThisFrame) Lower();
            if (keyboard.homeKey.wasPressedThisFrame) ToggleHold();
        }

        [ContextMenu("Raise Gauge")]
        private void Raise() => Add(step);

        [ContextMenu("Lower Gauge")]
        private void Lower() => Add(-step);

        [ContextMenu("Fill Gauge")]
        private void Fill() => Add(double.MaxValue);

        [ContextMenu("Hold Gauge (toggle)")]
        private void ToggleHold()
        {
            held = held.HasValue ? (double?)null : sessionState.CurrentHealth;
            Debug.Log("[GaugeDebug] hold " + (held.HasValue
                ? "ON at " + held.Value.ToString("0.##") +
                  " (judgements no longer move the gauge; Home again to release)"
                : "OFF"), this);
        }

        private void Add(double delta)
        {
            bool wasHeld = held.HasValue;
            held = null;
            bool applied = sessionState.DebugAddHealth(delta);
            double max = sessionState.CurrentMaxHealth;
            Debug.Log("[GaugeDebug] " + (applied
                    ? "gauge " : "NOT APPLIED (no gauge yet: start a song first). gauge ") +
                sessionState.CurrentHealth.ToString("0.##") + " / " +
                max.ToString("0.##") + " (" +
                (max > 0d ? sessionState.CurrentHealth / max * 100d : 0d)
                    .ToString("0.#") + "%)", this);
            // Holding follows the hand-set value.
            if (applied && wasHeld) held = sessionState.CurrentHealth;
        }
    }
}
