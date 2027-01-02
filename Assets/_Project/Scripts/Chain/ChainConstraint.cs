using Unity.Netcode;
using UnityEngine;

// 짝과의 거리가 사슬 길이를 넘지 않게 내 캐릭터의 속도를 고친다. 보이는 사슬 모양은 다루지 않는다.
// PlayerMovement가 땅에서 속도를 새로 정하므로, 그 결과를 고칠 수 있게 항상 그 뒤에 실행한다.
[DefaultExecutionOrder(10)]
public class ChainConstraint : NetworkBehaviour
{
    [Header("사슬 길이(m). Play 중에도 바꿀 수 있다")]
    [Min(0.5f)]
    [SerializeField] private float _chainLength = 6f;
    [Header("길이를 넘었을 때 안쪽으로 당기는 세기. 너무 크면 떨리고, 작으면 사슬이 늘어나 보인다")]
    [Range(1f, 30f)]
    [SerializeField] private float _pullStrength = 10f;
    [Header("매달렸을 때 흔들림이 줄어드는 정도. 0이면 거의 멈추지 않는다")]
    [Range(0f, 5f)]
    [SerializeField] private float _swingDamping = 0.3f;

    // 안쪽으로 당기는 최대 속도(m/s). 길이를 갑자기 줄여도 튀어 오르지 않게 막는다.
    private const float MaxPullSpeed = 2f;

    // 줄일 수 있는 가장 짧은 길이(m)
    private const float MinLength = 0.5f;

    // 이만큼 덜 당겨져도 팽팽한 것으로 본다(m). 흔들릴 때 매달림 상태가 깜빡이지 않게 한다.
    private const float TautTolerance = 0.3f;

    private Rigidbody _rigidbody;
    private PlayerMovement _movement;
    private Transform _partner;

    // 짝이 플레이어가 아니면(움직이지 않는 시험용 짝) null이다.
    private PlayerMovement _partnerMovement;
    private ChainConstraint _partnerChain;

    // 내가 짝을 끌어올리며 줄인 길이(m). 매달린 짝도 같은 길이로 계산하도록 알려 준다.
    private readonly NetworkVariable<float> _shortenedAmount = new NetworkVariable<float>(
        writePerm: NetworkVariableWritePermission.Owner);

    public Transform Partner => _partner;

    // 둘 중 한 명이 줄이면 두 사람 모두에게 적용되는 현재 사슬 길이
    public float CurrentLength => Mathf.Max(MinLength, _chainLength - GetShortenedAmount());

    // 나는 공중에 있고 짝이 땅에서 버티며, 사슬이 팽팽하다.
    public bool IsHanging => IsTaut() && !_movement.IsGrounded && !IsPullingEachOther();

    // 짝이 공중에 있고 내가 땅에서 버티며, 사슬이 팽팽하다.
    public bool IsPartnerHanging => IsTaut() && _movement.IsGrounded && !IsPullingEachOther()
        && _partnerMovement != null;

    protected virtual void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _movement = GetComponent<PlayerMovement>();
    }

    private void FixedUpdate()
    {
        // 각자 자기 캐릭터만 움직인다. 남의 캐릭터는 그 소유자가 같은 계산을 하고, 나는 결과 위치만 받는다.
        // 짝이 나가면 오브젝트가 사라지므로 매번 확인한다.
        if (!IsOwner || _partner == null)
        {
            return;
        }

        ApplyChain();
    }

#if UNITY_EDITOR
    // 보이는 사슬을 만들기 전까지 Scene 창에서 확인하는 선이다. 느슨하면 초록, 팽팽하면 빨강이다.
    private void OnDrawGizmos()
    {
        if (_partner == null)
        {
            return;
        }

        float distance = GetChainDistance(transform.position);
        Gizmos.color = distance < CurrentLength ? Color.green : Color.red;
        Gizmos.DrawLine(transform.position, _partner.position);
    }
#endif

    // null을 넣으면 연결이 풀린다.
    public void SetPartner(Transform partner)
    {
        _partner = partner;
        _partnerMovement = partner != null ? partner.GetComponent<PlayerMovement>() : null;
        _partnerChain = partner != null ? partner.GetComponent<ChainConstraint>() : null;
    }

    // 사슬을 줄인다. 지금보다 긴 값은 무시한다. 내 캐릭터에서만 부른다.
    public void ShortenLength(float length)
    {
        float targetLength = Mathf.Clamp(length, MinLength, CurrentLength);
        _shortenedAmount.Value = _chainLength - targetLength;
    }

    // 원래 길이로 되돌린다. 내 캐릭터에서만 부른다.
    public void ResetLength()
    {
        _shortenedAmount.Value = 0f;
    }

    // 사슬을 따라 잰 짝과의 거리(m). 여기서는 직선이며, 지형에 꺾이는 사슬은 아래 세 메서드를 바꿔 쓴다.
    protected virtual float GetChainDistance(Vector3 myPosition)
    {
        return Vector3.Distance(myPosition, _partner.position);
    }

    // 내가 움직이면 사슬이 길어지는 방향
    protected virtual Vector3 GetOutward(Vector3 myPosition)
    {
        return (myPosition - _partner.position).normalized;
    }

    // 짝이 움직이면 사슬이 길어지는 방향
    protected virtual Vector3 GetPartnerOutward(Vector3 myPosition)
    {
        return (_partner.position - myPosition).normalized;
    }

    private void ApplyChain()
    {
        float distance = GetChainDistance(_rigidbody.position);
        Vector3 outward = GetOutward(_rigidbody.position);

        // 속도를 사슬 방향(멀어지면 +)과 옆 방향으로 나눈다.
        // 사슬은 멀어지는 것만 막는다. 옆 속도가 남아 있어야 매달렸을 때 중력을 받아 진자처럼 흔들린다.
        Vector3 velocity = _rigidbody.linearVelocity;
        float outwardSpeed = Vector3.Dot(velocity, outward);
        Vector3 sideVelocity = velocity - outward * outwardSpeed;

        if (distance >= CurrentLength && IsHanging)
        {
            sideVelocity *= GetDampingRatio();
        }

        // 이미 충분히 안쪽으로 가고 있으면 그 속도를 그대로 둔다. 사슬은 밀어내지 못한다.
        outwardSpeed = Mathf.Min(outwardSpeed, GetMaxOutwardSpeed(distance, outward));
        _rigidbody.linearVelocity = sideVelocity + outward * outwardSpeed;
    }

    // 이번 물리 프레임에 허용할, 짝에게서 멀어지는 최대 속도. 음수면 짝 쪽으로 당긴다는 뜻이다.
    private float GetMaxOutwardSpeed(float distance, Vector3 outward)
    {
        float remainingLength = CurrentLength - distance;
        float sharedSpeed = GetSharedSpeed(outward);

        // 남은 길이만큼만 움직이게 한다. 길이를 넘은 뒤에 막으면 빠르게 떨어질 때 크게 넘어갔다가 되돌아온다.
        if (remainingLength > 0f)
        {
            return sharedSpeed + remainingLength / Time.fixedDeltaTime;
        }

        // 위치를 바로 옮기면 순간이동처럼 보이므로, 넘은 거리에 비례한 속도로 되돌린다.
        float pullSpeed = Mathf.Min(-remainingLength * _pullStrength, MaxPullSpeed);
        return sharedSpeed - pullSpeed * GetPullShare();
    }

    // 둘이 사슬에 묶여 함께 움직이는 속도. 서로 끄는 상황이면 두 사람 속도의 평균이고, 한쪽이 버티면 0이다.
    // 평균이라서 한 명만 달리면 짝이 끌려오고, 반대로 달리면 멈추고, 함께 떨어질 때는 서로를 붙잡지 않는다.
    private float GetSharedSpeed(Vector3 outward)
    {
        if (!IsPullingEachOther())
        {
            return 0f;
        }

        // 사슬이 꺾이면 두 사람의 방향이 서로 반대가 아니므로 각자의 방향으로 잰다. 짝이 멀어지는 만큼 나는 끌려간다.
        float myOutwardSpeed = Vector3.Dot(_movement.SharedVelocity, outward);
        float partnerOutwardSpeed = Vector3.Dot(_partnerMovement.SharedVelocity, GetPartnerOutward(_rigidbody.position));
        return (myOutwardSpeed - partnerOutwardSpeed) * 0.5f;
    }

    // 넘은 길이를 되돌릴 때 내가 맡는 몫(0~1)
    private float GetPullShare()
    {
        if (IsPullingEachOther())
        {
            return 0.5f;
        }

        // 땅에 선 쪽까지 당겨지면 매달린 짝 때문에 조금씩 끌려가다 떨어진다. 매달린 쪽이 전부 맡는다.
        return _movement.IsGrounded ? 0f : 1f;
    }

    // 둘 다 땅에 있거나 둘 다 공중에 있으면 버티는 쪽이 없다.
    private bool IsPullingEachOther()
    {
        return _partnerMovement != null && _partnerMovement.IsGrounded == _movement.IsGrounded;
    }

    private bool IsTaut()
    {
        return _partner != null
            && GetChainDistance(transform.position) >= CurrentLength - TautTolerance;
    }

    private float GetShortenedAmount()
    {
        float partnerAmount = _partnerChain != null ? _partnerChain._shortenedAmount.Value : 0f;
        return Mathf.Max(_shortenedAmount.Value, partnerAmount);
    }

    private float GetDampingRatio()
    {
        return Mathf.Clamp01(1f - _swingDamping * Time.fixedDeltaTime);
    }
}
