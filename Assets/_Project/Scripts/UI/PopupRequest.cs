using System;

// 차례를 기다리는 팝업 하나의 내용. CancelText가 없으면 버튼이 하나다.
public class PopupRequest
{
    public PopupRequest(string title, string message, string confirmText, string cancelText,
        Action onConfirmed, Action onCanceled)
    {
        Title = title;
        Message = message;
        ConfirmText = confirmText;
        CancelText = cancelText;
        OnConfirmed = onConfirmed;
        OnCanceled = onCanceled;
    }

    public string Title { get; }
    public string Message { get; }
    public string ConfirmText { get; }
    public string CancelText { get; }
    public Action OnConfirmed { get; }
    public Action OnCanceled { get; }
}
