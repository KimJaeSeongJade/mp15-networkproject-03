// 로그인한 뒤 머무는 로비 단계. 인증이 풀리면 로그인 단계로 돌아간다.
public class MainLobbyState : GameFlowState
{
    private readonly IAuthService _authService;

    public MainLobbyState(IAuthService authService)
    {
        _authService = authService;
    }

    public override GameFlow Flow => GameFlow.MainLobby;

    public override void Enter()
    {
        _authService.StatusChanged += OnStatusChanged;

        // 들어오기 전에 이미 인증이 풀렸으면 이벤트가 다시 오지 않으므로 현재 값도 확인한다.
        OnStatusChanged(_authService.Status);
    }

    public override void Exit()
    {
        _authService.StatusChanged -= OnStatusChanged;
    }

    private void OnStatusChanged(AuthStatus status)
    {
        if (status != AuthStatus.SignedIn)
        {
            RequestTransition(GameFlow.Login);
        }
    }
}
