using UnityEngine;
using UnityEngine.SceneManagement;

namespace REmind.Gameplay
{
    /// <summary>Owns scene loading. There is no transition visual: the scene switches as soon as it is ready.</summary>
    public sealed class SceneTransitionController : MonoBehaviour
    {
        // True from the request until the new scene is active, so screens ignore input meanwhile.
        private bool transitioning;

        public bool IsTransitioning => transitioning;

        public bool BeginMusicSelected() => TransitionTo("Game");

        public bool TransitionTo(string sceneName)
        {
            if (transitioning || string.IsNullOrEmpty(sceneName) ||
                !Application.CanStreamedLevelBeLoaded(sceneName)) return false;
            AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
            if (load == null) return false;
            transitioning = true;
            load.completed += _ => transitioning = false;
            return true;
        }
    }
}
