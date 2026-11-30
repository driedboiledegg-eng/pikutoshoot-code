using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの後ろ：魔法陣の祭壇と、次のボスの影（2026-11-29。試しの 2 回目。地図の案 B の代わり）
//   手前：魔王の周りに章の色の魔法陣（3 層がそれぞれ回る）。外側に章のステージの印（倒した＝金、ボス＝赤）。
//   奥：章の中で次に戦うボスの絵を真っ黒な影にして大きく浮かべる。縁だけ赤く光り、ゆっくり息をする。
//   押すと地図の画面。0 章の案内の間は魔法陣だけ。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeAltarBackdrop : MonoBehaviour
{
    const float CircleSize = 896f;     // 128 ドットの絵を 7 倍（点がそろう）。外の輪が軌道の輪とほぼ重なる
    const float MarkRadius = 476f;
    const float BossTall = 600f;      // 影の長い辺の目安（ドット絵が整数倍になる大きさに丸める）
    static readonly Color Ember = new Color32(0xD0, 0x30, 0x28, 0xFF);
    static readonly Color Shade = new Color(0.008f, 0.01f, 0.025f, 1f);

    RectTransform view, circle, outer, middle, core, marks, boss;
    Image glow, bossPic;
    readonly List<Image> rims = new List<Image>();
    Image[] layers;
    Image nextMark;
    string shownKey;
    bool bossIsNext;
    Color tint = Color.white;

    // 魔王の窓（Orbit）と同じ場所に置く。parent の一番後ろ
    public static HomeAltarBackdrop Create(RectTransform parent, float bottom, System.Action onTap)
    {
        RectTransform rt = HomeKit.Rect(parent, "AltarBackdrop");
        rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(-540f, bottom); rt.offsetMax = new Vector2(540f, 0f);
        rt.SetAsFirstSibling();
        HomeAltarBackdrop b = rt.gameObject.AddComponent<HomeAltarBackdrop>();
        b.view = rt;

        // 奥：ボスの影（赤いにじみ → 赤い縁 → 黒い影）
        b.boss = HomeKit.Rect(rt, "BossShade");
        b.boss.anchorMin = b.boss.anchorMax = b.boss.pivot = new Vector2(0.5f, 0.5f);
        b.boss.anchoredPosition = new Vector2(0f, 70f);
        b.boss.sizeDelta = new Vector2(BossTall, BossTall);
        b.glow = HomeKit.Picture(b.boss, SkillFx.Glow, "Glow");
        b.glow.preserveAspect = false;
        HomeKit.Fill(b.glow.rectTransform, -160f, -160f, -160f, -160f);
        Vector2[] offs = { new Vector2(-5, 0), new Vector2(5, 0), new Vector2(0, -5), new Vector2(0, 5) };
        foreach (Vector2 o in offs)
        {
            Image r = HomeKit.Picture(b.boss, null, "Rim");
            r.preserveAspect = true;
            HomeKit.Fill(r.rectTransform);
            r.rectTransform.anchoredPosition = o;
            b.rims.Add(r);
        }
        b.bossPic = HomeKit.Picture(b.boss, null, "Shade");
        b.bossPic.preserveAspect = true;
        b.bossPic.color = Shade;
        HomeKit.Fill(b.bossPic.rectTransform);

        // 手前：魔法陣
        b.circle = HomeKit.Rect(rt, "Circle");
        b.circle.anchorMin = b.circle.anchorMax = b.circle.pivot = new Vector2(0.5f, 0.5f);
        b.circle.sizeDelta = new Vector2(CircleSize, CircleSize);
        b.outer = Layer(b.circle, "Outer");
        b.middle = Layer(b.circle, "Middle");
        b.core = Layer(b.circle, "Core");
        b.layers = new[] { b.outer.GetComponent<Image>(), b.middle.GetComponent<Image>(), b.core.GetComponent<Image>() };
        b.marks = HomeKit.Rect(b.circle, "Marks");
        HomeKit.Fill(b.marks);

        // 押すと地図
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => onTap?.Invoke());
        return b;
    }

    static RectTransform Layer(RectTransform parent, string name)
    {
        Image i = HomeKit.Picture(parent, null, name);
        i.preserveAspect = true;
        HomeKit.Fill(i.rectTransform);
        return i.rectTransform;
    }

    // 章ごとの魔法陣の形と色（5 章から先は仮。章を作る時に合わせて変えてよい）
    static void Look(int chapter, out MagicCircleTextures.Style style, out Color color)
    {
        switch (chapter)
        {
            case 0: style = MagicCircleTextures.Style.Rune; color = new Color32(0x7A, 0xC8, 0xE8, 0xFF); break;   // 封印跡：水色
            case 1: style = MagicCircleTextures.Style.Beast; color = new Color32(0xD8, 0x9A, 0x58, 0xFF); break;  // 島と獣：土の橙
            case 2: style = MagicCircleTextures.Style.Star; color = new Color32(0x86, 0xD6, 0x8E, 0xFF); break;   // エルフの森：緑
            case 3: style = MagicCircleTextures.Style.Hex; color = new Color32(0xE8, 0xB0, 0x48, 0xFF); break;    // 鉱山：琥珀
            case 4: style = MagicCircleTextures.Style.Rune; color = new Color32(0xA8, 0xDC, 0xF4, 0xFF); break;   // 雪国：氷
            default:
                MagicCircleTextures.Style[] s = { MagicCircleTextures.Style.Holy, MagicCircleTextures.Style.Star, MagicCircleTextures.Style.Hex, MagicCircleTextures.Style.Rune };
                Color[] c = { new Color32(0xC8, 0x8C, 0xF0, 0xFF), new Color32(0xF0, 0x80, 0x70, 0xFF), new Color32(0x80, 0xE0, 0xD0, 0xFF), new Color32(0xF0, 0xD8, 0x80, 0xFF) };
                style = s[chapter % s.Length]; color = c[chapter % c.Length]; break;
        }
    }

    // 章と次のステージを渡す（変わった時だけ作り直す）。章が無い（0 章の案内の間）時は何も出さない
    public void Show(ContinentData c, StageData next)
    {
        string key = (c != null ? c.name : "") + "|" + (next != null ? next.name : "");
        // 図鑑の敵の一覧ができる前はボスが分からないので、ボスの印も鍵に入れる（できたら作り直す）
        if (c != null && c.stages != null)
            foreach (StageData s in c.stages) key += (s != null && StageProgress.IsCleared(s) ? "1" : "0") + (s != null && StageSelectManager.IsBossStage(s) ? "b" : "");
        if (key == shownKey) return;
        shownKey = key;
        bool has = c != null && c.stages != null && c.stages.Count > 0;
        Look(has ? c.continentNumber : 0, out MagicCircleTextures.Style style, out tint);
        layers[0].sprite = MagicCircleTextures.Get(style, MagicCircleTextures.Layer.Outer);
        layers[1].sprite = MagicCircleTextures.Get(style, MagicCircleTextures.Layer.Middle);
        layers[2].sprite = MagicCircleTextures.Get(style, MagicCircleTextures.Layer.Core);
        foreach (Image l in layers) l.enabled = true;   // 絵の無い間は消えている（HomeKit.Picture）
        // 0 章の案内の間は魔法陣だけ（印とボスは出さない）
        if (!has) { HomeKit.Clear(marks); nextMark = null; boss.gameObject.SetActive(false); return; }
        BuildMarks(c, next);
        ShowBoss(c, next);
    }

    // 外側の印：章のステージを上から時計回りに。倒した＝金、ボス＝赤（倒す前は暗い赤）、次＝明るく点滅
    void BuildMarks(ContinentData c, StageData next)
    {
        HomeKit.Clear(marks);
        nextMark = null;
        int n = c.stages.Count;
        for (int i = 0; i < n; i++)
        {
            StageData s = c.stages[i];
            if (s == null) continue;
            bool done = StageProgress.IsCleared(s), isBoss = StageSelectManager.IsBossStage(s);
            float a = Mathf.PI * 0.5f - i * Mathf.PI * 2f / n;
            Color col = done ? (isBoss ? Ember : UITheme.Gold)
                             : isBoss ? new Color(Ember.r * 0.55f, Ember.g * 0.55f, Ember.b * 0.6f, 0.9f)
                             : SkillFx.A(tint, 0.35f);
            Image m = HomeKit.Box(marks, col, "Mark");
            RectTransform rt = m.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            float size = isBoss ? 24f : 16f;
            if (s == next) size += 6f;
            rt.sizeDelta = new Vector2(size, size);
            rt.localEulerAngles = new Vector3(0f, 0f, 45f);   // ひし形
            rt.anchoredPosition = new Vector2(Mathf.Round(Mathf.Cos(a) * MarkRadius), Mathf.Round(Mathf.Sin(a) * MarkRadius));
            if (s == next) nextMark = m;
        }
    }

    // 次のボス：次のステージから先で最初のボスのステージ。章を全部倒していたら最後のボス
    void ShowBoss(ContinentData c, StageData next)
    {
        int from = Mathf.Max(0, StageInfo.IndexIn(c, next));
        StageData bossStage = null;
        for (int i = from; i < c.stages.Count && bossStage == null; i++)
            if (c.stages[i] != null && StageSelectManager.IsBossStage(c.stages[i])) bossStage = c.stages[i];
        if (bossStage == null)
            for (int i = c.stages.Count - 1; i >= 0 && bossStage == null; i--)
                if (c.stages[i] != null && StageSelectManager.IsBossStage(c.stages[i])) bossStage = c.stages[i];
        EncyclopediaDatabase.EnemyEntry e = bossStage != null ? StageInfo.BossOf(bossStage) : null;
        bool has = e != null && e.icon != null;
        boss.gameObject.SetActive(has);
        if (!has) return;
        bossIsNext = bossStage == next;
        // ドット絵を整数倍に（にじまない）
        Rect px = e.icon.rect;
        float k = Mathf.Max(4f, Mathf.Floor(BossTall / Mathf.Max(px.width, px.height)));
        boss.sizeDelta = new Vector2(px.width * k, px.height * k);
        bossPic.sprite = e.icon; bossPic.enabled = true;
        foreach (Image r in rims) { r.sprite = e.icon; r.enabled = true; }
    }

    void Update()
    {
        if (view == null) return;
        float t = Time.unscaledTime;
        if (circle.gameObject.activeSelf)
        {
            outer.localEulerAngles = new Vector3(0f, 0f, t * 3f);
            middle.localEulerAngles = new Vector3(0f, 0f, -t * 5f);
            core.localEulerAngles = new Vector3(0f, 0f, t * 9f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 1.3f);
            layers[0].color = SkillFx.A(tint, 0.13f + 0.04f * pulse);
            layers[1].color = SkillFx.A(tint, 0.07f + 0.03f * pulse);
            layers[2].color = SkillFx.A(tint, 0.10f);
            if (nextMark != null)
            {
                Color m = nextMark.color;
                m.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 2.4f));
                nextMark.color = m;
            }
        }
        if (boss.gameObject.activeSelf)
        {
            // ゆっくり息をする。次がボスのステージなら縁を強く
            float br = Mathf.Sin(t * 0.9f);
            float s = 1f + 0.018f * br;
            boss.localScale = new Vector3(s, s, 1f);
            float strong = bossIsNext ? 1f : 0.6f;
            float ra = (0.35f + 0.2f * (0.5f + 0.5f * br)) * strong;
            foreach (Image r in rims) r.color = SkillFx.A(Ember, ra);
            glow.color = SkillFx.A(Ember, (0.10f + 0.05f * br) * strong);
        }
    }
}
