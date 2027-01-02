using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 우리 글꼴에 없는 글자(드문 한글, 한자, 이모지 등)를 Windows 글꼴로 보여 준다. 모든 TextMeshPro 글자에 적용된다.
// 글꼴 에셋으로 만들면 새 글자가 나올 때마다 파일이 바뀌므로, 실행할 때 메모리에만 만든다.
public static class UIFallbackFonts
{
    private const string StyleName = "Regular";

    // 글자를 만드는 크기. 크면 선명하지만 처음 나온 글자를 만들 때 오래 걸린다. 가장 큰 UI 글자(46)에 맞췄다.
    private const int PointSize = 46;

    // 앞에서부터 찾는다. 맑은 고딕에 모든 한글이 있다. 나머지는 악센트가 있는 글자와 흑백 이모지를 맡는다.
    private static readonly string[] FamilyNames = { "Malgun Gothic", "Segoe UI", "Segoe UI Symbol" };

    private static readonly List<TMP_FontAsset> CreatedFonts = new List<TMP_FontAsset>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Add()
    {
        foreach (string familyName in FamilyNames)
        {
            // PC에 없는 글꼴이면 null이다. 그 글꼴만 빼고 계속한다.
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(familyName, StyleName, PointSize);

            if (font == null)
            {
                continue;
            }

            CreatedFonts.Add(font);
            TMP_Settings.fallbackFontAssets.Add(font);
        }

        Application.quitting += Remove;
    }

    // Editor에서는 Play를 끝내도 TMP Settings가 메모리에 남으므로 넣은 것을 뺀다.
    private static void Remove()
    {
        Application.quitting -= Remove;

        foreach (TMP_FontAsset font in CreatedFonts)
        {
            TMP_Settings.fallbackFontAssets.Remove(font);
            Object.Destroy(font);
        }

        CreatedFonts.Clear();
    }
}
