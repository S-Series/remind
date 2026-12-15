using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace REmind.Common.UI
{
    /// <summary>What a menu key means. Screens react to these, never to raw keys.</summary>
    public enum MenuAction
    {
        // Dispatch follows this order within a frame.
        OpenSettings,
        Cancel,
        Submit,
        Start,
        Search,
        Categories,
        PlayOptions,
        Favorite,
        Sort,
        LevelFilter,
        PreviousTab,
        NextTab,
        Up,
        Down,
        Left,
        Right,
        Pause,
        // Slot only: the key and hold time are not decided yet, so no key is bound.
        QuickRestart,
    }

    /// <summary>
    /// The only place menu keys are bound. Lane keys are player settings and live
    /// in GameSettings; keep its reserved list in step when a key changes here.
    /// </summary>
    public static class MenuKeys
    {
        private static readonly Key[] None = Array.Empty<Key>();
        private static readonly Dictionary<MenuAction, Key[]> Bindings = new()
        {
            { MenuAction.OpenSettings, new[] { Key.F10 } },
            { MenuAction.Cancel, new[] { Key.Escape } },
            { MenuAction.Submit, new[] { Key.Enter, Key.NumpadEnter } },
            { MenuAction.Start, new[] { Key.Space, Key.NumpadEnter } },
            { MenuAction.Search, new[] { Key.Tab } },
            { MenuAction.Categories, new[] { Key.LeftShift } },
            { MenuAction.PlayOptions, new[] { Key.RightShift } },
            { MenuAction.Favorite, new[] { Key.F } },
            { MenuAction.Sort, new[] { Key.R } },
            { MenuAction.LevelFilter, new[] { Key.T } },
            { MenuAction.PreviousTab, new[] { Key.Q } },
            { MenuAction.NextTab, new[] { Key.E } },
            { MenuAction.Up, new[] { Key.UpArrow } },
            { MenuAction.Down, new[] { Key.DownArrow } },
            { MenuAction.Left, new[] { Key.LeftArrow } },
            { MenuAction.Right, new[] { Key.RightArrow } },
            { MenuAction.Pause, new[] { Key.Escape } },
        };

        public static IReadOnlyList<Key> For(MenuAction action) =>
            Bindings.TryGetValue(action, out Key[] keys) ? keys : None;

        /// <summary>True on the frame one of the action's keys went down.</summary>
        public static bool Pressed(MenuAction action)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;
            foreach (Key key in For(action))
                if (keyboard[key].wasPressedThisFrame) return true;
            return false;
        }
    }
}
