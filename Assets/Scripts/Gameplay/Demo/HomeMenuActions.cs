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
            // Quietly ignored while a transition or the Character overlay is up.
            if (navigation && navigation.InitialScope)
                navigation.InitialScope.SetShortcut(MenuAction.OpenSettings, () =>
                {
                    if (AppRoot.Current) AppRoot.Current.TryOpenSettings(navigation);
                });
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

        public void ExitGame() => Application.Quit();
    }
}
