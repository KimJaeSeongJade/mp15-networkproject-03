using Unity.Netcode;
using UnityEngine;

// 기본 공격과 아이템이 캐릭터를 밀어낼 때 부르는 곳이다. 누가 맞았는지는 정하지 않는다.
// 남의 캐릭터에는 힘을 줄 수 없으므로 주인에게 알리고, 주인이 민 결과 위치를 모두가 받는다.
public class PlayerKnockback : NetworkBehaviour
{
    [Header("넉백이 이어지는 시간(초). 땅에서는 이 시간 동안 느려지다 멈춘다")]
    [Min(0.05f)]
    [SerializeField] private float _knockbackSeconds = 0.4f;

    private PlayerMovement _movement;

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
    }

    // 맞은 캐릭터에서 부른다. 모든 기기가 부르면 여러 번 밀리므로, 타격을 인정한 한 기기만 부른다.
    // strength는 밀려나기 시작하는 속도(m/s)다. 위쪽 방향이면 띄우기, 부른 사람 쪽 방향이면 끌어당기기가 된다.
    public void ApplyKnockback(Vector3 direction, float strength)
    {
        KnockbackRpc(direction.normalized * strength);
    }

    [Rpc(SendTo.Owner)]
    private void KnockbackRpc(Vector3 velocity)
    {
        _movement.StartKnockback(velocity, _knockbackSeconds);
    }

#if UNITY_EDITOR
    private const float TestStrength = 8f;

    // 기본 공격과 아이템이 연결되기 전에, Play 중 컴포넌트 메뉴에서 시험한다. 남의 캐릭터에서 눌러야 통신까지 확인된다.
    [ContextMenu("시험: 뒤로 넉백")]
    private void TestKnockbackBackward()
    {
        ApplyKnockback(-transform.forward, TestStrength);
    }

    [ContextMenu("시험: 위로 넉백")]
    private void TestKnockbackUpward()
    {
        ApplyKnockback(Vector3.up, TestStrength);
    }
#endif
}
