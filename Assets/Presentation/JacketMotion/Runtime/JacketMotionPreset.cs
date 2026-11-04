using System;
using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    public enum JacketMotionEase { Linear = 0, EaseInOut = 1 }
    [Serializable]
    public struct CardMotionSettings
    {
        public Vector3 floatAmplitude;
        public int floatCyclesPerLoop;
        public float floatPhase01;
        public Vector3 tiltEulerAmplitude;
        public int tiltCyclesPerLoop;
        public Vector3 tiltPhase01;
        public float scalePulseAmplitude;
        public int scaleCyclesPerLoop;
        public float scalePhase01;
    }

    [Serializable]
    public struct FocusStyleSettings
    {
        public float scaleMultiplier;
        public float intensityMultiplier;
        public float speedMultiplier;
    }

    [Serializable]
    public struct OrbitTrackSettings
    {
        public bool enabled;
        public Vector3 localCenterOffset;
        public float radiusX, radiusY;
        public Vector3 planeEulerRotation;
        public float initialPhase01;
        public int revolutionsPerLoop;
        [Min(0f)] public float startDelaySeconds;
        [Range(-0.85f, 0.85f)] public float radialDeformation;
        [Range(0, 16)] public int deformationLobes;
        public float deformationPhase01;
        public Material headMaterial, guideMaterial, trailMaterial;
        public float cometHeadSize;
        [ColorUsage(true, true)] public Color cometHeadColor;
        public float guideLineWidth;
        [ColorUsage(true, true)] public Color guideLineColor;
        public float trailTime, trailWidth;
        [ColorUsage(true, true)] public Color trailColor;
        public float trailIntensity;
        [Range(16, 512)] public int guideSegments;
        [Range(8, 256)] public int trailSegments;
    }

    [CreateAssetMenu(menuName = "ReMind/Presentation/Jacket Motion Preset")]
    public sealed class JacketMotionPreset : ScriptableObject
    {
        [Min(0.01f)] public float loopDurationSeconds = 2f;
        public JacketMotionEase motionEase;
        [Min(0f)] public float repeatDelaySeconds;
        [Min(0f)] public float playbackSpeed = 1f;
        public bool useUnscaledTime = true;
        public CardMotionSettings cardMotion = new CardMotionSettings
        {
            floatAmplitude = new Vector3(0f, 0.05f, 0f), floatCyclesPerLoop = 1,
            tiltEulerAmplitude = new Vector3(2f, 2f, 1f), tiltCyclesPerLoop = 1,
            tiltPhase01 = new Vector3(0f, 0.25f, 0.5f),
            scalePulseAmplitude = 0.015f, scaleCyclesPerLoop = 1
        };
        public OrbitTrackSettings[] orbitTracks = Array.Empty<OrbitTrackSettings>();
        public FocusStyleSettings focusStyle = new FocusStyleSettings
        { scaleMultiplier = 1.025f, intensityMultiplier = 1.2f, speedMultiplier = 1.05f };
    }
}
