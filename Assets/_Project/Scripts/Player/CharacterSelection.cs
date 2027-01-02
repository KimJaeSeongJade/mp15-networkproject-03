using Unity.Netcode;
using UnityEngine;

// 고른 캐릭터의 번호를 모두에게 공유하고, 각 화면에서 그 번호의 모델로 바꾼다.
// 움직임과 충돌은 루트가 맡으므로 모델을 바꿔도 달라지지 않는다.
public class CharacterSelection : NetworkBehaviour
{
    [SerializeField] private CharacterCatalog _catalog;
    [Header("처음에 붙어 있는 모델. 목록의 0번과 같아야 한다")]
    [SerializeField] private GameObject _model;

    private PlayerAnimator _playerAnimator;
    private int _shownIndex;

    // 소유자만 쓰고 모두가 읽는다.
    private readonly NetworkVariable<int> _characterIndex = new NetworkVariable<int>(
        writePerm: NetworkVariableWritePermission.Owner);

    private void Awake()
    {
        _playerAnimator = GetComponent<PlayerAnimator>();
    }

    // 늦게 들어온 화면은 변경 알림 없이 현재 값만 받으므로, 구독과 함께 한 번 맞춘다.
    public override void OnNetworkSpawn()
    {
        _characterIndex.OnValueChanged += OnCharacterChanged;
        ShowCharacter(_characterIndex.Value);
    }

    public override void OnNetworkDespawn()
    {
        _characterIndex.OnValueChanged -= OnCharacterChanged;
    }

    // 내 캐릭터에서만 부른다.
    public void Select(int index)
    {
        _characterIndex.Value = index;
    }

    private void OnCharacterChanged(int previousIndex, int currentIndex)
    {
        ShowCharacter(currentIndex);
    }

    private void ShowCharacter(int index)
    {
        if (index == _shownIndex)
        {
            return;
        }

        _shownIndex = index;
        ReplaceModel(_catalog.Characters[index].Model);
    }

    // 모델 Prefab에는 Controller가 비어 있다. 위치와 Controller는 쓰던 모델의 것을 이어받는다.
    private void ReplaceModel(GameObject modelPrefab)
    {
        Transform oldTransform = _model.transform;
        GameObject newModel = Instantiate(modelPrefab, transform);
        newModel.transform.SetLocalPositionAndRotation(oldTransform.localPosition, oldTransform.localRotation);

        Animator newAnimator = newModel.GetComponent<Animator>();
        newAnimator.runtimeAnimatorController = _model.GetComponent<Animator>().runtimeAnimatorController;
        _playerAnimator.SetAnimator(newAnimator);

        Destroy(_model);
        _model = newModel;
    }
}
