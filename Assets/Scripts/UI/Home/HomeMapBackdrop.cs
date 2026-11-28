using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの後ろの大陸の地図（2026-11-28。案 B。図 docs/ui_mock_home_backdrop.html）
//   今の章の地図を暗くして魔王の後ろに敷く。通った道は金の点、まだの道は薄い点、次のステージに旗。
//   地図は次のステージが画面の下の方に来るように置き、ゆっくり漂う。上下は夜空へぼかす。押すと地図の画面。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeMapBackdrop : MonoBehaviour
{
    static readonly Color TrailCol = new Color32(0xD8, 0xC2, 0x8A, 0xFF);
    static readonly Color Wax = new Color32(0xA8, 0x32, 0x2A, 0xFF);
    static readonly Color PaperCol = new Color32(0xE6, 0xD2, 0xA2, 0xFF);

    RectTransform view, mapRect, marks;
    Image map;
    Vector2 focus = new Vector2(0.5f, 0.5f);   // 次のステージの地図の上の場所（0〜1）
    ContinentData shown;
    string shownKey;
    float seed;

    public static HomeMapBackdrop Create(RectTransform parent, float top, float height, System.Action onTap)
    {
        RectTransform rt = HomeKit.Rect(parent, "MapBackdrop");
        HomeKit.Top(rt, top, height);
        rt.SetAsFirstSibling();
        rt.gameObject.AddComponent<RectMask2D>();
        HomeMapBackdrop b = rt.gameObject.AddComponent<HomeMapBackdrop>();
        b.view = rt;
        b.seed = Random.value * 10f;

        b.map = HomeKit.Picture(rt, null, "Map");
        b.map.preserveAspect = false;
        b.map.color = new Color(0.34f, 0.36f, 0.48f, 1f);   // 暗く青く（魔王と武器が主役。夜の地図）
        b.mapRect = b.map.rectTransform;
        b.mapRect.anchorMin = b.mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        b.mapRect.pivot = new Vector2(0.5f, 0.5f);
        b.marks = HomeKit.Rect(b.mapRect, "Marks");
        HomeKit.Fill(b.marks);

        // 上下を夜空へぼかす
        Fade(rt, true, 200f);
        Fade(rt, false, 260f);

        // 押すと地図
        Image hit = rt.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => onTap?.Invoke());
        return b;
    }

    static void Fade(RectTransform parent, bool top, float h)
    {
        Image f = HomeKit.Picture(parent, FadeSprite, top ? "FadeTop" : "FadeBottom");
        f.preserveAspect = false;
        f.color = UITheme.Background;
        RectTransform r = f.rectTransform;
        r.anchorMin = new Vector2(0f, top ? 1f : 0f); r.anchorMax = new Vector2(1f, top ? 1f : 0f);
        r.pivot = new Vector2(0.5f, 0.5f);   // 真ん中で裏返す（端で裏返すと窓の外へ出た）
        r.sizeDelta = new Vector2(0f, h); r.anchoredPosition = new Vector2(0f, top ? -h * 0.5f : h * 0.5f);
        r.localScale = new Vector3(1f, top ? -1f : 1f, 1f);   // 絵は下が濃い。上は裏返す
    }

    static Sprite fade;
    static Sprite FadeSprite
    {
        get
        {
            if (fade != null) return fade;
            Texture2D tex = new Texture2D(1, 64, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++)
            {
                float t = 1f - y / 63f;   // 下＝1
                tex.SetPixel(0, y, new Color(1f, 1f, 1f, t * t * (3f - 2f * t)));
            }
            tex.Apply();
            fade = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
            return fade;
        }
    }

    // 章と次のステージを渡す（変わった時だけ作り直す）
    public void Show(ContinentData c, StageData next)
    {
        string key = (c != null ? c.name : "") + "|" + (next != null ? next.name : "");
        foreach (StageData s in c != null && c.stages != null ? c.stages : new List<StageData>()) if (s != null && StageProgress.IsCleared(s)) key += "1"; else key += "0";
        if (key == shownKey) return;
        shownKey = key;
        shown = c;
        bool has = c != null && c.continentMapImage != null;
        map.enabled = has;
        marks.gameObject.SetActive(has);
        if (!has) return;
        map.sprite = c.continentMapImage;
        focus = next != null ? next.mapPosition : new Vector2(0.5f, 0.5f);
        BuildMarks(c, next);
    }

    void BuildMarks(ContinentData c, StageData next)
    {
        HomeKit.Clear(marks);
        List<StageData> st = c.stages;
        // 道（点）
        for (int i = 0; i + 1 < st.Count; i++)
        {
            if (st[i] == null || st[i + 1] == null) continue;
            Vector2 a = st[i].mapPosition, b = st[i + 1].mapPosition;
            bool done = StageProgress.IsCleared(st[i]);
            const int n = 6;
            for (int k = 1; k < n; k++)
            {
                Vector2 p = Vector2.Lerp(a, b, k / (float)n);
                Image d = HomeKit.Box(marks, done ? UITheme.Gold : TrailCol, "Trail");
                d.color = done ? UITheme.Gold : new Color(TrailCol.r, TrailCol.g, TrailCol.b, 0.55f);
                Place(d.rectTransform, p, done ? 12f : 9f);
            }
        }
        // 節
        foreach (StageData s in st)
        {
            if (s == null) continue;
            bool done = StageProgress.IsCleared(s), boss = StageSelectManager.IsBossStage(s);
            Image node = HomeKit.Plate(marks, Pix.Shape.Solid, boss ? Wax : done ? UITheme.Gold : new Color(0.32f, 0.27f, 0.2f), "Node");
            Place(node.rectTransform, s.mapPosition, s == next ? 34f : 24f);
        }
        // 旗（次のステージ）
        if (next != null)
        {
            int number = st.IndexOf(next) + 1;
            RectTransform flag = HomeKit.Rect(marks, "Flag");
            Place(flag, next.mapPosition, 0f);
            Image pole = HomeKit.Picture(flag, PixIcons.Get("flag"), "Icon");
            pole.color = Wax;
            RectTransform pr = pole.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f); pr.pivot = new Vector2(0.2f, 0f);
            pr.anchoredPosition = new Vector2(0f, 10f); pr.sizeDelta = new Vector2(56f, 56f);
            Image tag = HomeKit.Plate(flag, Pix.Shape.Solid, Wax, "Tag");
            RectTransform tr = tag.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f); tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -22f); tr.sizeDelta = new Vector2(96f, 40f);
            TMPro.TextMeshProUGUI t = HomeKit.Text(tag.transform, c.continentNumber + "-" + number, 26f, PaperCol, TMPro.TextAlignmentOptions.Center, "T", true);
            HomeKit.Fill(t.rectTransform);
            UiFx.Pop(flag, 0.6f, 0.3f);
        }
    }

    static void Place(RectTransform rt, Vector2 p, float size)
    {
        rt.anchorMin = rt.anchorMax = p;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(size, size);
    }

    // 地図の置き場所：次のステージが窓の横の真ん中・下から 30% に来るように。地図が窓を覆う範囲で止める。ゆっくり漂う
    void LateUpdate()
    {
        if (!map.enabled || view == null) return;
        float w = view.rect.width, h = view.rect.height;
        if (w <= 1f || h <= 1f) return;
        float side = Mathf.Max(w, h) * 1.45f;
        mapRect.sizeDelta = new Vector2(side, side);
        float tm = Time.unscaledTime * 0.12f + seed;
        Vector2 target = new Vector2(0f, -h * 0.20f) + new Vector2(Mathf.Sin(tm) * 14f, Mathf.Cos(tm * 0.8f) * 10f);
        Vector2 pos = target - (focus - new Vector2(0.5f, 0.5f)) * side;
        float inner = side * 0.93f;   // 地図の絵のふち（額縁）は見せない
        float mx = Mathf.Max(0f, (inner - w) * 0.5f), my = Mathf.Max(0f, (inner - h) * 0.5f);
        pos.x = Mathf.Clamp(pos.x, -mx, mx);
        pos.y = Mathf.Clamp(pos.y, -my, my);
        mapRect.anchoredPosition = pos;
    }
}
