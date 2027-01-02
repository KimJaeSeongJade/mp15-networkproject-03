using System;
using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 내 캐릭터를 따라가는 카메라와 커서 상태를 맡는다. 커서는 화면마다 따로라서 동기화하지 않는다.
public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private InputActionReference _cursorAction;

    private CinemachineInputAxisController _lookInput;

    // 커서가 나와 있는지. 공격과 아이템은 true인 동안 나가지 않아야 한다.
    public static bool IsCursorVisible { get; private set; } = true;

    // 커서를 보이거나 숨긴 뒤에 알린다. 구독하면 사라질 때 해제한다.
    public static event Action<bool> CursorVisibleChanged;

    // 카메라는 창마다 하나이므로 내 캐릭터만 추적 대상으로 등록한다.
    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            return;
        }

        CinemachineCamera playerCamera = FindFirstObjectByType<CinemachineCamera>();
        playerCamera.Follow = transform;
        _lookInput = playerCamera.GetComponent<CinemachineInputAxisController>();

        // 액션은 모든 캐릭터가 공유하는 에셋이므로 켜기만 하고 끄지 않는다.
        _cursorAction.action.Enable();
        _cursorAction.action.performed += OnCursorInput;
        CursorVisibleChanged += OnCursorVisibleChanged;
        SetCursorVisible(false);
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner)
        {
            return;
        }

        // 카메라가 먼저 사라졌을 수 있으므로 구독을 해제한 뒤에 커서를 돌려준다.
        _cursorAction.action.performed -= OnCursorInput;
        CursorVisibleChanged -= OnCursorVisibleChanged;
        SetCursorVisible(true);
    }

    // 메뉴의 [계속하기]처럼 Esc가 아닌 방법으로 바꿀 때도 이 함수를 부른다.
    public static void SetCursorVisible(bool isVisible)
    {
        IsCursorVisible = isVisible;
        Cursor.visible = isVisible;
        Cursor.lockState = isVisible ? CursorLockMode.None : CursorLockMode.Locked;
        CursorVisibleChanged?.Invoke(isVisible);
    }

    private void OnCursorInput(InputAction.CallbackContext context)
    {
        SetCursorVisible(!IsCursorVisible);
    }

    private void OnCursorVisibleChanged(bool isVisible)
    {
        _lookInput.enabled = !isVisible;
        StopLook();
    }

    // 마우스를 움직이던 중에 멈추면 남은 회전 속도가 보존되어, 다시 조작할 때 시점이 튄다. 속도만 지우고 설정은 그대로 둔다.
    private void StopLook()
    {
        foreach (var controller in _lookInput.Controllers)
        {
            controller.Driver = new DefaultInputAxisDriver
            {
                AccelTime = controller.Driver.AccelTime,
                DecelTime = controller.Driver.DecelTime
            };
        }
    }
}
