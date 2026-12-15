using System;
using REmind.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace REmind.Gameplay
{
    /// <summary>
    /// Player preferences, kept separate from scores and favorites. This class
    /// owns the format and validation; IGameSettingsStorage only moves text,
    /// so a cloud backend can replace the local file later.
    /// </summary>
    public sealed class GameSettings
    {
        public enum HitSoundStyle { Default, Soft, Sharp, None }
        public enum TimingDisplayMode { Off, EarlyLate, Milliseconds }
        public enum DisplayMode { Borderless, Fullscreen, Windowed }

        public const int LaneCount = RhythmKeyboardBindings.LaneCount;
        public const int CurrentVersion = 5;
        public const double MaximumJudgementOffsetMs = 200d;
        public const double MaximumVisualOffsetMs = 200d;
        public const float MinimumNoteSpeed = 1f;
        public const float MaximumNoteSpeed = 20f;
        // Matches the Game scene's authored speed before this setting existed.
        public const float DefaultNoteSpeed = 7.5f;
        public const int FrameLimitVSync = 0;
        public const int FrameLimitUnlimited = -1;
        public const int DefaultFrameLimit = 240;
        /// <summary>Frame limit choices in the order the settings row cycles them.</summary>
        public static readonly int[] FrameLimits =
            { FrameLimitVSync, 60, 120, 144, 240, 480, FrameLimitUnlimited };
        /// <summary>Audio buffer choices in samples. 0 keeps the project default.</summary>
        public static readonly int[] AudioBufferSizes = { 0, 128, 256, 512, 1024 };

        [Serializable]
        private sealed class SaveDocument
        {
            public int version = CurrentVersion;
            public float musicVolume = 1f;
            public float masterVolume = 1f;
            public float sfxVolume = 1f;
            public float voiceVolume = 1f;
            public HitSoundStyle hitSoundStyle;
            public bool spatialAudio;
            public bool muteWhenUnfocused;
            public bool reduceBgmDuringVoice = true;
            public bool keepAudioInBackground = true;
            public double judgementOffsetMs;
            public bool spaceTapEnabled;
            public string[] laneBindings = RhythmKeyboardBindings.CopyDefaults();
            public float noteSpeed = DefaultNoteSpeed;
            public double visualOffsetMs;
            public TimingDisplayMode timingDisplay = TimingDisplayMode.EarlyLate;
            public DisplayMode displayMode;
            // 0 x 0 means the monitor's own resolution.
            public int resolutionWidth;
            public int resolutionHeight;
            public int frameLimit = DefaultFrameLimit;
            public bool showFps;
            public int audioBufferSize;
        }

        private readonly IGameSettingsStorage storage;
        private SaveDocument document;

        private GameSettings(IGameSettingsStorage storage,
            SaveDocument document)
        {
            this.storage = storage;
            this.document = document;
        }

        public float MusicVolume => document.musicVolume;
        public float MasterVolume => document.masterVolume;
        public float SfxVolume => document.sfxVolume;
        public float VoiceVolume => document.voiceVolume;
        public HitSoundStyle HitSound => document.hitSoundStyle;
        public bool SpatialAudio => document.spatialAudio;
        public bool MuteWhenUnfocused => document.muteWhenUnfocused;
        public bool ReduceBgmDuringVoice => document.reduceBgmDuringVoice;
        public bool KeepAudioInBackground => document.keepAudioInBackground;
        public double JudgementOffsetMs => document.judgementOffsetMs;
        public bool SpaceTapEnabled => document.spaceTapEnabled;
        public float NoteSpeed => document.noteSpeed;
        /// <summary>Positive values make notes reach the judge line later on screen.</summary>
        public double VisualOffsetMs => document.visualOffsetMs;
        public TimingDisplayMode TimingDisplay => document.timingDisplay;
        public DisplayMode Display => document.displayMode;
        /// <summary>0 with ResolutionHeight 0 means the monitor's own resolution.</summary>
        public int ResolutionWidth => document.resolutionWidth;
        public int ResolutionHeight => document.resolutionHeight;
        /// <summary>FrameLimitVSync, FrameLimitUnlimited, or frames per second.</summary>
        public int FrameLimit => document.frameLimit;
        public bool ShowFps => document.showFps;
        /// <summary>Samples per audio buffer; 0 keeps the project default. Read at launch.</summary>
        public int AudioBufferSize => document.audioBufferSize;

        public static GameSettings Load(IGameSettingsStorage storage)
        {
            if (storage == null) throw new ArgumentNullException(nameof(storage));
            foreach (string candidate in storage.ReadCandidates())
            {
                SaveDocument document = Parse(candidate);
                if (document != null) return new GameSettings(storage, document);
            }
            return new GameSettings(storage, new SaveDocument());
        }

        public static GameSettings LoadFile(string path) =>
            Load(new LocalFileGameSettingsStorage(path));

        public void Save() => storage.Write(JsonUtility.ToJson(document, true));

        public void SetSpaceTapEnabled(bool value)
        {
            if (value)
                for (int lane = 0; lane < LaneCount; lane++)
                    if (IsSpaceBinding(document.laneBindings[lane]))
                        throw new InvalidOperationException(
                            "Space is assigned to a lane. Change that key before enabling Space Tap.");
            document.spaceTapEnabled = value;
        }

        public void SetMusicVolume(float value) =>
            document.musicVolume = ValidateVolume(value);

        public void SetMasterVolume(float value) =>
            document.masterVolume = ValidateVolume(value);

        public void SetSfxVolume(float value) =>
            document.sfxVolume = ValidateVolume(value);

        public void SetVoiceVolume(float value) =>
            document.voiceVolume = ValidateVolume(value);

        public void SetHitSoundStyle(HitSoundStyle value)
        {
            if (!Enum.IsDefined(typeof(HitSoundStyle), value))
                throw new ArgumentOutOfRangeException(nameof(value));
            document.hitSoundStyle = value;
        }

        public void SetSpatialAudio(bool value) => document.spatialAudio = value;
        public void SetMuteWhenUnfocused(bool value) =>
            document.muteWhenUnfocused = value;
        public void SetReduceBgmDuringVoice(bool value) =>
            document.reduceBgmDuringVoice = value;
        public void SetKeepAudioInBackground(bool value) =>
            document.keepAudioInBackground = value;

        public void SetJudgementOffsetMs(double value)
        {
            if (!IsValidOffset(value, MaximumJudgementOffsetMs))
                throw new ArgumentOutOfRangeException(nameof(value));
            document.judgementOffsetMs = value;
        }

        public void SetVisualOffsetMs(double value)
        {
            if (!IsValidOffset(value, MaximumVisualOffsetMs))
                throw new ArgumentOutOfRangeException(nameof(value));
            document.visualOffsetMs = value;
        }

        public void SetNoteSpeed(float value)
        {
            if (!IsValidNoteSpeed(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            document.noteSpeed = value;
        }

        public void SetTimingDisplay(TimingDisplayMode value)
        {
            if (!Enum.IsDefined(typeof(TimingDisplayMode), value))
                throw new ArgumentOutOfRangeException(nameof(value));
            document.timingDisplay = value;
        }

        public void SetDisplayMode(DisplayMode value)
        {
            if (!Enum.IsDefined(typeof(DisplayMode), value))
                throw new ArgumentOutOfRangeException(nameof(value));
            document.displayMode = value;
        }

        /// <summary>Pass 0, 0 to follow the monitor's own resolution.</summary>
        public void SetResolution(int width, int height)
        {
            if (!IsValidResolution(width, height))
                throw new ArgumentOutOfRangeException(nameof(width));
            document.resolutionWidth = width;
            document.resolutionHeight = height;
        }

        public void SetFrameLimit(int value)
        {
            if (Array.IndexOf(FrameLimits, value) < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            document.frameLimit = value;
        }

        public void SetShowFps(bool value) => document.showFps = value;

        public void SetAudioBufferSize(int value)
        {
            if (Array.IndexOf(AudioBufferSizes, value) < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            document.audioBufferSize = value;
        }

        /// <summary>Returns every setting, lane keys included, to its default.</summary>
        public void ResetAll() => document = new SaveDocument();

        public string GetLaneBinding(int lane)
        {
            if (lane < 0 || lane >= LaneCount)
                throw new ArgumentOutOfRangeException(nameof(lane));
            return document.laneBindings[lane];
        }

        /// <summary>The one key that opens Settings on every screen.</summary>
        public const string SettingsShortcutBinding = "<Keyboard>/f10";

        /// <summary>
        /// Keys every menu uses, so they cannot be lane keys. Song-select-only
        /// keys (Space, Shift, letters) stay free: they are never read during
        /// play and Shift is a default lane key. Saved files are not
        /// re-checked, so an old binding still loads.
        /// </summary>
        private static readonly string[] ReservedBindings =
        {
            SettingsShortcutBinding, "<Keyboard>/tab", "<Keyboard>/enter",
            "<Keyboard>/numpadEnter", "<Keyboard>/upArrow",
            "<Keyboard>/downArrow", "<Keyboard>/leftArrow",
            "<Keyboard>/rightArrow",
            // Quick restart is held during play, so it can never be a lane.
            "<Keyboard>/f5",
        };

        public static bool IsReservedBinding(string path)
        {
            foreach (string reserved in ReservedBindings)
                if (string.Equals(path, reserved,
                        StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public void SetLaneBinding(int lane, string path)
        {
            if (lane < 0 || lane >= LaneCount)
                throw new ArgumentOutOfRangeException(nameof(lane));
            if (!IsValidBinding(path))
                throw new ArgumentException("A valid gameplay key is required.",
                    nameof(path));
            if (string.Equals(path, SettingsShortcutBinding,
                    StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("F10 is reserved for opening Settings.",
                    nameof(path));
            if (IsReservedBinding(path))
                throw new ArgumentException(
                    "That key is reserved for menus (Tab, Enter, arrow keys, F5).",
                    nameof(path));
            if (document.spaceTapEnabled && IsSpaceBinding(path))
                throw new ArgumentException("Space is reserved for Central Tap. Disable Space Tap first.",
                    nameof(path));
            for (int i = 0; i < LaneCount; i++)
                if (i != lane && string.Equals(document.laneBindings[i], path,
                        StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("That key is already assigned to another lane.",
                        nameof(path));
            document.laneBindings[lane] = path;
        }

        public void ResetBindings() =>
            document.laneBindings = RhythmKeyboardBindings.CopyDefaults();

        public static string DefaultLaneBinding(int lane)
        {
            if (lane < 0 || lane >= LaneCount)
                throw new ArgumentOutOfRangeException(nameof(lane));
            return RhythmKeyboardBindings.GetDefault(lane);
        }

        private static float ValidateVolume(float value)
        {
            if (!IsValidVolume(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            return value;
        }

        private static bool IsValidBinding(string path)
        {
            const string prefix = "<Keyboard>/";
            if (string.IsNullOrWhiteSpace(path) ||
                !path.StartsWith(prefix, StringComparison.Ordinal) ||
                path.Length == prefix.Length ||
                string.Equals(path, prefix + "escape",
                    StringComparison.OrdinalIgnoreCase))
                return false;
            for (int i = prefix.Length; i < path.Length; i++)
                if (!char.IsLetterOrDigit(path[i])) return false;
            return Enum.TryParse(path.Substring(prefix.Length), true,
                       out Key key) && Enum.IsDefined(typeof(Key), key) &&
                   key != Key.None && key != Key.Escape;
        }

        private static SaveDocument Parse(string json)
        {
            try
            {
                SaveDocument result = JsonUtility.FromJson<SaveDocument>(json);
                if (result == null || result.version < 1 ||
                    result.version > CurrentVersion ||
                    !IsValidVolume(result.musicVolume) ||
                    !IsValidOffset(result.judgementOffsetMs,
                        MaximumJudgementOffsetMs) ||
                    result.laneBindings == null ||
                    result.laneBindings.Length != LaneCount)
                    throw new FormatException("Unsupported player settings format.");
                if (result.version == 1)
                {
                    result.masterVolume = 1f;
                    result.sfxVolume = 1f;
                    result.voiceVolume = 1f;
                    result.hitSoundStyle = HitSoundStyle.Default;
                    result.spatialAudio = false;
                    result.muteWhenUnfocused = false;
                    result.reduceBgmDuringVoice = true;
                    result.keepAudioInBackground = true;
                    result.version = 2;
                }
                if (result.version == 2)
                {
                    result.spaceTapEnabled = false;
                    result.version = 3;
                }
                if (result.version == 3)
                {
                    result.noteSpeed = DefaultNoteSpeed;
                    result.visualOffsetMs = 0d;
                    result.timingDisplay = TimingDisplayMode.EarlyLate;
                    result.version = 4;
                }
                if (result.version == 4)
                {
                    result.displayMode = DisplayMode.Borderless;
                    result.resolutionWidth = 0;
                    result.resolutionHeight = 0;
                    result.frameLimit = DefaultFrameLimit;
                    result.showFps = false;
                    result.audioBufferSize = 0;
                    result.version = 5;
                }
                if (!IsValidVolume(result.masterVolume) ||
                    !IsValidVolume(result.sfxVolume) ||
                    !IsValidVolume(result.voiceVolume) ||
                    !Enum.IsDefined(typeof(HitSoundStyle),
                        result.hitSoundStyle))
                    throw new FormatException("Invalid audio preferences.");
                if (!IsValidNoteSpeed(result.noteSpeed) ||
                    !IsValidOffset(result.visualOffsetMs, MaximumVisualOffsetMs) ||
                    !Enum.IsDefined(typeof(TimingDisplayMode),
                        result.timingDisplay))
                    throw new FormatException("Invalid gameplay display preferences.");
                if (!Enum.IsDefined(typeof(DisplayMode), result.displayMode) ||
                    !IsValidResolution(result.resolutionWidth,
                        result.resolutionHeight) ||
                    Array.IndexOf(FrameLimits, result.frameLimit) < 0 ||
                    Array.IndexOf(AudioBufferSizes, result.audioBufferSize) < 0)
                    throw new FormatException("Invalid screen or audio buffer preferences.");
                for (int i = 0; i < LaneCount; i++)
                {
                    if (!IsValidBinding(result.laneBindings[i]))
                        throw new FormatException("Invalid lane binding.");
                    if (result.spaceTapEnabled && IsSpaceBinding(result.laneBindings[i]))
                        throw new FormatException("Space cannot be a lane key while Space Tap is enabled.");
                    for (int j = 0; j < i; j++)
                        if (string.Equals(result.laneBindings[i],
                                result.laneBindings[j],
                                StringComparison.OrdinalIgnoreCase))
                            throw new FormatException("Duplicate lane binding.");
                }
                return result;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Ignoring unreadable player settings: " +
                    exception.Message);
                return null;
            }
        }

        private static bool IsValidVolume(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value) &&
            value >= 0f && value <= 1f;

        private static bool IsValidOffset(double value, double maximum) =>
            !double.IsNaN(value) && !double.IsInfinity(value) &&
            Math.Abs(value) <= maximum;

        private static bool IsValidNoteSpeed(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value) &&
            value >= MinimumNoteSpeed && value <= MaximumNoteSpeed;

        private static bool IsValidResolution(int width, int height) =>
            (width == 0 && height == 0) ||
            (width >= 640 && width <= 16384 && height >= 360 && height <= 16384);

        private static bool IsSpaceBinding(string binding) =>
            string.Equals(binding, "<Keyboard>/space", StringComparison.OrdinalIgnoreCase);
    }
}
