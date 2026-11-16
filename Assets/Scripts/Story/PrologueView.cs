using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プロローグ：村に伝わるおとぎ話（0章①の目覚めの前）。docs/STORY_IMPL.md §7
//
// 人間の側から語られる伝承として、世界観を短く見せる（説明役は置かない）。
// 語っているのは人間側の物語なので、9章の反転（魔物に見えていたのは人だった）への伏線にもなる。
//   真っ暗な画面に、1文ずつ浮かび上がる。タップで次へ。右上の「スキップ」で飛ばせる
//   最後の文が消えたら真っ暗なまま終わり、そのまま①の「暗転から明ける」につながる
// 一度見たら StoryProgress のフラグ（prologue_seen）を立て、次からは出さない（確認用の設定がONなら毎回出す）。
// 文言は下の Pages（2026-11-15 決定の 6 文）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PrologueView : MonoBehaviour
{
    public const string SeenFlag = "prologue_seen";

    // 1枚ずつ表示する文（2026-11-15 相談用チャットで決まった 6 文）
    static readonly string[] Pages =
    {
        "むかし、空が黒くそまった時代があった。",
        "黒い空は、三人の英雄によって晴らされた。",
        "英雄たちは、のこったものを、\n深い海の底にしずめた。",
        "やがて海はしりぞき、\n人びとは、そのわけを忘れた。",
        "ただ、夜ごと海のあった方へ\n見回りの灯りを出す、ならわしだけがのこった。",
        "その夜、灯りの先で、\nなにかが目をさました。",
    };

    static readonly Color TextColor = new Color(0.93f, 0.88f, 0.78f, 1f);   // 古い紙のような暖かい白

    bool finished;
    public bool Finished => finished;

    // 見せる必要があれば始める（無ければ null）
    public static PrologueView StartIfNeeded()
    {
        if (StoryProgress.HasFlag(SeenFlag) && !StorySettings.Instance.debugPlayChapter0) return null;
        return new GameObject("Prologue").AddComponent<PrologueView>();
    }

    Image black;
    TextMeshProUGUI text, skip;

    // 作った瞬間に真っ暗にする（ステージの最初の1フレームを見せない）
    void Awake()
    {
        Sound.StartStoryBgm();   // ★ 2026-11-13 ストーリーの曲（おとぎ話の語り）。終わったら OnDestroy で戦闘の曲に戻す
        RectTransform root = StoryUI.Ensure().Root;

        // 真っ暗な背景（一番上に重ねる）
        black = UITheme.NewPanel(root, Color.black, "PrologueBlack");
        black.sprite = null;
        black.type = Image.Type.Simple;
        UITheme.Stretch(black.rectTransform);
        black.transform.SetAsLastSibling();

        text = UITheme.NewText(black.rectTransform, "", 40f, TextColor, TextAlignmentOptions.Center, "Text");
        UITheme.Inset(text.rectTransform, 80f, 300f, 80f, 300f);
        text.lineSpacing = 30f;

        skip = UITheme.NewText(black.rectTransform, "スキップ", 28f,
            new Color(TextColor.r, TextColor.g, TextColor.b, 0.6f), TextAlignmentOptions.Right, "Skip");
        UITheme.PlaceTopRight(skip.rectTransform, 40f, 60f, 240f, 60f);
    }

    IEnumerator Start()
    {
        bool skipped = false;
        foreach (string page in Pages)
        {
            text.text = page;
            // 浮かび上がる
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.2f)
            {
                text.alpha = t;
                if (TappedSkip(skip.rectTransform)) { skipped = true; break; }
                yield return null;
            }
            if (skipped) break;
            text.alpha = 1f;

            // タップで次へ（読まなくても、しばらくしたら次へ）
            float wait = 0f;
            while (wait < 6f)
            {
                if (TappedSkip(skip.rectTransform)) { skipped = true; break; }
                if (Tapped()) break;
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            if (skipped) break;

            // 消える
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.8f)
            {
                text.alpha = t;
                yield return null;
            }
            text.alpha = 0f;
            yield return new WaitForSecondsRealtime(0.3f);
        }

        // 真っ暗なまま終わる（このあと①の「暗転から明ける」が続く）
        text.text = "";
        skip.text = "";
        StoryProgress.SetFlag(SeenFlag);
        finished = true;
        yield return new WaitForSecondsRealtime(0.5f);
        Destroy(black.gameObject);
        Destroy(gameObject);
    }

    // ★ 2026-11-13 プロローグを閉じたら（スキップしても）元の戦闘の曲に戻す
    void OnDestroy() => Sound.EndStoryBgm();

    static bool Tapped() =>
        Input.GetMouseButtonUp(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended);

    // 右上の「スキップ」の辺りをタップしたか
    static bool TappedSkip(RectTransform skip)
    {
        if (!Tapped()) return false;
        Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        Vector3[] c = new Vector3[4];
        skip.GetWorldCorners(c);
        // 押しやすいよう、少し広めに受け付ける
        Rect r = Rect.MinMaxRect(c[0].x - 40f, c[0].y - 40f, c[2].x + 40f, c[2].y + 40f);
        return r.Contains(pos);
    }
}
