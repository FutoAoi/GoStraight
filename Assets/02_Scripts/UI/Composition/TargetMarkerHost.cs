using UnityEngine;
using VContainer;

[RequireComponent(typeof(TargetMarkerView))]
public sealed class TargetMarkerHost : MonoBehaviour
{
    private UnityUiSession _session;

    [Inject]
    private void Construct(UnityUiSession session) => _session = session;

    [SerializeField] private PlayerLockOn _source;
    [SerializeField] private Camera _camera;
    private TargetMarkerView _view;
    private void Awake() => _view = GetComponent<TargetMarkerView>();
    private void LateUpdate()
    {
        if (_source == null) _source = FindAnyObjectByType<PlayerLockOn>();
        if (_camera == null) _camera = Camera.main;
        bool active = _source != null && _source.isActiveAndEnabled &&
            _session?.IsPaused != true && _session?.IsGameOver != true;
        if (active) _view.RenderTargets(_camera, _source.Candidates, _source.LockedTarget);
        else _view.HideAll();
    }
    private void OnDisable()
    {
        if (_view != null) _view.HideAll();
    }
}
