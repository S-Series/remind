using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class ChartScrollBoundaryTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(0.5f, 1000f)]
        [TestCase(6f, 1000f)]
        [TestCase(24f, 1000f)]
        [TestCase(1f, 50f)]
        public void WheelClampAgreesWithNativeRectAtBothEdgesAndZoom(float scale, float height)
        {
            using var fixture = new Fixture(scale, height);
            typeof(ScrollRect).GetMethod("UpdateBounds", Hidden).Invoke(fixture.Rect, null);
            foreach (float y in new[] { -10000f, -100f, 0f, 100f, 10000f })
            {
                Vector2 request = new Vector2(0, y);
                Vector2 offset = (Vector2)typeof(ScrollRect).GetMethod("CalculateOffset", Hidden)
                    .Invoke(fixture.Rect, new object[] { request });
                Assert.That(fixture.Clamp(request).y, Is.EqualTo(y + offset.y).Within(0.001f));
                Assert.That(fixture.Content.anchoredPosition, Is.EqualTo(Vector2.zero));
            }
        }

        [Test]
        public void PooledGuideAndSpectrumChildrenDoNotExtendTheLowerBoundary()
        {
            using var fixture = new Fixture(6, 1000);
            var child = new GameObject("Changing visual tile", typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(fixture.Content, false);
            child.sizeDelta = new Vector2(100, 50000); child.localPosition = Vector3.down * 20000;
            Assert.That(fixture.Clamp(Vector2.up * 500).y, Is.EqualTo(0).Within(0.001));
            child.gameObject.SetActive(false);
            Assert.That(fixture.Clamp(Vector2.up * 500).y, Is.EqualTo(0).Within(0.001));
        }

        [Test]
        public void AuthoredAnchorPaddingRemainsAvailableBelowChartZero()
        {
            using var fixture = new Fixture(6, 1000);
            fixture.Content.anchorMin = fixture.Content.anchorMax = new Vector2(0.5f, -0.25f);
            Assert.That(fixture.Clamp(Vector2.up * 500).y, Is.EqualTo(25).Within(0.001));
        }

        private sealed class Fixture : System.IDisposable
        {
            private readonly GameObject root;
            private readonly ChartScroll scroll;
            public readonly ScrollRect Rect;
            public readonly RectTransform Content;

            public Fixture(float scale, float height)
            {
                root = new GameObject("Scroll boundary", typeof(RectTransform)); root.SetActive(false);
                var viewport = root.GetComponent<RectTransform>();
                viewport.pivot = Vector2.zero; viewport.sizeDelta = new Vector2(100, 100);
                Content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
                Content.SetParent(viewport, false); Content.anchorMin = Content.anchorMax = Vector2.zero;
                Content.pivot = Vector2.zero; Content.sizeDelta = new Vector2(100, height);
                Content.localScale = new Vector3(1, scale, 1);
                Rect = root.AddComponent<ScrollRect>(); Rect.viewport = viewport; Rect.content = Content;
                Rect.horizontal = false; Rect.vertical = true; Rect.movementType = ScrollRect.MovementType.Elastic;
                scroll = root.AddComponent<ChartScroll>();
                typeof(ChartScroll).GetField("scrollRect", Hidden).SetValue(scroll, Rect);
                typeof(ChartScroll).GetField("scrollTrans", Hidden).SetValue(scroll, viewport);
            }

            public Vector2 Clamp(Vector2 request) => (Vector2)typeof(ChartScroll)
                .GetMethod("ClampContentPosition", Hidden).Invoke(scroll, new object[] { request });
            public void Dispose() => Object.DestroyImmediate(root);
        }
    }
}
