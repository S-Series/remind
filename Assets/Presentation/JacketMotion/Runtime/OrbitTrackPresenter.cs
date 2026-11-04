using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    [DisallowMultipleComponent]
    public sealed class OrbitTrackPresenter : MonoBehaviour
    {
        public Transform head;
        public MeshRenderer headRenderer;
        public LineRenderer guide;
        public MeshFilter tailFilter;
        public MeshRenderer tailRenderer;

        private OrbitTrackSettings settings;
        private double duration;
        private double delay;
        private JacketMotionEase ease;
        private Camera viewCamera;
        private bool configured, visible, topologyReady, tailHasMotion;
        private Mesh tailMesh, sourceMesh;
        private Vector3[] vertices;
        private Vector2[] uv;
        private Color[] colors;
        private int[] indices;
        private readonly OwnedRendererMaterial headMaterial = new OwnedRendererMaterial();
        private readonly OwnedRendererMaterial guideMaterial = new OwnedRendererMaterial();
        private readonly OwnedRendererMaterial tailMaterial = new OwnedRendererMaterial();
        private static readonly int MotionTime = Shader.PropertyToID("_MotionTime");
        private static readonly int LoopDuration = Shader.PropertyToID("_LoopDuration");
        public int TailVertexCount => tailMesh ? tailMesh.vertexCount : 0;

        public void Configure(OrbitTrackSettings track, double loopDurationSeconds, Camera camera,
            JacketMotionEase motionEase = JacketMotionEase.Linear, double repeatDelaySeconds = 0d)
        {
            settings = track; duration = loopDurationSeconds; viewCamera = camera;
            ease = motionEase; delay = repeatDelaySeconds;
            configured = EllipseOrbitEvaluator.IsValid(settings, 0d, duration) && JacketMotionTiming.IsValid(0d, duration, delay, ease, settings.startDelaySeconds) &&
                MotionMath.Finite(settings.cometHeadSize) && settings.cometHeadSize >= 0f &&
                MotionMath.Finite(settings.guideLineWidth) && settings.guideLineWidth >= 0f &&
                MotionMath.Finite(settings.trailTime) && settings.trailTime >= 0f &&
                MotionMath.Finite(settings.trailWidth) && settings.trailWidth >= 0f &&
                MotionMath.Finite(settings.trailIntensity) && settings.trailIntensity >= 0f &&
                MotionMath.Finite(settings.cometHeadColor) && MotionMath.Finite(settings.guideLineColor) && MotionMath.Finite(settings.trailColor);
            if (!configured) { SetVisible(false); return; }
            headMaterial.Bind(headRenderer, settings.headMaterial);
            guideMaterial.Bind(guide, settings.guideMaterial);
            tailMaterial.Bind(tailRenderer, settings.trailMaterial);
            headMaterial.ApplyTint(settings.cometHeadColor);
            guideMaterial.ApplyTint(Color.white); tailMaterial.ApplyTint(Color.white);
            if (guide)
            {
                int count = Mathf.Clamp(settings.guideSegments, 16, 512);
                var positions = new Vector3[count];
                OrbitTrackSettings shape = settings; shape.revolutionsPerLoop = 1;
                for (int index = 0; index < count; index++)
                {
                    Vector3 point = EllipseOrbitEvaluator.EvaluatePhase(shape, index / (double)count).Position;
                    positions[index] = guide.transform.InverseTransformPoint(transform.TransformPoint(point));
                }
                guide.useWorldSpace = false; guide.loop = true;
                guide.positionCount = count; guide.SetPositions(positions);
                guide.widthMultiplier = settings.guideLineWidth;
                guide.startColor = guide.endColor = settings.guideLineColor;
            }
            if (tailFilter)
            {
                if (!tailMesh)
                {
                    sourceMesh = tailFilter.sharedMesh;
                    tailMesh = new Mesh { name = "Jacket deterministic ribbon" };
                    tailMesh.MarkDynamic(); tailFilter.sharedMesh = tailMesh;
                }
                int count = Mathf.Clamp(settings.trailSegments, 8, 256);
                vertices = new Vector3[count * 2]; uv = new Vector2[count * 2]; colors = new Color[count * 2];
                indices = new int[(count - 1) * 6];
                for (int index = 0; index < count; index++)
                {
                    float fraction = index / (float)(count - 1);
                    uv[index * 2] = new Vector2(1f - fraction, 0f);
                    uv[index * 2 + 1] = new Vector2(1f - fraction, 1f);
                    Color color = settings.trailColor; color.a *= fraction * fraction;
                    colors[index * 2] = colors[index * 2 + 1] = color;
                    if (index == count - 1) continue;
                    int offset = index * 6, vertex = index * 2;
                    indices[offset] = vertex; indices[offset + 1] = vertex + 2; indices[offset + 2] = vertex + 1;
                    indices[offset + 3] = vertex + 1; indices[offset + 4] = vertex + 2; indices[offset + 5] = vertex + 3;
                }
                ClearTrail();
            }
        }

        public void EvaluateAt(double elapsedSeconds, float focusIntensity = 1f)
        {
            if (!configured || !MotionMath.Finite(elapsedSeconds)) return;
            focusIntensity = MotionMath.Value(focusIntensity, 1f, 0f, 20f);
            OrbitPose pose = EllipseOrbitEvaluator.Evaluate(settings, elapsedSeconds, duration, ease, delay);
            if (head)
            {
                head.position = transform.TransformPoint(pose.Position);
                head.localScale = Vector3.one * settings.cometHeadSize;
            }
            JacketMotionPhase phase = JacketMotionTiming.Evaluate(elapsedSeconds, duration, delay, ease, settings.startDelaySeconds);
            float phaseTime = (float)phase.CycleTime;
            tailHasMotion = !phase.IsBeforeStart && !(phase.IsWaiting && phase.CycleTime - duration >= settings.trailTime);
            ApplyTime(headMaterial, phaseTime, focusIntensity);
            ApplyTime(guideMaterial, phaseTime, focusIntensity);
            ApplyTime(tailMaterial, phaseTime, focusIntensity * settings.trailIntensity);
            if (tailMesh && vertices != null)
            {
                int count = vertices.Length / 2;
                Vector3 forward = viewCamera ? transform.InverseTransformDirection(viewCamera.transform.forward).normalized : Vector3.forward;
                for (int index = 0; index < count; index++)
                {
                    float fraction = index / (float)(count - 1);
                    OrbitPose point = EllipseOrbitEvaluator.Evaluate(settings,
                        elapsedSeconds - settings.trailTime * (1d - fraction), duration, ease, delay);
                    Vector3 normal = Vector3.Cross(point.Direction, forward).normalized;
                    Vector3 offset = normal * (settings.trailWidth * fraction * 0.5f);
                    vertices[index * 2] = tailFilter.transform.InverseTransformPoint(transform.TransformPoint(point.Position - offset));
                    vertices[index * 2 + 1] = tailFilter.transform.InverseTransformPoint(transform.TransformPoint(point.Position + offset));
                }
                tailMesh.SetVertices(vertices);
                if (!topologyReady)
                {
                    tailMesh.SetUVs(0, uv); tailMesh.SetColors(colors); tailMesh.SetTriangles(indices, 0);
                    topologyReady = true;
                }
                tailMesh.RecalculateBounds();
            }
            RefreshVisibility();
        }

        public void SetVisible(bool value) { visible = value; RefreshVisibility(); }
        private void RefreshVisibility()
        {
            bool show = visible && configured && settings.enabled && isActiveAndEnabled;
            if (headRenderer) headRenderer.enabled = show && headMaterial.Material && settings.cometHeadSize > 0f;
            if (guide) guide.enabled = show && guideMaterial.Material && settings.guideLineWidth > 0f;
            if (tailRenderer) tailRenderer.enabled = show && tailMaterial.Material && topologyReady && tailHasMotion && settings.trailTime > 0f &&
                settings.trailWidth > 0f && settings.revolutionsPerLoop != 0;
        }
        public void ClearTrail() { if (tailMesh) tailMesh.Clear(); topologyReady = false; if (tailRenderer) tailRenderer.enabled = false; }
        private void OnDisable() { ClearTrail(); if (headRenderer) headRenderer.enabled = false; if (guide) guide.enabled = false; }
        private void OnDestroy()
        {
            headMaterial.Release(); guideMaterial.Release(); tailMaterial.Release();
            if (tailFilter && tailFilter.sharedMesh == tailMesh) tailFilter.sharedMesh = sourceMesh;
            MotionResource.Destroy(tailMesh);
        }
        private void ApplyTime(OwnedRendererMaterial owner, float time, float intensity)
        {
            Material material = owner.Material;
            if (!material) return;
            if (material.HasProperty(MotionTime)) material.SetFloat(MotionTime, time);
            if (material.HasProperty(LoopDuration)) material.SetFloat(LoopDuration, (float)(duration + delay));
            owner.ApplyIntensity(intensity);
        }
    }
}
