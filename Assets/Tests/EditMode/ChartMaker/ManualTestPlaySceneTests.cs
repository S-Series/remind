using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine.UIElements;

namespace REmind.ChartMaker.Tests
{
    public sealed class ManualTestPlaySceneTests
    {
        [Test]
        public void TestPlayBelongsToChartProfileAndHasNoGameDependency()
        {
            foreach (string profileName in new[] { "Chart", "Play" })
            {
                BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(
                    $"Assets/Settings/Build Profiles/{profileName}.asset");
                string[] scenes = profile.GetScenesForBuild().Where(scene => scene.enabled)
                    .Select(scene => scene.path).ToArray();
                Assert.That(scenes.Contains(ChartMakerManualTestPlay.ScenePath), Is.EqualTo(profileName == "Chart"));
                if (profileName == "Chart") Assert.That(scenes[0], Is.EqualTo("Assets/Scenes/ChartMaker.unity"));
            }

            foreach (string asset in AssetDatabase.GetDependencies(ChartMakerManualTestPlay.ScenePath))
            {
                Assert.That(asset, Does.Not.StartWith("Assets/Scripts/Gameplay/"));
                Assert.That(asset, Is.Not.EqualTo("Assets/Scenes/Game.unity"));
            }
        }

        [Test]
        public void PlaybackMenuOffersManualAndAutomaticTestPlay()
        {
            VisualTreeAsset menu = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/UI/ChartMaker/ChartMakerTopMenu.uxml");
            VisualElement playback = menu.CloneTree().Q("playback-menu-popup");
            Assert.That(playback.Q<Button>("manual-test-play-menu-item"), Is.Not.Null);
            Assert.That(playback.Q<Button>("start-test-play-menu-item"), Is.Not.Null);
            Assert.That(playback.Q<Button>("end-test-play-menu-item"), Is.Not.Null);
        }
    }
}
