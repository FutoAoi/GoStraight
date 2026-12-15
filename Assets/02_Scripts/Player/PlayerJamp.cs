using System.Collections.Generic;
using UnityEngine;
using VContainer;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerJamp : MonoBehaviour
{
    private SoundManager _sound;

    [Inject]
    private void Construct(SoundManager sound) => _sound = sound;

    [Header("ジャンプ設定")]
    [SerializeField, Min(0f)] private float _jumpSpeed = 7f;
    [SerializeField] private LayerMask _groundLayers = ~0;
    [SerializeField, Range(0f, 89f)] private float _maxGroundAngle = 50f;
    [Tooltip("接触が一瞬途切れた際に、落下アニメーションへ切り替えるまでの猶予。")]
    [SerializeField, Min(0f)] private float _animationGroundGraceTime = 0.08f;
    [Tooltip("床の継ぎ目で接触が途切れたとき、足元から床を探す距離。アニメーションにのみ使用。")]
    [SerializeField, Min(0f)] private float _animationGroundProbeDistance = 0.10f;
    [Tooltip("Jumpクリップで足が地面を離れる位置。0.25は再生全体の25%。")]
    [SerializeField, Range(0f, 0.9f)] private float _takeoffNormalizedTime = 0.25f;
    [Tooltip("踏み込み部分だけのアニメーション再生倍率。離陸後は1倍に戻す。")]
    [SerializeField, Min(1f)] private float _preparationAnimationSpeed = 3f;
    public bool IsPreparingJump { get; private set; }
    private float _prepareStartedTime;

    private readonly HashSet<Collider> _groundContacts = new HashSet<Collider>();
    private readonly RaycastHit[] _groundProbeHits = new RaycastHit[8];
    private Rigidbody _body;
    private CapsuleCollider _capsule;
    private bool _jumpRequested;
    private PlayerAnimation _animation;
    private PlayerCombat _combat;
    private PlayerMovement _movement;
    private float _lastAnimationSupportTime;
    private bool _jumping;

    public bool IsGrounded => _groundContacts.Count > 0 && _body.linearVelocity.y <= 0.1f;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _capsule = GetComponent<CapsuleCollider>();
        _animation = GetComponent<PlayerAnimation>();
        _combat = GetComponent<PlayerCombat>();
        _movement = GetComponent<PlayerMovement>();
    }

    private void OnEnable()
    {
        // Allow physics to report floor contact before changing the visible air state.
        // This does not grant a jump: IsGrounded still requires an actual contact.
        _lastAnimationSupportTime = Time.time;
    }

    // PlayerInput の Send Messages から、Jump アクションで呼ばれる。
    public void OnJump(InputValue value)
    {
        if (_animation != null && _animation.IsTakingDamage) return;
        if (_movement != null && _movement.IsKnockedBack) return;
        if (isActiveAndEnabled && value.isPressed && Time.timeScale > 0f)
            _jumpRequested = true;
    }

    private void FixedUpdate()
    {
        if (_combat != null && _combat.IsHitStopped) return;
        if (IsGrounded)
        {
            _lastAnimationSupportTime = Time.time;
            _jumping = false;
        }
        if (!IsGrounded && _combat != null && _combat.IsAttacking)
            _combat.ResetCombat();

        if (_jumpRequested && !IsPreparingJump && IsGrounded && (_combat == null || !_combat.BlocksMovement))
        {
            IsPreparingJump = true;
            _prepareStartedTime = Time.time;
            _animation.SetJumpPreparing(true, _preparationAnimationSpeed);
            _animation.PlayJump();
        }
        _jumpRequested = false;

        if (IsPreparingJump)
        {
            bool hasJumpState = _animation.TryGetJumpProgress(out float progress);
            if (!IsGrounded || (!hasJumpState && Time.time - _prepareStartedTime > 1f))
            {
                // 踏み外した場合やAnimatorの設定不備では、ジャンプ予約を破棄する。
                IsPreparingJump = false;
                _animation.CancelJumpRequest();
                _animation.SetJumpPreparing(false);
            }
            else if (hasJumpState && progress >= _takeoffNormalizedTime)
            {
                // 踏み込みを地上で再生してから、実際の上向き速度を与える。
                Vector3 velocity = _body.linearVelocity;
                velocity.y = _jumpSpeed;
                _body.linearVelocity = velocity;
                _sound?.PlayJump();
                _groundContacts.Clear();
                _jumping = true;
                IsPreparingJump = false;
                _animation.SetJumpPreparing(false);
            }
        }
        // 接触が切れても近くに床があれば、接地中のアニメーションを維持する。
        // ジャンプや攻撃に使う IsGrounded は物理接触だけで判定する。
        float verticalSpeed = _body.linearVelocity.y;
        bool animationGrounded = IsGrounded ||
            (!_jumping && Time.time - _lastAnimationSupportTime <= _animationGroundGraceTime);
        if (animationGrounded && !IsGrounded && Mathf.Abs(verticalSpeed) <= 0.8f && HasFloorNearFeet())
            _lastAnimationSupportTime = Time.time;
        _animation.SetAirState(animationGrounded, verticalSpeed);
    }

    private bool HasFloorNearFeet()
    {
        if (_capsule == null || !_capsule.enabled || _animationGroundProbeDistance <= 0f) return false;

        const float probeStartHeight = 0.18f;
        Bounds bounds = _capsule.bounds;
        Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + probeStartHeight, bounds.center.z);
        Vector3 across = Vector3.right * (bounds.extents.x * 0.55f);
        Vector3 along = Vector3.forward * (bounds.extents.z * 0.55f);
        float reach = probeStartHeight + _animationGroundProbeDistance;
        float minNormalY = Mathf.Cos(_maxGroundAngle * Mathf.Deg2Rad);

        return ProbeFloor(origin, reach, minNormalY) ||
            ProbeFloor(origin + across, reach, minNormalY) ||
            ProbeFloor(origin - across, reach, minNormalY) ||
            ProbeFloor(origin + along, reach, minNormalY) ||
            ProbeFloor(origin - along, reach, minNormalY);
    }

    private bool ProbeFloor(Vector3 origin, float reach, float minNormalY)
    {
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, _groundProbeHits, reach,
            _groundLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = _groundProbeHits[i];
            if (hit.collider.attachedRigidbody != _body && !hit.transform.IsChildOf(transform) &&
                hit.normal.y >= minNormalY) return true;
        }
        return false;
    }

    public void ResetJump()
    {
        IsPreparingJump = false;
        _animation.CancelJumpRequest();
        _animation.SetJumpPreparing(false);
        _jumpRequested = false;
        _groundContacts.Clear();
        _jumping = false;
        _lastAnimationSupportTime = Time.time;
    }

    private void OnCollisionEnter(Collision collision)
    {
        UpdateGroundContact(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        UpdateGroundContact(collision);
    }

    private void OnCollisionExit(Collision collision)
    {
        _groundContacts.Remove(collision.collider);
    }

    private void UpdateGroundContact(Collision collision)
    {
        _groundContacts.Remove(collision.collider);
        // Unity sends collision callbacks to disabled behaviours as well.
        // Keep floor contacts while doorway transitions temporarily suspend jumping.
        if (_body == null || _body.linearVelocity.y > 0.1f) return;
        if ((_groundLayers.value & (1 << collision.gameObject.layer)) == 0) return;

        float minGroundNormalY = Mathf.Cos(_maxGroundAngle * Mathf.Deg2Rad);
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < minGroundNormalY) continue;
            _groundContacts.Add(collision.collider);
            return;
        }
    }

    private void OnDisable()
    {
        ResetJump();
    }
}
