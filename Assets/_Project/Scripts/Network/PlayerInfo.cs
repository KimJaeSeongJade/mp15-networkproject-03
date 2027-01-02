using System;
using Unity.Collections;
using Unity.Netcode;

// 참가자 한 명의 정보. PlayerRegistry의 목록에 담겨 모든 기기에 전달된다.
public struct PlayerInfo : INetworkSerializable, IEquatable<PlayerInfo>
{
    public const int NoTeam = -1;

    // Unity Authentication의 계정 ID. 다시 접속해도 같으므로 사람을 구분할 때 쓴다.
    public FixedString64Bytes PlayerId;

    public FixedString64Bytes Name;

    // 지금 연결의 번호. 다시 접속하면 바뀐다.
    public ulong ClientId;

    // 0부터 센다. 정해지지 않았으면 NoTeam이다.
    public int TeamIndex;

    public PlayerConnectionState State;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref PlayerId);
        serializer.SerializeValue(ref Name);
        serializer.SerializeValue(ref ClientId);
        serializer.SerializeValue(ref TeamIndex);
        serializer.SerializeValue(ref State);
    }

    public bool Equals(PlayerInfo other)
    {
        return PlayerId == other.PlayerId && Name == other.Name && ClientId == other.ClientId
            && TeamIndex == other.TeamIndex && State == other.State;
    }
}
