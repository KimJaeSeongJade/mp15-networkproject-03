using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 개인 Test Scene에서 LoadingUI의 모든 상태를 임시 값으로 본다. 실제 씬에는 넣지 않는다.
// F6: 다음 상태. 마지막 상태 다음에는 화면을 끈다.
public class LoadingUITester : MonoBehaviour
{
    private const int StateCount = 7;
    private const int TeamCount = 4;
    private const int CountdownSeconds = 3;

    private static readonly string[] PlayerNames = { "승원", "성원", "동휘", "승훈", "민트", "버섯", "두부", "라떼" };
    private static readonly string[] LongNames = { "<b>민트</b>", "가나다라마바사아자차카타파하", "WWWWWWWWWWWWWWWW", "a\\nb" };

    [SerializeField] private LoadingUI _loadingUI;

    private int _stateIndex = -1;
    private Coroutine _countdownRoutine;

    private void Start()
    {
        _loadingUI.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
        {
            ShowNextState();
        }
    }

    private void ShowNextState()
    {
        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }

        _stateIndex++;
        _loadingUI.gameObject.SetActive(_stateIndex < StateCount);

        if (_stateIndex == StateCount)
        {
            _stateIndex = -1;
            return;
        }

        ShowState();
    }

    private void ShowState()
    {
        switch (_stateIndex)
        {
            case 0:
                SetPlayers(PlayerNames, 4, 1);
                _loadingUI.ShowWaiting(58);
                break;
            case 1:
                SetPlayers(PlayerNames, 8, 5);
                _loadingUI.ShowWaiting(41);
                break;
            case 2:
                SetPlayers(PlayerNames, 8, 7);
                _loadingUI.SetPlayer(3, 1, PlayerNames[7], LoadingPlayerState.Disconnected);
                _loadingUI.ShowWaiting(9);
                break;
            case 3:
                SetPlayers(PlayerNames, 8, 8);
                _countdownRoutine = StartCoroutine(CountDown());
                break;
            case 4:
                SetPlayers(PlayerNames, 8, 7);
                _loadingUI.ShowCanceled(LoadingCancelReason.TimedOut);
                break;
            case 5:
                SetPlayers(PlayerNames, 8, 8);
                _loadingUI.ClearPlayer(3, 1);
                _loadingUI.ShowCanceled(LoadingCancelReason.PlayerLeft);
                break;
            default:
                SetPlayers(LongNames, 4, 2);
                _loadingUI.ShowWaiting(30);
                break;
        }
    }

    private void SetPlayers(string[] playerNames, int playerCount, int completedCount)
    {
        for (int i = 0; i < TeamCount * LoadingUI.PlayersPerTeam; i++)
        {
            int teamIndex = i / LoadingUI.PlayersPerTeam;
            int seatIndex = i % LoadingUI.PlayersPerTeam;

            if (i >= playerCount)
            {
                _loadingUI.ClearPlayer(teamIndex, seatIndex);
                continue;
            }

            LoadingPlayerState state = i < completedCount ? LoadingPlayerState.Completed : LoadingPlayerState.Loading;
            _loadingUI.SetPlayer(teamIndex, seatIndex, playerNames[i], state);
        }
    }

    private IEnumerator CountDown()
    {
        for (int i = CountdownSeconds; i > 0; i--)
        {
            _loadingUI.ShowCountdown(i);
            yield return new WaitForSecondsRealtime(1f);
        }

        // 경기가 시작되면 화면이 꺼지는 것까지 본다.
        _loadingUI.gameObject.SetActive(false);
    }
}
