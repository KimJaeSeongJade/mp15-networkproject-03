using UnityEngine;
using UnityEngine.InputSystem;

// 개인 Test Scene에서 GameHUD의 모든 상태를 임시 값으로 본다. 실제 씬에는 넣지 않는다.
// F7: 다음 상태. 마지막 상태 다음에는 화면을 끈다. F8: Esc 메뉴 열고 닫기, F9: 기본 공격 대기 시간
// Editor는 Esc를 누르면 커서를 항상 풀어 주므로 메뉴는 F8로 본다.
// 경기 중에는 팀이 줄지 않아 한번 보인 팀 줄은 남는다. 두 바퀴째부터는 첫 상태에도 네 팀이 보인다.
public class GameHUDTester : MonoBehaviour
{
    private const int StateCount = 5;
    private const int NoSlot = 0;
    private const float AttackCooldownSeconds = 2f;

    [SerializeField] private GameHUD _gameHUD;
    [Tooltip("경기 화면을 보는 동안 끈다")]
    [SerializeField] private GameObject _roomUI;
    [Header("시험용 아이템. 남은 횟수와 시간도 아래 코드의 시험 값이며 실제 ItemSlots의 값이 아니다")]
    [SerializeField] private ItemData _countItem;
    [SerializeField] private ItemData _timeItem;

    private int _stateIndex = -1;
    private bool _isMenuOpen;
    private float _attackReadyTime;

    private void Start()
    {
        _gameHUD.ContinueClicked += OnContinueClicked;
        _gameHUD.LeaveClicked += OnLeaveClicked;
        _gameHUD.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_gameHUD != null)
        {
            _gameHUD.ContinueClicked -= OnContinueClicked;
            _gameHUD.LeaveClicked -= OnLeaveClicked;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f7Key.wasPressedThisFrame)
        {
            ShowNextState();
        }

        if (!_gameHUD.gameObject.activeSelf)
        {
            return;
        }

        if (keyboard.f8Key.wasPressedThisFrame)
        {
            SetMenuOpen(!_isMenuOpen);
        }

        if (keyboard.f9Key.wasPressedThisFrame)
        {
            _attackReadyTime = Time.time + AttackCooldownSeconds;
        }

        _gameHUD.SetAttackCooldown(_attackReadyTime - Time.time, AttackCooldownSeconds);
    }

    private void LateUpdate()
    {
        // 에셋의 예제 카메라는 클릭하면 커서를 다시 잠근다. 메뉴가 떠 있는 동안에는 풀어 둔다.
        if (_isMenuOpen && Cursor.lockState != CursorLockMode.None)
        {
            SetCursorVisible(true);
        }
    }

    private void ShowNextState()
    {
        _stateIndex++;
        bool isShowing = _stateIndex < StateCount;
        _gameHUD.gameObject.SetActive(isShowing);
        _roomUI.SetActive(!isShowing);

        if (!isShowing)
        {
            _stateIndex = -1;
            SetMenuOpen(false);
            return;
        }

        ShowState();
    }

    private void ShowState()
    {
        _gameHUD.SetPullPromptVisible(false);

        switch (_stateIndex)
        {
            case 0:
                _gameHUD.SetMyTeam(0);
                SetGauges(0f, 0f);
                _gameHUD.SetRemainingTime(300);
                _gameHUD.ShowZoneEmpty();
                _gameHUD.ClearItem(1);
                _gameHUD.ClearItem(2);
                _gameHUD.SetSelectedSlot(NoSlot);
                break;
            case 1:
                SetGauges(0.35f, 0.08f);
                _gameHUD.SetRemainingTime(207);
                _gameHUD.ShowZoneCapturing(0);
                _gameHUD.SetItem(1, _countItem, 3, 0f);
                break;
            case 2:
                SetGauges(0.35f, 0.62f, 0f, 0.999f);
                _gameHUD.SetRemainingTime(65);
                _gameHUD.ShowZoneCapturing(3);
                _gameHUD.SetItem(2, _timeItem, 1, 1.5f);
                _gameHUD.SetSelectedSlot(1);
                break;
            case 3:
                _gameHUD.SetRemainingTime(9);
                _gameHUD.ShowZoneStopped();
                _gameHUD.SetItem(1, _countItem, 1, 0f);
                _gameHUD.SetItem(2, _timeItem, 1, 0.04f);
                _gameHUD.SetSelectedSlot(2);
                _gameHUD.SetPullPromptVisible(true);
                break;
            default:
                SetGauges(0.35f, 0.62f, 0f, 1f);
                _gameHUD.SetRemainingTime(0);
                _gameHUD.ShowZoneCapturing(3);
                _gameHUD.ClearItem(2);
                _gameHUD.SetSelectedSlot(NoSlot);
                break;
        }
    }

    private void SetGauges(params float[] progresses)
    {
        for (int i = 0; i < progresses.Length; i++)
        {
            _gameHUD.SetTeamGauge(i, progresses[i]);
        }
    }

    private void OnContinueClicked()
    {
        Debug.Log("[GameHUDTester] 계속하기");
        SetMenuOpen(false);
    }

    private void OnLeaveClicked()
    {
        Debug.Log("[GameHUDTester] 경기 나가기");
    }

    private void SetMenuOpen(bool isOpen)
    {
        _isMenuOpen = isOpen;
        _gameHUD.SetMenuOpen(isOpen);
        SetCursorVisible(isOpen);
    }

    private static void SetCursorVisible(bool isVisible)
    {
        Cursor.visible = isVisible;
        Cursor.lockState = isVisible ? CursorLockMode.None : CursorLockMode.Locked;
    }
}
