using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ★ 2026-11-27 章の道（縦）。案 B：「地図の上を縦に進む道」（図 docs/ui_mock_map_route.html）。
//   後ろに章の地図（スクロールに合わせて、真ん中に来たステージの場所へゆっくり動く）。
//   上が 1 番、下がボス。節は左右に振れて、点線の道でつながる（金＝通った道）。節の反対側に紙の札。
//   札を押すと詳細（StageSelectManager.OpenFromRoute）。地図とステージの絵は今ある物。他は Pix・PixIcons で描く。
public class StageRouteView : MonoBehaviour
{
    const float RowH = 236f, CardH = 150f, Pad = 14f;
    const float NodeGap = 58f;   // 節の中心から札のふちまで

    // 紙の色
    static readonly Color PaperCol   = new Color32(0xE6, 0xD2, 0xA2, 0xFF);
    static readonly Color PaperLock  = new Color32(0x9C, 0x8C, 0x6C, 0xFF);
    static readonly Color PaperEdge  = new Color32(0x5A, 0x3E, 0x1E, 0xFF);
    static readonly Color Ink        = new Color32(0x3A, 0x28, 0x12, 0xFF);
    static readonly Color Ink2       = new Color32(0x7A, 0x5A, 0x32, 0xFF);
    static readonly Color InkLock    = new Color32(0x4A, 0x3C, 0x28, 0xFF);
    static readonly Color Wax        = new Color32(0xA8, 0x32, 0x2A, 0xFF);
    static readonly Color StampCol   = new Color32(0xA8, 0x2A, 0x20, 0xFF);
    static readonly Color TrailCol   = new Color32(0xD8, 0xC2, 0x8A, 0xFF);
    static readonly Color TrailShade = new Color(0.08f, 0.05f, 0.02f, 0.80f);

    class Row
    {
        public StageData stage;
        public float x;           // 節の横の位置（0〜1）
        public RectTransform root, node, cardRect;
        public Image card, nodeImage;
    }

    static StageRouteView live;

    StageSelectManager manager;
    ScrollRect scroll;
    RectTransform content, mapRect, trail;
    Image mapImage;
    readonly List<Row> rows = new List<Row>();
    RectTransform pulse;
    Image pulseImage;
    int centerOn = -1;
    bool mapSnap = true;
    float trailWidth;

    // 案内が指す行（解放済みで、まだ倒していない最初の札）
    public static RectTransform CurrentRow
    {
        get
        {
            if (live == null || !live.gameObject.activeInHierarchy) return null;
            Row first = null;
            foreach (Row r in live.rows)
            {
                if (first == null) first = r;
                if (StageProgress.IsUnlocked(r.stage) && !StageProgress.IsCleared(r.stage)) return r.cardRect;
            }
            return first != null ? first.cardRect : null;
        }
    }

    public static StageRouteView Show(StageSelectManager manager, RectTransform panel, ContinentData continent, StageData focus, float top)
    {
        Transform old = panel.Find("Route");
        StageRouteView view = old != null ? old.GetComponent<StageRouteView>() : null;
        if (view == null)
        {
            RectTransform rt = HomeKit.Rect(panel, "Route");
            HomeKit.Fill(rt, 16f, top, 16f, 16f);
            view = rt.gameObject.AddComponent<StageRouteView>();
            view.manager = manager;
            Image well = HomeKit.Plate(rt, Pix.Shape.Well, UITheme.Window, "Well");
            HomeKit.Fill(well.rectTransform);

            // 地図の窓（スクロールの後ろ。地図は窓の中で動く）
            RectTransform win = HomeKit.Rect(rt, "MapWindow");
            HomeKit.Fill(win, 6f, 6f, 6f, 6f);
            win.gameObject.AddComponent<RectMask2D>();
            view.mapImage = HomeKit.Picture(win, null, "Map");
            view.mapImage.preserveAspect = false;
            view.mapRect = view.mapImage.rectTransform;
            view.mapRect.anchorMin = view.mapRect.anchorMax = new Vector2(0.5f, 0.5f);
            view.mapRect.pivot = new Vector2(0.5f, 0.5f);
            Image shade = HomeKit.Flat(win, new Color(0.03f, 0.04f, 0.09f, 0.30f), "Shade");
            HomeKit.Fill(shade.rectTransform);

            view.scroll = HomeKit.Scroll(rt, out view.content, 0f, (int)Pad, "Scroll");
            HomeKit.Fill((RectTransform)view.scroll.transform, 6f, 6f, 6f, 6f);

            // 窓のふち（地図の上に重ねる）
            Image rim = HomeKit.Outline(rt, PaperEdge, "Rim", true);
            HomeKit.Fill(rim.rectTransform, 4f, 4f, 4f, 4f);
        }
        live = view;
        view.Build(continent, focus);
        return view;
    }

    void OnDestroy() { if (live == this) live = null; }

    // 節の横の位置：左右に大きく振る（札が広く取れる）。少しずつずらして道らしく
    static float NodeX(int i)
    {
        float wobble = 0.035f * ((i / 2) % 3);
        return (i % 2 == 0) ? 0.17f + wobble : 0.83f - wobble;
    }

    void Build(ContinentData continent, StageData focus)
    {
        HomeKit.Clear(content);
        rows.Clear();
        pulse = null; pulseImage = null;
        mapSnap = true;

        mapImage.sprite = continent.continentMapImage;
        mapImage.enabled = continent.continentMapImage != null;

        // 道（点線）は札と節の下。content の中で、並びの外に置く
        trail = HomeKit.Rect(content, "Trail");
        trail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        HomeKit.Fill(trail);

        List<Transform> nodes = new List<Transform>();
        int n = continent.stages.Count;
        for (int i = 0; i < n; i++)
        {
            StageData stage = continent.stages[i];
            if (stage == null) continue;
            Row row = MakeRow(continent, stage, i + 1, NodeX(rows.Count));
            rows.Add(row);
            nodes.Add(row.node);
        }
        trailWidth = 0f;   // 幅が決まってから LateUpdate で引く
        UiFx.Stagger(nodes, 0.03f, 0.05f);
        Focus(focus);
    }

    // 点線を引き直す（幅が決まってから。幅が変わった時も）
    void RebuildTrail(float width)
    {
        HomeKit.Clear(trail);
        trailWidth = width;
        for (int i = 0; i + 1 < rows.Count; i++) DrawTrail(i, width);
    }

    // i 番の節から次の節への点線。節の下へまっすぐ → 札と札のすき間で横へ → 次の節へ下りる（なめらかに）。
    // 点は道の長さに沿って同じ間あいで置く
    void DrawTrail(int i, float width)
    {
        Row a = rows[i], b = rows[i + 1];
        bool walked = StageProgress.IsUnlocked(b.stage);
        Color col = walked ? UITheme.Gold : TrailCol;
        float y0 = Pad + i * RowH + RowH * 0.5f, y1 = y0 + RowH;
        float span = (CardH * 0.5f) / RowH;
        const int Samples = 120;
        const float Step = 30f;
        Vector2 prev = Vector2.zero;
        float walkedLen = 0f, next = 44f;   // 節の下から少し離して始める
        float total = 0f;
        Vector2[] pts = new Vector2[Samples + 1];
        for (int k = 0; k <= Samples; k++)
        {
            float t = k / (float)Samples;
            float u = Mathf.Clamp01((t - span) / Mathf.Max(0.01f, 1f - span * 2f));
            u = u * u * (3f - 2f * u);
            pts[k] = new Vector2(Mathf.Lerp(a.x, b.x, u) * width, Mathf.Lerp(y0, y1, t));
            if (k > 0) total += Vector2.Distance(pts[k - 1], pts[k]);
        }
        prev = pts[0];
        for (int k = 1; k <= Samples; k++)
        {
            float d = Vector2.Distance(prev, pts[k]);
            while (walkedLen + d >= next && next <= total - 44f)
            {
                Vector2 q = Vector2.Lerp(prev, pts[k], (next - walkedLen) / Mathf.Max(0.0001f, d));
                TrailDot(q.x / width, q.y, 18f, TrailShade);
                TrailDot(q.x / width, q.y, 10f, col);
                next += Step;
            }
            walkedLen += d;
            prev = pts[k];
        }
    }

    void TrailDot(float x, float y, float size, Color col)
    {
        Image d = HomeKit.Flat(trail, col, "Dot");
        RectTransform rt = d.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(x, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(0f, -y);
    }

    Row MakeRow(ContinentData continent, StageData stage, int number, float x)
    {
        bool unlocked = StageProgress.IsUnlocked(stage);
        bool cleared = StageProgress.IsCleared(stage);
        bool now = unlocked && !cleared;
        bool boss = StageSelectManager.IsBossStage(stage);
        bool cardRight = x < 0.5f;

        Row row = new Row { stage = stage, x = x };
        row.root = HomeKit.Rect(content, "Stage_" + stage.stageName);
        HomeKit.Size(row.root, -1f, RowH);

        // ── 節 ──
        float size = boss ? 96f : 72f;
        if (now)
        {
            pulseImage = HomeKit.Dot(row.root, UITheme.Accent, size, "Pulse");
            pulse = pulseImage.rectTransform;
            PlaceNode(pulse, x, size);
        }
        Image rim = HomeKit.Dot(row.root, PaperEdge, size + 12f, "NodeRim");
        PlaceNode(rim.rectTransform, x, size + 12f);
        Color nodeColor = cleared ? UITheme.Gold : now ? UITheme.Accent : boss ? new Color32(0x4A, 0x18, 0x18, 0xFF) : new Color32(0x3A, 0x30, 0x20, 0xFF);
        row.nodeImage = HomeKit.Dot(row.root, nodeColor, size, "Node");
        row.node = row.nodeImage.rectTransform;
        PlaceNode(row.node, x, size);
        Color onNode = unlocked ? UITheme.DarkText : new Color32(0xC8, 0xB8, 0x90, 0xFF);
        if (boss)
        {
            Image skull = HomeKit.Picture(row.node, PixIcons.Get("skull"), "Boss");
            skull.color = unlocked ? UITheme.DarkText : UITheme.Danger;
            HomeKit.Center(skull.rectTransform, 56f, 56f);
        }
        else if (cleared)
        {
            Image check = HomeKit.Picture(row.node, PixIcons.Get("check"), "Check");
            check.color = UITheme.DarkText;
            HomeKit.Center(check.rectTransform, 40f, 40f);
        }
        else
        {
            TextMeshProUGUI num = HomeKit.Text(row.node, number.ToString(), 36f, onNode, TextAlignmentOptions.Center, "Number", true);
            HomeKit.Fill(num.rectTransform);
        }
        // 今ここ：節の上に旗
        if (now)
        {
            Image flag = HomeKit.Picture(row.root, PixIcons.Get("flag"), "Here");
            RectTransform frt = flag.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(x, 0.5f);
            frt.pivot = new Vector2(0.3f, 0f);
            frt.sizeDelta = new Vector2(64f, 64f);
            frt.anchoredPosition = new Vector2(0f, size * 0.5f - 6f);
        }

        // ── 紙の札（節の反対側いっぱい） ──
        row.card = HomeKit.Plate(row.root, Pix.Shape.Solid, unlocked ? PaperCol : PaperLock, "Card_" + stage.stageName, true);
        row.cardRect = row.card.rectTransform;
        RectTransform c = row.cardRect;
        c.pivot = new Vector2(0.5f, 0.5f);
        if (cardRight)
        {
            c.anchorMin = new Vector2(x, 0.5f); c.anchorMax = new Vector2(1f, 0.5f);
            c.offsetMin = new Vector2(NodeGap, -CardH * 0.5f); c.offsetMax = new Vector2(-12f, CardH * 0.5f);
        }
        else
        {
            c.anchorMin = new Vector2(0f, 0.5f); c.anchorMax = new Vector2(x, 0.5f);
            c.offsetMin = new Vector2(12f, -CardH * 0.5f); c.offsetMax = new Vector2(-NodeGap, CardH * 0.5f);
        }
        Image edge = HomeKit.Outline(row.card.transform, PaperEdge, "Edge", true);
        HomeKit.Fill(edge.rectTransform);
        if (now)
        {
            Image glow = HomeKit.Outline(row.card.transform, UITheme.Accent, "Now", true);
            HomeKit.Fill(glow.rectTransform, -8f, -8f, -8f, -8f);
        }
        // 下のふちに少し影（紙の厚み）
        Image fold = HomeKit.Flat(row.card.transform, new Color(0.35f, 0.24f, 0.10f, 0.22f), "Fold");
        HomeKit.Bottom(fold.rectTransform, 6f, 12f, 6f, 6f);

        Button button = row.card.gameObject.AddComponent<Button>();
        button.targetGraphic = row.card;
        button.transition = Selectable.Transition.None;
        ButtonPress.Add(row.card.gameObject);
        RectTransform cardRect = row.cardRect;
        button.onClick.AddListener(() =>
        {
            if (!StageProgress.IsUnlocked(stage)) { UiFx.Shake(cardRect, 8f, 0.2f); return; }
            Sound.Play(Sound.UiTap, 0.6f);
            if (manager != null) manager.OpenFromRoute(stage);
        });

        // 絵（景色）
        Image frame = HomeKit.Flat(row.card.transform, PaperEdge, "Thumb");
        HomeKit.TL(frame.rectTransform, 14f, 14f, 160f, CardH - 28f);
        Image picture = HomeKit.Picture(frame.transform, stage.stageImage, "Picture");
        HomeKit.Fill(picture.rectTransform, 4f, 4f, 4f, 4f);
        picture.preserveAspect = false;
        if (!unlocked) picture.color = new Color(0.42f, 0.40f, 0.36f, 1f);

        // 番号と名前
        string tag = continent.continentNumber + "-" + number + (boss ? "　BOSS" : "");
        TextMeshProUGUI small = HomeKit.Text(row.card.transform, tag, 26f,
            boss ? StampCol : unlocked ? Ink2 : InkLock, TextAlignmentOptions.Left, "Tag", boss);
        HomeKit.Top(small.rectTransform, 22f, 32f, 192f, 86f);
        TextMeshProUGUI name = HomeKit.Text(row.card.transform, stage.stageName, 40f,
            unlocked ? Ink : InkLock, TextAlignmentOptions.Left, "Name", true);
        HomeKit.Top(name.rectTransform, 58f, 66f, 192f, 86f);
        name.enableAutoSizing = true; name.fontSizeMax = 40f; name.fontSizeMin = 22f;

        // 右の印：今＝矢印・倒した＝「討伐」の判子・まだ＝封蝋
        if (now)
        {
            Image arrow = HomeKit.Picture(row.card.transform, PixIcons.Get("right"), "State");
            arrow.color = new Color32(0x9A, 0x5A, 0x10, 0xFF);
            RightSide(arrow.rectTransform, 52f, -22f);
        }
        else if (cleared)
        {
            RectTransform stamp = HomeKit.Rect(row.card.transform, "Stamp");
            stamp.anchorMin = stamp.anchorMax = new Vector2(1f, 1f);
            stamp.pivot = new Vector2(1f, 1f);
            stamp.sizeDelta = new Vector2(76f, 40f);
            stamp.anchoredPosition = new Vector2(-14f, -14f);
            Image sEdge = HomeKit.Outline(stamp, StampCol, "Edge", true);
            HomeKit.Fill(sEdge.rectTransform);
            TextMeshProUGUI st = HomeKit.Text(stamp, "討伐", 24f, StampCol, TextAlignmentOptions.Center, "Text", true);
            HomeKit.Fill(st.rectTransform);
        }
        else
        {
            Image wax = HomeKit.Dot(row.card.transform, Wax, 44f, "Seal");
            RightSide(wax.rectTransform, 44f, -24f);
            Image waxIn = HomeKit.Dot(wax.transform, new Color32(0x7A, 0x1E, 0x18, 0xFF), 24f, "Mark");
            HomeKit.Center(waxIn.rectTransform, 24f, 24f);
        }
        return row;
    }

    static void RightSide(RectTransform rt, float size, float x)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(x, 0f);
    }

    static void PlaceNode(RectTransform rt, float x, float size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(x, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = Vector2.zero;
    }

    Row Find(StageData stage)
    {
        foreach (Row r in rows) if (r.stage == stage) return r;
        return null;
    }

    // その行を真ん中へ（画面が開いて大きさが決まってから送る）
    public void Focus(StageData stage)
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].stage == stage) { centerOn = i; return; }
    }

    void LateUpdate()
    {
        if (scroll == null || scroll.viewport == null) return;
        float view = scroll.viewport.rect.height;
        if (view <= 1f) return;
        float w = trail != null ? trail.rect.width : 0f;
        if (w > 1f && Mathf.Abs(w - trailWidth) > 0.5f) RebuildTrail(w);
        if (centerOn >= 0)
        {
            float total = Pad * 2f + rows.Count * RowH;
            float y = Pad + centerOn * RowH + RowH * 0.5f - view * 0.5f;
            scroll.StopMovement();
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(y, 0f, Mathf.Max(0f, total - view)));
            centerOn = -1;
            mapSnap = true;
        }
        PanMap(view);
    }

    // 地図：画面の真ん中に来たステージの場所（mapPosition）が窓の真ん中に来るように動かす
    void PanMap(float view)
    {
        if (mapImage == null || !mapImage.enabled || rows.Count == 0) return;
        RectTransform win = (RectTransform)mapRect.parent;
        float vw = win.rect.width, vh = win.rect.height;
        if (vw <= 1f || vh <= 1f) return;
        float side = Mathf.Max(vw, vh) * 1.3f;
        mapRect.sizeDelta = new Vector2(side, side);

        float c = (content.anchoredPosition.y + view * 0.5f - Pad - RowH * 0.5f) / RowH;
        int i0 = Mathf.Clamp(Mathf.FloorToInt(c), 0, rows.Count - 1);
        int i1 = Mathf.Min(i0 + 1, rows.Count - 1);
        float t = Mathf.Clamp01(c - i0);
        Vector2 p = Vector2.Lerp(rows[i0].stage.mapPosition, rows[i1].stage.mapPosition, t);

        Vector2 target = -(p - new Vector2(0.5f, 0.5f)) * side;
        float mx = Mathf.Max(0f, (side - vw) * 0.5f), my = Mathf.Max(0f, (side - vh) * 0.5f);
        target.x = Mathf.Clamp(target.x, -mx, mx);
        target.y = Mathf.Clamp(target.y, -my, my);
        if (mapSnap) { mapRect.anchoredPosition = target; mapSnap = false; }
        else mapRect.anchoredPosition = Vector2.Lerp(mapRect.anchoredPosition, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
    }

    void Update()
    {
        if (pulse == null) return;
        float t = Mathf.Repeat(Time.unscaledTime, 1.5f) / 1.5f;
        float s = 1f + 0.5f * t;
        pulse.localScale = new Vector3(s, s, 1f);
        Color c = UITheme.Accent; c.a = 0.65f * (1f - t);
        pulseImage.color = c;
    }

    // 倒した時：印が弾んで、札が光る
    public void PlayClear(StageData stage)
    {
        Row r = Find(stage);
        if (r == null) return;
        Focus(stage);
        UiFx.Punch(r.node, 0.35f, 0.3f);
        UiFx.Flash(r.nodeImage, Color.white, 0.4f);
        UiFx.Flash(r.card, UITheme.Gold, 0.4f);
    }

    // 行けるようになった時：印が現れて、札が光る
    public void PlayUnlock(StageData stage)
    {
        Row r = Find(stage);
        if (r == null) return;
        Focus(stage);
        UiFx.Pop(r.node, 0.2f, 0.35f);
        UiFx.Flash(r.nodeImage, Color.white, 0.5f);
        UiFx.Flash(r.card, Color.white, 0.5f);
    }
}
