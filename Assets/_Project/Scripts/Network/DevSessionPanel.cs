using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

// 개발용 상태 표시와 단축키. Editor와 Development 빌드에서만 동작한다.
// 프로젝트가 Input System만 쓰므로 OnGUI 버튼은 눌리지 않는다. 그래서 단축키로 조작한다.
public class DevSessionPanel : MonoBehaviour
{
    private const Key SignInKey = Key.F6;
    private const Key CancelKey = Key.F7;

    private static readonly Rect PanelArea = new(10f, 10f, 420f, 160f);

    private CancellationTokenSource _signInCts;
    private string _errorMessage;

    private void Awake()
    {
        enabled = Debug.isDebugBuild;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard[SignInKey].wasPressedThisFrame && _signInCts == null)
        {
            SignInAsync().Forget();
        }

        if (keyboard[CancelKey].wasPressedThisFrame)
        {
            _signInCts?.Cancel();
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
        GUILayout.Label($"오류: {_errorMessage}");
        GUILayout.Label($"[{SignInKey}] 로그인   [{CancelKey}] 취소");
        GUILayout.EndArea();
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
