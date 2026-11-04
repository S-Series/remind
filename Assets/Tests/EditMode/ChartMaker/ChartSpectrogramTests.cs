using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using REmind.Charting;
using REmind.Data;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace REmind.ChartMaker.Tests
{
    public sealed class ChartSpectrogramTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void SilenceProducesTransparentIntensity()
        {
            byte[] result = AudioSpectrogramAnalysis.Analyze(
                new float[AudioSpectrogramAnalysis.FftSize * 3], 1, 3, CancellationToken.None);
            Assert.That(result.All(value => value == 0), Is.True);
        }

        [Test]
        public void KnownToneUsesFrequencyColumnsAndPreservesAntiphaseStereo()
        {
            const int fft = AudioSpectrogramAnalysis.FftSize;
            var mono = new float[fft];
            var stereo = new float[fft * 2];
            for (int i = 0; i < fft; i++)
            {
                mono[i] = (float)(0.5d * Math.Sin(2d * Math.PI * 128d * i / fft));
                stereo[i * 2] = mono[i];
                stereo[i * 2 + 1] = -mono[i];
            }
            byte[] expected = AudioSpectrogramAnalysis.Analyze(mono, 1, 1, CancellationToken.None);
            byte[] actual = AudioSpectrogramAnalysis.Analyze(stereo, 2, 1, CancellationToken.None);
            Assert.That(actual, Is.EqualTo(expected), "Stereo phase must not cancel visible power.");
            int peak = Array.IndexOf(actual, actual.Max());
            Assert.That(peak, Is.EqualTo(32));
            Assert.That(actual[peak], Is.GreaterThan(225));
            Assert.That(actual[5], Is.LessThan(5));
            byte[] quieter = AudioSpectrogramAnalysis.Analyze(
                mono.Select(value => value * 0.5f).ToArray(), 1, 1, CancellationToken.None);
            Assert.That(actual[peak] - quieter[peak], Is.InRange(18, 20));
        }

        [Test]
        public void CancelledAnalysisStopsBeforeProducingATile()
        {
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            Assert.Throws<OperationCanceledException>(() => AudioSpectrogramAnalysis.Analyze(
                new float[AudioSpectrogramAnalysis.FftSize], 1, 1, cancellation.Token));
        }

        [TestCase(-250d)]
        [TestCase(250d)]
        public void AudioCorrectionAndTempoChangesUseTheSameTimelineAsChartCompile(double correction)
        {
            var rows = new[] { new ChartHolder(0, 0), new ChartHolder(1, 0) { targetBpm = 60 } };
            Assert.That(ChartHolderDocumentAdapter.TryBuildTimingMap(rows, 120, 4, out TimingMap map), Is.True);
            var full = ChartCompiler.Compile(ChartHolderDocumentAdapter.Build(rows, 120, 4).Document,
                1d / ChartHolder.PositionUnitsPerWorldUnit).Snapshot;
            var timeline = new ChartAudioTimeline(map, correction);
            foreach (double chartMs in new[] { -300d, 0d, 1999d, 2000d, 2001d, 6000d })
            {
                double audioMs = chartMs - correction;
                Assert.That(timeline.ChartYAtAudioMs(audioMs), Is.EqualTo(
                    full.TimingMap.PositionAtTime(chartMs) / ChartHolder.PositionUnitsPerWorldUnit).Within(1e-8));
                Assert.That(timeline.AudioMsAtChartY(timeline.ChartYAtAudioMs(audioMs)),
                    Is.EqualTo(audioMs).Within(1e-8));
            }
            Assert.That(timeline.ChartYAtAudioMs(2000 - correction), Is.EqualTo(160).Within(1e-8));
            Assert.That(timeline.ChartYAtAudioMs(6000 - correction), Is.EqualTo(320).Within(1e-8));
        }

        [Test]
        public void TimingRemainsAvailableWhileNotesAreIncompleteButInvalidBpmIsRejected()
        {
            var row = new ChartHolder(0, 0) { hasCenterHold = true, centerHoldPointKind = ChartNotePointKind.Start };
            row.noteTypes[0] = NoteType.LongTap;
            Assert.That(ChartHolderDocumentAdapter.Build(new[] { row }, 120, 4).Succeeded, Is.False);
            Assert.That(ChartHolderDocumentAdapter.TryBuildTimingMap(new[] { row }, 120, 4, out _), Is.True);
            row.targetBpm = 0;
            Assert.That(ChartHolderDocumentAdapter.TryBuildTimingMap(new[] { row }, 120, 4, out _), Is.False);
            row.targetBpm = float.NaN;
            Assert.That(ChartHolderDocumentAdapter.TryBuildTimingMap(new[] { row }, 120, 4, out _), Is.False);
        }

        [Test]
        public void TileMeshSplitsAtBpmChangeInsideASampleRow()
        {
            var map = new TimingMap(new[] { new TimingPoint(0, 0, 120), new TimingPoint(1005, 2412, 60) }, 1200);
            var timeline = new ChartAudioTimeline(map, -125);
            var obj = new GameObject("Spectrum mesh test", typeof(RectTransform));
            var texture = new Texture2D(256, 128);
            try
            {
                var tile = obj.AddComponent<ChartSpectrogramTile>();
                tile.Configure(texture, timeline, 0, 2560, 20, 60);
                Assert.That(tile.raycastTarget, Is.False);
                using var vh = new VertexHelper();
                typeof(ChartSpectrogramTile).GetMethod("OnPopulateMesh", Hidden,
                    null, new[] { typeof(VertexHelper) }, null).Invoke(tile, new object[] { vh });
                float expectedY = (float)(timeline.ChartYAtAudioMs(1130) - timeline.ChartYAtAudioMs(0));
                bool found = false;
                for (int i = 0; i < vh.currentVertCount; i++)
                {
                    UIVertex vertex = default;
                    vh.PopulateUIVertex(ref vertex, i);
                    if (Math.Abs(vertex.position.y - expectedY) > 0.0001f) continue;
                    Assert.That(vertex.uv0.y, Is.EqualTo(1130f / 2560f).Within(1e-6));
                    found = true;
                }
                Assert.That(found, Is.True, "The tempo change must have its own mesh boundary.");
                Assert.That(tile.rectTransform.rect.height, Is.EqualTo(
                    timeline.ChartYAtAudioMs(2560) - timeline.ChartYAtAudioMs(0)).Within(0.001));
            }
            finally { Object.DestroyImmediate(obj); Object.DestroyImmediate(texture); }
        }

        [TestCase(4)]
        [TestCase(8)]
        [TestCase(16)]
        [TestCase(6)]
        [TestCase(3)]
        public void QuarterColorPreservesMeasurePriorityAndOnlyColorsExistingQuarterPositions(int division)
        {
            var root = new GameObject("Guide color test");
            root.SetActive(false);
            var line = new GameObject("Guide line test", typeof(SpriteRenderer));
            try
            {
                var guide = root.AddComponent<GuideGenerate>();
                Set(guide, "guidesPerMeasure", division);
                Set(guide, "guideColor", Color.white);
                Set(guide, "measureGuideColor", Color.green);
                Set(guide, "quarterGuideColor", Color.cyan);
                Set(guide, "subdivisionGuideAlpha", 0.25f);
                for (int index = 0; index <= division; index++)
                {
                    typeof(GuideGenerate).GetMethod("ApplyGuideColor", Hidden)
                        .Invoke(guide, new object[] { line, index + 1 });
                    Color expected = index % division == 0 ? Color.green :
                        index * 4 % division == 0 ? Color.cyan : new Color(1f, 1f, 1f, 0.25f);
                    Assert.That(line.GetComponent<SpriteRenderer>().color, Is.EqualTo(expected), $"Division {division}, index {index}");
                }
            }
            finally { Object.DestroyImmediate(line); Object.DestroyImmediate(root); }
        }

        [Test]
        public void DisplayContrastOneRetainsOriginalPaletteEndpoints()
        {
            Assert.That(DisplayColor(0, 1), Is.EqualTo(new Color(0.04f, 0.1f, 0.3f, 0f)));
            Assert.That(DisplayColor(153, 1), Is.EqualTo(new Color(0.12f, 0.7f, 0.65f, 0.85f)));
            Assert.That(Vector4.Distance((Vector4)DisplayColor(255, 1), new Vector4(1f, 0.9f, 0.4f, 1f)), Is.LessThan(1e-6));
        }

        [Test]
        public void DisplayContrastOnlySuppressesAlphaAndKeepsPeakAtSameRow()
        {
            for (int i = 0; i <= 255; i++)
            {
                Color before = DisplayColor((byte)i, 1), after = DisplayColor((byte)i, 2);
                Assert.That(new Vector3(after.r, after.g, after.b), Is.EqualTo(new Vector3(before.r, before.g, before.b)));
                Assert.That(after.a, Is.EqualTo(before.a * before.a).Within(1e-6));
                Assert.That(after.a, Is.LessThanOrEqualTo(before.a));
            }
            byte[] rows = { 0, 40, 90, 180, 255, 180, 90, 40, 0 };
            float[] original = rows.Select(v => DisplayColor(v, 1).a).ToArray();
            float[] stronger = rows.Select(v => DisplayColor(v, 2).a).ToArray();
            Assert.That(Array.IndexOf(stronger, stronger.Max()), Is.EqualTo(Array.IndexOf(original, original.Max())));
            Assert.That(stronger.Count(v => v > 0.15f), Is.LessThan(original.Count(v => v > 0.15f)));
            Assert.That(stronger[4], Is.EqualTo(1f));
        }

        [Test]
        public void PositiveChangeIgnoresSteadyDecayAndSubDecibelNoise()
        {
            foreach (byte level in new byte[] { 0, 80, 180, 255 })
                Assert.That(AudioSpectrogramAnalysis.PositiveChange(level, level), Is.Zero);
            Assert.That(AudioSpectrogramAnalysis.PositiveChange(180, 200), Is.Zero);
            Assert.That(AudioSpectrogramAnalysis.PositiveChange(203, 200), Is.Zero);
            Assert.That(AudioSpectrogramAnalysis.PositiveChange(220, 200), Is.EqualTo(1f));
            Assert.That(AudioSpectrogramAnalysis.PositiveChange(200, 0), Is.EqualTo(1f));
        }

        [TestCase(960)]
        [TestCase(1920)]
        [TestCase(3840)]
        public void ContextAtTileBoundaryMatchesAbsolutePreviousRowRegardlessOfRequestOrder(int hop)
        {
            const int rows = AudioSpectrogramAnalysis.RowsPerTile;
            float[] windows = ToneWindows(rows, hop, rows, t => 0.5 * Math.Sin(2 * Math.PI * 3000 * t));
            byte[] tile = AudioSpectrogramAnalysis.AnalyzeWithContext(windows, 1, rows, CancellationToken.None);
            float[] previousWindow = ToneWindows(rows - 1, hop, 1, t => 0.5 * Math.Sin(2 * Math.PI * 3000 * t))
                .Skip(AudioSpectrogramAnalysis.FftSize).ToArray();
            byte[] previous = AudioSpectrogramAnalysis.Analyze(previousWindow, 1, 1, CancellationToken.None);
            Assert.That(tile.Take(256), Is.EqualTo(previous));
            byte[] spectrum = AudioSpectrogramAnalysis.Analyze(windows.Skip(AudioSpectrogramAnalysis.FftSize).ToArray(),
                1, rows, CancellationToken.None);
            Assert.That(tile.Skip(256), Is.EqualTo(spectrum), "Context must not alter or shift FFT intensities.");
            Assert.That(AudioSpectrogramAnalysis.AnalyzeWithContext(windows, 1, rows, CancellationToken.None), Is.EqualTo(tile));
            for (int row = 1; row <= rows; row++)
                Assert.That(AudioSpectrogramAnalysis.PositiveChange(tile[row * 256 + 32], tile[(row - 1) * 256 + 32]),
                    Is.Zero, "Steady tone must not flash at a tile/LOD boundary.");
        }

        [Test]
        public void PerFrequencyChangeFindsNewFrequencyAndSameFrequencyRetrigger()
        {
            const int fft = AudioSpectrogramAnalysis.FftSize;
            double[] first = { 0, 0.2, 0.2, 0.2, 0.5, 0.5, 0, 0.5 };
            var windows = new float[fft * first.Length];
            for (int row = 0; row < first.Length; row++)
                for (int i = 0; i < fft; i++)
                    windows[row * fft + i] = (float)(first[row] * Math.Sin(2 * Math.PI * 128 * i / fft) +
                        (row >= 3 ? 0.2 * Math.Sin(2 * Math.PI * 256 * i / fft) : 0));
            byte[] data = AudioSpectrogramAnalysis.AnalyzeWithContext(windows, 1, first.Length - 1, CancellationToken.None);
            float Rise(int row, int column) => AudioSpectrogramAnalysis.PositiveChange(
                data[row * 256 + column], data[(row - 1) * 256 + column]);
            Assert.That(Rise(1, 32), Is.EqualTo(1f), "First attack");
            Assert.That(Rise(2, 32), Is.Zero, "Sustain");
            Assert.That(Rise(3, 64), Is.EqualTo(1f), "New frequency over sustained tone");
            Assert.That(Rise(3, 32), Is.Zero, "Other frequency must not brighten sustain");
            Assert.That(Rise(4, 32), Is.EqualTo(1f), "Same-frequency energy increase");
            Assert.That(Rise(6, 32), Is.Zero, "Release");
            Assert.That(Rise(7, 32), Is.EqualTo(1f), "Retrigger after gap");
        }

        [Test]
        public void OnsetOpacityKeepsLegacyAtZeroAndSustainAtQuarterWithoutAmplifyingNoise()
        {
            Color Onset(byte current, byte previous, float emphasis) => (Color)typeof(ChartAudioSpectrogram)
                .GetMethod("MapOnsetColor", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { current, previous, 2f, emphasis, 1f, 0.25f });
            for (int i = 0; i <= 255; i++)
            {
                Color legacy = DisplayColor((byte)i, 2);
                Assert.That(Onset((byte)i, 0, 0), Is.EqualTo(legacy));
                Color sustain = Onset((byte)i, (byte)i, 1);
                Assert.That(sustain.a, Is.EqualTo(legacy.a * 0.25f).Within(1e-6));
                Assert.That(Onset((byte)i, 0, 1).a, Is.LessThanOrEqualTo(legacy.a));
                Assert.That(new Vector3(sustain.r, sustain.g, sustain.b), Is.EqualTo(new Vector3(legacy.r, legacy.g, legacy.b)));
            }
            Assert.That(Onset(255, 0, 1).a, Is.EqualTo(1f));
            Assert.That(Onset(0, 0, 1).a, Is.Zero);
        }

        [TestCase(960)]
        [TestCase(3840)]
        public void ContextHandlesClipStartAndSilenceWithoutMovingTheFirstRow(int hop)
        {
            const int rows = 4;
            float[] windows = ToneWindows(0, hop, rows, t => 0.5 * Math.Sin(2 * Math.PI * 3000 * t));
            byte[] data = AudioSpectrogramAnalysis.AnalyzeWithContext(windows, 1, rows, CancellationToken.None);
            byte[] original = AudioSpectrogramAnalysis.Analyze(windows.Skip(AudioSpectrogramAnalysis.FftSize).ToArray(),
                1, rows, CancellationToken.None);
            Assert.That(data.Skip(256), Is.EqualTo(original), "The context row must not move clip-start samples.");
            Assert.That(AudioSpectrogramAnalysis.PositiveChange(data[256 + 32], data[32]), Is.GreaterThan(0.8f));
            byte[] silence = AudioSpectrogramAnalysis.AnalyzeWithContext(new float[windows.Length], 1, rows, CancellationToken.None);
            Assert.That(silence.All(value => value == 0), Is.True);
        }

        [Test]
        public void ContextAnalysisValidatesCompleteWindowsAndHonorsCancellation()
        {
            Assert.Throws<ArgumentException>(() => AudioSpectrogramAnalysis.AnalyzeWithContext(
                new float[AudioSpectrogramAnalysis.FftSize], 1, 1, CancellationToken.None));
            using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
            Assert.Throws<OperationCanceledException>(() => AudioSpectrogramAnalysis.AnalyzeWithContext(
                new float[AudioSpectrogramAnalysis.FftSize * 2], 1, 1, cancellation.Token));
        }

        private static float[] ToneWindows(int firstRow, int hop, int rows, Func<double, double> signal)
        {
            const int fft = AudioSpectrogramAnalysis.FftSize;
            var result = new float[(rows + 1) * fft];
            for (int row = 0; row <= rows; row++)
                for (int i = 0; i < fft; i++)
                {
                    long sample = (long)(firstRow + row - 1) * hop + hop / 2 - fft / 2 + i;
                    result[row * fft + i] = sample < 0 ? 0f : (float)signal(sample / 48000d);
                }
            return result;
        }

        [Test]
        public void IndependentOnsetControlsPreserveSustainHueAndLegacyAtZero()
        {
            Color Map(byte current, byte previous, float emphasis, float brightness, float sustain) =>
                (Color)typeof(ChartAudioSpectrogram).GetMethod("MapOnsetColor", BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { current, previous, 4f, emphasis, brightness, sustain });
            Color stable = Map(230, 230, 1, 1, 0.1f), brighterStable = Map(230, 230, 1, 2, 0.1f);
            Assert.That(brighterStable, Is.EqualTo(stable), "Onset brightness must not brighten stable sustain.");
            Assert.That(stable.a, Is.EqualTo(DisplayColor(230, 4).a * 0.1f).Within(1e-6));
            Assert.That(Map(255, 0, 1, 1.25f, 0).a, Is.EqualTo(Map(255, 0, 1, 1.25f, 1).a));
            Assert.That(Map(230, 0, 0, 2, 0), Is.EqualTo(DisplayColor(230, 4)));
            Assert.That(Map(0, 0, 1, 2, 0).a, Is.Zero);
        }

        [Test]
        public void OnsetBrightnessIncreasesOpaqueSdrOutputInsteadOfClippingAlpha()
        {
            Color Map(float brightness) => (Color)typeof(ChartAudioSpectrogram)
                .GetMethod("MapOnsetColor", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { (byte)255, (byte)0, 4f, 1f, brightness, 0.1f });
            Color32 before = Map(1), after = Map(1.25f);
            Assert.That(before.a, Is.EqualTo(255)); Assert.That(after.a, Is.EqualTo(255));
            Assert.That(after.g, Is.GreaterThan(before.g)); Assert.That(after.b, Is.GreaterThan(before.b));
            Assert.That(after.r, Is.GreaterThanOrEqualTo(before.r));
        }

        private static Color DisplayColor(byte intensity, float contrast) =>
            (Color)typeof(ChartAudioSpectrogram).GetMethod("MapDisplayColor", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { intensity, contrast });

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, Hidden).SetValue(target, value);
    }
}
