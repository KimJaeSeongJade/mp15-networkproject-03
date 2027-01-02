using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 경기 화면. 받은 값을 보여 주고 버튼이 눌렸다고 알리기만 한다.
// 점령 판정, 시간, 커서는 여기서 정하지 않는다. 값이 바뀌면 맡은 쪽에서 함수를 다시 부른다.
public class GameHUD : MonoBehaviour
{
    private const int SecondsPerMinute = 60;

    [Header("점령")]
    [SerializeField] private TMP_Text _remainingTimeText;
    [Tooltip("점령 중인 팀의 문양. 점령 중일 때만 보인다")]
    [SerializeField] private Image _zoneEmblem;
    [SerializeField] private TMP_Text _zoneText;
    [Tooltip("팀 순서대로 네 개")]
    [SerializeField] private GameHUDTeamRow[] _teamRows;

    [Header("아이템과 기본 공격")]
    [Tooltip("1번 칸, 2번 칸 순서")]
    [SerializeField] private GameHUDItemSlot[] _itemSlots;
    [Tooltip("남은 대기 시간만큼 위로 차오르는 덮개")]
    [SerializeField] private RectTransform _attackCooldownCover;
    [SerializeField] private TMP_Text _attackCooldownText;

    [Header("짝 끌어올리기")]
    [SerializeField] private GameObject _pullPrompt;

    [Header("Esc 메뉴")]
    [SerializeField] private GameObject _menu;
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _leaveButton;

    public event Action ContinueClicked;
    public event Action LeaveClicked;

    private void Awake()
    {
        _continueButton.onClick.AddListener(OnContinueClicked);
        _leaveButton.onClick.AddListener(OnLeaveClicked);
    }

    // 모든 화면이 같은 값을 보도록, 판정 담당이 정한 끝나는 시각에서 구한 남은 초를 올림해 넣는다.
    public void SetRemainingTime(int remainingSeconds)
    {
        _remainingTimeText.text = $"{remainingSeconds / SecondsPerMinute}:{remainingSeconds % SecondsPerMinute:00}";
    }

    // teamIndex는 0부터 3, progress는 0부터 1. 부르지 않은 팀의 줄은 보이지 않는다.
    public void SetTeamGauge(int teamIndex, float progress)
    {
        _teamRows[teamIndex].SetGauge(progress);
    }

    public void SetMyTeam(int teamIndex)
    {
        for (int i = 0; i < _teamRows.Length; i++)
        {
            _teamRows[i].SetMyTeam(i == teamIndex);
        }
    }

    // 구역에 아무도 없다.
    public void ShowZoneEmpty()
    {
        ShowZone("구역 비어 있음", false);
    }

    // 한 팀 2명이 모두 있고 다른 팀이 없어 게이지가 오르는 중이다.
    public void ShowZoneCapturing(int teamIndex)
    {
        Image teamEmblem = _teamRows[teamIndex].Emblem;
        _zoneEmblem.sprite = teamEmblem.sprite;
        _zoneEmblem.color = teamEmblem.color;
        ShowZone("점령 중", true);
    }

    // 구역에 사람은 있지만 게이지가 오르지 않는다. 한 팀 1명만 있을 때와 두 팀 이상이 있을 때 모두 부른다.
    public void ShowZoneStopped()
    {
        ShowZone("점령 멈춤", false);
    }

    // 칸 번호는 ItemSlots와 같이 1과 2를 쓴다.
    // TODO(#70): ItemSlots에 칸 내용, 선택한 칸, 쓰는 중에 줄어드는 남은 시간을 읽을 값과 바뀔 때의 알림이 아직 없다.
    // 생기면 아래 세 함수에 연결한다. 그 전에는 GameHUDTester의 시험 값으로만 본다.
    public void SetItem(int slotNumber, ItemData data, int remainingUses, float remainingSeconds)
    {
        _itemSlots[slotNumber - 1].SetItem(data, remainingUses, remainingSeconds);
    }

    public void ClearItem(int slotNumber)
    {
        _itemSlots[slotNumber - 1].Clear();
    }

    // 선택한 칸이 없으면 0을 넣는다.
    public void SetSelectedSlot(int slotNumber)
    {
        for (int i = 0; i < _itemSlots.Length; i++)
        {
            _itemSlots[i].SetSelected(i + 1 == slotNumber);
        }
    }

    // 대기하는 동안 매 프레임 부르고, 끝나면 남은 시간에 0을 넣는다.
    public void SetAttackCooldown(float remainingSeconds, float totalSeconds)
    {
        bool isCoolingDown = remainingSeconds > 0f;
        _attackCooldownCover.gameObject.SetActive(isCoolingDown);
        _attackCooldownText.gameObject.SetActive(isCoolingDown);

        if (!isCoolingDown)
        {
            return;
        }

        _attackCooldownCover.anchorMax = new Vector2(1f, Mathf.Clamp01(remainingSeconds / totalSeconds));
        ShowTenths(_attackCooldownText, remainingSeconds);
    }

    // TODO(#70): 플레이어 Prefab에도 ChainPull이 켜고 끄는 안내가 있다. 함께 쓰면 두 개가 뜨므로 연결할 때 하나만 남긴다.
    // 이 안내를 쓰면 ChainPull의 안내를 빼고 끌어올릴 수 있는지를 받아 온다. ChainPull의 안내를 쓰면 이 함수와 PullPrompt를 지운다.
    public void SetPullPromptVisible(bool isVisible)
    {
        _pullPrompt.SetActive(isVisible);
    }

    // 커서를 보이고 숨기는 쪽에서 함께 부른다. 이 화면은 커서를 직접 바꾸지 않는다.
    public void SetMenuOpen(bool isOpen)
    {
        _menu.SetActive(isOpen);
    }

    // 남은 시간이 있는데 0.0으로 보이지 않게 올림한다. 매 프레임 불려도 문자열을 새로 만들지 않는다.
    public static void ShowTenths(TMP_Text text, float seconds)
    {
        text.SetText("{0:1}", Mathf.Ceil(seconds * 10f) / 10f);
    }

    private void ShowZone(string message, bool isCapturing)
    {
        _zoneText.text = message;
        _zoneEmblem.gameObject.SetActive(isCapturing);
    }

    private void OnContinueClicked()
    {
        ContinueClicked?.Invoke();
    }

    private void OnLeaveClicked()
    {
        LeaveClicked?.Invoke();
    }
}
