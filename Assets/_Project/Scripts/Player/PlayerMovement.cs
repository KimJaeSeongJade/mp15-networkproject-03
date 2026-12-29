using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _jumpInput;
    [SerializeField] private float _moveSpeed = 5.6f;
    [Tooltip("정지 상태에서 최대 이동 속도까지 걸리는 시간(초)")]
    [SerializeField] private float _accelerationTime = 0.3f;
    [SerializeField] private float _jumpSpeed = 8f;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _groundCheckDistance = 0.1f;

    // 옆벽을 바닥으로 보지 않도록 캡슐보다 조금 작은 구로 검사한다.
    private const float GroundCheckRadiusRatio = 0.9f;

    private Rigidbody _rigidbody;
    private CapsuleCollider _capsuleCollider;
    private Vector3 _moveDirection;
    private bool _isJumpRequested;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _capsuleCollider = GetComponent<CapsuleCollider>();
    }

    private void OnEnable()
    {
        BindInputEnable();
        BindInputActions();
    }

    private void OnDisable()
    {
        UnbindInputActions();
        _moveDirection = Vector3.zero;
        _isJumpRequested = false;
    }

    private void FixedUpdate()
    {
        MovePlayer();
        JumpPlayer();
    }

    // 액션은 모든 플레이어가 공유하는 에셋이다. 다른 캐릭터가 꺼질 때 내 입력까지 꺼지지 않도록 OnDisable에서 Disable하지 않는다.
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
        Vector2 input = context.ReadValue<Vector2>();
        _moveDirection = new Vector3(input.x, 0f, input.y);
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        _isJumpRequested = true;
    }

    private void MovePlayer()
    {
        // 공중에서는 땅을 떠날 때의 수평 속도를 관성으로 유지한다.
        if (!IsGrounded())
        {
            return;
        }

        Vector3 currentVelocity = _rigidbody.linearVelocity;
        Vector3 velocity = Vector3.zero;

        // 키를 누른 시간으로 점프 거리를 조절하도록 서서히 가속한다. 키를 떼면 바로 멈춘다.
        if (_moveDirection != Vector3.zero)
        {
            Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            float maxSpeedChange = _moveSpeed / _accelerationTime * Time.fixedDeltaTime;
            velocity = Vector3.MoveTowards(horizontalVelocity, _moveDirection * _moveSpeed, maxSpeedChange);
        }

        // 낙하와 점프 속도는 물리가 정한 값을 유지한다.
        velocity.y = currentVelocity.y;
        _rigidbody.linearVelocity = velocity;
    }

    private void JumpPlayer()
    {
        if (!_isJumpRequested)
        {
            return;
        }

        // 공중에서 누른 입력은 버린다. 남겨 두면 착지하는 순간 저절로 점프한다.
        _isJumpRequested = false;

        if (!IsGrounded())
        {
            return;
        }

        Vector3 velocity = _rigidbody.linearVelocity;
        velocity.y = _jumpSpeed;
        _rigidbody.linearVelocity = velocity;
    }

    private bool IsGrounded()
    {
        Bounds bounds = _capsuleCollider.bounds;
        float radius = bounds.extents.x * GroundCheckRadiusRatio;
        Vector3 checkPosition = new Vector3(bounds.center.x, bounds.min.y + radius - _groundCheckDistance, bounds.center.z);

        return Physics.CheckSphere(checkPosition, radius, _groundLayer, QueryTriggerInteraction.Ignore);
    }
}
