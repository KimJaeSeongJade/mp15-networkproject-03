// 로비에서 보낸 요청이 실패한 이유
public enum LobbyFailReason
{
    Unknown,
    InvalidJoinCode,
    // 꽉 찼거나, 파티가 함께 들어갈 자리가 모자란다.
    NotEnoughSeats,
    ConnectionFailed
}
