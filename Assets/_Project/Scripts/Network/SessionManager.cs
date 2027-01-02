using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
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

    // 연결이 끊겨도 나가거나 재접속할 때까지 남겨 둔다.
    private ISession _session;
    private NetworkManager _networkManager;

    // 서버에 내 참가 기록이 남아 있을 수 있는 세션. 직접 나가면 비운다.
    private string _memberSessionId;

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

    // 연결이 끊겼거나 게임이 강제 종료된 뒤, 서버에 남은 참가 기록으로 같은 세션에 돌아간다. 방이 잠겨 있어도 된다.
    // 참가 기록이 없거나 남은 사람이 없으면 false다. 직접 나간 세션에는 돌아갈 수 없다.
    // 취소, 시간 초과, 실패는 CreateOrJoinAsync와 같은 예외로 알린다. 참가 기록은 남으므로 다시 부를 수 있다.
    // NotSupportedException이면 다시 불러도 안 된다. 게임을 다시 켜서 부르거나 LeaveAsync로 포기한다.
    public async UniTask<bool> ReconnectAsync(CancellationToken cancellationToken)
    {
        bool canReturn = true;

        try
        {
            await ConnectAsync(async token =>
            {
                string sessionId = await FindReturnableSessionAsync(token);

                if (sessionId == null)
                {
                    canReturn = false;
                    throw new InvalidOperationException("돌아갈 세션이 없습니다.");
                }

                ReconnectSessionOptions options = new();

                // 게임을 끄지 않았으면 SDK가 이전 세션을 기억하고 있어 종류가 같아야 받아 준다.
                if (_session != null)
                {
                    options.Type = _session.Type;
                }

                await ReleaseDeadSessionAsync();
                return await MultiplayerService.Instance.ReconnectToSessionAsync(sessionId, options, token);
            }, cancellationToken, true);
        }
        catch (InvalidOperationException) when (!canReturn)
        {
            return false;
        }

        return true;
    }

    // 상태 변경, 시간 제한, 실패했을 때의 정리를 맡는다. 세션에 들어가는 방법만 enterSession으로 받는다.
    // keepMembership이 true면 이전 세션의 참가 기록을 지우지 않는다.
    private async UniTask ConnectAsync(Func<CancellationToken, UniTask<ISession>> enterSession, CancellationToken cancellationToken, bool keepMembership = false)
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
            // 끊긴 세션이나 퇴장에 실패한 세션이 남아 있으면 먼저 나간다. SDK가 같은 세션에 다시 들어가지 못하게 한다.
            if (!keepMembership)
            {
                await LeaveSdkSessionAsync();
                requestCts.Token.ThrowIfCancellationRequested();
            }

            _session = await enterSession(requestCts.Token);
            _memberSessionId = _session.Id;
            _networkManager = NetworkManager.Singleton;
            await WaitForNetworkAsync(keepMembership, requestCts.Token);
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

    // 세션에서 나간다. 연결이 끊긴 뒤에 부르면 재접속을 포기하고 참가 기록을 지운다.
    // 실패하면 원인 예외를 던진다. 이때도 네트워크는 이미 끊겼으므로 Disconnected가 된다.
    public async UniTask LeaveAsync()
    {
        bool isConnected = State == SessionConnectionState.Connected;

        if (!isConnected && (State != SessionConnectionState.Disconnected || _memberSessionId == null))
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
    private async UniTask WaitForNetworkAsync(bool keepMembership, CancellationToken cancellationToken)
    {
        try
        {
            await UniTask.WaitUntil(() => _networkManager.IsConnectedClient, cancellationToken: cancellationToken);
        }
        catch
        {
            // 취소, 시간 초과, Dispose로 그만두면 방금 들어간 세션에서 나간다. 재접속이면 다시 시도할 수 있게 남긴다.
            if (!keepMembership)
            {
                await LeaveSdkSessionAsync();
            }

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
        if (_session != null && _session.IsMember)
        {
            await _session.LeaveAsync();
        }
        else if (_memberSessionId != null)
        {
            await RemoveMembershipAsync(_memberSessionId);
        }

        _session = null;
        _memberSessionId = null;
    }

    // SDK가 세션을 먼저 정리했어도 서버에는 참가 기록이 남아 있을 수 있다. 추방되거나 세션이 삭제되어 이미 없으면 넘어간다.
    private static async UniTask RemoveMembershipAsync(string sessionId)
    {
        try
        {
            await LobbyService.Instance.RemovePlayerAsync(sessionId, AuthenticationService.Instance.PlayerId);
        }
        catch (LobbyServiceException exception) when (exception.Reason is LobbyExceptionReason.LobbyNotFound
            or LobbyExceptionReason.PlayerNotFound or LobbyExceptionReason.Forbidden)
        {
        }
    }

    // 서버에 내 참가 기록이 있고 다른 사람도 남아 있는 세션을 찾는다. 없으면 null이다.
    private async UniTask<string> FindReturnableSessionAsync(CancellationToken cancellationToken)
    {
        List<string> sessionIds = await MultiplayerService.Instance.GetJoinedSessionIdsAsync(cancellationToken);

        if (sessionIds.Count == 0)
        {
            return null;
        }

        string sessionId = sessionIds.Contains(_memberSessionId) ? _memberSessionId : sessionIds[0];
        string playerId = AuthenticationService.Instance.PlayerId;
        Lobby lobby = await LobbyService.Instance.GetLobbyAsync(sessionId);
        Player other = lobby.Players.Find(player => player.Id != playerId);

        if (other == null)
        {
            // 돌아가도 이어 줄 사람이 없다. 기록이 남으면 같은 방에 새로 들어가지 못하므로 지운다.
            await RemoveMembershipAsync(sessionId);
            return null;
        }

        // SDK는 세션 호스트로 돌아온 사람을 게임 네트워크에 연결하지 않는다. 그래서 호스트를 먼저 넘긴다.
        if (lobby.HostId == playerId)
        {
            await LobbyService.Instance.UpdateLobbyAsync(sessionId, new UpdateLobbyOptions { HostId = other.Id });
        }

        cancellationToken.ThrowIfCancellationRequested();
        _memberSessionId = sessionId;
        return sessionId;
    }

    // NGO만 멈추면 SDK는 세션이 연결되어 있다고 보고, 재접속을 요청해도 끊긴 세션을 그대로 돌려준다.
    // 참가 기록은 두고 기기 쪽만 정리하는 공개 함수가 없어, SDK가 재접속할 때 쓰는 내부 함수를 부른다.
    // SDK 내부 함수는 여기서만 부른다. Multiplayer Services 2.6.0에서 확인했으므로 패키지를 올리면 다시 확인한다.
    private async UniTask ReleaseDeadSessionAsync()
    {
        if (_session == null || _session.State != SessionState.Connected)
        {
            return;
        }

        MethodInfo release = _session.GetType().GetMethod("ReleaseLocalStateAsync", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);

        if (release == null || release.ReturnType != typeof(Task))
        {
            throw new NotSupportedException("SDK에서 ReleaseLocalStateAsync를 찾지 못했습니다. Multiplayer Services 버전이 바뀌었는지 확인하세요.");
        }

        await (Task)release.Invoke(_session, null);
    }

    // 요청하지 않았는데 NGO가 멈춘 경우다. 돌아올 수 있게 세션에는 남아 있는다.
    private void OnNetworkStopped(bool isHost)
    {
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
