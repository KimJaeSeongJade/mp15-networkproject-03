using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;

// 개발용 상태 표시와 단축키. Editor와 Development 빌드에서만 동작한다.
// 프로젝트가 Input System만 쓰므로 OnGUI 버튼은 눌리지 않는다. 그래서 단축키로 조작한다.
public class DevSessionPanel : MonoBehaviour
{
    private const Key SignInKey = Key.F6;
    private const Key CancelKey = Key.F7;
    private const Key ConnectKey = Key.F8;
    private const Key LeaveKey = Key.F9;

    // F1~F12는 UI 시험용 화면이 쓰고 있어 겹치지 않는 글자 키를 쓴다.
    private const Key CreateRoomKey = Key.M;
    private const Key JoinRoomKey = Key.J;
    private const Key ReconnectKey = Key.K;

    private static readonly Rect PanelArea = new(10f, 10f, 420f, 460f);

    // 이 패널만 따로 배치하면 둘 다 null이고 로그인만 할 수 있다.
    private DevConnection _connection;
    private DevPlayerSpawner _spawner;
    private CancellationTokenSource _signInCts;
    private string _errorMessage;

    // 로그인이나 접속 요청이 진행 중이다. 같은 프레임에 두 키가 눌려도 겹치지 않게 키를 처리할 때마다 확인한다.
    private bool IsBusy => _signInCts != null || (_connection != null && _connection.IsConnecting);

    private void Awake()
    {
        enabled = Debug.isDebugBuild;
        _connection = GetComponentInParent<DevConnection>();
        _spawner = GetComponentInParent<DevPlayerSpawner>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard[SignInKey].wasPressedThisFrame && !IsBusy)
        {
            SignInAsync().Forget();
        }

        if (keyboard[CancelKey].wasPressedThisFrame)
        {
            _signInCts?.Cancel();
        }

        if (_connection != null)
        {
            HandleConnectionKeys(keyboard);
        }
    }

    private void OnDestroy()
    {
        _signInCts?.Cancel();
    }

    private void OnGUI()
    {
        GameBootstrap bootstrap = GameBootstrap.Instance;

        if (bootstrap == null || bootstrap.AuthService == null)
        {
            return;
        }

        GUILayout.BeginArea(PanelArea, GUI.skin.box);
        GUILayout.Label($"단계: {bootstrap.FlowManager?.Current?.ToString() ?? "게임 흐름 없음"}");
        GUILayout.Label($"로그인: {bootstrap.AuthService.Status}");
        GUILayout.Label($"PlayerId: {bootstrap.AuthService.PlayerId}");
        DrawSession(bootstrap.SessionManager);
        GUILayout.Label($"오류: {_errorMessage ?? (_connection != null ? _connection.ErrorMessage : null)}");
        GUILayout.Label($"[{SignInKey}] 로그인   [{CancelKey}] 취소" + (_connection != null ? $"   [{ConnectKey}] 접속   [{LeaveKey}] 나가기" : ""));

        if (_connection != null)
        {
            GUILayout.Label($"[{CreateRoomKey}] 방 만들기(코드 복사)   [{JoinRoomKey}] 복사한 코드로 입장   [{ReconnectKey}] 재접속");
        }

        GUILayout.EndArea();
    }

    private void HandleConnectionKeys(Keyboard keyboard)
    {
        if (keyboard[CancelKey].wasPressedThisFrame)
        {
            _connection.Cancel();
        }

        if (keyboard[ConnectKey].wasPressedThisFrame && !IsBusy)
        {
            _errorMessage = null;
            _connection.Connect();
        }

        if (keyboard[CreateRoomKey].wasPressedThisFrame && !IsBusy)
        {
            _errorMessage = null;
            _connection.CreateRoom();
        }

        if (keyboard[JoinRoomKey].wasPressedThisFrame && !IsBusy)
        {
            _errorMessage = null;
            _connection.JoinRoom(GUIUtility.systemCopyBuffer);
        }

        if (keyboard[ReconnectKey].wasPressedThisFrame && !IsBusy)
        {
            _errorMessage = null;
            _connection.Reconnect();
        }

        if (keyboard[LeaveKey].wasPressedThisFrame)
        {
            _connection.Leave();
        }
    }

    private void DrawSession(SessionManager sessionManager)
    {
        GUILayout.Label($"플레이어 번호: {GameBootstrap.DevelopmentPlayerNumber}" + (_spawner != null ? $"   슬롯: {_spawner.Slot}" : ""));
        GUILayout.Label($"세션: {sessionManager.State}");

        ISession session = sessionManager.CurrentSession;

        if (session != null)
        {
            GUILayout.Label($"인원: {session.PlayerCount}/{session.MaxPlayers}   ClientId: {NetworkManager.Singleton.LocalClientId}");
            GUILayout.Label($"세션 ID: {session.Id}");
            GUILayout.Label($"방: {session.Name}   조인코드: {session.Code}");
            GUILayout.Label($"판정 담당: {(sessionManager.IsJudge ? "나" : "다른 사람")}");
            DrawPlayers(PlayerRegistry.Instance);
        }
    }

    private static void DrawPlayers(PlayerRegistry registry)
    {
        if (registry == null)
        {
            GUILayout.Label("참가자 목록 없음");
            return;
        }

        for (int i = 0; i < registry.Count; i++)
        {
            PlayerInfo player = registry.GetPlayer(i);
            PlayerInfo? partner = registry.GetPartner(player.PlayerId);
            string team = player.TeamIndex == PlayerInfo.NoTeam ? "없음" : (player.TeamIndex + 1).ToString();
            GUILayout.Label($"{player.Name}({player.ClientId})   팀: {team}   짝: {(partner.HasValue ? partner.Value.Name.ToString() : "없음")}   {player.State}");
        }
    }

    private async UniTaskVoid SignInAsync()
    {
        _signInCts = new CancellationTokenSource();
        _errorMessage = null;

        try
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            await bootstrap.InitializeAsync();
            await bootstrap.AuthService.SignInAsync(_signInCts.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _errorMessage = exception.Message;
        }
        finally
        {
            _signInCts.Dispose();
            _signInCts = null;
        }
    }
}
