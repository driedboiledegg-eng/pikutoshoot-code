using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 章クリアの上乗せを、結果の画面で 1 つずつ足して見せる（2026-11-22 強弱）
//
// 以前は 1 行の知らせ「n章 突破：能力上昇」だけ。何がどれだけ上がったかが見えなかった。
//   ① 板が出る（「n章 突破」）
//   ② 体力 → 魔力 → スキルコスト → 攻撃力 の順に、1 行ずつ：
//      前の数字が出る → 緑の「+40」が飛び出す → 数字へ吸い込まれて、数字が数え上がって光る
//   ③ 少し残って消える
// 押す物は無い（下のボタンを邪魔しない）。画面が替わったらすぐ消す。
// 強化そのものは ChapterClearBonus（ここは見せるだけ）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ChapterBonusReveal : MonoBehaviour
{
    const int Rows = 4;
    const float RowH = 56f, PanelW = 600f, TitleH = 74f;
    const float InTime = 0.25f, RowIn = 0.14f, ChipPop = 0.2f, ChipFly = 0.16f, CountTime = 0.26f, HoldTime = 1.5f, OutTime = 0.35f;
    static readonly Color Gold = new Color(1f, 0.86f, 0.42f, 1f);
    static readonly Color Green = new Color(0.52f, 0.95f, 0.5f, 1f);
    static readonly Color Paper = new Color(0.93f, 0.9f, 0.82f, 1f);

    static ChapterBonusReveal instance;

    CanvasGroup group;
    RectTransform panel;
    TextMeshProUGUI title;
    readonly RectTransform[] rowRect = new RectTransform[Rows];
    readonly CanvasGroup[] rowGroup = new CanvasGroup[Rows];
    readonly TextMeshProUGUI[] label = new TextMeshProUGUI[Rows];
    readonly TextMeshProUGUI[] value = new TextMeshProUGUI[Rows];
    readonly TextMeshProUGUI[] chip = new TextMeshProUGUI[Rows];
    readonly Image[] flash = new Image[Rows];
    Coroutine running;

    struct Row { public string name; public float from, to; public string suffix, plus; }

    // chaptersNow：今クリアした章の数（上乗せは入った後）。gained：今回増えた章の数（ふつう 1）
    public static void Show(int chaptersNow, int gained, float delay)
    {
        if (gained <= 0) return;
        Ensure();
        float hp = HomeKinds.PlayerMaxHp(), mp = HomeKinds.PlayerMaxMp();
        int cost = GameManager.SkillCostLimit;
        int atkPct = Mathf.RoundToInt(ChapterClearBonus.AttackRatePerChapter * 100f);
        Row[] rows =
        {
            new Row { name = "体力", from = hp - ChapterClearBonus.HpPerChapter * gained, to = hp, suffix = "", plus = "+" + ChapterClearBonus.HpPerChapter * gained },
            new Row { name = "魔力", from = mp - ChapterClearBonus.MpPerChapter * gained, to = mp, suffix = "", plus = "+" + ChapterClearBonus.MpPerChapter * gained },
            new Row { name = "スキルコスト", from = cost - ChapterClearBonus.SkillCostPerChapter * gained, to = cost, suffix = "", plus = "+" + ChapterClearBonus.SkillCostPerChapter * gained },
            new Row { name = "攻撃力", from = 100 + atkPct * (chaptersNow - gained), to = 100 + atkPct * chaptersNow, suffix = "%", plus = "+" + atkPct * gained + "%" },
        };
        if (instance.running != null) instance.StopCoroutine(instance.running);
        instance.running = instance.StartCoroutine(instance.Play(chaptersNow, rows, delay));
    }

    static void Ensure()
    {
        if (instance != null) return;
        GameObject obj = new GameObject("ChapterBonusReveal");
        DontDestroyOnLoad(obj);
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 497;
        CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        instance = obj.AddComponent<ChapterBonusReveal>();
        instance.Build();
        SceneManager.activeSceneChanged += (a, b) => { if (instance != null) instance.Hide(); };
    }

    void Build()
    {
        Image back = UIArt.Icon(transform, GeneratedSprites.RoundedRect, "Panel");
        back.type = Image.Type.Sliced;
        back.preserveAspect = false;
        back.color = new Color(0.06f, 0.05f, 0.1f, 0.92f);
        back.raycastTarget = false;
        panel = back.rectTransform;
        // ★ 2026-12-08 0.8 → 0.4：上の方だと結果の画面の NEW の札（初めて手に入れた物）にかぶっていた。
        //   手に入れた物の一覧の下の空いている辺り（「次」の帯とボタンより上）に出す
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.4f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(PanelW, TitleH + Rows * RowH + 22f);
        group = panel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false; group.interactable = false;

        Image edge = UIArt.Icon(panel, GeneratedSprites.RoundedRectOutline, "Edge");
        edge.type = Image.Type.Sliced; edge.preserveAspect = false; edge.raycastTarget = false;
        edge.color = new Color(Gold.r, Gold.g, Gold.b, 0.7f);
        UITheme.Stretch(edge.rectTransform, 0f, 0f, 0f, 0f);

        title = UITheme.NewText(panel, "", 44f, Gold, TextAlignmentOptions.Center, "Title");
        Top(title.rectTransform, 0f, TitleH, 0f, 0f);
        title.raycastTarget = false;

        for (int i = 0; i < Rows; i++)
        {
            RectTransform r = UITheme.NewRect("Row" + i, panel);
            Top(r, TitleH + i * RowH, RowH, 40f, 40f);
            rowRect[i] = r;
            rowGroup[i] = r.gameObject.AddComponent<CanvasGroup>();

            flash[i] = UIArt.Icon(r, GeneratedSprites.SoftBand, "Flash");
            flash[i].preserveAspect = false; flash[i].raycastTarget = false;
            UITheme.Stretch(flash[i].rectTransform, -20f, 4f, -20f, 4f);

            label[i] = UITheme.NewText(r, "", 34f, new Color(Paper.r, Paper.g, Paper.b, 0.8f), TextAlignmentOptions.Left, "Label");
            UITheme.Stretch(label[i].rectTransform, 0f, 0f, 0f, 0f);
            value[i] = UITheme.NewText(r, "", 42f, Paper, TextAlignmentOptions.Right, "Value");
            UITheme.Stretch(value[i].rectTransform, 0f, 0f, 150f, 0f);
            chip[i] = UITheme.NewText(r, "", 38f, Green, TextAlignmentOptions.Right, "Plus");
            UITheme.Stretch(chip[i].rectTransform, 0f, 0f, 0f, 0f);
            label[i].raycastTarget = value[i].raycastTarget = chip[i].raycastTarget = false;
            label[i].enableWordWrapping = value[i].enableWordWrapping = chip[i].enableWordWrapping = false;
        }
        panel.gameObject.SetActive(false);
    }

    // 上からの位置と高さで置く（左右は余白）
    static void Top(RectTransform rt, float top, float height, float left, float right)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(left, -top - height);
        rt.offsetMax = new Vector2(-right, -top);
    }

    void Hide()
    {
        if (running != null) { StopCoroutine(running); running = null; }
        if (panel != null) panel.gameObject.SetActive(false);
    }

    IEnumerator Play(int chapters, Row[] rows, float delay)
    {
        panel.gameObject.SetActive(false);
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        title.text = chapters + "章 突破";
        for (int i = 0; i < Rows; i++)
        {
            label[i].text = rows[i].name;
            value[i].text = Format(rows[i].from, rows[i].suffix);
            value[i].color = Paper;
            value[i].rectTransform.localScale = Vector3.one;
            chip[i].text = rows[i].plus;
            chip[i].rectTransform.localScale = Vector3.zero;
            chip[i].rectTransform.anchoredPosition = Vector2.zero;
            chip[i].color = Green;
            rowGroup[i].alpha = 0f;
            SetA(flash[i], Green, 0f);
        }
        group.alpha = 0f;
        panel.localScale = Vector3.one * 0.9f;
        panel.gameObject.SetActive(true);

        // ─── ① 板が出る ───
        float t = 0f;
        while (t < InTime)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / InTime);
            group.alpha = p;
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.9f, 1f, EaseOutBack(p));
            yield return null;
        }
        group.alpha = 1f; panel.localScale = Vector3.one;

        // ─── ② 1 行ずつ足す ───
        for (int i = 0; i < Rows; i++)
        {
            RectTransform cr = chip[i].rectTransform;
            t = 0f;
            while (t < RowIn)   // 行が左から入る（前の数字）
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / RowIn);
                rowGroup[i].alpha = p;
                label[i].rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-30f, 0f, p), 0f);
                yield return null;
            }
            rowGroup[i].alpha = 1f;
            label[i].rectTransform.anchoredPosition = Vector2.zero;

            t = 0f;
            while (t < ChipPop)   // 緑の +n が飛び出す
            {
                t += Time.unscaledDeltaTime;
                cr.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, EaseOutBack(Mathf.Clamp01(t / ChipPop)));
                yield return null;
            }
            cr.localScale = Vector3.one;
            Haptics.Light();

            t = 0f;
            while (t < CountTime)   // +n が数字へ寄って小さくなり、数字が数え上がって光る
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / CountTime);
                float fly = Mathf.Clamp01(t / ChipFly);
                cr.anchoredPosition = new Vector2(-60f * fly * fly, 0f);
                cr.localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, fly);
                value[i].text = Format(Mathf.Lerp(rows[i].from, rows[i].to, p), rows[i].suffix);
                float bump = Mathf.Sin(p * Mathf.PI);
                value[i].rectTransform.localScale = Vector3.one * (1f + 0.22f * bump);
                value[i].color = Color.Lerp(Paper, Green, bump);
                SetA(flash[i], Green, bump * 0.28f);
                yield return null;
            }
            value[i].text = Format(rows[i].to, rows[i].suffix);
            value[i].rectTransform.localScale = Vector3.one;
            value[i].color = Color.Lerp(Paper, Gold, 0.45f);
            cr.anchoredPosition = Vector2.zero;
            cr.localScale = Vector3.one * 0.72f;
            chip[i].color = new Color(Green.r, Green.g, Green.b, 0.75f);
            SetA(flash[i], Green, 0f);
            yield return new WaitForSecondsRealtime(0.05f);
        }

        // ─── ③ 少し残って消える ───
        yield return new WaitForSecondsRealtime(HoldTime);
        t = 0f;
        while (t < OutTime)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / OutTime);
            group.alpha = 1f - p;
            panel.anchoredPosition = new Vector2(0f, 30f * p * p);
            yield return null;
        }
        panel.anchoredPosition = Vector2.zero;
        panel.gameObject.SetActive(false);
        running = null;
    }

    static string Format(float v, string suffix) => Mathf.RoundToInt(v) + suffix;

    static void SetA(Image img, Color c, float a)
    {
        c.a = Mathf.Clamp01(a);
        img.color = c;
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.8f, c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
