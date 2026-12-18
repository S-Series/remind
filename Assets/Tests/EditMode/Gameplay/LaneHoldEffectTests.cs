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
                // The Game scene's note field: lanes run forward, up is the field's -z.
                Quaternion field = Quaternion.Euler(90f, 0f, 0f);
                void Tick(float seconds) => effect.Tick(lane => lane == held, line,
                    field, 1f, seconds);

                Tick(1f);
                SpriteRenderer[] beams = root.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.That(beams.Length, Is.EqualTo(12), "6 hold beams, then 6 judgement bursts");
                for (int index = 0; index < beams.Length; index++)
                    Assert.That(beams[index].enabled, Is.EqualTo(index == 1), $"beam {index}");
                Assert.That(beams[1].color.a, Is.EqualTo(0.35f).Within(1e-4f));
                // Above the lane canvas (Default layer, order 2), below the Notes layer.
                Assert.That(beams[1].sortingOrder, Is.EqualTo(3));
                Assert.That(beams[1].sortingLayerID, Is.EqualTo(0));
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
                // Standing upright: tall in world y, flat along the lane.
                Assert.That(beams[5].bounds.size.y, Is.EqualTo(20f).Within(1e-3f));
                Assert.That(beams[5].bounds.min.y, Is.EqualTo(0f).Within(1e-3f));
                // A sprite's bounds are 0.2 thick.
                Assert.That(beams[5].bounds.size.z, Is.LessThan(1f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void JudgementThrowsUpABurstInTheResultColorThatEasesOut()
        {
            var root = new GameObject("Lane burst test");
            try
            {
                var effect = root.AddComponent<LaneHoldEffect>();
                Quaternion field = Quaternion.Euler(90f, 0f, 0f);
                void Tick(float seconds) => effect.Tick(lane => false, Vector3.zero, field, 1f, seconds);

                Tick(0f);
                SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
                SpriteRenderer burst = renderers[6 + 2];
                Assert.That(burst.enabled, Is.False);

                // No key is held: the judgement alone shows the burst, at full strength at once.
                effect.ShowJudgement(6, JudgeResult.Great);
                Tick(0.125f);
                Assert.That(burst.enabled, Is.True);
                Assert.That(burst.color.g, Is.EqualTo(1f).Within(1e-4f));
                Assert.That(burst.color.a, Is.EqualTo(0.9f).Within(1e-4f));
                Assert.That(burst.bounds.size.y, Is.EqualTo(20f).Within(1e-3f));
                Assert.That(burst.transform.position.x, Is.EqualTo(NoteFieldLayout.LaneX(2)).Within(1e-4f));
                Assert.That(renderers[2].enabled, Is.False, "the hold beam stays off");

                // Halfway: three quarters of the rise is done and a quarter of the light is left.
                Tick(0.125f);
                Assert.That(burst.color.a, Is.EqualTo(0.225f).Within(1e-3f));
                Assert.That(burst.bounds.size.y, Is.EqualTo(38.75f).Within(1e-2f));
                Tick(0f);
                Assert.That(burst.enabled, Is.False);

                effect.ShowJudgement(9, JudgeResult.Miss);
                effect.ShowJudgement(10, JudgeResult.PerfectPlus);
                effect.ShowJudgement(0, JudgeResult.None);
                Tick(0f);
                Assert.That(renderers[6 + 5].enabled, Is.True);
                Assert.That(renderers[6 + 5].color.r, Is.EqualTo(1f).Within(1e-4f));
                Assert.That(renderers[6 + 0].enabled, Is.False);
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
                Assert.That(serialized.FindProperty("judgementSystem").objectReferenceValue, Is.Not.Null);
                Canvas laneCanvas = effect.GetComponent<REmind.Gameplay.Demo.DemoPlayController>()
                    .NoteField.GetComponentInParent<Canvas>();
                Assert.That(laneCanvas.sortingLayerID, Is.EqualTo(0));
                Assert.That(serialized.FindProperty("sortingOrder").intValue,
                    Is.GreaterThan(laneCanvas.sortingOrder));
            }
            finally
            {
                if (openedForTest) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
