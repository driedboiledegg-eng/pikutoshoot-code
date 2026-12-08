using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 画面の色と基本の部品（2026-11-26 作り直し。docs/UI_REBUILD.md §2）
//
//   見た目：暗い紺の「星図」。絵は使わず、板・枠・印は全部コードで描く（Pix・PixIcons）。
//   ・面の色（Panel・PanelRaised・PanelSunken・Window）は「縁の色」。板の中は暗い色で塗ってある
//       Panel＝枠つきの板 ／ PanelRaised＝押せる札 ／ PanelSunken・Window＝くぼんだ所
//   ・ただの塗りには Fill・FillRaised・FillSunken を使う
//   ・色は意味だけに使う：金＝選んだ・お金 ／ こはく（Accent）＝その画面で 1 つの決定ボタン
//       緑＝良くなる ／ 赤＝悪くなる・危ない ／ 水色＝かけら ／ 紫＝亡者のメダル
//   ・色の上の文字は Readable() で読める色に直す（こはく・金・緑の上は暗い文字）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class UITheme
{
    static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

    // 面（縁の色）
    public static readonly Color Background  = Hex(0x0B1020);   // 画面の地（夜空）
    public static readonly Color Panel       = Hex(0x4A5C96);   // 枠つきの板
    public static readonly Color PanelRaised = Hex(0x6C82C8);   // 押せる札・ボタン
    public static readonly Color PanelSunken = Hex(0x34406B);   // くぼんだ所（数字の窓・ゲージの地）
    public static readonly Color Line        = Hex(0x3A4A7A);   // 区切りの線
    public static readonly Color Window      = Hex(0x2A3458);   // 暗い窓（軌道の表示など）

    // 塗り（板の中の色。ただの四角を塗る時はこちら）
    public static readonly Color Fill       = Hex(0x161C2D);
    public static readonly Color FillRaised = Hex(0x212840);
    public static readonly Color FillSunken = Hex(0x10131F);

    // 文字
    public static readonly Color Text      = Hex(0xEEF2FF);
    public static readonly Color SubText   = Hex(0x9AA6C8);
    public static readonly Color Dim       = Hex(0x6B769A);   // 使えない・空の所の文字
    public static readonly Color DarkText  = Hex(0x141A2E);   // 明るい色（金・こはく・緑）の上の文字
    public static readonly Color LightText = Hex(0xF6F8FF);   // 暗い色の上の文字

    // 通貨
    public static readonly Color Gold      = Hex(0xF2C14E);
    public static readonly Color Shard     = Hex(0x5FD4E8);
    public static readonly Color Cyan      = Hex(0x5FD4E8);
    public static readonly Color DeathCoin = Hex(0xB07CF0);

    // 意味
    public static readonly Color Accent   = Hex(0xFFC043);   // その画面の決定ボタン（こはく）
    public static readonly Color Good     = Hex(0x5FD27A);
    public static readonly Color Danger   = Hex(0xE5564B);
    public static readonly Color Disabled = Hex(0x4A5370);

    static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

    // 面の色か（縁の色として使い、中は暗く塗る色）
    public static bool IsSurface(Color c) =>
        c.a >= 0.999f && (Same(c, Panel) || Same(c, PanelRaised) || Same(c, PanelSunken) || Same(c, Window));

    // その色の面の「中の色」（文字が読めるか確かめる時に使う）
    public static Color SurfaceOf(Color c)
    {
        if (c.a < 0.999f) { Color m = Color.Lerp(Fill, c, c.a); m.a = 1f; return m; }
        if (Same(c, Panel)) return Fill;
        if (Same(c, PanelRaised)) return FillRaised;
        if (Same(c, PanelSunken) || Same(c, Window)) return FillSunken;
        return c;
    }

    static float Luminance(Color c)
    {
        Color l = c.linear;
        return 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b;
    }

    public static float Contrast(Color a, Color b)
    {
        float la = Luminance(a), lb = Luminance(b);
        return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
    }

    // surface の上で text が読めなければ、暗い文字か明るい文字のうち読める方を返す
    public static Color Readable(Color text, Color surface)
    {
        if (Contrast(text, surface) >= 3.2f) return text;
        Color best = Contrast(DarkText, surface) > Contrast(LightText, surface) ? DarkText : LightText;
        best.a = text.a;
        return best;
    }

    // 色 → 板の形。形を付けない色（透ける色・地・線）は false
    static bool ShapeFor(Color c, bool button, out Pix.Shape shape)
    {
        shape = Pix.Shape.Flat;
        if (c.a < 0.999f) return false;
        if (Same(c, Background) || Same(c, Line)) return false;
        if (button)
        {
            // ボタン：面の色・押せない色は「押せる札」、それ以外の色は塗りつぶした札
            shape = IsSurface(c) || Same(c, Disabled) ? Pix.Shape.Raised : Pix.Shape.Solid;
            return true;
        }
        if (Same(c, Window) || Same(c, PanelSunken)) { shape = Pix.Shape.Well; return true; }
        if (Same(c, Panel)) { shape = Pix.Shape.Frame; return true; }
        if (Same(c, PanelRaised)) { shape = Pix.Shape.Raised; return true; }
        // それ以外の色（細い線・目盛り・色の札）：縁の無い塗り（細くてもつぶれない）
        shape = Pix.Shape.Flat;
        return true;
    }

    // 色に合う板の絵（形を付けない色は null）
    public static Sprite SpriteFor(Color c, bool button = false) =>
        ShapeFor(c, button, out Pix.Shape shape) ? Pix.Get(shape) : null;

    static void ApplySprite(Image img, Color color, bool button = false)
    {
        if (!ShapeFor(color, button, out Pix.Shape shape))
        {
            img.sprite = null;
            img.type = Image.Type.Simple;
            return;
        }
        img.sprite = Pix.Get(shape);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
        if (shape != Pix.Shape.Flat) PixFit.Add(img);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 基本部品
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static RectTransform NewRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    // 四辺を親に合わせて広げる
    public static void Stretch(RectTransform rt,
        float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // 左上を基準に置く（画面の大きさが変わってもズレない）
    public static void PlaceTopLeft(RectTransform rt,
        float x, float y, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(width, height);
    }

    // 右上を基準に置く
    public static void PlaceTopRight(RectTransform rt,
        float x, float y, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-x, -y);
        rt.sizeDelta = new Vector2(width, height);
    }

    // 横いっぱいに広げて、上から y の位置に置く
    public static void PlaceTopStretch(RectTransform rt,
        float sideMargin, float y, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(sideMargin, 0f);
        rt.offsetMax = new Vector2(-sideMargin, 0f);
        rt.anchoredPosition = new Vector2(0f, -y);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    // 横いっぱいに広げて、下から y の位置に置く
    public static void PlaceBottomStretch(RectTransform rt,
        float sideMargin, float y, float height)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(sideMargin, 0f);
        rt.offsetMax = new Vector2(-sideMargin, 0f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    // 上下左右の余白を指定して、親いっぱいに広げる
    public static void Inset(RectTransform rt,
        float left, float top, float right, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // 板（色で形が決まる。上の「面」の説明を参照）
    public static Image NewPanel(Transform parent, Color color,
        string name = "Panel", bool raycast = false)
    {
        RectTransform rt = NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        ApplySprite(img, color);
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    // 既にある Image を板に作り変える
    public static Image MakePanel(GameObject target, Color color)
    {
        if (target == null) return null;
        Image img = target.GetComponent<Image>();
        if (img == null) img = target.AddComponent<Image>();
        ApplySprite(img, color);
        img.color = color;
        return img;
    }

    // ★ 2026-12-07 読める大きさ（docs/UI_USABILITY_STUDY.md §5）：小さい字ほど大きく上げる。
    //   1080 幅の画面で 22 は iPhone の約 8pt で、Apple の最小の目安 11pt（約 30）より小さかった。
    //   19〜33 の字を 34 へ寄せる（20 → 29.4、22 → 30、26 → 31.4、30 → 32.7）。大小の順は変わらない。34 以上はそのまま。
    //   19 より小さい字は、絵の上の小さな札（種類の印・枠Lv・MP・×n など。入れ物が字に合わせて小さい）なので、そのまま。
    //   ほかに大きくすると入らない物は NewTextExact を使う
    public const float ReadableFrom = 34f, ReadableKeep = 0.33f, BadgeBelow = 19f;
    public static float Readable(float size) => size >= ReadableFrom || size < BadgeBelow ? size : ReadableFrom - (ReadableFrom - size) * ReadableKeep;

    public static TextMeshProUGUI NewTextExact(Transform parent, string text,
        float size, Color color, TextAlignmentOptions align, string name = "Text")
    {
        TextMeshProUGUI t = NewText(parent, text, size, color, align, name);
        t.fontSize = size;
        return t;
    }

    public static TextMeshProUGUI NewText(Transform parent, string text,
        float size, Color color, TextAlignmentOptions align, string name = "Text")
    {
        size = Readable(size);
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null)
        {
            tmp.font = GameFonts.Japanese;
            // ★ 2026-10-27：マテリアルも渡す（無いまま縁取り outlineWidth を付けると NullReference になる）
            if (GameFonts.Japanese.material != null) tmp.fontSharedMaterial = GameFonts.Japanese.material;
        }
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    // 既にあるテキストの見た目だけ整える（中身は書き換えない）
    public static void StyleText(TextMeshProUGUI tmp,
        float size, Color color, TextAlignmentOptions align)
    {
        if (tmp == null) return;
        if (GameFonts.Japanese != null) tmp.font = GameFonts.Japanese;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
    }

    // ボタンの見た目をそろえる
    // labelText に文字を入れると、ボタンの中のテキストも差し替える
    //   面の色（Panel・PanelRaised など）＝ふつうの札（縁がその色・中は暗い）
    //   それ以外の色（Accent・Danger・Gold など）＝その色で塗りつぶした札（文字は読める色に直す）
    public static void StyleButton(Button button, Color bgColor, Color textColor,
        float fontSize = 28f, string labelText = null)
    {
        if (button == null) return;

        Image img = button.GetComponent<Image>();
        if (img == null) img = button.gameObject.AddComponent<Image>();
        ApplySprite(img, bgColor, button: true);
        img.color = Color.white;
        button.targetGraphic = img;

        bool plate = img.sprite != null && img.sprite == Pix.Get(Pix.Shape.Raised);
        bool off = Same(bgColor, Disabled);
        textColor = off ? Dim : Readable(textColor, plate ? FillRaised : SurfaceOf(bgColor));

        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor      = bgColor;
        colors.highlightedColor = Lighten(bgColor, 0.10f);
        colors.pressedColor     = Lighten(bgColor, -0.18f);
        colors.selectedColor    = bgColor;
        colors.disabledColor    = plate ? new Color(Disabled.r, Disabled.g, Disabled.b, 0.9f) : Disabled;
        colors.colorMultiplier  = 1f;
        colors.fadeDuration     = 0.06f;
        button.colors = colors;
        ButtonPress press = ButtonPress.Add(button.gameObject);

        TextMeshProUGUI label =
            button.GetComponentInChildren<TextMeshProUGUI>(true);
        // 縁だけの板のボタンは、押せない時に字を薄くする
        if (press != null) press.dimWhenOff = plate && !off ? label : null;
        if (label != null)
        {
            StyleText(label, fontSize, textColor, TextAlignmentOptions.Center);
            label.gameObject.SetActive(true);
            if (labelText != null) label.text = labelText;
            label.fontStyle |= FontStyles.Bold;
            // 縁取りは付けない（付ける予約が残っていたら消す）
            TextOutline pending = label.GetComponent<TextOutline>();
            if (pending != null) Object.Destroy(pending);
            RectTransform lr = label.rectTransform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(6f, 0f);
            lr.offsetMax = new Vector2(-6f, 0f);
        }
    }

    public static float Brightness(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

    public static Color Lighten(Color c, float amount)
    {
        return new Color(
            Mathf.Clamp01(c.r + amount),
            Mathf.Clamp01(c.g + amount),
            Mathf.Clamp01(c.b + amount),
            c.a);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 小さな札（「NEW」「ボス」「所持」など）：色で塗りつぶし、文字は読める色に直す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static Image NewPill(Transform parent, string label, Color bgColor,
        Color textColor, float fontSize = 20f)
    {
        RectTransform rt = NewRect("Pill", parent);
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.raycastTarget = false;
        if (bgColor.a < 0.999f) Pix.Apply(bg, Pix.Shape.Flat, bgColor);
        else if (IsSurface(bgColor)) { Pix.Apply(bg, Pix.Shape.Frame, bgColor, true); PixFit.Add(bg); }
        else { Pix.Apply(bg, Pix.Shape.Solid, bgColor, true); PixFit.Add(bg); }
        TextMeshProUGUI tmp = NewText(bg.rectTransform, label, fontSize,
            Readable(textColor, SurfaceOf(bgColor)), TextAlignmentOptions.Center);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.fontStyle |= FontStyles.Bold;
        Stretch(tmp.rectTransform, 8f, 0f, 8f, 0f);
        return bg;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 所持数の表示（通貨の窓）：絵と数字だけ。名前の文字は出さない（絵で分かる）
    //   label は「どの通貨か」を決めるのに使う（ゴールド／かけら／亡者のメダル）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public class Chip
    {
        public Image root;
        public TextMeshProUGUI label;
        public TextMeshProUGUI value;
    }

    public static Chip NewChip(Transform parent, string label, Color dotColor,
        string name = "Chip")
    {
        Chip chip = new Chip();
        chip.root = NewPanel(parent, PanelSunken, name);

        Sprite currency = UIArt.CurrencyIcon(label);
        RectTransform dotRect = NewRect("Dot", chip.root.rectTransform);
        Image dot = dotRect.gameObject.AddComponent<Image>();
        dot.raycastTarget = false;
        dot.sprite = currency != null ? currency : Pix.Disc;
        dot.color = currency != null ? Color.white : dotColor;
        dot.preserveAspect = true;
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0f, 0.5f);
        dotRect.pivot = new Vector2(0f, 0.5f);
        dotRect.anchoredPosition = new Vector2(14f, 0f);
        dotRect.sizeDelta = currency != null ? new Vector2(48f, 48f) : new Vector2(28f, 28f);

        // 名前の文字は出さない（古いコードが触るので、物だけ残す）
        chip.label = NewText(chip.root.rectTransform, "", 18f, SubText,
            TextAlignmentOptions.BottomLeft, "Label");
        chip.label.gameObject.SetActive(false);

        chip.value = NewText(chip.root.rectTransform, "0", 34f, Text,
            TextAlignmentOptions.MidlineRight, "Value");
        chip.value.textWrappingMode = TextWrappingModes.NoWrap;
        chip.value.fontStyle |= FontStyles.Bold;
        RectTransform valueRect = chip.value.rectTransform;
        valueRect.anchorMin = Vector2.zero;
        valueRect.anchorMax = Vector2.one;
        valueRect.offsetMin = new Vector2(66f, 0f);
        valueRect.offsetMax = new Vector2(-16f, 0f);

        return chip;
    }

    // 数字を見やすくする（1100 → 1.1k）
    public static string FormatNumber(int num)
    {
        if (num >= 1000000) return $"{num / 1000000f:F1}M";
        if (num >= 1000)    return $"{num / 1000f:F1}k";
        return num.ToString();
    }
}
