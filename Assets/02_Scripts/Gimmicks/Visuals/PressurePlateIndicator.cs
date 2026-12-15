using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(PressurePlate), typeof(BoxCollider))]
public sealed class PressurePlateIndicator : MonoBehaviour
{
    [SerializeField] private Material _material;
    [SerializeField, Min(0f)] private float _height = 0.09f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly Color IdleColor = new(0.48f, 0.19f, 0.035f);
    private static readonly Color PressedColor = new(0.18f, 2.2f, 2.6f);
    private PressurePlate _plate;
    private LineRenderer _outline;
    private MaterialPropertyBlock _properties;

    private void Awake()
    {
        _plate = GetComponent<PressurePlate>();
        if (_material == null) return;

        var frame = new GameObject("Pressure Plate Indicator");
        frame.layer = gameObject.layer;
        frame.transform.SetParent(transform, false);
        _outline = frame.AddComponent<LineRenderer>();
        _outline.sharedMaterial = _material;
        _outline.useWorldSpace = false;
        _outline.loop = true;
        _outline.numCornerVertices = 3;
        _outline.shadowCastingMode = ShadowCastingMode.Off;
        _outline.receiveShadows = false;

        var trigger = GetComponent<BoxCollider>();
        float x = trigger.size.x * 0.44f;
        float z = trigger.size.z * 0.44f;
        Vector3 center = new(trigger.center.x, _height, trigger.center.z);
        _outline.positionCount = 4;
        _outline.SetPositions(new[]
        {
            center + new Vector3(-x, 0f, -z),
            center + new Vector3(-x, 0f, z),
            center + new Vector3(x, 0f, z),
            center + new Vector3(x, 0f, -z)
        });
        _properties = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        _plate.StateChanged += ShowState;
        ShowState(_plate.IsActive);
        if (_outline != null) _outline.enabled = true;
    }

    private void OnDisable()
    {
        _plate.StateChanged -= ShowState;
        if (_outline != null) _outline.enabled = false;
    }

    private void ShowState(bool pressed)
    {
        if (_outline == null) return;
        _properties.SetColor(BaseColor, pressed ? PressedColor : IdleColor);
        _outline.SetPropertyBlock(_properties);
        _outline.widthMultiplier = pressed ? 0.064f : 0.034f;
    }
}
