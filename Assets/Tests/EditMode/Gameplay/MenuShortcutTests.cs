using System;
using NUnit.Framework;
using REmind.Common.UI;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class MenuShortcutTests
    {
        [Test]
        public void Dispatch_ReachesOnlyTheActiveScope()
        {
            var root = new GameObject("Menu Shortcut Test");
            try
            {
                var navigation = root.AddComponent<MenuNavigationController>();
                var screen = new GameObject("Screen").AddComponent<NavigationScope>();
                var modal = new GameObject("Modal").AddComponent<NavigationScope>();
                screen.transform.SetParent(root.transform, false);
                modal.transform.SetParent(root.transform, false);
                int favorites = 0, closes = 0;
                screen.SetShortcut(MenuAction.Favorite, () => favorites++);
                modal.SetShortcut(MenuAction.Cancel, () => closes++);

                navigation.ShowRoot(screen);
                Assert.IsTrue(navigation.Dispatch(MenuAction.Favorite));
                Assert.IsFalse(navigation.Dispatch(MenuAction.Cancel));
                Assert.AreEqual(1, favorites);

                navigation.Push(modal);
                Assert.IsFalse(navigation.Dispatch(MenuAction.Favorite),
                    "A screen under a modal must not receive shortcuts.");
                Assert.IsTrue(navigation.Dispatch(MenuAction.Cancel));
                Assert.AreEqual(1, favorites);
                Assert.AreEqual(1, closes);

                navigation.Pop();
                Assert.IsTrue(navigation.Dispatch(MenuAction.Favorite));
                Assert.AreEqual(2, favorites);

                screen.SetShortcut(MenuAction.Favorite, null);
                Assert.IsFalse(navigation.Dispatch(MenuAction.Favorite));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Keys_EveryActionIsBoundExceptUndecidedSlots()
        {
            foreach (MenuAction action in Enum.GetValues(typeof(MenuAction)))
            {
                int count = MenuKeys.For(action).Count;
                if (action == MenuAction.QuickRestart)
                    Assert.AreEqual(0, count, "The quick restart key is not decided.");
                else
                    Assert.Greater(count, 0, action + " has no key.");
            }
        }
    }
}
