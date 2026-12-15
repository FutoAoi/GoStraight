using System;
using UnityEngine;
using VContainer;
using UnityEngine.Events;

// Sources expose state without knowing what they operate.
public abstract class GimmickSignal : MonoBehaviour
{
    protected SoundManager Sound { get; private set; }

    [Inject]
    private void Construct(SoundManager sound) => Sound = sound;

    [SerializeField] private bool _isActive;
    [SerializeField] private UnityEvent<bool> _onStateChanged = new();
    public bool IsActive => _isActive;
    public UnityEvent<bool> OnStateChanged => _onStateChanged;
    public event Action<bool> StateChanged;

    protected virtual void Start() => Publish();

    public void SetState(bool active)
    {
        if (_isActive == active) return;
        _isActive = active;
        if (active) PlayActivationSound();
        Publish();
    }

    public void Activate() => SetState(true);
    public void Deactivate() => SetState(false);
    public void Toggle() => SetState(!_isActive);

    protected virtual void PlayActivationSound() => Sound?.PlaySwitchOn();

    private void Publish()
    {
        StateChanged?.Invoke(_isActive);
        _onStateChanged.Invoke(_isActive);
    }
}
