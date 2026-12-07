using System.Reflection;
using NUnit.Framework;
using REmind.Charting;
using REmind.Gameplay.Chart;
using REmind.Gameplay.Demo;
using REmind.Gameplay.Input.Judgement;
using UnityEditor;
using UnityEngine;

namespace REmind.Gameplay.Tests
{
    public sealed class AirNoteHeightGameplayTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(1)]
        [TestCase(50)]
        [TestCase(99)]
        public void GameUsesStoredValueWithoutAddingRootAirOffsetToBody(int value)
        {
            var root = new GameObject("Air gameplay height");
            root.SetActive(false);
            try
            {
                var field = new GameObject("Notes").transform;
                field.SetParent(root.transform, false);
                var controller = root.AddComponent<DemoPlayController>();
                var judgement = root.AddComponent<NoteJudgementSystem>();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Ingame/Air_IG.prefab");
                var document = new ChartDocument(4800, 4, 120d);
                document.Notes.Add(new ChartDocumentNote("air", ChartNoteKind.Air, 4, 1200) { AirValue = value });
                string package = RuntimeChartPackageCodec.Export(document, "air", "normal", "", "", 0d, 1d / 30d, null);
                Set(controller, "preparedChart", GameplayChartPreparation.Prepare(package));
                Set(controller, "judgementSystem", judgement);
                Set(controller, "noteField", field);
                Set(controller, "airNotePrefab", prefab);
                Assert.That((bool)typeof(DemoPlayController).GetMethod("BuildPreparedChartViews", Hidden).Invoke(controller, null), Is.True);
                Transform note = field.GetChild(0).GetChild(0);
                Transform body = note.Find("Body");
                Assert.That(note.localPosition, Is.EqualTo(new Vector3(-15f, 40f, -2f)));
                Assert.That(body.localPosition.z, Is.EqualTo(AirNoteHeight.BodyLocalZ(value)).Within(0.00001f));
                Assert.That(body.localRotation, Is.EqualTo(prefab.transform.Find("Body").localRotation));
                Assert.That(body.localScale, Is.EqualTo(prefab.transform.Find("Body").localScale));
                Assert.That(note.Find("Shadow").localPosition.z, Is.Zero);
                Assert.That(note.Find("guide line").gameObject.activeSelf, Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, Hidden).SetValue(target, value);
    }
}
