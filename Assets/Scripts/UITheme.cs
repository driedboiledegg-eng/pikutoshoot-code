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
    // ─── 背景・面 ───
    public static readonly Color Background  = new Color(0.07f, 0.06f, 0.10f);
    public static readonly Color Panel       = new Color(0.14f, 0.12f, 0.19f);
    public static readonly Color PanelRaised = new Color(0.20f, 0.18f, 0.28f);
    public static readonly Color PanelSunken = new Color(0.10f, 0.09f, 0.14f);
    public static readonly Color Line        = new Color(0.33f, 0.30f, 0.44f);

    // ─── 文字 ───
    public static readonly Color Text     = new Color(0.94f, 0.93f, 0.97f);
    public static readonly Color SubText   = new Color(0.63f, 0.60f, 0.72f);
    public static readonly Color DarkText  = new Color(0.14f, 0.11f, 0.06f);

    // ─── 通貨 ───
    public static readonly Color Gold      = new Color(1f, 0.78f, 0.25f);
    public static readonly Color Shard     = new Color(0.40f, 0.82f, 0.95f);
    public static readonly Color DeathCoin = new Color(0.85f, 0.45f, 0.95f);

    // ─── 状態 ───
    public static readonly Color Accent   = new Color(0.95f, 0.45f, 0.30f);
    public static readonly Color Good     = new Color(0.30f, 0.75f, 0.42f);
    public static readonly Color Danger   = new Color(0.88f, 0.33f, 0.33f);
    public static readonly Color Disabled = new Color(0.28f, 0.27f, 0.33f);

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
        img.sprite = GeneratedSprites.RoundedRect;
        img.type = Image.Type.Sliced;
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
        img.sprite = GeneratedSprites.RoundedRect;
        img.type = Image.Type.Sliced;
        img.color = color;
        return img;
    }

    public static TextMeshProUGUI NewText(Transform parent, string text,
        float size, Color color, TextAlignmentOptions align, string name = "Text")
    {
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null) tmp.font = GameFonts.Japanese;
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
        img.sprite = GeneratedSprites.RoundedRect;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        button.targetGraphic = img;

        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor      = bgColor;
        colors.highlightedColor = Lighten(bgColor, 0.12f);
        colors.pressedColor     = Lighten(bgColor, -0.15f);
        colors.selectedColor    = bgColor;
        colors.disabledColor    = Disabled;
        colors.fadeDuration     = 0.08f;
        button.colors = colors;

        TextMeshProUGUI label =
            button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            StyleText(label, fontSize, textColor, TextAlignmentOptions.Center);
            label.gameObject.SetActive(true);
            if (labelText != null) label.text = labelText;
            RectTransform lr = label.rectTransform;
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(6f, 0f);
            lr.offsetMax = new Vector2(-6f, 0f);
        }
    }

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
        RectTransform dotRect = dot.rectTransform;
        dotRect.anchorMin = dotRect.anchorMax = new Vector2(0f, 0.5f);
        dotRect.pivot = new Vector2(0f, 0.5f);
        dotRect.anchoredPosition = new Vector2(12f, 0f);
        dotRect.sizeDelta = new Vector2(34f, 34f);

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
