using System;
using System.Linq;
using Unity.Netcode;

// PlayerRegistry가 모든 기기에 통째로 보내는 참가자 목록. 바꿀 때는 With로 새 목록을 만든다.
// NetworkList는 바뀐 부분만 보내는데, 여러 명이 거의 동시에 들어오면 같은 추가가 두 번 적용되어 목록이 기기마다 달라졌다.
// 통째로 보내면 같은 값을 두 번 받아도 결과가 같다. Netcode for GameObjects 2.14.0에서 확인했다.
public class PlayerInfoList : INetworkSerializable, IEquatable<PlayerInfoList>
{
    private PlayerInfo[] _players = Array.Empty<PlayerInfo>();

    public int Count => _players.Length;

    public PlayerInfo this[int index] => _players[index];

    // index가 Count면 맨 뒤에 더한다.
    public PlayerInfoList With(int index, PlayerInfo player)
    {
        PlayerInfo[] players = new PlayerInfo[Math.Max(Count, index + 1)];
        _players.CopyTo(players, 0);
        players[index] = player;
        return new PlayerInfoList { _players = players };
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        int count = Count;
        serializer.SerializeValue(ref count);

        if (serializer.IsReader)
        {
            _players = new PlayerInfo[count];
        }

        for (int i = 0; i < count; i++)
        {
            serializer.SerializeValue(ref _players[i]);
        }
    }

    public bool Equals(PlayerInfoList other)
    {
        return other != null && _players.SequenceEqual(other._players);
    }
}
