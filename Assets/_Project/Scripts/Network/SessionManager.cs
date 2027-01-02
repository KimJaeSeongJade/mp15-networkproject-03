using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Lobbies;
using Unity.Services.Multiplayer;
using UnityEngine;

// 네트워크 세션의 입장, 퇴장과 연결 상태를 관리한다. 게임 단계는 GameFlowManager가 맡는다.
// UGS 로그인이 끝난 뒤, 메인 스레드에서만 쓴다.
public class SessionManager : IDisposable
{
    // 이 시간이 지나면 SDK에 취소를 요청한다. SDK가 정리를 마쳐야 끝나므로 실제로는 더 걸릴 수 있다.
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(30);

    private const int RoomMaxPlayers = 8;

    private readonly CancellationTokenSource _lifetimeCts = new();

    private ISession _session;
    private NetworkManager _networkManager;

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

    // 같은 키를 쓰는 사람끼리 모이는 비공개 세션에 들어간다. 없으면 만든다.
    // NGO 연결까지 끝나면 돌아온다. 취소하면 OperationCanceledException, 시간을 넘기면 TimeoutException을 던진다.
    // 취소하거나 시간을 넘겨도 SDK가 늦은 입장을 되돌릴 때까지 Connecting으로 남는다.
    public async UniTask CreateOrJoinAsync(string sessionKey, int maxPlayers, CancellationToken cancellationToken)
    {
        SessionOptions options = new SessionOptions
        {
            MaxPlayers = maxPlayers,
            IsPrivate = true
        }.WithDistributedAuthorityNetwork();

        await ConnectAsync(
            async token => await MultiplayerService.Instance.CreateOrJoinSessionAsync(sessionKey, options, token),
            cancellationToken);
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

        await ConnectAsync(async token =>
        {
            try
            {
                return await MultiplayerService.Instance.CreateSessionAsync(options, token);
            }
            catch (SessionException) when (token.IsCancellationRequested)
            {
                throw new OperationCanceledException(token);
            }
        }, cancellationToken);
    }

    // 조인코드의 방에 들어간다. 방이 없어도 새로 만들지 않는다.
    // 틀린 코드와 꽉 찬 방은 결과로 돌려주고, 그 밖의 실패는 CreateOrJoinAsync와 같은 예외로 알린다.
    public async UniTask<JoinByCodeResult> JoinByCodeAsync(string code, CancellationToken cancellationToken)
    {
        JoinByCodeResult? failure = null;

        try
        {
            await ConnectAsync(async token =>
            {
                try
                {
                    return await MultiplayerService.Instance.JoinSessionByCodeAsync(code, new JoinSessionOptions(), token);
                }
                catch (SessionException) when (token.IsCancellationRequested)
                {
                    // 이미 보낸 입장 요청은 취소되지 않아 실패가 늦게 올 수 있다. 그래도 취소로 끝낸다.
                    throw new OperationCanceledException(token);
                }
                catch (SessionException exception)
                {
                    failure = FindJoinFailure(exception);
                    throw;
                }
            }, cancellationToken);
        }
        catch (SessionException) when (failure.HasValue)
        {
            return failure.Value;
        }

        return JoinByCodeResult.Joined;
    }

    // 상태 변경, 시간 제한, 실패했을 때의 정리를 맡는다. 세션에 들어가는 방법만 enterSession으로 받는다.
    private async UniTask ConnectAsync(Func<CancellationToken, UniTask<ISession>> enterSession, CancellationToken cancellationToken)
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
            // 지난번 퇴장이 실패했으면 먼저 정리한다. 남아 있으면 SDK가 같은 세션에 다시 들어가지 못하게 한다.
            await LeaveSdkSessionAsync();
            requestCts.Token.ThrowIfCancellationRequested();

            _session = await enterSession(requestCts.Token);
            _networkManager = NetworkManager.Singleton;
            await WaitForNetworkAsync(requestCts.Token);
        }
        catch (OperationCanceledException) when (requestCts.IsCancellationRequested
            && !cancellationToken.IsCancellationRequested && !_lifetimeCts.IsCancellationRequested)
        {
            SetState(SessionConnectionState.Disconnected);
            throw new TimeoutException("세션 접속 시간이 초과되었습니다.");
        }
        catch
        {
            SetState(SessionConnectionState.Disconnected);
            throw;
        }

        _networkManager.OnClientStopped += OnNetworkStopped;
        _networkManager.OnSessionOwnerPromoted += OnSessionOwnerPromoted;
        SetState(SessionConnectionState.Connected);
    }

    // 세션에서 나간다. 연결되어 있지 않으면 아무것도 하지 않는다.
    // 실패하면 원인 예외를 던진다. 이때도 네트워크는 이미 끊겼으므로 Disconnected가 된다.
    public UniTask LeaveAsync()
    {
        return LeaveAsync(true);
    }

    // announce가 true면 다른 사람에게 직접 나간다고 알린 뒤 나간다.
    private async UniTask LeaveAsync(bool announce)
    {
        if (State != SessionConnectionState.Connected)
        {
            return;
        }

        UnsubscribeNetwork();
        SetState(SessionConnectionState.Disconnecting);

        try
        {
            if (announce)
            {
                await AnnounceLeaveAsync();
            }

            await LeaveSdkSessionAsync();
        }
        finally
        {
            SetState(SessionConnectionState.Disconnected);
        }
    }

    // 진행 중인 입장과 구독을 정리하고, 세션에 남아 있으면 나간다.
    public void Dispose()
    {
        StateChanged = null;
        JudgeChanged = null;

        if (_networkManager != null)
        {
            UnsubscribeNetwork();
        }

        // 게임이 꺼질 때 SDK의 퇴장은 다음 프레임이 필요해 끝나지 못한다. 그러면 서버에 참가 기록이 남아
        // 다시 실행했을 때 같은 세션에 들어갈 수 없다. 그래서 퇴장 요청만 바로 보낸다.
        if (_session != null && _session.IsMember)
        {
            LobbyService.Instance.RemovePlayerAsync(_session.Id, _session.CurrentPlayer.Id).AsUniTask().Forget();
        }

        _lifetimeCts.Cancel();
        _lifetimeCts.Dispose();
    }

    // 먼저 온 사람이 네트워크를 준비하는 동안 들어가면, SDK는 NGO가 연결되기 전에 돌아온다. 연결될 때까지 기다린다.
    private async UniTask WaitForNetworkAsync(CancellationToken cancellationToken)
    {
        try
        {
            await UniTask.WaitUntil(() => _networkManager.IsConnectedClient, cancellationToken: cancellationToken);
        }
        catch
        {
            // 취소, 시간 초과, Dispose로 그만두면 방금 들어간 세션에서 나간다.
            await LeaveSdkSessionAsync();
            throw;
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

    private async UniTask LeaveSdkSessionAsync()
    {
        // 추방되거나 세션이 삭제되면 이미 참가자가 아니다. 이때 나가기를 부르면 SDK가 예외를 던진다.
        if (_session != null && _session.IsMember)
        {
            await _session.LeaveAsync();
        }

        _session = null;
    }

    // 요청하지 않았는데 NGO가 멈춘 경우다. 세션에는 아직 남아 있을 수 있어 함께 나간다.
    private void OnNetworkStopped(bool isHost)
    {
        LeaveAsync(false).Forget();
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
