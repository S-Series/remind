using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace REmind.Gameplay.Tests
{
    public sealed class GameSettingsItemsTests
    {
        private string path;
        private GameSettings settings;
        private readonly List<int> capturedLanes = new();
        private IReadOnlyList<SettingItem> items;

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(),
                "remind-settings-items-" + Guid.NewGuid().ToString("N") + ".json");
            settings = GameSettings.LoadFile(path);
            capturedLanes.Clear();
            items = GameSettingsItems.Build(settings, capturedLanes.Add, () => { },
                new[] { (1280, 720), (1920, 1080) });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(candidate)) File.Delete(candidate);
        }

        private SettingItem Item(string id)
        {
            foreach (SettingItem item in items)
                if (item.Id == id) return item;
            Assert.Fail("Missing setting row " + id);
            return null;
        }

        [Test]
        public void EveryCategoryHasRowsAndIdsAreUnique()
        {
            var ids = new HashSet<string>();
            foreach (SettingItem item in items)
            {
                Assert.IsTrue(ids.Add(item.Id), "Duplicate row " + item.Id);
                CollectionAssert.Contains(GameSettingsItems.Categories, item.Category);
            }
            foreach (string category in GameSettingsItems.Categories)
            {
                bool found = false;
                foreach (SettingItem item in items)
                    found |= item.Category == category;
                Assert.IsTrue(found, category);
            }
        }

        [Test]
        public void NoteSpeed_StepsByHalfAndStopsAtBounds()
        {
            SettingItem speed = Item("gameplay.noteSpeed");
            Assert.AreEqual("7.5", speed.ValueText);
            speed.Step(1);
            Assert.AreEqual(8f, settings.NoteSpeed);
            settings.SetNoteSpeed(GameSettings.MaximumNoteSpeed);
            speed.Step(1);
            Assert.AreEqual(GameSettings.MaximumNoteSpeed, settings.NoteSpeed);
            settings.SetNoteSpeed(GameSettings.MinimumNoteSpeed);
            speed.Step(-1);
            Assert.AreEqual(GameSettings.MinimumNoteSpeed, settings.NoteSpeed);
        }

        [Test]
        public void Offsets_StepByFiveMsAndClampAtTwoHundred()
        {
            SettingItem visual = Item("gameplay.visualOffset");
            visual.Step(-1);
            Assert.AreEqual(-5d, settings.VisualOffsetMs);
            Assert.AreEqual("-5 ms", visual.ValueText);
            settings.SetVisualOffsetMs(200d);
            visual.Step(1);
            Assert.AreEqual(200d, settings.VisualOffsetMs);

            SettingItem judgement = Item("gameplay.judgementOffset");
            judgement.Step(1);
            Assert.AreEqual(5d, settings.JudgementOffsetMs);
            Assert.AreEqual(200d, settings.VisualOffsetMs,
                "Judgement and visual offsets are separate values.");
        }

        [Test]
        public void FrameLimit_StepsThroughChoicesAndStopsAtEnds()
        {
            SettingItem limit = Item("display.frameLimit");
            Assert.AreEqual("240 FPS", limit.ValueText);
            limit.Step(1);
            limit.Step(1);
            limit.Step(1);
            Assert.AreEqual(GameSettings.FrameLimitUnlimited, settings.FrameLimit);
            Assert.AreEqual("무제한", limit.ValueText);
            for (int i = 0; i < 10; i++) limit.Step(-1);
            Assert.AreEqual(GameSettings.FrameLimitVSync, settings.FrameLimit);
            Assert.AreEqual("수직동기화", limit.ValueText);
        }

        [Test]
        public void Resolution_StepsFromMonitorThroughTheList()
        {
            SettingItem resolution = Item("display.resolution");
            Assert.AreEqual("모니터 해상도", resolution.ValueText);
            resolution.Step(1);
            Assert.AreEqual("1280 x 720", resolution.ValueText);
            resolution.Step(1);
            resolution.Step(1);
            Assert.AreEqual(1920, settings.ResolutionWidth);
            Assert.AreEqual(1080, settings.ResolutionHeight);
            resolution.Step(-1);
            resolution.Step(-1);
            resolution.Step(-1);
            Assert.AreEqual(0, settings.ResolutionWidth);
        }

        [Test]
        public void PlayOptions_AreAllGameplayRows()
        {
            foreach (string id in GameSettingsItems.PlayOptionIds)
                Assert.AreEqual(GameSettingsItems.GameplayCategory,
                    Item(id).Category, id);
        }

        [Test]
        public void TimingDisplay_CyclesThroughAllModes()
        {
            SettingItem display = Item("gameplay.timingDisplay");
            var seen = new HashSet<GameSettings.TimingDisplayMode>();
            for (int i = 0; i < 3; i++)
            {
                seen.Add(settings.TimingDisplay);
                display.Activate();
            }
            Assert.AreEqual(3, seen.Count);
            Assert.AreEqual(GameSettings.TimingDisplayMode.EarlyLate,
                settings.TimingDisplay);
            display.Step(-1);
            Assert.AreEqual(GameSettings.TimingDisplayMode.Off,
                settings.TimingDisplay);
        }

        [Test]
        public void Volume_StepsByFivePercentWithinRange()
        {
            SettingItem music = Item("audio.music");
            music.Step(-1);
            Assert.AreEqual(0.95f, settings.MusicVolume, 0.0001f);
            Assert.AreEqual("95%", music.ValueText);
            music.Step(1);
            music.Step(1);
            Assert.AreEqual(1f, settings.MusicVolume, 0.0001f);
        }

        [Test]
        public void LaneRows_StartKeyCaptureForTheirLane()
        {
            SettingItem lane = Item("controls.lane3");
            Assert.AreEqual(SettingItem.ItemKind.Action, lane.Kind);
            Assert.IsFalse(lane.Step(1), "Action rows ignore left/right.");
            lane.Activate();
            CollectionAssert.AreEqual(new[] { 2 }, capturedLanes);
            Assert.AreEqual("C", lane.ValueText);
        }

        [Test]
        public void LegacySpaceTap_ShowsOnlyWhileOnAndCanOnlyTurnOff()
        {
            SettingItem spaceTap = Item("controls.spaceTap");
            Assert.IsFalse(spaceTap.IsVisible);
            settings.SetSpaceTapEnabled(true);
            Assert.IsTrue(spaceTap.IsVisible);
            spaceTap.Step(1);
            Assert.IsFalse(settings.SpaceTapEnabled);
            Assert.IsFalse(spaceTap.IsVisible);
        }

        [Test]
        public void ResetKeys_RestoresDefaults()
        {
            settings.SetLaneBinding(0, "<Keyboard>/q");
            Item("controls.resetKeys").Activate();
            Assert.AreEqual("<Keyboard>/z", settings.GetLaneBinding(0));
        }
    }
}
