// 참가자의 연결 상태. Left는 나가겠다고 알린 경우에만 쓰고, 그 밖에 끊긴 경우는 모두 Disconnected다.
public enum PlayerConnectionState : byte
{
    Connected,
    Disconnected,
    Left
}
