using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 自動分解の設定（2026-11-15）。設定の画面と、強化の分解の 2 か所から開く
//   決める物：持ち帰った時に自動で分解するか／種類ごとのレア度／限界突破の材料を残すか／残す刻印（武器）・残す紋（スキル）
//   条件そのものは AutoDecompose。一括分解（分解の「条件でまとめて選ぶ」）も同じ条件を使う
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AutoDecomposePanel : MonoBehaviour
{
    static AutoDecomposePanel current;
    RectTransform list;
    System.Action onClosed;

    public static void Open(Transform from, System.Action onClosed = null)
    {
        Canvas c = from != null ? from.GetComponentInParent<Canvas>() : null;
        RectTransform root = c != null ? (RectTransform)c.rootCanvas.transform : null;
        if (root == null) return;
        if (current != null) Destroy(current.gameObject);

        RectTransform rt = UITheme.NewRect("AutoDecomposePanel", root);
        UITheme.Stretch(rt);
        current = rt.gameObject.AddComponent<AutoDecomposePanel>();
        current.onClosed = onClosed;
        current.Build(rt);
        rt.SetAsLastSibling();
    }

    void Close()
    {
        System.Action cb = onClosed;
        Destroy(gameObject);
        cb?.Invoke();
    }

    void OnDestroy() { if (current == this) current = null; }

    void Build(RectTransform root)
    {
        Image dim = root.gameObject.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.03f, 0.07f, 0.8f);
        dim.gameObject.AddComponent<PaperSkinned>();
        Button dimBtn = root.gameObject.AddComponent<Button>();
        dimBtn.targetGraphic = dim;
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(Close);

        Image card = DetailKit.Tile(root, DetailKit.TileStyle.Cream, "Card");
        card.raycastTarget = true;
        UITheme.Stretch(card.rectTransform, 30f, 140f, 30f, 140f);
        RectTransform c = card.rectTransform;
        Button eat = card.gameObject.AddComponent<Button>();
        eat.transition = Selectable.Transition.None;

        TextMeshProUGUI title = DetailKit.Text(c, "自動分解の設定", 44f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Title");
        UITheme.PlaceTopLeft(title.rectTransform, 32f, 22f, 800f, 64f);
        TextMeshProUGUI rule = DetailKit.Text(c,
            "下の条件に合う物を分解する。分解の画面の「条件でまとめて選ぶ」も同じ条件を使う。\n" +
            "装備中・お気に入り・ロック中の物、突破した物、その種類の最後の 1 つ、初めて見る刻印・紋が付いた物は、いつも残す。",
            22f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Rule");
        rule.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopLeft(rule.rectTransform, 32f, 92f, 880f, 100f);

        RectTransform view = UITheme.NewRect("Scroll", c);
        view.anchorMin = new Vector2(0f, 0f); view.anchorMax = new Vector2(1f, 1f);
        view.offsetMin = new Vector2(24f, 110f); view.offsetMax = new Vector2(-24f, -200f);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        list = UITheme.NewRect("Content", view);
        list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.anchoredPosition = Vector2.zero; list.sizeDelta = Vector2.zero;
        VerticalLayoutGroup v = list.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 12f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        ContentSizeFitter fit = list.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = list;
        sr.horizontal = false; sr.scrollSensitivity = 30f;

        Button close = Btn(c, "閉じる", UITheme.PanelRaised, UITheme.Text, 30f, Close);
        RectTransform cr = (RectTransform)close.transform;
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
        cr.pivot = new Vector2(0.5f, 0f);
        cr.anchoredPosition = new Vector2(0f, 20f);
        cr.sizeDelta = new Vector2(280f, 70f);

        Engravings.LearnOwned();
        SkillEngravings.LearnOwned();
        Refresh();
    }

    void Refresh()
    {
        for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);

        OnOffRow("持ち帰った時に自動で分解", "ステージで手に入れた今回の分だけ。前から持っている物には触らない",
            AutoDecompose.Enabled, on => AutoDecompose.Enabled = on);

        Header("分解するレア度", "種類ごとに、ここまでのレア度の物を分解する");
        RarityRow("武器", AutoDecompose.Kind.Weapon);
        RarityRow("スキル", AutoDecompose.Kind.Skill);
        RarityRow("アクセサリ", AutoDecompose.Kind.Accessory);

        OnOffRow("限界突破の材料は残す", "いちばん育った物を、今の上限まで突破するのに要る数だけ残す",
            AutoDecompose.KeepMaterials, on => AutoDecompose.KeepMaterials = on);

        Header($"残す刻印（武器）　<size=75%>選んでいる数 {AutoDecompose.KeepEngravingCount}</size>",
            "選んだ刻印が 1 つでも付いた武器は分解しない。選べるのは手に入れた事のある刻印（長押しで説明）");
        RectTransform g1 = Grid();
        foreach (UniqueEffectType t in AutoDecompose.AllEngravings)
        {
            UniqueEffectType type = t;
            bool known = Engravings.IsKnown(type);
            Chip(g1, known ? Engravings.Name(type) : "？？？", AutoDecompose.Keeps(type), known,
                () => $"{Engravings.KindName(Engravings.KindOfType(type))}：{Engravings.Desc(type)}",
                () => AutoDecompose.SetKeep(type, !AutoDecompose.Keeps(type)));
        }

        Header($"残す紋（スキル）　<size=75%>選んでいる数 {AutoDecompose.KeepSealCount}</size>",
            "選んだ紋が 1 つでも付いたスキルは分解しない。選べるのは手に入れた事のある紋（長押しで説明）");
        RectTransform g2 = Grid();
        foreach (SkillEngraveType t in SkillEngravings.All)
        {
            SkillEngraveType type = t;
            bool known = SkillEngravings.IsKnown(type);
            Chip(g2, known ? SkillEngravings.Name(type) : "？？？", AutoDecompose.Keeps(type), known,
                () => SkillEngravings.Desc(type),
                () => AutoDecompose.SetKeep(type, !AutoDecompose.Keeps(type)));
        }
    }

    // ━━━ 部品 ━━━
    void Header(string text, string sub)
    {
        RectTransform box = UITheme.NewRect("Header", list);
        DetailKit.Height(box, 84f);
        TextMeshProUGUI t = DetailKit.Text(box, text, 30f, DetailKit.Ink, TextAlignmentOptions.BottomLeft, true, "Title");
        UITheme.PlaceTopStretch(t.rectTransform, 8f, 4f, 44f);
        TextMeshProUGUI s = DetailKit.Text(box, sub, 20f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Sub");
        s.enableAutoSizing = true; s.fontSizeMin = 14f; s.fontSizeMax = UITheme.Readable(20f);
        UITheme.PlaceTopStretch(s.rectTransform, 8f, 50f, 30f);
    }

    RectTransform LabelRow(string label, string sub, float labelWidth)
    {
        RectTransform row = DetailKit.Row(list, sub != null ? 92f : 72f, 8f);
        RectTransform lb = UITheme.NewRect("Label", row);
        LayoutElement le = lb.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = labelWidth;
        le.preferredHeight = sub != null ? 92f : 72f;
        TextMeshProUGUI t = DetailKit.Text(lb, label, 28f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Text");
        t.enableAutoSizing = true; t.fontSizeMin = 18f; t.fontSizeMax = UITheme.Readable(28f);
        if (sub == null) UITheme.Stretch(t.rectTransform, 8f, 0f, 0f, 0f);
        else
        {
            UITheme.PlaceTopStretch(t.rectTransform, 8f, 4f, 44f);
            TextMeshProUGUI s = DetailKit.Text(lb, sub, 19f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Sub");
            s.textWrappingMode = TextWrappingModes.Normal;
            s.enableAutoSizing = true; s.fontSizeMin = 13f; s.fontSizeMax = UITheme.Readable(19f);
            UITheme.PlaceTopStretch(s.rectTransform, 8f, 48f, 44f);
        }
        return row;
    }

    void OnOffRow(string label, string sub, bool on, System.Action<bool> set)
    {
        RectTransform row = LabelRow(label, sub, 600f);
        Choice(row, "入", on, 130f, () => { set(true); Refresh(); });
        Choice(row, "切", !on, 130f, () => { set(false); Refresh(); });
    }

    void RarityRow(string label, AutoDecompose.Kind kind)
    {
        RectTransform row = LabelRow(label, null, 170f);
        int now = AutoDecompose.MaxRarity(kind);
        for (int i = 0; i < AutoDecompose.RarityNames.Length; i++)
        {
            int value = i - 1;   // 0 番目＝しない（Off）
            Choice(row, AutoDecompose.RarityNames[i], now == value, 132f, () => { AutoDecompose.SetMaxRarity(kind, value); Refresh(); });
        }
    }

    void Choice(RectTransform row, string label, bool on, float width, System.Action onClick)
    {
        Button b = Btn(row, label, on ? UITheme.Accent : UITheme.PanelRaised, on ? UITheme.LightText : UITheme.Text, 26f, onClick);
        LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = width;
        le.preferredHeight = le.minHeight = 64f;
    }

    RectTransform Grid()
    {
        RectTransform g = UITheme.NewRect("Grid", list);
        GridLayoutGroup grid = g.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(288f, 62f);
        grid.spacing = new Vector2(10f, 10f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.childAlignment = TextAnchor.UpperCenter;
        return g;
    }

    void Chip(RectTransform grid, string label, bool on, bool usable, System.Func<string> tip, System.Action onClick)
    {
        Color bg = !usable ? UITheme.Disabled : on ? UITheme.Accent : UITheme.PanelRaised;
        Color fg = !usable ? UITheme.SubText : on ? UITheme.LightText : UITheme.Text;
        Button b = Btn(grid, on ? "残す　" + label : label, bg, fg, 24f, () => { onClick(); Refresh(); });
        b.interactable = usable;
        if (usable && tip != null) LongPressTip.Add(b.targetGraphic, tip);
    }

    static Button Btn(Transform parent, string label, Color bg, Color fg, float size, System.Action onClick)
    {
        Image img = UITheme.NewPanel(parent, bg, "Button", true);
        img.sprite = GeneratedSprites.RoundedRect;
        img.type = Image.Type.Sliced;
        img.gameObject.AddComponent<PaperSkinned>();
        TextMeshProUGUI t = DetailKit.Text(img.rectTransform, label, size, fg, TextAlignmentOptions.Center, true);
        t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = size;
        UITheme.Stretch(t.rectTransform, 8f, 0f, 8f, 0f);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => onClick());
        return b;
    }
}
