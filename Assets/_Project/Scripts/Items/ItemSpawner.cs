using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// 후보 지점에 아이템을 무작위로 만든다.
// NetworkObject의 소유 권한을 SessionOwner로 두어, 판정 담당이 바뀌면 이어받은 기기가 계속 만들게 한다.
public class ItemSpawner : NetworkBehaviour
{
    // 이 거리 안에 아이템이 있으면 그 지점은 찬 것으로 본다.
    private const float OccupiedDistance = 0.5f;

    [SerializeField] private ItemCatalog _catalog;
    [SerializeField] private ItemPickup _pickupPrefab;
    [Tooltip("아이템이 나올 수 있는 지점. 서로 0.5m보다 멀리 둔다")]
    [SerializeField] private Transform[] _spawnPoints;
    [Tooltip("새 아이템을 만드는 간격(초)")]
    [Min(0.1f)]
    [SerializeField] private float _spawnIntervalSeconds = 5f;
    [Tooltip("후보 지점에 동시에 놓일 수 있는 최대 개수")]
    [Min(1)]
    [SerializeField] private int _maxItemCount = 5;

    private readonly List<Transform> _emptyPoints = new List<Transform>();

    private float _nextSpawnTime;

    public override void OnNetworkSpawn()
    {
        _nextSpawnTime = Time.time + _spawnIntervalSeconds;
    }

    private void Update()
    {
        if (!IsSpawned || Time.time < _nextSpawnTime)
        {
            return;
        }

        // 시간은 모든 기기가 재고 만드는 것은 판정 담당만 한다. 이어받은 기기가 한꺼번에 만들지 않게 하기 위해서다.
        _nextSpawnTime = Time.time + _spawnIntervalSeconds;

        if (HasAuthority)
        {
            TrySpawnItem();
        }
    }

    private void TrySpawnItem()
    {
        FindEmptyPoints();
        int itemCount = _spawnPoints.Length - _emptyPoints.Count;

        if (_emptyPoints.Count == 0 || itemCount >= _maxItemCount || !_catalog.TryPickRandomItem(out ItemData item))
        {
            return;
        }

        Transform point = _emptyPoints[Random.Range(0, _emptyPoints.Count)];
        ItemPickup pickup = Instantiate(_pickupPrefab, point.position, point.rotation);
        pickup.SetItem(item);

        // 룸에서 경기로 넘어갈 때처럼 씬이 바뀌면 함께 사라지게 한다.
        pickup.NetworkObject.Spawn(true);
    }

    // 판정 담당이 바뀌어도 넘겨줄 값이 없도록, 기억해 두지 않고 지금 놓인 아이템을 보고 찾는다.
    private void FindEmptyPoints()
    {
        ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsSortMode.None);
        _emptyPoints.Clear();

        foreach (Transform point in _spawnPoints)
        {
            if (!IsOccupied(point.position, pickups))
            {
                _emptyPoints.Add(point);
            }
        }
    }

    private static bool IsOccupied(Vector3 position, ItemPickup[] pickups)
    {
        foreach (ItemPickup pickup in pickups)
        {
            if (Vector3.Distance(pickup.transform.position, position) < OccupiedDistance)
            {
                return true;
            }
        }

        return false;
    }
}
