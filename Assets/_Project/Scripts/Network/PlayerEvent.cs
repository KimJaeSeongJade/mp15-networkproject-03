// 참가자 목록에서 일어난 일. Returned는 끊겼던 사람이 같은 계정으로 다시 들어온 것이다.
public enum PlayerEvent
{
    Joined,
    Disconnected,
    Returned,
    Left,
    TeamAssigned
}
