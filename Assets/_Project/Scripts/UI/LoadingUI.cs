using TMPro;
using UnityEngine;

// 로딩 화면. 받은 값을 보여 주기만 한다. 시간을 재거나 취소를 정하지 않는다.
// 경기가 시작되면 부르는 쪽이 이 오브젝트를 끈다.
public class LoadingUI : MonoBehaviour
{
    public const int PlayersPerTeam = 2;

    private const string WaitingTitle = "경기 준비 중";
    private const string CountdownTitle = "곧 시작합니다";
    private const string CanceledTitle = "경기 시작이 취소되었습니다";

    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _completedCountText;
    [Tooltip("팀 순서대로 네 개")]
    [SerializeField] private LoadingTeamRow[] _teamRows;
    [Tooltip("남은 시간이나 취소된 이유")]
    [SerializeField] private TMP_Text _guideText;
    [SerializeField] private TMP_Text _countdownText;

    // teamIndex는 0부터 3, seatIndex는 0과 1. 완료 인원은 여기서 받은 상태로 센다.
    // 이름이 비면 빈 자리로 보고 인원에서 뺀다. 연결이 끊긴 사람은 지우지 말고 Disconnected로 넣는다.
    // 화면을 다시 쓸 때는 이전 사람이 남지 않게 빈 자리마다 ClearPlayer를 부른다.
    public void SetPlayer(int teamIndex, int seatIndex, string playerName, LoadingPlayerState state)
    {
        _teamRows[teamIndex].SetPlayer(seatIndex, playerName, state);
        RefreshCompletedCount();
    }

    public void ClearPlayer(int teamIndex, int seatIndex)
    {
        _teamRows[teamIndex].ClearPlayer(seatIndex);
        RefreshCompletedCount();
    }

    // 남은 시간이 바뀔 때마다 부른다.
    public void ShowWaiting(int remainingSeconds)
    {
        Show(WaitingTitle, $"남은 시간 {remainingSeconds}초", string.Empty);
    }

    // 3, 2, 1을 차례로 넣는다.
    public void ShowCountdown(int remainingSeconds)
    {
        Show(CountdownTitle, string.Empty, remainingSeconds.ToString());
    }

    // 나간 사람의 짝은 룸이 아니라 로비로 가므로, 어디로 가는지는 여기서 말하지 않는다.
    public void ShowCanceled(LoadingCancelReason reason)
    {
        Show(CanceledTitle, $"{GetCancelText(reason)}\n점수는 바뀌지 않습니다.", string.Empty);
    }

    private void Show(string title, string guide, string countdown)
    {
        _titleText.text = title;
        _guideText.text = guide;
        _countdownText.text = countdown;
    }

    private void RefreshCompletedCount()
    {
        int playerCount = 0;
        int completedCount = 0;

        foreach (LoadingTeamRow teamRow in _teamRows)
        {
            playerCount += teamRow.PlayerCount;
            completedCount += teamRow.CompletedCount;
        }

        _completedCountText.text = $"완료 {completedCount}/{playerCount}";
    }

    private static string GetCancelText(LoadingCancelReason reason)
    {
        switch (reason)
        {
            case LoadingCancelReason.PlayerLeft:
                return "나간 플레이어가 있습니다.";
            default:
                return "제한 시간 안에 모두 들어오지 못했습니다.";
        }
    }
}
