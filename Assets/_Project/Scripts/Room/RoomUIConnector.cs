using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;

// 참가자 목록과 레디 상태를 룸 화면에 보여 주고, READY와 게임 시작 입력을 ReadyState에 전한다.
public class RoomUIConnector : MonoBehaviour
{
    private const int TeamCount = 4;

    [SerializeField] private RoomUI _roomUI;
    [SerializeField] private InputActionReference _readyAction;

    private void OnEnable()
    {
        PlayerRegistry.PlayerChanged += OnPlayerChanged;
        ReadyState.Changed += Refresh;
        PlayerCamera.CursorVisibleChanged += _roomUI.SetCursorVisible;
        _roomUI.ReadyClicked += ToggleReady;
        _roomUI.StartClicked += OnStartClicked;

        // 액션은 모두가 공유하는 에셋이므로 켜기만 하고 끄지 않는다.
        _readyAction.action.Enable();
        _readyAction.action.performed += OnReadyInput;
    }

    private void Start()
    {
        _roomUI.SetCursorVisible(PlayerCamera.IsCursorVisible);
        Refresh();
    }

    private void OnDisable()
    {
        PlayerRegistry.PlayerChanged -= OnPlayerChanged;
        ReadyState.Changed -= Refresh;
        PlayerCamera.CursorVisibleChanged -= _roomUI.SetCursorVisible;
        _roomUI.ReadyClicked -= ToggleReady;
        _roomUI.StartClicked -= OnStartClicked;
        _readyAction.action.performed -= OnReadyInput;
    }

    private void OnPlayerChanged(PlayerEvent playerEvent, PlayerInfo player)
    {
        Refresh();
    }

    private void OnReadyInput(InputAction.CallbackContext context)
    {
        ToggleReady();
    }

    // 호스트는 항상 레디라 동작하지 않는다.
    private void ToggleReady()
    {
        if (TryGetMe(out PlayerInfo me) && !ReadyState.Instance.IsRoomHost(me))
        {
            ReadyState.Instance.RequestReady(!ReadyState.Instance.IsReady(me));
        }
    }

    private void OnStartClicked()
    {
        if (ReadyState.Instance != null)
        {
            ReadyState.Instance.TryStart();
        }
    }

    private void Refresh()
    {
        if (!TryGetMe(out PlayerInfo me))
        {
            return;
        }

        PlayerRegistry registry = PlayerRegistry.Instance;
        ReadyState readyState = ReadyState.Instance;
        ISession session = GameBootstrap.Instance.SessionManager.CurrentSession;

        if (session != null)
        {
            _roomUI.SetRoomInfo(session.Name, session.Code);
        }

        for (int team = 0; team < TeamCount; team++)
        {
            RefreshTeam(registry, readyState, team);
        }

        RefreshReadyCount(registry, readyState);
        _roomUI.SetMyTeam(me.TeamIndex);
        _roomUI.SetIsHost(readyState.IsRoomHost(me));
        _roomUI.SetMyReady(readyState.IsReady(me));
        _roomUI.SetStartBlockReason(StartCondition.GetBlockReason(registry, readyState));
    }

    // 목록에서 앞에 있는 사람이 첫째 자리다. RoomSpawner의 자리 순서와 같다.
    private void RefreshTeam(PlayerRegistry registry, ReadyState readyState, int team)
    {
        int seat = 0;

        for (int i = 0; i < registry.Count; i++)
        {
            PlayerInfo player = registry.GetPlayer(i);

            if (player.TeamIndex == team && player.State != PlayerConnectionState.Left)
            {
                _roomUI.SetPlayer(team, seat, player.Name.ToString(), GetState(readyState, player), readyState.IsRoomHost(player));
                seat++;
            }
        }

        for (; seat < RoomUI.PlayersPerTeam; seat++)
        {
            _roomUI.ClearPlayer(team, seat);
        }
    }

    private void RefreshReadyCount(PlayerRegistry registry, ReadyState readyState)
    {
        int readyCount = 0;
        int playerCount = 0;

        for (int i = 0; i < registry.Count; i++)
        {
            PlayerInfo player = registry.GetPlayer(i);

            if (player.State == PlayerConnectionState.Left)
            {
                continue;
            }

            playerCount++;

            if (readyState.IsReady(player))
            {
                readyCount++;
            }
        }

        _roomUI.SetReadyCount(readyCount, playerCount);
    }

    private static RoomPlayerState GetState(ReadyState readyState, PlayerInfo player)
    {
        if (player.State == PlayerConnectionState.Disconnected)
        {
            return RoomPlayerState.Disconnected;
        }

        return readyState.IsReady(player) ? RoomPlayerState.Ready : RoomPlayerState.NotReady;
    }

    // 목록과 레디 상태를 모두 받기 전에는 false다.
    private static bool TryGetMe(out PlayerInfo me)
    {
        me = default;
        return ReadyState.Instance != null && PlayerRegistry.Instance != null
            && PlayerRegistry.Instance.TryGetPlayerByClientId(NetworkManager.Singleton.LocalClientId, out me);
    }
}
