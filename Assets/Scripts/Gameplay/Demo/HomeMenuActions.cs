using UnityEngine;
using REmind.Common.UI;
using TMPro;

namespace REmind.Gameplay.Demo
{
    /// <summary>Actions for the scene-authored Home buttons.</summary>
    [DisallowMultipleComponent]
    public sealed class HomeMenuActions : MonoBehaviour
    {
        [SerializeField] private MenuNavigationController navigation;
        [SerializeField] private TMP_Text storyStatus;

        private ExitConfirmPopup exitConfirm;

        private void Awake()
        {
            if (!navigation || !navigation.InitialScope) return;
            // Quietly ignored while a transition or the Character overlay is up.
            navigation.InitialScope.SetShortcut(MenuAction.OpenSettings, () =>
            {
                if (AppRoot.Current) AppRoot.Current.TryOpenSettings(navigation);
            });
            // Esc on Home asks before quitting.
            navigation.InitialScope.SetCancelAction(ExitGame);
        }

        public void OpenStory()
        {
            if (storyStatus) storyStatus.text = "추후 공개됩니다.";
        }

        public void OpenMusic() => AppRoot.NavigateToScene("MusicSelect");

        public void OpenCharacter()
        {
            if (!AppRoot.Current || !AppRoot.Current.TryOpenCharacter(navigation))
                Debug.LogError("Home Character overlay is unavailable.", this);
        }

        public void OpenReMind() => AppRoot.NavigateToScene("ReMind");

        public void OpenOption() => OpenSettings();

        public void OpenSettings()
        {
            if (!AppRoot.Current || !AppRoot.Current.TryOpenSettings(navigation))
            {
                Debug.LogError("Home Settings overlay is unavailable.", this);
            }
        }

        /// <summary>Asks first. Cancel is the default choice.</summary>
        public void ExitGame()
        {
            if (AppRoot.Current && (AppRoot.Current.IsTransitioning ||
                AppRoot.Current.IsSettingsOpen)) return;
            if (!exitConfirm)
            {
                // The popup borrows the canvas and font of a Home label.
                Canvas canvas = storyStatus ? storyStatus.canvas : null;
                if (!canvas || !navigation)
                {
                    Debug.LogWarning("Home has no canvas for the exit confirmation.", this);
                    Application.Quit();
                    return;
                }
                exitConfirm = ExitConfirmPopup.Create(canvas.rootCanvas, storyStatus.font);
            }
            exitConfirm.Open(navigation, Application.Quit);
        }
    }
}
