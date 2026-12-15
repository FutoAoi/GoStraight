using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class ControlCrystalPreview : IDisposable
{
    private static readonly int ViewProjection = Shader.PropertyToID("_PreviewViewProjection");
    private static readonly int Tint = Shader.PropertyToID("_CrystalTint");
    private static readonly int Pulse = Shader.PropertyToID("_CrystalPulse");
    private readonly Mesh _mesh;
    private readonly Material _material;
    private readonly RenderTexture _texture;
    private readonly CommandBuffer _commands = new() { name = "Control Crystal Preview" };
    private readonly Bounds _bounds;

    public ControlCrystalPreview(ControlCrystalAssets assets, RawImage image)
    {
        _mesh = assets.Mesh;
        _bounds = _mesh.bounds;
        _material = new Material(assets.PreviewShader);
        _texture = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
        image.texture = _texture;

        var projection = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-1, 1, -1, 1, .1f, 6f), true);
        _material.SetMatrix(ViewProjection, projection * Matrix4x4.Translate(new Vector3(0, 0, -3)));
    }

    public void Render(float elapsed, float recovery, float gold)
    {
        float warningPulse = .83f + .17f * Mathf.Sin(elapsed * 11f);
        Color restored = Color.Lerp(ControlCrystalAssets.WarningTint, ControlCrystalAssets.RestoredTint, recovery);
        _material.SetColor(Tint, Color.Lerp(restored, ControlCrystalAssets.GoldTint, gold));
        float shimmer = gold * (.13f + .07f * Mathf.Sin(elapsed * 4f));
        _material.SetFloat(Pulse, Mathf.Lerp(warningPulse, 1.12f, recovery) + shimmer);

        float scale = .93f / Mathf.Max(.001f, _bounds.extents.magnitude);
        var rotation = Quaternion.Euler(10f, elapsed * 32f + 18f, -12f);
        var model = Matrix4x4.TRS(Vector3.zero, rotation, Vector3.one * scale) *
            Matrix4x4.Translate(-_bounds.center);
        _commands.Clear();
        _commands.SetRenderTarget(_texture);
        _commands.ClearRenderTarget(true, true, Color.clear);
        _commands.DrawMesh(_mesh, model, _material, 0, 0);
        Graphics.ExecuteCommandBuffer(_commands);
    }

    public void Dispose()
    {
        _commands.Release();
        _texture.Release();
        Object.Destroy(_texture);
        Object.Destroy(_material);
    }
}
