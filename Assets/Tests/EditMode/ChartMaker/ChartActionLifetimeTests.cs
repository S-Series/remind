using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace REmind.ChartMaker.Tests
{
    public sealed class ChartActionLifetimeTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(true)]
        [TestCase(false)]
        public void SuspendedOrDestroyedCameraRejectsLatePointerEvents(bool destroyCamera)
        {
            var cameraObject = new GameObject("Chart input camera", typeof(Camera));
            var inputObject = new GameObject("Chart input", typeof(BoxCollider2D));
            inputObject.SetActive(false);
            try
            {
                Camera camera = cameraObject.GetComponent<Camera>();
                camera.transform.position = new Vector3(0, 0, -10);
                ChartAction action = inputObject.AddComponent<ChartAction>();
                typeof(ChartAction).GetField("inputCamera", Hidden).SetValue(action, camera);
                inputObject.SetActive(true);
                typeof(ChartAction).GetMethod("Awake", Hidden).Invoke(action, null);

                var pointer = new PointerEventData(null)
                {
                    position = camera.WorldToScreenPoint(Vector3.zero)
                };
                action.OnPointerEnter(pointer);
                Assert.That(action.IsHovered, Is.True);
                int changes = 0;
                action.NormalizedPositionChanged += (_, _, _) => changes++;

                if (destroyCamera) Object.DestroyImmediate(cameraObject);
                else camera.enabled = false;

                Assert.DoesNotThrow(() => action.OnPointerMove(pointer));
                Assert.That(action.TryReadPosition(pointer.position), Is.False);
                Assert.That(changes, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(inputObject);
                if (cameraObject) Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
