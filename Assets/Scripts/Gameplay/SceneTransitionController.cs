using REmind.Gameplay.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace REmind.Gameplay
{
    /// <summary>
    /// Owns scene loading. A plain change switches as soon as the scene is ready.
    /// A covered change plays the cover's In, loads underneath, then plays Out.
    /// </summary>
    public sealed class SceneTransitionController : MonoBehaviour
    {
        [SerializeField] private SongIntroOverlay cover;
        // Counted from the moment the screen is fully covered.
        [SerializeField, Min(0f)] private float minimumCoverSeconds = 2f;

        // True from the request until the new scene is shown, so screens ignore
        // input meanwhile. For a covered change that is the end of Out, which
        // is also what holds the Game scene back from starting the song.
        private bool transitioning;
        private readonly CoverSequence sequence = new CoverSequence();
        private string coveredScene;
        private AsyncOperation coveredLoad;
        private bool waitForDestination;
        private bool destinationReady;
        // A cover over the scene that is already showing: nothing is loaded.
        private bool inPlace;

        public bool IsTransitioning => transitioning;

        /// <summary>Enters Game. With intro data the song intro covers the load.</summary>
        public bool BeginMusicSelected(SongIntroInfo intro = null)
        {
            if (!cover || intro == null) return TransitionTo("Game");
            if (!CanStart("Game")) return false;
            cover.Show(intro);
            return TransitionCovered("Game", true);
        }

        public bool TransitionTo(string sceneName)
        {
            if (!CanStart(sceneName)) return false;
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
            if (load == null) return false;
            transitioning = true;
            load.completed += _ => transitioning = false;
            return true;
        }

        /// <summary>
        /// Changes scene behind the cover, showing whatever it was last given.
        /// With <paramref name="waitForDestinationReady"/> the cover stays until
        /// the new scene calls <see cref="MarkDestinationReady"/>.
        /// </summary>
        public bool TransitionCovered(string sceneName, bool waitForDestinationReady)
        {
            if (!cover) return TransitionTo(sceneName);
            if (!CanStart(sceneName)) return false;
            transitioning = true;
            coveredScene = sceneName;
            inPlace = false;
            coveredLoad = null;
            waitForDestination = waitForDestinationReady;
            destinationReady = false;
            sequence.Begin(minimumCoverSeconds);
            cover.PlayIn();
            return true;
        }

        /// <summary>
        /// Covers the scene that is showing, with no scene change: the play
        /// moving from one song into the next. The cover stays until
        /// <see cref="MarkDestinationReady"/> and <see cref="IsTransitioning"/>
        /// ends with its Out. False when there is no cover or one is running.
        /// </summary>
        public bool CoverInPlace(SongIntroInfo intro)
        {
            if (!cover || intro == null || transitioning) return false;
            cover.Show(intro);
            transitioning = true;
            coveredScene = null;
            inPlace = true;
            coveredLoad = null;
            waitForDestination = true;
            destinationReady = false;
            sequence.Begin(minimumCoverSeconds);
            cover.PlayIn();
            return true;
        }

        /// <summary>The new scene has everything prepared (or has an error to show).</summary>
        public void MarkDestinationReady() => destinationReady = true;

        private bool CanStart(string sceneName) =>
            !transitioning && !string.IsNullOrEmpty(sceneName) &&
            Application.CanStreamedLevelBeLoaded(sceneName);

        private void Update()
        {
            if (sequence.Current == CoverSequence.Phase.Idle) return;
            // A load that could not start counts as ready, so Out returns to the old screen.
            bool ready = sequence.Current == CoverSequence.Phase.Hold &&
                (inPlace ? destinationReady : coveredLoad == null ||
                 coveredLoad.isDone && (destinationReady || !waitForDestination));
            switch (sequence.Tick(Time.unscaledDeltaTime,
                        cover.IsAnimationFinished, ready))
            {
                case CoverSequence.Step.StartLoad:
                    if (inPlace) break;
                    coveredLoad = SceneManager.LoadSceneAsync(coveredScene);
                    if (coveredLoad == null)
                        Debug.LogError("Covered scene load could not start: " +
                            coveredScene, this);
                    break;
                case CoverSequence.Step.StartOut:
                    cover.PlayOut();
                    break;
                case CoverSequence.Step.Finished:
                    cover.Hide();
                    coveredLoad = null;
                    transitioning = false;
                    break;
            }
        }
    }
}
