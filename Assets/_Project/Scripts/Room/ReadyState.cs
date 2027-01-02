using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// 룸에서 누가 레디했는지 모든 기기가 같게 본다. 룸에 하나만 있고 판정 담당(호스트)이 소유한다.
// 씬과 함께 사라지므로, 경기 뒤 룸에 돌아오면 모두 레디가 풀린 새것이 생긴다.
public class ReadyState : NetworkBehaviour
{
    // 레디한 사람의 ClientId. 다시 접속하면 번호가 바뀌므로 끊겼다 돌아온 사람은 저절로 레디가 풀린다.
    // 호스트는 항상 레디라 넣지 않는다.
    private readonly NetworkVariable<ForceNetworkSerializeByMemcpy<FixedList128Bytes<ulong>>> _readyClientIds = new(writePerm: NetworkVariableWritePermission.Owner);

    private bool _hasStarted;

    // 룸 밖이거나 아직 받지 못했으면 null이다.
    public static ReadyState Instance { get; private set; }

    // 레디나 호스트가 바뀐 뒤 모든 기기에서 부른다. 처음 값을 받았을 때도 부른다.
    public static event Action Changed;

    public override void OnNetworkSpawn()
    {
        Instance = this;
        _readyClientIds.OnValueChanged += OnReadyChanged;
        Changed?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        _readyClientIds.OnValueChanged -= OnReadyChanged;

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool IsRoomHost(PlayerInfo player)
    {
        return player.State == PlayerConnectionState.Connected && player.ClientId == OwnerClientId;
    }

    public bool IsReady(PlayerInfo player)
    {
        FixedList128Bytes<ulong> readyClientIds = _readyClientIds.Value.Value;
        return IsRoomHost(player) || (player.State == PlayerConnectionState.Connected && readyClientIds.Contains(player.ClientId));
    }

    // 내 레디를 바꿔 달라고 판정 담당에게 요청한다. 레디한 뒤 캐릭터를 바꿨을 때도 false로 부른다.
    public void RequestReady(bool isReady)
    {
        SetReadyRpc(isReady);
    }

    // 판정 담당만 부른다. 호스트를 뺀 모두의 레디를 풀고 다시 시작할 수 있게 한다.
    public void ClearReady()
    {
        if (!HasAuthority)
        {
            Debug.LogError("판정 담당만 레디를 풀 수 있습니다.", this);
            return;
        }

        _hasStarted = false;
        _readyClientIds.Value = default;
    }

    // 호스트가 시작을 누르면 부른다. 화면은 늦을 수 있으므로 판정 담당이 가진 값으로 다시 확인한다.
    public bool TryStart()
    {
        if (!HasAuthority || _hasStarted || PlayerRegistry.Instance == null || StartCondition.GetBlockReason(PlayerRegistry.Instance, this) != StartBlockReason.None)
        {
            return false;
        }

        _hasStarted = true;
        // 경기 씬으로 옮기는 RequestStart(#52)가 생기면 여기서 부른다.
        Debug.Log("시작 조건을 모두 채웠습니다.", this);
        return true;
    }

    // 호스트가 바뀌면 새 호스트는 자동으로 레디가 된다.
    protected override void OnOwnershipChanged(ulong previous, ulong current)
    {
        Changed?.Invoke();
    }

    // 누가 보냈는지는 인자로 받지 않고 NGO가 알려 준 값을 쓴다.
    [Rpc(SendTo.Authority)]
    private void SetReadyRpc(bool isReady, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        PlayerRegistry registry = PlayerRegistry.Instance;

        // 판정 담당이 바뀐 뒤 늦게 왔거나, 시작했거나, 보낸 사람이 호스트이거나 이미 끊겼다.
        if (!HasAuthority || _hasStarted || clientId == OwnerClientId || registry == null || !registry.TryGetPlayerByClientId(clientId, out _))
        {
            return;
        }

        FixedList128Bytes<ulong> readyClientIds = default;

        // 끊긴 사람의 번호가 쌓이지 않도록 접속해 있는 사람만 옮긴다.
        foreach (ulong readyClientId in _readyClientIds.Value.Value)
        {
            if (readyClientId != clientId && registry.TryGetPlayerByClientId(readyClientId, out _))
            {
                readyClientIds.Add(readyClientId);
            }
        }

        if (isReady)
        {
            readyClientIds.Add(clientId);
        }

        _readyClientIds.Value = readyClientIds;
    }

    private void OnReadyChanged(ForceNetworkSerializeByMemcpy<FixedList128Bytes<ulong>> previous, ForceNetworkSerializeByMemcpy<FixedList128Bytes<ulong>> current)
    {
        Changed?.Invoke();
    }
}
