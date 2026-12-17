using UnityEngine;

/// <summary>Recolours a note view without touching its shared materials.</summary>
public static class NoteTint
{
    private static readonly int[] ColorProperties =
    {
        Shader.PropertyToID("_Color"),
        Shader.PropertyToID("_BaseColor"),
        Shader.PropertyToID("_TopColor"),
        Shader.PropertyToID("_SideTopColor"),
        Shader.PropertyToID("_SideBottomColor"),
        Shader.PropertyToID("_EdgeColor")
    };

    /// <summary>The tint's hue at the original colour's brightness and alpha.</summary>
    public static Color Recolor(Color original, Color tint)
    {
        float brightness = original.maxColorComponent;
        return new Color(tint.r * brightness, tint.g * brightness,
            tint.b * brightness, original.a);
    }

    /// <summary>Recolours every sprite, mesh and long note ribbon under the root.</summary>
    public static void Apply(GameObject root, Color tint)
    {
        foreach (NoteLength length in root.GetComponentsInChildren<NoteLength>(true))
            length.SetRibbonTint(tint);
        foreach (SpriteRenderer sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
            sprite.color = Recolor(sprite.color, tint);
        var block = new MaterialPropertyBlock();
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            // A ribbon owns its material and is recoloured through NoteLength above.
            NoteLength owner = renderer.GetComponentInParent<NoteLength>();
            Material material = renderer.sharedMaterial;
            if (!material || (owner && owner.RibbonRenderer == renderer)) continue;
            renderer.GetPropertyBlock(block);
            foreach (int property in ColorProperties)
                if (material.HasProperty(property))
                    block.SetColor(property, Recolor(block.HasProperty(property)
                        ? block.GetColor(property) : material.GetColor(property), tint));
            renderer.SetPropertyBlock(block);
        }
    }
}
