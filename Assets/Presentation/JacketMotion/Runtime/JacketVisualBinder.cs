using UnityEngine;

namespace REmind.Presentation.JacketMotion
{
    [DisallowMultipleComponent]
    public sealed class JacketVisualBinder : MonoBehaviour
    {
        public MeshRenderer imageRenderer;
        public MeshFilter imageMeshFilter;
        public MeshRenderer backgroundRenderer;
        public Color backgroundColor = new Color(0.015f, 0.025f, 0.06f, 1f);
        public Sprite initialSprite;
        public Texture initialTexture;

        private readonly OwnedRendererMaterial ownedMaterial = new OwnedRendererMaterial();
        private readonly OwnedRendererMaterial ownedBackground = new OwnedRendererMaterial();
        private Mesh mesh, sourceMesh;
        private bool initialized, requestedVisible = true;
        public bool HasJacket { get; private set; }
        public Texture CurrentTexture { get; private set; }
        private static readonly int Map = Shader.PropertyToID("_BaseMap");
        private static readonly int UVRect = Shader.PropertyToID("_UVRect");

        private void Awake() => Initialize();
        private void OnEnable() { Initialize(); RefreshVisibility(); }
        private void OnDisable()
        {
            if (imageRenderer) imageRenderer.enabled = false;
            if (backgroundRenderer) backgroundRenderer.enabled = false;
        }

        public void Initialize()
        {
            if (initialized) { RefreshMaterials(); return; }
            // Builders may add the component before assigning its explicit references.
            if (!imageRenderer || !imageMeshFilter || !imageRenderer.sharedMaterial ||
                !imageRenderer.sharedMaterial.HasProperty(Map)) return;
            initialized = true;
            if (imageMeshFilter)
            {
                sourceMesh = imageMeshFilter.sharedMesh;
                mesh = new Mesh { name = "Jacket fitted image mesh" };
                imageMeshFilter.sharedMesh = mesh;
            }
            RefreshMaterials();
            if (initialSprite) SetJacket(initialSprite);
            else if (initialTexture) SetJacketTexture(initialTexture);
            else RefreshVisibility();
        }

        private void RefreshMaterials()
        {
            ownedMaterial.Bind(imageRenderer);
            ownedBackground.Bind(backgroundRenderer);
            if (ownedBackground.Material)
            {
                ownedBackground.Material.SetTexture(Map, Texture2D.whiteTexture);
                ownedBackground.ApplyTint(backgroundColor);
                ownedBackground.Material.SetVector(UVRect, new Vector4(0f, 0f, 1f, 1f));
                ownedBackground.ApplyIntensity(1f);
            }
            if (ownedMaterial.Material)
            {
                ownedMaterial.Material.SetTexture(Map, CurrentTexture ? CurrentTexture : Texture2D.blackTexture);
                ownedMaterial.Material.SetVector(UVRect, new Vector4(0f, 0f, 1f, 1f));
                ownedMaterial.Material.SetTextureScale("_BaseMap", Vector2.one);
                ownedMaterial.Material.SetTextureOffset("_BaseMap", Vector2.zero);
                ownedMaterial.ApplyTint(Color.white); ownedMaterial.ApplyIntensity(1f);
            }
        }

        public void SetJacket(Sprite sprite)
        {
            Initialize();
            if (!sprite || !sprite.texture || sprite.rect.width <= 0f || sprite.rect.height <= 0f || sprite.pixelsPerUnit <= 0f)
            { Clear(); return; }
            Vector2[] vertices = sprite.vertices;
            Vector2[] uv = sprite.uv;
            ushort[] triangles = sprite.triangles;
            if (vertices.Length < 3 || uv.Length != vertices.Length || triangles.Length < 3) { Clear(); return; }
            float size = Mathf.Max(sprite.rect.width, sprite.rect.height);
            var image = new Vector3[vertices.Length];
            for (int index = 0; index < image.Length; index++)
                image[index] = new Vector3((vertices[index].x * sprite.pixelsPerUnit + sprite.pivot.x - sprite.rect.width * 0.5f) / size,
                    (vertices[index].y * sprite.pixelsPerUnit + sprite.pivot.y - sprite.rect.height * 0.5f) / size, -0.001f);
            var indices = new int[triangles.Length];
            for (int index = 0; index < indices.Length; index++) indices[index] = triangles[index];
            SetGeometry(image, uv, indices, sprite.texture);
        }

        public void SetJacketTexture(Texture texture)
        {
            Initialize();
            if (!texture || texture.width <= 0 || texture.height <= 0) { Clear(); return; }
            float longest = Mathf.Max(texture.width, texture.height);
            float halfWidth = texture.width / longest * 0.5f, halfHeight = texture.height / longest * 0.5f;
            SetGeometry(new[] { new Vector3(-halfWidth, -halfHeight, -0.001f), new Vector3(halfWidth, -halfHeight, -0.001f),
                    new Vector3(halfWidth, halfHeight, -0.001f), new Vector3(-halfWidth, halfHeight, -0.001f) },
                new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, new[] { 0, 2, 1, 0, 3, 2 }, texture);
        }

        private void SetGeometry(Vector3[] image, Vector2[] uv, int[] imageTriangles, Texture texture)
        {
            if (!mesh || !imageRenderer || !ownedMaterial.Material) { Clear(); return; }
            var colors = new Color[image.Length];
            for (int index = 0; index < colors.Length; index++) colors[index] = Color.white;
            mesh.Clear(); mesh.SetVertices(image); mesh.SetUVs(0, uv); mesh.SetColors(colors); mesh.SetTriangles(imageTriangles, 0);
            mesh.RecalculateBounds();
            ownedMaterial.Material.SetTexture(Map, texture);
            ownedMaterial.ApplyTint(Color.white);
            ownedMaterial.Material.SetVector(UVRect, new Vector4(0f, 0f, 1f, 1f));
            ownedMaterial.Material.SetTextureScale("_BaseMap", Vector2.one);
            ownedMaterial.Material.SetTextureOffset("_BaseMap", Vector2.zero);
            ownedMaterial.ApplyIntensity(1f);
            CurrentTexture = texture; HasJacket = true; RefreshVisibility();
        }

        public void SetVisible(bool visible) { requestedVisible = visible; RefreshVisibility(); }
        private void RefreshVisibility()
        {
            bool visible = requestedVisible && HasJacket && isActiveAndEnabled;
            if (imageRenderer) imageRenderer.enabled = visible;
            if (backgroundRenderer) backgroundRenderer.enabled = visible;
        }
        private void Clear()
        {
            HasJacket = false; CurrentTexture = null;
            if (mesh) mesh.Clear();
            if (ownedMaterial.Material) ownedMaterial.Material.SetTexture(Map, Texture2D.blackTexture);
            RefreshVisibility();
        }

        private void OnDestroy()
        {
            ownedMaterial.Release();
            ownedBackground.Release();
            if (imageMeshFilter && imageMeshFilter.sharedMesh == mesh) imageMeshFilter.sharedMesh = sourceMesh;
            MotionResource.Destroy(mesh);
        }
    }
}
