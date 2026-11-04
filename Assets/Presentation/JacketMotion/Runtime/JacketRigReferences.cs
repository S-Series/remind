using System;
using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    public enum JacketMotionState { Stopped, Playing, Paused }

    [Serializable]
    public sealed class JacketRigReferences
    {
        public Transform cardMotionRoot;
        public Transform orbitRoot;
        public JacketVisualBinder jacketVisual;
        public OrbitTrackPresenter trackTemplate;
        public OrbitTrackPresenter[] tracks = Array.Empty<OrbitTrackPresenter>();
        public Camera viewCamera;
    }

    public readonly struct OrbitPose
    {
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public OrbitPose(Vector3 position, Vector3 direction) { Position = position; Direction = direction; }
    }

    public readonly struct CardPose
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly Vector3 Scale;
        public CardPose(Vector3 position, Quaternion rotation, Vector3 scale)
        { Position = position; Rotation = rotation; Scale = scale; }
    }
}
