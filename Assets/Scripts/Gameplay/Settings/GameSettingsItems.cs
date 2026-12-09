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
        public const string AudioCategory = "오디오";
        public const string ControlsCategory = "조작";

        public const double OffsetStepMs = 5d;
        public const float NoteSpeedStep = 0.5f;
        public const float VolumeStep = 0.05f;

        private const string NextSongNote = "곡에 들어갈 때 적용됩니다. 일시정지 중 바꾸면 다음 곡부터 반영됩니다.";

        public static IReadOnlyList<string> Categories { get; } =
            new[] { GameplayCategory, AudioCategory, ControlsCategory };

        public static IReadOnlyList<SettingItem> Build(GameSettings settings,
            Action<int> beginKeyCapture, Action openSystemSound)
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
                Toggle("audio.spatial", "공간 음향", "히트 사운드에 약한 공간감을 줍니다.",
                    () => settings.SpatialAudio, settings.SetSpatialAudio),
                Toggle("audio.muteUnfocused", "비활성화 시 음소거",
                    "게임 창이 포커스를 잃으면 소리를 끕니다.",
                    () => settings.MuteWhenUnfocused, settings.SetMuteWhenUnfocused),
                Toggle("audio.reduceBgm", "음성 중 BGM 감소",
                    "캐릭터 음성이 나오는 동안 배경 음악을 줄입니다.",
                    () => settings.ReduceBgmDuringVoice,
                    settings.SetReduceBgmDuringVoice),
                Toggle("audio.keepBackground", "백그라운드 재생",
                    "앱이 일시정지되어도 소리를 유지합니다.",
                    () => settings.KeepAudioInBackground,
                    settings.SetKeepAudioInBackground),
                SettingItem.Action("audio.outputDevice", AudioCategory,
                    "출력 장치", "시스템 소리 설정을 엽니다.", openSystemSound,
                    () => "시스템 기본"),
            };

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

        private static SettingItem Toggle(string id, string label,
            string description, Func<bool> get, Action<bool> set) =>
            SettingItem.Value(id, AudioCategory, label, description,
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
