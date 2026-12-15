using NUnit.Framework;
using REmind.Common.UI;
using REmind.Gameplay.Demo;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Tests
{
    public sealed class ExitConfirmPopupTests
    {
        [Test]
        public void CancelIsDefaultAndOnlyQuitConfirms()
        {
            var root = new GameObject("Exit Confirm Test", typeof(RectTransform));
            try
            {
                var canvas = root.AddComponent<Canvas>();
                var navigation = root.AddComponent<MenuNavigationController>();
                var home = new GameObject("Home").AddComponent<NavigationScope>();
                home.transform.SetParent(root.transform, false);
                navigation.ShowRoot(home);
                int quits = 0;

                ExitConfirmPopup popup = Object.Instantiate(
                    AssetDatabase.LoadAssetAtPath<ExitConfirmPopup>(
                        "Assets/Prefabs/UI/ExitConfirmPopup.prefab"), canvas.transform);
                Assert.IsFalse(popup.gameObject.activeSelf);
                Assert.IsTrue(popup.Open(navigation, () => quits++));
                Assert.IsFalse(popup.Open(navigation, () => quits++), "Already open.");
                Assert.AreSame(popup.Scope, navigation.ActiveScope);
                Assert.AreEqual("Cancel", popup.Scope.FirstAvailableNode.name);

                // Esc reaches the scope's cancel action.
                Assert.IsTrue(popup.Scope.HasCancelAction);
                popup.Scope.InvokeCancel();
                Assert.IsFalse(popup.IsOpen);
                Assert.IsFalse(popup.gameObject.activeSelf);
                Assert.AreSame(home, navigation.ActiveScope);
                Assert.AreEqual(0, quits);

                popup.Open(navigation, () => quits++);
                Button(popup, "Cancel").onClick.Invoke();
                Assert.AreSame(home, navigation.ActiveScope);
                Assert.AreEqual(0, quits);

                popup.Open(navigation, () => quits++);
                Button(popup, "Quit").onClick.Invoke();
                Assert.AreSame(home, navigation.ActiveScope);
                Assert.AreEqual(1, quits);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Button Button(ExitConfirmPopup popup, string name) =>
            popup.transform.Find("Panel/" + name).GetComponent<Button>();
    }
}
