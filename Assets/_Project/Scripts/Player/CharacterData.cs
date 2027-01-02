using System;
using UnityEngine;

// 고를 수 있는 캐릭터 하나의 정보
[Serializable]
public class CharacterData
{
    [SerializeField] private string _displayName;
    [SerializeField] private GameObject _model;

    public string DisplayName => _displayName;
    public GameObject Model => _model;
}
