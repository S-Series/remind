using UnityEngine;

namespace REmind.Gameplay.Presentation
{
    /// <summary>
    /// Breaks the play screen into flying shards and puts it back together.
    /// Put it in a song's Presentation Prefab and call <see cref="Shatter"/>
    /// and <see cref="Restore"/> from the song's script. While broken, the
    /// main camera draws into a texture and the shards show that texture,
    /// so the play stays live on the pieces. A screen-space overlay UI is
    /// drawn after all cameras and does not break.
    /// </summary>
    public sealed class ScreenShatter : MonoBehaviour
    {
        // Every value below is a placeholder until the look is decided (2026-12-17).
        [Header("Pieces")]
        [SerializeField, Min(1)] private int columns = 8;
        [SerializeField, Min(1)] private int rows = 5;
        [Tooltip("0 gives an even grid, 0.5 very uneven pieces.")]
        [SerializeField, Range(0f, 0.5f)] private float jitter = 0.35f;
        [SerializeField] private int seed = 1;

        [Header("Break")]
        [Tooltip("Where the screen is hit, from (0,0) bottom left to (1,1) top right.")]
        [SerializeField] private Vector2 impactPoint = new Vector2(0.5f, 0.5f);
        [SerializeField, Min(0.01f)] private float shatterSeconds = 0.35f;
        [SerializeField, Min(0.01f)] private float restoreSeconds = 0.6f;
        [Tooltip("How far a piece flies from the impact, in screen heights.")]
        [SerializeField, Min(0f)] private float spread = 0.35f;
        [SerializeField, Min(0f)] private float maxSpinDegrees = 40f;
        [Tooltip("How much a piece shrinks when fully apart (0 keeps its size).")]
        [SerializeField, Range(0f, 1f)] private float shrink = 0.15f;
        [Tooltip("How much later the pieces far from the impact follow the near ones.")]
        [SerializeField, Min(0f)] private float ripple = 0.4f;

        [Header("Rendering")]
        [SerializeField] private Shader shardShader;
        [Tooltip("Left empty, the camera tagged MainCamera is used.")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Color gapColor = Color.black;

        private Camera sourceCamera;
        private RenderTexture screenTexture;
        private GameObject rig;
        private Camera shardCamera;
        private Mesh mesh;
        private Material material;
        private Vector2[] corners;
        private Vector3[] vertices;
        private Vector2[] flyDirections;
        private float[] spins;
        private float[] distances;
        private float amount;
        private float target;

        /// <summary>True from the start of the break until the screen is whole again.</summary>
        public bool IsBroken => rig && rig.activeSelf;

        /// <summary>Breaks the screen. The pieces stay apart until <see cref="Restore"/>.</summary>
        public void Shatter()
        {
            if (!isActiveAndEnabled) return;
            if (!IsBroken && !Begin()) return;
            target = 1f;
        }

        /// <summary>Brings the pieces back; the screen is whole when they arrive.</summary>
        public void Restore() => target = 0f;

        private bool Begin()
        {
            // The prefab is created at run time, so it cannot hold a scene reference.
            sourceCamera = targetCamera ? targetCamera : Camera.main;
            if (!sourceCamera || sourceCamera.targetTexture)
            {
                Debug.LogWarning("Screen shatter needs a camera that draws to the screen.", this);
                return false;
            }
            Shader shader = shardShader ? shardShader
                : Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader)
            {
                Debug.LogWarning("Screen shatter has no shader for its pieces.", this);
                return false;
            }
            screenTexture = new RenderTexture(Screen.width, Screen.height, 24)
                { name = "Screen Shatter" };
            if (!material) material = new Material(shader);
            material.mainTexture = screenTexture;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", screenTexture);
            BuildRig();
            sourceCamera.targetTexture = screenTexture;
            amount = 0f;
            ApplyPose();
            rig.SetActive(true);
            return true;
        }

        private void BuildRig()
        {
            if (!rig)
            {
                rig = new GameObject("Screen Shatter Rig");
                rig.transform.SetParent(transform, false);
                rig.SetActive(false);
                shardCamera = rig.AddComponent<Camera>();
                shardCamera.orthographic = true;
                shardCamera.orthographicSize = 1f;
                shardCamera.nearClipPlane = 0.1f;
                shardCamera.farClipPlane = 4f;
                shardCamera.clearFlags = CameraClearFlags.SolidColor;
                var pieces = new GameObject("Pieces");
                pieces.transform.SetParent(rig.transform, false);
                pieces.transform.localPosition = new Vector3(0f, 0f, 2f);
                mesh = new Mesh { name = "Screen Shards" };
                mesh.MarkDynamic();
                pieces.AddComponent<MeshFilter>().sharedMesh = mesh;
                pieces.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            shardCamera.backgroundColor = gapColor;
            shardCamera.depth = sourceCamera.depth + 1f;
            // Far outside the play camera's view, so neither camera sees the other's content.
            rig.transform.SetPositionAndRotation(
                sourceCamera.transform.position +
                Vector3.down * (sourceCamera.farClipPlane * 3f + 1000f),
                Quaternion.identity);

            corners = ScreenShardLayout.Build(columns, rows, jitter, seed);
            int shards = corners.Length / 3;
            vertices = new Vector3[corners.Length];
            flyDirections = new Vector2[shards];
            spins = new float[shards];
            distances = new float[shards];
            var random = new System.Random(seed);
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float farthest = 0.0001f;
            for (int i = 0; i < shards; i++)
            {
                Vector2 centre = (corners[i * 3] + corners[i * 3 + 1] + corners[i * 3 + 2]) / 3f;
                Vector2 away = centre - impactPoint;
                away.x *= aspect;
                distances[i] = away.magnitude;
                farthest = Mathf.Max(farthest, distances[i]);
                Vector2 direction = away.sqrMagnitude > 1e-8f ? away.normalized : Vector2.up;
                // Some scatter so the pieces do not fly in perfect rays.
                float scatter = ((float)random.NextDouble() * 2f - 1f) * 0.6f;
                flyDirections[i] = (Vector2)(Quaternion.Euler(0f, 0f, scatter * Mathf.Rad2Deg) * direction) *
                    (0.6f + 0.8f * (float)random.NextDouble());
                spins[i] = ((float)random.NextDouble() * 2f - 1f) * maxSpinDegrees;
            }
            for (int i = 0; i < shards; i++) distances[i] /= farthest;

            var triangles = new int[corners.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = corners;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(100f, 100f, 1f));
        }

        private void ApplyPose()
        {
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            for (int i = 0; i < distances.Length; i++)
            {
                float progress = ScreenShardLayout.ShardProgress(amount, distances[i], ripple);
                Vector2 a = corners[i * 3], b = corners[i * 3 + 1], c = corners[i * 3 + 2];
                Vector2 centre = (a + b + c) / 3f;
                Quaternion spin = Quaternion.Euler(0f, 0f, spins[i] * progress);
                float scale = 1f - shrink * progress;
                // Two world units are one screen height.
                Vector2 offset = flyDirections[i] * (spread * 2f * progress);
                for (int corner = 0; corner < 3; corner++)
                {
                    Vector2 point = corners[i * 3 + corner];
                    Vector2 local = point - centre;
                    local.x *= aspect;
                    Vector2 turned = (Vector2)(spin * (local * 2f * scale));
                    vertices[i * 3 + corner] = new Vector3(
                        (centre.x - 0.5f) * 2f * aspect + turned.x + offset.x,
                        (centre.y - 0.5f) * 2f + turned.y + offset.y, 0f);
                }
            }
            mesh.vertices = vertices;
        }

        private void Update()
        {
            if (!IsBroken) return;
            float seconds = target > amount ? shatterSeconds : restoreSeconds;
            amount = Mathf.MoveTowards(amount, target, Time.deltaTime / seconds);
            if (amount <= 0f && target <= 0f)
            {
                End();
                return;
            }
            ApplyPose();
        }

        private void End()
        {
            if (sourceCamera && sourceCamera.targetTexture == screenTexture)
                sourceCamera.targetTexture = null;
            sourceCamera = null;
            if (rig) rig.SetActive(false);
            if (screenTexture)
            {
                screenTexture.Release();
                Destroy(screenTexture);
                screenTexture = null;
            }
        }

        // The play screen must never be left drawing into a texture nobody shows.
        private void OnDisable() => End();

        private void OnDestroy()
        {
            End();
            if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }
    }
}
