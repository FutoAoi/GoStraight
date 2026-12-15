using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public class EnemyDeath : MonoBehaviour
{
    private static readonly int DeathState = Animator.StringToHash("Base Layer.Death");
    private const int ParticleCount = 240;

    [SerializeField, Tooltip("この敵の撃破を通知するスライドドア。複数指定できます。")]
    private SlidingDoor[] _doorsToOpen = System.Array.Empty<SlidingDoor>();

    private Health _health;

    private void Awake()
    {
        _health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        _health.Died += HandleDeath;
    }

    private void OnDisable()
    {
        _health.Died -= HandleDeath;
    }

    private void HandleDeath()
    {
        foreach (var target in GetComponentsInChildren<Targetable>(true))
            target.SetTargetable(false);

        foreach (var hitCollider in GetComponentsInChildren<Collider>(true))
            hitCollider.enabled = false;

        if (TryGetComponent<EnemyMovement>(out var movement)) movement.enabled = false;
        if (TryGetComponent<NavMeshAgent>(out var agent)) agent.enabled = false;

        foreach (var door in _doorsToOpen)
            if (door != null) door.RegisterEnemyDefeat(this);

        StartCoroutine(PlayDeath());
    }

    private IEnumerator PlayDeath()
    {
        var animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null &&
            animator.HasState(0, DeathState))
        {
            animator.CrossFadeInFixedTime(DeathState, 0.08f, 0, 0f);
            // Wait for the clip to finish, including any hit stop on the final blow.
            float deadline = Time.time + 3f;
            yield return null;
            while (animator != null && Time.time < deadline)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.fullPathHash == DeathState && state.normalizedTime >= 1f) break;
                yield return null;
            }
        }

        var renderers = GetComponentsInChildren<Renderer>();
        var material = Resources.Load<Material>("SwordMotes");
        if (material != null && renderers.Length > 0)
        {
            BurstIntoParticles(renderers, material);
            foreach (var renderer in renderers) renderer.enabled = false;
            yield return new WaitForSeconds(1.1f);
        }
        Destroy(gameObject);
    }

    private void BurstIntoParticles(Renderer[] renderers, Material material)
    {
        var surface = new List<SurfaceTriangle>();
        float totalArea = 0f;
        Bounds bounds = default;
        bool hasBounds = false;
        var baked = new Mesh();
        foreach (var renderer in renderers)
        {
            if (!renderer.enabled) continue;
            if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh != null)
            {
                skinned.BakeMesh(baked);
                AddSurface(baked, skinned.transform.localToWorldMatrix, surface, ref totalArea);
            }
            else if (renderer.TryGetComponent<MeshFilter>(out var filter) &&
                filter.sharedMesh != null && filter.sharedMesh.isReadable)
            {
                AddSurface(filter.sharedMesh, renderer.localToWorldMatrix, surface, ref totalArea);
            }

            if (hasBounds) bounds.Encapsulate(renderer.bounds);
            else bounds = renderer.bounds;
            hasBounds = true;
        }
        Destroy(baked);

        var effect = new GameObject("Enemy Dissolve");
        effect.transform.SetParent(transform, false);
        effect.layer = gameObject.layer;
        var particles = effect.AddComponent<ParticleSystem>();
        particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = ParticleCount;
        main.gravityModifier = -0.08f;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.enabled = false;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = new ParticleSystem.MinMaxGradient(new Gradient
        {
            colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0.55f, 0.45f), new GradientAlphaKey(0f, 1f) }
        });
        var shrink = particles.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
        effect.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        particles.Play(false);

        // Sample the fallen pose by surface area, including around the arms and edges.
        int triangle = 0;
        float scale = Mathf.Clamp(bounds.size.magnitude, 1f, 3f);
        Vector3 center = hasBounds ? bounds.center : transform.position;
        for (int i = 0; i < ParticleCount; i++)
        {
            Vector3 position;
            if (surface.Count > 0)
            {
                float sample = totalArea * (i + Random.value) / ParticleCount;
                while (triangle < surface.Count - 1 && sample > surface[triangle].CumulativeArea)
                    triangle++;
                position = surface[triangle].Sample();
            }
            else
            {
                position = center + Vector3.Scale(bounds.extents, Random.onUnitSphere);
            }

            Vector3 outward = position - center;
            outward.y = 0f;
            Vector3 drift = Vector3.Cross(Vector3.up, outward.normalized) * 0.22f;
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = position,
                velocity = outward.normalized * Random.Range(0.10f, 0.55f) + drift +
                    Vector3.up * Random.Range(0.16f, 0.75f),
                startLifetime = Random.Range(0.42f, 1.06f),
                startSize = scale * Random.Range(0.008f, 0.023f),
                startColor = Color.Lerp(new Color(0.20f, 0.66f, 0.61f), new Color(0.90f, 0.97f, 0.80f), Random.value)
            }, 1);
        }
    }

    private static void AddSurface(Mesh mesh, Matrix4x4 localToWorld, List<SurfaceTriangle> surface, ref float totalArea)
    {
        var vertices = mesh.vertices;
        var indices = mesh.triangles;
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector3 a = localToWorld.MultiplyPoint3x4(vertices[indices[i]]);
            Vector3 b = localToWorld.MultiplyPoint3x4(vertices[indices[i + 1]]);
            Vector3 c = localToWorld.MultiplyPoint3x4(vertices[indices[i + 2]]);
            float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            if (area <= 0.000001f) continue;
            totalArea += area;
            surface.Add(new SurfaceTriangle(a, b, c, totalArea));
        }
    }

    private readonly struct SurfaceTriangle
    {
        private readonly Vector3 _a, _b, _c;
        public readonly float CumulativeArea;

        public SurfaceTriangle(Vector3 a, Vector3 b, Vector3 c, float cumulativeArea)
        {
            _a = a;
            _b = b;
            _c = c;
            CumulativeArea = cumulativeArea;
        }

        public Vector3 Sample()
        {
            float across = Mathf.Sqrt(Random.value);
            return Vector3.Lerp(_a, Vector3.Lerp(_b, _c, Random.value), across);
        }
    }
}
