using Unity.Netcode;
using UnityEngine;

// 캐릭터가 보는 쪽으로 아이템을 던진다. 날아가고 터지는 것은 ThrownItem이 맡는다.
[RequireComponent(typeof(Rigidbody))]
public class ItemThrower : NetworkBehaviour
{
    [Tooltip("몸 중심에서 던지기 시작하는 높이(m). 몸이나 앞의 벽과 겹치지 않게 머리 위로 둔다")]
    [Min(0f)]
    [SerializeField] private float _throwHeight = 1.3f;

    private Rigidbody _rigidbody;
    private float _nextThrowTime;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    // 캐릭터의 소유자만 부른다. 재사용 시간이 남았거나 참가자 목록에 아직 없으면 false다.
    public bool TryThrow(ItemData item)
    {
        if (Time.time < _nextThrowTime || PlayerRegistry.Instance == null
            || !PlayerRegistry.Instance.TryGetPlayerByClientId(OwnerClientId, out PlayerInfo thrower))
        {
            return false;
        }

        _nextThrowTime = Time.time + item.CooldownSeconds;

        Vector3 position = _rigidbody.worldCenterOfMass + Vector3.up * _throwHeight;
        ThrownItem thrownItem = Instantiate(item.ThrownPrefab, position, transform.rotation);
        thrownItem.Throw(thrower.PlayerId, transform.forward);
        return true;
    }
}
