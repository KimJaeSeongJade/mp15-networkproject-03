using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 로그인과 가입 화면. 입력을 검사해 요청을 알리고, 실패한 이유를 보여 준다. 로그인을 직접 하지 않는다.
// 요청을 알린 뒤에는 ShowFailure를 부르거나 화면을 끌 때까지 다시 보내지 않는다.
// 비밀번호는 로그에 남기지 않는다. 이벤트를 받는 쪽도 같다.
public class LoginUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _titleText;
    [Tooltip("Tab 키로 옮겨 가는 순서")]
    [SerializeField] private TMP_InputField[] _inputFields;
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private TMP_InputField _passwordConfirmInput;
    [SerializeField] private TMP_InputField _nicknameInput;
    [Tooltip("가입할 때만 켜는 묶음")]
    [SerializeField] private GameObject[] _signUpOnlyRows;
    [SerializeField] private TMP_Text _messageText;
    [SerializeField] private Button _submitButton;
    [SerializeField] private TMP_Text _submitButtonText;
    [SerializeField] private Button _switchModeButton;
    [SerializeField] private TMP_Text _switchModeButtonText;

    private bool _isSignUp;
    private bool _isWaiting;

    // 이메일, 비밀번호
    public event Action<string, string> SignInRequested;

    // 이메일, 비밀번호, 닉네임
    public event Action<string, string, string> SignUpRequested;

    private void Awake()
    {
        UIText.ShowAsTyped(_nicknameInput.textComponent);

        _submitButton.onClick.AddListener(Submit);
        _switchModeButton.onClick.AddListener(OnSwitchModeClicked);

        foreach (TMP_InputField inputField in _inputFields)
        {
            inputField.onSubmit.AddListener(OnInputSubmitted);
        }
    }

    // 로그아웃하고 돌아와도 앞 사람이 넣은 값이 남지 않게 한다.
    private void OnEnable()
    {
        _emailInput.text = string.Empty;
        SetWaiting(false);
        SetSignUp(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (!_isWaiting && keyboard != null && keyboard.tabKey.wasPressedThisFrame)
        {
            SelectNextInput(keyboard.shiftKey.isPressed ? -1 : 1);
        }
    }

    // 요청이 실패하거나 취소되면 부른다. 입력한 값은 남겨 두고 다시 보낼 수 있게 한다.
    public void ShowFailure(LoginFailReason reason)
    {
        SetWaiting(false);
        _messageText.text = GetFailText(reason);
    }

    private void OnInputSubmitted(string text)
    {
        Submit();
    }

    private void OnSwitchModeClicked()
    {
        SetSignUp(!_isSignUp);
    }

    private void Submit()
    {
        if (_isWaiting)
        {
            return;
        }

        string email = _emailInput.text.Trim();
        string password = _passwordInput.text;
        string nickname = _nicknameInput.text.Trim();

        if (!CheckSignInInputs(email, password) || (_isSignUp && !CheckSignUpInputs(password, nickname)))
        {
            return;
        }

        _messageText.text = string.Empty;

        // 받은 쪽이 바로 실패를 알려도 풀리도록, 알리기 전에 막는다.
        SetWaiting(true);

        if (_isSignUp)
        {
            SignUpRequested?.Invoke(email, password, nickname);
        }
        else
        {
            SignInRequested?.Invoke(email, password);
        }
    }

    private bool CheckSignInInputs(string email, string password)
    {
        if (email.Length == 0)
        {
            return Reject(_emailInput, "이메일을 입력해 주세요.");
        }

        if (!LoginInputRules.IsEmailValid(email))
        {
            return Reject(_emailInput, GetFailText(LoginFailReason.InvalidEmail));
        }

        if (password.Length == 0)
        {
            return Reject(_passwordInput, "비밀번호를 입력해 주세요.");
        }

        return true;
    }

    // 비밀번호 길이는 가입할 때만 본다. 나중에 기준을 올려도 이미 가입한 사람은 로그인할 수 있다.
    private bool CheckSignUpInputs(string password, string nickname)
    {
        if (!LoginInputRules.IsPasswordValid(password))
        {
            return Reject(_passwordInput, GetFailText(LoginFailReason.WeakPassword));
        }

        if (_passwordConfirmInput.text != password)
        {
            return Reject(_passwordConfirmInput, "비밀번호가 서로 다릅니다.");
        }

        if (LoginInputRules.HasInvisibleCharacter(nickname))
        {
            return Reject(_nicknameInput, "닉네임에 보이지 않는 글자가 있습니다.");
        }

        if (!LoginInputRules.IsNicknameLengthValid(nickname))
        {
            return Reject(_nicknameInput,
                $"닉네임은 {LoginInputRules.NicknameMinLength}~{LoginInputRules.NicknameMaxLength}자로 입력해 주세요.");
        }

        return true;
    }

    // 안내를 보여 주고 고칠 칸으로 옮긴다. 검사에서 바로 돌려줄 수 있게 항상 false를 돌려준다.
    private bool Reject(TMP_InputField inputField, string message)
    {
        _messageText.text = message;
        inputField.ActivateInputField();
        return false;
    }

    private void SetSignUp(bool isSignUp)
    {
        _isSignUp = isSignUp;
        _passwordInput.text = string.Empty;
        _passwordConfirmInput.text = string.Empty;
        _nicknameInput.text = string.Empty;
        _messageText.text = string.Empty;

        foreach (GameObject row in _signUpOnlyRows)
        {
            row.SetActive(isSignUp);
        }

        _titleText.text = isSignUp ? "회원가입" : "로그인";
        _switchModeButtonText.text = isSignUp ? "로그인으로 돌아가기" : "회원가입하기";
        RefreshSubmitText();
    }

    private void SetWaiting(bool isWaiting)
    {
        _isWaiting = isWaiting;
        _submitButton.interactable = !isWaiting;
        _switchModeButton.interactable = !isWaiting;

        foreach (TMP_InputField inputField in _inputFields)
        {
            inputField.interactable = !isWaiting;
        }

        RefreshSubmitText();
    }

    private void RefreshSubmitText()
    {
        string actionText = _isSignUp ? "가입" : "로그인";
        _submitButtonText.text = _isWaiting ? $"{actionText} 중..." : actionText;
    }

    // 꺼진 칸은 건너뛴다. 고른 칸이 없으면 첫 칸이나 마지막 칸으로 간다.
    private void SelectNextInput(int direction)
    {
        EventSystem eventSystem = EventSystem.current;

        // 공통 팝업이 떠 있으면 뒤의 입력칸으로 가지 않는다.
        if (eventSystem == null || (PopupUI.Instance != null && PopupUI.Instance.IsOpen))
        {
            return;
        }

        int count = _inputFields.Length;
        int index = Array.FindIndex(_inputFields, input => input.gameObject == eventSystem.currentSelectedGameObject);

        if (index < 0)
        {
            index = direction > 0 ? count - 1 : 0;
        }

        for (int i = 0; i < count; i++)
        {
            index = (index + direction + count) % count;

            if (_inputFields[index].isActiveAndEnabled)
            {
                _inputFields[index].ActivateInputField();
                return;
            }
        }
    }

    private static string GetFailText(LoginFailReason reason)
    {
        switch (reason)
        {
            case LoginFailReason.InvalidEmail:
                return "이메일 형식이 올바르지 않습니다.";
            case LoginFailReason.WrongEmailOrPassword:
                return "이메일이나 비밀번호가 맞지 않습니다.";
            case LoginFailReason.EmailAlreadyUsed:
                return "이미 가입한 이메일입니다.";
            case LoginFailReason.WeakPassword:
                return $"비밀번호는 {LoginInputRules.PasswordMinLength}자 이상으로 입력해 주세요.";
            case LoginFailReason.ConnectionFailed:
                return "서버에 연결하지 못했습니다. 인터넷 연결을 확인해 주세요.";
            default:
                return "요청을 처리하지 못했습니다. 잠시 후 다시 시도해 주세요.";
        }
    }
}
