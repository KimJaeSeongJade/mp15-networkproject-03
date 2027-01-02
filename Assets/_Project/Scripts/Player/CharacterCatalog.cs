using System.Collections.Generic;
using UnityEngine;

// 고를 수 있는 캐릭터의 목록. 네트워크로는 순서 번호만 보내고, 각 기기가 여기서 모델을 찾는다.
// 번호 0은 플레이어 Prefab에 처음부터 붙어 있는 모델이어야 한다.
[CreateAssetMenu(fileName = "CharacterCatalog", menuName = "High-King/Character Catalog")]
public class CharacterCatalog : ScriptableObject
{
    [SerializeField] private CharacterData[] _characters;

    public IReadOnlyList<CharacterData> Characters => _characters;
}
