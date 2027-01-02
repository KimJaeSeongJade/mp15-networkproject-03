// 로그인이나 가입이 실패한 이유
public enum LoginFailReason
{
    Unknown,
    InvalidEmail,
    // 없는 이메일과 틀린 비밀번호를 Firebase가 구분해 주지 않을 수 있어 하나로 묶는다
    WrongEmailOrPassword,
    EmailAlreadyUsed,
    WeakPassword,
    ConnectionFailed
}
