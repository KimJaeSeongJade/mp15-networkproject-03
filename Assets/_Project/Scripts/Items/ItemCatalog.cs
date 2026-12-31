using System.Collections.Generic;
using UnityEngine;

// 모든 아이템의 목록. 네트워크로는 번호만 보내고, 각 기기가 여기서 나머지 값을 찾는다.
[CreateAssetMenu(fileName = "ItemCatalog", menuName = "High-King/Item Catalog")]
public class ItemCatalog : ScriptableObject
{
    [SerializeField] private List<ItemData> _items = new List<ItemData>();

    // 데이터를 복사해 새 아이템을 만들면 번호가 겹치기 쉽다. 겹치면 앞의 아이템만 찾게 되므로 알린다.
    private void OnValidate()
    {
        HashSet<int> itemIds = new HashSet<int>();

        foreach (ItemData item in _items)
        {
            if (item != null && !itemIds.Add(item.Id))
            {
                Debug.LogError($"[ItemCatalog] {item.name}의 번호 {item.Id}번이 다른 아이템과 겹칩니다", this);
            }
        }
    }

    public bool TryGetItem(int itemId, out ItemData item)
    {
        foreach (ItemData candidate in _items)
        {
            if (candidate != null && candidate.Id == itemId)
            {
                item = candidate;
                return true;
            }
        }

        Debug.LogError($"[ItemCatalog] 아이템 {itemId}번이 목록에 없습니다", this);
        item = null;
        return false;
    }

    // 나올 확률의 비중에 따라 하나를 뽑는다. 뽑을 수 있는 아이템이 없으면 false다.
    public bool TryPickRandomItem(out ItemData item)
    {
        item = null;
        float totalWeight = 0f;

        foreach (ItemData candidate in _items)
        {
            if (candidate != null)
            {
                totalWeight += candidate.SpawnWeight;
            }
        }

        float roll = Random.Range(0f, totalWeight);

        foreach (ItemData candidate in _items)
        {
            if (candidate == null || candidate.SpawnWeight <= 0f)
            {
                continue;
            }

            item = candidate;
            roll -= candidate.SpawnWeight;

            if (roll < 0f)
            {
                break;
            }
        }

        return item != null;
    }
}
