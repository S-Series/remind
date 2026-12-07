using System;
using System.Linq;
using NUnit.Framework;
using REmind.Charting;
using REmind.Data;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class AirNoteHeightTests
    {
        [TestCase(0, -0.75f)]
        [TestCase(1, -0.83080808f)]
        [TestCase(50, -4.79040404f)]
        [TestCase(99, -8.75f)]
        public void MapsValueToAbsoluteBodyLocalZ(int value, float expected)
        {
            Assert.That(AirNoteHeight.BodyLocalZ(value), Is.EqualTo(expected).Within(0.00001f));
        }

        [TestCase("Assets/Prefabs/Notes/Ingame/Air_IG.prefab")]
        public void ChangesOnlyBodyLocalZAndDoesNotAccumulate(string path)
        {
            var parent = new GameObject("Air height test");
            parent.SetActive(false);
            try
            {
                var note = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent.transform);
                note.transform.localPosition = new Vector3(10f, 20f, -2f);
                Transform body = note.transform.Find("Body");
                body.localPosition = new Vector3(2f, 3f, body.localPosition.z);
                Quaternion rotation = body.localRotation;
                Vector3 scale = body.localScale;
                Transform shadow = note.transform.Find("Shadow"), guide = note.transform.Find("guide line");
                Vector3 shadowPosition = shadow ? shadow.localPosition : Vector3.zero;
                Vector3 guidePosition = guide ? guide.localPosition : Vector3.zero;
                bool guideActive = guide && guide.gameObject.activeSelf;
                foreach (int value in new[] { 0, 50, 99, 1 })
                {
                    AirNoteHeight.Apply(note, value);
                    AirNoteHeight.Apply(note, value);
                    Assert.That(body.localPosition, Is.EqualTo(new Vector3(2f, 3f, AirNoteHeight.BodyLocalZ(value))));
                    Assert.That(body.localRotation, Is.EqualTo(rotation));
                    Assert.That(body.localScale, Is.EqualTo(scale));
                    Assert.That(note.transform.localPosition, Is.EqualTo(new Vector3(10f, 20f, -2f)));
                    if (shadow) Assert.That(shadow.localPosition, Is.EqualTo(shadowPosition));
                    if (guide)
                    {
                        Assert.That(guide.localPosition, Is.EqualTo(guidePosition));
                        Assert.That(guide.gameObject.activeSelf, Is.EqualTo(guideActive));
                    }
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void HolderAppliesHeightOnlyToIgAndPreservesAuthoredCmDepth()
        {
            var parent = new GameObject("Air view roles");
            parent.SetActive(false);
            try
            {
                var cm = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Chart Maker/Air_CM.prefab");
                var ig = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Notes/Ingame/Air_IG.prefab");
                GameObject[] views = { Object.Instantiate(cm, parent.transform), Object.Instantiate(cm, parent.transform),
                    Object.Instantiate(ig, parent.transform) };
                views[0].transform.Find("Body").localPosition = new Vector3(0f, 0f, -3.25f);
                views[1].transform.Find("Body").localPosition = new Vector3(0f, 0f, 2.75f);
                var row = new ChartHolder(0, 1200);
                Assert.That(row.AddNote(1, NoteType.Air, views, NoteHandleType.Left, airValue: 99), Is.True);
                Check(99);
                var loaded = new ChartHolder(0, 1200);
                loaded.airNoteValues[0] = 50;
                Assert.That(loaded.AttachAirNoteObjects(1, views), Is.True);
                Check(50);
                void Check(int value)
                {
                    Assert.That(views[0].transform.Find("Body").localPosition.z, Is.EqualTo(-3.25f));
                    Assert.That(views[1].transform.Find("Body").localPosition.z, Is.EqualTo(2.75f));
                    Assert.That(views[2].transform.Find("Body").localPosition.z,
                        Is.EqualTo(AirNoteHeight.BodyLocalZ(value)).Within(0.00001f));
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [TestCase(1)]
        [TestCase(50)]
        [TestCase(99)]
        public void RdAdapterCompilerNormalizationAndRuntimePackagePreserveAirValue(int value)
        {
            var row = new ChartHolder(0, 1200);
            row.airNoteValues[0] = value;
            string text = ChartFileCodec.Serialize(new[] { row }, 120d, 0d);
            ChartFile reopened = ChartFileCodec.Parse(text);
            Assert.That(reopened.chartDatas.Single().airNoteValues[0], Is.EqualTo(value));
            var build = ChartHolderDocumentAdapter.Build(reopened.chartDatas, 120d, 4);
            Assert.That(build.Succeeded, Is.True);
            Assert.That(build.Document.Notes.Single().AirValue, Is.EqualTo(value));
            string package = RuntimeChartPackageCodec.Export(build.Document, "air", "normal", "", "", 0d, 1d / 30d, null);
            PlayableChartSnapshot snapshot = RuntimeChartPackageCodec.Import(package).Snapshot;
            Assert.That(snapshot.Notes.Single().AirValue, Is.EqualTo(value));
            Assert.That(snapshot.Notes.Single().Lane, Is.EqualTo(4));
            Assert.That(snapshot.JudgementTargets.Count, Is.EqualTo(1));
            Assert.That(snapshot.JudgementTargets[0].TargetTimeMs, Is.EqualTo(500d));
        }

        [Test]
        public void MissingRuntimeAirValueUsesExistingCreationDefaultOne()
        {
            var document = new ChartDocument(4800, 4, 120d);
            document.Notes.Add(new ChartDocumentNote("air", ChartNoteKind.Air, 4, 1200) { AirValue = 50 });
            string package = RuntimeChartPackageCodec.Export(document, "air", "normal", "", "", 0d, 1d / 30d, null);
            Assert.That(package, Does.Contain("\"AirValue\":50,"));
            string legacy = package.Replace("\"AirValue\":50,", "");
            Assert.That(RuntimeChartPackageCodec.Import(legacy).Snapshot.Notes.Single().AirValue, Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(100)]
        public void RuntimeAirNotesRequireExistingOneToNinetyNineRange(int value)
        {
            var document = new ChartDocument(4800, 4, 120d);
            document.Notes.Add(new ChartDocumentNote("air", ChartNoteKind.Air, 4, 1200) { AirValue = value });
            Assert.That(ChartCompiler.Compile(document).Issues.Any(issue => issue.Code == "NOTE_AIR_VALUE"), Is.True);
            Assert.Throws<FormatException>(() => RuntimeChartPackageCodec.Export(document, "air", "normal", "", "", 0d, 1d / 30d, null));
        }
    }
}
