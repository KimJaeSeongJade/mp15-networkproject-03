using Unity.Netcode;

// 아이템 칸 하나의 내용. 번호와 남은 양이 항상 함께 바뀌도록 하나로 묶어 동기화한다.
public struct ItemSlot : INetworkSerializeByMemcpy
{
    // 기본값(0)이 빈 칸이다. 실제 아이템 번호는 1부터 쓴다.
    public const int EmptyItemId = 0;

    public int ItemId;
    public int RemainingUses;
    public float RemainingSeconds;

    public bool IsEmpty => ItemId == EmptyItemId;
}
