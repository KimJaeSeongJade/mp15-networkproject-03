// 우리 게임이 받아들인 로그인 상태. SDK의 상태와 다를 수 있다.
// 취소한 뒤 SDK 로그인이 늦게 성공해도 SignedOut으로 남는다.
public enum AuthStatus
{
    SignedOut,
    SigningIn,
    SignedIn
}
