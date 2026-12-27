using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ★ 2026-12-07 章のステージ選択：前の紙の版に寄せた形（案 A）。
//   上：章の地図（全体が見える大きさ。選んだステージの方へ少し動く）と、ステージの印（番号の丸・点線の道）。
//   下：鋲で留めた紙の依頼書が横に少し重なって並ぶ。真ん中に来た紙が選ばれて、持ち上がる。
//   紙を押すとその紙が真ん中へ来て詳細（StageSelectManager.OpenFromRoute）。地図の印を押すとその紙へ送る。
//   地図とステージの絵は今ある物。紙・鋲・判子・印は Pix・PixIcons・コードで描く（UI の絵は足さない）。
//   （2026-11-27〜12-06 は縦の道。クラスの名前と外から呼ぶ物はそのまま）
public class StageRouteView : MonoBehaviour
{
    const float PaperW = 284f, PaperH = 340f;
    const float Step = 252f;              // 紙と紙の間（幅より狭い＝少し重なる）
    const float StripH = 440f;            // 下の紙の段の高さ
    const float Lift = 22f;               // 真ん中の紙が持ち上がる量

    // 紙の色
    static readonly Color PaperCol   = new Color32(0xE6, 0xD2, 0xA2, 0xFF);
    static readonly Color PaperLock  = new Color32(0x9C, 0x8C, 0x6C, 0xFF);
    static readonly Color PaperEdge  = new Color32(0x5A, 0x3E, 0x1E, 0xFF);
    static readonly Color Ribbon     = new Color32(0xC9, 0xAC, 0x70, 0xFF);
    static readonly Color RibbonLock = new Color32(0x86, 0x78, 0x5A, 0xFF);
    static readonly Color Ink        = new Color32(0x3A, 0x28, 0x12, 0xFF);
    static readonly Color Ink2       = new Color32(0x7A, 0x5A, 0x32, 0xFF);
    static readonly Color InkLock    = new Color32(0x4A, 0x3C, 0x28, 0xFF);
    static readonly Color Wax        = new Color32(0xA8, 0x32, 0x2A, 0xFF);
    static readonly Color Brass      = new Color32(0xC0, 0x8E, 0x3C, 0xFF);
    static readonly Color StampCol   = new Color32(0xB0, 0x24, 0x1C, 0xFF);
    static readonly Color TrailCol   = new Color32(0xE8, 0xD6, 0xA8, 0xFF);
    static readonly Color TrailShade = new Color(0.08f, 0.05f, 0.02f, 0.85f);
    static readonly Color Board      = new Color32(0x2C, 0x1E, 0x12, 0xFF);
    static readonly Color BoardLine  = new Color32(0x22, 0x17, 0x0D, 0xFF);

    class Paper
    {
        public StageData stage;
        public int index;
        public bool unlocked, cleared, now, boss;
        public RectTransform root, marker;
        public Image body, markerFace;
        public RectTransform stamp;
        public float tilt;
    }

    // 指で送っている最中か（離したら近い紙に止める）
    class DragWatch : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        public bool dragging;
        public void OnBeginDrag(PointerEventData e) => dragging = true;
        public void OnEndDrag(PointerEventData e) => dragging = false;
    }

    static StageRouteView live;

    StageSelectManager manager;
    RectTransform mapWin, mapRect, marks, trail;
    Image mapImage;
    ScrollRect strip;
    RectTransform viewport, content;
    DragWatch drag;
    readonly List<Paper> papers = new List<Paper>();
    RectTransform cursor, arrow, pulse;
    Image cursorImage, pulseImage;
    int selected = -1, snapTo = -1, focusOn = -1;
    float sidePad = -1f, lastView = -1f;
    bool mapSnap = true;
    Vector2 markCenter = new Vector2(0.5f, 0.5f);

    // 案内が指す紙（解放済みで、まだ倒していない最初の紙）
    public static RectTransform CurrentRow
    {
        get
        {
            if (live == null || !live.gameObject.activeInHierarchy) return null;
            Paper first = null;
            foreach (Paper p in live.papers)
            {
                if (first == null) first = p;
                if (p.unlocked && !p.cleared) return p.body.rectTransform;
            }
            return first != null ? first.body.rectTransform : null;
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
            view.BuildFrame(rt);
        }
        live = view;
        view.Build(continent, focus);
        return view;
    }

    void OnDestroy() { if (live == this) live = null; }

    // ── 外の枠：上の地図の窓と、下の紙の段 ──
    void BuildFrame(RectTransform rt)
    {
        Image well = HomeKit.Plate(rt, Pix.Shape.Well, UITheme.Window, "Well");
        HomeKit.Fill(well.rectTransform);

        mapWin = HomeKit.Rect(rt, "MapWindow");
        HomeKit.Fill(mapWin, 6f, 6f, 6f, StripH - 30f);   // 紙の段の上のふちは地図に少し重ねる
        mapWin.gameObject.AddComponent<RectMask2D>();
        mapImage = HomeKit.Picture(mapWin, null, "Map");
        mapImage.preserveAspect = false;
        mapRect = mapImage.rectTransform;
        mapRect.anchorMin = mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapRect.pivot = new Vector2(0.5f, 0.5f);
        Image shade = HomeKit.Flat(mapRect, new Color(0.03f, 0.04f, 0.09f, 0.18f), "Shade");
        HomeKit.Fill(shade.rectTransform);
        trail = HomeKit.Rect(mapRect, "Trail");
        HomeKit.Fill(trail);
        marks = HomeKit.Rect(mapRect, "Marks");
        HomeKit.Fill(marks);

        // 下の段：暗い板（木の板の筋）
        RectTransform board = HomeKit.Rect(rt, "Board");
        HomeKit.Bottom(board, 6f, StripH, 6f, 6f);
        Image boardFace = HomeKit.Flat(board, Board, "Face");
        HomeKit.Fill(boardFace.rectTransform);
        for (int i = 1; i < 4; i++)
        {
            Image line = HomeKit.Flat(board, BoardLine, "Grain");
            HomeKit.Top(line.rectTransform, StripH * i / 4f, 4f);
        }
        Image boardTop = HomeKit.Flat(board, PaperEdge, "Edge");
        HomeKit.Top(boardTop.rectTransform, 0f, 8f);
        Image boardShadow = HomeKit.Flat(board, new Color(0f, 0f, 0f, 0.35f), "Shadow");
        HomeKit.Top(boardShadow.rectTransform, 8f, 10f);

        // 横に送る紙の並び
        RectTransform sr = HomeKit.Rect(board, "Strip");
        HomeKit.Fill(sr, 0f, 0f, 0f, 0f);
        strip = sr.gameObject.AddComponent<ScrollRect>();
        drag = sr.gameObject.AddComponent<DragWatch>();
        viewport = HomeKit.Rect(sr, "Viewport");
        HomeKit.Fill(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image vi = viewport.gameObject.AddComponent<Image>();
        vi.color = new Color(0f, 0f, 0f, 0f);
        content = HomeKit.Rect(viewport, "Content");
        content.anchorMin = new Vector2(0f, 0f); content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
        strip.viewport = viewport; strip.content = content;
        strip.horizontal = true; strip.vertical = false;
        strip.movementType = ScrollRect.MovementType.Elastic;
        strip.elasticity = 0.12f;
        strip.decelerationRate = 0.06f;
        strip.scrollSensitivity = 30f;

        Image rim = HomeKit.Outline(rt, PaperEdge, "Rim", true);
        HomeKit.Fill(rim.rectTransform, 4f, 4f, 4f, 4f);
    }

    void Build(ContinentData continent, StageData focus)
    {
        HomeKit.Clear(content);
        HomeKit.Clear(marks);
        HomeKit.Clear(trail);
        papers.Clear();
        cursor = arrow = pulse = null;
        cursorImage = pulseImage = null;
        selected = -1; snapTo = -1; sidePad = -1f; lastView = -1f;
        mapSnap = true;

        mapImage.sprite = continent.continentMapImage;
        mapImage.enabled = continent.continentMapImage != null;

        int number = 0;
        foreach (StageData stage in continent.stages)
        {
            number++;
            if (stage == null) continue;
            Paper p = new Paper
            {
                stage = stage, index = papers.Count,
                unlocked = StageProgress.IsUnlocked(stage),
                cleared = StageProgress.IsCleared(stage),
                boss = StageSelectManager.IsBossStage(stage),
            };
            p.now = p.unlocked && !p.cleared;
            p.tilt = ((p.index * 37) % 5 - 2) * 1.6f;   // -3.2〜3.2 度。紙ごとに少し傾く
            papers.Add(p);
            MakePaper(continent, p, number);
        }

        // 地図：道 → 印 → 選んだ印の輪
        for (int i = 0; i + 1 < papers.Count; i++) DrawTrail(papers[i], papers[i + 1]);
        foreach (Paper p in papers) MakeMarker(p, p.index + 1);
        cursorImage = HomeKit.RingImage(marks, UITheme.Gold, 100f, "Cursor");
        cursor = cursorImage.rectTransform;
        Image down = HomeKit.Picture(marks, PixIcons.Get("down"), "Arrow");
        down.color = UITheme.Gold;
        arrow = down.rectTransform;
        arrow.sizeDelta = new Vector2(48f, 48f);

        Vector2 lo = new Vector2(1f, 1f), hi = Vector2.zero;
        foreach (Paper p in papers) { lo = Vector2.Min(lo, p.stage.mapPosition); hi = Vector2.Max(hi, p.stage.mapPosition); }
        markCenter = papers.Count > 0 ? (lo + hi) * 0.5f : new Vector2(0.5f, 0.5f);

        Focus(focus);
        if (focusOn < 0 && papers.Count > 0) focusOn = 0;
    }

    // ── 地図の点線：印から次の印へまっすぐ。通った所は金 ──
    void DrawTrail(Paper a, Paper b)
    {
        // 曲がり角があれば、角ごとに分けて描く（最初の点が道の始まり）
        Vector2[] via = b.stage.mapVia;
        if (via == null || via.Length == 0) { DrawLeg(a.stage.mapPosition, b.stage.mapPosition, b, 40f, 40f); return; }
        for (int i = 0; i < via.Length; i++)
        {
            bool end = i == via.Length - 1;
            DrawLeg(via[i], end ? b.stage.mapPosition : via[i + 1], b, i == 0 ? 40f : 0f, end ? 40f : 8f);
        }
    }

    void DrawLeg(Vector2 pa, Vector2 pb, Paper b, float skipA, float skipB)
    {
        float len = Vector2.Distance(pa, pb) * 1000f;   // 地図を 1000 の大きさと見た長さ
        int count = Mathf.FloorToInt(len / 30f);
        Color col = b.unlocked ? UITheme.Gold : TrailCol;
        for (int k = skipA > 0f ? 1 : 0; k < count; k++)
        {
            float t = k / (float)count;
            if (t * len < skipA || (1f - t) * len < skipB) continue;   // 印の下は空ける
            Vector2 q = Vector2.Lerp(pa, pb, t);
            MapDot(trail, q, 16f, TrailShade);
            MapDot(trail, q, 9f, col);
        }
    }

    static Image MapDot(RectTransform parent, Vector2 at, float size, Color col)
    {
        Image d = HomeKit.Flat(parent, col, "Dot");
        RectTransform rt = d.rectTransform;
        rt.anchorMin = rt.anchorMax = at;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = Vector2.zero;
        return d;
    }

    // ── 地図の印：番号の丸（倒した＝金・今＝琥珀・まだ＝暗くて錠・ボス＝どくろ） ──
    void MakeMarker(Paper p, int number)
    {
        float size = p.boss ? 78f : 62f;
        RectTransform m = HomeKit.Rect(marks, "Mark_" + p.stage.stageName);
        m.anchorMin = m.anchorMax = p.stage.mapPosition;
        m.pivot = new Vector2(0.5f, 0.5f);
        m.sizeDelta = new Vector2(size + 24f, size + 24f);
        m.anchoredPosition = Vector2.zero;
        p.marker = m;

        if (p.now)
        {
            pulseImage = HomeKit.Dot(m, UITheme.Accent, size, "Pulse");
            pulse = pulseImage.rectTransform;
            HomeKit.Center(pulse, size, size);
        }
        Image shadow = HomeKit.Dot(m, new Color(0f, 0f, 0f, 0.5f), size + 12f, "Shadow");
        HomeKit.Center(shadow.rectTransform, size + 12f, size + 12f, 3f, -5f);
        Image rim = HomeKit.Dot(m, PaperEdge, size + 16f, "Rim");
        HomeKit.Center(rim.rectTransform, size + 16f, size + 16f);
        Color face = p.cleared ? UITheme.Gold : p.now ? UITheme.Accent
            : p.boss ? new Color32(0x4A, 0x18, 0x18, 0xFF) : new Color32(0x3A, 0x30, 0x20, 0xFF);
        p.markerFace = HomeKit.Dot(m, face, size, "Face");
        HomeKit.Center(p.markerFace.rectTransform, size, size);
        // 押せる所（丸より広く）
        Image hit = HomeKit.Flat(m, new Color(0f, 0f, 0f, 0f), "Tap_" + p.stage.stageName, true);
        HomeKit.Fill(hit.rectTransform);
        Button b = hit.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        int index = p.index;
        b.onClick.AddListener(() => OnMarkerTapped(index));

        Color onFace = p.unlocked ? UITheme.DarkText : new Color32(0xC8, 0xB8, 0x90, 0xFF);
        if (p.boss)
        {
            Image skull = HomeKit.Picture(p.markerFace.transform, PixIcons.Get("skull"), "Boss");
            skull.color = p.unlocked ? UITheme.DarkText : UITheme.Danger;
            HomeKit.Center(skull.rectTransform, size * 0.62f, size * 0.62f);
        }
        else if (!p.unlocked)
        {
            Image lk = HomeKit.Picture(p.markerFace.transform, PixIcons.Get("lock"), "Lock");
            lk.color = onFace;
            HomeKit.Center(lk.rectTransform, 30f, 30f);
        }
        else
        {
            TextMeshProUGUI num = HomeKit.Text(p.markerFace.transform, number.ToString(), 32f, onFace, TextAlignmentOptions.Center, "Number", true);
            HomeKit.Fill(num.rectTransform);
        }
        if (p.cleared)
        {
            Image back = HomeKit.Dot(m, PaperEdge, 34f, "CheckBack");
            HomeKit.Center(back.rectTransform, 34f, 34f, size * 0.4f, -size * 0.36f);
            Image paper = HomeKit.Dot(back.transform, PaperCol, 28f, "Face");
            HomeKit.Center(paper.rectTransform, 28f, 28f);
            Image check = HomeKit.Picture(back.transform, PixIcons.Get("check"), "Check");
            check.color = Wax;
            HomeKit.Center(check.rectTransform, 24f, 24f);
        }
    }

    // ── 紙の依頼書 ──
    void MakePaper(ContinentData continent, Paper p, int number)
    {
        RectTransform root = HomeKit.Rect(content, "Paper_" + p.stage.stageName);
        root.anchorMin = root.anchorMax = new Vector2(0f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(PaperW, PaperH);
        p.root = root;

        Image shadow = HomeKit.Flat(root, new Color(0f, 0f, 0f, 0.45f), "Shadow");
        HomeKit.Fill(shadow.rectTransform, 8f, 10f, -8f, -10f);

        p.body = HomeKit.Plate(root, Pix.Shape.Solid, p.unlocked ? PaperCol : PaperLock, "Card_" + p.stage.stageName, true);
        Transform card = p.body.transform;
        HomeKit.Fill(p.body.rectTransform);
        // 古い紙のしみ
        for (int k = 0; k < 3; k++)
        {
            Image stain = HomeKit.Picture(card, GeneratedSprites.RadialGlow, "Stain");
            stain.color = new Color(0.45f, 0.30f, 0.12f, 0.16f);
            float s = 90f + 40f * ((p.index + k) % 3);
            HomeKit.Center(stain.rectTransform, s, s,
                ((p.index * 53 + k * 97) % 200) - 100f, ((p.index * 31 + k * 71) % 240) - 120f);
        }
        Image edge = HomeKit.Outline(card, PaperEdge, "Edge", true);
        HomeKit.Fill(edge.rectTransform);
        Image inner = HomeKit.Outline(card, new Color(Ink2.r, Ink2.g, Ink2.b, 0.55f), "Inner");
        HomeKit.Fill(inner.rectTransform, 10f, 10f, 10f, 10f);
        // 下のふちに影（紙の厚み）
        Image fold = HomeKit.Flat(card, new Color(0.35f, 0.24f, 0.10f, 0.25f), "Fold");
        HomeKit.Bottom(fold.rectTransform, 4f, 10f, 4f, 4f);
        if (p.now)
        {
            Image glow = HomeKit.Outline(card, UITheme.Accent, "Now", true);
            HomeKit.Fill(glow.rectTransform, -8f, -8f, -8f, -8f);
        }

        Button button = p.body.gameObject.AddComponent<Button>();
        button.targetGraphic = p.body;
        button.transition = Selectable.Transition.None;
        ButtonPress.Add(p.body.gameObject);
        int index = p.index;
        button.onClick.AddListener(() => OnPaperTapped(index));

        // 番号（大きく）。ボスは赤で BOSS
        string tag = continent.continentNumber + "-" + number + (p.boss ? "  BOSS" : "");
        TextMeshProUGUI tagText = HomeKit.Text(card, tag, 34f,
            p.boss ? StampCol : p.unlocked ? Ink2 : InkLock, TextAlignmentOptions.Center, "Tag", true);
        HomeKit.Top(tagText.rectTransform, 20f, 42f, 20f, 20f);

        // 景色の絵
        Image frame = HomeKit.Flat(card, PaperEdge, "Thumb");
        HomeKit.Top(frame.rectTransform, 66f, 158f, 20f, 20f);
        Image picture = HomeKit.Picture(frame.transform, p.stage.stageImage, "Picture");
        HomeKit.Fill(picture.rectTransform, 4f, 4f, 4f, 4f);
        picture.preserveAspect = false;
        if (!p.unlocked)
        {
            picture.color = new Color(0.40f, 0.38f, 0.34f, 1f);
            Image lk = HomeKit.Picture(frame.transform, PixIcons.Get("lock"), "Lock");
            lk.color = new Color32(0xE6, 0xD2, 0xA2, 0xFF);
            HomeKit.Center(lk.rectTransform, 64f, 64f);
        }

        // 名前の帯（両はしに切り込み）
        RectTransform ribbon = HomeKit.Rect(card, "Ribbon");
        HomeKit.Top(ribbon, 238f, 70f, 6f, 6f);
        Image rFace = HomeKit.Plate(ribbon, Pix.Shape.Solid, p.unlocked ? Ribbon : RibbonLock, "Face");
        HomeKit.Fill(rFace.rectTransform);
        Image rEdge = HomeKit.Outline(ribbon, PaperEdge, "Edge", true);
        HomeKit.Fill(rEdge.rectTransform);
        for (int side = 0; side < 2; side++)
        {
            Image notch = HomeKit.Flat(ribbon, p.unlocked ? PaperCol : PaperLock, "Notch");
            RectTransform n = notch.rectTransform;
            n.anchorMin = n.anchorMax = new Vector2(side, 0.5f);
            n.pivot = new Vector2(0.5f, 0.5f);
            n.sizeDelta = new Vector2(22f, 22f);
            n.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        TextMeshProUGUI name = HomeKit.Text(ribbon, p.stage.stageName, 38f,
            p.unlocked ? Ink : InkLock, TextAlignmentOptions.Center, "Name", true);
        HomeKit.Fill(name.rectTransform, 22f, 4f, 22f, 4f);
        name.enableAutoSizing = true; name.fontSizeMax = 38f; name.fontSizeMin = 20f;
        name.textWrappingMode = TextWrappingModes.NoWrap;

        // 倒した：絵の上に赤い「討伐済」の判子（少し傾ける）
        if (p.cleared)
        {
            RectTransform stamp = HomeKit.Rect(card, "Stamp");
            stamp.anchorMin = stamp.anchorMax = new Vector2(0.5f, 1f);
            stamp.pivot = new Vector2(0.5f, 0.5f);
            stamp.sizeDelta = new Vector2(176f, 70f);
            stamp.anchoredPosition = new Vector2(24f, -170f);
            stamp.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Image sBack = HomeKit.Flat(stamp, new Color(0.95f, 0.88f, 0.72f, 0.55f), "Back");
            HomeKit.Fill(sBack.rectTransform);
            Image sEdge = HomeKit.Outline(stamp, StampCol, "Edge", true);
            HomeKit.Fill(sEdge.rectTransform);
            Image sEdge2 = HomeKit.Outline(stamp, StampCol, "Edge2");
            HomeKit.Fill(sEdge2.rectTransform, 6f, 6f, 6f, 6f);
            TextMeshProUGUI st = HomeKit.Text(stamp, "討伐済", 38f, StampCol, TextAlignmentOptions.Center, "Text", true);
            HomeKit.Fill(st.rectTransform);
            p.stamp = stamp;
        }

        // 鋲（ボスは赤い封蝋の色）。今のステージには旗
        Image pinShadow = HomeKit.Dot(root, new Color(0f, 0f, 0f, 0.45f), 36f, "PinShadow");
        PinAt(pinShadow.rectTransform, 36f, 4f, -6f);
        Image pin = HomeKit.Dot(root, p.boss ? Wax : Brass, 34f, "Pin");
        PinAt(pin.rectTransform, 34f, 0f, 0f);
        Image pinRim = HomeKit.Outline(pin.transform, PaperEdge, "Rim", true);
        HomeKit.Fill(pinRim.rectTransform);
        Image shine = HomeKit.Dot(pin.transform, new Color(1f, 0.95f, 0.8f, 0.85f), 10f, "Shine");
        HomeKit.Center(shine.rectTransform, 10f, 10f, -6f, 6f);
        if (p.now)
        {
            Image flag = HomeKit.Picture(root, PixIcons.Get("flag"), "Here");
            RectTransform f = flag.rectTransform;
            f.anchorMin = f.anchorMax = new Vector2(0.5f, 1f);
            f.pivot = new Vector2(0.2f, 0f);
            f.sizeDelta = new Vector2(56f, 56f);
            f.anchoredPosition = new Vector2(14f, -6f);
        }
    }

    static void PinAt(RectTransform rt, float size, float dx, float dy)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(dx, -10f + dy);
    }

    // ── 押した時 ──
    void OnPaperTapped(int index)
    {
        Paper p = papers[index];
        if (!p.unlocked) { UiFx.Shake(p.root, 8f, 0.2f); SnapTo(index); return; }
        Sound.Play(Sound.UiTap, 0.6f);
        SnapTo(index);
        if (manager != null) manager.OpenFromRoute(p.stage);
    }

    void OnMarkerTapped(int index)
    {
        Paper p = papers[index];
        if (index == selected && p.unlocked && snapTo < 0) { OnPaperTapped(index); return; }
        if (!p.unlocked) UiFx.Shake(p.marker, 8f, 0.2f);
        else Sound.Play(Sound.UiTap, 0.5f);
        SnapTo(index);
    }

    void SnapTo(int index)
    {
        snapTo = index;
        strip.StopMovement();
    }

    // その紙を真ん中へ（画面が開いて大きさが決まってから送る）
    public void Focus(StageData stage)
    {
        for (int i = 0; i < papers.Count; i++)
            if (papers[i].stage == stage) { focusOn = i; return; }
    }

    float PaperX(int i) => sidePad + PaperW * 0.5f + i * Step;
    float ScrollFor(int i) => -(PaperX(i) - viewport.rect.width * 0.5f);

    void LateUpdate()
    {
        if (viewport == null || papers.Count == 0) return;
        float vw = viewport.rect.width;
        if (vw <= 1f) return;

        // 幅が決まったら（変わったら）並べ直す
        if (Mathf.Abs(vw - lastView) > 0.5f)
        {
            lastView = vw;
            sidePad = vw * 0.5f - PaperW * 0.5f;
            content.sizeDelta = new Vector2(sidePad * 2f + PaperW + (papers.Count - 1) * Step, 0f);
            for (int i = 0; i < papers.Count; i++)
                papers[i].root.anchoredPosition = new Vector2(PaperX(i), -12f);
            if (focusOn < 0) focusOn = Mathf.Max(0, selected);
        }
        if (focusOn >= 0)
        {
            strip.StopMovement();
            content.anchoredPosition = new Vector2(ScrollFor(focusOn), 0f);
            snapTo = -1;
            focusOn = -1;
            mapSnap = true;
        }

        float center = -content.anchoredPosition.x + vw * 0.5f;
        float c = (center - sidePad - PaperW * 0.5f) / Step;

        // 指を離したら近い紙に止める
        if (drag != null && drag.dragging) snapTo = -1;
        else
        {
            int target = snapTo >= 0 ? snapTo : (Mathf.Abs(strip.velocity.x) < 260f ? Mathf.Clamp(Mathf.RoundToInt(c), 0, papers.Count - 1) : -1);
            if (target >= 0)
            {
                if (snapTo < 0) strip.StopMovement();
                float x = Mathf.Lerp(content.anchoredPosition.x, ScrollFor(target), 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                content.anchoredPosition = new Vector2(x, 0f);
                if (Mathf.Abs(x - ScrollFor(target)) < 1f) snapTo = -1;
            }
        }

        int nearest = Mathf.Clamp(Mathf.RoundToInt(c), 0, papers.Count - 1);
        if (nearest != selected) Select(nearest);

        // 紙：真ん中ほど大きく・持ち上げて・まっすぐ。近い紙ほど上に重ねる
        for (int i = 0; i < papers.Count; i++)
        {
            Paper p = papers[i];
            float d = Mathf.Clamp01(Mathf.Abs(i - c));
            float s = Mathf.Lerp(1.08f, 0.9f, d);
            p.root.localScale = new Vector3(s, s, 1f);
            p.root.anchoredPosition = new Vector2(PaperX(i), Mathf.Lerp(Lift, -12f, d));
            p.root.localRotation = Quaternion.Euler(0f, 0f, p.tilt * d);
        }
        // 遠い紙から順に並べ、最後（いちばん上）に真ん中の紙
        orderBuf.Clear();
        for (int i = 0; i < papers.Count; i++) orderBuf.Add(i);
        orderBuf.Sort((x, y) => Mathf.Abs(y - c).CompareTo(Mathf.Abs(x - c)));
        for (int k = 0; k < orderBuf.Count; k++) papers[orderBuf[k]].root.SetSiblingIndex(k);

        PanMap();
    }

    readonly List<int> orderBuf = new List<int>();

    void Select(int index)
    {
        selected = index;
        Paper p = papers[index];
        if (cursor != null)
        {
            float size = (p.boss ? 78f : 62f) + 34f;
            cursor.anchorMin = cursor.anchorMax = p.stage.mapPosition;
            cursor.pivot = new Vector2(0.5f, 0.5f);
            cursor.sizeDelta = new Vector2(size, size);
            cursor.anchoredPosition = Vector2.zero;
            arrow.anchorMin = arrow.anchorMax = p.stage.mapPosition;
            arrow.pivot = new Vector2(0.5f, 0f);
            cursor.SetAsLastSibling();
            p.marker.SetAsLastSibling();
            arrow.SetAsLastSibling();
            UiFx.Pop(cursor, 0.7f, 0.18f);
        }
    }

    // 地図：窓を覆うちょうどの大きさ。印全体の真ん中から、選んだステージの方へ少し寄る（はしの印も切れにくい）
    void PanMap()
    {
        if (mapImage == null || selected < 0) return;
        float vw = mapWin.rect.width, vh = mapWin.rect.height;
        if (vw <= 1f || vh <= 1f) return;
        float side = Mathf.Max(vw, vh) * 1.04f;
        mapRect.sizeDelta = new Vector2(side, side);
        Vector2 p = Vector2.Lerp(markCenter, papers[selected].stage.mapPosition, 0.4f);
        Vector2 target = -(p - new Vector2(0.5f, 0.5f)) * side;
        float mx = Mathf.Max(0f, (side - vw) * 0.5f), my = Mathf.Max(0f, (side - vh) * 0.5f);
        target.x = Mathf.Clamp(target.x, -mx, mx);
        target.y = Mathf.Clamp(target.y, -my, my);
        if (mapSnap) { mapRect.anchoredPosition = target; mapSnap = false; }
        else mapRect.anchoredPosition = Vector2.Lerp(mapRect.anchoredPosition, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
    }

    void Update()
    {
        if (pulse != null)
        {
            float t = Mathf.Repeat(Time.unscaledTime, 1.5f) / 1.5f;
            float s = 1f + 0.6f * t;
            pulse.localScale = new Vector3(s, s, 1f);
            Color c = UITheme.Accent; c.a = 0.7f * (1f - t);
            pulseImage.color = c;
        }
        if (cursorImage != null)
        {
            Color c = UITheme.Gold; c.a = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);
            cursorImage.color = c;
        }
        if (arrow != null && selected >= 0)
        {
            float size = papers[selected].boss ? 78f : 62f;
            arrow.anchoredPosition = new Vector2(0f, size * 0.5f + 18f + 6f * Mathf.Sin(Time.unscaledTime * 5f));
        }
    }

    Paper Find(StageData stage)
    {
        foreach (Paper p in papers) if (p.stage == stage) return p;
        return null;
    }

    // 倒した時：その紙へ送って、判子を押す
    public void PlayClear(StageData stage)
    {
        Paper p = Find(stage);
        if (p == null) return;
        SnapTo(p.index);
        UiFx.Punch(p.root, 0.12f, 0.3f);
        UiFx.Flash(p.body, UITheme.Gold, 0.4f);
        if (p.stamp != null) UiFx.Pop(p.stamp, 2.2f, 0.28f);
        if (p.marker != null) UiFx.Punch(p.marker, 0.35f, 0.3f);
        if (p.markerFace != null) UiFx.Flash(p.markerFace, Color.white, 0.4f);
    }

    // 行けるようになった時：その紙へ送って、印が現れる
    public void PlayUnlock(StageData stage)
    {
        Paper p = Find(stage);
        if (p == null) return;
        SnapTo(p.index);
        UiFx.Flash(p.body, Color.white, 0.5f);
        if (p.marker != null) UiFx.Pop(p.marker, 0.2f, 0.35f);
        if (p.markerFace != null) UiFx.Flash(p.markerFace, Color.white, 0.5f);
    }
}
