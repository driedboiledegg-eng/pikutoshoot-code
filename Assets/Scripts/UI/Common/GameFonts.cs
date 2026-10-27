using UnityEngine;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 日本語が表示できるフォントを、どこからでも取得できるようにする
//
// コードで作るUI（チュートリアルなど）はInspectorでフォントを
// 指定できないため、Resourcesから読み込む。
// TMPの標準フォント（LiberationSans）は日本語を持っておらず、
// そのまま使うと文字化けするので必ずこれを使う。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GameFonts
{
    // ★ 2026-10-16 DotGothic16（ドット絵のゴシック体）に変更。読みやすさのため。無ければ以前の Dela Gothic One
    const string JapaneseFontPath = "Fonts/DotGothic16-Regular SDF";
    const string FallbackFontPath = "Fonts/DelaGothicOne-Regular SDF";

    private static TMP_FontAsset japanese;
    private static bool searched;

    public static TMP_FontAsset Japanese
    {
        get
        {
            if (searched) return japanese;
            searched = true;

            japanese = Resources.Load<TMP_FontAsset>(JapaneseFontPath);
            if (japanese == null) japanese = Resources.Load<TMP_FontAsset>(FallbackFontPath);

            if (japanese == null)
            {
                Debug.LogWarning(
                    $"日本語フォントが見つかりません：Resources/{JapaneseFontPath}");

                // 保険：シーン上のテキストからフォントを借りる
                TextMeshProUGUI anyText =
                    Object.FindObjectOfType<TextMeshProUGUI>(true);
                if (anyText != null) japanese = anyText.font;
            }

            return japanese;
        }
    }

    // ★ 2026-10-27：太い見出し用（スキル・敵を選んだ時の名前や大きな数字）。Dela Gothic One
    private static TMP_FontAsset heavy;
    private static bool heavySearched;
    public static TMP_FontAsset Heavy
    {
        get
        {
            if (heavySearched) return heavy;
            heavySearched = true;
            heavy = Resources.Load<TMP_FontAsset>(FallbackFontPath);
            if (heavy == null) heavy = Japanese;
            return heavy;
        }
    }

    // ★ 文字のフォントを太い見出し用に替える。マテリアルも一緒に渡す
    //   （替えた直後はマテリアルがまだ無く、続けて縁取り（outlineWidth）を付けると NullReference になる）
    public static void UseHeavy(TMP_Text t)
    {
        if (t == null || Heavy == null) return;
        t.font = Heavy;
        if (Heavy.material != null) t.fontSharedMaterial = Heavy.material;
    }
}
