using UnityEngine;
using UnityEngine.Rendering;
using VContainer;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public sealed class TitleCrystalDisplay : MonoBehaviour
{
    [SerializeField] private Shader _backdropShader;

    private readonly Transform[] _crystals = new Transform[3];
    private readonly MeshRenderer[] _crystalRenderers = new MeshRenderer[3];
    private MaterialPropertyBlock _colors;
    private Mesh _crystalMesh;
    private Material _crystalMaterial;
    private Camera _camera;
    private Transform _display;
    private Transform _backdrop;
    private Mesh _quad;
    private Material _backdropMaterial;
    private OpeningAnnouncement _announcement;
    private Light _keyLight, _rimLight;
    private OpeningAnnouncement.CrystalState _displayedState;

    [Inject]
    private void Construct(OpeningAnnouncement announcement) => _announcement = announcement;

    private void OnEnable()
    {
        _camera = GetComponent<Camera>();
        var assets = ControlCrystalAssets.Load();
        _crystalMesh = assets != null ? assets.Mesh : null;
        _crystalMaterial = assets != null ? assets.TitleMaterial : null;
        _display = new GameObject("Crystal Display").transform;
        _display.SetParent(transform, false);
        if (_backdropShader != null)
        {
            _quad = new Mesh { name = "Title Backdrop Quad" };
            _quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f),
                new Vector3(.5f, .5f), new Vector3(.5f, -.5f) };
            _quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            _quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _backdropMaterial = new Material(_backdropShader);
            _backdrop = CreateSurface("Backdrop", _quad, _backdropMaterial);
        }

        if (_crystalMesh != null && _crystalMaterial != null)
        {
            _colors ??= new MaterialPropertyBlock();
            CreateCrystal(0, "Control Crystal");
            CreateCrystal(1, "Outer Fragment");
            CreateCrystal(2, "Inner Fragment");
            _keyLight = AddLight("Crystal Key", new Vector3(32, 28, 0), 1.7f);
            _rimLight = AddLight("Crystal Rim", new Vector3(12, 205, 0), 1.1f);
            ApplyPalette(CurrentState);
        }
        Animate(0f);
    }

    private Transform CreateSurface(string label, Mesh mesh, Material material)
    {
        var surface = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
        surface.transform.SetParent(_display, false);
        surface.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = surface.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return surface.transform;
    }

    private void CreateCrystal(int index, string label)
    {
        var crystal = new GameObject(label).transform;
        crystal.SetParent(_display, false);
        Transform surface = CreateSurface("GemStone", _crystalMesh, _crystalMaterial);
        surface.SetParent(crystal, false);
        surface.localPosition = -_crystalMesh.bounds.center;
        _crystals[index] = crystal;
        _crystalRenderers[index] = surface.GetComponent<MeshRenderer>();
    }

    private OpeningAnnouncement.CrystalState CurrentState =>
        _announcement?.TitleCrystalState ?? OpeningAnnouncement.CrystalState.Warning;

    private void ApplyPalette(OpeningAnnouncement.CrystalState state)
    {
        _displayedState = state;
        bool gold = state == OpeningAnnouncement.CrystalState.Gold;
        bool restored = state == OpeningAnnouncement.CrystalState.Restored;
        Color core = gold ? ControlCrystalAssets.GoldTint :
            restored ? ControlCrystalAssets.RestoredTint : ControlCrystalAssets.WarningTint;
        Color rim = gold ? new Color(1f, .94f, .64f) :
            restored ? new Color(.73f, .38f, 1f) : new Color(1f, .39f, .22f);
        Color fragment = gold ? new Color(1f, .63f, .18f) :
            restored ? new Color(.2f, .65f, 1f) : new Color(.86f, .12f, .29f);
        _colors.Clear();
        if (gold)
        {
            _colors.SetTexture("_BaseMap", Texture2D.whiteTexture);
            _colors.SetTexture("_EmissionMap", Texture2D.whiteTexture);
        }
        SetCrystalColor(0, core, gold ? .72f : .44f);
        SetCrystalColor(1, rim, .34f);
        SetCrystalColor(2, fragment, .34f);
        _keyLight.color = Color.Lerp(core, Color.white, .52f);
        _rimLight.color = rim;
    }

    private void SetCrystalColor(int index, Color color, float emission)
    {
        _colors.SetColor("_BaseColor", color);
        _colors.SetColor("_EmissionColor", color * emission);
        _crystalRenderers[index].SetPropertyBlock(_colors);
    }

    private Light AddLight(string label, Vector3 angles, float intensity)
    {
        var light = new GameObject(label).AddComponent<Light>();
        light.transform.SetParent(_display, false);
        light.transform.localRotation = Quaternion.Euler(angles);
        light.type = LightType.Directional;
        light.intensity = intensity;
        return light;
    }

    private void LateUpdate() => Animate(Time.unscaledTime);

    private void Animate(float time)
    {
        if (_backdrop != null)
        {
            const float depth = 24f;
            Vector3 corner = _camera.ViewportToWorldPoint(new Vector3(1, 1, depth));
            Vector3 center = _camera.ViewportToWorldPoint(new Vector3(.5f, .5f, depth));
            Vector3 extents = transform.InverseTransformVector(corner - center);
            _backdrop.position = center;
            _backdrop.localScale = new Vector3(extents.x * 2.01f, extents.y * 2.01f, 1);
        }
        if (_crystals[0] == null) return;
        if (_displayedState != CurrentState) ApplyPalette(CurrentState);
        _rimLight.intensity = _displayedState == OpeningAnnouncement.CrystalState.Gold
            ? 1.35f + .25f * Mathf.Sin(time * 2.7f) : 1.1f;
        PoseCrystal(0, new Vector3(.73f, .51f, 10f), 6.9f, 13f, time);
        PoseCrystal(1, new Vector3(.89f, .35f, 11f), 2.7f, -22f, time);
        PoseCrystal(2, new Vector3(.59f, .30f, 11.7f), 1.9f, 26f, time);
    }

    private void PoseCrystal(int index, Vector3 viewport, float height, float tilt, float time)
    {
        var crystal = _crystals[index];
        viewport.y += Mathf.Sin(time * .8f + index * 1.7f) * .016f;
        crystal.position = _camera.ViewportToWorldPoint(viewport);
        crystal.localRotation = Quaternion.Euler(10f, 34f * index + time * (index == 0 ? 15f : -20f), tilt);
        float scale = height * Mathf.Min(1f, _camera.aspect / 1.65f) / Mathf.Max(.01f, _crystalMesh.bounds.size.y);
        crystal.localScale = new Vector3(scale * .8f, scale, scale * .8f);
    }

    private void OnDisable()
    {
        if (_display != null)
        {
            _display.gameObject.SetActive(false);
            Destroy(_display.gameObject);
        }
        if (_quad != null) Destroy(_quad);
        if (_backdropMaterial != null) Destroy(_backdropMaterial);
    }
}
