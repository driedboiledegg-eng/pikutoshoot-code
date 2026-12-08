using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 刻印の付け替え（2026-11-01）。武器の詳細の刻印の枠を押すと開く
//   その枠に付けられる刻印を一覧に出す（持っているカケラの多い順）。同じ物のカケラ5個で付けられる。
//   ・メインの枠：得意な刻印に「得意 ×1.5」、今のサブと共鳴する物に「共鳴」
//   ・サブの枠　：今のメインと共鳴する物に「共鳴」
//   前に付いていた刻印は、カケラ1個になって戻る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EngravePicker : MonoBehaviour
{
    const float RowH = 128f;
    static EngravePicker current;

    InventoryItem item;
    int slot;
    System.Action onChanged;
    RectTransform list;
    TextMeshProUGUI message;
    readonly Dictionary<UniqueEffectType, Button> rowButtons = new Dictionary<UniqueEffectType, Button>();

    public static EngravePicker Current => current;
    public InventoryItem Item => item;
    public int Slot => slot;
    public Button RowButton(UniqueEffectType t) => rowButtons.TryGetValue(t, out Button b) ? b : null;   // チュートリアルが使う

    public static void Open(InventoryItem item, int slot, Transform from, System.Action onChanged)
    {
        if (item == null || item.weaponData == null) return;
        Canvas c = from != null ? from.GetComponentInParent<Canvas>() : null;
        RectTransform root = c != null ? (RectTransform)c.rootCanvas.transform : null;
        if (root == null) return;
        Close();

        RectTransform rt = UITheme.NewRect("EngravePicker", root);
        UITheme.Stretch(rt);
        current = rt.gameObject.AddComponent<EngravePicker>();
        current.item = item;
        current.slot = slot;
        current.onChanged = onChanged;
        current.Build(rt);
        rt.SetAsLastSibling();
    }

    public static void Close()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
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
        Button eat = card.gameObject.AddComponent<Button>();   // 札の中を押しても閉じない
        eat.transition = Selectable.Transition.None;

        bool main = slot == Engravings.MainSlot;
        string where = Engravings.SlotName(slot) + "の枠";
        TextMeshProUGUI title = DetailKit.Text(c, $"刻印をつける　<size=70%>{where}</size>", 44f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Title");
        UITheme.PlaceTopLeft(title.rectTransform, 32f, 22f, 800f, 64f);

        // 今付いている物
        UniqueEffect now = item.engravings != null && slot < item.engravings.Length ? item.engravings[slot] : null;
        string nowText = now != null ? $"今：{Engravings.Label(Engravings.EffectiveAt(item, slot) ?? now, item.weaponData)}　<size=75%>（付け替えるとカケラ1個になって戻る）</size>" : "今：空いている";
        TextMeshProUGUI nowLabel = DetailKit.Text(c, nowText, 24f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Now");
        nowLabel.enableAutoSizing = true; nowLabel.fontSizeMin = 16f; nowLabel.fontSizeMax = UITheme.Readable(24f);
        UITheme.PlaceTopLeft(nowLabel.rectTransform, 32f, 90f, 900f, 40f);
        TextMeshProUGUI rule = DetailKit.Text(c, $"カケラ {Engravings.CostFor(slot)}個で付けられる（持っている数 {Engravings.Shards}）。選べるのは手に入れた事のある刻印だけ。カケラは武器の分解・強化の材料で手に入る" +
            (main ? "。メインは弾・振りの働きを変える（100%）" : slot == Engravings.UtilSlot ? "。便利は使い勝手を変える（100%）" : $"。サブは{Engravings.SubRate * 100:0}%の効き目"), 22f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Rule");
        rule.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopLeft(rule.rectTransform, 32f, 132f, 900f, 60f);

        // 一覧
        RectTransform view = UITheme.NewRect("Scroll", c);
        view.anchorMin = new Vector2(0f, 0f); view.anchorMax = new Vector2(1f, 1f);
        view.offsetMin = new Vector2(24f, 130f); view.offsetMax = new Vector2(-24f, -200f);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        list = UITheme.NewRect("Content", view);
        list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        list.anchoredPosition = Vector2.zero; list.sizeDelta = Vector2.zero;
        VerticalLayoutGroup v = list.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        ContentSizeFitter fit = list.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = list;
        sr.horizontal = false; sr.scrollSensitivity = 30f;

        message = DetailKit.Text(c, "", 24f, DetailKit.Red, TextAlignmentOptions.Center, true, "Message");
        message.rectTransform.anchorMin = new Vector2(0f, 0f); message.rectTransform.anchorMax = new Vector2(1f, 0f);
        message.rectTransform.pivot = new Vector2(0.5f, 0f);
        message.rectTransform.offsetMin = new Vector2(24f, 90f); message.rectTransform.offsetMax = new Vector2(-24f, 126f);

        Button close = Btn(c, "閉じる", UITheme.PanelRaised, UITheme.Text, 30f, Close);
        RectTransform cr = (RectTransform)close.transform;
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
        cr.pivot = new Vector2(0.5f, 0f);
        cr.anchoredPosition = new Vector2(0f, 16f);
        cr.sizeDelta = new Vector2(280f, 70f);

        Refresh();
    }

    void Refresh()
    {
        for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
        rowButtons.Clear();
        bool main = slot == Engravings.MainSlot;
        List<UniqueEffectType> pool = Engravings.PoolFor(item.weaponData, slot);
        // ★ 2026-11-15 手に入れた事のある物を先に、同じなら得意・共鳴のある物を先に
        Engravings.LearnOwned();
        pool.Sort((a, b) =>
        {
            int c = (Engravings.IsKnown(b) ? 1 : 0).CompareTo(Engravings.IsKnown(a) ? 1 : 0);
            if (c == 0) c = Score(b).CompareTo(Score(a));
            return c;
        });
        foreach (UniqueEffectType t in pool) BuildRow(t);
    }

    int Score(UniqueEffectType t)
    {
        int s = 0;
        if (slot == Engravings.MainSlot && Engravings.IsFavorite(item.weaponData, t)) s += 2;
        if (ResonanceFor(t) != null) s += 1;
        return s;
    }

    // この枠にその刻印を付けた時の共鳴（メインの枠：今のサブのどれかと。サブの枠：今のメインと）
    Engravings.Resonance ResonanceFor(UniqueEffectType t)
    {
        if (item.engravings == null) return null;
        if (slot == Engravings.MainSlot)
        {
            for (int i = 1; i < Engravings.Slots; i++)
                if (item.engravings[i] != null)
                {
                    Engravings.Resonance r = Engravings.Find(t, item.engravings[i].effectType);
                    if (r != null) return r;
                }
            return null;
        }
        return item.engravings[Engravings.MainSlot] != null ? Engravings.Find(item.engravings[Engravings.MainSlot].effectType, t) : null;
    }

    void BuildRow(UniqueEffectType t)
    {
        // ★ 2026-11-15 カケラは共通。まだ手に入れた事のない刻印は「？？？」で、選べない
        int cost = Engravings.CostFor(slot);
        bool knownType = Engravings.IsKnown(t);
        bool enough = knownType && Engravings.Shards >= cost;
        bool isNow = item.engravings != null && item.engravings[slot] != null && item.engravings[slot].effectType == t;
        Image row = DetailKit.Tile(list, enough ? DetailKit.TileStyle.Parchment : DetailKit.TileStyle.Cream, "Row_" + t);
        DetailKit.Height(row, RowH);
        if (!enough) row.color = new Color(1f, 1f, 1f, 0.75f);
        RectTransform r = row.rectTransform;

        // 宝石
        Sprite gem = UIArt.Get("Gems/" + ItemCardView.GemFor(t));
        Image disc = UITheme.NewPanel(r, Color.white, "Disc");
        Sprite round = UIArt.Get("Kit/btn_round");
        if (round != null) { disc.sprite = round; disc.preserveAspect = true; }
        else Pix.Apply(disc, Pix.Shape.Raised, UITheme.PanelRaised);
        disc.raycastTarget = false;
        UITheme.PlaceTopLeft(disc.rectTransform, 16f, 14f, 100f, 100f);
        if (gem != null)
        {
            Image g = UIArt.Icon(disc.rectTransform, gem, "Gem");
            UITheme.Stretch(g.rectTransform, 20f, 20f, 20f, 20f);
            if (!enough) g.color = new Color(0.6f, 0.6f, 0.6f);
        }

        // 名前と説明
        string name = knownType ? $"<b>{Engravings.Name(t, item.weaponData)}</b>　<size=70%>{Engravings.Label(Engravings.Default(t), item.weaponData)}</size>" : "<b>？？？</b>";
        TextMeshProUGUI n = DetailKit.Text(r, name, 28f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, false, "Name");
        n.enableAutoSizing = true; n.fontSizeMin = 18f; n.fontSizeMax = UITheme.Readable(28f);
        UITheme.PlaceTopLeft(n.rectTransform, 132f, 12f, 560f, 40f);
        TextMeshProUGUI d = DetailKit.Text(r, knownType ? Engravings.Desc(t, item.weaponData) : "まだ手に入れた事のない刻印。この刻印が付いた武器を手に入れると選べる", 22f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Desc");
        d.enableAutoSizing = true; d.fontSizeMin = 14f; d.fontSizeMax = UITheme.Readable(22f);
        UITheme.PlaceTopLeft(d.rectTransform, 132f, 52f, 560f, 32f);

        // 札：得意・共鳴・今付いている
        float px = 132f;
        if (!knownType) { }
        else if (slot == Engravings.MainSlot && Engravings.IsFavorite(item.weaponData, t)) px = Tag(r, "得意 ×1.5", new Color(0.72f, 0.42f, 0.1f), px);
        Engravings.Resonance res = knownType ? ResonanceFor(t) : null;
        if (res != null) px = Tag(r, $"共鳴「{res.name}」{res.desc}", new Color(0.55f, 0.4f, 0.1f), px);
        if (knownType && Engravings.IsBloodOnly(t)) px = Tag(r, "血の刻印", new Color(0.6f, 0.15f, 0.2f), px);
        if (isNow) Tag(r, "今の刻印", UITheme.Line, px);

        // 右：カケラの数と「つける」
        TextMeshProUGUI count = DetailKit.Text(r, knownType ? $"{cost}" : "—", 30f, enough ? DetailKit.Ink : DetailKit.Red, TextAlignmentOptions.MidlineRight, true, "Count");
        RectTransform cr = count.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f); cr.pivot = new Vector2(1f, 1f);
        cr.anchoredPosition = new Vector2(-190f, -14f); cr.sizeDelta = new Vector2(160f, 44f);
        TextMeshProUGUI cl = DetailKit.Text(r, "カケラ", 18f, DetailKit.Sub, TextAlignmentOptions.MidlineRight, false, "CountLabel");
        RectTransform clr = cl.rectTransform;
        clr.anchorMin = clr.anchorMax = new Vector2(1f, 1f); clr.pivot = new Vector2(1f, 1f);
        clr.anchoredPosition = new Vector2(-190f, -58f); clr.sizeDelta = new Vector2(160f, 30f);

        Button b = Btn(r, isNow ? "付け直す" : "つける", enough ? UITheme.Good : UITheme.Disabled, UITheme.LightText, 28f, () => Apply(t));
        b.interactable = enough;
        b.name = "Pick_" + t;
        RectTransform br = (RectTransform)b.transform;
        br.anchorMin = br.anchorMax = new Vector2(1f, 0.5f); br.pivot = new Vector2(1f, 0.5f);
        br.anchoredPosition = new Vector2(-16f, 0f); br.sizeDelta = new Vector2(160f, 72f);
        rowButtons[t] = b;
    }

    static float Tag(RectTransform parent, string text, Color bg, float x)
    {
        RectTransform p = DetailKit.Pill(parent, text, bg, Color.white, 30f, 18f);
        p.anchorMin = p.anchorMax = new Vector2(0f, 0f); p.pivot = new Vector2(0f, 0f);
        p.anchoredPosition = new Vector2(x, 10f);
        LayoutElement le = p.GetComponent<LayoutElement>();
        float w = le != null && le.preferredWidth > 0f ? le.preferredWidth : 100f;
        p.sizeDelta = new Vector2(w, 30f);
        return x + w + 8f;
    }

    void Apply(UniqueEffectType t)
    {
        if (!Engravings.SetFromFragments(item, slot, t))
        {
            message.text = "カケラが足りないか、まだ手に入れた事のない物";
            return;
        }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (InventoryManager.Instance != null) InventoryManager.Instance.ApplyEquipmentToSlots();
        onChanged?.Invoke();
        Close();
    }

    static Button Btn(Transform parent, string label, Color bg, Color fg, float size, System.Action onClick)
    {
        Image img = UITheme.NewPanel(parent, bg, "Button", true);
        img.sprite = GeneratedSprites.RoundedRect;
        img.type = Image.Type.Sliced;
        img.gameObject.AddComponent<PaperSkinned>();
        TextMeshProUGUI t = DetailKit.Text(img.rectTransform, label, size, fg, TextAlignmentOptions.Center, true);
        t.enableAutoSizing = true; t.fontSizeMin = 16f; t.fontSizeMax = size;
        UITheme.Stretch(t.rectTransform, 8f, 0f, 8f, 0f);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => onClick());
        return b;
    }
}
