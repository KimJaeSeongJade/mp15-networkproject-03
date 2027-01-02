using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 경기 화면의 아이템 한 칸. 아이콘이 아직 없는 아이템은 이름으로 보여 준다.
public class GameHUDItemSlot : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [Tooltip("남은 횟수나 시간")]
    [SerializeField] private TMP_Text _amountText;
    [SerializeField] private GameObject _selectedFrame;

    // 누르는 동안 쓰는 아이템과 보유형은 남은 시간을, 나머지는 남은 횟수를 보여 준다.
    public void SetItem(ItemData data, int remainingUses, float remainingSeconds)
    {
        bool hasIcon = data.Icon != null;
        _icon.sprite = data.Icon;
        _icon.gameObject.SetActive(hasIcon);
        _nameText.text = hasIcon ? string.Empty : data.DisplayName;

        if (data.Trigger == ItemTrigger.AttackHold || data.Trigger == ItemTrigger.Passive)
        {
            GameHUD.ShowTenths(_amountText, remainingSeconds);
            return;
        }

        _amountText.SetText("x{0}", remainingUses);
    }

    public void Clear()
    {
        _icon.gameObject.SetActive(false);
        _nameText.text = string.Empty;
        _amountText.text = string.Empty;
    }

    public void SetSelected(bool isSelected)
    {
        _selectedFrame.SetActive(isSelected);
    }
}
