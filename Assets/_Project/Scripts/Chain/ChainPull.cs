using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 사슬에 매달린 짝을 끌어올리는 조작이다. 거리 제한은 ChainConstraint가 맡고, 여기서는 길이를 줄이거나 되돌린다.
// 남의 캐릭터는 움직일 수 없으므로 위에서는 당긴다고 알리기만 하고, 매달린 쪽이 자기 캐릭터를 올린다.
// 이동 처리(0)가 정한 속도를 고치고, 그 결과를 사슬(10)이 제한하도록 그 사이에 실행한다.
[DefaultExecutionOrder(5)]
public class ChainPull : NetworkBehaviour
{
    [SerializeField] private InputActionReference _pullInput;
    [Header("끌어올릴 수 있을 때 내 화면에만 켜는 안내 UI")]
    [SerializeField] private GameObject _pullPrompt;
    [Header("끌어올리는 속도(m/s)")]
    [Min(0.1f)]
    [SerializeField] private float _pullSpeed = 2f;
    [Header("올라오는 길을 막는 레이어")]
    [SerializeField] private LayerMask _obstacleLayer;
    [Header("땅 모서리를 넘어 끌어올릴 수 있는 짝과의 최대 수평 거리(m). 크면 땅끝에서 더 멀리 서도 된다")]
    [Min(0f)]
    [SerializeField] private float _ledgeDistance = 1.5f;

    // 벽에 붙어 매달려도 그 벽을 장애물로 보지 않도록 몸통보다 조금 작게 검사한다.
    private const float PathCheckRadiusRatio = 0.9f;

    // 모서리에 발이 걸리지 않게 짝보다 더 올리는 높이(m)
    private const float LedgeClearance = 0.15f;

    // 짝 옆 땅에 도착했는지 볼 때 허용하는 높이 차이(m)
    private const float LandingTolerance = 0.3f;

    // 짝이 늦게 따라올 때 사슬 길이가 실제 거리보다 앞서 줄어들 수 있는 한도(m)
    private const float MaxLengthLead = 1f;

    // 짝 주위에서 땅끝을 찾는 방향의 수
    private const int SideCheckCount = 8;

    private Rigidbody _rigidbody;
    private CapsuleCollider _capsuleCollider;
    private PlayerMovement _movement;
    private ChainConstraint _chain;

    private Transform _partner;
    private PlayerMovement _partnerMovement;
    private ChainPull _partnerPull;
    private CapsuleCollider _partnerCollider;

    private Vector3 _landingDirection;
    private bool _isIgnoringPartner;

    private readonly NetworkVariable<bool> _isPulling = new NetworkVariable<bool>(
        writePerm: NetworkVariableWritePermission.Owner);

    // 짝을 끌어올리는 중인지. 이동과 기본 공격을 막을 때 쓴다.
    public bool IsPulling => _isPulling.Value;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _capsuleCollider = GetComponent<CapsuleCollider>();
        _movement = GetComponent<PlayerMovement>();
        _chain = GetComponent<ChainConstraint>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            _pullInput.action.Enable();
        }
    }

    private void FixedUpdate()
    {
        if (!IsOwner)
        {
            return;
        }

        RefreshPartner();

        // 짝이 없거나 나갔거나, 조작할 수 없는 시험용 짝이다.
        if (_partnerPull == null)
        {
            StopPull();
            _movement.SetBeingPulled(false);
            _chain.ResetLength();
            return;
        }

        UpdatePull();
        UpdateClimb();
        UpdatePartnerCollision();
    }

    private void RefreshPartner()
    {
        if (_partner == _chain.Partner)
        {
            return;
        }

        _partner = _chain.Partner;
        _partnerMovement = _partner != null ? _partner.GetComponent<PlayerMovement>() : null;
        _partnerPull = _partner != null ? _partner.GetComponent<ChainPull>() : null;
        _partnerCollider = _partner != null ? _partner.GetComponent<CapsuleCollider>() : null;
        _isIgnoringPartner = false;
    }

    // 위에 있는 쪽의 처리
    private void UpdatePull()
    {
        if (_partnerMovement.IsGrounded)
        {
            StopPull();
            _chain.ResetLength();
            return;
        }

        bool canPull = CanPull();
        _isPulling.Value = canPull && _pullInput.action.IsPressed();
        _movement.SetMoveLocked(_isPulling.Value);
        _pullPrompt.SetActive(canPull);

        if (_isPulling.Value)
        {
            ShortenChain();
        }
    }

    // 도중에 멈춰도 줄어든 길이는 그대로 둔다. 다시 당기면 그 길이부터 이어진다.
    private void StopPull()
    {
        _isPulling.Value = false;
        _movement.SetMoveLocked(false);
        _pullPrompt.SetActive(false);
    }

    private bool CanPull()
    {
        // 넉백되면 땅에 있어도 끌어올리기를 멈춘다.
        if (!_movement.IsGrounded || _movement.IsKnockedBack)
        {
            return false;
        }

        // 올라오는 동안에는 사슬이 느슨해지거나 모서리를 넘느라 나보다 높아질 수 있으므로, 시작할 때만 확인한다.
        bool isPartnerBelow = _partner.position.y < _rigidbody.position.y;

        if (!_isPulling.Value && !(_chain.IsPartnerHanging && isPartnerBelow))
        {
            return false;
        }

        return TryGetClimbDirection(_partner.position, _rigidbody.position, out _);
    }

    private void ShortenChain()
    {
        float distance = Vector3.Distance(_rigidbody.position, _partner.position);
        float shortenedLength = _chain.CurrentLength - _pullSpeed * Time.fixedDeltaTime;
        _chain.ShortenLength(Mathf.Max(shortenedLength, distance - MaxLengthLead));
    }

    // 매달린 쪽의 처리
    private void UpdateClimb()
    {
        if (!_partnerPull.IsPulling
            || _movement.IsGrounded
            || !TryGetClimbDirection(_rigidbody.position, _partner.position, out Vector3 climbDirection))
        {
            _landingDirection = Vector3.zero;
            _movement.SetBeingPulled(false);
            return;
        }

        _movement.SetBeingPulled(true);

        // 모서리를 넘는 방향은 처음 값을 유지한다. 짝이 땅끝에 서 있으면 짝을 지나가야 하는데, 그때 방향이 뒤집힌다.
        if (IsHighEnough(_rigidbody.position, _partner.position))
        {
            if (_landingDirection == Vector3.zero)
            {
                _landingDirection = climbDirection;
            }

            climbDirection = _landingDirection;
        }

        _rigidbody.linearVelocity = climbDirection * _pullSpeed;
        _rigidbody.AddForce(-_movement.Gravity, ForceMode.Acceleration);
    }

    // 짝이 땅끝에 서 있어도 올라설 수 있게 서로 통과시킨다. 겹친 채로 되돌리면 튕겨 나가므로 떨어진 뒤에 되돌린다.
    private void UpdatePartnerCollision()
    {
        bool isPullActive = _isPulling.Value || _partnerPull.IsPulling;
        bool isOverlapping = _capsuleCollider.bounds.Intersects(_partnerCollider.bounds);
        bool shouldIgnore = isPullActive || (_isIgnoringPartner && isOverlapping);

        if (shouldIgnore == _isIgnoringPartner)
        {
            return;
        }

        _isIgnoringPartner = shouldIgnore;
        Physics.IgnoreCollision(_capsuleCollider, _partnerCollider, shouldIgnore);
    }

    // 매달린 사람이 지금 움직일 방향을 구한다. 길이 막혔거나 이미 도착했으면 false다.
    // 위에 있는 쪽은 UI와 조작 가능 여부에, 매달린 쪽은 이동에 같은 판정을 쓴다.
    private bool TryGetClimbDirection(Vector3 hanger, Vector3 holder, out Vector3 direction)
    {
        direction = Vector3.zero;

        if (HasReachedLanding(hanger, holder))
        {
            return false;
        }

        if (TryGetLedgeDirection(hanger, holder, out direction))
        {
            return true;
        }

        if (IsPathBlocked(hanger, holder))
        {
            return false;
        }

        direction = (holder - hanger).normalized;
        return true;
    }

    // 땅 모서리에서는 직선이 땅에 막히므로, 위로 올라간 뒤 옆으로 넘어간다.
    private bool TryGetLedgeDirection(Vector3 hanger, Vector3 holder, out Vector3 direction)
    {
        direction = Vector3.zero;
        Vector3 across = Vector3.ProjectOnPlane(holder - hanger, Vector3.up);
        bool isHighEnough = IsHighEnough(hanger, holder);

        if (across.magnitude <= _ledgeDistance && IsLedgePathClear(hanger, holder))
        {
            direction = isHighEnough ? across.normalized : Vector3.up;
            return true;
        }

        return !isHighEnough && TryGetSideDirection(hanger, holder, out direction);
    }

    // 얇은 발판에서는 짝 바로 아래, 곧 발판 밑에 매달린다. 짝 가까이에 땅끝이 있으면 그 바깥으로 비켜난다.
    private bool TryGetSideDirection(Vector3 hanger, Vector3 holder, out Vector3 direction)
    {
        direction = Vector3.zero;
        float shortestDistance = float.MaxValue;

        for (int i = 0; i < SideCheckCount; i++)
        {
            Quaternion rotation = Quaternion.Euler(0f, 360f / SideCheckCount * i, 0f);
            Vector3 side = holder + rotation * Vector3.forward * _ledgeDistance;
            side.y = hanger.y;
            float distance = Vector3.Distance(hanger, side);

            if (distance >= shortestDistance || IsPathBlocked(hanger, side) || !IsLedgePathClear(side, holder))
            {
                continue;
            }

            shortestDistance = distance;
            direction = (side - hanger).normalized;
        }

        return direction != Vector3.zero;
    }

    // start에서 짝보다 조금 높은 곳까지 올라간 뒤 짝에게 넘어가는 길이 비어 있는지 본다.
    private bool IsLedgePathClear(Vector3 start, Vector3 holder)
    {
        float crossHeight = Mathf.Max(start.y, holder.y + LedgeClearance);
        Vector3 crossStart = new Vector3(start.x, crossHeight, start.z);
        Vector3 crossEnd = new Vector3(holder.x, crossHeight, holder.z);
        return !IsPathBlocked(start, crossStart) && !IsPathBlocked(crossStart, crossEnd);
    }

    // 다 올라온 뒤에는 중력으로 조금 내려가도 다시 위로 가지 않게 여유를 둔다.
    private bool IsHighEnough(Vector3 hanger, Vector3 holder)
    {
        return hanger.y >= holder.y + LedgeClearance * 0.5f;
    }

    // 몸 가운데 아래에 짝과 비슷한 높이의 땅이 있으면 도착이다. 발끝만 걸친 상태에서 멈추면 다시 미끄러진다.
    private bool HasReachedLanding(Vector3 hanger, Vector3 holder)
    {
        if (hanger.y < holder.y - LandingTolerance)
        {
            return false;
        }

        float checkDistance = _capsuleCollider.bounds.extents.y + LedgeClearance + LandingTolerance;
        return Physics.Raycast(hanger,
            Vector3.down,
            checkDistance,
            _obstacleLayer,
            QueryTriggerInteraction.Ignore);
    }

    private bool IsPathBlocked(Vector3 from, Vector3 to)
    {
        Vector3 path = to - from;
        Vector3 extents = _capsuleCollider.bounds.extents;
        Vector3 capOffset = Vector3.up * (extents.y - extents.x);

        return Physics.CapsuleCast(from - capOffset,
            from + capOffset,
            extents.x * PathCheckRadiusRatio,
            path.normalized,
            path.magnitude,
            _obstacleLayer,
            QueryTriggerInteraction.Ignore);
    }
}
