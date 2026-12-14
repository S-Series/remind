using System;
using System.IO;
using NUnit.Framework;
using REmind.Common.UI;
using REmind.Gameplay.Presentation;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class JudgementTimingTextTests
    {
        [Test]
        public void EarlyLate_HidesPerfectPlusAndExact()
        {
            const GameSettings.TimingDisplayMode mode =
                GameSettings.TimingDisplayMode.EarlyLate;
            Assert.IsNull(JudgementTimingText.Format(mode, JudgeResult.PerfectPlus,
                TimingSide.Early, -3d));
            Assert.AreEqual(JudgementTimingText.Early, JudgementTimingText.Format(
                mode, JudgeResult.Perfect, TimingSide.Early, -30d));
            Assert.AreEqual(JudgementTimingText.Late, JudgementTimingText.Format(
                mode, JudgeResult.Great, TimingSide.Late, 70d));
            Assert.IsNull(JudgementTimingText.Format(mode, JudgeResult.Perfect,
                TimingSide.Exact, 0d));
        }

        [Test]
        public void OffAndMilliseconds()
        {
            Assert.IsNull(JudgementTimingText.Format(
                GameSettings.TimingDisplayMode.Off, JudgeResult.Great,
                TimingSide.Late, 70d));
            Assert.AreEqual("-12.500 ms", JudgementTimingText.Format(
                GameSettings.TimingDisplayMode.Milliseconds,
                JudgeResult.PerfectPlus, TimingSide.Early, -12.5d));
        }
    }

    public sealed class SettingsPopupTests
    {
        private const string PrefabPath = "Assets/Prefabs/UI/SettingsPopup.prefab";

        [Test]
        public void Prefab_BuildsRowsFromItemsSavesAndCloses()
        {
            string path = Path.Combine(Path.GetTempPath(),
                "remind-settings-popup-" + Guid.NewGuid().ToString("N") + ".json");
            GameObject instance = null;
            try
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                Assert.IsNotNull(prefab, "Run ReMind/Build Settings Popup first.");
                instance = UnityEngine.Object.Instantiate(prefab);
                SettingsPopupController popup =
                    instance.GetComponent<SettingsPopupController>();
                Assert.IsNotNull(popup);
                Assert.IsNotNull(instance.GetComponent<OverlayPresentation>(),
                    "The shipped popup animates in and out.");
                // Edit Mode runs no coroutines, so the open animation would never
                // finish. The motion is covered by the play smoke run instead.
                UnityEngine.Object.DestroyImmediate(
                    instance.GetComponent<OverlayPresentation>());

                GameSettings settings = GameSettings.LoadFile(path);
                int changes = 0;
                Assert.IsTrue(popup.Open(settings, null, () => changes++));
                Assert.IsTrue(popup.IsOpen);
                Assert.AreEqual(GameSettingsItems.GameplayCategory,
                    popup.CurrentCategory);
                Assert.AreEqual(6, popup.VisibleRows.Count,
                    "Four play rows, auto calibration and Reset All.");
                Assert.AreSame(instance.GetComponent<MenuNavigationController>()
                    .ActiveScope, instance.GetComponent<NavigationScope>(),
                    "Without a host the popup drives its own navigation.");

                Assert.IsTrue(popup.StepItem("gameplay.noteSpeed", 1));
                Assert.AreEqual(1, changes);
                Assert.AreEqual(8f, GameSettings.LoadFile(path).NoteSpeed,
                    "A change is saved immediately.");
                Assert.IsFalse(popup.StepItem("audio.music", -1),
                    "Rows of other categories are not on screen.");

                popup.StepItem("gameplay.noteSpeed", 1);
                Assert.IsTrue(popup.ActivateItem("gameplay.resetAll"));
                Assert.AreEqual(8.5f, GameSettings.LoadFile(path).NoteSpeed,
                    "The first press only arms the reset.");
                Assert.IsTrue(popup.ActivateItem("gameplay.resetAll"));
                Assert.AreEqual(GameSettings.DefaultNoteSpeed,
                    GameSettings.LoadFile(path).NoteSpeed);

                popup.SelectCategory(3);
                Assert.AreEqual(GameSettingsItems.ControlsCategory,
                    popup.CurrentCategory);
                Assert.AreEqual(GameSettings.LaneCount + 1, popup.VisibleRows.Count,
                    "Ten lane keys and Reset; legacy Space Tap stays hidden.");
                // Key capture needs real frames; the play smoke run covers it.
                popup.RequestClose();
                Assert.IsFalse(popup.IsOpen);
                Assert.IsFalse(instance.activeSelf);

                // The song select options panel: same popup, play rows only.
                Assert.IsTrue(popup.Open(settings, null, null,
                    GameSettingsItems.PlayOptionIds));
                Assert.AreEqual(GameSettingsItems.PlayOptionIds.Count,
                    popup.VisibleRows.Count);
                Assert.IsFalse(popup.ActivateItem("gameplay.resetAll"));
                Assert.IsTrue(popup.StepItem("gameplay.noteSpeed", 1));
                Assert.AreEqual(8f, GameSettings.LoadFile(path).NoteSpeed);
                popup.RequestClose();
                Assert.IsFalse(popup.IsOpen);
            }
            finally
            {
                if (instance) UnityEngine.Object.DestroyImmediate(instance);
                foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
                    if (File.Exists(candidate)) File.Delete(candidate);
            }
        }
    }
}
