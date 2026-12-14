using System.Collections.Generic;
using UnityEngine;

namespace REmind.Gameplay
{
    /// <summary>
    /// Pushes the screen settings into Unity. The window is only touched when
    /// its mode or size actually changed, so other settings do not flicker it.
    /// </summary>
    public static class DisplaySettingsApplier
    {
        private static int appliedWidth = -1;
        private static int appliedHeight = -1;
        private static FullScreenMode appliedMode;

        public static void Apply(GameSettings settings)
        {
            if (settings == null || !Application.isPlaying) return;

            bool vSync = settings.FrameLimit == GameSettings.FrameLimitVSync;
            QualitySettings.vSyncCount = vSync ? 1 : 0;
            // -1 is Unity's "no limit"; it is ignored while vSync is on.
            Application.targetFrameRate = vSync ? -1 : settings.FrameLimit;

            // The Editor's Game view has no window of its own to resize.
            if (Application.isEditor) return;
            FullScreenMode mode = ToUnity(settings.Display);
            int width = settings.ResolutionWidth;
            int height = settings.ResolutionHeight;
            if (width == 0 || height == 0)
            {
                DisplayInfo display = Screen.mainWindowDisplayInfo;
                width = display.width;
                height = display.height;
            }
            if (width == appliedWidth && height == appliedHeight &&
                mode == appliedMode) return;
            appliedWidth = width;
            appliedHeight = height;
            appliedMode = mode;
            Screen.SetResolution(width, height, mode);
        }

        /// <summary>Distinct sizes the monitor supports, smallest first.</summary>
        public static IReadOnlyList<(int width, int height)> AvailableResolutions()
        {
            var result = new List<(int width, int height)>();
            foreach (Resolution resolution in Screen.resolutions)
            {
                (int, int) size = (resolution.width, resolution.height);
                if (resolution.width >= 640 && resolution.height >= 360 &&
                    !result.Contains(size)) result.Add(size);
            }
            return result;
        }

        private static FullScreenMode ToUnity(GameSettings.DisplayMode mode)
        {
            switch (mode)
            {
                case GameSettings.DisplayMode.Fullscreen:
                    return FullScreenMode.ExclusiveFullScreen;
                case GameSettings.DisplayMode.Windowed:
                    return FullScreenMode.Windowed;
                default:
                    return FullScreenMode.FullScreenWindow;
            }
        }
    }
}
