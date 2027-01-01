using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// 캐릭터 앞쪽에서 때릴 상대를 찾는다. 찾기만 하고 밀거나 횟수를 줄이지 않는다.
[RequireComponent(typeof(Rigidbody))]
public class HitDetector : MonoBehaviour
{
    private const string PlayerLayerName = "Player";

    // 최대 8명이 겹쳐 있고 한 명이 Collider를 여러 개 가져도 넉넉한 크기다.
    private const int MaxColliderCount = 32;

    private readonly Collider[] _colliders = new Collider[MaxColliderCount];

    private Rigidbody _rigidbody;
    private int _playerLayerMask;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _playerLayerMask = LayerMask.GetMask(PlayerLayerName);
    }

    // 부르는 순간 한 번만 검사해, 맞은 상대의 NetworkObjectId를 hitIds에 채운다. 한 명이라도 맞으면 true다.
    public bool TryHit(float range, HashSet<ulong> hitIds)
    {
        hitIds.Clear();

        // 몸 중심에서 range 앞까지만 닿는 구를 쓴다. 등 뒤에는 닿지 않는다.
        float radius = range * 0.5f;
        Vector3 center = _rigidbody.worldCenterOfMass + transform.forward * radius;
        int colliderCount = Physics.OverlapSphereNonAlloc(center, radius, _colliders, _playerLayerMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < colliderCount; i++)
        {
            Rigidbody target = _colliders[i].attachedRigidbody;

            if (target == null || target == _rigidbody || !target.TryGetComponent(out NetworkObject targetObject))
            {
                continue;
            }

            // HashSet이라 한 사람의 Collider가 여러 개 잡혀도 한 번만 들어간다.
            hitIds.Add(targetObject.NetworkObjectId);
        }

        return hitIds.Count > 0;
    }
}
