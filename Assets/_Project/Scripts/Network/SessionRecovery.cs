using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Multiplayer;

// 연결이 끊긴 세션의 서버 참가 기록과 SDK 재접속 우회 처리를 모은다. 상태는 SessionManager가 가지고 여기에는 두지 않는다.
// 넘겨받은 세션만 다루고, 다른 세션의 참가 기록은 건드리지 않는다.
// Multiplayer Services 2.6.0에서 확인한 동작이므로 패키지를 올리면 다시 확인한다.
public static class SessionRecovery
{
    // 서버에 내 참가 기록이 있는 방을 돌려준다. 기록이 없으면 null이다. 조회만 하고 아무것도 바꾸지 않는다.
    public static async UniTask<Lobby> FindRoomAsync(string sessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(sessionId))
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Lobby room = await LobbyService.Instance.GetLobbyAsync(sessionId);
            return room.Players.Any(player => player.Id == AuthenticationService.Instance.PlayerId) ? room : null;
        }
        catch (LobbyServiceException exception) when (IsMembershipGone(exception))
        {
            return null;
        }
    }

    // FindRoomAsync로 찾은 방에 돌아간다. 나 혼자 남은 방이면 이어 줄 사람이 없으므로 참가 기록을 지우고 null을 돌려준다.
    // 실패하거나 취소해도 참가 기록은 남는다.
    public static async UniTask<ISession> ReconnectAsync(Lobby room, CancellationToken cancellationToken)
    {
        // 조회하는 동안 취소했으면 서버의 값을 바꾸지 않는다.
        cancellationToken.ThrowIfCancellationRequested();

        string playerId = AuthenticationService.Instance.PlayerId;
        Player other = room.Players.Find(player => player.Id != playerId);

        if (other == null)
        {
            await RemoveMembershipAsync(room.Id);
            return null;
        }

        // SDK는 세션 호스트로 돌아온 사람을 게임 네트워크에 연결하지 않는다. 그래서 호스트를 먼저 넘긴다.
        if (room.HostId == playerId)
        {
            await LobbyService.Instance.UpdateLobbyAsync(room.Id, new UpdateLobbyOptions { HostId = other.Id });
        }

        return await MultiplayerService.Instance.ReconnectToSessionAsync(room.Id, new ReconnectSessionOptions(), cancellationToken);
    }

    // 서버에서 내 참가 기록을 지운다. 만료되거나 추방되거나 세션이 삭제되어 이미 없으면 넘어간다.
    public static async UniTask RemoveMembershipAsync(string sessionId)
    {
        try
        {
            await LobbyService.Instance.RemovePlayerAsync(sessionId, AuthenticationService.Instance.PlayerId);
        }
        catch (LobbyServiceException exception) when (IsMembershipGone(exception))
        {
        }
    }

    // 끊긴 세션을 SDK에서 지운다. 서버의 참가 기록은 남긴다. 이미 정리된 세션이면 아무것도 하지 않는다.
    // NGO만 멈추면 SDK는 세션이 연결되어 있다고 보고, 재접속을 요청해도 끊긴 세션을 그대로 돌려준다.
    // 참가 기록을 남기고 정리하는 공개 함수가 없어, SDK가 전송 실패 때 쓰는 내부 함수를 부른다. 내부 함수는 여기서만 부른다.
    public static async UniTask ReleaseLocalSessionAsync(ISession session, CancellationToken cancellationToken)
    {
        if (session == null || session.State != SessionState.Connected)
        {
            return;
        }

        MethodInfo release = session.GetType().GetMethod("OnRemovedFromSession", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);

        if (release == null)
        {
            throw new NotSupportedException("SDK에서 OnRemovedFromSession을 찾지 못했습니다. Multiplayer Services 버전이 바뀌었는지 확인하세요.");
        }

        release.Invoke(session, null);

        // 정리는 SDK 안에서 비동기로 끝난다. 취소하면 기다리는 것만 그만둔다.
        await UniTask.WaitWhile(() => MultiplayerService.Instance.Sessions.Values.Contains(session), cancellationToken: cancellationToken);
    }

    private static bool IsMembershipGone(LobbyServiceException exception)
    {
        return exception.Reason is LobbyExceptionReason.LobbyNotFound or LobbyExceptionReason.PlayerNotFound or LobbyExceptionReason.Forbidden;
    }
}
