using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 画面ごとにバラバラだった色と部品を1か所にまとめる
//
// これまではホーム画面が水色＋黄色、ショップが黄緑というように
// 仮の色のままで、どこが押せてどこが情報なのか分からなかった。
// ここで決めた色と部品だけを使うことで、全画面の見た目をそろえる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class UITheme
{
    // ★ 2026-10-22：中世ファンタジーの「木の机に古い紙」の見た目にした（以前は暗い紫）。
    //   面は古い紙（PaperSprites.Parchment）、ボタンは紙の札（PaperSprites.Tag）、背景は木の机（PaperSprites.Wood）。
    //   文字は墨色。決める・進むボタンは封蝋の赤
    // ─── 背景・面 ───
    public static readonly Color Background  = new Color(0.45f, 0.30f, 0.19f);   // 木の机（木目の絵に掛ける色）
    public static readonly Color Panel       = new Color(0.95f, 0.86f, 0.66f);   // 古い紙
    public static readonly Color PanelRaised = new Color(0.86f, 0.74f, 0.53f);   // 紙の札（ボタン・カード）
    public static readonly Color PanelSunken = new Color(0.80f, 0.68f, 0.48f);   // 少し焼けた紙（くぼみ・入れ物）
    public static readonly Color Line        = new Color(0.50f, 0.36f, 0.22f);
    public static readonly Color Window      = new Color(0.20f, 0.14f, 0.10f);   // 暗い窓（武器が回る様子の枠など、光る物を見せる所）

    // ─── 文字 ───
    public static readonly Color Text     = new Color(0.20f, 0.13f, 0.07f);      // 墨
    public static readonly Color SubText   = new Color(0.45f, 0.33f, 0.21f);     // うすい墨
    public static readonly Color DarkText  = new Color(0.18f, 0.11f, 0.05f);
    public static readonly Color LightText = new Color(0.99f, 0.95f, 0.86f);     // 赤い札・木の上の文字

    // ─── 通貨 ───
    public static readonly Color Gold      = new Color(0.86f, 0.62f, 0.18f);
    public static readonly Color Shard     = new Color(0.18f, 0.56f, 0.66f);
    public static readonly Color DeathCoin = new Color(0.55f, 0.27f, 0.66f);

    // ─── 状態 ───
    public static readonly Color Accent   = new Color(0.70f, 0.20f, 0.15f);      // 封蝋の赤
    public static readonly Color Good     = new Color(0.27f, 0.52f, 0.26f);
    public static readonly Color Danger   = new Color(0.72f, 0.20f, 0.14f);
    public static readonly Color Disabled = new Color(0.62f, 0.56f, 0.47f);

    // ★ 色から、使う絵を決める（紙の色 → 古い紙、それ以外 → 紙の札、机 → 木目）
    public static Sprite SpriteFor(Color c, bool button = false)
    {
        if (Same(c, Background)) return PaperSprites.Wood;
        // ★ 生成AIの共通の部品（2026-10-23、UI/Kit）
        if (Same(c, Window) && UIArt.Get("Kit/frame_wood") != null) return UIArt.Get("Kit/frame_wood");
        if (button && Same(c, PanelRaised) && UIArt.Get("Kit/btn_normal") != null) return UIArt.Get("Kit/btn_normal");
        if (button && Same(c, Accent) && UIArt.Get("Kit/btn_primary") != null) return UIArt.Get("Kit/btn_primary");
        if (!button && (Same(c, Panel) || Same(c, PanelSunken))) return PaperSprites.Parchment;
        return PaperSprites.Tag;
    }

    static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

    static void ApplySprite(Image img, Color color, bool button = false)
    {
        img.sprite = SpriteFor(color, button);
        img.type = img.sprite == PaperSprites.Wood ? Image.Type.Tiled : Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = img.sprite == PaperSprites.Parchment ? 1.3f : 1f;
        // 生成AIの部品は小さい絵なので、ドットが見える大きさに（縁が太くなりすぎないよう）
        if (img.sprite != null && img.sprite.name.StartsWith("btn_")) img.pixelsPerUnitMultiplier = 0.22f;
        if (img.sprite != null && img.sprite.name == "frame_wood") img.pixelsPerUnitMultiplier = 0.3f;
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

    // 角丸の面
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

    // 既にあるImageを角丸の面に作り変える
    public static Image MakePanel(GameObject target, Color color)
    {
        if (target == null) return null;
        Image img = target.GetComponent<Image>();
        if (img == null) img = target.AddComponent<Image>();
        ApplySprite(img, color);
        img.color = color;
        return img;
    }

    public static TextMeshProUGUI NewText(Transform parent, string text,
        float size, Color color, TextAlignmentOptions align, string name = "Text")
    {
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
    public static void StyleButton(Button button, Color bgColor, Color textColor,
        float fontSize = 28f, string labelText = null)
    {
        if (button == null) return;

        Image img = button.GetComponent<Image>();
        if (img == null) img = button.gameObject.AddComponent<Image>();
        ApplySprite(img, bgColor, button: true);
        img.color = Color.white;
        // ★ 共通の部品のボタン（2026-10-23）：色は絵のまま。押した・押せない時は絵を差し替える
        bool kit = img.sprite != null && img.sprite.name.StartsWith("btn_");
        // ★ 暗い色の札（赤など）に墨色の文字は読めないので、明るい文字にする
        if (Brightness(bgColor) < 0.45f && Brightness(textColor) < 0.45f) textColor = LightText;
        button.targetGraphic = img;

        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        Color tint = kit ? Color.white : bgColor;
        colors.normalColor      = tint;
        colors.highlightedColor = kit ? new Color(1f, 0.97f, 0.92f) : Lighten(bgColor, 0.12f);
        colors.pressedColor     = kit ? new Color(0.8f, 0.76f, 0.7f) : Lighten(bgColor, -0.15f);
        colors.selectedColor    = tint;
        colors.disabledColor    = kit ? new Color(0.75f, 0.72f, 0.68f) : Disabled;
        colors.fadeDuration     = 0.08f;
        button.colors = colors;
        if (kit && img.sprite.name == "btn_normal")
        {
            // ふつうのボタン：押すと沈んだ絵、押せない時は灰色の絵
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState st = button.spriteState;
            st.pressedSprite = UIArt.Get("Kit/btn_pressed");
            st.disabledSprite = UIArt.Get("Kit/btn_disabled");
            button.spriteState = st;
        }

        TextMeshProUGUI label =
            button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            StyleText(label, fontSize, textColor, TextAlignmentOptions.Center);
            label.gameObject.SetActive(true);
            if (labelText != null) label.text = labelText;
            // ★ 2026-10-23：読みやすく。太字にし、文字の色と反対の縁取りを付ける（絵の上でも読める）
            label.fontStyle |= FontStyles.Bold;
            bool lightText = Brightness(label.color) > 0.5f;
            TextOutline.Set(label, 0.2f, lightText ? new Color32(40, 18, 8, 255) : new Color32(255, 240, 210, 255));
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
    // 小さなラベル（属性バッジなど）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static Image NewPill(Transform parent, string label, Color bgColor,
        Color textColor, float fontSize = 20f)
    {
        Image bg = NewPanel(parent, bgColor, "Pill");
        TextMeshProUGUI tmp = NewText(bg.rectTransform, label, fontSize,
            textColor, TextAlignmentOptions.Center);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        Stretch(tmp.rectTransform, 8f, 0f, 8f, 0f);
        return bg;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 所持数の表示（通貨チップ）
    //
    // 以前は色付きの数字が3つ並んでいるだけで、どれが何なのか
    // 分からなかったので、丸い印と名前をセットで出す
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

        Image dot = NewPanel(chip.root.rectTransform, dotColor, "Dot");
        dot.sprite = GeneratedSprites.Circle;
        dot.type = Image.Type.Simple;
        // ★ 通貨の印（金貨・結晶・髑髏のコイン。2026-10-22）
        Sprite currency = UIArt.CurrencyIcon(label);
        if (currency != null) { dot.sprite = currency; dot.color = Color.white; dot.preserveAspect = true; }
        RectTransform dotRect = dot.rectTransform;
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0f, 0.5f);
        dotRect.pivot = new Vector2(0f, 0.5f);
        dotRect.anchoredPosition = new Vector2(currency != null ? 8f : 12f, 0f);
        dotRect.sizeDelta = currency != null ? new Vector2(46f, 46f) : new Vector2(34f, 34f);

        chip.label = NewText(chip.root.rectTransform, label, 18f, SubText,
            TextAlignmentOptions.BottomLeft, "Label");
        chip.label.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform labelRect = chip.label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0.52f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(56f, 0f);
        labelRect.offsetMax = new Vector2(-10f, -4f);

        chip.value = NewText(chip.root.rectTransform, "0", 28f, Text,
            TextAlignmentOptions.TopLeft, "Value");
        chip.value.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform valueRect = chip.value.rectTransform;
        valueRect.anchorMin = new Vector2(0f, 0f);
        valueRect.anchorMax = new Vector2(1f, 0.56f);
        valueRect.offsetMin = new Vector2(56f, 2f);
        valueRect.offsetMax = new Vector2(-10f, 0f);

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
