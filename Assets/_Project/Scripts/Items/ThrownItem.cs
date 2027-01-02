using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// 던져서 정한 시간 뒤에 터지는 아이템. 세기와 범위는 ItemData에서 받는다.
// 날아가는 것은 던진 사람의 기기가 계산하고, 누가 맞았는지는 판정 담당이 정한다.
// 던진 사람이 나가면 소유권이 다른 사람에게 넘어가고, 터질 시각을 모두가 알고 있어 그대로 터진다.
[RequireComponent(typeof(Rigidbody))]
public class ThrownItem : NetworkBehaviour
{
    private const string PlayerLayerName = "Player";

    // 최대 8명이 모여 있고 한 명이 Collider를 여러 개 가져도 넉넉한 크기다.
    private const int MaxColliderCount = 32;

    private readonly NetworkVariable<FixedString64Bytes> _throwerId = new(writePerm: NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<double> _explodeTime = new(writePerm: NetworkVariableWritePermission.Owner);

    [SerializeField] private ItemData _item;
    [Tooltip("던지는 속도(m/s)")]
    [Min(0f)]
    [SerializeField] private float _throwSpeed = 8f;
    [Tooltip("앞쪽에서 위로 올려 던지는 각도(도)")]
    [Range(0f, 90f)]
    [SerializeField] private float _throwAngle = 45f;
    [Tooltip("던진 뒤 터지기까지의 시간(초)")]
    [Min(0f)]
    [SerializeField] private float _fuseSeconds = 2f;
    [Tooltip("터질 때 보여 줄 지름 1m짜리 모양. 꺼 둔 자식으로 두면 범위만큼 키워서 켠다")]
    [SerializeField] private GameObject _explosionView;
    [Min(0f)]
    [SerializeField] private float _explosionViewSeconds = 0.3f;

    private bool _hasExploded;

    // 만든 직후 던진 사람의 기기에서 한 번만 부른다. 여기서 모두의 화면에 나타난다.
    public void Throw(FixedString64Bytes throwerId, Vector3 forward)
    {
        // 룸에서 경기로 넘어갈 때처럼 씬이 바뀌면 함께 사라지게 한다.
        NetworkObject.Spawn(destroyWithScene: true);
        _throwerId.Value = throwerId;
        _explodeTime.Value = NetworkManager.ServerTime.Time + _fuseSeconds;

        float angle = _throwAngle * Mathf.Deg2Rad;
        GetComponent<Rigidbody>().linearVelocity = (forward * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * _throwSpeed;
    }

    private void Update()
    {
        if (!IsSpawned || !HasAuthority || _hasExploded || NetworkManager.ServerTime.Time < _explodeTime.Value)
        {
            return;
        }

        _hasExploded = true;
        ExplodeRpc(transform.position, _throwerId.Value);
        NetworkObject.Despawn();
    }

    // 화면마다 위치가 조금씩 다르므로, 움직임을 계산한 기기의 위치에서 터뜨린다.
    [Rpc(SendTo.Everyone)]
    private void ExplodeRpc(Vector3 position, FixedString64Bytes throwerId)
    {
        ShowExplosion(position);

        if (GameBootstrap.Instance.SessionManager.IsJudge)
        {
            KnockBackPlayers(position, PlayerRegistry.Instance.GetPartner(throwerId));
        }
    }

    // 판정 담당만 부른다. 던진 사람도 밀리고 짝은 밀리지 않는다.
    private void KnockBackPlayers(Vector3 position, PlayerInfo? partner)
    {
        Collider[] colliders = new Collider[MaxColliderCount];
        HashSet<PlayerKnockback> hitPlayers = new HashSet<PlayerKnockback>();
        int colliderCount = Physics.OverlapSphereNonAlloc(position, _item.Range, colliders, LayerMask.GetMask(PlayerLayerName), QueryTriggerInteraction.Ignore);

        for (int i = 0; i < colliderCount; i++)
        {
            Rigidbody target = colliders[i].attachedRigidbody;

            // HashSet이라 한 사람의 Collider가 여러 개 잡혀도 한 번만 민다.
            if (target == null || !target.TryGetComponent(out PlayerKnockback knockback)
                || knockback.OwnerClientId == partner?.ClientId || !hitPlayers.Add(knockback))
            {
                continue;
            }

            knockback.ApplyKnockback(target.worldCenterOfMass - position, _item.Strength);
        }
    }

    // 폭탄은 바로 사라지므로 모양만 떼어 내어 잠깐 남긴다.
    private void ShowExplosion(Vector3 position)
    {
        Transform view = _explosionView.transform;
        view.SetParent(null);
        view.SetPositionAndRotation(position, Quaternion.identity);
        view.localScale = Vector3.one * (_item.Range * 2f);
        _explosionView.SetActive(true);
        Destroy(_explosionView, _explosionViewSeconds);
    }
}
