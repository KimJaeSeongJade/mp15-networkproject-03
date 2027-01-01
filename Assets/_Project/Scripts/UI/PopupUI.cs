using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 모든 화면이 함께 쓰는 팝업. 오류, 확인, 진행 중을 보여 주고 뒤의 버튼이 눌리지 않게 막는다.
// Login 씬의 루트에 하나만 두며, 씬이 바뀌어도 남는다. Login을 거치지 않는 개인 Test Scene에는 이 Prefab을 따로 놓는다.
// 버튼이 눌리려면 씬마다 EventSystem이 있어야 한다.
public class PopupUI : MonoBehaviour
{
    private const string OkText = "확인";

    // 연속으로 눌렀을 때 뒤이어 뜬 팝업의 버튼까지 눌리지 않게, 새로 뜬 뒤 클릭을 받지 않는 시간(초)
    private const float ClickDelaySeconds = 0.25f;

    [Tooltip("팝업이 없을 때 끄는 묶음. 뒤를 덮는 막도 이 안에 둔다")]
    [SerializeField] private GameObject _content;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _messageText;
    [Tooltip("진행 중일 때 끄는 버튼 묶음")]
    [SerializeField] private GameObject _buttonRow;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private TMP_Text _confirmButtonText;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private TMP_Text _cancelButtonText;

    private readonly Queue<PopupRequest> _waitingRequests = new Queue<PopupRequest>();

    private PopupRequest _currentRequest;
    private bool _canClick;
    private bool _isInProgress;
    private string _progressTitle;
    private string _progressMessage;

    // 이 팝업의 Awake에서 정해지므로, 다른 스크립트는 Start부터 쓴다.
    public static PopupUI Instance { get; private set; }

    public bool IsOpen { get; private set; }

    // 열리고 닫힐 때 알린다. 이 팝업은 커서를 직접 바꾸지 않으므로, 커서를 숨기는 쪽이 받아서 보여 준다.
    // 열린 채로 씬이 바뀔 수 있으니 구독한 뒤 IsOpen도 확인하고, 씬보다 오래 남으니 사라질 때 구독을 해제한다.
    public event Action<bool> OpenChanged;

    private void Awake()
    {
        // Login으로 돌아오면 하나가 더 생긴다. 먼저 있던 쪽을 남긴다.
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 내용에 닉네임이 들어갈 수 있다.
        RoomUI.ShowAsTyped(_titleText);
        RoomUI.ShowAsTyped(_messageText);

        _confirmButton.onClick.AddListener(OnConfirmClicked);
        _cancelButton.onClick.AddListener(OnCancelClicked);
        _content.SetActive(false);
    }

    private void LateUpdate()
    {
        // 막은 마우스만 막는다. 뒤의 버튼이나 입력칸이 선택되어 있으면 Enter 키로 눌리므로 선택을 푼다.
        if (IsOpen && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // 오류나 안내. 이미 떠 있는 오류나 확인이 있으면 닫힌 뒤에 나온다.
    // 버튼을 누르기 전에 씬이 바뀔 수 있으므로, 넘기는 함수는 자기 화면이 사라졌을 때를 확인한다. ShowConfirm도 같다.
    public void ShowMessage(string title, string message, Action onClosed = null)
    {
        AddRequest(new PopupRequest(title, message, OkText, cancelText: null, onClosed, onCanceled: null));
    }

    // 둘 중 하나를 고르게 한다. 이미 떠 있는 오류나 확인이 있으면 닫힌 뒤에 나온다.
    public void ShowConfirm(string title, string message, string confirmText, string cancelText,
        Action onConfirmed, Action onCanceled = null)
    {
        AddRequest(new PopupRequest(title, message, confirmText, cancelText, onConfirmed, onCanceled));
    }

    // 버튼이 없는 진행 중 표시. 실패하거나 부른 화면이 먼저 사라질 때도 HideProgress를 불러야 화면이 풀린다.
    // 하나만 있으므로 다시 부르면 내용이 바뀐다. 오류나 확인이 있으면 그것을 먼저 보여 주고 돌아온다.
    public void ShowProgress(string title, string message)
    {
        _isInProgress = true;
        _progressTitle = title;
        _progressMessage = message;
        Refresh();
    }

    // 누가 켰는지 구분하지 않는다. 앞 작업이 끝난 뒤에 다음 작업의 진행 중을 켠다.
    public void HideProgress()
    {
        _isInProgress = false;
        Refresh();
    }

    private void AddRequest(PopupRequest request)
    {
        _waitingRequests.Enqueue(request);
        Refresh();
    }

    private void Refresh()
    {
        if (_currentRequest == null && _waitingRequests.Count > 0)
        {
            _currentRequest = _waitingRequests.Dequeue();
            StartCoroutine(DelayClicks());
        }

        if (_currentRequest != null)
        {
            ShowRequest(_currentRequest);
        }
        else if (_isInProgress)
        {
            ShowTexts(_progressTitle, _progressMessage);
            _buttonRow.SetActive(false);
        }

        SetOpen(_currentRequest != null || _isInProgress);
    }

    private IEnumerator DelayClicks()
    {
        _canClick = false;

        // 씬을 불러오느라 화면이 멈추면 그동안 누른 클릭이 다음 프레임에 들어온다. 그 프레임을 넘긴 뒤부터 잰다.
        yield return null;
        yield return new WaitForSecondsRealtime(ClickDelaySeconds);
        _canClick = true;
    }

    private void ShowRequest(PopupRequest request)
    {
        bool hasCancel = request.CancelText != null;

        ShowTexts(request.Title, request.Message);
        _confirmButtonText.text = request.ConfirmText;
        _cancelButtonText.text = request.CancelText;
        _cancelButton.gameObject.SetActive(hasCancel);
        _buttonRow.SetActive(true);
    }

    private void ShowTexts(string title, string message)
    {
        _titleText.text = title;
        _messageText.text = message;
    }

    private void SetOpen(bool isOpen)
    {
        if (IsOpen == isOpen)
        {
            return;
        }

        IsOpen = isOpen;
        _content.SetActive(isOpen);
        OpenChanged?.Invoke(isOpen);
    }

    private void OnConfirmClicked()
    {
        CloseCurrent(_currentRequest.OnConfirmed);
    }

    private void OnCancelClicked()
    {
        CloseCurrent(_currentRequest.OnCanceled);
    }

    // 받은 함수가 바로 다음 팝업을 띄우면 닫혔다가 열린 것으로 알리지 않도록, 함수를 부른 뒤에 화면을 고친다.
    private void CloseCurrent(Action callback)
    {
        if (!_canClick)
        {
            return;
        }

        _currentRequest = null;

        try
        {
            callback?.Invoke();
        }
        finally
        {
            // 받은 함수에서 오류가 나도 팝업이 화면을 막은 채로 남지 않게 한다.
            Refresh();
        }
    }
}
