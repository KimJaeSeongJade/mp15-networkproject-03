using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 개인 Test Scene에서 PopupUI를 임시 내용으로 본다. 실제 씬에는 넣지 않는다.
// F4: 오류, F5: 확인, F10: 진행 중 켜고 끄기, F11: 겹쳐서 띄우기, F12: Lobby에 다녀오기
public class PopupUITester : MonoBehaviour
{
    private const string OtherSceneName = "Lobby";
    private const float SceneWaitSeconds = 2f;

    private bool _isReady;
    private bool _isInProgress;
    private bool _wasCursorVisible;
    private CursorLockMode _previousLockState;

    private IEnumerator Start()
    {
        // RoomUITester가 Start에서 커서를 숨긴 뒤에 처리한다.
        yield return null;
        PopupUI.Instance.OpenChanged += OnPopupOpenChanged;
        _isReady = true;

        // 팝업이 열린 채로 씬이 바뀌었으면 알림이 다시 오지 않는다.
        if (PopupUI.Instance.IsOpen)
        {
            OnPopupOpenChanged(true);
        }
    }

    private void LateUpdate()
    {
        // 에셋의 예제 카메라는 클릭하면 커서를 다시 잠근다. 팝업이 떠 있는 동안에는 풀어 둔다.
        if (_isReady && PopupUI.Instance.IsOpen && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void OnDestroy()
    {
        if (PopupUI.Instance != null)
        {
            PopupUI.Instance.OpenChanged -= OnPopupOpenChanged;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f4Key.wasPressedThisFrame)
        {
            ShowError();
        }

        if (keyboard.f5Key.wasPressedThisFrame)
        {
            ShowConfirm();
        }

        if (keyboard.f10Key.wasPressedThisFrame)
        {
            ToggleProgress();
        }

        if (keyboard.f11Key.wasPressedThisFrame)
        {
            ShowProgress();
            ShowError();
            ShowConfirm();
        }

        if (keyboard.f12Key.wasPressedThisFrame)
        {
            StartCoroutine(VisitOtherScene());
        }
    }

    private void ShowError()
    {
        PopupUI.Instance.ShowMessage("입장할 수 없습니다", "방이 꽉 찼습니다.\n다른 방을 선택해 주세요.",
            () => Debug.Log("[PopupUITester] 오류 닫음"));
    }

    private void ShowConfirm()
    {
        PopupUI.Instance.ShowConfirm("방에서 나가기", "<b>민트 님과 함께 로비로 이동합니다.\n방에서 나가겠습니까?", "나가기", "취소",
            () => Debug.Log("[PopupUITester] 나가기 선택"),
            () => Debug.Log("[PopupUITester] 취소 선택"));
    }

    private void ToggleProgress()
    {
        if (!_isInProgress)
        {
            ShowProgress();
            return;
        }

        _isInProgress = false;
        PopupUI.Instance.HideProgress();
    }

    private void ShowProgress()
    {
        _isInProgress = true;
        PopupUI.Instance.ShowProgress("접속 중", "방에 들어가고 있습니다.");
    }

    // 돌아오면 이 씬의 PopupUI와 테스터가 하나씩 더 생긴다. 새 PopupUI는 스스로 사라지고, 테스터는 새것만 남긴다.
    private IEnumerator VisitOtherScene()
    {
        string firstSceneName = SceneManager.GetActiveScene().name;
        DontDestroyOnLoad(gameObject);

        yield return SceneManager.LoadSceneAsync(OtherSceneName);
        ShowError();
        yield return new WaitForSecondsRealtime(SceneWaitSeconds);

        // 돌아온 씬에는 새 테스터가 있으므로 커서와 키는 그쪽에 맡긴다.
        enabled = false;
        yield return SceneManager.LoadSceneAsync(firstSceneName);

        // 새로 생긴 PopupUI는 프레임이 끝날 때 사라지므로 다음 프레임에 센다.
        yield return null;

        int popupCount = FindObjectsByType<PopupUI>(FindObjectsSortMode.None).Length;
        Debug.Log($"[PopupUITester] {firstSceneName}으로 돌아옴. PopupUI {popupCount}개");
        Destroy(gameObject);
    }

    // 커서를 숨긴 화면에서도 팝업의 버튼을 누를 수 있게 한다.
    private void OnPopupOpenChanged(bool isOpen)
    {
        if (isOpen)
        {
            _wasCursorVisible = Cursor.visible;
            _previousLockState = Cursor.lockState;
        }

        Cursor.visible = isOpen || _wasCursorVisible;
        Cursor.lockState = isOpen ? CursorLockMode.None : _previousLockState;
    }
}
