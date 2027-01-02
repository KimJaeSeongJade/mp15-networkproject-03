using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 캐릭터가 가진 아이템 두 칸. 캐릭터의 소유자만 줍고 쓰며, 나머지는 동기화된 내용을 받는다.
// 트리거를 받을 수 있게 Rigidbody가 있는 캐릭터 루트에 붙인다.
[RequireComponent(typeof(Bat))]
[RequireComponent(typeof(ItemThrower))]
[RequireComponent(typeof(SelfItem))]
public class ItemSlots : NetworkBehaviour
{
    // 판정 담당이 바뀌면 응답이 오지 않을 수 있다. 이 시간이 지나면 다시 요청한다.
    private const float PickupRetrySeconds = 1f;

    private const int NoSlot = 0;
    private const int FirstSlotNumber = 1;
    private const int SecondSlotNumber = 2;

    [SerializeField] private ItemCatalog _catalog;
    [SerializeField] private InputActionReference _firstSlotAction;
    [SerializeField] private InputActionReference _secondSlotAction;
    [SerializeField] private InputActionReference _useAction;

    private readonly NetworkVariable<ItemSlot> _firstSlot = new NetworkVariable<ItemSlot>(writePerm: NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<ItemSlot> _secondSlot = new NetworkVariable<ItemSlot>(writePerm: NetworkVariableWritePermission.Owner);

    private Bat _bat;
    private ItemThrower _itemThrower;
    private SelfItem _selfItem;
    private ItemPickup _pendingPickup;
    private float _pickupRetryTime;

    // 내 조작에만 쓰므로 동기화하지 않는다.
    private int _selectedSlotNumber = NoSlot;
    private int _lastUseFrame = -1;

    // 누르는 동안 쓰는 아이템의 남은 시간. 쓰는 중에는 여기서만 줄이고, 멈출 때 칸에 적어 한 번만 동기화한다.
    private bool _isHolding;
    private float _holdRemainingSeconds;

    // 기본 공격은 이 값이 false일 때만 나간다.
    // 마지막 아이템을 쓰면 선택이 바로 풀리므로, 같은 클릭으로 공격까지 나가지 않게 쓴 프레임도 막는다.
    public bool IsBlockingBasicAttack => _selectedSlotNumber != NoSlot || Time.frameCount == _lastUseFrame;

    private void Awake()
    {
        _bat = GetComponent<Bat>();
        _itemThrower = GetComponent<ItemThrower>();
        _selfItem = GetComponent<SelfItem>();
    }

    public override void OnNetworkSpawn()
    {
        _firstSlot.OnValueChanged += OnFirstSlotChanged;
        _secondSlot.OnValueChanged += OnSecondSlotChanged;

        // 액션은 모든 캐릭터가 공유하는 에셋이므로 켜기만 하고 끄지 않는다.
        _firstSlotAction.action.Enable();
        _secondSlotAction.action.Enable();
        _useAction.action.Enable();
        _firstSlotAction.action.performed += OnFirstSlotInput;
        _secondSlotAction.action.performed += OnSecondSlotInput;
        _useAction.action.performed += OnUseInput;

        // 늦게 들어온 사람은 변경 알림 없이 현재 값을 받으므로 처음 값을 따로 표시한다.
        LogSlot("첫", _firstSlot.Value);
        LogSlot("둘째", _secondSlot.Value);
    }

    public override void OnNetworkDespawn()
    {
        _firstSlot.OnValueChanged -= OnFirstSlotChanged;
        _secondSlot.OnValueChanged -= OnSecondSlotChanged;
        _firstSlotAction.action.performed -= OnFirstSlotInput;
        _secondSlotAction.action.performed -= OnSecondSlotInput;
        _useAction.action.performed -= OnUseInput;
        _selectedSlotNumber = NoSlot;
        _isHolding = false;
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsOwner)
        {
            return;
        }

        if (!TryGetHoldItem(out ItemData data))
        {
            StopHolding();
            return;
        }

        HoldSelectedSlot(data);
    }

    // Enter가 아니라 Stay를 써서, 칸이 찬 채로 닿아 있다가 칸을 비우면 바로 줍게 한다.
    private void OnTriggerStay(Collider other)
    {
        if (!IsSpawned || !IsOwner || !HasEmptySlot() || IsWaitingForPickup())
        {
            return;
        }

        // 아이템의 Collider는 ItemPickup과 같은 루트에 둔다.
        if (!other.TryGetComponent(out ItemPickup pickup) || !pickup.IsSpawned)
        {
            return;
        }

        _pendingPickup = pickup;
        _pickupRetryTime = Time.time + PickupRetrySeconds;
        pickup.RequestPickup(this);
    }

    // 판정 담당이 줍기를 인정하면 ItemPickup이 소유자의 기기에서 부른다.
    public void AddItem(int itemId)
    {
        if (!_catalog.TryGetItem(itemId, out ItemData data))
        {
            return;
        }

        ItemSlot item = new ItemSlot { ItemId = data.Id, RemainingUses = data.UseCount, RemainingSeconds = data.TotalUseSeconds };

        if (_firstSlot.Value.IsEmpty)
        {
            _firstSlot.Value = item;
        }
        else if (_secondSlot.Value.IsEmpty)
        {
            _secondSlot.Value = item;
        }
    }

    private bool HasEmptySlot()
    {
        return _firstSlot.Value.IsEmpty || _secondSlot.Value.IsEmpty;
    }

    // 응답을 받기 전에 또 요청하면 빈 칸보다 많이 주울 수 있어 한 번에 하나만 요청한다.
    private bool IsWaitingForPickup()
    {
        return _pendingPickup != null && _pendingPickup.IsSpawned && Time.time < _pickupRetryTime;
    }

    private void OnFirstSlotInput(InputAction.CallbackContext context)
    {
        ToggleSlot(FirstSlotNumber);
    }

    private void OnSecondSlotInput(InputAction.CallbackContext context)
    {
        ToggleSlot(SecondSlotNumber);
    }

    private void OnUseInput(InputAction.CallbackContext context)
    {
        UseSelectedSlot();
    }

    // 선택한 칸의 키를 다시 누르면 선택을 푼다. 빈 칸은 선택하지 않는다.
    private void ToggleSlot(int slotNumber)
    {
        if (!IsOwner || GetSlot(slotNumber).Value.IsEmpty)
        {
            return;
        }

        // 선택이 바뀌기 전에 쓰던 칸에 남은 시간을 적는다.
        StopHolding();

        bool isDeselecting = _selectedSlotNumber == slotNumber;
        _selectedSlotNumber = isDeselecting ? NoSlot : slotNumber;
        Debug.Log($"[ItemSlots] 플레이어 {OwnerClientId} {slotNumber}번 칸 {(isDeselecting ? "선택 해제" : "선택")}");
    }

    private void UseSelectedSlot()
    {
        if (!IsOwner || _selectedSlotNumber == NoSlot)
        {
            return;
        }

        NetworkVariable<ItemSlot> slot = GetSlot(_selectedSlotNumber);
        ItemSlot item = slot.Value;

        // 재사용 시간이라 쓰지 못했으면 횟수를 줄이지 않는다. 헛스윙은 쓴 것으로 본다.
        if (!_catalog.TryGetItem(item.ItemId, out ItemData data) || data.Trigger != ItemTrigger.Attack || !TryUse(data))
        {
            return;
        }

        Debug.Log($"[ItemSlots] 플레이어 {OwnerClientId}: 아이템 {item.ItemId}번 사용");

        _lastUseFrame = Time.frameCount;
        item.RemainingUses--;

        if (item.RemainingUses > 0)
        {
            slot.Value = item;
            return;
        }

        slot.Value = default;
        _selectedSlotNumber = NoSlot;
    }

    // 선택한 칸이 누르는 동안 쓰는 아이템이고, 지금 버튼을 누르고 있으면 true다.
    private bool TryGetHoldItem(out ItemData data)
    {
        data = null;

        return _selectedSlotNumber != NoSlot
            && _useAction.action.IsPressed()
            && _catalog.TryGetItem(GetSlot(_selectedSlotNumber).Value.ItemId, out data)
            && data.Trigger == ItemTrigger.AttackHold;
    }

    private void HoldSelectedSlot(ItemData data)
    {
        if (!_isHolding)
        {
            _isHolding = true;
            _holdRemainingSeconds = GetSlot(_selectedSlotNumber).Value.RemainingSeconds;
        }

        _selfItem.Rise(data.Strength);
        _holdRemainingSeconds -= Time.fixedDeltaTime;

        if (_holdRemainingSeconds <= 0f)
        {
            StopHolding();
        }
    }

    private void StopHolding()
    {
        if (!_isHolding)
        {
            return;
        }

        _isHolding = false;
        NetworkVariable<ItemSlot> slot = GetSlot(_selectedSlotNumber);

        if (_holdRemainingSeconds > 0f)
        {
            ItemSlot item = slot.Value;
            item.RemainingSeconds = _holdRemainingSeconds;
            slot.Value = item;
            return;
        }

        slot.Value = default;
        _selectedSlotNumber = NoSlot;
    }

    private bool TryUse(ItemData data)
    {
        switch (data.UseType)
        {
            case ItemUseType.Swing:
                return _bat.TrySwing(data);
            case ItemUseType.Throw:
                return _itemThrower.TryThrow(data);
            default:
                Debug.LogWarning($"[ItemSlots] 아직 만들지 않은 사용 방식입니다: {data.UseType}");
                return false;
        }
    }

    private NetworkVariable<ItemSlot> GetSlot(int slotNumber)
    {
        return slotNumber == FirstSlotNumber ? _firstSlot : _secondSlot;
    }

    private void OnFirstSlotChanged(ItemSlot previous, ItemSlot current)
    {
        LogSlot("첫", current);
    }

    private void OnSecondSlotChanged(ItemSlot previous, ItemSlot current)
    {
        LogSlot("둘째", current);
    }

    private void LogSlot(string slotName, ItemSlot slot)
    {
        string content = slot.IsEmpty ? "빈 칸" : $"아이템 {slot.ItemId}번, {slot.RemainingUses}회, {slot.RemainingSeconds:F1}초";
        Debug.Log($"[ItemSlots] 플레이어 {OwnerClientId} {slotName} 칸: {content}");
    }
}
