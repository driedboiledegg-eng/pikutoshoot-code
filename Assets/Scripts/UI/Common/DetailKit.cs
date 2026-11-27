using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 詳細画面の共通部品（2026-10-27）
//   武器の詳細・スキルの詳細（強化）・図鑑で使う。文字を減らし、数字とアイコンで見せる。
//   ・数値のタイル（アイコン＋小さな名前＋大きな数字＋「→ 次」）
//   ・Lv の点（●●○○○）・短い札・★や鍵のアイコンのボタン・「？」の丸いボタン
//   素材：UI/Kit/tile_*・tag_pill・pip_on/off・btn_round、UI/Types/*（無ければ角丸の板で代わりに描く）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class DetailKit
{
    public enum TileStyle { Cream, Parchment, Highlight }

    // ★ 2026-11-27 紙は紺の板に（クリーム色の紙をやめた）。文字は明るく
    public static readonly Color Ink = UITheme.Text;
    public static readonly Color Sub = UITheme.SubText;
    public static readonly Color Up = UITheme.Good;
    public static readonly Color Red = UITheme.Danger;
    const string UpHex = "#5FD27A";

    // ━━━ 下地 ━━━
    public static Image Tile(Transform parent, TileStyle style, string name = "Tile")
    {
        string path = style == TileStyle.Parchment ? "Kit/tile_parchment"
            : style == TileStyle.Highlight ? "Kit/tile_highlight" : "Kit/tile_cream";
        Sprite sp = UIArt.Get(path);
        Image img = UITheme.NewPanel(parent, Color.white, name);
        if (sp != null)
        {
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.3f;   // 縁の飾りを、ドットが見える大きさに
        }
        else
        {
            // コードの板：紙＝枠つきの板、くぼみ＝沈んだ板、目立たせる所＝浮いた板
            if (style == TileStyle.Highlight) Pix.Apply(img, Pix.Shape.Raised, UITheme.PanelRaised);
            else if (style == TileStyle.Parchment) Pix.Apply(img, Pix.Shape.Well, UITheme.PanelSunken);
            else Pix.Apply(img, Pix.Shape.Frame, UITheme.Panel);
        }
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool heavy = false, string name = "Text")
    {
        TextMeshProUGUI t = UITheme.NewText(parent, text, size, color, align, name);
        if (heavy) GameFonts.UseHeavy(t);
        t.richText = true;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    public static Image Icon(Transform parent, string path, string name = "Icon")
    {
        Sprite sp = UIArt.Get(path);
        if (sp == null) return null;
        Image i = UIArt.Icon(parent, sp, name);
        i.preserveAspect = true;
        i.raycastTarget = false;
        return i;
    }

    // 「37 → 43」の文字（上がる時は緑。変わらない・最大の時は今の数だけ）
    //   upHex：上がる時の色（暗い下地の上では明るい緑を渡す）
    public static string ValueText(string now, string next, bool up, float nextScale = 0.55f, string upHex = null)
    {
        if (string.IsNullOrEmpty(next) || next == now) return now;
        string col = up ? (upHex ?? UpHex) : "#9AA6C8";
        return $"{now}<size={nextScale * 100f:0}%><color={col}>  → {next}</color></size>";
    }

    // ━━━ 数値のタイル ━━━
    //   左上にアイコンと小さな名前、下に大きな数字（と「→ 次」）。大きさは親のレイアウトに任せる
    public static RectTransform StatTile(Transform parent, string iconPath, string label, string value,
        TileStyle style = TileStyle.Cream, float valueSize = 46f, Color? valueColor = null, string note = null)
    {
        Image tile = Tile(parent, style, "Stat_" + label);
        RectTransform r = tile.rectTransform;

        float textLeft = 22f;
        Image ic = iconPath != null ? Icon(r, iconPath) : null;
        if (ic != null)
        {
            RectTransform ir = ic.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 1f);
            ir.pivot = new Vector2(0f, 1f);
            ir.anchoredPosition = new Vector2(14f, -12f);
            ir.sizeDelta = new Vector2(52f, 52f);
            textLeft = 74f;
        }
        TextMeshProUGUI l = Text(r, label, 24f, Sub, TextAlignmentOptions.MidlineLeft, false, "Label");
        RectTransform lr = l.rectTransform;
        lr.anchorMin = new Vector2(0f, 1f); lr.anchorMax = new Vector2(1f, 1f);
        lr.pivot = new Vector2(0f, 1f);
        lr.offsetMin = new Vector2(textLeft, -64f); lr.offsetMax = new Vector2(-12f, -12f);

        // ★ 2026-10-28：数字はタイルの真ん中寄せ（以前は左下に寄りすぎて、縁にかかっていた）
        TextMeshProUGUI v = Text(r, value, valueSize, valueColor ?? Ink, TextAlignmentOptions.Center, true, "Value");
        v.enableAutoSizing = true;
        v.fontSizeMin = valueSize * 0.5f;
        v.fontSizeMax = valueSize;
        RectTransform vr = v.rectTransform;
        vr.anchorMin = new Vector2(0f, 0f); vr.anchorMax = new Vector2(1f, 1f);
        vr.pivot = new Vector2(0.5f, 0.5f);
        vr.offsetMin = new Vector2(24f, 14f); vr.offsetMax = new Vector2(-24f, -58f);

        if (!string.IsNullOrEmpty(note))
        {
            TextMeshProUGUI n = Text(r, note, 22f, Sub, TextAlignmentOptions.TopRight, false, "Note");
            RectTransform nr = n.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(1f, 1f);
            nr.pivot = new Vector2(1f, 1f);
            nr.anchoredPosition = new Vector2(-14f, -16f);
            nr.sizeDelta = new Vector2(160f, 30f);
        }
        return r;
    }

    // タイルを横に n 個並べる入れ物（高さ固定）
    public static RectTransform TileGrid(Transform parent, int columns, float cellHeight, float width = 1000f, float gap = 14f)
    {
        RectTransform g = UITheme.NewRect("TileGrid", parent);
        GridLayoutGroup grid = g.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2((width - gap * (columns - 1)) / columns, cellHeight);
        grid.spacing = new Vector2(gap, gap);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        g.gameObject.AddComponent<FitGridWidth>().Setup(columns, gap);
        // ★ 2026-10-28：並びの最小の幅を0に（以前は 1000 の幅を最小として伝え、カードからはみ出していた）
        LayoutElement le = g.gameObject.AddComponent<LayoutElement>();
        le.minWidth = 0f; le.preferredWidth = 0f; le.flexibleWidth = 1f;
        return g;
    }

    // 幅が決まってから、マスの幅を親の幅に合わせ直す
    public class FitGridWidth : MonoBehaviour
    {
        int columns; float gap; float lastWidth = -1f;
        public void Setup(int c, float g) { columns = c; gap = g; }
        void LateUpdate()
        {
            RectTransform r = (RectTransform)transform;
            float w = r.rect.width;
            if (w <= 1f || Mathf.Abs(w - lastWidth) < 0.5f) return;
            lastWidth = w;
            GridLayoutGroup grid = GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2((w - gap * (columns - 1)) / columns, grid.cellSize.y);
        }
    }

    // ━━━ Lv の点（●●○○○）━━━
    public static RectTransform Pips(Transform parent, int on, int total, float size = 26f)
    {
        RectTransform row = UITheme.NewRect("Pips", parent);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = size * 0.3f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        Sprite onSp = UIArt.Get("Kit/pip_on"), offSp = UIArt.Get("Kit/pip_off");
        for (int i = 0; i < total; i++)
        {
            bool lit = i < on;
            Image p = UITheme.NewPanel(row, Color.white, "Pip");
            Sprite sp = lit ? onSp : offSp;
            if (sp != null) { p.sprite = sp; p.type = Image.Type.Simple; p.preserveAspect = true; }
            else Pix.Apply(p, Pix.Shape.Solid, lit ? UITheme.Gold : UITheme.Line, true);
            p.raycastTarget = false;
            p.rectTransform.sizeDelta = new Vector2(size, size);
        }
        row.sizeDelta = new Vector2(total * size * 1.3f, size);
        return row;
    }

    // ━━━ 短い札（レア度・MP・効果など）。幅は文字に合わせる ━━━
    public static RectTransform Pill(Transform parent, string text, Color bg, Color fg, float height = 44f, float fontSize = 24f)
    {
        Image img = UITheme.NewPanel(parent, bg, "Pill_" + text);
        Sprite sp = UIArt.Get("Kit/tag_pill");
        if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.4f; }
        else { Pix.Apply(img, Pix.Shape.Solid, bg, true); fg = UITheme.Readable(fg, bg); }
        img.raycastTarget = false;
        TextMeshProUGUI t = Text(img.rectTransform, text, fontSize, fg, TextAlignmentOptions.Center, true);
        UITheme.Stretch(t.rectTransform, 10f, 0f, 10f, 0f);
        float w = t.GetPreferredValues(text).x + 44f;
        img.rectTransform.sizeDelta = new Vector2(Mathf.Max(w, height * 1.4f), height);
        LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = img.rectTransform.sizeDelta.x;
        le.preferredHeight = le.minHeight = height;
        return img.rectTransform;
    }

    // ★ 2026-11-01 幅いっぱいの札。長い文は「…」で切らずに折り返し、その分だけ高くする
    //   flow は幅と高さを子に任せる縦の並び（VerticalLayoutGroup）。width は札の幅（分からなければ目安）
    public static RectTransform WideTag(Transform flow, string text, Color bg, Color fg, float width,
        float fontSize = 26f, float minHeight = 64f)
    {
        Image img = UITheme.NewPanel(flow, bg, "Tag");
        Sprite sp = UIArt.Get("Kit/tag_pill");
        if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.4f; }
        else { Pix.Apply(img, Pix.Shape.Solid, bg); fg = UITheme.Readable(fg, bg); }
        img.raycastTarget = false;
        TextMeshProUGUI t = Text(img.rectTransform, text, fontSize, fg, TextAlignmentOptions.MidlineLeft, true);
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        UITheme.Stretch(t.rectTransform, 24f, 8f, 16f, 8f);
        float h = Mathf.Max(minHeight, t.GetPreferredValues(text, width - 40f, 0f).y + 20f);
        LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = le.minHeight = h;
        le.flexibleWidth = 1f;
        return img.rectTransform;
    }

    // 札を横に並べる行（入りきらなければ縮めず折り返さない。数は少ない前提）
    public static RectTransform Row(Transform parent, float height, float spacing = 10f, TextAnchor align = TextAnchor.MiddleLeft)
    {
        RectTransform row = UITheme.NewRect("Row", parent);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = align;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = le.minHeight = height;
        return row;
    }

    // ━━━ ボタン ━━━
    // アイコンだけの四角いボタン（★お気に入り・鍵）。on の時は明るく、off の時は灰色
    public static Button IconButton(Transform parent, string spritePath, bool on, Action onClick, float size = 76f)
    {
        Image bg = UITheme.NewPanel(parent, Color.white, "IconButton", true);
        Pix.Apply(bg, Pix.Shape.Raised, on ? UITheme.Gold : UITheme.PanelRaised);
        Button b = bg.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        if (onClick != null) b.onClick.AddListener(() => onClick());
        Image ic = Icon(bg.rectTransform, spritePath);
        if (ic != null)
        {
            UITheme.Stretch(ic.rectTransform, size * 0.16f, size * 0.16f, size * 0.16f, size * 0.16f);
            ic.color = on ? Color.white : new Color(0.75f, 0.8f, 0.95f, 0.7f);
        }
        bg.rectTransform.sizeDelta = new Vector2(size, size);
        return b;
    }

    // 「？」の丸いボタン。押すと吹き出し（text）が開いたり閉じたりする
    public static Button HelpButton(Transform parent, Func<string> text, float size = 56f)
    {
        Image bg = UITheme.NewPanel(parent, Color.white, "Help", true);
        Sprite sp = UIArt.Get("Kit/btn_round");
        if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Simple; bg.preserveAspect = true; }
        else Pix.Apply(bg, Pix.Shape.Raised, UITheme.PanelRaised, true);
        Button b = bg.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        TextMeshProUGUI q = Text(bg.rectTransform, "？", size * 0.48f, UITheme.Text, TextAlignmentOptions.Center, true);
        UITheme.Stretch(q.rectTransform);
        bg.rectTransform.sizeDelta = new Vector2(size, size);

        RectTransform bubble = null;
        b.onClick.AddListener(() =>
        {
            if (bubble != null) { UnityEngine.Object.Destroy(bubble.gameObject); bubble = null; return; }
            Canvas c = bg.GetComponentInParent<Canvas>();
            if (c == null) return;
            Image box = UITheme.NewPanel(c.rootCanvas.transform, Color.white, "HelpBubble", true);
            Pix.Apply(box, Pix.Shape.Frame, UITheme.Window);
            bubble = box.rectTransform;
            bubble.pivot = new Vector2(0.5f, 0f);
            bubble.sizeDelta = new Vector2(760f, 10f);
            TextMeshProUGUI t = Text(bubble, text != null ? text() : "", 26f, UITheme.Text, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            UITheme.Stretch(t.rectTransform, 24f, 18f, 24f, 18f);
            float h = t.GetPreferredValues(t.text, 712f, 0f).y + 40f;
            bubble.sizeDelta = new Vector2(760f, h);
            bubble.position = bg.rectTransform.position;
            bubble.anchoredPosition += new Vector2(0f, size * 0.7f);
            // 画面の外にはみ出さない
            RectTransform cr = (RectTransform)c.rootCanvas.transform;
            Vector2 p = bubble.anchoredPosition;
            float halfW = cr.rect.width * 0.5f;
            p.x = Mathf.Clamp(p.x, -halfW + 400f, halfW - 400f);
            bubble.anchoredPosition = p;
            Button close = box.gameObject.AddComponent<Button>();
            close.onClick.AddListener(() => { UnityEngine.Object.Destroy(box.gameObject); bubble = null; });
        });
        return b;
    }

    // 合成の材料の枠（集まった数だけ埋まる）
    public static RectTransform MaterialSlots(Transform parent, int have, int need, float size = 64f)
    {
        RectTransform row = UITheme.NewRect("Slots", parent);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 8f;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        Sprite filled = UIArt.Get("Workbench/slot_filled"), empty = UIArt.Get("Workbench/slot_empty");
        for (int i = 0; i < need; i++)
        {
            bool ok = i < have;
            Image s = UITheme.NewPanel(row, Color.white, "Slot");
            Sprite sp = ok ? filled : empty;
            if (sp != null) { s.sprite = sp; s.type = Image.Type.Simple; s.preserveAspect = true; }
            else Pix.Apply(s, ok ? Pix.Shape.Solid : Pix.Shape.Slot, ok ? UITheme.Gold : UITheme.PanelSunken);
            s.raycastTarget = false;
            s.rectTransform.sizeDelta = new Vector2(size, size);
        }
        row.sizeDelta = new Vector2(need * (size + 8f), size);
        return row;
    }

    // 左上に固定で置く（親の左上から x, y）
    public static void PlaceTL(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    // 見出し（金の字 ＋ 右へ伸びる細い線）。3 つの紙で同じ形（2026-11-27）
    public static RectTransform Section(Transform parent, string title)
    {
        RectTransform row = HomeKit.Rect(parent, "Section_" + title);
        LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 52f;

        TextMeshProUGUI t = Text(row, title, 30f, UITheme.Gold, TextAlignmentOptions.BottomLeft, false, "Label");
        t.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(t.rectTransform, 4f, 4f, 0f, 0f);
        float w = t.GetPreferredValues(title).x;

        Image line = new GameObject("Line", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        line.transform.SetParent(row, false);
        line.color = UITheme.Line;
        line.raycastTarget = false;
        line.rectTransform.anchorMin = new Vector2(0f, 0f);
        line.rectTransform.anchorMax = new Vector2(1f, 0f);
        line.rectTransform.pivot = new Vector2(0.5f, 0f);
        line.rectTransform.offsetMin = new Vector2(w + 20f, 18f);
        line.rectTransform.offsetMax = new Vector2(0f, 20f);
        return row;
    }

    // 高さを決めてレイアウトに入れる
    public static LayoutElement Height(Component c, float h)
    {
        LayoutElement le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = h;
        return le;
    }
}
