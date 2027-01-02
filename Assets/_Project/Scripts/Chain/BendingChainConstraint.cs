using System.Collections.Generic;
using UnityEngine;

// 지형 모서리에서 꺾이는 사슬이다. 꺾인 길을 따라 거리를 재고, 나와 가장 가까운 꺾인 점 쪽으로 당긴다.
// 직선 사슬 대신 쓰는 컴포넌트이므로 ChainConstraint와 함께 붙이지 않는다. ChainPath가 같이 있어야 한다.
[DefaultExecutionOrder(10)]
public class BendingChainConstraint : ChainConstraint
{
    private ChainPath _path;

    protected override void Awake()
    {
        base.Awake();
        _path = GetComponent<ChainPath>();
    }

    protected override float GetChainDistance(Vector3 myPosition)
    {
        return _path.BendPoints.Count > 0 ? _path.Length : base.GetChainDistance(myPosition);
    }

    protected override Vector3 GetOutward(Vector3 myPosition)
    {
        IReadOnlyList<Vector3> bendPoints = _path.BendPoints;
        return bendPoints.Count > 0 ? (myPosition - bendPoints[0]).normalized : base.GetOutward(myPosition);
    }

    protected override Vector3 GetPartnerOutward(Vector3 myPosition)
    {
        IReadOnlyList<Vector3> bendPoints = _path.BendPoints;
        return bendPoints.Count > 0
            ? (Partner.position - bendPoints[bendPoints.Count - 1]).normalized
            : base.GetPartnerOutward(myPosition);
    }
}
