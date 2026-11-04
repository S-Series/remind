using System;
using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    internal sealed class JacketMotionSnapshot
    {
        internal readonly double Duration;
        internal readonly double Delay;
        internal double Period => Duration + Delay;
        internal readonly JacketMotionEase Ease;
        internal readonly float Speed;
        internal readonly bool Unscaled;
        internal readonly CardMotionSettings Card;
        internal readonly FocusStyleSettings Focus;
        internal readonly OrbitTrackSettings[] Tracks;

        internal JacketMotionSnapshot(JacketMotionPreset preset)
        {
            Duration = MotionMath.Value(preset.loopDurationSeconds, 2f, 0.01f, 86400f);
            Delay = MotionMath.Value(preset.repeatDelaySeconds, 0f, 0f, 86400f);
            Ease = preset.motionEase == JacketMotionEase.EaseInOut ? JacketMotionEase.EaseInOut : JacketMotionEase.Linear;
            Speed = MotionMath.Value(preset.playbackSpeed, 1f, 0f, 100f);
            Unscaled = preset.useUnscaledTime;
            Card = preset.cardMotion;
            if (!MotionMath.Finite(Card.floatAmplitude)) Card.floatAmplitude = Vector3.zero;
            if (!MotionMath.Finite(Card.tiltEulerAmplitude)) Card.tiltEulerAmplitude = Vector3.zero;
            if (!MotionMath.Finite(Card.tiltPhase01)) Card.tiltPhase01 = Vector3.zero;
            Card.floatPhase01 = MotionMath.Value(Card.floatPhase01, 0f, -10000f, 10000f);
            Card.scalePhase01 = MotionMath.Value(Card.scalePhase01, 0f, -10000f, 10000f);
            Card.scalePulseAmplitude = MotionMath.Value(Card.scalePulseAmplitude, 0f, 0f, 0.5f);
            Card.floatCyclesPerLoop = Mathf.Clamp(Card.floatCyclesPerLoop, -32, 32);
            Card.tiltCyclesPerLoop = Mathf.Clamp(Card.tiltCyclesPerLoop, -32, 32);
            Card.scaleCyclesPerLoop = Mathf.Clamp(Card.scaleCyclesPerLoop, -32, 32);
            Focus = preset.focusStyle;
            Focus.scaleMultiplier = MotionMath.Value(Focus.scaleMultiplier, 1f, 0.01f, 10f);
            Focus.intensityMultiplier = MotionMath.Value(Focus.intensityMultiplier, 1f, 0f, 20f);
            Focus.speedMultiplier = MotionMath.Value(Focus.speedMultiplier, 1f, 0f, 10f);
            int count = Math.Min(preset.orbitTracks?.Length ?? 0, 32);
            Tracks = new OrbitTrackSettings[count];
            for (int index = 0; index < count; index++)
            {
                OrbitTrackSettings track = preset.orbitTracks[index];
                track.startDelaySeconds = MotionMath.Value(track.startDelaySeconds, 0f, 0f, 86400f);
                track.radialDeformation = MotionMath.Value(track.radialDeformation, 0f, -0.85f, 0.85f);
                track.deformationLobes = track.deformationLobes == 0 ? 2 : Mathf.Clamp(track.deformationLobes, 1, 16);
                track.deformationPhase01 = MotionMath.Value(track.deformationPhase01, 0f, -10000f, 10000f);
                if (!EllipseOrbitEvaluator.IsValid(track, 0d, Duration)) track.enabled = false;
                track.cometHeadSize = MotionMath.Value(track.cometHeadSize, 0.2f, 0f, 100f);
                track.guideLineWidth = MotionMath.Value(track.guideLineWidth, 0.01f, 0f, 10f);
                track.trailWidth = MotionMath.Value(track.trailWidth, 0.1f, 0f, 10f);
                track.trailTime = MotionMath.Value(track.trailTime, 0.4f, 0f, (float)Duration * 0.95f);
                track.trailIntensity = MotionMath.Value(track.trailIntensity, 1f, 0f, 64f);
                track.cometHeadColor = ColorValue(track.cometHeadColor);
                track.guideLineColor = ColorValue(track.guideLineColor);
                track.trailColor = ColorValue(track.trailColor);
                track.guideSegments = track.guideSegments <= 0 ? 128 : Mathf.Clamp(track.guideSegments, 16, 512);
                track.trailSegments = track.trailSegments <= 0 ? 64 : Mathf.Clamp(track.trailSegments, 8, 256);
                track.revolutionsPerLoop = Mathf.Clamp(track.revolutionsPerLoop, -32, 32);
                Tracks[index] = track;
            }
        }

        private static Color ColorValue(Color color) => !MotionMath.Finite(color) ? Color.white :
            new Color(Mathf.Clamp(color.r, 0f, 64f), Mathf.Clamp(color.g, 0f, 64f),
                Mathf.Clamp(color.b, 0f, 64f), Mathf.Clamp01(color.a));
    }

    internal sealed class OwnedRendererMaterial
    {
        private Renderer renderer;
        private Material source;
        private Material selected;
        private Color sourceTint = Color.white;
        private float sourceIntensity = 1f;
        internal Material Material { get; private set; }
        private static readonly int Tint = Shader.PropertyToID("_Color");
        private static readonly int Intensity = Shader.PropertyToID("_Intensity");

        internal void Bind(Renderer target, Material materialOverride = null)
        {
            if (renderer != target || !renderer || renderer.sharedMaterial != Material)
            {
                Release();
                renderer = target;
                if (!renderer) return;
                source = renderer.sharedMaterial;
            }
            Material requested = materialOverride ? materialOverride : source;
            if (!requested)
            {
                MotionResource.Destroy(Material); Material = null; selected = null;
                renderer.sharedMaterial = source;
                return;
            }
            if (!Material || selected != requested)
            {
                MotionResource.Destroy(Material);
                selected = requested;
                Material = new Material(selected) { name = selected.name + " (Jacket runtime)" };
                renderer.sharedMaterial = Material;
            }
            // Author edits are sampled only on configuration, never from already-tinted clones.
            Material.shader = selected.shader;
            Material.CopyPropertiesFromMaterial(selected);
            sourceTint = selected.HasProperty(Tint) ? selected.GetColor(Tint) : Color.white;
            if (!MotionMath.Finite(sourceTint)) sourceTint = Color.white;
            sourceIntensity = selected.HasProperty(Intensity) ? selected.GetFloat(Intensity) : 1f;
            if (!MotionMath.Finite(sourceIntensity)) sourceIntensity = 1f;
        }

        internal void ApplyTint(Color tint)
        { if (Material && Material.HasProperty(Tint)) Material.SetColor(Tint, sourceTint * tint); }
        internal void ApplyIntensity(float multiplier)
        { if (Material && Material.HasProperty(Intensity)) Material.SetFloat(Intensity, sourceIntensity * multiplier); }

        internal void Release()
        {
            if (renderer && Material && renderer.sharedMaterial == Material) renderer.sharedMaterial = source;
            MotionResource.Destroy(Material);
            renderer = null; source = null; selected = null; Material = null;
        }
    }

    internal static class MotionResource
    {
        internal static void Destroy(UnityEngine.Object value)
        {
            if (!value) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }
    }
}
