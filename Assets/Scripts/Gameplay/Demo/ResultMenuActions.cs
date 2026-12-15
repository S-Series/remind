using REmind.Common.UI;
using UnityEngine;

namespace REmind.Gameplay.Demo
{
    /// <summary>Actions for the Result buttons. Focus and Esc belong to the scene's NavigationScope.</summary>
    public sealed class ResultMenuActions : MonoBehaviour
    {
        public void Retry() => AppRoot.NavigateToScene("Game");
        public void Next() => AppRoot.NavigateToScene("MusicSelect");
        public void MusicSelect() => AppRoot.NavigateToScene("MusicSelect");

        /// <summary>Opens the entries this result unlocked, over the Result screen.</summary>
        public void OpenNewStory()
        {
            if (!AppRoot.Current ||
                AppRoot.Current.LastResultNewStoryIds.Count == 0) return;
            AppRoot.Current.TryOpenStory(
                GetComponent<MenuNavigationController>(),
                AppRoot.Current.LastResultNewStoryIds);
        }
    }
}
