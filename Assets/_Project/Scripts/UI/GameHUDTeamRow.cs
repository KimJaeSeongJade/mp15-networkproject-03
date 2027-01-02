using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 경기 화면의 팀 한 줄. 점령 게이지를 보여 준다. Prefab에서는 꺼 두고, 게이지를 받으면 켠다.
public class GameHUDTeamRow : MonoBehaviour
{
    [SerializeField] private Image _emblem;
    [Tooltip("게이지만큼 오른쪽으로 차는 막대")]
    [SerializeField] private RectTransform _gaugeFill;
    [SerializeField] private TMP_Text _percentText;
    [SerializeField] private GameObject _myTeamHighlight;

    public Image Emblem => _emblem;

    // progress는 0부터 1
    public void SetGauge(float progress)
    {
        float clampedProgress = Mathf.Clamp01(progress);
        _gaugeFill.anchorMax = new Vector2(clampedProgress, 1f);

        // 다 차기 전에 100%로 보이지 않게 내림한다.
        _percentText.SetText("{0}%", Mathf.Floor(clampedProgress * 100f));
        gameObject.SetActive(true);
    }

    public void SetMyTeam(bool isMyTeam)
    {
        _myTeamHighlight.SetActive(isMyTeam);
    }
}
