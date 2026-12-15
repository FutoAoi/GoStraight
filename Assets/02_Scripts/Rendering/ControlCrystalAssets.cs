using UnityEngine;

public sealed class ControlCrystalAssets : ScriptableObject
{
    public Mesh Mesh;
    public Material TitleMaterial;
    public Shader PreviewShader;

    public static readonly Color WarningTint = new(1f, .16f, .21f);
    public static readonly Color RestoredTint = new(.2f, .95f, 1f);
    public static readonly Color GoldTint = new(1f, .82f, .28f);
    public static ControlCrystalAssets Load() => Resources.Load<ControlCrystalAssets>("ControlCrystal");
}
