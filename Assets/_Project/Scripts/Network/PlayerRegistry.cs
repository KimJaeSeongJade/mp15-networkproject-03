using System;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// 세션 참가자의 팀과 연결 상태를 모든 기기가 같게 본다. 세션에 하나만 있고 판정 담당이 소유한다.
// 판정 담당이 나가면 NGO가 다음 판정 담당에게 소유권을 넘긴다. 목록은 모든 기기에 있어 그대로 이어진다.
// 팀을 정하는 규칙은 여기에 없다. 정해진 팀을 AssignTeam으로 받아 보관한다.
public class PlayerRegistry : NetworkBehaviour
{
    private const int TeamCount = 4;
    private const int PlayersPerTeam = 2;

    private static readonly TimeSpan LeaveNoticeTimeout = TimeSpan.FromSeconds(1);

    private readonly NetworkVariable<PlayerInfoList> _players = new(new PlayerInfoList(), writePerm: NetworkVariableWritePermission.Owner);

    private SessionManager _sessionManager;

    // 세션 밖이거나 아직 받지 못했으면 null이다. 세션에 접속해 있으면 언제든 읽을 수 있다.
    public static PlayerRegistry Instance { get; private set; }

    // 목록이 바뀐 뒤 모든 기기에서 부른다. 구독하기 전에 있던 사람은 알리지 않으므로 먼저 GetPlayer로 읽는다.
    // Instance가 생기기 전에도 구독할 수 있다.
    public static event Action<PlayerEvent, PlayerInfo> PlayerChanged;

    // 목록의 항목 수. 끊긴 사람과 나간 사람도 세므로 지금 접속한 인원이 아니다.
    public int Count => _players.Value.Count;

    // 들어온 순서대로 0부터 Count - 1까지다.
    public PlayerInfo GetPlayer(int index)
    {
        return _players.Value[index];
    }

    // 지금 접속해 있는 사람만 찾는다.
    public bool TryGetPlayerByClientId(ulong clientId, out PlayerInfo player)
    {
        for (int i = 0; i < Count; i++)
        {
            PlayerInfo candidate = GetPlayer(i);

            if (candidate.ClientId == clientId && candidate.State == PlayerConnectionState.Connected)
            {
                player = candidate;
                return true;
            }
        }

        player = default;
        return false;
    }

    // 모르는 사람이거나 팀이 정해지지 않았으면 NoTeam이다. 끊기거나 나간 사람도 원래 팀을 돌려준다.
    public int GetTeam(FixedString64Bytes playerId)
    {
        int index = FindIndex(playerId);
        return index < 0 ? PlayerInfo.NoTeam : GetPlayer(index).TeamIndex;
    }

    // 짝이 없거나 나갔으면 null이다. 끊긴 짝은 돌려주므로 State로 구분한다.
    public PlayerInfo? GetPartner(FixedString64Bytes playerId)
    {
        int team = GetTeam(playerId);

        if (team == PlayerInfo.NoTeam)
        {
            return null;
        }

        for (int i = 0; i < Count; i++)
        {
            PlayerInfo candidate = GetPlayer(i);

            if (candidate.TeamIndex == team && candidate.PlayerId != playerId && candidate.State != PlayerConnectionState.Left)
            {
                return candidate;
            }
        }

        return null;
    }

    // 판정 담당만 부른다. 팀은 한 번만 정할 수 있다. 이미 같은 팀이면 true, 정할 수 없으면 오류를 남기고 false다.
    public bool AssignTeam(FixedString64Bytes playerId, int teamIndex)
    {
        int index = FindIndex(playerId);

        if (!HasAuthority || index < 0 || teamIndex < 0 || teamIndex >= TeamCount)
        {
            Debug.LogError($"팀을 정할 수 없습니다. 판정 담당: {HasAuthority}, 참가자: {playerId}, 팀: {teamIndex}", this);
            return false;
        }

        PlayerInfo player = GetPlayer(index);

        if (player.TeamIndex == teamIndex)
        {
            return true;
        }

        if (player.TeamIndex != PlayerInfo.NoTeam || player.State == PlayerConnectionState.Left || CountMembers(teamIndex) >= PlayersPerTeam)
        {
            Debug.LogError($"{player.Name}을(를) {teamIndex}번 팀에 넣을 수 없습니다. 지금 팀: {player.TeamIndex}, 상태: {player.State}, 그 팀의 인원: {CountMembers(teamIndex)}", this);
            return false;
        }

        player.TeamIndex = teamIndex;
        SetPlayer(index, player);
        return true;
    }

    // SessionManager가 세션에서 나가기 전에 부른다. 판정 담당이 처리했는지 확인하되 오래 기다리지 않는다.
    // 전달하지 못하면 다른 사람에게는 Disconnected로 남는다.
    public async UniTask AnnounceLeaveAsync()
    {
        using CancellationTokenSource timeoutCts = new();
        using IDisposable timeout = timeoutCts.CancelAfterSlim(LeaveNoticeTimeout, DelayType.UnscaledDeltaTime);

        LeaveRpc();
        await UniTask.WaitUntil(IsLeaveDelivered, cancellationToken: timeoutCts.Token).SuppressCancellationThrow();
    }

    public override void OnNetworkSpawn()
    {
        // 이미 있는 쪽이 팀 정보를 가지고 있으므로 바꾸지 않는다.
        if (Instance != null)
        {
            Debug.LogError("PlayerRegistry가 두 개 생겼습니다. 먼저 있던 것을 계속 씁니다.", this);
            return;
        }

        Instance = this;
        _sessionManager = GameBootstrap.Instance.SessionManager;
        _sessionManager.StateChanged += OnSessionStateChanged;
        _players.OnValueChanged += OnPlayersChanged;
        NetworkManager.OnConnectionEvent += OnConnectionEvent;
        TryRegister();
    }

    public override void OnNetworkDespawn()
    {
        if (Instance != this)
        {
            return;
        }

        _sessionManager.StateChanged -= OnSessionStateChanged;
        _players.OnValueChanged -= OnPlayersChanged;
        NetworkManager.OnConnectionEvent -= OnConnectionEvent;
        Instance = null;
    }

    protected override void OnOwnershipChanged(ulong previous, ulong current)
    {
        if (Instance != this)
        {
            return;
        }

        // 이전 판정 담당이 나간 것을 기록할 사람이 없었으므로 이어받은 쪽이 맞춘다.
        MarkMissingPlayers();
        // 판정 담당이 바뀌는 동안 보낸 등록 요청은 사라질 수 있다.
        TryRegister();
    }

    private void OnSessionStateChanged(SessionConnectionState state)
    {
        TryRegister();
    }

    private void OnConnectionEvent(NetworkManager networkManager, ConnectionEventData data)
    {
        if (data.EventType == ConnectionEvent.PeerDisconnected)
        {
            MarkMissingPlayers();
        }
    }

    // 접속해 있는데 내가 접속 중으로 등록되어 있지 않으면 등록을 요청한다.
    private void TryRegister()
    {
        if (_sessionManager.State != SessionConnectionState.Connected)
        {
            return;
        }

        FixedString64Bytes playerId = GameBootstrap.Instance.AuthService.PlayerId;
        int index = FindIndex(playerId);

        if (index >= 0 && GetPlayer(index).ClientId == NetworkManager.LocalClientId && GetPlayer(index).State == PlayerConnectionState.Connected)
        {
            return;
        }

        // 닉네임(#61)이 생기기 전까지 쓰는 이름이다.
        RegisterRpc(playerId, $"Player {GameBootstrap.DevelopmentPlayerNumber}");
    }

    // 판정 담당의 기기에서 처리한다. 누가 보냈는지는 인자로 받지 않고 NGO가 알려 준 값을 쓴다.
    [Rpc(SendTo.Authority)]
    private void RegisterRpc(FixedString64Bytes playerId, FixedString64Bytes playerName, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        // 판정 담당이 바뀐 뒤 늦게 왔거나, 보낸 사람이 이미 끊겼다.
        if (!HasAuthority || !NetworkManager.ConnectedClientsIds.Contains(clientId))
        {
            return;
        }

        MarkMissingPlayers();

        if (TryGetPlayerByClientId(clientId, out PlayerInfo registered))
        {
            if (registered.PlayerId != playerId)
            {
                Debug.LogWarning($"{registered.Name}의 연결이 다른 계정으로 등록을 요청해 거절했습니다.", this);
            }

            return;
        }

        PlayerInfo player = new()
        {
            PlayerId = playerId,
            Name = playerName,
            ClientId = clientId,
            TeamIndex = PlayerInfo.NoTeam,
            State = PlayerConnectionState.Connected
        };
        int index = FindIndex(playerId);

        if (index < 0)
        {
            SetPlayer(Count, player);
            return;
        }

        PlayerInfo previous = GetPlayer(index);

        // 기존 연결이 살아 있으면 바꾸지 않는다. 그 연결이 끊기면 요청한 쪽이 다시 등록한다.
        if (previous.State == PlayerConnectionState.Connected)
        {
            Debug.LogWarning($"{previous.Name}은(는) 이미 접속해 있어 새 연결의 등록을 거절했습니다.", this);
            return;
        }

        if (previous.State == PlayerConnectionState.Left && previous.ClientId == clientId)
        {
            return;
        }

        if (previous.State == PlayerConnectionState.Disconnected)
        {
            player.TeamIndex = previous.TeamIndex;
        }

        SetPlayer(index, player);
    }

    [Rpc(SendTo.Authority)]
    private void LeaveRpc(RpcParams rpcParams = default)
    {
        if (HasAuthority)
        {
            MarkLeft(rpcParams.Receive.SenderClientId);
        }
    }

    private void MarkLeft(ulong clientId)
    {
        for (int i = 0; i < Count; i++)
        {
            if (GetPlayer(i).ClientId == clientId)
            {
                SetState(i, PlayerConnectionState.Left);
            }
        }
    }

    // 판정 담당이면 접속이 끊긴 사람을 모두 Disconnected로 바꾼다.
    private void MarkMissingPlayers()
    {
        if (!HasAuthority)
        {
            return;
        }

        for (int i = 0; i < Count; i++)
        {
            if (GetPlayer(i).State == PlayerConnectionState.Connected && !NetworkManager.ConnectedClientsIds.Contains(GetPlayer(i).ClientId))
            {
                SetState(i, PlayerConnectionState.Disconnected);
            }
        }
    }

    private void SetPlayer(int index, PlayerInfo player)
    {
        _players.Value = _players.Value.With(index, player);
    }

    private void SetState(int index, PlayerConnectionState state)
    {
        PlayerInfo player = GetPlayer(index);

        // 같은 값을 다시 쓰면 모두에게 알림이 한 번 더 간다.
        if (player.State == state)
        {
            return;
        }

        player.State = state;
        SetPlayer(index, player);
    }

    private bool IsLeaveDelivered()
    {
        if (!IsSpawned)
        {
            return true;
        }

        // 기다리는 동안 내가 판정 담당이 되었을 수 있다. 판정 담당은 답해 줄 사람이 없어 보냈는지만 확인한다.
        if (HasAuthority)
        {
            MarkLeft(NetworkManager.LocalClientId);
            return !_players.IsDirty();
        }

        int index = FindIndex(GameBootstrap.Instance.AuthService.PlayerId);
        return index < 0 || GetPlayer(index).State == PlayerConnectionState.Left;
    }

    // 목록에서 사람을 지우지 않으므로 같은 순서끼리 비교한다.
    private void OnPlayersChanged(PlayerInfoList previousPlayers, PlayerInfoList players)
    {
        for (int i = 0; i < players.Count; i++)
        {
            PlayerInfo player = players[i];
            int previousTeam = PlayerInfo.NoTeam;

            if (i >= previousPlayers.Count)
            {
                PlayerChanged?.Invoke(PlayerEvent.Joined, player);
            }
            else
            {
                previousTeam = previousPlayers[i].TeamIndex;

                if (player.State != previousPlayers[i].State)
                {
                    PlayerChanged?.Invoke(GetStateEvent(previousPlayers[i].State, player.State), player);

                    // 내 이전 연결이 끊긴 것으로 기록되면 지금 연결로 다시 등록한다.
                    if (player.State == PlayerConnectionState.Disconnected && player.PlayerId == GameBootstrap.Instance.AuthService.PlayerId)
                    {
                        TryRegister();
                    }
                }
                else if (player.State == PlayerConnectionState.Connected && player.ClientId != previousPlayers[i].ClientId)
                {
                    // 끊김과 재등록이 거의 동시에 처리되면 마지막 값만 온다. 돌아온 것을 놓치지 않게 알린다.
                    PlayerChanged?.Invoke(PlayerEvent.Returned, player);
                }
            }

            if (player.TeamIndex != previousTeam && player.TeamIndex != PlayerInfo.NoTeam)
            {
                PlayerChanged?.Invoke(PlayerEvent.TeamAssigned, player);
            }
        }
    }

    private static PlayerEvent GetStateEvent(PlayerConnectionState previous, PlayerConnectionState current)
    {
        switch (current)
        {
            case PlayerConnectionState.Disconnected:
                return PlayerEvent.Disconnected;
            case PlayerConnectionState.Left:
                return PlayerEvent.Left;
            default:
                return previous == PlayerConnectionState.Left ? PlayerEvent.Joined : PlayerEvent.Returned;
        }
    }

    // 끊긴 사람은 자리를 지키고, 나간 사람의 자리는 빈다.
    private int CountMembers(int teamIndex)
    {
        int count = 0;

        for (int i = 0; i < Count; i++)
        {
            PlayerInfo player = GetPlayer(i);

            if (player.TeamIndex == teamIndex && player.State != PlayerConnectionState.Left)
            {
                count++;
            }
        }

        return count;
    }

    private int FindIndex(FixedString64Bytes playerId)
    {
        for (int i = 0; i < Count; i++)
        {
            if (GetPlayer(i).PlayerId == playerId)
            {
                return i;
            }
        }

        return -1;
    }
}
