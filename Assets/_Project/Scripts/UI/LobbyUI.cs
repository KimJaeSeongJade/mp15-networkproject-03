using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 로비 화면. 받은 값을 보여 주고 버튼이 눌렸다고 알린다. 방에 들어가거나 매칭하는 일은 직접 하지 않는다.
// PLAY, 방 만들기, 입장, 로그아웃을 알린 뒤에는 EndRequest나 ShowFailure를 부르거나 화면을 끌 때까지 다시 알리지 않는다.
// 로비에 들어오면 Start에서 SetSolo나 SetParty를 부른다. 그전에는 혼자인 것으로 보여 파티원도 PLAY를 누를 수 있다.
// 가운데는 비워 두어 씬에 선 캐릭터가 보이게 한다.
public class LobbyUI : MonoBehaviour
{
    private const string EmptyPartnerText = "짝 자리";
    private const float DisabledTextAlpha = 0.35f;

    [Header("내 정보")]
    [SerializeField] private TMP_Text _nicknameText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private Button _previousCharacterButton;
    [SerializeField] private Button _nextCharacterButton;
    [SerializeField] private TMP_Text _characterNameText;

    [Header("짝 자리")]
    [SerializeField] private TMP_Text _partnerNameText;
    [SerializeField] private Color _partnerTextColor = Color.white;
    [SerializeField] private Color _emptyPartnerTextColor = Color.gray;

    [Header("입장")]
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _createRoomButton;
    [SerializeField] private Button _roomListButton;
    [SerializeField] private TMP_InputField _joinCodeInput;
    [SerializeField] private Button _joinButton;
    [SerializeField] private TMP_Text _guideText;
    [SerializeField] private TMP_Text _messageText;

    [Header("나가기")]
    [SerializeField] private Button _logoutButton;
    [SerializeField] private Button _quitButton;

    private bool _isInParty;
    private bool _isPartyLeader;
    private bool _isWaiting;

    public event Action PlayClicked;
    public event Action CreateRoomClicked;
    public event Action RoomListClicked;
    // 방 조인코드. 파티 코드가 아니다.
    public event Action<string> JoinRequested;
    public event Action LogoutClicked;
    // 이전 캐릭터는 -1, 다음 캐릭터는 1
    public event Action<int> CharacterStepClicked;

    private void Awake()
    {
        UIText.ShowAsTyped(_nicknameText);
        UIText.ShowAsTyped(_partnerNameText);

        _previousCharacterButton.onClick.AddListener(OnPreviousCharacterClicked);
        _nextCharacterButton.onClick.AddListener(OnNextCharacterClicked);
        _playButton.onClick.AddListener(OnPlayClicked);
        _createRoomButton.onClick.AddListener(OnCreateRoomClicked);
        _roomListButton.onClick.AddListener(OnRoomListClicked);
        _joinCodeInput.onSubmit.AddListener(OnJoinCodeSubmitted);
        _joinButton.onClick.AddListener(SubmitJoinCode);
        _logoutButton.onClick.AddListener(OnLogoutClicked);
        _quitButton.onClick.AddListener(OnQuitClicked);
    }

    // 파티 상태와 이름은 꺼져 있는 동안 받은 값을 그대로 쓴다.
    private void OnEnable()
    {
        _joinCodeInput.text = string.Empty;
        EndRequest();
    }

    public void SetNickname(string nickname)
    {
        _nicknameText.text = nickname;
    }

    public void SetScore(int totalScore)
    {
        _scoreText.text = $"누적 점수 {totalScore:N0}";
    }

    public void SetCharacterName(string characterName)
    {
        _characterNameText.text = characterName;
    }

    // 파티가 없거나 없어졌을 때 부른다. 자동 매칭으로 만난 짝은 파티가 아니므로 로비로 돌아오면 이것을 부른다.
    public void SetSolo()
    {
        _isInParty = false;
        _isPartyLeader = false;
        ShowPartner(EmptyPartnerText, _emptyPartnerTextColor);
        RefreshButtons();
    }

    public void SetParty(string partnerName, bool isLeader)
    {
        _isInParty = true;
        _isPartyLeader = isLeader;
        ShowPartner(partnerName, _partnerTextColor);
        RefreshButtons();
    }

    // 요청을 취소했을 때처럼, 이유를 보여 주지 않고 버튼을 다시 켠다.
    public void EndRequest()
    {
        _messageText.text = string.Empty;
        SetWaiting(false);
    }

    public void ShowFailure(LobbyFailReason reason)
    {
        _messageText.text = GetFailText(reason);
        SetWaiting(false);
    }

    private void ShowPartner(string text, Color color)
    {
        _partnerNameText.text = text;
        _partnerNameText.color = color;
    }

    private void SetWaiting(bool isWaiting)
    {
        _isWaiting = isWaiting;
        RefreshButtons();
    }

    // 어떤 버튼을 누를 수 있는지는 여기서만 정한다 (docs/spec.md 2장).
    private void RefreshButtons()
    {
        bool canStart = !_isWaiting && (!_isInParty || _isPartyLeader);
        bool canChooseRoom = !_isWaiting && _isInParty && _isPartyLeader;

        SetEnabled(_playButton, canStart);
        SetEnabled(_createRoomButton, canStart);
        SetEnabled(_roomListButton, canChooseRoom);
        _joinCodeInput.interactable = canChooseRoom;
        SetEnabled(_joinButton, canChooseRoom);
        SetEnabled(_previousCharacterButton, !_isWaiting);
        SetEnabled(_nextCharacterButton, !_isWaiting);
        SetEnabled(_logoutButton, !_isWaiting);
        _guideText.text = GetGuide();
    }

    // 버튼 색만 흐려지면 켜진 버튼과 구분하기 어려워 글자도 함께 흐리게 한다.
    private static void SetEnabled(Button button, bool isEnabled)
    {
        button.interactable = isEnabled;
        button.GetComponentInChildren<TMP_Text>(true).alpha = isEnabled ? 1f : DisabledTextAlpha;
    }

    private string GetGuide()
    {
        if (_isWaiting)
        {
            return "처리 중입니다...";
        }

        if (!_isInParty)
        {
            return "방 목록과 조인코드는\n파티일 때 쓸 수 있습니다.";
        }

        return _isPartyLeader ? string.Empty : "파티장이 시작하면\n함께 들어갑니다.";
    }

    // 받은 쪽이 바로 실패를 알려도 풀리도록, 알리기 전에 막는다.
    private void BeginRequest()
    {
        _messageText.text = string.Empty;
        SetWaiting(true);
    }

    private void OnPlayClicked()
    {
        BeginRequest();
        PlayClicked?.Invoke();
    }

    private void OnCreateRoomClicked()
    {
        BeginRequest();
        CreateRoomClicked?.Invoke();
    }

    private void OnRoomListClicked()
    {
        // 누른 버튼이 선택된 채로 남으면, 방 목록이 위에 떠 있어도 Enter 키로 다시 눌린다.
        EventSystem.current.SetSelectedGameObject(null);
        RoomListClicked?.Invoke();
    }

    private void OnJoinCodeSubmitted(string text)
    {
        SubmitJoinCode();
    }

    private void SubmitJoinCode()
    {
        // 입력하는 동안 파티가 없어져 칸이 꺼질 때도 Enter가 들어올 수 있다.
        if (!_joinButton.interactable)
        {
            return;
        }

        string joinCode = _joinCodeInput.text;

        if (joinCode.Length == 0)
        {
            _messageText.text = "조인코드를 입력해 주세요.";
            _joinCodeInput.ActivateInputField();
            return;
        }

        BeginRequest();
        JoinRequested?.Invoke(joinCode);
    }

    private void OnLogoutClicked()
    {
        BeginRequest();
        LogoutClicked?.Invoke();
    }

    // Editor에서는 아무 일도 일어나지 않는다.
    private void OnQuitClicked()
    {
        Application.Quit();
    }

    private void OnPreviousCharacterClicked()
    {
        CharacterStepClicked?.Invoke(-1);
    }

    private void OnNextCharacterClicked()
    {
        CharacterStepClicked?.Invoke(1);
    }

    private static string GetFailText(LobbyFailReason reason)
    {
        switch (reason)
        {
            case LobbyFailReason.InvalidJoinCode:
                return "조인코드에 맞는 방이 없습니다.";
            case LobbyFailReason.NotEnoughSeats:
                return "방에 빈자리가 부족합니다.";
            case LobbyFailReason.ConnectionFailed:
                return "서버에 연결하지 못했습니다.\n인터넷 연결을 확인해 주세요.";
            default:
                return "요청을 처리하지 못했습니다.\n잠시 후 다시 시도해 주세요.";
        }
    }
}
