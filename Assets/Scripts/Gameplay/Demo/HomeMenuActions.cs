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

        private void OnEnable()
        {
            if (!AppRoot.Current) return;
            AppRoot.Current.StoryStateChanged += RefreshStoryStatus;
            RefreshStoryStatus();
        }

        private void OnDisable()
        {
            if (AppRoot.Current)
                AppRoot.Current.StoryStateChanged -= RefreshStoryStatus;
        }

        public void OpenStory()
        {
            if (!AppRoot.Current || !AppRoot.Current.TryOpenStory(navigation))
                Debug.LogError("Home Story overlay is unavailable.", this);
        }

        // No Home button calls this yet; Music Select opens the shop for an unowned song.
        public void OpenShop()
        {
            if (!AppRoot.Current || !AppRoot.Current.TryOpenShop(navigation))
                Debug.LogError("Home Shop overlay is unavailable.", this);
        }

        // Only open, unread entries are counted; hidden ones never show here.
        private void RefreshStoryStatus()
        {
            if (!storyStatus) return;
            int unread = AppRoot.Current.UnreadStoryCount;
            storyStatus.text = unread > 0 ? "새 이야기 " + unread : string.Empty;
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
            if (!AppRoot.Current)
            {
                Debug.LogWarning("Home has no AppRoot for the exit confirmation.", this);
                Application.Quit();
                return;
            }
            // Quietly ignored while a transition or another overlay is up.
            AppRoot.Current.TryOpenExitConfirm(navigation, Application.Quit);
        }
    }
}
