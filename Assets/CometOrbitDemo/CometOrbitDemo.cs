using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace REmind.Demos
{
    [DisallowMultipleComponent]
    public sealed class CometOrbitDemo : MonoBehaviour
    {
        [Serializable]
        public sealed class Orbit
        {
            public Vector2 radii = new Vector2(3f, 1.8f);
            public Vector3 tilt;
            public float phaseDegrees;
            public float degreesPerSecond = 32f;
            [ColorUsage(false, true)] public Color color = new Color(1f, .77f, .4f);
        }

        public Orbit[] orbits =
        {
            new Orbit { tilt = new Vector3(18, -12, 24), phaseDegrees = 20 },
            new Orbit { radii = new Vector2(2.65f, 1.65f), tilt = new Vector3(-22, 18, -32), phaseDegrees = 145, degreesPerSecond = -43, color = new Color(.45f, .75f, 1f) },
            new Orbit { radii = new Vector2(2.35f, 2f), tilt = new Vector3(30, 24, 68), phaseDegrees = 265, degreesPerSecond = 25, color = new Color(.87f, .58f, 1f) }
        };
        public Material trailMaterial;
        public Material orbitMaterial;
        public Material starMaterial;
        public Material centerMaterial;
        [Min(.1f)] public float trailDuration = 1.6f;
        [Min(.005f)] public float trailWidth = .13f;
        [Min(.005f)] public float orbitWidth = .012f;
        [Min(.01f)] public float headSize = .34f;
        [Min(0)] public float speedMultiplier = 1f;
        public bool useUnscaledTime = true;

        private Transform visuals;
        private Transform[] heads;
        private TrailRenderer[] trails;
        private LineRenderer[] lines;
        private Renderer[] sparkles;
        private Mesh quad;
        private double elapsed;
        private Matrix4x4 previousPose;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (!visuals) BuildVisuals();
            visuals.gameObject.SetActive(true);
            elapsed = 0;
            PlaceHeads();
            previousPose = transform.localToWorldMatrix;
            foreach (var trail in trails)
            {
                trail.Clear();
                trail.emitting = true;
            }
        }

        private void OnDisable()
        {
            if (trails == null) return;
            foreach (var trail in trails)
                if (trail) { trail.emitting = false; trail.Clear(); }
            if (visuals) visuals.gameObject.SetActive(false);
        }

        private void Update()
        {
            elapsed = (elapsed + (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) * speedMultiplier) % 36000d;
            PlaceHeads();
            float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y), Mathf.Abs(transform.lossyScale.z));
            // Keep continuous parent motion, but discard history after a large jump in one frame.
            bool jumped = Vector3.Distance(previousPose.GetColumn(3), transform.position) > Mathf.Max(.1f, scale)
                || Quaternion.Angle(previousPose.rotation, transform.rotation) > 45
                || Vector3.Distance(previousPose.lossyScale, transform.lossyScale) > Mathf.Max(.1f, scale * .25f);
            if (jumped)
            {
                foreach (var trail in trails) trail.Clear();
            }
            previousPose = transform.localToWorldMatrix;
            foreach (var line in lines) line.widthMultiplier = orbitWidth * scale;
            foreach (var trail in trails)
            {
                trail.widthMultiplier = trailWidth * Mathf.Abs(scale);
                trail.time = trailDuration;
            }
            for (int i = 0; i < sparkles.Length; i++)
            {
                float pulse = .55f + .45f * Mathf.Sin((float)elapsed * 1.3f + i * 2.4f);
                sparkles[i].transform.localScale = Vector3.one * (.07f + pulse * .04f);
            }
        }

        private void PlaceHeads()
        {
            for (int i = 0; i < heads.Length; i++)
            {
                var orbit = orbits[i];
                float angle = (float)((elapsed * orbit.degreesPerSecond + orbit.phaseDegrees) % 360d) * Mathf.Deg2Rad;
                heads[i].localPosition = Point(orbit, angle);
            }
        }

        private static Vector3 Point(Orbit orbit, float angle)
        {
            return Quaternion.Euler(orbit.tilt) * new Vector3(orbit.radii.x * Mathf.Cos(angle), orbit.radii.y * Mathf.Sin(angle), 0);
        }

        private void BuildVisuals()
        {
            visuals = new GameObject("Comet Visuals").transform;
            visuals.SetParent(transform, false);
            quad = new Mesh { name = "Comet billboard quad" };
            quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 2);
            heads = new Transform[orbits.Length];
            trails = new TrailRenderer[orbits.Length];
            lines = new LineRenderer[orbits.Length];
            for (int i = 0; i < orbits.Length; i++)
            {
                var orbit = orbits[i];
                var line = new GameObject("Orbit " + (i + 1)).AddComponent<LineRenderer>();
                lines[i] = line;
                line.transform.SetParent(visuals, false);
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = 160;
                for (int j = 0; j < line.positionCount; j++) line.SetPosition(j, Point(orbit, j * Mathf.PI * 2 / line.positionCount));
                line.widthMultiplier = orbitWidth;
                line.sharedMaterial = orbitMaterial;
                line.startColor = line.endColor = Color.white;
                Tint(line, new Color(orbit.color.r * .32f, orbit.color.g * .32f, orbit.color.b * .32f, 1));
                Configure(line);
                heads[i] = Billboard("Comet Head " + (i + 1), starMaterial, orbit.color * 5f, headSize).transform;
                var trail = heads[i].gameObject.AddComponent<TrailRenderer>();
                trails[i] = trail;
                trail.sharedMaterial = trailMaterial;
                trail.time = trailDuration;
                trail.minVertexDistance = .015f;
                trail.textureMode = LineTextureMode.Stretch;
                trail.alignment = LineAlignment.View;
                trail.numCornerVertices = 3;
                trail.numCapVertices = 3;
                trail.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.55f, .58f), new Keyframe(1, 0));
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.7f, .45f), new GradientAlphaKey(0, 1) });
                trail.colorGradient = gradient;
                Tint(trail, orbit.color * 2.8f);
                Configure(trail);
            }
            Billboard("Central Glow", centerMaterial, new Color(.32f, .42f, .8f, .2f), 3.2f);
            sparkles = new Renderer[9];
            for (int i = 0; i < sparkles.Length; i++)
            {
                sparkles[i] = Billboard("Sparkle " + (i + 1), starMaterial, new Color(1.3f, 1.1f, .75f, 1), .1f);
                sparkles[i].transform.localPosition = Point(orbits[i % orbits.Length], (i * .71f + .2f));
            }
        }

        private Renderer Billboard(string name, Material material, Color color, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(visuals, false);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            Tint(renderer, color);
            Configure(renderer);
            return renderer;
        }

        private static void Tint(Renderer renderer, Color color)
        {
            var properties = new MaterialPropertyBlock();
            color.a = Mathf.Clamp01(color.a);
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
        }

        private static void Configure(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void OnDestroy()
        {
            if (visuals) Destroy(visuals.gameObject);
            if (quad) Destroy(quad);
        }
    }
}
