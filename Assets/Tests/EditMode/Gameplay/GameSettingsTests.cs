using System;
using System.IO;
using NUnit.Framework;

namespace REmind.Gameplay.Tests
{
    public sealed class GameSettingsTests
    {
        private string path;

        [SetUp]
        public void SetUp() => path = Path.Combine(Path.GetTempPath(),
            "remind-settings-test-" + Guid.NewGuid().ToString("N") + ".json");

        [TearDown]
        public void TearDown()
        {
            foreach (string candidate in new[] { path, path + ".bak",
                         path + ".tmp" })
                if (File.Exists(candidate)) File.Delete(candidate);
        }

        [Test]
        public void SaveReload_PreservesVolumeOffsetAndBindings()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            Assert.AreEqual(1f, settings.MusicVolume);
            Assert.AreEqual(0d, settings.JudgementOffsetMs);
            Assert.AreEqual("<Keyboard>/z", settings.GetLaneBinding(0));
            Assert.IsFalse(settings.SpaceTapEnabled);
            settings.SetSpaceTapEnabled(true);
            settings.SetMusicVolume(0.35f);
            settings.SetMasterVolume(0.8f);
            settings.SetSfxVolume(0.6f);
            settings.SetVoiceVolume(0.7f);
            settings.SetHitSoundStyle(
                GameSettings.HitSoundStyle.Sharp);
            settings.SetSpatialAudio(true);
            settings.SetMuteWhenUnfocused(true);
            settings.SetReduceBgmDuringVoice(false);
            settings.SetKeepAudioInBackground(false);
            settings.SetJudgementOffsetMs(-45d);
            settings.SetLaneBinding(0, "<Keyboard>/a");
            settings.Save();

            GameSettings reloaded = GameSettings.LoadFile(path);
            Assert.AreEqual(0.35f, reloaded.MusicVolume);
            Assert.IsTrue(reloaded.SpaceTapEnabled);
            Assert.AreEqual(0.8f, reloaded.MasterVolume);
            Assert.AreEqual(0.6f, reloaded.SfxVolume);
            Assert.AreEqual(0.7f, reloaded.VoiceVolume);
            Assert.AreEqual(GameSettings.HitSoundStyle.Sharp,
                reloaded.HitSound);
            Assert.IsTrue(reloaded.SpatialAudio);
            Assert.IsTrue(reloaded.MuteWhenUnfocused);
            Assert.IsFalse(reloaded.ReduceBgmDuringVoice);
            Assert.IsFalse(reloaded.KeepAudioInBackground);
            Assert.AreEqual(-45d, reloaded.JudgementOffsetMs);
            Assert.AreEqual("<Keyboard>/a", reloaded.GetLaneBinding(0));
            Assert.AreEqual("<Keyboard>/rightShift",
                reloaded.GetLaneBinding(9));
        }

        [Test]
        public void InvalidValuesAndDuplicateKeysAreRejected()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetMusicVolume(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetMusicVolume(1.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetMasterVolume(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetSfxVolume(-0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetVoiceVolume(1.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetHitSoundStyle(
                    (GameSettings.HitSoundStyle)99));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetJudgementOffsetMs(201d));
            Assert.Throws<ArgumentException>(() =>
                settings.SetLaneBinding(0, "<Keyboard>/escape"));
            Assert.Throws<ArgumentException>(() =>
                settings.SetLaneBinding(0, "<Keyboard>/x"));
            Assert.Throws<ArgumentException>(() =>
                settings.SetLaneBinding(0, "<Keyboard>/F10"));
            foreach (string reserved in new[] { "tab", "enter", "numpadEnter",
                         "upArrow", "downArrow", "leftArrow", "rightArrow", "f5" })
                Assert.Throws<ArgumentException>(() =>
                    settings.SetLaneBinding(0, "<Keyboard>/" + reserved),
                    reserved);
            // Song-select-only keys stay usable as lane keys.
            foreach (string free in new[] { "space", "f", "r", "t", "q", "e" })
                Assert.DoesNotThrow(() =>
                    settings.SetLaneBinding(0, "<Keyboard>/" + free), free);
            settings.SetLaneBinding(0, "<Keyboard>/z");
            Assert.AreEqual("<Keyboard>/z", settings.GetLaneBinding(0));
        }

        [Test]
        public void LegacyVersionOne_MigratesAudioDefaultsWithoutLosingBindings()
        {
            File.WriteAllText(path,
                "{\"version\":1,\"musicVolume\":0.45," +
                "\"judgementOffsetMs\":-10," +
                "\"laneBindings\":[\"<Keyboard>/a\",\"<Keyboard>/x\"," +
                "\"<Keyboard>/c\",\"<Keyboard>/v\",\"<Keyboard>/m\"," +
                "\"<Keyboard>/comma\",\"<Keyboard>/period\"," +
                "\"<Keyboard>/slash\",\"<Keyboard>/leftShift\"," +
                "\"<Keyboard>/rightShift\"]}");
            GameSettings migrated = GameSettings.LoadFile(path);
            Assert.AreEqual(0.45f, migrated.MusicVolume);
            Assert.AreEqual(1f, migrated.MasterVolume);
            Assert.AreEqual(1f, migrated.SfxVolume);
            Assert.AreEqual(1f, migrated.VoiceVolume);
            Assert.AreEqual("<Keyboard>/a", migrated.GetLaneBinding(0));
            migrated.Save();
            Assert.IsFalse(migrated.SpaceTapEnabled);
            StringAssert.Contains("\"version\": 5", File.ReadAllText(path));
        }

        [Test]
        public void LegacyVersionTwo_DefaultsSpaceTapOffAndPreservesOtherSettings()
        {
            GameSettings original = GameSettings.LoadFile(path);
            original.SetLaneBinding(0, "<Keyboard>/space");
            original.SetMusicVolume(0.45f);
            original.SetMasterVolume(0.65f);
            original.SetJudgementOffsetMs(35d);
            original.SetSpatialAudio(true);
            original.Save();
            string legacy = File.ReadAllText(path).Replace("\"version\": 5", "\"version\": 2")
                .Replace("\"spaceTapEnabled\": false", "\"spaceTapEnabled\": true");
            File.WriteAllText(path, legacy);

            GameSettings migrated = GameSettings.LoadFile(path);
            Assert.IsFalse(migrated.SpaceTapEnabled);
            Assert.AreEqual("<Keyboard>/space", migrated.GetLaneBinding(0));
            Assert.AreEqual(0.45f, migrated.MusicVolume);
            Assert.AreEqual(0.65f, migrated.MasterVolume);
            Assert.AreEqual(35d, migrated.JudgementOffsetMs);
            Assert.IsTrue(migrated.SpatialAudio);
            migrated.Save();
            Assert.IsFalse(GameSettings.LoadFile(path).SpaceTapEnabled);
            StringAssert.Contains("\"version\": 5", File.ReadAllText(path));
        }

        [Test]
        public void SpaceTap_RejectsConflictingBindingWithoutChangingPreferences()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            settings.SetLaneBinding(0, "<Keyboard>/space");
            Assert.Throws<InvalidOperationException>(() => settings.SetSpaceTapEnabled(true));
            Assert.IsFalse(settings.SpaceTapEnabled);
            Assert.AreEqual("<Keyboard>/space", settings.GetLaneBinding(0));

            settings.SetLaneBinding(0, "<Keyboard>/a");
            settings.SetSpaceTapEnabled(true);
            Assert.Throws<ArgumentException>(() => settings.SetLaneBinding(1, "<Keyboard>/Space"));
            Assert.IsTrue(settings.SpaceTapEnabled);
            Assert.AreEqual("<Keyboard>/x", settings.GetLaneBinding(1));
            settings.SetMusicVolume(0.3f);
            settings.SetJudgementOffsetMs(-15d);
            settings.ResetBindings();
            settings.Save();
            Assert.IsTrue(GameSettings.LoadFile(path).SpaceTapEnabled);

            settings.SetSpaceTapEnabled(false);
            settings.SetLaneBinding(0, "<Keyboard>/space");
            settings.Save();
            GameSettings reloaded = GameSettings.LoadFile(path);
            Assert.IsFalse(reloaded.SpaceTapEnabled);
            Assert.AreEqual("<Keyboard>/space", reloaded.GetLaneBinding(0));
            Assert.AreEqual(0.3f, reloaded.MusicVolume);
            Assert.AreEqual(-15d, reloaded.JudgementOffsetMs);
        }

        [Test]
        public void GameplayDisplayPreferences_SaveReloadAndValidate()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            Assert.AreEqual(GameSettings.DefaultNoteSpeed, settings.NoteSpeed);
            Assert.AreEqual(0d, settings.VisualOffsetMs);
            Assert.AreEqual(GameSettings.TimingDisplayMode.EarlyLate,
                settings.TimingDisplay);

            settings.SetNoteSpeed(9.5f);
            settings.SetVisualOffsetMs(-35d);
            settings.SetTimingDisplay(GameSettings.TimingDisplayMode.Milliseconds);
            settings.Save();

            GameSettings reloaded = GameSettings.LoadFile(path);
            Assert.AreEqual(9.5f, reloaded.NoteSpeed);
            Assert.AreEqual(-35d, reloaded.VisualOffsetMs);
            Assert.AreEqual(GameSettings.TimingDisplayMode.Milliseconds,
                reloaded.TimingDisplay);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetNoteSpeed(GameSettings.MinimumNoteSpeed - 0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetNoteSpeed(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetVisualOffsetMs(201d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                settings.SetTimingDisplay((GameSettings.TimingDisplayMode)9));
            Assert.AreEqual(9.5f, settings.NoteSpeed);
        }

        [Test]
        public void LegacyVersionFour_DefaultsScreenPreferences()
        {
            GameSettings original = GameSettings.LoadFile(path);
            original.SetNoteSpeed(3f);
            original.SetDisplayMode(GameSettings.DisplayMode.Windowed);
            original.SetResolution(1280, 720);
            original.SetFrameLimit(60);
            original.SetShowFps(true);
            original.SetAudioBufferSize(512);
            original.Save();
            File.WriteAllText(path, File.ReadAllText(path)
                .Replace("\"version\": 5", "\"version\": 4"));

            GameSettings migrated = GameSettings.LoadFile(path);
            Assert.AreEqual(3f, migrated.NoteSpeed);
            Assert.AreEqual(GameSettings.DisplayMode.Borderless, migrated.Display);
            Assert.AreEqual(0, migrated.ResolutionWidth);
            Assert.AreEqual(0, migrated.ResolutionHeight);
            Assert.AreEqual(GameSettings.DefaultFrameLimit, migrated.FrameLimit);
            Assert.IsFalse(migrated.ShowFps);
            Assert.AreEqual(0, migrated.AudioBufferSize);
        }

        [Test]
        public void ScreenPreferences_SaveReloadAndRejectBadValues()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            settings.SetDisplayMode(GameSettings.DisplayMode.Fullscreen);
            settings.SetResolution(1920, 1080);
            settings.SetFrameLimit(GameSettings.FrameLimitUnlimited);
            settings.SetShowFps(true);
            settings.SetAudioBufferSize(512);
            settings.Save();

            GameSettings reloaded = GameSettings.LoadFile(path);
            Assert.AreEqual(GameSettings.DisplayMode.Fullscreen, reloaded.Display);
            Assert.AreEqual(1920, reloaded.ResolutionWidth);
            Assert.AreEqual(1080, reloaded.ResolutionHeight);
            Assert.AreEqual(GameSettings.FrameLimitUnlimited, reloaded.FrameLimit);
            Assert.IsTrue(reloaded.ShowFps);
            Assert.AreEqual(512, reloaded.AudioBufferSize);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                reloaded.SetDisplayMode((GameSettings.DisplayMode)9));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                reloaded.SetResolution(100, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                reloaded.SetResolution(1920, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                reloaded.SetFrameLimit(75));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                reloaded.SetAudioBufferSize(300));
        }

        [Test]
        public void ResetAll_RestoresEveryDefault()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            settings.SetNoteSpeed(3f);
            settings.SetFrameLimit(60);
            settings.SetLaneBinding(0, "<Keyboard>/a");
            settings.ResetAll();
            settings.Save();

            GameSettings reloaded = GameSettings.LoadFile(path);
            Assert.AreEqual(GameSettings.DefaultNoteSpeed, reloaded.NoteSpeed);
            Assert.AreEqual(GameSettings.DefaultFrameLimit, reloaded.FrameLimit);
            Assert.AreEqual(GameSettings.DefaultLaneBinding(0),
                reloaded.GetLaneBinding(0));
        }

        [Test]
        public void LegacyVersionThree_DefaultsGameplayDisplayPreferences()
        {
            GameSettings original = GameSettings.LoadFile(path);
            original.SetNoteSpeed(3f);
            original.SetJudgementOffsetMs(20d);
            original.Save();
            File.WriteAllText(path, File.ReadAllText(path)
                .Replace("\"version\": 5", "\"version\": 3"));

            GameSettings migrated = GameSettings.LoadFile(path);
            Assert.AreEqual(GameSettings.DefaultNoteSpeed, migrated.NoteSpeed);
            Assert.AreEqual(0d, migrated.VisualOffsetMs);
            Assert.AreEqual(GameSettings.TimingDisplayMode.EarlyLate,
                migrated.TimingDisplay);
            Assert.AreEqual(20d, migrated.JudgementOffsetMs);
        }

        [Test]
        public void InvalidNoteSpeedInFile_FallsBackToBackup()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            settings.SetNoteSpeed(4f);
            settings.Save();
            settings.Save();
            File.WriteAllText(path, File.ReadAllText(path)
                .Replace("\"noteSpeed\": 4.0", "\"noteSpeed\": 0.0"));

            Assert.AreEqual(4f, GameSettings.LoadFile(path).NoteSpeed);
        }

        [Test]
        public void CustomStorage_ReceivesSavedDocumentAndSkipsInvalidCandidates()
        {
            var storage = new MemoryStorage("{not json");
            GameSettings settings = GameSettings.Load(storage);
            Assert.AreEqual(GameSettings.DefaultNoteSpeed, settings.NoteSpeed);
            settings.SetNoteSpeed(12f);
            settings.Save();

            GameSettings reloaded = GameSettings.Load(
                new MemoryStorage("{not json", storage.Written));
            Assert.AreEqual(12f, reloaded.NoteSpeed);
        }

        private sealed class MemoryStorage : IGameSettingsStorage
        {
            private readonly string[] candidates;
            public string Written { get; private set; }

            public MemoryStorage(params string[] candidates) =>
                this.candidates = candidates;

            public System.Collections.Generic.IEnumerable<string> ReadCandidates() =>
                candidates;

            public void Write(string document) => Written = document;
        }

        [Test]
        public void CorruptCurrentFile_RecoversLastSavedBackup()
        {
            GameSettings settings = GameSettings.LoadFile(path);
            settings.SetMusicVolume(0.4f);
            settings.Save();
            settings.SetMusicVolume(0.8f);
            settings.Save();
            File.WriteAllText(path, "{not json");

            GameSettings recovered = GameSettings.LoadFile(path);
            Assert.AreEqual(0.4f, recovered.MusicVolume);
        }
    }
}
