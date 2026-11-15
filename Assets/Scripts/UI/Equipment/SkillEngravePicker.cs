using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの紋の付け替え（2026-11-13）。強化の「紋」の枠を押すと開く（武器の EngravePicker のスキル版）
//   その枠に付けられる紋を一覧に出す（持っているカケラの多い順）。同じ物のカケラ 5 個で付けられる。
//   型の枠：今の便利・補と共鳴する物に「共鳴」。便利・補の枠：今の型と共鳴する物に「共鳴」
//   前に付いていた紋は、カケラ 1 個になって戻る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillEngravePicker : MonoBehaviour
{
    const float RowH = 118f;
    static SkillEngravePicker current;

    SkillInventoryItem item;
    int slot;
    System.Action onChanged;
    RectTransform list;
    TextMeshProUGUI message;

    public static SkillEngravePicker Current => current;

    public static void Open(SkillInventoryItem item, int slot, Transform from, System.Action onChanged)
    {
        if (item == null || item.skillData == null) return;
        Canvas c = from != null ? from.GetComponentInParent<Canvas>() : null;
        RectTransform root = c != null ? (RectTransform)c.rootCanvas.transform : null;
        if (root == null) return;
        Close();

        RectTransform rt = UITheme.NewRect("SkillEngravePicker", root);
        UITheme.Stretch(rt);
        current = rt.gameObject.AddComponent<SkillEngravePicker>();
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
        dim.color = new Color(0.06f, 0.03f, 0.02f, 0.72f);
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

        string where = SkillEngravings.SlotName(slot) + "の枠";
        TextMeshProUGUI title = DetailKit.Text(c, $"紋をつける　<size=70%>{where}</size>", 44f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, true, "Title");
        UITheme.PlaceTopLeft(title.rectTransform, 32f, 22f, 800f, 64f);

        SkillEngraveType now = SkillEngravings.At(item, slot);
        string nowText = now != SkillEngraveType.None ? $"今：{SkillEngravings.Label(now)}　<size=75%>（付け替えるとカケラ 1 個になって戻る）</size>" : "今：空いている";
        TextMeshProUGUI nowLabel = DetailKit.Text(c, nowText, 24f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Now");
        nowLabel.enableAutoSizing = true; nowLabel.fontSizeMin = 16f; nowLabel.fontSizeMax = 24f;
        UITheme.PlaceTopLeft(nowLabel.rectTransform, 32f, 90f, 900f, 40f);
        string kind = slot == SkillEngravings.MainSlot ? "。型は効き方を変える" : slot == SkillEngravings.UtilSlot ? "。便利は使い勝手を変える" : "。補は数値を伸ばす";
        TextMeshProUGUI rule = DetailKit.Text(c, $"カケラ {SkillEngravings.CostFor(slot)} 個で付けられる（持っている数 {SkillEngravings.Shards}）。選べるのは手に入れた事のある紋だけ。カケラはスキルの分解・限界突破の材料で手に入る" + kind, 22f, DetailKit.Sub, TextAlignmentOptions.TopLeft, false, "Rule");
        rule.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopLeft(rule.rectTransform, 32f, 132f, 900f, 60f);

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
        List<SkillEngraveType> pool = SkillEngravings.PoolFor(item.skillData, slot);
        SkillEngravings.LearnOwned();   // ★ 2026-11-15 手に入れた事のある物を先に
        pool.Sort((a, b) =>
        {
            int c = (SkillEngravings.IsKnown(b) ? 1 : 0).CompareTo(SkillEngravings.IsKnown(a) ? 1 : 0);
            if (c == 0) c = (ResonanceFor(b) != null ? 1 : 0).CompareTo(ResonanceFor(a) != null ? 1 : 0);
            return c;
        });
        if (pool.Count == 0) DetailKit.Text(list, "この枠に付けられる紋は無い", 24f, DetailKit.Sub, TextAlignmentOptions.Center, false, "Empty");
        foreach (SkillEngraveType t in pool) BuildRow(t);
    }

    SkillEngravings.Resonance ResonanceFor(SkillEngraveType t)
    {
        if (slot == SkillEngravings.MainSlot)
        {
            for (int i = 0; i < SkillEngravings.Slots; i++)
            {
                if (i == SkillEngravings.MainSlot) continue;
                SkillEngravings.Resonance r = SkillEngravings.Find(t, SkillEngravings.At(item, i));
                if (r != null) return r;
            }
            return null;
        }
        return SkillEngravings.Find(SkillEngravings.At(item, SkillEngravings.MainSlot), t);
    }

    void BuildRow(SkillEngraveType t)
    {
        // ★ 2026-11-15 カケラは共通。まだ手に入れた事のない紋は「？？？」で、選べない
        int cost = SkillEngravings.CostFor(slot);
        bool knownType = SkillEngravings.IsKnown(t);
        bool enough = knownType && SkillEngravings.Shards >= cost;
        bool isNow = SkillEngravings.At(item, slot) == t;
        Image row = DetailKit.Tile(list, enough ? DetailKit.TileStyle.Parchment : DetailKit.TileStyle.Cream, "Row_" + t);
        DetailKit.Height(row, RowH);
        if (!enough) row.color = new Color(1f, 1f, 1f, 0.75f);
        RectTransform r = row.rectTransform;

        Image disc = UITheme.NewPanel(r, Color.white, "Disc");
        Sprite round = UIArt.Get("Kit/btn_round");
        if (round != null) { disc.sprite = round; disc.preserveAspect = true; }
        else { disc.sprite = GeneratedSprites.Circle; disc.color = new Color(0.93f, 0.86f, 0.72f); }
        disc.raycastTarget = false;
        UITheme.PlaceTopLeft(disc.rectTransform, 16f, 14f, 90f, 90f);
        Sprite seal = knownType ? SkillEngravings.Seal(t) : null;   // ★ 2026-11-14 紋の絵（無ければ頭文字）
        if (seal != null)
        {
            disc.sprite = seal; disc.color = Color.white; disc.preserveAspect = true;
        }
        else
        {
            TextMeshProUGUI mark = DetailKit.Text(disc.rectTransform, knownType ? SkillEngravings.Name(t).Substring(0, 1) : "？", 36f, DetailKit.Ink, TextAlignmentOptions.Center, true, "Mark");
            UITheme.Stretch(mark.rectTransform);
        }

        TextMeshProUGUI n = DetailKit.Text(r, knownType ? $"<b>{SkillEngravings.Name(t)}</b>" : "<b>？？？</b>", 28f, DetailKit.Ink, TextAlignmentOptions.MidlineLeft, false, "Name");
        UITheme.PlaceTopLeft(n.rectTransform, 122f, 12f, 560f, 40f);
        TextMeshProUGUI d = DetailKit.Text(r, knownType ? SkillEngravings.Desc(t) : "まだ手に入れた事のない紋。この紋が付いたスキルを手に入れると選べる", 22f, DetailKit.Sub, TextAlignmentOptions.MidlineLeft, false, "Desc");
        d.enableAutoSizing = true; d.fontSizeMin = 14f; d.fontSizeMax = 22f;
        UITheme.PlaceTopLeft(d.rectTransform, 122f, 52f, 560f, 32f);

        float px = 122f;
        SkillEngravings.Resonance res = knownType ? ResonanceFor(t) : null;
        if (res != null) px = Tag(r, $"共鳴「{res.name}」{res.desc}", new Color(0.55f, 0.4f, 0.1f), px);
        if (isNow) Tag(r, "今の紋", new Color(0.42f, 0.36f, 0.32f), px);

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
        RectTransform br = (RectTransform)b.transform;
        br.anchorMin = br.anchorMax = new Vector2(1f, 0.5f); br.pivot = new Vector2(1f, 0.5f);
        br.anchoredPosition = new Vector2(-16f, 0f); br.sizeDelta = new Vector2(160f, 72f);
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

    void Apply(SkillEngraveType t)
    {
        if (!SkillEngravings.SetFromFragments(item, slot, t))
        {
            message.text = "カケラが足りないか、まだ手に入れた事のない物";
            return;
        }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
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
