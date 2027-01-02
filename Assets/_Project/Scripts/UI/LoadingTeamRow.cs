using TMPro;
using UnityEngine;

// 로딩 화면의 팀 한 줄. 두 사람의 이름과 로딩 상태를 보여 준다.
public class LoadingTeamRow : MonoBehaviour
{
    [Tooltip("자리 순서대로 두 개")]
    [SerializeField] private TMP_Text[] _nameTexts;
    [Tooltip("자리 순서대로 두 개")]
    [SerializeField] private TMP_Text[] _stateTexts;
    [SerializeField] private Color _loadingColor = Color.gray;
    [SerializeField] private Color _completedColor = Color.green;
    [SerializeField] private Color _disconnectedColor = Color.red;

    private readonly string[] _playerNames = new string[LoadingUI.PlayersPerTeam];
    private readonly LoadingPlayerState[] _states = new LoadingPlayerState[LoadingUI.PlayersPerTeam];

    public int PlayerCount { get; private set; }
    public int CompletedCount { get; private set; }

    private void Awake()
    {
        foreach (TMP_Text nameText in _nameTexts)
        {
            UIText.ShowAsTyped(nameText);
        }

        Refresh();
    }

    public void SetPlayer(int seatIndex, string playerName, LoadingPlayerState state)
    {
        _playerNames[seatIndex] = playerName;
        _states[seatIndex] = state;
        Refresh();
    }

    public void ClearPlayer(int seatIndex)
    {
        SetPlayer(seatIndex, null, LoadingPlayerState.Loading);
    }

    // 경기에 없는 팀의 줄은 숨긴다.
    private void Refresh()
    {
        PlayerCount = 0;
        CompletedCount = 0;

        for (int i = 0; i < _playerNames.Length; i++)
        {
            bool hasPlayer = !string.IsNullOrEmpty(_playerNames[i]);

            _nameTexts[i].text = _playerNames[i];
            _stateTexts[i].text = hasPlayer ? GetStateText(_states[i]) : string.Empty;
            _stateTexts[i].color = GetStateColor(_states[i]);

            if (!hasPlayer)
            {
                continue;
            }

            PlayerCount++;

            if (_states[i] == LoadingPlayerState.Completed)
            {
                CompletedCount++;
            }
        }

        gameObject.SetActive(PlayerCount > 0);
    }

    private static string GetStateText(LoadingPlayerState state)
    {
        switch (state)
        {
            case LoadingPlayerState.Completed:
                return "완료";
            case LoadingPlayerState.Disconnected:
                return "연결 끊김";
            default:
                return "불러오는 중";
        }
    }

    private Color GetStateColor(LoadingPlayerState state)
    {
        switch (state)
        {
            case LoadingPlayerState.Completed:
                return _completedColor;
            case LoadingPlayerState.Disconnected:
                return _disconnectedColor;
            default:
                return _loadingColor;
        }
    }
}
