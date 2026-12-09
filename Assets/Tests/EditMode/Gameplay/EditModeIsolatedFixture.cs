using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace REmind.Gameplay.Tests
{
    // Every EditMode fixture shares one editor. A fixture that stays in Play Mode makes later
    // fixtures fail in unrelated ways (Destroy becomes deferred, EnterPlayMode throws).
    // Gotcha: EnterPlayMode reloads the domain and private fixture fields such as an
    // "enteredPlayMode" flag are lost, so the editor state itself is checked instead.
    public abstract class EditModeIsolatedFixture
    {
        [UnitySetUp]
        public IEnumerator StartInEditMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTearDown]
        public IEnumerator ReturnToEditMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
