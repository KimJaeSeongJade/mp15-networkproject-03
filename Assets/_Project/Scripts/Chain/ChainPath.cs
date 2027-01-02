using System.Collections.Generic;
using UnityEngine;

// 나와 짝 사이의 사슬이 지형 모서리에서 꺾이는 점을 계산한다. 경로만 구하고 캐릭터는 움직이지 않는다.
// 각 화면에서 따로 계산하며 네트워크로 보내지 않는다.
// 이동(0), 끌어올리기(5), 거리 제한(10)이 같은 물리 프레임의 경로를 쓸 수 있게 먼저 실행한다.
[DefaultExecutionOrder(-10)]
public class ChainPath : MonoBehaviour
{
    [Header("사슬이 걸리는 레이어")]
    [SerializeField] private LayerMask _obstacleLayer;
    [Header("꺾인 점을 모서리에서 띄우는 거리(m). 너무 작으면 점이 생겼다 사라지기를 반복한다")]
    [Range(0.01f, 0.2f)]
    [SerializeField] private float _surfaceOffset = 0.05f;

    // 막히기 직전과 직후 사이를 반으로 좁히는 횟수
    private const int CornerSearchCount = 10;

    // 한 물리 프레임에 한쪽 끝에서 추가할 수 있는 점의 수
    private const int MaxAddCount = 4;

    // 이보다 가까운 점은 같은 모서리로 보고 추가하지 않는다(m).
    private const float MinPointDistance = 0.01f;

    // 사슬을 곧게 펼 수 있는지 검사하는 간격(m). 이보다 얇은 장애물은 놓칠 수 있다.
    private const float StraightenCheckStep = 0.2f;

    // 나에게 가까운 점부터 짝에게 가까운 점 순서다. 양 끝의 캐릭터 위치는 넣지 않는다.
    private readonly List<Vector3> _bendPoints = new List<Vector3>();

    private Rigidbody _rigidbody;
    private ChainConstraint _chain;
    private Transform _partner;

    private Vector3 _start;
    private Vector3 _end;
    private Vector3 _previousStart;
    private Vector3 _previousEnd;

    public IReadOnlyList<Vector3> BendPoints => _bendPoints;

    // 꺾인 점을 모두 지나는 전체 길이(m). 짝이 없으면 0이다.
    public float Length { get; private set; }

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _chain = GetComponent<ChainConstraint>();
    }

    private void FixedUpdate()
    {
        // 짝이 바뀌면 이전 경로는 의미가 없다. 나간 짝은 오브젝트가 사라져 null로 보인다.
        bool isNewPartner = _partner != _chain.Partner;
        _partner = _chain.Partner;

        if (_partner == null)
        {
            _bendPoints.Clear();
            Length = 0f;
            return;
        }

        _start = _rigidbody.position;
        _end = _partner.position;

        if (isNewPartner)
        {
            _bendPoints.Clear();
            _previousStart = _start;
            _previousEnd = _end;
        }

        RemoveBendPoints();
        AddBendPoints();
        Length = GetLength();

        _previousStart = _start;
        _previousEnd = _end;
    }

#if UNITY_EDITOR
    // 경로를 Scene 창에서 확인하는 선이다. ChainConstraint의 직선과 구분되게 노란색으로 그린다.
    private void OnDrawGizmos()
    {
        if (_partner == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Vector3 from = transform.position;

        foreach (Vector3 point in _bendPoints)
        {
            Gizmos.DrawLine(from, point);
            Gizmos.DrawSphere(point, 0.08f);
            from = point;
        }

        Gizmos.DrawLine(from, _partner.position);
    }
#endif

    // 움직이는 것은 양 끝뿐이므로 끝에 가까운 점부터 확인한다.
    private void RemoveBendPoints()
    {
        while (_bendPoints.Count > 0 && CanStraighten(0))
        {
            _bendPoints.RemoveAt(0);
        }

        while (_bendPoints.Count > 0 && CanStraighten(_bendPoints.Count - 1))
        {
            _bendPoints.RemoveAt(_bendPoints.Count - 1);
        }
    }

    // 점을 없애고 사슬을 곧게 펴는 동안 아무것도 걸리지 않는지 본다.
    // 양옆이 직선으로 보이는지만 확인하면, 기둥을 감은 사슬이 기둥을 뚫고 풀릴 수 있다.
    private bool CanStraighten(int index)
    {
        Vector3 from = index == 0 ? _start : _bendPoints[index - 1];
        Vector3 to = index == _bendPoints.Count - 1 ? _end : _bendPoints[index + 1];
        Vector3 bendPoint = _bendPoints[index];

        // 곧게 편 위치보다 조금 더 밀어 본다. 모서리에 스칠 때 점이 생겼다 사라지기를 반복하지 않게 한다.
        Vector3 toStraight = GetClosestPoint(from, to, bendPoint) - bendPoint;
        Vector3 target = bendPoint + toStraight + toStraight.normalized * _surfaceOffset;
        int checkCount = Mathf.CeilToInt(Vector3.Distance(bendPoint, target) / StraightenCheckStep);

        // 걸려 있을 때는 곧게 편 위치가 막혀 있으므로, 그쪽부터 봐야 빨리 끝난다.
        for (int i = checkCount; i > 0; i--)
        {
            Vector3 point = Vector3.Lerp(bendPoint, target, (float)i / checkCount);

            if (IsBlocked(from, point) || IsBlocked(point, to))
            {
                return false;
            }
        }

        return !IsBlocked(from, to);
    }

    private void AddBendPoints()
    {
        for (int i = 0; i < MaxAddCount && TryAddBendPoint(0); i++)
        {
        }

        for (int i = 0; i < MaxAddCount && TryAddBendPoint(_bendPoints.Count); i++)
        {
        }
    }

    // index 자리에 점이 들어갈 구간이 막혔으면 모서리에 점을 추가한다.
    private bool TryAddBendPoint(int index)
    {
        bool isFirst = index == 0;
        bool isLast = index == _bendPoints.Count;
        Vector3 from = isFirst ? _start : _bendPoints[index - 1];
        Vector3 to = isLast ? _end : _bendPoints[index];

        if (!IsBlocked(from, to))
        {
            return false;
        }

        Vector3 previousFrom = isFirst ? _previousStart : from;
        Vector3 previousTo = isLast ? _previousEnd : to;

        // 전에도 막혀 있었으면 어느 쪽으로 돌아갔는지 알 수 없다. 다시 트일 때까지 직선으로 둔다.
        if (IsBlocked(previousFrom, previousTo))
        {
            return false;
        }

        Vector3 corner = FindCorner(previousFrom, previousTo, from, to);

        if (Vector3.Distance(corner, from) < MinPointDistance || Vector3.Distance(corner, to) < MinPointDistance)
        {
            return false;
        }

        _bendPoints.Insert(index, corner);
        return true;
    }

    // 트여 있던 이전 선을 막힌 현재 선까지 옮기면서 처음 닿는 곳을 찾는다.
    private Vector3 FindCorner(Vector3 previousFrom, Vector3 previousTo, Vector3 from, Vector3 to)
    {
        float clearRatio = 0f;
        float blockedRatio = 1f;

        for (int i = 0; i < CornerSearchCount; i++)
        {
            float middleRatio = (clearRatio + blockedRatio) * 0.5f;

            if (IsBlocked(Vector3.Lerp(previousFrom, from, middleRatio), Vector3.Lerp(previousTo, to, middleRatio)))
            {
                blockedRatio = middleRatio;
            }
            else
            {
                clearRatio = middleRatio;
            }
        }

        // 막 닿은 선은 모서리를 얕게 자르고 지나간다. 들어간 곳과 나온 곳의 가운데를 모서리로 본다.
        Vector3 blockedFrom = Vector3.Lerp(previousFrom, from, blockedRatio);
        Vector3 blockedTo = Vector3.Lerp(previousTo, to, blockedRatio);
        TryGetHitPoint(blockedFrom, blockedTo, out Vector3 enterPoint);

        if (!TryGetHitPoint(blockedTo, blockedFrom, out Vector3 exitPoint))
        {
            exitPoint = enterPoint;
        }

        Vector3 middlePoint = (enterPoint + exitPoint) * 0.5f;
        float ratio = Vector3.Distance(blockedFrom, middlePoint) / Vector3.Distance(blockedFrom, blockedTo);

        // 선이 지나온 쪽은 비어 있으므로 그쪽으로 띄운다. 얇은 벽에서는 양면의 법선이 상쇄되어 쓸 수 없다.
        Vector3 cameFrom = Vector3.Lerp(previousFrom, previousTo, ratio) - Vector3.Lerp(from, to, ratio);
        Vector3 outward = Vector3.ProjectOnPlane(cameFrom, to - from).normalized;
        Vector3 clearPoint = Vector3.Lerp(
            Vector3.Lerp(previousFrom, from, clearRatio),
            Vector3.Lerp(previousTo, to, clearRatio),
            ratio);

        return clearPoint + outward * _surfaceOffset;
    }

    private float GetLength()
    {
        float length = 0f;
        Vector3 from = _start;

        foreach (Vector3 point in _bendPoints)
        {
            length += Vector3.Distance(from, point);
            from = point;
        }

        return length + Vector3.Distance(from, _end);
    }

    private bool IsBlocked(Vector3 from, Vector3 to)
    {
        return Physics.Linecast(from, to, _obstacleLayer, QueryTriggerInteraction.Ignore);
    }

    private bool TryGetHitPoint(Vector3 from, Vector3 to, out Vector3 point)
    {
        bool isHit = Physics.Linecast(from, to, out RaycastHit hit, _obstacleLayer, QueryTriggerInteraction.Ignore);
        point = hit.point;
        return isHit;
    }

    // 선분 위에서 point와 가장 가까운 곳
    private static Vector3 GetClosestPoint(Vector3 from, Vector3 to, Vector3 point)
    {
        Vector3 line = to - from;
        float ratio = Vector3.Dot(point - from, line) / Mathf.Max(line.sqrMagnitude, Mathf.Epsilon);
        return from + line * Mathf.Clamp01(ratio);
    }
}
