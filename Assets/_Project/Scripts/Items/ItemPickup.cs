using Unity.Netcode;
using UnityEngine;

// 바닥에 놓인 아이템. 누가 주웠는지는 이 아이템의 소유자(판정 담당)가 정한다.
public class ItemPickup : NetworkBehaviour
{
    [Tooltip("아이템 번호. 0은 빈 칸을 뜻하므로 1부터 쓴다")]
    [Min(1)]
    [SerializeField] private int _itemId = 1;
    [Tooltip("주운 뒤 쓸 수 있는 횟수")]
    [Min(1)]
    [SerializeField] private int _useCount = 1;

    private ItemSlots _requester;
    private bool _isTaken;

    // Despawn해도 오브젝트는 남으므로 직접 숨긴다. 늦게 들어온 사람에게도 호출되어 이미 주운 아이템이 보이지 않는다.
    public override void OnNetworkDespawn()
    {
        gameObject.SetActive(false);
    }

    public void RequestPickup(ItemSlots requester)
    {
        _requester = requester;
        RequestPickupRpc();
    }

    [Rpc(SendTo.Authority)]
    private void RequestPickupRpc(RpcParams rpcParams = default)
    {
        // 여러 명이 동시에 닿아도 먼저 도착한 요청만 인정한다.
        if (_isTaken)
        {
            return;
        }

        _isTaken = true;
        GrantPickupRpc(RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));

        // 씬에 미리 놓은 오브젝트는 파괴하지 않고 Despawn만 한다.
        NetworkObject.Despawn(false);
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void GrantPickupRpc(RpcParams rpcParams)
    {
        if (_requester != null)
        {
            _requester.AddItem(_itemId, _useCount);
        }
    }
}
