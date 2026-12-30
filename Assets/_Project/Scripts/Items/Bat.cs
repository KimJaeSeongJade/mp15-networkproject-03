using System.Collections.Generic;
using UnityEngine;

// 방망이. 지금은 맞은 상대를 찾아 로그로 남긴다.
// 짝 제외와 판정 담당의 인정은 #50, 밀어내기는 #17이 합쳐진 뒤에 넣는다.
[RequireComponent(typeof(HitDetector))]
public class Bat : MonoBehaviour
{
    // 아이템 데이터(#35)가 생기기 전까지 쓰는 번호다.
    public const int ItemId = 1;

    [Tooltip("몸 중심에서 앞으로 닿는 거리(m)")]
    [Min(0f)]
    [SerializeField] private float _range = 1.5f;
    [Tooltip("다시 휘두르기까지의 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _cooldownSeconds = 0.8f;

    private readonly HashSet<ulong> _hitIds = new HashSet<ulong>();

    private HitDetector _hitDetector;
    private float _nextSwingTime;

    private void Awake()
    {
        _hitDetector = GetComponent<HitDetector>();
    }

    // 휘둘렀으면 맞지 않아도 true다. 재사용 시간이 남아 휘두르지 못했을 때만 false다.
    public bool TrySwing()
    {
        if (Time.time < _nextSwingTime)
        {
            return false;
        }

        _nextSwingTime = Time.time + _cooldownSeconds;

        if (!_hitDetector.TryHit(_range, _hitIds))
        {
            Debug.Log("[Bat] 헛스윙");
            return true;
        }

        foreach (ulong hitId in _hitIds)
        {
            Debug.Log($"[Bat] 오브젝트 {hitId}번 맞음, 미는 방향 {transform.forward}");
        }

        return true;
    }
}
