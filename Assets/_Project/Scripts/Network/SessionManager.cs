using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Multiplayer;
using UnityEngine;

// 네트워크 세션의 입장, 퇴장, 재접속과 연결 상태를 관리한다. 게임 단계는 GameFlowManager가 맡는다.
//
// 입장: 새 세션에 연결된 순간 돌아갈 세션으로 저장한다. 그 전의 기록은 이때 지우므로, 입장에 실패하거나 취소해도 돌아갈 기회는 남는다.
// 끊김: 서버의 참가 기록과 저장값을 그대로 둔다. ReconnectAsync로 돌아가거나 LeaveAsync로 포기한다.
// 퇴장: 참가 기록과 저장값을 지운다.
//
// UGS 로그인이 끝난 뒤, 메인 스레드에서만 쓴다.
public class SessionManager : IDisposable
{
    // 이 시간이 지나면 SDK에 취소를 요청한다. SDK가 정리를 마쳐야 끝나므로 실제로는 더 걸릴 수 있다.
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(30);

    private const int RoomMaxPlayers = 8;
    private const string SavedSessionKeyPrefix = "SavedSession-";

    private readonly CancellationTokenSource _lifetimeCts = new();

    // 연결이 끊겨도 나가거나 다시 들어갈 때까지 남겨 둔다.
    private ISession _session;
    private NetworkManager _networkManager;
    private int _networkStoppedFrame = -1;

    public SessionConnectionState State { get; private set; } = SessionConnectionState.Disconnected;

    // Connected일 때만 값이 있다.
    public ISession CurrentSession => State == SessionConnectionState.Connected ? _session : null;

    // 내 기기가 판정 담당(세션 오너)인지. 판정 담당은 서비스가 정하며, 나가면 남은 사람에게 넘어간다.
    // Connected가 아니면 항상 false다.
    public bool IsJudge { get; private set; }

    // State가 실제로 바뀔 때만 새 값을 알린다. 이때 IsJudge도 이미 새 값이다.
    public event Action<SessionConnectionState> StateChanged;

    // IsJudge가 실제로 바뀔 때만 새 값을 알린다. 이어받았으면 판정 담당의 네트워크 오브젝트는 이미 내 소유다.
    public event Action<bool> JudgeChanged;

    // 돌아갈 세션의 ID. 강제로 종료되어도 남도록 연결된 순간 PC에 저장한다. 계정마다 따로 두고, 없으면 빈 문자열이다.
    private static string SavedSessionId
    {
        get => PlayerPrefs.GetString(SavedSessionKeyPrefix + GameBootstrap.Instance.AuthService.PlayerId);
        set
        {
            PlayerPrefs.SetString(SavedSessionKeyPrefix + GameBootstrap.Instance.AuthService.PlayerId, value);
            PlayerPrefs.Save();
        }
    }

    // 같은 키를 쓰는 사람끼리 모이는 비공개 세션에 들어간다. 없으면 만든다. 연결이 끊겼던 세션이면 돌아간다.
    // NGO 연결까지 끝나면 돌아온다. 취소하면 OperationCanceledException, 시간을 넘기면 TimeoutException을 던진다.
    // 취소하거나 시간을 넘겨도 SDK가 늦은 입장을 되돌릴 때까지 Connecting으로 남는다.
    public async UniTask CreateOrJoinAsync(string sessionKey, int maxPlayers, CancellationToken cancellationToken)
    {
        SessionOptions options = new SessionOptions
        {
            MaxPlayers = maxPlayers,
            IsPrivate = true
        }.WithDistributedAuthorityNetwork();

        await ConnectAsync(token => RequestCreateOrJoinAsync(sessionKey, options, token), cancellationToken);
    }

    // 공개 방을 만들고 들어간다. 조인코드는 CurrentSession.Code로 읽는다.
    // 취소, 시간 초과, 실패는 CreateOrJoinAsync와 같은 예외로 알린다.
    public async UniTask CreateRoomAsync(string ownerName, CancellationToken cancellationToken)
    {
        SessionOptions options = new SessionOptions
        {
            Name = $"{ownerName} 님의 방",
            MaxPlayers = RoomMaxPlayers
        }.WithDistributedAuthorityNetwork();

        await ConnectAsync(async token => await MultiplayerService.Instance.CreateSessionAsync(options, token), cancellationToken);
    }

    // 조인코드의 방에 들어간다. 방이 없어도 새로 만들지 않는다. 연결이 끊겼던 방이면 돌아간다.
    // 틀린 코드와 꽉 찬 방은 결과로 돌려주고, 그 밖의 실패는 CreateOrJoinAsync와 같은 예외로 알린다.
    public async UniTask<JoinByCodeResult> JoinByCodeAsync(string code, CancellationToken cancellationToken)
    {
        JoinByCodeResult result = JoinByCodeResult.Joined;

        await ConnectAsync(async token =>
        {
            (ISession session, JoinByCodeResult joinResult) = await RequestJoinAsync(code, token);
            result = joinResult;
            return session;
        }, cancellationToken);

        return result;
    }

    // 연결이 끊겼거나 게임이 강제 종료된 뒤, 마지막에 있던 세션으로 돌아간다. 방이 잠겨 있어도 된다.
    // 서버에 참가 기록이 없거나 남은 사람이 없으면 false다. 직접 나간 세션에는 돌아갈 수 없다.
    // 취소, 시간 초과, 실패는 CreateOrJoinAsync와 같은 예외로 알린다. 참가 기록은 남으므로 다시 부를 수 있다.
    public async UniTask<bool> ReconnectAsync(CancellationToken cancellationToken)
    {
        // 저장된 세션이 없으면 상태를 바꾸지 않는다.
        if (State == SessionConnectionState.Disconnected && SavedSessionId == string.Empty)
        {
            return false;
        }

        return await ConnectAsync(RequestReconnectAsync, cancellationToken);
    }

    // 세션에서 나간다. 연결이 끊긴 뒤에 부르면 재접속을 포기하고 참가 기록을 지운다.
    // 실패하면 원인 예외를 던진다. 이때도 네트워크는 이미 끊겼으므로 Disconnected가 된다. 다시 부르면 기록을 지운다.
    public async UniTask LeaveAsync()
    {
        bool isConnected = State == SessionConnectionState.Connected;
        bool canGiveUp = State == SessionConnectionState.Disconnected && SavedSessionId != string.Empty;

        if (!isConnected && !canGiveUp)
        {
            return;
        }

        if (isConnected)
        {
            UnsubscribeNetwork();
        }

        SetState(SessionConnectionState.Disconnecting);

        try
        {
            if (isConnected)
            {
                await AnnounceLeaveAsync();
            }

            // 게임을 다시 켰거나 SDK가 먼저 정리했으면 SDK 세션이 없어 서버의 기록을 직접 지운다.
            if (_session != null && _session.IsMember)
            {
                await _session.LeaveAsync();
            }
            else
            {
                await SessionRecovery.RemoveMembershipAsync(SavedSessionId);
            }

            _session = null;
            SavedSessionId = string.Empty;
        }
        finally
        {
            SetState(SessionConnectionState.Disconnected);
        }
    }

    // 진행 중인 입장과 구독을 정리하고, 연결되어 있으면 나간다. 연결이 끊긴 뒤라면 다시 켜서 돌아올 수 있게 기록을 남긴다.
    public void Dispose()
    {
        StateChanged = null;
        JudgeChanged = null;

        if (_networkManager != null)
        {
            UnsubscribeNetwork();
        }

        // 게임을 끄면 Dispose보다 NGO가 먼저 멈출 수 있다. 같은 프레임에 멈췄으면 연결이 끊긴 것이 아니라 끄는 중이다.
        bool isLeaving = State == SessionConnectionState.Connected || _networkStoppedFrame == Time.frameCount;

        // 게임이 꺼질 때 SDK의 퇴장은 다음 프레임이 필요해 끝나지 못하므로 퇴장 요청만 바로 보낸다.
        // 빌드에서는 이 요청도 전달되지 않을 수 있다. 저장값은 남겨 두고 다음 접속에서 서버의 기록을 보고 정리한다.
        if (isLeaving && _session.IsMember)
        {
            LobbyService.Instance.RemovePlayerAsync(_session.Id, _session.CurrentPlayer.Id).AsUniTask().Forget();
        }

        _lifetimeCts.Cancel();
        _lifetimeCts.Dispose();
    }

    // 모든 입장과 재접속이 지나는 곳. 상태, 시간 제한, 저장을 맡고, 세션에 들어가는 방법만 requestAsync로 받는다.
    // requestAsync가 null을 돌려주면 들어갈 세션이 없다는 뜻이고 false로 끝난다.
    private async UniTask<bool> ConnectAsync(Func<CancellationToken, UniTask<ISession>> requestAsync, CancellationToken cancellationToken)
    {
        if (State != SessionConnectionState.Disconnected)
        {
            throw new InvalidOperationException($"지금은 세션에 들어갈 수 없습니다. 현재 상태: {State}");
        }

        using CancellationTokenSource requestCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetimeCts.Token);
        using IDisposable timeout = requestCts.CancelAfterSlim(ConnectTimeout, DelayType.UnscaledDeltaTime);

        SetState(SessionConnectionState.Connecting);

        try
        {
            requestCts.Token.ThrowIfCancellationRequested();

            // 끊긴 세션이 SDK에 남아 있으면 새 연결을 방해한다. 서버의 참가 기록은 지우지 않는다.
            await SessionRecovery.ReleaseLocalSessionAsync(_session, requestCts.Token);
            _session = await RequestSessionAsync(requestAsync, requestCts.Token);

            if (_session == null)
            {
                return false;
            }

            await WaitForNetworkAsync(requestCts.Token);
            await CompleteConnectAsync();
            return true;
        }
        catch (OperationCanceledException exception) when (requestCts.IsCancellationRequested
            && !cancellationToken.IsCancellationRequested && !_lifetimeCts.IsCancellationRequested)
        {
            throw new TimeoutException("세션 접속 시간이 초과되었습니다.", exception);
        }
        finally
        {
            // Connected까지 가지 못했다.
            if (State == SessionConnectionState.Connecting)
            {
                SetState(SessionConnectionState.Disconnected);
            }
        }
    }

    // 이미 보낸 요청은 취소되지 않아 실패가 늦게 올 수 있다. 그래도 취소로 끝내고 원인은 InnerException에 남긴다.
    private static async UniTask<ISession> RequestSessionAsync(Func<CancellationToken, UniTask<ISession>> requestAsync, CancellationToken cancellationToken)
    {
        try
        {
            return await requestAsync(cancellationToken);
        }
        catch (SessionException exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException("세션 접속을 취소했습니다.", exception, cancellationToken);
        }
    }

    private static async UniTask<ISession> RequestReconnectAsync(CancellationToken cancellationToken)
    {
        Lobby room = await SessionRecovery.FindRoomAsync(SavedSessionId, cancellationToken);
        ISession session = room == null ? null : await SessionRecovery.ReconnectAsync(room, cancellationToken);

        if (session == null)
        {
            SavedSessionId = string.Empty;
        }

        return session;
    }

    private static async UniTask<ISession> RequestCreateOrJoinAsync(string sessionKey, SessionOptions options, CancellationToken cancellationToken)
    {
        // 참가 기록이 남은 세션에는 새로 들어갈 수 없으므로 먼저 돌아가 본다.
        ISession session = sessionKey == SavedSessionId ? await RequestReconnectAsync(cancellationToken) : null;
        return session ?? await MultiplayerService.Instance.CreateOrJoinSessionAsync(sessionKey, options, cancellationToken);
    }

    // 틀린 코드와 꽉 찬 방이면 세션은 null이고 이유를 함께 돌려준다.
    private static async UniTask<(ISession, JoinByCodeResult)> RequestJoinAsync(string code, CancellationToken cancellationToken)
    {
        Lobby room = await SessionRecovery.FindRoomAsync(SavedSessionId, cancellationToken);

        // 참가 기록이 남은 방에는 새로 들어갈 수 없으므로 돌아간다. 혼자 남았던 방이면 기록을 지울 때 방도 없어진다.
        if (room != null && string.Equals(room.LobbyCode, code.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            ISession session = await SessionRecovery.ReconnectAsync(room, cancellationToken);
            return (session, session == null ? JoinByCodeResult.InvalidCode : JoinByCodeResult.Joined);
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return (await MultiplayerService.Instance.JoinSessionByCodeAsync(code, new JoinSessionOptions(), cancellationToken), JoinByCodeResult.Joined);
        }
        catch (SessionException exception) when (!cancellationToken.IsCancellationRequested && FindJoinFailure(exception).HasValue)
        {
            return (null, FindJoinFailure(exception).Value);
        }
    }

    // 먼저 온 사람이 네트워크를 준비하는 동안 들어가면, SDK는 NGO가 연결되기 전에 돌아온다. 연결될 때까지 기다린다.
    private async UniTask WaitForNetworkAsync(CancellationToken cancellationToken)
    {
        _networkManager = NetworkManager.Singleton;

        try
        {
            await UniTask.WaitUntil(() => _networkManager.IsConnectedClient, cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // 재접속이었으면 다시 시도할 수 있게 서버의 기록을 남기고, 새로 들어왔으면 나간다.
            if (_session.Id == SavedSessionId)
            {
                await SessionRecovery.ReleaseLocalSessionAsync(_session, CancellationToken.None);
            }
            else
            {
                await _session.LeaveAsync();
            }

            throw;
        }
    }

    private async UniTask CompleteConnectAsync()
    {
        string previousSessionId = SavedSessionId;
        bool hasPreviousSession = previousSessionId != string.Empty && previousSessionId != _session.Id;
        SavedSessionId = _session.Id;

        _networkManager.OnClientStopped += OnNetworkStopped;
        _networkManager.OnSessionOwnerPromoted += OnSessionOwnerPromoted;
        SetState(SessionConnectionState.Connected);

        if (!hasPreviousSession)
        {
            return;
        }

        // 새 세션에 들어왔으므로 이전 세션은 포기한다. 지우지 못해도 이미 연결되었으므로 오류를 기록만 한다.
        try
        {
            await SessionRecovery.RemoveMembershipAsync(previousSessionId);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    // 알리지 못해도 세션에서는 나가야 하므로 오류를 기록만 한다.
    private static async UniTask AnnounceLeaveAsync()
    {
        try
        {
            if (PlayerRegistry.Instance != null)
            {
                await PlayerRegistry.Instance.AnnounceLeaveAsync();
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    // 요청하지 않았는데 NGO가 멈춘 경우다. 돌아올 수 있게 참가 기록은 그대로 둔다.
    private void OnNetworkStopped(bool isHost)
    {
        _networkStoppedFrame = Time.frameCount;
        UnsubscribeNetwork();
        SetState(SessionConnectionState.Disconnected);
    }

    private void OnSessionOwnerPromoted(ulong sessionOwnerClientId)
    {
        if (UpdateJudge())
        {
            JudgeChanged?.Invoke(IsJudge);
        }
    }

    private void UnsubscribeNetwork()
    {
        _networkManager.OnClientStopped -= OnNetworkStopped;
        _networkManager.OnSessionOwnerPromoted -= OnSessionOwnerPromoted;
    }

    // 바뀌었으면 true다.
    private bool UpdateJudge()
    {
        bool isJudge = State == SessionConnectionState.Connected && _networkManager.LocalClient.IsSessionOwner;

        if (IsJudge == isJudge)
        {
            return false;
        }

        IsJudge = isJudge;
        return true;
    }

    // 조인코드와 관계없는 실패면 null이다.
    // SDK는 없는 방만 따로 알리고, 쓸 수 없는 코드와 꽉 찬 방은 Unknown으로 알려 메시지로 구분한다.
    // Multiplayer Services 2.6.0에서 확인한 문구이므로 패키지를 올리면 다시 확인한다.
    private static JoinByCodeResult? FindJoinFailure(SessionException exception)
    {
        switch (exception.Error)
        {
            case SessionError.SessionNotFound:
            case SessionError.InvalidParameter:
                return JoinByCodeResult.InvalidCode;
            case SessionError.Unknown when exception.Message.Contains("session is full"):
                return JoinByCodeResult.RoomFull;
            case SessionError.Unknown when exception.Message.Contains("contains an invalid character")
                || exception.Message.Contains("lobbyCode in body"):
                return JoinByCodeResult.InvalidCode;
            default:
                return null;
        }
    }

    private void SetState(SessionConnectionState state)
    {
        if (State == state)
        {
            return;
        }

        State = state;
        bool judgeChanged = UpdateJudge();
        StateChanged?.Invoke(state);

        if (judgeChanged)
        {
            JudgeChanged?.Invoke(IsJudge);
        }
    }
}
