using System;
using UnityEngine;
using VContainer;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(SphereCollider))]
public sealed class CollectibleCrystal : MonoBehaviour
{
    private UnityUiSession _session;

    [Inject]
    private void Construct(UnityUiSession session) => _session = session;

    public static readonly Color Gold = new(1f, .85f, .25f);
    private Rigidbody _player;
    private Action _onCollected;
    private Transform _visual;
    private float _time;

    public void Initialize(Rigidbody player, Action onCollected)
    {
        _player = player;
        _onCollected = onCollected;
    }

    private void Awake()
    {
        GetComponent<SphereCollider>().isTrigger = true;
        var assets = ControlCrystalAssets.Load();
        if (assets == null || assets.Mesh == null || assets.TitleMaterial == null) return;

        _visual = new GameObject("Crystal Pivot").transform;
        _visual.SetParent(transform, false);
        float scale = .9f / Mathf.Max(.01f, assets.Mesh.bounds.size.y);
        _visual.localScale = Vector3.one * scale;

        var crystal = new GameObject("Yellow Gem", typeof(MeshFilter), typeof(MeshRenderer));
        crystal.transform.SetParent(_visual, false);
        crystal.transform.localPosition = -assets.Mesh.bounds.center;
        crystal.GetComponent<MeshFilter>().sharedMesh = assets.Mesh;
        var renderer = crystal.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = assets.TitleMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        var colors = new MaterialPropertyBlock();
        colors.SetTexture("_BaseMap", Texture2D.whiteTexture);
        colors.SetTexture("_EmissionMap", Texture2D.whiteTexture);
        colors.SetColor("_BaseColor", Gold);
        colors.SetColor("_EmissionColor", Gold * .75f);
        renderer.SetPropertyBlock(colors);
    }

    private void Update()
    {
        if (_visual == null) return;
        _time += Time.deltaTime;
        _visual.localPosition = Vector3.up * (.13f * Mathf.Sin(_time * 3f));
        _visual.localRotation = Quaternion.Euler(0f, _time * 65f, 12f);
    }

    private void OnTriggerEnter(Collider other) => TryCollect(other);
    private void OnTriggerStay(Collider other) => TryCollect(other);

    private void TryCollect(Collider other)
    {
        if (!isActiveAndEnabled || _onCollected == null || other.isTrigger ||
            other.attachedRigidbody != _player || _session?.IsGameOver == true) return;

        var notify = _onCollected;
        _onCollected = null;
        gameObject.SetActive(false);
        notify();
        Destroy(gameObject);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Gold;
        Gizmos.DrawWireSphere(transform.position, .55f);
    }
}
