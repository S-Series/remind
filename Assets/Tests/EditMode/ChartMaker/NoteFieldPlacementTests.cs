using System.Reflection;
using NUnit.Framework;
using REmind.Data;
using UnityEngine;

namespace REmind.ChartMaker.Tests
{
    public sealed class NoteFieldPlacementTests
    {
        private const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void PlacementAndPreviewRefreshUseTheWiderFieldWithoutChangingEditingTargets()
        {
            var root = new GameObject("Field placement test");
            root.SetActive(false);
            try
            {
                var placement = root.AddComponent<ChartPlacementController>();
                var floor = root.AddComponent<ChartPreviewFloorRenderer>();
                Transform Field(string name)
                {
                    var obj = new GameObject(name, typeof(RectTransform));
                    obj.transform.SetParent(root.transform, false);
                    return obj.transform;
                }
                Transform middle = Field("Editing"), left = Field("Left"), right = Field("Right"), preview = Field("Preview");
                void Set(object target, string field, object value) => target.GetType().GetField(field, Hidden).SetValue(target, value);
                Set(placement, "middleNoteField", middle);
                Set(placement, "leftNoteField", left);
                Set(placement, "rightNoteField", right);
                Set(placement, "chartPreviewNoteField", preview);
                Set(floor, "previewLineField", preview);
                Set(floor, "previewNoteField", preview);
                var prefab = new GameObject("Note fixture");
                prefab.transform.SetParent(root.transform, false);
                foreach (string field in new[] { "chartPreviewTapNotePrefab", "chartPreviewLongTapNotePrefab",
                    "chartPreviewAirNotePrefab", "chartPreviewScratchNotePrefab", "chartPreviewLongScratchNotePrefab" })
                    Set(placement, field, prefab);
                int[] lines = { 1, 2, 3, 4, -1, -2 };
                float[] editingX = { -11.25f, -3.75f, 3.75f, 11.25f, -7.5f, 7.5f };
                float[] displayX = { -15f, -5f, 5f, 15f };
                float[] mainPreviewX = new float[4];
                NoteType[] types = { NoteType.Tap, NoteType.Tap, NoteType.LongTap, NoteType.Air, NoteType.Scratch, NoteType.LongScratch };
                for (int i = 0; i < lines.Length; i++)
                {
                    var objects = (GameObject[])typeof(ChartPlacementController).GetMethod("CreateNoteObjects", Hidden)
                        .Invoke(placement, new object[] { prefab, new Vector3(editingX[i], 30f, 0f),
                            lines[i] == -2 ? NoteHandleType.Right : NoteHandleType.Left, types[i] });
                    Assert.That(objects[0].transform.localPosition.x, Is.EqualTo(editingX[i]));
                    Assert.That(objects[1].transform.localPosition.x, Is.EqualTo(editingX[i]));
                    if (i < 4) mainPreviewX[i] = objects[2].transform.localPosition.x;
                    int firstMain = i == 4 ? 0 : 2;
                    float expectedX = i < 4 ? displayX[i] : (mainPreviewX[firstMain] + mainPreviewX[firstMain + 1]) * 0.5f;
                    Assert.That(objects[2].transform.localPosition.x, Is.EqualTo(expectedX));
                    typeof(ChartPreviewFloorRenderer).GetMethod("SetPreviewNoteGroupOffset", Hidden)
                        .Invoke(floor, new object[] { objects, lines[i], 0f, 123f });
                    Assert.That(objects[2].transform.localPosition, Is.EqualTo(new Vector3(expectedX, 123f, 0f)));
                    Assert.That(objects[0].transform.localPosition.y, Is.EqualTo(30f));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
