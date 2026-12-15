using UnityEngine;
using VContainer;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class BreakableDoor : GimmickAction
{
    private SoundManager _sound;

    [Inject]
    private void Construct(SoundManager sound) => _sound = sound;

    [SerializeField] private Material _dustMaterial;
    [SerializeField, Min(1)] private int _particleCount = 16;
    private bool _broken;

    public override void SetActivated(bool active)
    {
        if (!active || _broken) return;
        _broken = true;
        _sound?.PlayBoxBreak();
        var collider = GetComponent<Collider>();
        Bounds bounds = collider != null ? collider.bounds : new Bounds(transform.position, Vector3.one);
        SpawnDust(bounds);
        // Remove collision immediately; the independent effect finishes after the crate disappears.
        foreach (var item in GetComponentsInChildren<Collider>()) item.enabled = false;
        foreach (var obstacle in GetComponentsInChildren<NavMeshObstacle>()) obstacle.enabled = false;
        gameObject.SetActive(false);
    }

    private void SpawnDust(Bounds bounds)
    {
        if (_dustMaterial == null) return;
        var go = new GameObject("Crate Break Dust");
        SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        go.transform.position = bounds.center;
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = .2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(.04f, .12f);
        main.startColor = new Color(.55f, .36f, .18f, .7f);
        main.gravityModifier = .25f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(1, _particleCount);
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = bounds.size * .7f;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = _dustMaterial;
        particles.Play();
        particles.Emit(Mathf.Max(1, _particleCount));
        Destroy(go, 1.5f);
    }
}
