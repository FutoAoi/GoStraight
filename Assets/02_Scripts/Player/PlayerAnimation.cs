using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimation : MonoBehaviour
{
    private Animator _animator;
    private Rigidbody _body;
    private PlayerLockOn _lockOn;
    private float _maxMovementSpeed = 5f;
    private float _damageUntil;
    private float _pushUntil = float.NegativeInfinity;
    private PlayerMovement _movement;
    private PlayerCombat _combat;
    private static readonly int PushStateId = Animator.StringToHash("Base Layer.Push");
    private static readonly int GroundStateId = Animator.StringToHash("Base Layer.HumanGround");
    private static readonly int FocusStateId = Animator.StringToHash("Base Layer.FocusMovement");

    public void ReportBoxPush() => _pushUntil = Time.time + Mathf.Max(.08f, Time.fixedDeltaTime * 3f);
    private static readonly int DamageStateId = Animator.StringToHash("Base Layer.Damage");
    public bool IsTakingDamage => Time.time < _damageUntil ||
        _animator.GetCurrentAnimatorStateInfo(0).IsTag("Damage") ||
        (_animator.IsInTransition(0) && _animator.GetNextAnimatorStateInfo(0).IsTag("Damage"));

    public void PlayDamage()
    {
        if (!_animator.HasState(0, DamageStateId)) return;
        CancelAttackRequest();
        CancelJumpRequest();
        _damageUntil = Time.time + 0.45f;
        _animator.CrossFadeInFixedTime(DamageStateId, 0.05f, 0, 0f);
    }
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int AttackId = Animator.StringToHash("Attack");
    private static readonly int JumpId = Animator.StringToHash("Jump");
    private static readonly int GroundedId = Animator.StringToHash("IsGrounded");
    private static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
    private static readonly int JumpPreparingId = Animator.StringToHash("IsJumpPreparing");
    private static readonly int JumpStateId = Animator.StringToHash("Jump");
    private static readonly int JumpPlaybackSpeedId = Animator.StringToHash("JumpPlaybackSpeed");


    public void SetJumpPreparing(bool preparing, float preparationSpeed = 1f)
    {
        _animator.SetBool(JumpPreparingId, preparing);
        // Animator全体ではなくJumpステートだけを加速する。
        _animator.SetFloat(JumpPlaybackSpeedId, preparing ? Mathf.Max(1f, preparationSpeed) : 1f);
    }

    public bool TryGetJumpProgress(out float progress)
    {
        var state = _animator.IsInTransition(0)
            ? _animator.GetNextAnimatorStateInfo(0)
            : _animator.GetCurrentAnimatorStateInfo(0);
        progress = state.normalizedTime;
        return state.shortNameHash == JumpStateId;
    }

    public void CancelJumpRequest() => _animator.ResetTrigger(JumpId);

    public void PlayJump() => _animator.SetTrigger(JumpId);

    public void SetAirState(bool grounded, float verticalSpeed)
    {
        _animator.SetBool(GroundedId, grounded);
        _animator.SetFloat(VerticalSpeedId, verticalSpeed);
    }
    private static readonly int NextAttackId = Animator.StringToHash("NextAttack");
    private static readonly int[] ComboStateIds =
    {
        Animator.StringToHash("Attack01"),
        Animator.StringToHash("Attack02"),
        Animator.StringToHash("Attack03")
    };
    private static readonly int MoveXId = Animator.StringToHash("MoveX");
    private static readonly int MoveZId = Animator.StringToHash("MoveZ");
    private static readonly int IsFocusingId = Animator.StringToHash("IsFocusing");

    public bool IsAttackPlaying =>
        _animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack") ||
        (_animator.IsInTransition(0) &&
         _animator.GetNextAnimatorStateInfo(0).IsTag("Attack"));

    public Vector3 RootDeltaPosition => _animator.deltaPosition;
    public bool IsReturningFromAttack =>
        _animator.IsInTransition(0) &&
        _animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack") &&
        !_animator.GetNextAnimatorStateInfo(0).IsTag("Attack");
    public Quaternion RootDeltaRotation => _animator.deltaRotation;
    public bool IsTransitioning => _animator.IsInTransition(0);

    public void CancelAttackRequest()
    {
        _animator.ResetTrigger(AttackId);
        _animator.ResetTrigger(NextAttackId);
    }

    public void QueueNextAttack()
    {
        _animator.SetTrigger(NextAttackId);
    }

    public bool TryGetComboProgress(out int step, out float progress)
    {
        step = 0;
        progress = 0f;
        // ブレンド中の入力は、遷移先の段に対する先行入力として扱う。
        AnimatorStateInfo state = _animator.IsInTransition(0)
            ? _animator.GetNextAnimatorStateInfo(0)
            : _animator.GetCurrentAnimatorStateInfo(0);
        for (int i = 0; i < ComboStateIds.Length; i++)
        {
            if (state.shortNameHash != ComboStateIds[i]) continue;
            step = i + 1;
            progress = state.normalizedTime;
            return true;
        }
        return false;
    }

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _body = GetComponent<Rigidbody>();
        _lockOn = GetComponent<PlayerLockOn>();
        _movement = GetComponent<PlayerMovement>();
        _combat = GetComponent<PlayerCombat>();
    }

    public void SetMaxMovementSpeed(float speed)
    {
        _maxMovementSpeed = Mathf.Max(speed, 0.01f);
    }

    private void LateUpdate()
    {
        UpdatePushAnimation();
        // ワールドの移動速度を、プレイヤーから見た前後・左右へ変換する。
        Vector3 velocity = _body.linearVelocity;
        velocity.y = 0f;
        Vector3 localVelocity = transform.InverseTransformDirection(velocity);
        Vector2 movement = Vector2.ClampMagnitude(
            new Vector2(localVelocity.x, localVelocity.z) / _maxMovementSpeed, 1f);

        _animator.SetFloat(SpeedId, velocity.magnitude);
        _animator.SetFloat(MoveXId, movement.x);
        _animator.SetFloat(MoveZId, movement.y);
        _animator.SetBool(IsFocusingId, _lockOn != null && _lockOn.IsFocusing);
    }

    private void UpdatePushAnimation()
    {
        if (!_animator.HasState(0, PushStateId)) return;
        var state = _animator.IsInTransition(0)
            ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0);
        bool pushing = Time.time < _pushUntil && _movement != null && _movement.enabled &&
            _movement.MoveInput.sqrMagnitude > .01f && !_movement.IsKnockedBack &&
            (_combat == null || (!_combat.BlocksMovement && !_combat.IsHitStopped)) &&
            _animator.GetBool(GroundedId) && !_animator.GetBool(JumpPreparingId) &&
            !IsAttackPlaying && !IsTakingDamage && !state.IsTag("Air") && !state.IsTag("Death");
        if (pushing && state.fullPathHash != PushStateId)
            _animator.CrossFadeInFixedTime(PushStateId, .12f, 0, 0f);
        else if (!pushing && state.fullPathHash == PushStateId)
            _animator.CrossFadeInFixedTime(_lockOn != null && _lockOn.IsFocusing ? FocusStateId : GroundStateId,
                .12f, 0, 0f);
    }

    public void PlayerAttack()
    {
        _animator.SetTrigger(AttackId);
    }

    /// <summary>
    /// アニメーションの初期化
    /// </summary>
    public void ResetAnimation()
    {
        _damageUntil = 0f;
        _pushUntil = float.NegativeInfinity;
        _animator.Rebind();
        _animator.SetFloat(SpeedId, 0f);
        _animator.SetFloat(MoveXId, 0f);
        _animator.SetFloat(MoveZId, 0f);
        _animator.SetBool(IsFocusingId, false);
        CancelAttackRequest();
        _animator.ResetTrigger(JumpId);
        SetJumpPreparing(false);
        SetAirState(true, 0f);
        _animator.Update(0f);
    }
}
