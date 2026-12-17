using REmind.Data;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChartNoteSelectable : MonoBehaviour
{
    [SerializeField] private Color selectedTint =
        new Color(1f, 0.72f, 0.12f, 1f);
    [SerializeField, Range(0f, 1f)] private float tintStrength = 0.7f;

    private SpriteRenderer[] spriteRenderers;
    private Color[] normalColors;
    private MeshRenderer[] meshRenderers;
    private readonly List<MeshSelection> meshSelections = new List<MeshSelection>();
    private static readonly int TopColor = Shader.PropertyToID("_TopColor");
    private static readonly int EdgeColor = Shader.PropertyToID("_EdgeColor");
    private GameObject[] linkedNoteObjects;

    // How much of a locked note's own colour stays.
    private const float LockedAlpha = 0.3f;
    private const float LockedBrightness = 0.35f;
    private readonly List<MeshSelection> lockedMeshes = new List<MeshSelection>();

    public bool IsSelected { get; private set; }
    /// <summary>Shown faded and left out of selection: a note outside the group being edited.</summary>
    public bool IsLocked { get; private set; }
    public NoteType NoteType { get; private set; }
    internal GameObject[] LinkedNoteObjects => linkedNoteObjects;

    private void Awake()
    {
        CacheRendererColors();
    }

    /// <summary>같은 채보 노트를 표현하는 중앙·손 필드 복제본을 연결합니다.</summary>
    internal void Configure(
        NoteType noteType,
        GameObject[] noteObjects)
    {
        NoteType = noteType;
        linkedNoteObjects = noteObjects;
    }

    /// <summary>원래 색상을 보존하면서 선택 강조 표시를 전환합니다.</summary>
    internal void SetSelected(bool selected)
    {
        if (spriteRenderers == null || normalColors == null)
        {
            CacheRendererColors();
        }
        if (IsSelected == selected || (selected && IsLocked)) return;

        IsSelected = selected;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            SpriteRenderer spriteRenderer = spriteRenderers[i];
            if (!spriteRenderer)
            {
                continue;
            }

            Color color = selected
                ? Color.Lerp(normalColors[i], selectedTint, tintStrength)
                : normalColors[i];
            color.a = normalColors[i].a;
            spriteRenderer.color = color;
        }
        SetMeshSelected(selected);
    }

    internal void SetLocked(bool locked)
    {
        if (IsLocked == locked) return;
        SetSelected(false);
        IsLocked = locked;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (!spriteRenderers[i]) continue;
            Color color = normalColors[i];
            if (locked) color.a *= LockedAlpha;
            spriteRenderers[i].color = color;
        }

        if (!locked)
        {
            foreach (MeshSelection mesh in lockedMeshes)
                if (mesh.Renderer)
                    mesh.Renderer.SetPropertyBlock(mesh.Original.isEmpty ? null : mesh.Original,
                        mesh.MaterialIndex);
            lockedMeshes.Clear();
            return;
        }

        foreach (MeshRenderer renderer in meshRenderers)
        {
            if (!renderer) continue;
            Material[] materials = renderer.sharedMaterials;
            for (int index = 0; index < materials.Length; index++)
            {
                Material material = materials[index];
                if (!material || !material.HasProperty(TopColor)) continue;
                var original = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original, index);
                var faded = new MaterialPropertyBlock();
                if (original.isEmpty) renderer.GetPropertyBlock(faded);
                else renderer.GetPropertyBlock(faded, index);
                Darken(faded, material, TopColor);
                if (material.HasProperty(EdgeColor)) Darken(faded, material, EdgeColor);
                renderer.SetPropertyBlock(faded, index);
                lockedMeshes.Add(new MeshSelection(renderer, index, original));
            }
        }
    }

    private static void Darken(MaterialPropertyBlock block, Material material, int property)
    {
        Color color = block.HasProperty(property) ? block.GetColor(property) : material.GetColor(property);
        block.SetColor(property, new Color(color.r * LockedBrightness,
            color.g * LockedBrightness, color.b * LockedBrightness, color.a * LockedAlpha));
    }

    private void SetMeshSelected(bool selected)
    {
        if (!selected)
        {
            foreach (MeshSelection selection in meshSelections)
                if (selection.Renderer)
                    selection.Renderer.SetPropertyBlock(selection.Original.isEmpty ? null : selection.Original,
                        selection.MaterialIndex);
            meshSelections.Clear();
            return;
        }

        foreach (MeshRenderer renderer in meshRenderers)
        {
            if (!renderer) continue;
            Material[] materials = renderer.sharedMaterials;
            for (int index = 0; index < materials.Length; index++)
            {
                Material material = materials[index];
                if (!material || !material.HasProperty(TopColor)) continue;
                var original = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original, index);
                var highlight = new MaterialPropertyBlock();
                // A material block takes precedence over the renderer block; retain the active overrides.
                if (original.isEmpty) renderer.GetPropertyBlock(highlight);
                else renderer.GetPropertyBlock(highlight, index);
                TintProperty(highlight, material, TopColor);
                // Air's top can be transparent, so its visible edge also carries the selection signal.
                if (material.HasProperty(EdgeColor)) TintProperty(highlight, material, EdgeColor);
                renderer.SetPropertyBlock(highlight, index);
                meshSelections.Add(new MeshSelection(renderer, index, original));
            }
        }
    }

    private void TintProperty(MaterialPropertyBlock block, Material material, int property)
    {
        Color original = block.HasProperty(property) ? block.GetColor(property) : material.GetColor(property);
        Color color = Color.Lerp(original, selectedTint, tintStrength);
        color.a = original.a;
        block.SetColor(property, color);
    }

    private void CacheRendererColors()
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
        normalColors = new Color[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            normalColors[i] = spriteRenderers[i].color;
        }
    }

    private sealed class MeshSelection
    {
        public readonly MeshRenderer Renderer;
        public readonly int MaterialIndex;
        public readonly MaterialPropertyBlock Original;

        public MeshSelection(MeshRenderer renderer, int materialIndex, MaterialPropertyBlock original)
        {
            Renderer = renderer;
            MaterialIndex = materialIndex;
            Original = original;
        }
    }
}
