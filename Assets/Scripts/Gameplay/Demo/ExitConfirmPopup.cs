using System;
using REmind.Common.UI;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>
    /// "Quit the game?" with Cancel (default) and Quit. The layout lives in
    /// ExitConfirmPopup.prefab; this only opens, closes and reports the choice.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExitConfirmPopup : MonoBehaviour
    {
        [SerializeField] private NavigationScope scope;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Button quitButton;

        private MenuNavigationController navigation;
        private Action confirmed;
        private bool wired;

        public bool IsOpen => navigation;
        public NavigationScope Scope => scope;

        public bool Open(MenuNavigationController host, Action onConfirm)
        {
            if (IsOpen || !host) return false;
            // The popup starts inactive, so Awake cannot do this.
            if (!wired)
            {
                wired = true;
                cancelButton.onClick.AddListener(Close);
                quitButton.onClick.AddListener(Confirm);
                scope.SetCancelAction(Close);
            }
            navigation = host;
            confirmed = onConfirm;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            scope.BindController(host);
            host.Push(scope);
            return true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            MenuNavigationController host = navigation;
            navigation = null;
            confirmed = null;
            gameObject.SetActive(false);
            if (host.ActiveScope == scope) host.Pop();
        }

        private void Confirm()
        {
            Action action = confirmed;
            Close();
            action?.Invoke();
        }
    }
}
