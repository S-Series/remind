using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using REmind.Common.UI;
using REmind.Gameplay.Demo;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace REmind.Gameplay.Tests
{
    public sealed class HomeMenuActionsTests : EditModeIsolatedFixture
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator StoryClickAndSubmit_WithoutAppRootReportAndKeepKeyboardNavigation()
        {
            yield return new EnterPlayMode();
            var root = new GameObject("Home Pending Story Test");
            root.SetActive(false);
            try
            {
                var events = root.AddComponent<EventSystem>();
                var navigation = root.AddComponent<MenuNavigationController>();
                var scope = root.AddComponent<NavigationScope>();
                var actions = root.AddComponent<HomeMenuActions>();
                void Set(object target, string field, object value) => target.GetType().GetField(field, Hidden).SetValue(target, value);
                var story = new GameObject("Story", typeof(RectTransform)).AddComponent<Button>();
                var music = new GameObject("Music", typeof(RectTransform)).AddComponent<Button>();
                story.transform.SetParent(root.transform, false);
                music.transform.SetParent(root.transform, false);
                // Assign serialized visuals before NavigationNode.Awake runs.
                story.gameObject.SetActive(false);
                music.gameObject.SetActive(false);
                var storyNode = story.gameObject.AddComponent<NavigationNode>();
                var musicNode = music.gameObject.AddComponent<NavigationNode>();
                foreach (NavigationNode node in new[] { storyNode, musicNode }) Set(node, "selectionGraphics", Array.Empty<Graphic>());
                Set(storyNode, "right", musicNode);
                Set(musicNode, "left", storyNode);
                Set(scope, "nodes", new List<NavigationNode> { storyNode, musicNode });
                Set(scope, "initialSelection", storyNode);
                scope.BindController(navigation);
                Set(navigation, "eventSystem", events);
                Set(actions, "navigation", navigation);
                var labelObject = new GameObject("Story Status", typeof(RectTransform));
                labelObject.transform.SetParent(root.transform, false);
                Type labelType = Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true);
                Component label = labelObject.AddComponent(labelType);
                PropertyInfo text = labelType.GetProperty("text");
                text.SetValue(label, "준비 중");
                Set(actions, "storyStatus", label);
                story.onClick.AddListener(actions.OpenStory);
                root.SetActive(true);
                story.gameObject.SetActive(true);
                music.gameObject.SetActive(true);
                navigation.ShowRoot(scope);
                Assert.That(events.currentSelectedGameObject, Is.SameAs(story.gameObject));

                // Story now opens AppRoot's overlay (StoryOverlayTests). Without
                // an AppRoot it must report that and leave Home usable.
                LogAssert.Expect(LogType.Error, "Home Story overlay is unavailable.");
                story.OnPointerClick(new PointerEventData(events) { button = PointerEventData.InputButton.Left });
                Assert.That(text.GetValue(label), Is.EqualTo("준비 중"));
                Assert.That(navigation.ActiveScope, Is.SameAs(scope));
                Assert.That(events.currentSelectedGameObject, Is.SameAs(story.gameObject));

                text.SetValue(label, "준비 중");
                LogAssert.Expect(LogType.Error, "Home Story overlay is unavailable.");
                story.OnSubmit(new BaseEventData(events));
                Assert.That(text.GetValue(label), Is.EqualTo("준비 중"));
                Assert.That(navigation.ActiveScope, Is.SameAs(scope));
                Assert.That(events.currentSelectedGameObject, Is.SameAs(story.gameObject));
                story.OnMove(new AxisEventData(events) { moveDir = MoveDirection.Right });
                Assert.That(events.currentSelectedGameObject, Is.SameAs(music.gameObject));
                music.OnMove(new AxisEventData(events) { moveDir = MoveDirection.Left });
                Assert.That(events.currentSelectedGameObject, Is.SameAs(story.gameObject));
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
            }
            yield return null;
            Assert.That(root == null, Is.True);
            yield return new ExitPlayMode();
        }
    }
}
