using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 画面の共通部品（2026-11-26 作り直し。絵は使わず、コードで描くドットの板と文字だけ。docs/UI_REBUILD.md）
//
//   全画面を同じ「型」で組む：
//     見出しの段（題・右に小さな情報・×）
//     上の枠（その画面の要約・窓）
//     絞り込みの札（必要な画面だけ）
//     一覧（行型。1行＝絵・名前・印・数字・差）
//     下の一段（決めるボタン1つ＋脇のボタン2つまで）
//   色・大きさ・印の並びはここで決め、各画面はこれだけを使う。
//
//   面の色は「縁の色」：Paper＝枠・Paper2＝くぼみ・Card＝行の札・Window＝窓。中の暗い面は板の絵（Pix）が持つ。
//   それ以外の色を Box に渡すと、その色で塗った四角（角が少し欠ける）になる。
//   選んでいる物は金の縁（Selected）、決めるボタンは琥珀の塗り（Primary。1 画面に 1 つ）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class HomeKit
{
    static Color Rgb(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

    // ─── 色 ───
    public static readonly Color Bg       = UITheme.Background;      // 画面の奥（夜空）
    public static readonly Color Paper    = UITheme.Panel;           // 枠（画面の面）
    public static readonly Color Paper2   = UITheme.PanelSunken;     // くぼみ（枠の中の下地）
    public static readonly Color Card     = UITheme.PanelRaised;     // 行の札
    public static readonly Color CardOn   = Rgb(0x66DBCC);           // 装備中の札（縁の色）
    public static readonly Color Ink      = UITheme.Text;
    public static readonly Color Sub      = UITheme.SubText;
    public static readonly Color Line     = UITheme.Line;
    public static readonly Color Light    = UITheme.LightText;
    public static readonly Color Primary  = UITheme.Accent;          // 決めるボタン（琥珀）
    public static readonly Color Gold     = UITheme.Gold;
    public static readonly Color Good     = UITheme.Good;
    public static readonly Color Bad      = UITheme.Danger;
    public static readonly Color Window   = UITheme.Window;          // 暗い窓（軌道・並びを見せる所）
    public static readonly Color Dim      = new Color(0.02f, 0.03f, 0.07f, 0.80f);
    public static readonly Color Disabled = UITheme.Disabled;
    public static readonly Color Selected = UITheme.Gold;            // 選んでいる物（縁の色）
    public static readonly Color Dark     = Selected;                // 古い名前（選んだ札）

    // 印の色（全画面で固定。字を読まなくても色で分かる）
    public static readonly Color Phy   = Rgb(0xA9B1C4);   // 物理
    public static readonly Color Mag   = Rgb(0x5B9BF5);   // 魔法
    public static readonly Color Blood = Rgb(0xE5564B);   // 血
    public static readonly Color Atk   = Rgb(0xF08A3C);   // 攻撃
    public static readonly Color Def   = Rgb(0x4FA3D9);   // 守り
    public static readonly Color Sup   = Rgb(0xB58CF0);   // 補助
    public static readonly Color Heal  = Rgb(0x5FD27A);   // 回復
    public static readonly Color Near  = Rgb(0xD9A066);   // 近接
    public static readonly Color Far   = Rgb(0x6FC3C9);   // 遠距離
    public static readonly Color Auto  = Rgb(0x8FA0B8);   // 自動
    public static readonly Color Passive = Rgb(0xE0B84A); // 常時
    public static readonly Color MpCol = Rgb(0x4F9BF0);
    public static readonly Color HpCol = Rgb(0xF0604F);

    static readonly Color[] rarityColors =
    {
        Rgb(0x9AA3B5), Rgb(0x5FD27A), Rgb(0x5B9BF5), Rgb(0xB77BFF), Rgb(0xFFB02E),
    };
    static readonly string[] rarityLabels = { "C", "R", "SR", "SSR", "UR" };
    public static Color RarityColor(int r) => rarityColors[Mathf.Clamp(r, 0, 4)];
    public static string RarityLabel(int r) => rarityLabels[Mathf.Clamp(r, 0, 4)];

    // ─── 大きさ（基準の画面：幅 1000）───
    public const float Side = 24f;        // 画面の左右の余白
    public const float RowH = 120f;       // 一覧の1行
    public const float HeaderH = 100f;    // 見出しの段
    public const float FooterH = 128f;    // 下の一段
    public const float ChipH = 58f;       // 絞り込みの札
    public const float Radius = 1f;       // 角丸の絵の倍率

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 置き場所
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static RectTransform Rect(Transform parent, string name)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    // 親いっぱいに（左・上・右・下の余白）
    public static void Fill(RectTransform rt, float l = 0f, float t = 0f, float r = 0f, float b = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    public static void Top(RectTransform rt, float y, float h, float l = 0f, float r = 0f)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(l, -y - h); rt.offsetMax = new Vector2(-r, -y);
    }

    public static void Bottom(RectTransform rt, float y, float h, float l = 0f, float r = 0f)
    {
        rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(l, y); rt.offsetMax = new Vector2(-r, y + h);
    }

    public static void TL(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
    }

    public static void TR(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-x, -y); rt.sizeDelta = new Vector2(w, h);
    }

    public static void Center(RectTransform rt, float w, float h, float dx = 0f, float dy = 0f)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(dx, dy); rt.sizeDelta = new Vector2(w, h);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 面・文字
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 色から板の形を選ぶ（面の色＝縁の色。それ以外は塗りの四角）
    static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

    static Pix.Shape ShapeOf(Color c)
    {
        if (c.a < 0.999f) return Pix.Shape.Flat;
        if (Same(c, Paper)) return Pix.Shape.Frame;
        if (Same(c, Paper2) || Same(c, Window)) return Pix.Shape.Well;
        if (Same(c, Card) || Same(c, CardOn)) return Pix.Shape.Raised;
        return Pix.Shape.Flat;
    }

    // 面（色で形が決まる。上の説明の通り）
    public static Image Box(Transform parent, Color color, string name = "Box", bool raycast = false) =>
        Plate(parent, ShapeOf(color), color, name, raycast);

    // 形を決めて作る板（Frame・Raised・Well・Slot は色＝縁の色。Solid・Flat は色＝塗り）
    public static Image Plate(Transform parent, Pix.Shape shape, Color tint, string name = "Plate", bool raycast = false)
    {
        RectTransform rt = Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        Pix.Apply(img, shape, tint);
        if (shape != Pix.Shape.Flat) PixFit.Add(img);
        img.raycastTarget = raycast;
        return img;
    }

    // 丸い印（ドットの丸）
    public static Image Dot(Transform parent, Color color, float size, string name = "Dot")
    {
        RectTransform rt = Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = Pix.Disc;
        img.color = color;
        img.raycastTarget = false;
        Size(img, size, size);
        return img;
    }

    // 角の無いただの面
    public static Image Flat(Transform parent, Color color, string name = "Flat", bool raycast = false)
    {
        RectTransform rt = Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    // 枠線（ドットの線。thick＝2 ドット）
    public static Image Outline(Transform parent, Color color, string name = "Outline", bool thick = false)
    {
        RectTransform rt = Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        Pix.Apply(img, thick ? Pix.Shape.OutlineThick : Pix.Shape.Outline, color);
        PixFit.Add(img);
        img.raycastTarget = false;
        Fill(rt);
        return img;
    }

    public static Image Picture(Transform parent, Sprite sprite, string name = "Picture")
    {
        RectTransform rt = Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = sprite != null;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Left, string name = "Text", bool bold = false, bool wrap = false)
    {
        TextMeshProUGUI t = UITheme.NewText(parent, text, size, color, align, name);
        if (bold) t.fontStyle |= FontStyles.Bold;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
        // ★ 2026-11-04 1行の字は、上下の余白を負にして「縦に入らない」と判定させない。
        //   この書体は1行の高さが字の1.45倍あり、Ellipsis は1行目が縦に入らないと字を全部消してしまう
        //   （名前・数字・Lv・見出しが消えていた）。横は今まで通り「…」で切る
        if (!wrap) t.margin = new Vector4(0f, -size, 0f, -size);
        return t;
    }

    // 文字の高さを中身に合わせる（一覧の中の段落）
    public static TextMeshProUGUI Paragraph(Transform parent, string text, float size, Color color, bool bold = false)
    {
        TextMeshProUGUI t = Text(parent, text, size, color, TextAlignmentOptions.TopLeft, "Paragraph", bold, true);
        ContentSizeFitter f = t.gameObject.AddComponent<ContentSizeFitter>();
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return t;
    }

    public static LayoutElement Size(Component c, float w = -1f, float h = -1f, float flexW = -1f, float flexH = -1f)
    {
        LayoutElement e = c.GetComponent<LayoutElement>();
        if (e == null) e = c.gameObject.AddComponent<LayoutElement>();
        if (w >= 0f) e.preferredWidth = w;
        if (h >= 0f) { e.preferredHeight = h; e.minHeight = h; }
        if (flexW >= 0f) e.flexibleWidth = flexW;
        if (flexH >= 0f) e.flexibleHeight = flexH;
        return e;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ボタン
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // Primary＝決める（琥珀の塗り）／Gold＝金の塗り／Danger＝消す・戻せない（赤の塗り）
    // Normal＝ふつう（青い縁）／Dark＝選んでいる（金の縁）／Ghost＝線だけ
    public enum Btn { Primary, Normal, Ghost, Gold, Dark, Danger }

    public static Button Button(Transform parent, string label, Btn style, UnityAction onClick, float fontSize = 30f, string name = "Button")
    {
        Pix.Shape shape; Color bg, fg;
        switch (style)
        {
            case Btn.Primary: shape = Pix.Shape.Solid; bg = Primary; fg = UITheme.DarkText; break;
            case Btn.Gold: shape = Pix.Shape.Solid; bg = Gold; fg = UITheme.DarkText; break;
            case Btn.Danger: shape = Pix.Shape.Solid; bg = Bad; fg = Light; break;
            case Btn.Dark: shape = Pix.Shape.Raised; bg = Selected; fg = Light; break;
            case Btn.Ghost: shape = Pix.Shape.Flat; bg = new Color(0f, 0f, 0f, 0f); fg = Ink; break;
            default: shape = Pix.Shape.Raised; bg = Card; fg = Ink; break;
        }
        bool solid = shape == Pix.Shape.Solid;
        Image img = Plate(parent, shape, bg, name, true);
        if (style == Btn.Ghost) Outline(img.transform, Line, "Edge");
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f);
        cb.selectedColor = Color.white;
        cb.disabledColor = style == Btn.Ghost ? new Color(1f, 1f, 1f, 0.4f) : solid ? new Color(0.42f, 0.44f, 0.52f, 1f) : new Color(0.55f, 0.56f, 0.62f, 1f);
        cb.fadeDuration = 0.06f;
        b.colors = cb;
        TextMeshProUGUI t = Text(img.transform, label, fontSize, fg, TextAlignmentOptions.Center, "Label", true);
        Fill(t.rectTransform, 8f, 0f, 8f, 0f);
        // ★ 2026-12-07 字が入らない時は「…」で切らずに縮める（字を大きくした分、細いボタンで切れないように）
        t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = Mathf.Min(t.fontSize, 18f);
        // 押すと沈む。押せない時は字を薄くする（塗りのボタンは板が暗くなるだけ）
        ButtonPress press = ButtonPress.Add(img.gameObject);
        if (press != null && !solid) press.dimWhenOff = t;
        if (onClick != null) b.onClick.AddListener(onClick);
        b.onClick.AddListener(() => Sound.Play(Sound.UiTap, 0.6f));
        return b;
    }

    public static void SetLabel(Button b, string label)
    {
        if (b == null) return;
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t != null) t.text = label;
    }

    public static void SetLabelColor(Button b, Color c)
    {
        if (b == null) return;
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t != null) t.color = c;
    }

    // 絞り込みの札（点いている時は金の縁）
    public static Button Chip(Transform parent, string label, bool on, UnityAction onClick, Color? onColor = null, float fontSize = 24f)
    {
        Image img = Plate(parent, Pix.Shape.Frame, on ? (onColor ?? Selected) : Paper, "Chip_" + label, true);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = cb;
        TextMeshProUGUI t = Text(img.transform, label, fontSize, on ? Light : Ink, TextAlignmentOptions.Center, "Label", on);
        Fill(t.rectTransform, 14f, 0f, 14f, 0f);
        float w = t.GetPreferredValues(label).x + 34f;
        Size(img, Mathf.Max(w, 60f), ChipH);
        ButtonPress.Add(img.gameObject);
        if (onClick != null) b.onClick.AddListener(onClick);
        return b;
    }

    // 画面の切り替え（武器／スキル／アクセサリ など。横いっぱいに等分）。選んでいる物＝金の縁と明るい字
    public static Button[] Segments(Transform parent, string[] labels, int on, System.Action<int> onPick, float h = 64f, float fontSize = 30f)
    {
        RectTransform row = HRow(parent, h, 6f, TextAnchor.MiddleCenter);
        Button[] result = new Button[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            bool sel = i == on;
            Button b = Button(row, labels[i], sel ? Btn.Dark : Btn.Normal, () => onPick(idx), fontSize, "Seg_" + labels[i]);
            if (!sel)
            {
                SetLabelColor(b, Sub);
                if (b.targetGraphic != null) b.targetGraphic.color = Paper;
            }
            Size(b, -1f, h, 1f);
            result[i] = b;
        }
        return result;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 並べる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static RectTransform HRow(Transform parent, float h, float spacing = 8f, TextAnchor align = TextAnchor.MiddleLeft, int padL = 0, int padR = 0, string name = "Row")
    {
        RectTransform rt = Rect(parent, name);
        HorizontalLayoutGroup g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        g.spacing = spacing; g.childAlignment = align;
        g.padding = new RectOffset(padL, padR, 0, 0);
        g.childControlWidth = true; g.childControlHeight = true;
        g.childForceExpandWidth = false; g.childForceExpandHeight = false;
        Size(rt, -1f, h);
        return rt;
    }

    public static RectTransform VList(Transform parent, float spacing = 8f, int pad = 0, string name = "List")
    {
        RectTransform rt = Rect(parent, name);
        VerticalLayoutGroup g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        g.spacing = spacing; g.childAlignment = TextAnchor.UpperCenter;
        g.padding = new RectOffset(pad, pad, pad, pad);
        g.childControlWidth = true; g.childControlHeight = true;
        g.childForceExpandWidth = true; g.childForceExpandHeight = false;
        ContentSizeFitter f = rt.gameObject.AddComponent<ContentSizeFitter>();
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rt;
    }

    public static RectTransform Grid(Transform parent, int columns, Vector2 cell, float spacing = 8f, int pad = 0, string name = "Grid")
    {
        RectTransform rt = Rect(parent, name);
        GridLayoutGroup g = rt.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = cell; g.spacing = new Vector2(spacing, spacing);
        g.padding = new RectOffset(pad, pad, pad, pad);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = columns;
        g.childAlignment = TextAnchor.UpperLeft;
        ContentSizeFitter f = rt.gameObject.AddComponent<ContentSizeFitter>();
        f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rt;
    }

    // 縦に送る一覧（中身は VList）
    public static ScrollRect Scroll(Transform parent, out RectTransform content, float spacing = 8f, int pad = 8, string name = "Scroll")
    {
        RectTransform rt = Rect(parent, name);
        ScrollRect s = rt.gameObject.AddComponent<ScrollRect>();
        RectTransform viewport = Rect(rt, "Viewport");
        Fill(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image vi = viewport.gameObject.AddComponent<Image>();
        vi.color = new Color(0f, 0f, 0f, 0f);   // 指を受ける
        content = VList(viewport, spacing, pad, "Content");
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(0f, 0f); content.offsetMax = new Vector2(0f, 0f);
        s.viewport = viewport; s.content = content;
        s.horizontal = false; s.vertical = true;
        s.movementType = ScrollRect.MovementType.Clamped;
        s.scrollSensitivity = 30f;
        s.decelerationRate = 0.12f;
        return s;
    }

    // ★ 2026-11-05 縦の一覧を、その行が見える所まで送る（案内が指す行が画面の外にある時）
    public static void ScrollTo(RectTransform row)
    {
        if (row == null) return;
        ScrollRect sr = row.GetComponentInParent<ScrollRect>();
        if (sr == null || !sr.vertical || sr.content == null || sr.viewport == null) return;
        Canvas.ForceUpdateCanvases();
        RectTransform content = sr.content, viewport = sr.viewport;
        Vector3[] c = new Vector3[4];
        row.GetWorldCorners(c);
        float top = -content.InverseTransformPoint(c[1]).y;      // 中身の上端からの距離（中身の pivot は上）
        float bottom = -content.InverseTransformPoint(c[0]).y;
        float h = viewport.rect.height, H = content.rect.height;
        if (H <= h + 1f) return;
        float offset = Mathf.Clamp((top + bottom) * 0.5f - h * 0.5f, 0f, H - h);   // 行を真ん中に
        sr.StopMovement();
        sr.verticalNormalizedPosition = 1f - offset / (H - h);
    }

    public static void Clear(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            GameObject c = t.GetChild(i).gameObject;
            c.SetActive(false);
            Object.Destroy(c);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 小さな部品
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 色の四角に1文字の印
    public static Image Badge(Transform parent, HomeKinds.Badge b, float size = 24f)
    {
        Image img = Plate(parent, Pix.Shape.Solid, b.color, "Badge_" + b.ch);
        Size(img, size, size);
        TextMeshProUGUI t = Text(img.transform, b.ch, size * 0.62f, UITheme.Readable(Light, b.color), TextAlignmentOptions.Center, "Ch", true);
        Fill(t.rectTransform);
        if (!string.IsNullOrEmpty(b.tip)) LongPressTip.Add(img, () => b.tip);
        return img;
    }

    public static RectTransform Badges(Transform parent, HomeKinds.Badge[] badges, float size = 24f, float gap = 4f)
    {
        RectTransform row = HRow(parent, size, gap, TextAnchor.MiddleLeft, 0, 0, "Badges");
        if (badges != null) foreach (HomeKinds.Badge b in badges) Badge(row, b, size);
        return row;
    }

    // 棒（fill の anchorMax.x で長さ）
    public static Image Meter(Transform parent, float h, Color fill, string name = "Meter")
    {
        Image back = Plate(parent, Pix.Shape.Flat, new Color(Line.r, Line.g, Line.b, 0.6f), name);
        Size(back, -1f, h);
        Image f = Plate(back.transform, Pix.Shape.Flat, fill, "Fill");
        RectTransform fr = f.rectTransform;
        fr.anchorMin = new Vector2(0f, 0f); fr.anchorMax = new Vector2(1f, 1f);
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        return f;
    }

    public static void SetMeter(Image fill, float ratio)
    {
        if (fill == null) return;
        ratio = Mathf.Clamp01(ratio);
        fill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        fill.enabled = ratio > 0.001f;
    }

    public static RectTransform Pips(Transform parent, int on, int total, float size = 18f, Color? onColor = null, string name = "Pips")
    {
        RectTransform row = HRow(parent, size, 4f, TextAnchor.MiddleLeft, 0, 0, name);
        for (int i = 0; i < total; i++)
            Dot(row, i < on ? (onColor ?? Gold) : Line, size, "Pip");
        Size(row, size * total + 4f * (total - 1), size);
        return row;
    }

    // 絵の枠（レア度の色の縁・暗い中・左下に限界突破の数）
    public static RectTransform IconFrame(Transform parent, Sprite icon, int rarity, float size, int level = 0, string name = "Icon", bool dim = false)
    {
        Image frame = Plate(parent, Pix.Shape.Slot, dim ? Disabled : RarityColor(rarity), name);
        Size(frame, size, size);
        RectTransform inner = Rect(frame.transform, "Inner");
        float pad = size >= 44f ? 10f : 6f;
        Fill(inner, pad, pad, pad, pad);
        Image pic = Picture(inner, icon, "Pic");
        Fill(pic.rectTransform);
        if (dim) pic.color = new Color(0.45f, 0.48f, 0.58f, 0.6f);
        if (level > 1)   // ★ 2026-11-09 限界突破の回数（突破0 は出さない）
        {
            Image tag = Plate(frame.transform, Pix.Shape.Solid, Gold, "Lv");
            RectTransform tr = tag.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 0f); tr.pivot = new Vector2(0f, 0f);
            tr.anchoredPosition = new Vector2(-2f, -2f); tr.sizeDelta = new Vector2(size * 0.5f, size * 0.28f);
            TextMeshProUGUI t = Text(tag.transform, "+" + (level - 1), size * 0.2f, UITheme.DarkText, TextAlignmentOptions.Center, "T", true);
            Fill(t.rectTransform);
        }
        return frame.rectTransform;
    }

    // 見出し（一覧の中の区切り）：太い文字＋右に小さな情報＋下線
    public static TextMeshProUGUI Section(Transform parent, string title, string right = null, float h = 50f)
    {
        RectTransform rt = Rect(parent, "Section_" + title);
        Size(rt, -1f, h);
        // ★ 2026-11-28 字は縦の真ん中に置く（1 行の字は上下の余白が負なので、下ぞろえだと字が下へはみ出して次の札に隠れていた）
        TextMeshProUGUI t = Text(rt, title, 30f, Ink, TextAlignmentOptions.Left, "Title", true);
        Fill(t.rectTransform, 4f, 0f, 200f, 8f);
        TextMeshProUGUI r = Text(rt, right ?? "", 24f, Sub, TextAlignmentOptions.Right, "Right");
        Fill(r.rectTransform, 200f, 0f, 4f, 8f);
        Image line = Flat(rt, Line, "Line");
        Bottom(line.rectTransform, 0f, 2f);
        return r;
    }

    public static Image Divider(Transform parent, float h = 2f, float alpha = 0.5f)
    {
        Image img = Flat(parent, new Color(Line.r, Line.g, Line.b, alpha), "Divider");
        Size(img, -1f, h);
        return img;
    }

    // 「名前　　　値」の1行
    public static TextMeshProUGUI KV(Transform parent, string key, string value, Color? valueColor = null, float h = 48f, float size = 28f)
    {
        RectTransform rt = Rect(parent, "KV_" + key);
        Size(rt, -1f, h);
        TextMeshProUGUI k = Text(rt, key, size, Sub, TextAlignmentOptions.MidlineLeft, "Key");
        Fill(k.rectTransform, 4f, 0f, 300f, 0f);
        TextMeshProUGUI v = Text(rt, value, size + 2f, valueColor ?? Ink, TextAlignmentOptions.MidlineRight, "Value", true);
        Fill(v.rectTransform, 300f, 0f, 4f, 0f);
        return v;
    }

    public static string Diff(float d, string unit = "", string format = "0")
    {
        if (Mathf.Abs(d) < 0.001f) return "<color=#" + ColorUtility.ToHtmlStringRGB(Sub) + ">±0</color>";
        string hex = ColorUtility.ToHtmlStringRGB(d > 0f ? Good : Bad);
        return $"<color=#{hex}>{(d > 0f ? "+" : "")}{d.ToString(format)}{unit}</color>";
    }

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の型：見出しの段・中身・下の一段
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public class Frame
    {
        public RectTransform root, header, body, footer;
        public TextMeshProUGUI title, sub;
        public Button close;
    }

    public static Frame MakeFrame(Transform parent, string title, UnityAction onClose, bool withFooter, string name = "Screen")
    {
        Frame f = new Frame();
        f.root = Rect(parent, name);
        Fill(f.root);

        f.header = Rect(f.root, "Header");
        Top(f.header, 0f, HeaderH, Side, Side);
        f.title = Text(f.header, title, 40f, Ink, TextAlignmentOptions.MidlineLeft, "Title", true);
        Fill(f.title.rectTransform, 4f, 0f, 360f, 0f);
        f.sub = Text(f.header, "", 22f, Sub, TextAlignmentOptions.MidlineRight, "Sub");
        Fill(f.sub.rectTransform, 300f, 0f, onClose != null ? 96f : 4f, 0f);
        if (onClose != null)
        {
            f.close = Button(f.header, "×", Btn.Ghost, onClose, 44f, "CloseButton");
            TR((RectTransform)f.close.transform, 0f, 10f, 76f, 76f);
        }
        Image line = Flat(f.header, Line, "Line");
        Bottom(line.rectTransform, 0f, 3f);

        f.body = Rect(f.root, "Body");
        Fill(f.body, Side, HeaderH + 10f, Side, withFooter ? FooterH + 12f : 8f);

        if (withFooter)
        {
            f.footer = HRow(f.root, FooterH - 24f, 12f, TextAnchor.MiddleCenter, 0, 0, "Footer");
            Bottom(f.footer, 12f, FooterH - 24f, Side, Side);
        }
        return f;
    }

    // 下の一段のボタン（決める＝琥珀・広い。脇＝ふつうの板）
    public static Button FooterButton(RectTransform footer, string label, bool primary, UnityAction onClick, float weight = 1f)
    {
        Button b = Button(footer, label, primary ? Btn.Primary : Btn.Normal, onClick, primary ? 34f : 28f, "Footer_" + label);
        Size(b, -1f, FooterH - 24f, primary ? weight * 1.8f : weight);
        return b;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 重ねて出す紙（シート）。後ろを暗くし、外を押すと閉じる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static Frame Sheet(Transform layer, string title, float heightRatio, UnityAction onClose, bool withFooter, string name = "Sheet")
    {
        RectTransform root = Rect(layer, name);
        Fill(root);
        Image dim = Flat(root, Dim, "Dim", true);
        Fill(dim.rectTransform);
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        void Close()
        {
            if (root == null) return;
            onClose?.Invoke();
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
        dimBtn.onClick.AddListener(Close);

        Image card = Box(root, Paper, "Card", true);
        RectTransform cr = card.rectTransform;
        cr.anchorMin = new Vector2(0f, 0f); cr.anchorMax = new Vector2(1f, heightRatio);
        cr.offsetMin = new Vector2(12f, 0f); cr.offsetMax = new Vector2(-12f, 0f);
        Button eat = card.gameObject.AddComponent<Button>();   // 紙の中を押しても閉じない
        eat.transition = Selectable.Transition.None;
        // 下から上がってくる
        UiFx.FadeIn(dim.gameObject, 0.14f);
        UiFx.SlideIn(cr, new Vector2(0f, -70f), 0.2f);

        Frame f = MakeFrame(card.transform, title, Close, withFooter, "Inner");
        f.root.name = name + "Inner";
        f.sub.rectTransform.offsetMax = new Vector2(-96f, 0f);
        Frame outer = new Frame { root = root, header = f.header, body = f.body, footer = f.footer, title = f.title, sub = f.sub, close = f.close };
        return outer;
    }

    public static void CloseSheet(Frame f)
    {
        if (f == null || f.close == null) return;
        f.close.onClick.Invoke();
    }

    // 今開いている確認の「はい」（案内が指す）
    public static Button OpenConfirmYes { get; private set; }

    // 確認の小さな紙
    public static void Confirm(Transform layer, string title, string body, string yes, UnityAction onYes, string no = "やめる", bool danger = false)
    {
        RectTransform root = Rect(layer, "Confirm");
        Fill(root);
        Image dim = Flat(root, Dim, "Dim", true);
        Fill(dim.rectTransform);
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        void Close() { OpenConfirmYes = null; if (root != null) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); } }
        dimBtn.onClick.AddListener(Close);

        Image card = Box(root, Paper, "Card", true);
        Center(card.rectTransform, 860f, 520f);
        Button eat = card.gameObject.AddComponent<Button>(); eat.transition = Selectable.Transition.None;
        UiFx.FadeIn(dim.gameObject, 0.12f);
        UiFx.Pop(card.transform, 0.92f, 0.16f);
        TextMeshProUGUI t = Text(card.transform, title, 36f, Ink, TextAlignmentOptions.Center, "Title", true);
        Top(t.rectTransform, 30f, 60f, 30f, 30f);
        TextMeshProUGUI b = Text(card.transform, body, 26f, Ink, TextAlignmentOptions.Center, "Body", false, true);
        Fill(b.rectTransform, 40f, 100f, 40f, 130f);
        RectTransform row = HRow(card.transform, 90f, 16f, TextAnchor.MiddleCenter, 0, 0, "Buttons");
        Bottom(row, 26f, 90f, 30f, 30f);
        Button noBtn = Button(row, no, Btn.Normal, Close, 28f, "No");
        Size(noBtn, -1f, 90f, 1f);
        Button yesBtn = Button(row, yes, danger ? Btn.Danger : Btn.Primary, () => { Close(); onYes?.Invoke(); }, 30f, "Yes");
        Size(yesBtn, -1f, 90f, 1.4f);
        OpenConfirmYes = yesBtn;
    }

    public static void Toast(string message) => HomeToast.Show(message);

    // 輪（軌道を描く）。コードで描く
    static Sprite ring;
    public static Sprite Ring
    {
        get
        {
            if (ring != null) return ring;
            const int size = 256; const float thick = 5f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            Vector2 c = new Vector2(size / 2f, size / 2f);
            float r = size / 2f - 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) - (r - thick / 2f));
                    float a = Mathf.Clamp01(thick / 2f - d + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            ring = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            ring.name = "Ring";
            return ring;
        }
    }

    public static Image RingImage(Transform parent, Color color, float diameter, string name = "Ring", float yRatio = 1f)
    {
        RectTransform rt = Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = Ring; img.color = color; img.raycastTarget = false;
        Center(rt, diameter, diameter * Mathf.Max(0.05f, yRatio));   // 楕円の軌道は縦の比率で
        return img;
    }

    public static string N(int n) => n.ToString("N0");
    public static string N(float n) => Mathf.RoundToInt(n).ToString("N0");
}
