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
        public void Keys_EveryActionIsBound()
        {
            foreach (MenuAction action in Enum.GetValues(typeof(MenuAction)))
                Assert.Greater(MenuKeys.For(action).Count, 0, action + " has no key.");
        }

        [Test]
        public void QuickRestart_IsF5HeldHalfASecondAndNeverALaneKey()
        {
            Assert.AreEqual(0.5f, MenuKeys.QuickRestartHoldSeconds);
            Assert.IsTrue(MenuKeys.UsesBinding(MenuAction.QuickRestart, "<Keyboard>/f5"));
            Assert.IsFalse(MenuKeys.UsesBinding(MenuAction.QuickRestart, "<Keyboard>/z"));
            Assert.IsTrue(REmind.Gameplay.GameSettings.IsReservedBinding("<Keyboard>/f5"));
        }

        [Test]
        public void HoldTrigger_FiresOnceAndNeedsANewPress()
        {
            var hold = new HoldTrigger(0.5f);
            Assert.IsFalse(hold.Tick(true, 0.3f));
            Assert.AreEqual(0.6f, hold.Progress, 0.001f);
            Assert.IsFalse(hold.Tick(false, 0.1f), "Releasing early cancels.");
            Assert.AreEqual(0f, hold.Progress);
            Assert.IsFalse(hold.Tick(true, 0.3f));
            Assert.IsTrue(hold.Tick(true, 0.3f));
            Assert.IsFalse(hold.Tick(true, 5f), "Staying down must not fire again.");
            hold.Tick(false, 0f);
            Assert.IsTrue(hold.Tick(true, 0.5f));
        }

        [Test]
        public void HoldTrigger_CancelIgnoresTheKeyUntilReleased()
        {
            var hold = new HoldTrigger(0.5f);
            hold.Tick(true, 0.4f);
            hold.Cancel();
            Assert.IsFalse(hold.Tick(true, 1f));
            hold.Tick(false, 0f);
            Assert.IsTrue(hold.Tick(true, 0.5f));
        }
    }
}
