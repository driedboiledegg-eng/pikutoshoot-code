using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ★ ステージ中の演出（2026-10-23）：Waveの切り替え・ボスの登場
//   画面のいちばん上に専用の層（Canvas）を作って出す。押す操作は邪魔しない
//   ・Wave：上下から黒い帯 → 後ろで魔法陣が開く → 旗が上から揺れながら降りてきて「第一波」（最後は赤い「最終波」）→ 上へ戻る
//   ・ボス（脅威S・A。Bは短い版）：初めて出た時だけ。時間がゆっくりになり、帯・暗幕・大きな魔法陣、
//     赤い判子「脅威A」がどんと押され（画面が揺れる）、名前が1文字ずつ出て、墨の線が走る
public static class StageCinematics
{
    static Canvas canvas;
    static Runner runner;
    static readonly HashSet<string> introduced = new HashSet<string>();
    static bool hooked;

    class Runner : MonoBehaviour { }

    static RectTransform Root()
    {
        if (!hooked)
        {
            hooked = true;
            SceneManager.sceneLoaded += (s, m) => introduced.Clear();
        }
        if (canvas != null) return (RectTransform)canvas.transform;
        GameObject go = new GameObject("StageCinematics");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 1920f);
        sc.matchWidthOrHeight = 0.5f;
        runner = go.AddComponent<Runner>();
        return (RectTransform)go.transform;
    }

    static readonly string[] Kanji = { "一", "二", "三", "四", "五", "六", "七", "八", "九", "十" };
    static string Num(int n) => n >= 1 && n <= Kanji.Length ? Kanji[n - 1] : n.ToString();

    // ━━━ Waveの切り替え ━━━
    public static void Wave(int index, int total, string specialText = null, Color? specialColor = null)
    {
        RectTransform root = Root();
        bool last = index == total - 1 && total > 1;
        string title = !string.IsNullOrEmpty(specialText) ? specialText : last ? "最終波" : $"第{Num(index + 1)}波";
        string sub = last ? "これが最後の群れ" : $"残り {total - index - 1} 波";
        Color tint = specialColor ?? (last ? new Color(1f, 0.55f, 0.5f) : Color.white);
        runner.StartCoroutine(WaveRoutine(root, title, sub, tint, last || specialColor.HasValue));
    }

    static IEnumerator WaveRoutine(RectTransform root, string title, string sub, Color tint, bool strong)
    {
        RectTransform group = UITheme.NewRect("Wave", root);
        UITheme.Stretch(group);
        CanvasGroup cg = group.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        Image top = Bar(group, true), bottom = Bar(group, false);
        List<Image> circle = UICircle(group, new Vector2(0f, 150f), 760f, new Color(1f, 0.85f, 0.45f, 0.55f), strong ? MagicCircleTextures.Style.Star : MagicCircleTextures.Style.Rune);

        // 旗
        Sprite bannerSprite = UIArt.Get("HUD/wave_banner");
        Image banner = UIArt.Icon(group, bannerSprite != null ? bannerSprite : PaperSprites.Tag, "Banner");
        banner.color = tint;
        RectTransform br = banner.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.pivot = new Vector2(0.5f, 1f);   // 上の棒を支点に揺れる
        br.sizeDelta = new Vector2(820f, 820f * 52f / 145f);
        TextMeshProUGUI big = Text(br, title, 104f, new Vector2(0f, -0.62f), UITheme.LightText);
        big.characterSpacing = 18f;
        TextMeshProUGUI small = Text(group, sub, 38f, new Vector2(0f, -0.06f), new Color(1f, 0.95f, 0.85f, 1f));

        Vector2 home = new Vector2(0f, 330f);
        float t = 0f;
        const float drop = 0.45f, hold = 1.15f, rise = 0.4f;
        if (strong) CameraShake.Shake(0.1f, 0.25f);
        while (t < drop + hold + rise)
        {
            t += Time.unscaledDeltaTime;
            float bars = t < 0.25f ? t / 0.25f : t > drop + hold ? 1f - (t - drop - hold) / rise : 1f;
            SetBars(top, bottom, Mathf.Clamp01(bars));

            // 旗：上から降りて、少し行き過ぎて止まり、揺れが収まる
            float y;
            if (t < drop) y = Mathf.Lerp(900f, home.y, EaseOutBack(t / drop));
            else if (t < drop + hold) y = home.y;
            else y = Mathf.Lerp(home.y, 1000f, Ease((t - drop - hold) / rise));
            br.anchoredPosition = new Vector2(0f, y);
            float swing = t < drop ? 0f : Mathf.Sin((t - drop) * 9f) * 7f * Mathf.Exp(-(t - drop) * 3f);
            br.localRotation = Quaternion.Euler(0f, 0f, swing);

            // 魔法陣：広がりながら回る
            float k = Mathf.Clamp01(t / 0.5f);
            for (int i = 0; i < circle.Count; i++)
            {
                circle[i].rectTransform.localScale = Vector3.one * EaseOutBack(Mathf.Clamp01((t - i * 0.08f) / 0.45f));
                circle[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1 : -1) * t * (30f + i * 25f));
            }
            small.alpha = Mathf.Clamp01((t - drop) / 0.25f) * (t > drop + hold ? 1f - (t - drop - hold) / rise : 1f);
            cg.alpha = t > drop + hold ? 1f - Mathf.Clamp01((t - drop - hold) / rise) : Mathf.Min(1f, k * 2f);
            yield return null;
        }
        Object.Destroy(group.gameObject);
    }

    // ━━━ ボスの登場 ━━━
    public static void BossEntrance(EnemyController e)
    {
        if (e == null || e.profile == null || e.isSummoned) return;
        EnemyClass c = e.profile.enemyClass;
        if (c != EnemyClass.S && c != EnemyClass.A && c != EnemyClass.B) return;
        string key = e.profile.name;
        if (introduced.Contains(key)) return;
        RectTransform root = Root();
        introduced.Add(key);
        runner.StartCoroutine(BossRoutine(root, e.profile, c));
    }

    static IEnumerator BossRoutine(RectTransform root, EnemyProfile profile, EnemyClass c)
    {
        bool major = c != EnemyClass.B;
        Color theme = c == EnemyClass.S ? new Color(1f, 0.8f, 0.3f) : c == EnemyClass.A ? new Color(0.85f, 0.25f, 0.35f) : new Color(1f, 0.6f, 0.25f);
        object slowOwner = new object();
        SlowMotion.Request(slowOwner, major ? 0.25f : 0.5f);

        RectTransform group = UITheme.NewRect("BossIntro", root);
        UITheme.Stretch(group);
        CanvasGroup cg = group.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        Image dim = UITheme.NewPanel(group, new Color(0.05f, 0f, 0.02f, 0f), "Dim");
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        Image top = Bar(group, true), bottom = Bar(group, false);
        List<Image> circle = UICircle(group, new Vector2(0f, 60f), major ? 1100f : 800f, new Color(theme.r, theme.g, theme.b, 0.6f),
            major ? MagicCircleTextures.Style.Star : MagicCircleTextures.Style.Hex);

        // 赤い判子「脅威A」
        Image stamp = UITheme.NewPanel(group, UITheme.Accent, "Stamp");
        stamp.sprite = PaperSprites.Tag; stamp.type = Image.Type.Sliced;
        RectTransform sr = stamp.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(-250f, 230f);
        sr.sizeDelta = new Vector2(260f, 96f);
        sr.localRotation = Quaternion.Euler(0f, 0f, -12f);
        TextMeshProUGUI stampText = Text(sr, $"脅威{c}", 54f, Vector2.zero, UITheme.LightText);
        stamp.gameObject.SetActive(false);

        // 名前（1文字ずつ）と墨の線
        string name = string.IsNullOrEmpty(profile.jobName) ? "???" : profile.jobName;
        TextMeshProUGUI nameText = Text(group, name, major ? 120f : 92f, new Vector2(0f, 0.04f), Color.white);
        nameText.maxVisibleCharacters = 0;
        nameText.characterSpacing = 10f;
        Image ink = UITheme.NewPanel(group, new Color(theme.r * 0.6f, theme.g * 0.2f, theme.b * 0.2f, 0.95f), "Ink");
        ink.sprite = PaperSprites.Rule; ink.type = Image.Type.Sliced;
        RectTransform ir = ink.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
        ir.anchoredPosition = new Vector2(0f, -40f);
        ir.sizeDelta = new Vector2(0f, 26f);
        string subLine = !string.IsNullOrEmpty(profile.affiliation) ? profile.affiliation : major ? "討伐せよ" : "立ちはだかる者";
        TextMeshProUGUI sub = Text(group, subLine, 40f, new Vector2(0f, -0.045f), new Color(1f, 0.9f, 0.8f, 1f));
        sub.alpha = 0f;

        float dur = major ? 2.6f : 1.7f;
        float t = 0f;
        bool stamped = false;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float outK = Mathf.Clamp01((t - (dur - 0.45f)) / 0.45f);
            SetBars(top, bottom, Mathf.Clamp01(t / 0.3f) * (1f - outK));
            dim.color = new Color(0.05f, 0f, 0.02f, 0.55f * Mathf.Clamp01(t / 0.3f) * (1f - outK));
            for (int i = 0; i < circle.Count; i++)
            {
                circle[i].rectTransform.localScale = Vector3.one * EaseOutBack(Mathf.Clamp01((t - 0.1f - i * 0.1f) / 0.5f));
                circle[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1 : -1) * t * (20f + i * 20f));
            }
            // 判子：上から大きく落ちてきて、どんと押される
            float st = (t - 0.35f) / 0.18f;
            if (st > 0f)
            {
                stamp.gameObject.SetActive(true);
                sr.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, Mathf.Clamp01(st));
                if (st >= 1f && !stamped) { stamped = true; CameraShake.Shake(major ? 0.25f : 0.15f, 0.3f); }
            }
            // 名前：1文字ずつ
            nameText.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt((t - 0.5f) / 0.07f), 0, name.Length);
            // 墨の線：左から右へ走る
            ir.sizeDelta = new Vector2(Mathf.Lerp(0f, 900f, Ease(Mathf.Clamp01((t - 0.6f) / 0.35f))), 26f);
            sub.alpha = Mathf.Clamp01((t - 1f) / 0.3f);
            cg.alpha = 1f - outK;
            yield return null;
        }
        SlowMotion.Release(slowOwner);
        Object.Destroy(group.gameObject);
    }

    // ─── 部品 ───
    static Image Bar(RectTransform parent, bool top)
    {
        Image b = UITheme.NewPanel(parent, new Color(0.04f, 0.02f, 0.02f, 0.92f), top ? "BarTop" : "BarBottom");
        b.sprite = null; b.type = Image.Type.Simple;
        RectTransform r = b.rectTransform;
        r.anchorMin = new Vector2(0f, top ? 1f : 0f); r.anchorMax = new Vector2(1f, top ? 1f : 0f);
        r.pivot = new Vector2(0.5f, top ? 1f : 0f);
        r.sizeDelta = new Vector2(0f, 0f);
        return b;
    }

    static void SetBars(Image top, Image bottom, float k)
    {
        float h = 210f * Ease(k);
        top.rectTransform.sizeDelta = new Vector2(0f, h);
        bottom.rectTransform.sizeDelta = new Vector2(0f, h);
    }

    // コードで描いた魔法陣を、UIに3枚重ねで置く
    static List<Image> UICircle(RectTransform parent, Vector2 pos, float size, Color color, MagicCircleTextures.Style style)
    {
        List<Image> list = new List<Image>();
        MagicCircleTextures.Layer[] layers = { MagicCircleTextures.Layer.Outer, MagicCircleTextures.Layer.Middle, MagicCircleTextures.Layer.Core };
        foreach (var l in layers)
        {
            Image img = UIArt.Icon(parent, MagicCircleTextures.Get(style, l), "Circle_" + l);
            img.color = color;
            RectTransform r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(size, size);
            r.localScale = Vector3.zero;
            list.Add(img);
        }
        return list;
    }

    static TextMeshProUGUI Text(RectTransform parent, string s, float size, Vector2 anchorY, Color color)
    {
        TextMeshProUGUI t = UITheme.NewText(parent, s, size, color, TextAlignmentOptions.Center, "Text");
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.22f;
        t.outlineColor = new Color32(25, 12, 8, 255);
        RectTransform r = t.rectTransform;
        r.anchorMin = new Vector2(0f, 0.5f + anchorY.y); r.anchorMax = new Vector2(1f, 0.5f + anchorY.y);
        if (parent.name == "Banner") { r.anchorMin = new Vector2(0f, 0f); r.anchorMax = new Vector2(1f, 1f); r.offsetMin = new Vector2(0f, 10f); r.offsetMax = new Vector2(0f, -40f); }
        else if (parent.GetComponent<Image>() != null) UITheme.Stretch(r);
        else r.sizeDelta = new Vector2(0f, size * 1.5f);
        return t;
    }

    static float Ease(float x) => 1f - (1f - x) * (1f - x);
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = Mathf.Clamp01(x);
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
