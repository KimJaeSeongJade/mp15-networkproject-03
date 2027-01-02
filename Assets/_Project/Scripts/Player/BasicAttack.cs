using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 아이템 없이 쓰는 기본 공격(발차기). 바라보는 방향의 부채꼴 안에 있는 상대를 밀어낸다.
// 때리는 순간은 애니메이션 이벤트가 아니라 데이터의 시간으로 정한다. 이벤트는 모든 화면에서 불려 여러 번 밀릴 수 있다.
// 지금은 방망이처럼 때린 사람의 기기가 타격을 인정한다.
public class BasicAttack : NetworkBehaviour
{
    [SerializeField] private InputActionReference _attackAction;
    [SerializeField] private BasicAttackData _data;

    private readonly HashSet<ulong> _hitIds = new HashSet<ulong>();

    private HitDetector _hitDetector;
    private PlayerMovement _movement;
    private PlayerAnimator _playerAnimator;
    private ChainConstraint _chain;
    private ChainPull _chainPull;

    // 아이템 칸이 아직 플레이어 Prefab에 없을 수 있다. 없으면 null이고 칸 확인을 건너뛴다.
    private ItemSlots _itemSlots;

    private float _nextAttackTime;
    private float _hitTime;
    private bool _isHitPending;

    // 다시 쓰기까지 남은 시간(초). 내 캐릭터에서만 맞는 값이다.
    public float CooldownRemaining => Mathf.Max(0f, _nextAttackTime - Time.time);

    private void Awake()
    {
        _hitDetector = GetComponent<HitDetector>();
        _movement = GetComponent<PlayerMovement>();
        _playerAnimator = GetComponent<PlayerAnimator>();
        _chain = GetComponent<ChainConstraint>();
        _chainPull = GetComponent<ChainPull>();
        _itemSlots = GetComponent<ItemSlots>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            return;
        }

        // 액션은 모든 캐릭터가 공유하는 에셋이므로 켜기만 하고 끄지 않는다.
        _attackAction.action.Enable();
        _attackAction.action.performed += OnAttackInput;
    }

    private void Update()
    {
        if (!_isHitPending || Time.time < _hitTime)
        {
            return;
        }

        _isHitPending = false;

        // 발을 뻗는 사이에 매달리거나 밀려났으면 때리지 못한다. 대기 시간은 그대로 쓴다.
        if (CanAct())
        {
            Hit();
        }
    }

    public override void OnNetworkDespawn()
    {
        _attackAction.action.performed -= OnAttackInput;
        _isHitPending = false;
    }

    private void OnAttackInput(InputAction.CallbackContext context)
    {
        if (!CanAttack())
        {
            return;
        }

        _nextAttackTime = Time.time + _data.CooldownSeconds;
        _hitTime = Time.time + _data.HitDelaySeconds;
        _isHitPending = true;

        _movement.StopMove(_data.MoveStopSeconds);
        _playerAnimator.PlayKick();
        PlayKickRpc();
    }

    // 다른 화면에서는 동작만 재생한다. 판정은 때린 사람의 기기에서만 한다.
    [Rpc(SendTo.NotOwner)]
    private void PlayKickRpc()
    {
        _playerAnimator.PlayKick();
    }

    private bool CanAttack()
    {
        return Time.time >= _nextAttackTime
            && !PlayerCamera.IsCursorVisible
            && (_itemSlots == null || !_itemSlots.IsBlockingBasicAttack)
            && CanAct();
    }

    private bool CanAct()
    {
        return !_chain.IsHanging && !_chainPull.IsPulling && !_movement.IsKnockedBack;
    }

    private void Hit()
    {
        if (!_hitDetector.TryHit(_data.Range, _hitIds))
        {
            return;
        }

        foreach (ulong hitId in _hitIds)
        {
            KnockBack(NetworkManager.SpawnManager.SpawnedObjects[hitId]);
        }
    }

    // 때린 사람의 기기에서만 불려 한 번만 밀린다. 실제로 미는 것은 맞은 캐릭터의 소유자다.
    private void KnockBack(NetworkObject target)
    {
        if (target.transform == _chain.Partner
            || !IsInFan(target.transform.position)
            || !target.TryGetComponent(out PlayerKnockback knockback))
        {
            return;
        }

        knockback.ApplyKnockback(transform.forward, _data.Strength);
    }

    // 높이 차이는 무시하고, 상대의 중심이 바라보는 방향에서 좌우로 얼마나 벗어났는지만 본다.
    private bool IsInFan(Vector3 targetPosition)
    {
        Vector3 toTarget = targetPosition - transform.position;
        toTarget.y = 0f;

        return Vector3.Angle(transform.forward, toTarget) <= _data.Angle * 0.5f;
    }
}
