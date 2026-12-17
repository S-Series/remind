using System;
using UnityEngine;
using UnityEngine.Sprites;

[DisallowMultipleComponent]
public sealed class NoteLength : MonoBehaviour
{
    [Serializable]
    public struct RibbonPoint
    {
        public float x1;
        public float x2;
        public float y;

        public RibbonPoint(float x1, float x2, float y)
        {
            this.x1 = x1;
            this.x2 = x2;
            this.y = y;
        }
    }

    [Header("Ribbon Body")]
    [SerializeField] private Sprite baseSprite;
    [SerializeField, Min(0f)] private float ribbonHalfWidthOverride;
    [SerializeField] private Material ribbonMaterialOverride;
    [SerializeField, Min(0f)] private float ribbonThickness;
    [SerializeField] private RibbonPoint[] ribbonPoints =
        Array.Empty<RibbonPoint>();
    [Header("Editor Preview")]
    [SerializeField] private GameObject unlinkedPreviewRibbon;

    private static readonly int[] TintProperties =
    {
        Shader.PropertyToID("_Color"),
        Shader.PropertyToID("_TopColor"),
        Shader.PropertyToID("_SideTopColor"),
        Shader.PropertyToID("_SideBottomColor"),
        Shader.PropertyToID("_EdgeColor")
    };

    private Color[] ribbonBaseTints;
    private float currentLength;
    private GameObject ribbonObject;
    private MeshFilter ribbonMeshFilter;
    private MeshRenderer ribbonMeshRenderer;
    private PolygonCollider2D ribbonCollider;
    private Mesh ribbonMesh;
    private Material ribbonMaterial;
    private NoteView noteView;
    private bool ribbonColliderEnabled = true;
    private float verticalDisplayScale = 1f;

    public bool IsBoxBody => ribbonThickness > Mathf.Epsilon;

    /// <summary>리본이 차지하는 로컬 폭의 절반입니다.</summary>
    public float DefaultHalfWidth => ribbonHalfWidthOverride > 0f
        ? ribbonHalfWidthOverride
        : baseSprite
        ? baseSprite.bounds.extents.x
        : 0f;

    /// <summary>시작점에서 위쪽으로 표시할 로컬 Y 길이를 적용합니다.</summary>
    public void SetLength(float length)
    {
        if (ribbonPoints == null || ribbonPoints.Length < 2)
        {
            SetStraightLength(length);
            return;
        }

        currentLength = Mathf.Max(0f, length);

        if (currentLength > Mathf.Epsilon)
        {
            SetUnlinkedPreviewVisible(false);
        }

        RefreshRibbon();
    }

    /// <summary>설정된 폭으로 곧은 리본을 만들어 길이를 적용합니다.</summary>
    public void SetStraightLength(float length)
    {
        float halfWidth = DefaultHalfWidth;
        SetRibbon(
            length,
            new[]
            {
                new RibbonPoint(-halfWidth, halfWidth, 0f),
                new RibbonPoint(-halfWidth, halfWidth, 1f)
            });
    }

    /// <summary>런타임 리본 단면 배열과 표시 길이를 한 번에 적용합니다.</summary>
    public void SetRibbon(float length, RibbonPoint[] points)
    {
        currentLength = Mathf.Max(0f, length);
        ribbonPoints = ClonePoints(points);

        if (currentLength > Mathf.Epsilon)
        {
            SetUnlinkedPreviewVisible(false);
        }

        RefreshRibbon();
    }

    /// <summary>
    /// 연결 전 Long Note임을 구분하는 짧은 편집용 Ribbon Stub을 표시합니다.
    /// 실제 길이가 존재하면 Stub 대신 생성 Ribbon을 사용합니다.
    /// </summary>
    public void SetUnlinkedPreviewVisible(bool visible)
    {
        if (unlinkedPreviewRibbon)
        {
            unlinkedPreviewRibbon.SetActive(
                visible && currentLength <= Mathf.Epsilon);
        }
    }

    /// <summary>런타임에서 리본 단면 배열을 교체하고 현재 길이로 다시 만듭니다.</summary>
    public void SetRibbonPoints(RibbonPoint[] points)
    {
        ribbonPoints = ClonePoints(points);
        RefreshRibbon();
    }

    /// <summary>
    /// 노트 머리 크기를 역보정할 때에도 Long 구간의 화면상 길이는 유지하도록
    /// 리본의 세로 길이에만 표시 배율을 적용합니다.
    /// </summary>
    public void SetVerticalDisplayScale(float scale)
    {
        if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scale),
                scale,
                "Vertical display scale must be finite and greater than zero.");
        }

        if (Mathf.Approximately(verticalDisplayScale, scale))
        {
            return;
        }

        verticalDisplayScale = scale;
        RefreshRibbon();
    }

    /// <summary>표시 전용 노트 등에서 생성 리본의 판정 사용 여부를 지정합니다.</summary>
    public void SetRibbonColliderEnabled(bool enabled)
    {
        ribbonColliderEnabled = enabled;

        if (ribbonCollider)
        {
            ribbonCollider.enabled = enabled &&
                currentLength > Mathf.Epsilon;
        }
    }

    /// <summary>생성 리본의 색을 원래 색 대비 배율로 어둡게 하거나 되돌립니다.</summary>
    /// <summary>The renderer of the ribbon body, once it has been built.</summary>
    public Renderer RibbonRenderer => ribbonMeshRenderer;

    /// <summary>
    /// Recolours the ribbon body. Each of its colours keeps its own
    /// brightness and alpha and takes the hue of the tint.
    /// </summary>
    public void SetRibbonTint(Color tint)
    {
        if (!ribbonMaterial)
        {
            return;
        }

        CaptureRibbonBaseTints();

        for (int i = 0; i < ribbonBaseTints.Length; i++)
        {
            ribbonBaseTints[i] = NoteTint.Recolor(ribbonBaseTints[i], tint);
        }

        SetRibbonBrightness(1f);
    }

    private void CaptureRibbonBaseTints()
    {
        if (ribbonBaseTints != null)
        {
            return;
        }

        ribbonBaseTints = new Color[TintProperties.Length];

        for (int i = 0; i < TintProperties.Length; i++)
        {
            if (ribbonMaterial.HasProperty(TintProperties[i]))
            {
                ribbonBaseTints[i] =
                    ribbonMaterial.GetColor(TintProperties[i]);
            }
        }
    }

    public void SetRibbonBrightness(float brightness)
    {
        if (!ribbonMaterial)
        {
            return;
        }

        CaptureRibbonBaseTints();

        for (int i = 0; i < TintProperties.Length; i++)
        {
            if (!ribbonMaterial.HasProperty(TintProperties[i]))
            {
                continue;
            }

            Color tint = ribbonBaseTints[i];
            tint.r *= brightness;
            tint.g *= brightness;
            tint.b *= brightness;
            ribbonMaterial.SetColor(TintProperties[i], tint);
        }
    }

    private void Awake()
    {
        noteView = GetComponent<NoteView>();
        SetUnlinkedPreviewVisible(false);
        RefreshRibbon();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            RefreshRibbon();
        }
    }

    private void OnDestroy()
    {
        if (ribbonMesh)
        {
            Destroy(ribbonMesh);
        }

        if (ribbonMaterial && ribbonMaterial.HasProperty("_MainTex"))
        {
            Destroy(ribbonMaterial);
        }
    }

    private void RefreshRibbon()
    {
        if (currentLength <= Mathf.Epsilon ||
            !CanBuildRibbon() || !EnsureRibbonRenderer())
        {
            SetRibbonVisible(false);
            return;
        }

        BuildRibbonMesh();
        SetRibbonVisible(true);
        noteView?.RefreshClickColliders();
    }

    private bool CanBuildRibbon()
    {
        if (!baseSprite || ribbonPoints == null || ribbonPoints.Length < 2)
        {
            return false;
        }

        float startY = ribbonPoints[0].y;
        float endY = ribbonPoints[ribbonPoints.Length - 1].y;

        if (!float.IsFinite(startY) ||
            !float.IsFinite(endY) ||
            Mathf.Abs(endY - startY) <= Mathf.Epsilon)
        {
            return false;
        }

        for (int i = 0; i < ribbonPoints.Length; i++)
        {
            RibbonPoint point = ribbonPoints[i];

            if (!float.IsFinite(point.x1) ||
                !float.IsFinite(point.x2) ||
                !float.IsFinite(point.y))
            {
                return false;
            }
        }

        return true;
    }

    private bool EnsureRibbonRenderer()
    {
        if (ribbonObject)
        {
            UpdateRibbonMaterial();
            return ribbonMeshFilter &&
                   ribbonMeshRenderer &&
                   ribbonCollider &&
                   ribbonMesh &&
                   ribbonMaterial;
        }

        SpriteRenderer styleSource =
            GetComponentInChildren<SpriteRenderer>(true);
        Renderer orderSource = styleSource
            ? styleSource
            : GetComponentInChildren<MeshRenderer>(true);
        ribbonObject = new GameObject(
            "Generated Note Length Ribbon",
            typeof(MeshFilter),
            typeof(MeshRenderer),
            typeof(PolygonCollider2D));
        ribbonObject.layer = styleSource
            ? styleSource.gameObject.layer
            : gameObject.layer;
        ribbonObject.transform.SetParent(transform, false);

        ribbonMeshFilter = ribbonObject.GetComponent<MeshFilter>();
        ribbonMeshRenderer = ribbonObject.GetComponent<MeshRenderer>();
        ribbonCollider = ribbonObject.GetComponent<PolygonCollider2D>();
        ribbonCollider.isTrigger = true;
        ribbonMesh = new Mesh
        {
            name = $"{name} Note Length Ribbon"
        };
        ribbonMesh.MarkDynamic();
        ribbonMeshFilter.sharedMesh = ribbonMesh;

        Material sourceMaterial = ribbonMaterialOverride
            ? ribbonMaterialOverride
            : styleSource ? styleSource.sharedMaterial : null;
        Shader fallbackShader = Shader.Find("Sprites/Default");

        if (!sourceMaterial && !fallbackShader)
        {
            Debug.LogError(
                "NoteLength could not find a material for its ribbon body.",
                this);
            return false;
        }

        ribbonMaterial = sourceMaterial
            ? new Material(sourceMaterial)
            : new Material(fallbackShader);
        ribbonMaterial.name = $"{name} Note Length Ribbon (Runtime)";
        ribbonMeshRenderer.sharedMaterial = ribbonMaterial;

        if (orderSource)
        {
            ribbonMeshRenderer.sortingLayerID =
                orderSource.sortingLayerID;
            ribbonMeshRenderer.sortingOrder = orderSource.sortingOrder - 1;

            if (styleSource && ribbonMaterial.HasProperty("_Color"))
            {
                ribbonMaterial.color = styleSource.color;
            }
        }

        UpdateRibbonMaterial();
        return true;
    }

    private void UpdateRibbonMaterial()
    {
        if (ribbonMaterial)
        {
            ribbonMaterial.mainTexture = baseSprite
                ? baseSprite.texture
                : null;
        }
    }

    private void BuildRibbonMesh()
    {
        int segmentCount = ribbonPoints.Length - 1;
        bool extruded = ribbonThickness > Mathf.Epsilon;
        int quadCount = segmentCount * (extruded ? 4 : 1) +
            (extruded ? 2 : 0);
        Vector3[] vertices = new Vector3[quadCount * 4];
        Vector2[] uvs = new Vector2[quadCount * 4];
        Vector4[] faceUvs = new Vector4[quadCount * 4];
        Vector4[] boxCoordinates = new Vector4[quadCount * 4];
        Vector2[] boxTopUvs = new Vector2[quadCount * 4];
        int[] triangles = new int[quadCount * 6];
        float startY = ribbonPoints[0].y;
        float profileLength =
            ribbonPoints[ribbonPoints.Length - 1].y - startY;
        float lengthScale =
            currentLength * verticalDisplayScale / profileLength;
        Vector4 spriteUv = DataUtility.GetOuterUV(baseSprite);
        float fullLength = currentLength * verticalDisplayScale;
        float topZ = extruded ? -ribbonThickness * 0.5f : 0f;
        float bottomZ = ribbonThickness * 0.5f;
        int quadIndex = 0;

        void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD,
            float face, float slope = 0f, float width = 0f,
            bool reverse = false, float topEdgeU = 0f)
        {
            int vertexIndex = quadIndex * 4;
            int triangleIndex = quadIndex * 6;
            vertices[vertexIndex] = a;
            vertices[vertexIndex + 1] = b;
            vertices[vertexIndex + 2] = c;
            vertices[vertexIndex + 3] = d;
            uvs[vertexIndex] = uvA;
            uvs[vertexIndex + 1] = uvB;
            uvs[vertexIndex + 2] = uvC;
            uvs[vertexIndex + 3] = uvD;
            for (int corner = 0; corner < 4; corner++)
            {
                int index = vertexIndex + corner;
                Vector3 position = vertices[index];
                float height = extruded ? (bottomZ - position.z) / ribbonThickness : 1f;
                faceUvs[index] = new Vector4(face, height, slope, 0f);
                if (!extruded) continue;
                float y = position.y - fullLength * 0.5f;
                float z = (height - 0.5f) * ribbonThickness;
                boxCoordinates[index] = face < 0.5f
                    ? new Vector4((uvs[index].x - 0.5f) * width, y, width * 0.5f, fullLength * 0.5f)
                    : face < 1.5f
                        ? new Vector4((uvs[index].x - 0.5f) * width, z, width * 0.5f, ribbonThickness * 0.5f)
                        : new Vector4(y, z, fullLength * 0.5f, ribbonThickness * 0.5f);
                boxTopUvs[index] = new Vector2(face > 1.5f ? topEdgeU : uvs[index].x,
                    position.y / fullLength);
            }
            triangles[triangleIndex] = vertexIndex;
            triangles[triangleIndex + 1] = vertexIndex + (reverse ? 2 : 1);
            triangles[triangleIndex + 2] = vertexIndex + (reverse ? 1 : 2);
            triangles[triangleIndex + 3] = vertexIndex;
            triangles[triangleIndex + 4] = vertexIndex + (reverse ? 3 : 2);
            triangles[triangleIndex + 5] = vertexIndex + (reverse ? 2 : 3);
            quadIndex++;
        }

        if (extruded)
        {
            for (int i = 0; i < segmentCount; i++)
            {
                RibbonPoint start = ribbonPoints[i];
                RibbonPoint end = ribbonPoints[i + 1];
                float y0 = (start.y - startY) * lengthScale;
                float y1 = (end.y - startY) * lengthScale;
                for (int side = 0; side < 2; side++)
                {
                    float x0 = side == 0 ? start.x1 : start.x2;
                    float x1 = side == 0 ? end.x1 : end.x2;
                    AddQuad(
                        new Vector3(x0, y0, bottomZ),
                        new Vector3(x1, y1, bottomZ),
                        new Vector3(x1, y1, topZ),
                        new Vector3(x0, y0, topZ),
                        new Vector2(y0 / fullLength, 0f), new Vector2(y1 / fullLength, 0f),
                        new Vector2(y1 / fullLength, 1f), new Vector2(y0 / fullLength, 1f),
                        2f, Mathf.Approximately(y0, y1) ? 0f : (x1 - x0) / (y1 - y0),
                        reverse: side == 1, topEdgeU: side);
                }
            }

            RibbonPoint first = ribbonPoints[0];
            RibbonPoint last = ribbonPoints[ribbonPoints.Length - 1];
            float lastY = (last.y - startY) * lengthScale;
            AddQuad(
                new Vector3(first.x1, 0f, bottomZ),
                new Vector3(first.x2, 0f, bottomZ),
                new Vector3(first.x2, 0f, topZ),
                new Vector3(first.x1, 0f, topZ),
                Vector2.zero, Vector2.right, Vector2.one,
                Vector2.up, 1f, width: first.x2 - first.x1, reverse: true);
            AddQuad(
                new Vector3(last.x1, lastY, bottomZ),
                new Vector3(last.x2, lastY, bottomZ),
                new Vector3(last.x2, lastY, topZ),
                new Vector3(last.x1, lastY, topZ),
                Vector2.zero, Vector2.right, Vector2.one,
                Vector2.up, 1f, width: last.x2 - last.x1);
        }

        for (int i = 0; i < segmentCount; i++)
        {
            RibbonPoint start = ribbonPoints[i];
            RibbonPoint end = ribbonPoints[i + 1];
            float scaledStartY = (start.y - startY) * lengthScale;
            float scaledEndY = (end.y - startY) * lengthScale;
            // Custom box bodies stretch once; legacy sprite ribbons keep their segment tiling.
            float v0 = extruded ? (start.y - startY) / profileLength : ribbonMaterialOverride
                ? Mathf.Lerp(spriteUv.y, spriteUv.w, (start.y - startY) / profileLength)
                : spriteUv.y;
            float v1 = extruded ? (end.y - startY) / profileLength : ribbonMaterialOverride
                ? Mathf.Lerp(spriteUv.y, spriteUv.w, (end.y - startY) / profileLength)
                : spriteUv.w;
            float slope = Mathf.Approximately(scaledStartY, scaledEndY) ? 0f :
                ((end.x1 + end.x2) - (start.x1 + start.x2)) * 0.5f / (scaledEndY - scaledStartY);
            AddQuad(
                new Vector3(start.x1, scaledStartY, topZ),
                new Vector3(end.x1, scaledEndY, topZ),
                new Vector3(end.x2, scaledEndY, topZ),
                new Vector3(start.x2, scaledStartY, topZ),
                new Vector2(extruded ? 0f : spriteUv.x, v0),
                new Vector2(extruded ? 0f : spriteUv.x, v1),
                new Vector2(extruded ? 1f : spriteUv.z, v1),
                new Vector2(extruded ? 1f : spriteUv.z, v0), 0f, slope, start.x2 - start.x1);
            if (extruded)
                AddQuad(
                    new Vector3(start.x1, scaledStartY, bottomZ),
                    new Vector3(end.x1, scaledEndY, bottomZ),
                    new Vector3(end.x2, scaledEndY, bottomZ),
                    new Vector3(start.x2, scaledStartY, bottomZ),
                    new Vector2(0f, v0), new Vector2(0f, v1),
                    new Vector2(1f, v1), new Vector2(1f, v0),
                    0f, slope, start.x2 - start.x1, reverse: true);
        }

        ribbonMesh.Clear();
        ribbonMesh.vertices = vertices;
        ribbonMesh.uv = uvs;
        ribbonMesh.SetUVs(1, faceUvs);
        ribbonMesh.SetUVs(2, boxCoordinates);
        ribbonMesh.uv4 = boxTopUvs;
        ribbonMesh.triangles = triangles;
        ribbonMesh.RecalculateBounds();
        ribbonMesh.RecalculateNormals();
        BuildRibbonCollider(startY, lengthScale);
    }

    private void BuildRibbonCollider(float startY, float lengthScale)
    {
        Vector2[] outline = new Vector2[ribbonPoints.Length * 2];

        for (int i = 0; i < ribbonPoints.Length; i++)
        {
            RibbonPoint point = ribbonPoints[i];
            float scaledY = (point.y - startY) * lengthScale;
            outline[i] = new Vector2(point.x1, scaledY);
            outline[outline.Length - 1 - i] =
                new Vector2(point.x2, scaledY);
        }

        ribbonCollider.pathCount = 1;
        ribbonCollider.SetPath(0, outline);
        ribbonCollider.enabled = ribbonColliderEnabled &&
            currentLength > Mathf.Epsilon;
    }

    private void SetRibbonVisible(bool visible)
    {
        if (ribbonMeshRenderer)
        {
            ribbonMeshRenderer.enabled = visible;
        }

        if (ribbonCollider)
        {
            ribbonCollider.enabled = visible &&
                ribbonColliderEnabled &&
                currentLength > Mathf.Epsilon;
        }
    }

    private static RibbonPoint[] ClonePoints(RibbonPoint[] points)
    {
        return points == null
            ? Array.Empty<RibbonPoint>()
            : (RibbonPoint[])points.Clone();
    }
}
