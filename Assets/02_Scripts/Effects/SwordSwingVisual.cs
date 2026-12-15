using UnityEngine;

public sealed class SwordSwingVisual
{
    private const int MoteCount = 32;
    // Normalized contact and follow-through points for Attack01, Attack02 and Attack03.
    private static readonly Vector2[] SwingWindows =
    {
        new(0.328f, 0.525f),
        new(0.303f, 0.606f),
        new(0.179f, 0.590f)
    };
    private static readonly Color MoteColor = new(0.38f, 0.85f, 1f);

    private readonly MeshRenderer _blade;
    private readonly Bounds _bounds;
    private readonly ParticleSystem[] _bladeEffects;
    private readonly ParticleSystem _gather;
    private readonly ParticleSystem _scatter;
    private readonly ParticleSystem.Particle[] _motes = new ParticleSystem.Particle[MoteCount];
    private int _step;

    public SwordSwingVisual(MeshRenderer blade, Bounds bounds)
    {
        _blade = blade;
        _bounds = bounds;
        _bladeEffects = blade.GetComponentsInChildren<ParticleSystem>(true);
        var material = Resources.Load<Material>("SwordMotes");
        if (material != null)
        {
            _gather = CreateParticles("Sword gathering", material);
            _scatter = CreateParticles("Sword dispersal", material);
            var color = _scatter.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            });
        }
        HideImmediately();
    }

    public void UpdateSwing(int step, float progress)
    {
        if (_step != step)
        {
            EndSwing();
            _step = step;
        }

        Vector2 window = SwingWindows[step - 1];
        if (progress >= window.y)
        {
            DisperseBlade();
        }
        else if (progress >= window.x)
        {
            if (_blade.enabled) return;
            if (_gather != null) _gather.Clear();
            SetBladeVisible(true);
        }
        else if (progress >= window.x - 0.16f)
        {
            Gather(Mathf.InverseLerp(window.x - 0.16f, window.x, progress));
        }
    }

    public void EndSwing()
    {
        if (_gather != null) _gather.Clear();
        DisperseBlade();
        _step = 0;
    }

    public void HideImmediately()
    {
        SetBladeVisible(false);
        if (_gather != null) _gather.Clear();
        if (_scatter != null) _scatter.Clear();
        _step = 0;
    }

    private void Gather(float progress)
    {
        if (_gather == null) return;
        if (!_gather.isPlaying) _gather.Play(false);
        Transform sword = _blade.transform;
        float convergence = 1f - Mathf.SmoothStep(0f, 1f, progress);
        for (int i = 0; i < _motes.Length; i++)
        {
            float angle = i * 2.39996f + progress * 2f;
            Vector3 offset = RadialDirection(angle) * (_bounds.size.y * 0.36f * convergence);
            var tint = MoteColor;
            tint.a = Mathf.SmoothStep(0f, 1f, progress * 3f);
            _motes[i] = new ParticleSystem.Particle
            {
                position = sword.TransformPoint(BladePoint(i) + offset),
                startSize = 0.025f + i % 4 * 0.006f,
                startColor = tint,
                randomSeed = (uint)(i + 1),
                startLifetime = 1f,
                remainingLifetime = 1f
            };
        }
        _gather.SetParticles(_motes, _motes.Length);
    }

    private void DisperseBlade()
    {
        if (!_blade.enabled) return;
        SetBladeVisible(false);
        if (_scatter == null) return;
        if (!_scatter.isPlaying) _scatter.Play(false);

        Transform sword = _blade.transform;
        for (int i = 0; i < MoteCount; i++)
        {
            Vector3 direction = RadialDirection(i * 2.39996f) + Vector3.up * (i % 5 - 2) * 0.16f;
            _scatter.Emit(new ParticleSystem.EmitParams
            {
                position = sword.TransformPoint(BladePoint(i)),
                velocity = sword.TransformDirection(direction) * (0.7f + i % 6 * 0.20f),
                startSize = 0.022f + i % 4 * 0.007f,
                startColor = MoteColor,
                startLifetime = 0.20f + i % 6 * 0.045f
            }, 1);
        }
    }

    private Vector3 BladePoint(int index)
    {
        float along = (index + 0.5f) / MoteCount;
        return new Vector3(_bounds.center.x, Mathf.Lerp(_bounds.min.y, _bounds.max.y, along), _bounds.center.z);
    }

    private static Vector3 RadialDirection(float angle) => new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

    private void SetBladeVisible(bool visible)
    {
        _blade.enabled = visible;
        foreach (var effect in _bladeEffects)
        {
            if (visible) effect.Play(false);
            else effect.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private ParticleSystem CreateParticles(string objectName, Material material)
    {
        var effect = new GameObject(objectName);
        effect.layer = _blade.gameObject.layer;
        effect.transform.SetParent(_blade.transform, false);
        var particles = effect.AddComponent<ParticleSystem>();
        particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = MoteCount * 3;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.enabled = false;
        effect.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        particles.Play(false);
        return particles;
    }
}
