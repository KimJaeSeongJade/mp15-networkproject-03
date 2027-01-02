using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룸 화면의 팀 한 줄. 두 사람의 이름과 상태를 보여 준다.
public class RoomTeamRow : MonoBehaviour
{
    private const string EmptySeatText = "빈 자리";

    [SerializeField] private Image _emblem;
    [SerializeField] private GameObject _hostBadge;
    [SerializeField] private GameObject _myTeamHighlight;
    [Tooltip("자리 순서대로 두 개")]
    [SerializeField] private TMP_Text[] _nameTexts;
    [Tooltip("자리 순서대로 두 개")]
    [SerializeField] private Image[] _stateMarks;
    [SerializeField] private Color _readyColor = Color.green;
    [SerializeField] private Color _notReadyColor = Color.gray;
    [SerializeField] private Color _disconnectedColor = Color.red;
    [SerializeField, Range(0f, 1f)] private float _emptyAlpha = 0.35f;

    private readonly string[] _playerNames = new string[RoomUI.PlayersPerTeam];
    private readonly RoomPlayerState[] _states = new RoomPlayerState[RoomUI.PlayersPerTeam];
    private readonly bool[] _isHost = new bool[RoomUI.PlayersPerTeam];

    private void Awake()
    {
        foreach (TMP_Text nameText in _nameTexts)
        {
            UIText.ShowAsTyped(nameText);
        }
    }

    public void SetPlayer(int seatIndex, string playerName, RoomPlayerState state, bool isHost)
    {
        _playerNames[seatIndex] = playerName;
        _states[seatIndex] = state;
        _isHost[seatIndex] = isHost;
        Refresh();
    }

    public void ClearPlayer(int seatIndex)
    {
        SetPlayer(seatIndex, null, RoomPlayerState.NotReady, false);
    }

    public void SetMyTeam(bool isMyTeam)
    {
        _myTeamHighlight.SetActive(isMyTeam);
    }

    private void Refresh()
    {
        bool isEmptyTeam = true;

        for (int i = 0; i < _playerNames.Length; i++)
        {
            bool hasPlayer = !string.IsNullOrEmpty(_playerNames[i]);
            isEmptyTeam &= !hasPlayer;

            _nameTexts[i].text = hasPlayer ? _playerNames[i] : EmptySeatText;
            _nameTexts[i].alpha = hasPlayer ? 1f : _emptyAlpha;
            _stateMarks[i].gameObject.SetActive(hasPlayer);
            _stateMarks[i].color = GetStateColor(_states[i]);
        }

        Color emblemColor = _emblem.color;
        emblemColor.a = isEmptyTeam ? _emptyAlpha : 1f;
        _emblem.color = emblemColor;

        _hostBadge.SetActive(_isHost[0] || _isHost[1]);
    }

    private Color GetStateColor(RoomPlayerState state)
    {
        switch (state)
        {
            case RoomPlayerState.Ready:
                return _readyColor;
            case RoomPlayerState.Disconnected:
                return _disconnectedColor;
            default:
                return _notReadyColor;
        }
    }
}
