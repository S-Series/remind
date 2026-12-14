using System;
using System.Collections.Generic;
using System.Globalization;

namespace REmind.Gameplay
{
    /// <summary>
    /// The single list of rows shown by the settings popup. Add a setting by
    /// adding one entry here; the popup builds its rows from this list.
    /// </summary>
    public static class GameSettingsItems
    {
        public const string GameplayCategory = "게임플레이";
        public const string DisplayCategory = "화면";
        public const string AudioCategory = "오디오";
        public const string ControlsCategory = "조작";

        public const double OffsetStepMs = 5d;
        public const float NoteSpeedStep = 0.5f;
        public const float VolumeStep = 0.05f;

        private const string NextSongNote = "곡에 들어갈 때 적용됩니다. 일시정지 중 바꾸면 다음 곡부터 반영됩니다.";

        public static IReadOnlyList<string> Categories { get; } =
            new[] { GameplayCategory, DisplayCategory, AudioCategory,
                ControlsCategory };

        /// <summary>Rows of the song select options panel (right Shift). Same rows, same values.</summary>
        public static IReadOnlyList<string> PlayOptionIds { get; } = new[]
        {
            "gameplay.noteSpeed", "gameplay.judgementOffset",
            "gameplay.visualOffset", "gameplay.timingDisplay",
        };

        public static IReadOnlyList<SettingItem> Build(GameSettings settings,
            Action<int> beginKeyCapture, Action openSystemSound,
            IReadOnlyList<(int width, int height)> resolutions = null,
            Action beginCalibration = null, Action resetAll = null)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (beginKeyCapture == null)
                throw new ArgumentNullException(nameof(beginKeyCapture));
            if (openSystemSound == null)
                throw new ArgumentNullException(nameof(openSystemSound));

            var items = new List<SettingItem>
            {
                SettingItem.Value("gameplay.noteSpeed", GameplayCategory,
                    "노트 속도", "노트가 내려오는 속도입니다. " + NextSongNote,
                    () => settings.NoteSpeed.ToString("0.0",
                        CultureInfo.InvariantCulture),
                    direction => settings.SetNoteSpeed(Clamp(
                        (float)Math.Round(settings.NoteSpeed / NoteSpeedStep +
                            direction) * NoteSpeedStep,
                        GameSettings.MinimumNoteSpeed,
                        GameSettings.MaximumNoteSpeed))),
                SettingItem.Value("gameplay.visualOffset", GameplayCategory,
                    "화면 보정",
                    "+ 값이면 노트가 판정선에 더 늦게 도착해 보입니다. 판정에는 영향이 없고 즉시 적용됩니다.",
                    () => FormatMs(settings.VisualOffsetMs),
                    direction => settings.SetVisualOffsetMs(StepOffset(
                        settings.VisualOffsetMs, direction,
                        GameSettings.MaximumVisualOffsetMs))),
                SettingItem.Value("gameplay.judgementOffset", GameplayCategory,
                    "오디오 오프셋 (판정 보정)",
                    "+ 값이면 입력을 더 이르게 판정합니다. " + NextSongNote,
                    () => FormatMs(settings.JudgementOffsetMs),
                    direction => settings.SetJudgementOffsetMs(StepOffset(
                        settings.JudgementOffsetMs, direction,
                        GameSettings.MaximumJudgementOffsetMs))),
                SettingItem.Value("gameplay.timingDisplay", GameplayCategory,
                    "판정 타이밍 표시",
                    "EARLY/LATE는 Perfect+보다 어긋난 입력에만 표시합니다. 즉시 적용됩니다.",
                    () => TimingDisplayText(settings.TimingDisplay),
                    direction => settings.SetTimingDisplay(
                        Cycle(settings.TimingDisplay, direction))),

                SettingItem.Value("display.mode", DisplayCategory, "화면 모드",
                    "테두리 없는 전체 화면은 다른 창으로 빠르게 오갈 수 있습니다. 즉시 적용됩니다.",
                    () => DisplayModeText(settings.Display),
                    direction => settings.SetDisplayMode(
                        Cycle(settings.Display, direction))),
                SettingItem.Value("display.resolution", DisplayCategory, "해상도",
                    "모니터가 지원하는 해상도 중에서 고릅니다. 즉시 적용됩니다.",
                    () => ResolutionText(settings),
                    direction => StepResolution(settings, resolutions, direction),
                    () => resolutions != null && resolutions.Count > 0),
                SettingItem.Value("display.frameLimit", DisplayCategory,
                    "프레임 제한",
                    "높을수록 입력이 화면에 빨리 반영됩니다. 화면이 찢어져 보이면 수직동기화를 고르세요. 즉시 적용됩니다.",
                    () => FrameLimitText(settings.FrameLimit),
                    direction => settings.SetFrameLimit(StepChoice(
                        GameSettings.FrameLimits, settings.FrameLimit,
                        direction))),
                Toggle("display.showFps", DisplayCategory, "FPS 표시",
                    "화면 왼쪽 위에 초당 프레임 수를 보여 줍니다.",
                    () => settings.ShowFps, settings.SetShowFps),

                Volume("audio.master", "전체 볼륨", () => settings.MasterVolume,
                    settings.SetMasterVolume),
                Volume("audio.music", "배경 음악", () => settings.MusicVolume,
                    settings.SetMusicVolume),
                Volume("audio.sfx", "효과음", () => settings.SfxVolume,
                    settings.SetSfxVolume),
                Volume("audio.voice", "음성", () => settings.VoiceVolume,
                    settings.SetVoiceVolume),
                SettingItem.Value("audio.hitSound", AudioCategory, "히트 사운드",
                    "노트를 칠 때 나는 소리의 스타일입니다.",
                    () => HitSoundText(settings.HitSound),
                    direction => settings.SetHitSoundStyle(
                        Cycle(settings.HitSound, direction))),
                Toggle("audio.spatial", AudioCategory, "공간 음향", "히트 사운드에 약한 공간감을 줍니다.",
                    () => settings.SpatialAudio, settings.SetSpatialAudio),
                Toggle("audio.muteUnfocused", AudioCategory, "비활성화 시 음소거",
                    "게임 창이 포커스를 잃으면 소리를 끕니다.",
                    () => settings.MuteWhenUnfocused, settings.SetMuteWhenUnfocused),
                Toggle("audio.reduceBgm", AudioCategory, "음성 중 BGM 감소",
                    "캐릭터 음성이 나오는 동안 배경 음악을 줄입니다.",
                    () => settings.ReduceBgmDuringVoice,
                    settings.SetReduceBgmDuringVoice),
                Toggle("audio.keepBackground", AudioCategory, "백그라운드 재생",
                    "앱이 일시정지되어도 소리를 유지합니다.",
                    () => settings.KeepAudioInBackground,
                    settings.SetKeepAudioInBackground),
                SettingItem.Value("audio.bufferSize", AudioCategory,
                    "오디오 버퍼",
                    "작을수록 소리 지연이 줄지만 너무 작으면 소리가 끊깁니다. 게임을 다시 켜면 적용됩니다.",
                    () => settings.AudioBufferSize == 0 ? "기본"
                        : settings.AudioBufferSize.ToString(
                            CultureInfo.InvariantCulture) + " 샘플",
                    direction => settings.SetAudioBufferSize(StepChoice(
                        GameSettings.AudioBufferSizes, settings.AudioBufferSize,
                        direction))),
                SettingItem.Action("audio.outputDevice", AudioCategory,
                    "출력 장치", "시스템 소리 설정을 엽니다.", openSystemSound,
                    () => "시스템 기본"),
            };

            // Inserted after the four play rows so the tab reads top to bottom.
            int gameplayEnd = PlayOptionIds.Count;
            if (beginCalibration != null)
                items.Insert(gameplayEnd++, SettingItem.Action(
                    "gameplay.calibrate", GameplayCategory, "오프셋 자동 보정",
                    "박자 소리에 맞춰 아무 키나 " + OffsetCalibration.RequiredTaps +
                    "번 누르면 오디오 오프셋을 맞춰 줍니다. 곡 미리듣기는 잠시 꺼집니다.",
                    beginCalibration));
            if (resetAll != null)
                items.Insert(gameplayEnd, SettingItem.Action(
                    "gameplay.resetAll", GameplayCategory, "모든 설정 초기화",
                    "화면, 오디오, 레인 키까지 전부 기본값으로 되돌립니다. 두 번 눌러야 실행됩니다.",
                    resetAll));

            for (int lane = 0; lane < GameSettings.LaneCount; lane++)
            {
                int captured = lane;
                items.Add(SettingItem.Action("controls.lane" + (lane + 1),
                    ControlsCategory, "레인 " + (lane + 1) + " 키",
                    "선택한 뒤 새 키를 누르세요. ESC로 취소합니다. " + NextSongNote,
                    () => beginKeyCapture(captured),
                    () => KeyName(settings.GetLaneBinding(captured))));
            }
            // Space Tap is retired for new players; a saved ON can only be turned off.
            items.Add(SettingItem.Value("controls.spaceTap", ControlsCategory,
                "Space Tap (이전 설정)",
                "중앙 노트 Space 입력입니다. 더 이상 쓰지 않아 끄기만 할 수 있습니다.",
                () => settings.SpaceTapEnabled ? "켜짐" : "꺼짐",
                _ => settings.SetSpaceTapEnabled(false),
                () => settings.SpaceTapEnabled));
            items.Add(SettingItem.Action("controls.resetKeys", ControlsCategory,
                "키 초기화", "모든 레인 키를 기본값으로 되돌립니다.",
                settings.ResetBindings));
            return items;
        }

        public static string FormatMs(double value) =>
            value.ToString("+0;-0;0", CultureInfo.InvariantCulture) + " ms";

        public static string KeyName(string binding)
        {
            const string prefix = "<Keyboard>/";
            return binding != null && binding.StartsWith(prefix, StringComparison.Ordinal)
                ? binding.Substring(prefix.Length).ToUpperInvariant()
                : binding ?? string.Empty;
        }

        private static SettingItem Volume(string id, string label,
            Func<float> get, Action<float> set) =>
            SettingItem.Value(id, AudioCategory, label, "5% 단위로 조절합니다.",
                () => Math.Round(get() * 100f).ToString(
                    CultureInfo.InvariantCulture) + "%",
                direction => set(Clamp(
                    (float)Math.Round(get() / VolumeStep + direction) * VolumeStep,
                    0f, 1f)));

        private static SettingItem Toggle(string id, string category,
            string label, string description, Func<bool> get,
            Action<bool> set) =>
            SettingItem.Value(id, category, label, description,
                () => get() ? "켜짐" : "꺼짐", _ => set(!get()));

        private static double StepOffset(double current, int direction,
            double maximum) =>
            Math.Max(-maximum, Math.Min(maximum,
                Math.Round(current / OffsetStepMs + direction) * OffsetStepMs));

        private static float Clamp(float value, float minimum, float maximum) =>
            Math.Max(minimum, Math.Min(maximum, value));

        private static T Cycle<T>(T current, int direction) where T : Enum
        {
            Array values = Enum.GetValues(typeof(T));
            int index = Array.IndexOf(values, current);
            int next = ((index + Math.Sign(direction)) % values.Length +
                values.Length) % values.Length;
            return (T)values.GetValue(next);
        }

        public static string FrameLimitText(int limit) =>
            limit == GameSettings.FrameLimitVSync ? "수직동기화"
            : limit == GameSettings.FrameLimitUnlimited ? "무제한"
            : limit.ToString(CultureInfo.InvariantCulture) + " FPS";

        // Moves one place along a fixed list of choices and stops at the ends.
        private static int StepChoice(int[] choices, int current, int direction)
        {
            int index = Array.IndexOf(choices, current);
            index = Math.Max(0, Math.Min(choices.Length - 1,
                index + Math.Sign(direction)));
            return choices[index];
        }

        private static string ResolutionText(GameSettings settings) =>
            settings.ResolutionWidth == 0 ? "모니터 해상도"
            : settings.ResolutionWidth.ToString(CultureInfo.InvariantCulture) +
              " x " +
              settings.ResolutionHeight.ToString(CultureInfo.InvariantCulture);

        // Position 0 is "monitor resolution"; the list follows, smallest first.
        private static void StepResolution(GameSettings settings,
            IReadOnlyList<(int width, int height)> resolutions, int direction)
        {
            int index = 0;
            for (int i = 0; i < resolutions.Count; i++)
                if (resolutions[i].width == settings.ResolutionWidth &&
                    resolutions[i].height == settings.ResolutionHeight)
                    index = i + 1;
            index = Math.Max(0, Math.Min(resolutions.Count,
                index + Math.Sign(direction)));
            if (index == 0) settings.SetResolution(0, 0);
            else settings.SetResolution(resolutions[index - 1].width,
                resolutions[index - 1].height);
        }

        private static string DisplayModeText(GameSettings.DisplayMode mode)
        {
            switch (mode)
            {
                case GameSettings.DisplayMode.Fullscreen: return "전체 화면";
                case GameSettings.DisplayMode.Windowed: return "창";
                default: return "테두리 없는 전체 화면";
            }
        }

        private static string TimingDisplayText(
            GameSettings.TimingDisplayMode mode)
        {
            switch (mode)
            {
                case GameSettings.TimingDisplayMode.Off: return "끄기";
                case GameSettings.TimingDisplayMode.Milliseconds: return "ms 숫자";
                default: return "EARLY / LATE";
            }
        }

        private static string HitSoundText(GameSettings.HitSoundStyle style)
        {
            switch (style)
            {
                case GameSettings.HitSoundStyle.Soft: return "부드럽게";
                case GameSettings.HitSoundStyle.Sharp: return "선명하게";
                case GameSettings.HitSoundStyle.None: return "없음";
                default: return "기본";
            }
        }
    }
}
