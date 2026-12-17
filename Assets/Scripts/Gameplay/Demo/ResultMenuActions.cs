using REmind.Common.UI;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    /// <summary>Actions for the Result buttons. Focus and Esc belong to the scene's NavigationScope.</summary>
    public sealed class ResultMenuActions : MonoBehaviour
    {
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextButton;

        // Before the navigation scope picks its first button: NEXT exists only
        // between course stages, and a course stage cannot be retried from here.
        private void Awake()
        {
            CourseRun course = AppRoot.Current ? AppRoot.Current.ActiveCourse : null;
            if (nextButton)
                nextButton.gameObject.SetActive(course != null && course.AwaitingNextStage);
            if (retryButton && (course != null || SongStillLocked))
                retryButton.gameObject.SetActive(false);
        }

        // A takeover that did not reach the end leaves its song locked.
        private static bool SongStillLocked =>
            AppRoot.Current && AppRoot.Current.LastResultLeftSongLocked;

        // A song script booked the next song: every button leads into it.
        private static bool StartBookedSong() =>
            AppRoot.Current && AppRoot.Current.TryStartSongAfterResult();

        public void Retry()
        {
            if (StartBookedSong()) return;
            if (AppRoot.Current && AppRoot.Current.ActiveCourse != null) return;
            if (SongStillLocked) return;
            AppRoot.NavigateToScene("Game");
        }

        /// <summary>Starts the next course stage; outside a course it returns to Music Select.</summary>
        public void Next()
        {
            if (StartBookedSong()) return;
            if (AppRoot.Current && AppRoot.Current.TryStartNextCourseStage()) return;
            AppRoot.NavigateToScene("MusicSelect");
        }
        public void MusicSelect()
        {
            if (StartBookedSong()) return;
            AppRoot.NavigateToScene("MusicSelect");
        }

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
