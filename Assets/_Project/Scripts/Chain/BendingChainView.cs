using System.Collections.Generic;
using UnityEngine;

// 지형 모서리에서 꺾이는 에너지 사슬을 그린다. 각자 화면에서만 그리고, 움직임에는 영향을 주지 않는다.
// 직선 사슬을 그리는 ChainView 대신 쓴다. ChainPath가 같이 있어야 한다.
public class BendingChainView : MonoBehaviour
{
    [SerializeField] private LineRenderer _line;
    [Header("느슨할 때와 팽팽할 때의 색. 빛나는 세기는 Material에서 정한다")]
    [SerializeField] private Color _slackColor = new Color(0f, 0.6f, 1f, 0.5f);
    [SerializeField] private Color _tautColor = new Color(1f, 0.2f, 0.8f, 1f);
    [Header("느슨할 때 일렁이는 폭(m). 팽팽해질수록 0에 가까워진다")]
    [Min(0f)]
    [SerializeField] private float _waveWidth = 0.25f;
    [Header("일렁이는 속도")]
    [Min(0f)]
    [SerializeField] private float _waveSpeed = 6f;
    [Header("캐릭터 가운데에서 사슬이 붙는 곳까지의 높이(m)")]
    [SerializeField] private float _attachHeight = 0f;

    // 꺾인 점 사이의 한 구간을 나누는 수. 많을수록 곡선이 매끄럽다.
    private const int SegmentStepCount = 24;

    // 1m마다 진행하는 물결의 각도(라디안)
    private const float WaveDensity = 3f;

    // 두 방향의 물결이 겹쳐 보이지 않게 한쪽의 속도를 바꾸는 비율
    private const float SecondWaveRatio = 1.3f;

    // 사슬 길이의 이 비율까지는 완전히 느슨한 것으로 본다.
    private const float SlackRatio = 0.5f;

    private ChainConstraint _chain;
    private ChainPath _path;

    private void Awake()
    {
        _chain = GetComponent<ChainConstraint>();
        _path = GetComponent<ChainPath>();
        _line.useWorldSpace = true;
    }

    // 캐릭터가 모두 움직인 뒤에 그려야 선이 몸보다 늦게 따라오지 않는다.
    private void LateUpdate()
    {
        _line.enabled = ShouldDraw();

        if (_line.enabled)
        {
            DrawChain();
        }
    }

    // 짝도 나를 가리키고 있으면 번호가 작은 쪽만 그린다. 둘 다 그리면 선이 겹친다.
    private bool ShouldDraw()
    {
        if (_chain.Partner == null)
        {
            return false;
        }

        // 움직이지 않는 시험용 짝에는 ChainConstraint가 없다.
        if (!_chain.Partner.TryGetComponent(out ChainConstraint partnerChain))
        {
            return true;
        }

        return partnerChain.Partner != transform || _chain.NetworkObjectId < partnerChain.NetworkObjectId;
    }

    private void DrawChain()
    {
        IReadOnlyList<Vector3> bendPoints = _path.BendPoints;
        Vector3 attachOffset = Vector3.up * _attachHeight;
        Vector3 from = transform.position + attachOffset;
        Vector3 end = _chain.Partner.position + attachOffset;
        float tautness = Mathf.InverseLerp(_chain.CurrentLength * SlackRatio, _chain.CurrentLength, _path.Length);
        float waveWidth = _waveWidth * (1f - tautness);
        float drawnLength = 0f;

        _line.positionCount = (bendPoints.Count + 1) * SegmentStepCount + 1;
        _line.SetPosition(0, from);

        for (int i = 0; i <= bendPoints.Count; i++)
        {
            Vector3 to = i < bendPoints.Count ? bendPoints[i] : end;
            DrawSegment(i * SegmentStepCount, from, to, drawnLength, waveWidth);
            drawnLength += Vector3.Distance(from, to);
            from = to;
        }

        Color color = Color.Lerp(_slackColor, _tautColor, tautness);
        _line.startColor = color;
        _line.endColor = color;
    }

    // 시작점은 앞 구간의 끝점과 같으므로 그 다음 점부터 채운다.
    private void DrawSegment(int startIndex, Vector3 from, Vector3 to, float drawnLength, float waveWidth)
    {
        // 사슬과 수직인 두 방향으로만 흔들어야 선이 접히지 않는다.
        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, to - from);
        Vector3 firstSide = rotation * Vector3.right;
        Vector3 secondSide = rotation * Vector3.forward;
        float distance = Vector3.Distance(from, to);
        float time = Time.time * _waveSpeed;

        for (int i = 1; i <= SegmentStepCount; i++)
        {
            float ratio = (float)i / SegmentStepCount;
            float phase = (drawnLength + ratio * distance) * WaveDensity;

            // 양 끝은 몸이나 모서리에 붙어 있어야 하므로 구간 가운데로 갈수록 크게 흔든다.
            float width = waveWidth * Mathf.Sin(ratio * Mathf.PI);
            Vector3 wave = firstSide * Mathf.Sin(phase - time)
                + secondSide * Mathf.Cos(phase - time * SecondWaveRatio);

            _line.SetPosition(startIndex + i, Vector3.Lerp(from, to, ratio) + wave * width);
        }
    }
}
