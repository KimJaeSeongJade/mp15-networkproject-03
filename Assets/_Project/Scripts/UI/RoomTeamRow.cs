using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 룸 화면의 팀 한 줄. 두 사람의 이름과 상태를 보여 준다.
public class RoomTeamRow : MonoBehaviour
{
    private const string EmptySeatText = "빈 자리";

    [SerializeField] private Image _emblem;
    [SerializeField] private TMP_Text _namesText;
    [SerializeField] private GameObject _hostBadge;
    [SerializeField] private GameObject _myTeamHighlight;
    [Tooltip("자리 순서대로 두 개")]
    [SerializeField] private Image[] _stateMarks;
    [SerializeField] private Color _readyColor = Color.green;
    [SerializeField] private Color _notReadyColor = Color.gray;
    [SerializeField] private Color _disconnectedColor = Color.red;
    [SerializeField, Range(0f, 1f)] private float _emptyTeamAlpha = 0.35f;

    private readonly string[] _playerNames = new string[RoomUI.PlayersPerTeam];
    private readonly RoomPlayerState[] _states = new RoomPlayerState[RoomUI.PlayersPerTeam];
    private readonly bool[] _isHost = new bool[RoomUI.PlayersPerTeam];

    private void Awake()
    {
        // 닉네임에 <size> 같은 태그를 넣어도 글자 그대로 보이게 한다.
        _namesText.richText = false;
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
        bool hasFirst = !string.IsNullOrEmpty(_playerNames[0]);
        bool hasSecond = !string.IsNullOrEmpty(_playerNames[1]);
        bool isEmptyTeam = !hasFirst && !hasSecond;

        string firstName = hasFirst ? _playerNames[0] : EmptySeatText;
        string secondName = hasSecond ? _playerNames[1] : EmptySeatText;
        _namesText.text = isEmptyTeam ? EmptySeatText : $"{firstName}, {secondName}";

        _namesText.alpha = isEmptyTeam ? _emptyTeamAlpha : 1f;
        Color emblemColor = _emblem.color;
        emblemColor.a = isEmptyTeam ? _emptyTeamAlpha : 1f;
        _emblem.color = emblemColor;

        _hostBadge.SetActive(_isHost[0] || _isHost[1]);

        for (int i = 0; i < _stateMarks.Length; i++)
        {
            _stateMarks[i].gameObject.SetActive(!string.IsNullOrEmpty(_playerNames[i]));
            _stateMarks[i].color = GetStateColor(_states[i]);
        }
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
