using System;
using System.Threading;
using Cysharp.Threading.Tasks;

// 로그인 방식과 상관없이 게임이 쓰는 인증 계약. 만든 쪽(GameBootstrap)이 Dispose까지 맡는다.
public interface IAuthService : IDisposable
{
    AuthStatus Status { get; }

    // Unity Authentication의 플레이어 ID. SignedIn이 아니면 null이다.
    string PlayerId { get; }

    // Status가 실제로 바뀔 때만 새 값을 알린다.
    event Action<AuthStatus> StatusChanged;

    // 지금 가진 인증 수단으로 Unity Authentication에 로그인한다. UGS 초기화가 끝난 뒤에 부른다.
    // 로그인하면 true, 이미 로그인 중이거나 로그인되어 요청을 받지 않으면 false를 돌려준다.
    // 취소하면 OperationCanceledException, 실패하면 원인 예외를 던진다.
    UniTask<bool> SignInAsync(CancellationToken cancellationToken);
}
