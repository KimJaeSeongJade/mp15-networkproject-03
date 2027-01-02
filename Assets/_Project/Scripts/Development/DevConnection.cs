using System;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// 개발용 세션 접속. 익명 로그인부터 세션 입장까지 한 번에 요청한다. Editor와 Development 빌드에서만 동작한다.
// GameBootstrap과 같은 오브젝트에 붙인다.
public class DevConnection : MonoBehaviour
{
    private const string SessionKeyPrefix = "dev-";
    private const string JoinCodePattern = "^[A-Za-z0-9]{6}$";

    // 거의 동시에 들어가면 SDK가 참가자 순서를 다르게 기억해, 한 명이 나갈 때 남은 사람도 끊길 수 있다.
    // 근본 해결이 아닌 임시 우회책이다.
    private const float AutoConnectIntervalSeconds = 2f;

    [Tooltip("Play하면 자동으로 접속한다. 끄면 디버그 패널의 단축키로 접속한다.")]
    [SerializeField] private bool _autoConnect = true;

    [Tooltip("꺼도 자동 접속은 동작한다. 오류는 Console에 남는다.")]
    [SerializeField] private bool _showDebugPanel = true;

    [Tooltip("같은 키를 쓰는 사람끼리 모인다. 비우면 이 PC의 이 씬에서 실행한 사람끼리만 모인다.")]
    [SerializeField] private string _sessionKey;

    [Tooltip("세션의 최대 접속 인원. 세션을 처음 만든 사람의 값이 쓰인다.")]
    [Range(1, 8)]
    [SerializeField] private int _maxPlayers = 4;

    private CancellationTokenSource _requestCts;

    // 자동 접속이 차례를 기다리는 동안에도 true다.
    public bool IsConnecting => _requestCts != null;

    public string ErrorMessage { get; private set; }

    // 필요하면 로그인부터 한 뒤 세션에 들어간다. 이미 접속 중이거나 접속되어 있으면 아무것도 하지 않는다.
    public void Connect()
    {
        ConnectAsync(0f, EnterDevelopmentSessionAsync).Forget();
    }

    // 정식 게임과 같은 공개 방을 만든다. 같은 PC의 다른 플레이어가 바로 들어올 수 있게 조인코드를 클립보드에 복사한다.
    public void CreateRoom()
    {
        ConnectAsync(0f, CreateRoomAsync).Forget();
    }

    public void JoinRoom(string code)
    {
        ConnectAsync(0f, token => JoinRoomAsync(code, token)).Forget();
    }

    // 연결이 끊기거나 강제 종료된 뒤 같은 세션으로 돌아간다.
    public void Reconnect()
    {
        ConnectAsync(0f, ReconnectAsync).Forget();
    }

    // 접속 요청에서 진행 중인 단계를 취소한다.
    public void Cancel()
    {
        _requestCts?.Cancel();
    }

    public void Leave()
    {
        LeaveAsync().Forget();
    }

    private void Awake()
    {
        enabled = Debug.isDebugBuild;
    }

    private void Start()
    {
        // 중복으로 배치되어 곧 지워질 쪽은 접속하지 않는다.
        if (GetComponent<GameBootstrap>() != GameBootstrap.Instance)
        {
            return;
        }

        GetComponentInChildren<DevSessionPanel>(true).gameObject.SetActive(_showDebugPanel);

        if (_autoConnect)
        {
            ConnectAsync((GameBootstrap.DevelopmentPlayerNumber - 1) * AutoConnectIntervalSeconds, EnterDevelopmentSessionAsync).Forget();
        }
    }

    private void OnDestroy()
    {
        _requestCts?.Cancel();
    }

    private async UniTaskVoid ConnectAsync(float delaySeconds, Func<CancellationToken, UniTask> enterAsync)
    {
        GameBootstrap bootstrap = GameBootstrap.Instance;

        if (IsConnecting || bootstrap.SessionManager.State != SessionConnectionState.Disconnected)
        {
            return;
        }

        _requestCts = new CancellationTokenSource();
        CancellationToken token = _requestCts.Token;
        ErrorMessage = null;

        try
        {
            await UniTask.Delay(TimeSpan.FromSeconds(delaySeconds), DelayType.UnscaledDeltaTime, cancellationToken: token);
            await bootstrap.InitializeAsync();
            await bootstrap.AuthService.SignInAsync(token);
            await enterAsync(token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            ReportError(exception);
        }
        finally
        {
            _requestCts.Dispose();
            _requestCts = null;
        }
    }

    // 강제 종료된 뒤 다시 켰을 수 있으므로, 돌아갈 세션이 있으면 그곳으로 간다. 새로 들어가려면 먼저 나가기로 포기한다.
    private async UniTask EnterDevelopmentSessionAsync(CancellationToken cancellationToken)
    {
        SessionManager sessionManager = GameBootstrap.Instance.SessionManager;

        if (!await sessionManager.ReconnectAsync(cancellationToken))
        {
            await sessionManager.CreateOrJoinAsync(GetSessionId(), _maxPlayers, cancellationToken);
        }
    }

    private async UniTask CreateRoomAsync(CancellationToken cancellationToken)
    {
        SessionManager sessionManager = GameBootstrap.Instance.SessionManager;
        await sessionManager.CreateRoomAsync($"Player {GameBootstrap.DevelopmentPlayerNumber}", cancellationToken);
        GUIUtility.systemCopyBuffer = sessionManager.CurrentSession.Code;
    }

    private async UniTask JoinRoomAsync(string code, CancellationToken cancellationToken)
    {
        // 클립보드에 있던 비밀번호나 다른 글이 서버로 전송되지 않게 한다.
        if (!Regex.IsMatch(code.Trim(), JoinCodePattern))
        {
            ErrorMessage = "복사한 내용이 조인코드(영문과 숫자 6자리)가 아닙니다.";
            return;
        }

        JoinByCodeResult result = await GameBootstrap.Instance.SessionManager.JoinByCodeAsync(code, cancellationToken);

        if (result == JoinByCodeResult.InvalidCode)
        {
            ErrorMessage = "조인코드에 맞는 방이 없습니다.";
        }
        else if (result == JoinByCodeResult.RoomFull)
        {
            ErrorMessage = "방이 꽉 찼습니다.";
        }
    }

    private async UniTask ReconnectAsync(CancellationToken cancellationToken)
    {
        if (!await GameBootstrap.Instance.SessionManager.ReconnectAsync(cancellationToken))
        {
            ErrorMessage = "돌아갈 세션이 없습니다.";
        }
    }

    private async UniTaskVoid LeaveAsync()
    {
        try
        {
            await GameBootstrap.Instance.SessionManager.LeaveAsync();
        }
        catch (Exception exception)
        {
            ReportError(exception);
        }
    }

    // 한글이나 공백이 든 키도 쓸 수 있도록 해시로 바꾼다.
    private string GetSessionId()
    {
        string key = string.IsNullOrWhiteSpace(_sessionKey)
            ? SystemInfo.deviceUniqueIdentifier + SceneManager.GetActiveScene().path
            : _sessionKey.Trim();

        return SessionKeyPrefix + Hash128.Compute(key);
    }

    // 패널을 꺼도 원인을 볼 수 있도록 Console에도 남긴다.
    private void ReportError(Exception exception)
    {
        ErrorMessage = exception.Message;
        Debug.LogException(exception, this);
    }
}
