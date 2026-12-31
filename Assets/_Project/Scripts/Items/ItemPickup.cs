using Unity.Netcode;
using UnityEngine;

// 바닥에 놓인 아이템. 누가 주웠는지는 이 아이템의 소유자(판정 담당)가 정한다.
public class ItemPickup : NetworkBehaviour
{
    [Tooltip("씬에 미리 놓을 때 주우면 얻는 아이템. ItemCatalog에도 들어 있어야 한다. ItemSpawner가 만들면 바뀐다")]
    [SerializeField] private ItemData _item;

    // 만든 기기만 종류를 알므로 번호를 모두에게 보낸다.
    private readonly NetworkVariable<int> _itemId = new NetworkVariable<int>(writePerm: NetworkVariableWritePermission.Owner);

    private ItemSlots _requester;
    private bool _isTaken;

    public override void OnNetworkSpawn()
    {
        if (HasAuthority)
        {
            _itemId.Value = _item.Id;
        }

        Debug.Log($"[ItemPickup] 오브젝트 {NetworkObjectId}번: 아이템 {_itemId.Value}번, 위치 {transform.position}");
    }

    // 씬에 미리 놓은 것은 Despawn해도 오브젝트가 남으므로 직접 숨긴다. 늦게 들어온 사람에게도 호출되어 이미 주운 아이템이 보이지 않는다.
    public override void OnNetworkDespawn()
    {
        gameObject.SetActive(false);
    }

    // 만든 기기에서 Spawn하기 전에 부른다.
    public void SetItem(ItemData item)
    {
        _item = item;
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

        // 씬에 미리 놓은 오브젝트는 파괴하지 않고 Despawn만 한다. 실행 중에 만든 것은 파괴한다.
        NetworkObject.Despawn(!NetworkObject.InScenePlaced);
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void GrantPickupRpc(RpcParams rpcParams)
    {
        if (_requester != null)
        {
            _requester.AddItem(_itemId.Value);
        }
    }
}
