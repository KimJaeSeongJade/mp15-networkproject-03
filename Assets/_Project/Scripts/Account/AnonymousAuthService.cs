using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Unity.Services.Authentication;

// 개발용 익명 로그인. 메인 스레드에서만 쓴다.
public class AnonymousAuthService : IAuthService
{
    private readonly CancellationTokenSource _lifetimeCts = new();

    private IAuthenticationService _sdk;
    private Task _sdkSignInTask;
    private bool _isDisposed;

    public AuthStatus Status { get; private set; } = AuthStatus.SignedOut;

    public string PlayerId => Status == AuthStatus.SignedIn ? _sdk.PlayerId : null;

    public event Action<AuthStatus> StatusChanged;

    public async UniTask<bool> SignInAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_isDisposed || Status != AuthStatus.SignedOut)
        {
            return false;
        }

        ConnectSdk();

        using CancellationTokenSource requestCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetimeCts.Token);
        bool isSignedIn = false;

        try
        {
            SetStatus(AuthStatus.SigningIn);
            await WaitForSdkSignInAsync(requestCts.Token);

            // SDK 성공과 취소가 겹치면 취소를 따른다.
            requestCts.Token.ThrowIfCancellationRequested();
            isSignedIn = true;
        }
        finally
        {
            // Dispose가 이미 상태를 정리했으면 늦게 끝난 요청이 다시 바꾸지 않는다.
            if (!_isDisposed)
            {
                SetStatus(isSignedIn ? AuthStatus.SignedIn : AuthStatus.SignedOut);
            }
        }

        return true;
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        Status = AuthStatus.SignedOut;
        StatusChanged = null;

        if (_sdk != null)
        {
            _sdk.Expired -= OnSdkExpired;
        }

        _lifetimeCts.Cancel();
        _lifetimeCts.Dispose();
    }

    // SDK 객체는 UGS 초기화 뒤에 생기므로 첫 로그인 때 연결한다. 초기화 전이면 SDK가 예외를 던진다.
    private void ConnectSdk()
    {
        if (_sdk != null)
        {
            return;
        }

        _sdk = AuthenticationService.Instance;
        _sdk.Expired += OnSdkExpired;
    }

    private async UniTask WaitForSdkSignInAsync(CancellationToken cancellationToken)
    {
        // 취소한 요청이 늦게 성공했으면 다시 부르지 않는다. 익명 로그인은 같은 프로필이면 같은 계정이다.
        if (_sdk.IsAuthorized)
        {
            return;
        }

        // SDK 로그인은 취소할 수 없고 진행 중에 다시 부르면 예외가 난다. 진행 중이면 이어서 기다린다.
        if (_sdkSignInTask == null || _sdkSignInTask.IsCompleted)
        {
            _sdkSignInTask = _sdk.SignInAnonymouslyAsync();
        }

        // 취소하면 기다리는 것만 끝나고 SDK 요청은 계속 진행된다.
        await _sdkSignInTask.AsUniTask().AttachExternalCancellation(cancellationToken);
    }

    private void OnSdkExpired()
    {
        // 취소한 뒤 늦게 성공한 로그인이 만료된 경우에는 이미 SignedOut이다.
        if (Status == AuthStatus.SignedIn)
        {
            SetStatus(AuthStatus.SignedOut);
        }
    }

    private void SetStatus(AuthStatus status)
    {
        if (Status == status)
        {
            return;
        }

        Status = status;
        StatusChanged?.Invoke(status);
    }
}
