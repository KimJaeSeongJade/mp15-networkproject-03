using UnityEngine;

// 아이템 한 종류의 원본 값. 모두가 함께 쓰므로 실행 중에 바꾸지 않는다. 남은 횟수는 ItemSlot에 둔다.
[CreateAssetMenu(fileName = "ItemData", menuName = "High-King/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("기본")]
    [Tooltip("아이템 번호. 0은 빈 칸을 뜻하므로 1부터 쓰고, 다른 아이템과 겹치지 않게 한다")]
    [Min(1)]
    [SerializeField] private int _id = 1;
    [SerializeField] private string _displayName;
    [SerializeField] private Sprite _icon;
    [Tooltip("맵에 놓이는 Prefab. ItemPickup의 Variant로 만들고, 그 Item 칸에는 이 데이터를 넣는다")]
    [SerializeField] private ItemPickup _pickupPrefab;
    [Tooltip("맵에서 나올 확률의 비중. 0이면 나오지 않는다")]
    [Min(0f)]
    [SerializeField] private float _spawnWeight = 1f;

    [Header("쓰는 방법")]
    [SerializeField] private ItemUseType _useType;
    [SerializeField] private ItemTrigger _trigger;
    [Tooltip("던지면 나타나는 Prefab. 쓰는 방식이 Throw일 때만 넣는다")]
    [SerializeField] private ThrownItem _thrownPrefab;
    [Tooltip("쓸 수 있는 횟수. 발동 방식이 Attack이나 Jump일 때 쓴다")]
    [Min(1)]
    [SerializeField] private int _useCount = 1;
    [Tooltip("동작할 수 있는 시간을 모두 더한 값(초). 발동 방식이 AttackHold나 Passive일 때 쓴다")]
    [Min(0f)]
    [SerializeField] private float _totalUseSeconds;
    [Tooltip("다시 쓰기까지의 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _cooldownSeconds;

    [Header("효과")]
    [Tooltip("효과의 세기. 밀어내는 아이템이면 미는 세기, 올라가는 아이템이면 속도(m/s)")]
    [Min(0f)]
    [SerializeField] private float _strength;
    [Tooltip("닿는 거리(m)")]
    [Min(0f)]
    [SerializeField] private float _range;
    [Tooltip("한 번 썼을 때 효과가 이어지는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _durationSeconds;

    public int Id => _id;
    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
    public ItemPickup PickupPrefab => _pickupPrefab;
    public float SpawnWeight => _spawnWeight;
    public ItemUseType UseType => _useType;
    public ItemTrigger Trigger => _trigger;
    public ThrownItem ThrownPrefab => _thrownPrefab;
    public int UseCount => _useCount;
    public float TotalUseSeconds => _totalUseSeconds;
    public float CooldownSeconds => _cooldownSeconds;
    public float Strength => _strength;
    public float Range => _range;
    public float DurationSeconds => _durationSeconds;
}
