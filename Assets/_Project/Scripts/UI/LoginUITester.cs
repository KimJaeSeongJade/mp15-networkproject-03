using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 개인 Test Scene에서 LoginUI를 임시 결과로 본다. 실제 씬에는 넣지 않는다.
// F1: 다음 요청이 받을 결과 바꾸기(성공 → 실패 이유 차례대로), F2: 화면을 껐다 켜기
public class LoginUITester : MonoBehaviour
{
    private const int SuccessIndex = -1;
    private const float ResponseSeconds = 1.5f;

    [SerializeField] private LoginUI _loginUI;

    private LoginFailReason[] _failReasons;
    private int _resultIndex = SuccessIndex;
    private int _requestCount;

    private void Start()
    {
        _failReasons = (LoginFailReason[])Enum.GetValues(typeof(LoginFailReason));
        _loginUI.SignInRequested += OnSignInRequested;
        _loginUI.SignUpRequested += OnSignUpRequested;
    }

    private void OnDestroy()
    {
        if (_loginUI != null)
        {
            _loginUI.SignInRequested -= OnSignInRequested;
            _loginUI.SignUpRequested -= OnSignUpRequested;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f1Key.wasPressedThisFrame)
        {
            _resultIndex = _resultIndex + 1 < _failReasons.Length ? _resultIndex + 1 : SuccessIndex;
            Debug.Log($"[LoginUITester] 다음 결과: {GetResultName()}");
        }

        if (keyboard.f2Key.wasPressedThisFrame)
        {
            StopAllCoroutines();
            ReopenScreen();
        }
    }

    private void OnSignInRequested(string email, string password)
    {
        StartCoroutine(Respond("로그인"));
    }

    private void OnSignUpRequested(string email, string password, string nickname)
    {
        StartCoroutine(Respond($"가입(닉네임 {nickname})"));
    }

    private IEnumerator Respond(string requestName)
    {
        _requestCount++;
        Debug.Log($"[LoginUITester] {requestName} 요청 {_requestCount}번째");
        yield return new WaitForSecondsRealtime(ResponseSeconds);
        Debug.Log($"[LoginUITester] 결과: {GetResultName()}");

        if (_resultIndex != SuccessIndex)
        {
            _loginUI.ShowFailure(_failReasons[_resultIndex]);
            yield break;
        }

        // 실제로는 Lobby로 넘어간다. 여기서는 로그아웃하고 돌아온 것처럼 처음 상태로 연다.
        ReopenScreen();
    }

    private void ReopenScreen()
    {
        _loginUI.gameObject.SetActive(false);
        _loginUI.gameObject.SetActive(true);
    }

    private string GetResultName()
    {
        return _resultIndex == SuccessIndex ? "성공" : _failReasons[_resultIndex].ToString();
    }
}
