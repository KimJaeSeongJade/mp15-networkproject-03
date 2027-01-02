using TMPro;

// 여러 화면이 함께 쓰는 글자 설정.
public static class UIText
{
    // 닉네임이 들어가는 글자에 쓴다. <size> 태그나 \n을 넣어도 글자 그대로 보이게 한다.
    public static void ShowAsTyped(TMP_Text text)
    {
        text.richText = false;
        text.parseCtrlCharacters = false;
    }
}
