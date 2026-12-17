using NUnit.Framework;
using REmind.Gameplay.Presentation;
using REmind.Presentation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace REmind.Gameplay.Tests
{
    public sealed class LaneHoldEffectTests
    {
        [Test]
        public void BeamShowsWhileTheLaneKeyIsHeldAndFadesAfterRelease()
        {
            var root = new GameObject("Lane hold test");
            try
            {
                var effect = root.AddComponent<LaneHoldEffect>();
                int held = 1;
                var line = new Vector3(3f, 0f, 62f);
                void Tick(float seconds) => effect.Tick(lane => lane == held, line,
                    Quaternion.identity, 1f, seconds);

                Tick(1f);
                SpriteRenderer[] beams = root.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.That(beams.Length, Is.EqualTo(6));
                for (int index = 0; index < beams.Length; index++)
                    Assert.That(beams[index].enabled, Is.EqualTo(index == 1), $"beam {index}");
                Assert.That(beams[1].color.a, Is.EqualTo(0.35f).Within(1e-4f));
                Assert.That(beams[1].transform.position.x,
                    Is.EqualTo(3f + NoteFieldLayout.LaneX(1)).Within(1e-4f));
                Assert.That(beams[1].transform.parent.position.z, Is.EqualTo(62f).Within(1e-4f), "the beam stays on the judgement line");

                held = -1;
                Tick(0.06f);
                Assert.That(beams[1].enabled, Is.True);
                Assert.That(beams[1].color.a, Is.EqualTo(0.175f).Within(1e-3f));
                Tick(1f);
                Assert.That(beams[1].enabled, Is.False);

                // An air key lights its column; a ground side key lights its own wide beam.
                held = 6;
                Tick(1f);
                Assert.That(beams[2].enabled, Is.True);
                held = 9;
                Tick(1f);
                Assert.That(beams[5].enabled, Is.True);
                Assert.That(beams[5].bounds.size.x, Is.EqualTo(NoteFieldLayout.HalfWidth * 0.9f).Within(1e-3f));
                Assert.That(beams[5].bounds.size.y, Is.EqualTo(40f).Within(1e-3f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void GameSceneWiresTheEffectToThePlayControllerAndInput()
        {
            const string scenePath = "Assets/Scenes/Game.unity";
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool openedForTest = !scene.isLoaded;
            if (openedForTest)
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                LaneHoldEffect effect = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                    effect = effect ? effect : root.GetComponentInChildren<LaneHoldEffect>(true);
                Assert.That(effect, Is.Not.Null);
                var serialized = new UnityEditor.SerializedObject(effect);
                Assert.That(serialized.FindProperty("playController").objectReferenceValue, Is.Not.Null);
                Assert.That(serialized.FindProperty("inputRouter").objectReferenceValue, Is.Not.Null);
            }
            finally
            {
                if (openedForTest) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
