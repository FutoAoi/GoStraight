using System.Collections.Generic;
using UnityEngine;
using VContainer;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public sealed class SlidingDoor : GimmickAction
{
    private SoundManager _sound;

    [Inject]
    private void Construct(SoundManager sound) => _sound = sound;

    [SerializeField] private Vector3 _openOffset = new(0f, 3.2f, 0f);
    [SerializeField, Min(0.01f)] private float _speed = 3f;
    [SerializeField] private bool _startOpen;
    [SerializeField, Min(1), Tooltip("敵の撃破で扉を開くために必要な数。2以上にすると、その数の撃破まで扉は閉じたままになります。")]
    private int _requiredEnemyDefeats = 1;
    private readonly HashSet<EnemyDeath> _defeatedEnemies = new();
    private Vector3 _closedLocalPosition;
    private Rigidbody _body;
    private NavMeshObstacle _obstacle;
    public bool IsOpen { get; private set; }
    public bool IsFullyOpen => IsOpen && _body != null &&
        (_body.position - WorldTarget()).sqrMagnitude < 0.0001f;

    public void ConfigureOpening(Vector3 localOffset, float speed)
    {
        _openOffset = localOffset;
        _speed = Mathf.Max(0.01f, speed);
    }

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _body.isKinematic = true;
        _body.useGravity = false;
        _closedLocalPosition = transform.localPosition;
        _obstacle = GetComponent<NavMeshObstacle>();
        IsOpen = _startOpen && _requiredEnemyDefeats <= 1;
        if (IsOpen) _body.position = WorldTarget();
        if (_obstacle != null) _obstacle.enabled = !IsOpen;
    }

    public override void SetActivated(bool active)
    {
        if (active && _requiredEnemyDefeats > 1 && _defeatedEnemies.Count < _requiredEnemyDefeats) return;
        if (active && !IsOpen) _sound?.PlayDoorOpen();
        IsOpen = active;
        if (!active && _obstacle != null) _obstacle.enabled = true;
    }

    public void Open() => SetActivated(true);
    public void Close() => SetActivated(false);

    public void RegisterEnemyDefeat(EnemyDeath enemy)
    {
        if (enemy != null && _defeatedEnemies.Add(enemy)) Open();
    }

    private Vector3 WorldTarget()
    {
        Vector3 local = _closedLocalPosition + (IsOpen ? _openOffset : Vector3.zero);
        return transform.parent != null ? transform.parent.TransformPoint(local) : local;
    }

    private void FixedUpdate()
    {
        Vector3 target = WorldTarget();
        Vector3 next = Vector3.MoveTowards(_body.position, target, _speed * Time.fixedDeltaTime);
        _body.MovePosition(next);
        if (_obstacle != null && IsOpen && (next - target).sqrMagnitude < 0.0001f)
            _obstacle.enabled = false;
    }
}
