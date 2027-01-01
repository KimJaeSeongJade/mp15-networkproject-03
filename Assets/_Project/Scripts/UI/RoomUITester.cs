using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// 개인 Test Scene에서 RoomUI의 모든 상태를 임시 값으로 본다. Room 씬에는 넣지 않는다.
// F1: 다음 상태, F2 또는 Esc: 커서 보이기와 숨기기, F3: 다음 알림, H: UI 숨기기와 보이기
// Editor는 Esc를 누르면 커서를 항상 풀어 준다. Editor에서 숨기는 동작은 F2로 확인한다.
public class RoomUITester : MonoBehaviour
{
    private const int StateCount = 10;

    private static readonly string[] PlayerNames = { "승원", "성원", "동휘", "승훈", "민트", "버섯", "두부", "라떼" };
    private static readonly string[] CharacterNames = { "캐릭터 1", "캐릭터 2", "캐릭터 3" };

    private static readonly string[] Notices =
    {
        "두부, 라떼 님이 들어왔습니다.",
        "새로운 호스트가 지정되었습니다. 호스트는 민트 님입니다.",
        "캐릭터를 바꿔 READY가 해제되었습니다.",
        "경기가 끝나 룸으로 돌아왔습니다. READY가 초기화되었습니다."
    };

    [SerializeField] private RoomUI _roomUI;
    [SerializeField, Range(0, StateCount - 1)] private int _stateIndex;
    [Tooltip("커서가 나오면 true. 테스트 캐릭터의 입력을 막는 데 쓴다. 없으면 비워 둔다")]
    [SerializeField] private UnityEvent<bool> _cursorVisibleChanged;

    private bool _isCursorVisible;
    private bool _isMyReady;
    private int _characterIndex;
    private int _noticeIndex;

    private void OnEnable()
    {
        _roomUI.ReadyClicked += OnReadyClicked;
        _roomUI.StartClicked += OnStartClicked;
        _roomUI.LeaveClicked += OnLeaveClicked;
        _roomUI.CharacterStepClicked += OnCharacterStepClicked;
    }

    private void OnDisable()
    {
        _roomUI.ReadyClicked -= OnReadyClicked;
        _roomUI.StartClicked -= OnStartClicked;
        _roomUI.LeaveClicked -= OnLeaveClicked;
        _roomUI.CharacterStepClicked -= OnCharacterStepClicked;
    }

    private void Start()
    {
        _roomUI.SetCharacterName(CharacterNames[_characterIndex]);
        SetCursorVisible(false);
        ShowState(_stateIndex);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame || keyboard.f2Key.wasPressedThisFrame)
        {
            SetCursorVisible(!_isCursorVisible);
        }

        if (keyboard.f1Key.wasPressedThisFrame)
        {
            ShowState((_stateIndex + 1) % StateCount);
        }

        if (keyboard.f3Key.wasPressedThisFrame)
        {
            _roomUI.ShowNotice(Notices[_noticeIndex]);
            _noticeIndex = (_noticeIndex + 1) % Notices.Length;
        }
    }

    private void ShowState(int stateIndex)
    {
        _stateIndex = stateIndex;
        _roomUI.SetPinnedNotice(null);

        switch (stateIndex)
        {
            case 0:
                Show("일반, 2팀, READY 전", false, 4, 2, StartBlockReason.NotEveryoneReady);
                break;
            case 1:
                Show("일반, 4팀, 모두 READY", false, 8, 8, StartBlockReason.None);
                break;
            case 2:
                Show("호스트, 2팀, 시작 가능", true, 4, 4, StartBlockReason.None);
                break;
            case 3:
                Show("호스트, 4팀, 시작 가능", true, 8, 8, StartBlockReason.None);
                break;
            case 4:
                Show("호스트, 팀 수 부족", true, 2, 2, StartBlockReason.NotEnoughTeams);
                break;
            case 5:
                Show("호스트, 팀 인원 부족", true, 7, 7, StartBlockReason.IncompleteTeam);
                break;
            case 6:
                Show("호스트, 라떼 연결 끊김", true, 8, 7, StartBlockReason.ConnectionLost);
                _roomUI.SetPlayer(3, 1, "라떼", RoomPlayerState.Disconnected, false);
                _roomUI.SetPinnedNotice("라떼 님의 연결이 끊겼습니다. 남은 시간 0:47");
                break;
            case 7:
                Show("호스트, READY 부족", true, 8, 7, StartBlockReason.NotEveryoneReady);
                break;
            case 8:
                Show("일반, 우리 팀만 있음, 태그를 넣은 닉네임", false, 2, 2, StartBlockReason.NotEnoughTeams);
                _roomUI.SetPlayer(0, 0, "<b>철\\n수", RoomPlayerState.Ready, true);
                break;
            default:
                Show("일반, 호스트가 민트로 바뀜, 긴 닉네임", false, 8, 8, StartBlockReason.None);
                _roomUI.SetPlayer(0, 0, "가나다라마바사아", RoomPlayerState.Ready, false);
                _roomUI.SetPlayer(0, 1, "아사바마라다나가", RoomPlayerState.Ready, false);
                _roomUI.SetPlayer(2, 0, "민트", RoomPlayerState.Ready, true);
                break;
        }
    }

    // 앞에서부터 readyCount명이 READY한 것으로 보여 준다. 일반 플레이어일 때 나는 마지막 사람이다.
    private void Show(string stateName, bool isHost, int playerCount, int readyCount, StartBlockReason reason)
    {
        for (int i = 0; i < PlayerNames.Length; i++)
        {
            int teamIndex = i / RoomUI.PlayersPerTeam;
            int seatIndex = i % RoomUI.PlayersPerTeam;

            if (i < playerCount)
            {
                _roomUI.SetPlayer(teamIndex, seatIndex, PlayerNames[i], GetReadyState(i < readyCount), i == 0);
            }
            else
            {
                _roomUI.ClearPlayer(teamIndex, seatIndex);
            }
        }

        int myIndex = isHost ? 0 : playerCount - 1;
        _isMyReady = myIndex < readyCount;

        _roomUI.SetRoomInfo("승원 님의 방", "AB12CD");
        _roomUI.SetMyTeam(myIndex / RoomUI.PlayersPerTeam);
        _roomUI.SetReadyCount(readyCount, playerCount);
        _roomUI.SetStartBlockReason(reason);
        _roomUI.SetIsHost(isHost);
        _roomUI.SetMyReady(_isMyReady);
        Debug.Log($"[RoomUITester] {stateName}");
    }

    private static RoomPlayerState GetReadyState(bool isReady)
    {
        return isReady ? RoomPlayerState.Ready : RoomPlayerState.NotReady;
    }

    private void SetCursorVisible(bool isVisible)
    {
        _isCursorVisible = isVisible;

        // 캐릭터를 끄면 점프 중에 공중에서 멈추므로 끄지 않고 입력만 막는다.
        _cursorVisibleChanged.Invoke(isVisible);

        Cursor.visible = isVisible;
        Cursor.lockState = isVisible ? CursorLockMode.None : CursorLockMode.Locked;
        _roomUI.SetCursorVisible(isVisible);
        Debug.Log(isVisible ? "[RoomUITester] 커서 보임" : "[RoomUITester] 커서 숨김");
    }

    private void OnReadyClicked()
    {
        _isMyReady = !_isMyReady;
        _roomUI.SetMyReady(_isMyReady);
        Debug.Log($"[RoomUITester] READY 버튼: {_isMyReady}");
    }

    private void OnStartClicked()
    {
        Debug.Log("[RoomUITester] 게임 시작 버튼");
    }

    private void OnLeaveClicked()
    {
        Debug.Log("[RoomUITester] 나가기 버튼");
    }

    private void OnCharacterStepClicked(int step)
    {
        _characterIndex = (_characterIndex + step + CharacterNames.Length) % CharacterNames.Length;
        _roomUI.SetCharacterName(CharacterNames[_characterIndex]);
    }
}
