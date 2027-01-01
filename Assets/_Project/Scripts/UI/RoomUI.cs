using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 룸 화면. 받은 값을 보여 주고 버튼이 눌렸다고 알리기만 한다.
// 레디나 시작 같은 네트워크 값은 여기서 바꾸지 않는다. 값이 바뀌면 룸 쪽에서 Set 함수를 다시 부른다.
public class RoomUI : MonoBehaviour
{
    public const int PlayersPerTeam = 2;

    private const string CopyText = "복사";
    private const string CopiedText = "복사됨";
    private const string ReadyText = "READY (R)";
    private const string CancelReadyText = "READY 취소 (R)";
    private const string HideText = "UI 숨기기 (H)";
    private const string ShowText = "UI 보이기 (H)";
    private const float CopiedTextSeconds = 1.5f;

    [Header("방 정보")]
    [SerializeField] private TMP_Text _roomNameText;
    [SerializeField] private TMP_Text _joinCodeText;
    [SerializeField] private Button _copyButton;
    [SerializeField] private TMP_Text _copyButtonText;
    [SerializeField] private Button _leaveButton;

    [Header("참가 팀")]
    [SerializeField] private RoomTeamRow[] _teamRows;
    [SerializeField] private TMP_Text _readyCountText;

    [Header("레디와 시작")]
    [SerializeField] private TMP_Text _guideText;
    [SerializeField] private Button _readyButton;
    [SerializeField] private TMP_Text _readyButtonText;
    [SerializeField] private Button _startButton;
    [SerializeField] private TMP_Text _startButtonText;
    [SerializeField] private Color _startTextColor = Color.black;
    [SerializeField] private Color _blockedStartTextColor = Color.white;
    [SerializeField] private Color _readyButtonColor = Color.red;
    [SerializeField] private Color _cancelReadyButtonColor = Color.white;

    [Header("캐릭터 고르기")]
    [SerializeField] private Button _previousCharacterButton;
    [SerializeField] private Button _nextCharacterButton;
    [SerializeField] private TMP_Text _characterNameText;

    [Header("커서")]
    [Tooltip("커서가 숨은 동안 모든 버튼을 막는다")]
    [SerializeField] private CanvasGroup _canvasGroup;

    [Header("알림")]
    [Tooltip("UI를 숨겨도 보이도록 숨길 때 끄는 묶음 밖에 둔다")]
    [SerializeField] private GameObject _noticePanel;
    [SerializeField] private TMP_Text _noticeText;
    [Min(0.5f)]
    [SerializeField] private float _noticeSeconds = 4f;

    [Header("UI 숨기기")]
    [Tooltip("숨길 때 끄는 묶음. 안내 문구는 이 밖에 둔다")]
    [SerializeField] private GameObject _content;
    [SerializeField] private TMP_Text _hideHintText;
    // 내 화면만 바꾸는 키라 함께 쓰는 입력 파일에 넣지 않고 여기에 둔다.
    [SerializeField] private InputAction _toggleHideAction = new InputAction(binding: "<Keyboard>/h");

    private bool _isHost;
    private int _readyCount;
    private int _playerCount;
    private StartBlockReason _startBlockReason;
    private bool _hasStartBlockReason;
    private Coroutine _copiedTextRoutine;
    private string _pinnedNotice;
    private bool _isShowingTemporaryNotice;
    private float _noticeEndTime;

    public event Action ReadyClicked;
    public event Action StartClicked;
    public event Action LeaveClicked;
    // 이전 캐릭터는 -1, 다음 캐릭터는 1
    public event Action<int> CharacterStepClicked;

    private void Awake()
    {
        ShowAsTyped(_roomNameText);
        ShowAsTyped(_noticeText);

        _copyButton.onClick.AddListener(OnCopyClicked);
        _leaveButton.onClick.AddListener(OnLeaveClicked);
        _readyButton.onClick.AddListener(OnReadyClicked);
        _startButton.onClick.AddListener(OnStartClicked);
        _previousCharacterButton.onClick.AddListener(OnPreviousCharacterClicked);
        _nextCharacterButton.onClick.AddListener(OnNextCharacterClicked);
    }

    private void OnEnable()
    {
        SetHidden(false);
        RestoreNotice();
        _toggleHideAction.performed += OnToggleHide;
        _toggleHideAction.Enable();
    }

    private void OnDisable()
    {
        _toggleHideAction.performed -= OnToggleHide;
        _toggleHideAction.Disable();

        // 꺼지면 코루틴이 멈추므로 문구를 바로 되돌린다.
        _copiedTextRoutine = null;
        _copyButtonText.text = CopyText;

        // 보여 주던 알림은 지운다. 꺼져 있는 동안 받은 알림만 다시 켜질 때 보여 준다.
        _isShowingTemporaryNotice = false;
    }

    private void Update()
    {
        if (_isShowingTemporaryNotice && Time.unscaledTime >= _noticeEndTime)
        {
            ShowPinnedNotice();
        }
    }

    public void SetRoomInfo(string roomName, string joinCode)
    {
        _roomNameText.text = roomName;
        _joinCodeText.text = joinCode;
    }

    // teamIndex는 0부터 3, seatIndex는 0과 1
    public void SetPlayer(int teamIndex, int seatIndex, string playerName, RoomPlayerState state, bool isHost)
    {
        _teamRows[teamIndex].SetPlayer(seatIndex, playerName, state, isHost);
    }

    public void ClearPlayer(int teamIndex, int seatIndex)
    {
        _teamRows[teamIndex].ClearPlayer(seatIndex);
    }

    public void SetMyTeam(int teamIndex)
    {
        for (int i = 0; i < _teamRows.Length; i++)
        {
            _teamRows[i].SetMyTeam(i == teamIndex);
        }
    }

    // 닉네임이 들어가는 글자에 쓴다. <size> 태그나 \n을 넣어도 글자 그대로 보이게 한다.
    public static void ShowAsTyped(TMP_Text text)
    {
        text.richText = false;
        text.parseCtrlCharacters = false;
    }

    // 호스트도 레디 인원에 포함한 값을 넣는다.
    public void SetReadyCount(int readyCount, int playerCount)
    {
        _readyCount = readyCount;
        _playerCount = playerCount;
        _readyCountText.text = $"{readyCount}/{playerCount} READY";
        RefreshGuide();
        RefreshHideHint();
    }

    // 내가 호스트인지 넣는다. 팀 목록의 호스트 표시는 SetPlayer로 바꾼다.
    public void SetIsHost(bool isHost)
    {
        _isHost = isHost;
        _readyButton.gameObject.SetActive(!isHost);
        _startButton.gameObject.SetActive(isHost);
        RefreshGuide();
    }

    public void SetMyReady(bool isReady)
    {
        _readyButtonText.text = isReady ? CancelReadyText : ReadyText;
        _readyButton.image.color = isReady ? _cancelReadyButtonColor : _readyButtonColor;
    }

    // 호스트가 아닌 사람의 화면에도 같은 값을 넣는다.
    public void SetStartBlockReason(StartBlockReason reason)
    {
        _startBlockReason = reason;
        _hasStartBlockReason = true;
        bool canStart = reason == StartBlockReason.None;
        _startButton.interactable = canStart;
        _startButtonText.color = canStart ? _startTextColor : _blockedStartTextColor;
        RefreshGuide();
    }

    public void SetCharacterName(string characterName)
    {
        _characterNameText.text = characterName;
    }

    // 몇 초 뒤 사라지는 알림. 이미 떠 있으면 새 알림으로 바뀐다.
    public void ShowNotice(string message)
    {
        _isShowingTemporaryNotice = true;
        _noticeEndTime = Time.unscaledTime + _noticeSeconds;
        DisplayNotice(message);
    }

    // 상황이 끝날 때까지 계속 보이는 알림. 남은 시간이 바뀌면 다시 부르고, 끝나면 null을 넣는다.
    // 잠깐 뜨는 알림이 나오면 그것을 먼저 보여 주고 돌아온다.
    public void SetPinnedNotice(string message)
    {
        _pinnedNotice = message;

        if (!_isShowingTemporaryNotice)
        {
            DisplayNotice(message);
        }
    }

    // 커서를 보이고 숨기는 쪽에서 부른다. 이 화면은 커서를 직접 바꾸지 않는다.
    public void SetCursorVisible(bool isVisible)
    {
        // interactable을 끄면 평소에도 버튼이 꺼진 색으로 보이므로 클릭만 막는다.
        _canvasGroup.blocksRaycasts = isVisible;
    }

    private void OnToggleHide(InputAction.CallbackContext context)
    {
        SetHidden(_content.activeSelf);
    }

    // 숨긴 동안에도 Set 함수로 받은 값은 반영되어, 다시 보이면 최신 상태가 나온다.
    private void SetHidden(bool isHidden)
    {
        _content.SetActive(!isHidden);
        RefreshHideHint();
    }

    // 숨긴 동안에도 레디 인원은 보여 준다.
    private void RefreshHideHint()
    {
        _hideHintText.text = _content.activeSelf ? HideText : $"{_readyCountText.text}\n{ShowText}";
    }

    private void RestoreNotice()
    {
        if (_isShowingTemporaryNotice)
        {
            _noticeEndTime = Time.unscaledTime + _noticeSeconds;
            return;
        }

        ShowPinnedNotice();
    }

    private void ShowPinnedNotice()
    {
        _isShowingTemporaryNotice = false;
        DisplayNotice(_pinnedNotice);
    }

    private void DisplayNotice(string message)
    {
        _noticePanel.SetActive(!string.IsNullOrEmpty(message));
        _noticeText.text = message;
    }

    private void RefreshGuide()
    {
        _guideText.text = GetGuide();
    }

    // 시작할 수 없는 이유는 호스트와 일반 플레이어에게 똑같이 보여 준다.
    private string GetGuide()
    {
        // 룸 정보를 아직 다 받지 못했다.
        if (_playerCount == 0 || !_hasStartBlockReason)
        {
            return string.Empty;
        }

        switch (_startBlockReason)
        {
            case StartBlockReason.NotEnoughTeams:
                return "최소 2팀이 필요합니다.";
            case StartBlockReason.IncompleteTeam:
                return "모든 팀이 2명이어야 합니다.";
            case StartBlockReason.ConnectionLost:
                return "플레이어의 연결을 확인하고 있습니다.";
            case StartBlockReason.NotEveryoneReady:
                return GetNotReadyGuide();
            default:
                return _isHost ? "모두 준비했습니다." : "모두 준비했습니다.\n호스트의 시작을 기다립니다.";
        }
    }

    private string GetNotReadyGuide()
    {
        int notReadyCount = _playerCount - _readyCount;

        // 인원과 이유가 따로 도착해 잠깐 어긋난 상태다.
        if (notReadyCount <= 0)
        {
            return string.Empty;
        }

        return $"준비하지 않은 플레이어가 {notReadyCount}명 있습니다.";
    }

    private void OnCopyClicked()
    {
        GUIUtility.systemCopyBuffer = _joinCodeText.text;

        if (_copiedTextRoutine != null)
        {
            StopCoroutine(_copiedTextRoutine);
        }

        _copiedTextRoutine = StartCoroutine(ShowCopiedText());
    }

    private IEnumerator ShowCopiedText()
    {
        _copyButtonText.text = CopiedText;
        yield return new WaitForSecondsRealtime(CopiedTextSeconds);
        _copyButtonText.text = CopyText;
        _copiedTextRoutine = null;
    }

    private void OnLeaveClicked()
    {
        LeaveClicked?.Invoke();
    }

    private void OnReadyClicked()
    {
        ReadyClicked?.Invoke();
    }

    private void OnStartClicked()
    {
        StartClicked?.Invoke();
    }

    private void OnPreviousCharacterClicked()
    {
        CharacterStepClicked?.Invoke(-1);
    }

    private void OnNextCharacterClicked()
    {
        CharacterStepClicked?.Invoke(1);
    }
}
