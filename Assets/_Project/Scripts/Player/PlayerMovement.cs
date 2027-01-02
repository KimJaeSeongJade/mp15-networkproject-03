using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _jumpInput;
    [SerializeField] private float _moveSpeed = 5.6f;
    [Header("정지 상태에서 최대 이동 속도까지 걸리는 시간(초)")]
    [SerializeField] private float _accelerationTime = 0.3f;
    [SerializeField] private float _jumpSpeed = 8f;
    [Header("플레이어에게만 적용하는 중력(m/s²). Rigidbody의 Use Gravity는 끈다")]
    [Min(0f)]
    [SerializeField] private float _gravity = 21f;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _groundCheckDistance = 0.1f;
    [Header("걷고 서 있을 수 있는 최대 경사각(도). 더 가파르면 미끄러지고 이동과 점프를 할 수 없다")]
    [Range(0f, 89f)]
    [SerializeField] private float _maxSlopeAngle = 45f;

    // 옆벽을 바닥으로 보지 않도록 캡슐보다 조금 작은 구로 검사한다.
    private const float GroundCheckRadiusRatio = 0.9f;

    // 닿은 지점의 실제 면을 다시 찾을 때 쓰는 거리(m)
    private const float SurfaceCheckInset = 0.01f;
    private const float SurfaceCheckHeight = 0.1f;

    // 바닥에서 멀어지는 속도(m/s)가 이 값 이하면 점프 상승이 끝난 것으로 본다.
    private const float JumpEndSpeed = 0.1f;

    // 넉백 중에 남는 이동 입력의 비율. 버티는 느낌만 주고 넉백을 지우지는 못하게 한다.
    private const float KnockbackInputRatio = 0.2f;

    private Rigidbody _rigidbody;
    private CapsuleCollider _capsuleCollider;
    private Transform _cameraTransform;
    private Vector2 _moveInput;
    private bool _isJumpRequested;
    private bool _isJumping;
    private bool _isMoveLocked;
    private bool _isBeingPulled;
    private float _knockbackEndTime;
    private float _knockbackDeceleration;
    private float _moveStopEndTime;

    // 사슬 계산에 쓰도록 짝에게도 알려 주는 상태다. 소유자만 쓰고 모두가 읽는다.
    private readonly NetworkVariable<bool> _isGrounded = new NetworkVariable<bool>(
        writePerm: NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<Vector3> _sharedVelocity = new NetworkVariable<Vector3>(
        writePerm: NetworkVariableWritePermission.Owner);

    // 땅에 서서 버틸 수 있는 상태인지. 점프로 올라가는 중이면 false다.
    public bool IsGrounded => _isGrounded.Value;

    // 땅에서는 입력으로 가려는 속도, 공중이나 넉백 중에는 실제 속도다.
    public Vector3 SharedVelocity => _sharedVelocity.Value;

    // 넉백으로 밀려나는 중인지. 내 캐릭터에서만 맞는 값이다.
    public bool IsKnockedBack => Time.time < _knockbackEndTime;

    // 공통 중력 대신 쓰는 이 캐릭터의 중력 가속도. 중력을 없애거나 계산할 때 이 값을 쓴다.
    public Vector3 Gravity => Vector3.down * _gravity;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _capsuleCollider = GetComponent<CapsuleCollider>();
        _cameraTransform = Camera.main.transform;
    }

    // 같은 Prefab이 모든 창에 생기므로, 내 캐릭터에만 입력을 연결한다.
    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            return;
        }

        BindInputEnable();
        BindInputActions();
    }

    public override void OnNetworkDespawn()
    {
        UnbindInputActions();
        _moveInput = Vector2.zero;
        _isJumpRequested = false;
        _isJumping = false;
        _knockbackEndTime = 0f;
        _moveStopEndTime = 0f;
    }

    private void FixedUpdate()
    {
        // 남의 캐릭터는 NetworkTransform이 받은 위치로 움직인다.
        if (!IsOwner)
        {
            return;
        }

        bool isGrounded = TryGetGroundNormal(out Vector3 groundNormal);
        UpdateJumpState(isGrounded, groundNormal);

        // 점프 직후에는 바닥 검사 여유 거리 때문에 아직 땅으로 나온다. 이때 이동 처리를 하면 점프 속도가 지워진다.
        bool canControl = isGrounded && !_isJumping && !_isBeingPulled;

        // 공중에서는 땅을 떠날 때의 수평 속도를 관성으로 유지한다.
        if (canControl)
        {
            MovePlayer(groundNormal);
            CancelSlopeGravity(groundNormal);
        }

        JumpPlayer(canControl && !IsKnockedBack);
        _rigidbody.AddForce(Gravity, ForceMode.Acceleration);
        ShareMoveState(canControl && !_isJumping);
    }

    // 짝을 끌어올리는 동안처럼 제자리에 서 있어야 할 때 이동과 점프를 막는다.
    public void SetMoveLocked(bool isLocked)
    {
        _isMoveLocked = isLocked;
    }

    // 발차기처럼 정해진 시간만 이동과 점프를 막는다. SetMoveLocked는 끌어올리기가 매 프레임 덮어쓰므로 함께 쓰지 않는다.
    public void StopMove(float seconds)
    {
        _moveStopEndTime = Time.time + seconds;
    }

    // 짝에게 끌어올려지는 동안에는 발끝이 모서리에 스쳐도 공중으로 본다. 땅으로 보면 다 올라서기 전에 끝나 미끄러진다.
    public void SetBeingPulled(bool isBeingPulled)
    {
        _isBeingPulled = isBeingPulled;
    }

    // 하던 움직임에 더하지 않고 바꾼다. 달리던 방향과 상관없이 같은 세기면 같은 만큼 밀린다.
    public void StartKnockback(Vector3 velocity, float seconds)
    {
        _rigidbody.linearVelocity = velocity;
        _knockbackDeceleration = velocity.magnitude / seconds;
        _knockbackEndTime = Time.time + seconds;

        // 위로 뜨는 속도가 땅 이동 처리에 지워지지 않게 점프로 본다. 뜨지 않는 넉백이면 UpdateJumpState가 바로 끝낸다.
        _isJumping = true;
    }

    // 액션은 모든 플레이어가 공유하는 에셋이다. 다른 캐릭터가 사라질 때 내 입력까지 꺼지지 않도록 OnNetworkDespawn에서 Disable하지 않는다.
    private void BindInputEnable()
    {
        _moveAction.action.Enable();
        _jumpInput.action.Enable();
    }

    private void BindInputActions()
    {
        _moveAction.action.performed += OnMove;
        _moveAction.action.canceled += OnMove;
        _jumpInput.action.performed += OnJump;
    }

    private void UnbindInputActions()
    {
        _moveAction.action.performed -= OnMove;
        _moveAction.action.canceled -= OnMove;
        _jumpInput.action.performed -= OnJump;
    }

    private void OnMove(InputAction.CallbackContext context)
    {
        _moveInput = context.ReadValue<Vector2>();
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        _isJumpRequested = true;
    }

    private void MovePlayer(Vector3 groundNormal)
    {
        Vector3 moveDirection = GetMoveDirection();

        if (moveDirection != Vector3.zero)
        {
            RotatePlayer(moveDirection);
        }

        Vector3 currentVelocity = _rigidbody.linearVelocity;
        Vector3 slopeVelocity = IsKnockedBack
            ? GetKnockbackVelocity(currentVelocity, moveDirection, groundNormal)
            : GetSlopeVelocity(currentVelocity, moveDirection, groundNormal);
        Vector3 landingVelocity = GetLandingVelocity(currentVelocity, groundNormal);
        _rigidbody.linearVelocity = slopeVelocity + landingVelocity;
    }

    // 키를 누른 시간으로 점프 거리를 조절하도록 서서히 가속한다. 키를 떼면 바로 멈춘다.
    private Vector3 GetSlopeVelocity(Vector3 currentVelocity, Vector3 moveDirection, Vector3 groundNormal)
    {
        if (moveDirection == Vector3.zero)
        {
            return Vector3.zero;
        }

        Vector3 currentSlopeVelocity = Vector3.ProjectOnPlane(currentVelocity, groundNormal);
        Vector3 slopeDirection = Vector3.ProjectOnPlane(moveDirection, groundNormal).normalized;
        float targetSpeed = moveDirection.magnitude * _moveSpeed;
        float maxSpeedChange = _moveSpeed / _accelerationTime * Time.fixedDeltaTime;

        return Vector3.MoveTowards(currentSlopeVelocity,
            slopeDirection * targetSpeed,
            maxSpeedChange);
    }

    // 넉백이 끝날 때 멈추도록 서서히 줄인다. 키를 누르고 있으면 약해진 입력 속도까지만 따라간다.
    private Vector3 GetKnockbackVelocity(Vector3 currentVelocity, Vector3 moveDirection, Vector3 groundNormal)
    {
        Vector3 currentSlopeVelocity = Vector3.ProjectOnPlane(currentVelocity, groundNormal);
        Vector3 inputVelocity = Vector3.ProjectOnPlane(moveDirection, groundNormal) * _moveSpeed;

        return Vector3.MoveTowards(currentSlopeVelocity,
            inputVelocity * KnockbackInputRatio,
            _knockbackDeceleration * Time.fixedDeltaTime);
    }

    // 바닥으로 내려가는 속도만 남긴다. 바닥에서 멀어지는 속도가 남으면 경사 끝에서 튀어 오른다.
    private Vector3 GetLandingVelocity(Vector3 currentVelocity, Vector3 groundNormal)
    {
        float normalSpeed = Vector3.Dot(currentVelocity, groundNormal);
        return groundNormal * Mathf.Min(normalSpeed, 0f);
    }

    // 마찰이 0이라 경사에서 미끄러진다. 중력 중 경사를 따라 내려가는 힘만 없애고 바닥을 누르는 힘은 남긴다.
    private void CancelSlopeGravity(Vector3 groundNormal)
    {
        Vector3 slopeGravity = Vector3.ProjectOnPlane(Gravity, groundNormal);
        _rigidbody.AddForce(-slopeGravity, ForceMode.Acceleration);
    }

    // 입력 콜백은 키가 바뀔 때만 온다. 키를 누른 채 시점을 돌려도 따라가도록 물리 프레임마다 계산한다.
    private Vector3 GetMoveDirection()
    {
        if (IsMoveBlocked())
        {
            return Vector3.zero;
        }

        Quaternion cameraYaw = Quaternion.Euler(0f, _cameraTransform.eulerAngles.y, 0f);
        return cameraYaw * new Vector3(_moveInput.x, 0f, _moveInput.y);
    }

    private bool IsMoveBlocked()
    {
        return _isMoveLocked || Time.time < _moveStopEndTime;
    }

    // 공중에서는 회전하지 않는다. 서서히 돌리면 도는 중에 점프했을 때 뒤를 본 채 날아가므로 바로 돌린다.
    private void RotatePlayer(Vector3 moveDirection)
    {
        _rigidbody.MoveRotation(Quaternion.LookRotation(moveDirection));
    }

    // 상승 중에 발판 모서리를 스쳐도 점프가 끊기지 않도록, 바닥에서 멀어지지 않을 때만 점프를 끝낸다.
    private void UpdateJumpState(bool isGrounded, Vector3 groundNormal)
    {
        if (!_isJumping || !isGrounded)
        {
            return;
        }

        _isJumping = Vector3.Dot(_rigidbody.linearVelocity, groundNormal) > JumpEndSpeed;
    }

    private void JumpPlayer(bool canJump)
    {
        if (!_isJumpRequested)
        {
            return;
        }

        // 공중에서 누른 입력은 버린다. 남겨 두면 착지하는 순간 저절로 점프한다.
        _isJumpRequested = false;

        if (!canJump || IsMoveBlocked())
        {
            return;
        }

        Vector3 velocity = _rigidbody.linearVelocity;
        velocity.y = _jumpSpeed;
        _rigidbody.linearVelocity = velocity;
        _isJumping = true;
    }

    // 땅에서 실제 속도를 알리면 사슬에 막혀 느려진 값이 다시 평균에 들어가 점점 멈춘다. 그래서 가려는 속도를 알린다.
    // 넉백은 입력과 상관없이 밀리므로 실제 속도를 알려야 짝이 함께 끌려온다.
    private void ShareMoveState(bool isGrounded)
    {
        _isGrounded.Value = isGrounded;
        bool isMovingByInput = isGrounded && !IsKnockedBack;
        _sharedVelocity.Value = isMovingByInput ? GetMoveDirection() * _moveSpeed : _rigidbody.linearVelocity;
    }

    // 설 수 있는 바닥이면 true와 바닥의 기울기(법선)를 돌려준다.
    private bool TryGetGroundNormal(out Vector3 groundNormal)
    {
        groundNormal = Vector3.up;

        if (!TryGetGroundHit(out RaycastHit groundHit))
        {
            return false;
        }

        groundNormal = GetSurfaceNormal(groundHit);
        return Vector3.Angle(groundNormal, Vector3.up) <= _maxSlopeAngle;
    }

    private bool TryGetGroundHit(out RaycastHit groundHit)
    {
        Bounds bounds = _capsuleCollider.bounds;
        float radius = bounds.extents.x * GroundCheckRadiusRatio;
        float distance = bounds.extents.y - radius + _groundCheckDistance;

        return Physics.SphereCast(bounds.center,
            radius,
            Vector3.down,
            out groundHit,
            distance,
            _groundLayer,
            QueryTriggerInteraction.Ignore);
    }

    // 발판 모서리에서는 SphereCast 법선이 실제 면보다 기울어져 나온다. 닿은 지점의 조금 바깥쪽 면을 다시 검사한다.
    private Vector3 GetSurfaceNormal(RaycastHit groundHit)
    {
        Vector3 centerToHit = groundHit.point - _capsuleCollider.bounds.center;
        Vector3 outward = Vector3.ProjectOnPlane(centerToHit, Vector3.up).normalized;
        Vector3 origin = groundHit.point + outward * SurfaceCheckInset + Vector3.up * SurfaceCheckHeight;
        Ray surfaceRay = new Ray(origin, Vector3.down);

        if (groundHit.collider.Raycast(surfaceRay, out RaycastHit surfaceHit, SurfaceCheckHeight * 2f))
        {
            return surfaceHit.normal;
        }

        return groundHit.normal;
    }
}
