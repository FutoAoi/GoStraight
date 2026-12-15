using UnityEngine;
using VContainer;
using VContainer.Unity;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public sealed class BoxResetButton : GimmickSignal, IDamageable
{
    private IObjectResolver _resolver;

    [Inject]
    private void Construct(IObjectResolver resolver) => _resolver = resolver;

    [SerializeField] private PushableBox _initialBox;
    [SerializeField] private PushableBox _boxPrefab;
    [Tooltip("Optional. Place this at the box's resting position on the floor.")]
    [SerializeField] private Transform _landingPoint;
    [SerializeField, Min(0.25f)] private float _dropHeight = 2.25f;
    [SerializeField, Min(0.1f)] private float _cooldown = 0.75f;
    [SerializeField] private Transform _buttonTop;

    private PushableBox _currentBox;
    private Transform _stage;
    private Vector3 _landingPosition;
    private Quaternion _landingRotation;
    private Vector3 _raisedButtonPosition;
    private BoxCollider _boxShape;
    private float _nextReset;
    private bool _hasLanding;

    private void Awake()
    {
        _currentBox = _initialBox;
        _stage = transform.parent;
        if (_buttonTop != null) _raisedButtonPosition = _buttonTop.localPosition;
        if (_boxPrefab != null) _boxShape = _boxPrefab.GetComponent<BoxCollider>();
        Transform landing = _landingPoint != null ? _landingPoint : _initialBox != null ? _initialBox.transform : null;
        if (landing == null) return;
        _hasLanding = true;
        _landingPosition = _stage != null ? _stage.InverseTransformPoint(landing.position) : landing.position;
        _landingRotation = _stage != null ? Quaternion.Inverse(_stage.rotation) * landing.rotation : landing.rotation;
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0 || !isActiveAndEnabled || !_hasLanding || _boxShape == null || Time.time < _nextReset)
            return;

        Vector3 landing = _stage != null ? _stage.TransformPoint(_landingPosition) : _landingPosition;
        Quaternion rotation = _stage != null ? _stage.rotation * _landingRotation : _landingRotation;
        if (!TryFindDropPosition(landing, rotation, out var spawn)) return;

        var replacement = _resolver != null
            ? _resolver.Instantiate(_boxPrefab, spawn, rotation, _stage)
            : Instantiate(_boxPrefab, spawn, rotation, _stage);
        // Remove contacts right away so a box on a pressure plate releases it on the next physics step.
        if (_currentBox != null)
        {
            _currentBox.gameObject.SetActive(false);
            Destroy(_currentBox.gameObject);
        }
        _currentBox = replacement;
        _nextReset = Time.time + _cooldown;
        _currentBox.GetComponent<Rigidbody>().WakeUp();
        if (_buttonTop != null) _buttonTop.localPosition = _raisedButtonPosition + Vector3.down * 0.06f;
        Activate();
    }

    private bool TryFindDropPosition(Vector3 landing, Quaternion rotation, out Vector3 spawn)
    {
        Vector3 scale = _boxPrefab.transform.localScale;
        if (_stage != null) scale = Vector3.Scale(scale, _stage.lossyScale);
        Vector3 halfSize = Vector3.Scale(_boxShape.size * 0.5f,
            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        Vector3 centerOffset = rotation * Vector3.Scale(_boxShape.center, scale);

        // Use a shorter drop under low ceilings. Keep the current box if every candidate is blocked.
        for (int i = 0; i < 5; i++)
        {
            spawn = landing + Vector3.up * Mathf.Lerp(_dropHeight, 0.25f, i / 4f);
            bool blocked = false;
            foreach (var hit in Physics.OverlapBox(spawn + centerOffset, halfSize, rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                if (_currentBox != null && hit.transform.IsChildOf(_currentBox.transform)) continue;
                blocked = true;
                break;
            }
            if (!blocked) return true;
        }

        spawn = default;
        return false;
    }

    private void Update()
    {
        if (IsActive && Time.time >= _nextReset) Deactivate();
        if (_buttonTop == null) return;
        _buttonTop.localPosition = Vector3.MoveTowards(_buttonTop.localPosition,
            _raisedButtonPosition, Time.deltaTime * 0.3f);
    }
}
