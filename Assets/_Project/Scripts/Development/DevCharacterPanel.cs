using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 개발용 캐릭터 선택 버튼. 접속 전에 고르면 그 캐릭터로 시작하고, 접속한 뒤에 고르면 바로 바뀐다.
// 정식 선택 화면이 나오면 지운다.
public class DevCharacterPanel : MonoBehaviour
{
    [SerializeField] private CharacterCatalog _catalog;
    [Header("복사해서 쓸 버튼. 꺼 둔다")]
    [SerializeField] private Button _buttonTemplate;
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _selectedColor = Color.cyan;

    private Button[] _buttons;
    private int _selectedIndex;

    private void Start()
    {
        CreateButtons();
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
    }

    private void OnDestroy()
    {
        // Play를 끝낼 때는 NetworkManager가 먼저 사라질 수 있다.
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }

    private void CreateButtons()
    {
        _buttons = new Button[_catalog.Characters.Count];

        for (int i = 0; i < _buttons.Length; i++)
        {
            int index = i;
            Button button = Instantiate(_buttonTemplate, _buttonTemplate.transform.parent);
            button.GetComponentInChildren<TMP_Text>().text = _catalog.Characters[i].DisplayName;
            button.onClick.AddListener(() => SelectCharacter(index));
            button.gameObject.SetActive(true);
            _buttons[i] = button;
        }

        UpdateButtonColors();
    }

    private void SelectCharacter(int index)
    {
        _selectedIndex = index;
        UpdateButtonColors();
        ApplySelection();

        // 버튼이 선택된 채로 남으면 점프 키(Space)가 버튼을 다시 누른다.
        EventSystem.current.SetSelectedGameObject(null);
    }

    // 호스트에서는 다른 사람이 접속할 때도 불리지만, 같은 번호를 다시 쓰므로 바뀌지 않는다.
    private void OnClientConnected(ulong clientId)
    {
        ApplySelection();
    }

    private void ApplySelection()
    {
        NetworkObject player = NetworkManager.Singleton.LocalClient?.PlayerObject;

        // 아직 접속하지 않았으면 접속할 때 적용한다.
        if (player != null)
        {
            player.GetComponent<CharacterSelection>().Select(_selectedIndex);
        }
    }

    private void UpdateButtonColors()
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            _buttons[i].image.color = i == _selectedIndex ? _selectedColor : _normalColor;
        }
    }
}
