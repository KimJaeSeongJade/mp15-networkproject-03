using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// 방망이처럼 휘두르는 아이템. 세기, 거리, 재사용 시간은 ItemData에서 받는다.
// 휘두르는 동작은 모두에게 보여 주고, 맞은 상대는 지금은 로그로만 남긴다.
// 짝 제외와 판정 담당의 인정은 #50, 밀어내기는 #17이 합쳐진 뒤에 넣는다.
[RequireComponent(typeof(HitDetector))]
public class Bat : NetworkBehaviour
{
    [Tooltip("방망이 모양의 회전축. 캐릭터의 자식으로 두며, 휘두를 때만 보인다")]
    [SerializeField] private Transform _swingPivot;
    [Tooltip("오른쪽에서 왼쪽으로 휘두르는 각도(도)")]
    [Range(0f, 360f)]
    [SerializeField] private float _swingAngle = 120f;
    [Tooltip("휘두르는 동작이 이어지는 시간(초)")]
    [Min(0.01f)]
    [SerializeField] private float _swingSeconds = 0.2f;

    private readonly HashSet<ulong> _hitIds = new HashSet<ulong>();

    private HitDetector _hitDetector;
    private float _nextSwingTime;
    private Coroutine _swingCoroutine;

    private void Awake()
    {
        _hitDetector = GetComponent<HitDetector>();
        _swingPivot.gameObject.SetActive(false);
    }

    // 캐릭터의 소유자만 부른다.
    // 휘둘렀으면 맞지 않아도 true다. 재사용 시간이 남아 휘두르지 못했을 때만 false다.
    public bool TrySwing(ItemData item)
    {
        if (Time.time < _nextSwingTime)
        {
            return false;
        }

        _nextSwingTime = Time.time + item.CooldownSeconds;

        // 내 화면은 통신을 기다리지 않고 바로 보여 준다.
        PlaySwing();
        PlaySwingRpc();

        if (!_hitDetector.TryHit(item.Range, _hitIds))
        {
            Debug.Log("[Bat] 헛스윙");
            return true;
        }

        foreach (ulong hitId in _hitIds)
        {
            Debug.Log($"[Bat] 오브젝트 {hitId}번 맞음, 미는 방향 {transform.forward}, 세기 {item.Strength}");
        }

        return true;
    }

    // 동작만 보여 준다. 누가 맞았는지는 여기서 정하지 않는다.
    [Rpc(SendTo.NotOwner)]
    private void PlaySwingRpc()
    {
        PlaySwing();
    }

    private void PlaySwing()
    {
        // 통신이 밀려 신호가 붙어서 오면 앞의 동작을 끊고 새로 시작한다.
        if (_swingCoroutine != null)
        {
            StopCoroutine(_swingCoroutine);
        }

        _swingCoroutine = StartCoroutine(SwingRoutine());
    }

    private IEnumerator SwingRoutine()
    {
        float halfAngle = _swingAngle * 0.5f;
        _swingPivot.gameObject.SetActive(true);

        for (float elapsed = 0f; elapsed < _swingSeconds; elapsed += Time.deltaTime)
        {
            float angle = Mathf.Lerp(halfAngle, -halfAngle, elapsed / _swingSeconds);
            _swingPivot.localRotation = Quaternion.Euler(0f, angle, 0f);
            yield return null;
        }

        _swingPivot.gameObject.SetActive(false);
        _swingCoroutine = null;
    }
}
