// 로그인을 기다리는 단계. 로그인 실행과 취소는 화면이 IAuthService에 직접 요청한다.
public class LoginState : GameFlowState
{
    private readonly IAuthService _authService;

    public LoginState(IAuthService authService)
    {
        _authService = authService;
    }

    public override GameFlow Flow => GameFlow.Login;

    public override void Enter()
    {
        _authService.StatusChanged += OnStatusChanged;

        // 들어오기 전에 이미 로그인됐으면 이벤트가 다시 오지 않으므로 현재 값도 확인한다.
        OnStatusChanged(_authService.Status);
    }

    public override void Exit()
    {
        _authService.StatusChanged -= OnStatusChanged;
    }

    private void OnStatusChanged(AuthStatus status)
    {
        if (status == AuthStatus.SignedIn)
        {
            RequestTransition(GameFlow.MainLobby);
        }
    }
}
