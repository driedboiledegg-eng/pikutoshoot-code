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
    const string JapaneseFontPath = "Fonts/DelaGothicOne-Regular SDF";

    private static TMP_FontAsset japanese;
    private static bool searched;

    public static TMP_FontAsset Japanese
    {
        get
        {
            if (searched) return japanese;
            searched = true;

            japanese = Resources.Load<TMP_FontAsset>(JapaneseFontPath);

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
}
