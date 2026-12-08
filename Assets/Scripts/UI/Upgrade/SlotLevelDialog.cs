using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の枠のレベルアップ（古いホームの強化タブ用。2026-11-12）
//   強化タブの下の帯「枠のレベルアップ」から開く。
//   枠を札で並べ、押して選び、下の「レベルアップ（○○ G）」で1つ上げる（SlotLevels）。
//   ★ 2026-11-15：枠は 5 つまでではなく使える数だけ並ぶ（武器は 12 まで。入りきらない分はスクロール）。
//     上のタブで武器・スキル・アクセサリを切り替えられる。札・タブは今ある絵（UI/Kit の tile_*・UI/Paper の tab_*）を使う
//   ★ 2026-11-19：上げた枠の札がその場で光り、Lv と +n%、中の物の数字（前 ＞ 今）が 2 秒出る（別の札は出さない）
//   チュートリアル（FeatureGuide.StrengthenGuide）が Current・SlotCard・UpgradeButton・SelectedSlot を使う
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SlotLevelDialog : MonoBehaviour
{
    public static SlotLevelDialog Current { get; private set; }
    static readonly string[] KindNames = { "武器", "スキル", "アクセサリ" };

    SlotLevels.Kind kind;
    int selected;
    System.Action onChanged;
    RectTransform box, grid;
    TextMeshProUGUI info, how;
    readonly Button[] kindTabs = new Button[3];
    Button upgradeButton;
    readonly List<RectTransform> cards = new List<RectTransform>();

    public int SelectedSlot => selected;
    public Button UpgradeButton => upgradeButton;
    public RectTransform SlotCard(int i) => i >= 0 && i < cards.Count ? cards[i] : null;

    public static SlotLevelDialog Open(Transform root, int kind, System.Action onChanged)
    {
        Close();
        Image dim = UITheme.NewPanel(root, new Color(0.02f, 0.03f, 0.07f, 0.7f), "SlotLevelDialog", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        Button dimBtn = dim.gameObject.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(Close);
        Current = dim.gameObject.AddComponent<SlotLevelDialog>();
        Current.kind = (SlotLevels.Kind)Mathf.Clamp(kind, 0, 2);
        Current.onChanged = onChanged;
        Current.Build(dim.rectTransform);
        return Current;
    }

    public static void Close()
    {
        if (Current != null) Destroy(Current.gameObject);
        Current = null;
    }
    void OnDestroy() { if (Current == this) Current = null; }

    void Build(RectTransform root)
    {
        Image panel = UITheme.NewPanel(root, UITheme.Panel, "Box", true);
        box = panel.rectTransform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
        box.sizeDelta = new Vector2(900f, 1180f);
        Button eat = panel.gameObject.AddComponent<Button>();   // 札の中を押しても閉じない
        eat.transition = Selectable.Transition.None;

        TextMeshProUGUI title = UITheme.NewText(box, "枠のレベルアップ", 44f, UITheme.Text, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 30f, 30f, 60f);

        // 武器・スキル・アクセサリの切り替え（栞のタブ）
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            RectTransform tr = UITheme.NewRect("KindTab" + i, box);
            tr.anchorMin = new Vector2(0.04f + 0.31f * i, 1f); tr.anchorMax = new Vector2(0.04f + 0.31f * i + 0.30f, 1f);
            tr.pivot = new Vector2(0.5f, 1f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            tr.anchoredPosition = new Vector2(0f, -102f); tr.sizeDelta = new Vector2(0f, 76f);
            Image ti = tr.gameObject.AddComponent<Image>();
            Button tb = tr.gameObject.AddComponent<Button>();
            tb.targetGraphic = ti;
            Image icon = UIArt.Icon(tr, UIArt.KindIcon(i));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(30f, 0f); icon.rectTransform.sizeDelta = new Vector2(48f, 48f);
            TextMeshProUGUI tl = UITheme.NewText(tr, KindNames[i], 30f, UITheme.Text, TextAlignmentOptions.Center, "Label");
            tl.fontStyle = FontStyles.Bold;
            tl.enableAutoSizing = true; tl.fontSizeMin = 20f; tl.fontSizeMax = UITheme.Readable(30f);
            UITheme.Stretch(tl.rectTransform, 80f, 0f, 14f, 0f);
            tb.onClick.AddListener(() => { if (kind == (SlotLevels.Kind)k) return; kind = (SlotLevels.Kind)k; selected = 0; Sound.Play(Sound.UiTap); Refresh(); });
            kindTabs[i] = tb;
        }

        how = UITheme.NewText(box, "", 24f, UITheme.SubText, TextAlignmentOptions.Center, "How");
        how.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopStretch(how.rectTransform, 30f, 188f, 80f);

        // 枠の札の並び（入りきらない分は縦にスクロール）
        RectTransform view = UITheme.NewRect("Scroll", box);
        UITheme.Stretch(view, 30f, 280f, 30f, 300f);
        Image hit = view.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        grid = UITheme.NewRect("Grid", view);
        grid.anchorMin = new Vector2(0f, 1f); grid.anchorMax = new Vector2(1f, 1f);
        grid.pivot = new Vector2(0.5f, 1f);
        grid.anchoredPosition = Vector2.zero; grid.sizeDelta = Vector2.zero;
        GridLayoutGroup g = grid.gameObject.AddComponent<GridLayoutGroup>();
        g.cellSize = new Vector2(260f, 250f);
        g.spacing = new Vector2(20f, 20f);
        g.padding = new RectOffset(0, 0, 6, 6);
        g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        g.constraintCount = 3;
        g.childAlignment = TextAnchor.UpperCenter;
        ContentSizeFitter fit = grid.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = grid;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 30f;

        info = UITheme.NewText(box, "", 28f, UITheme.Text, TextAlignmentOptions.Center, "Info");
        info.fontStyle = FontStyles.Bold;
        info.enableAutoSizing = true; info.fontSizeMin = 18f; info.fontSizeMax = UITheme.Readable(28f);
        UITheme.PlaceBottomStretch(info.rectTransform, 30f, 200f, 80f);

        Button close = UpgradeWorkbench.DialogButton(box, "閉じる", UITheme.PanelRaised, 0.06f);
        close.onClick.AddListener(Close);
        upgradeButton = UpgradeWorkbench.DialogButton(box, "レベルアップ", UITheme.Accent, 0.54f);
        upgradeButton.onClick.AddListener(DoLevelUp);

        selected = 0;
        Refresh();
    }

    void Refresh()
    {
        for (int i = grid.childCount - 1; i >= 0; i--)
        {
            GameObject old = grid.GetChild(i).gameObject;
            old.SetActive(false);   // 消えるまでの間、並びの計算に入らないように
            Destroy(old);
        }
        cards.Clear();
        for (int i = 0; i < 3; i++) UIArt.Tab(kindTabs[i], i == (int)kind);
        how.text = $"ゴールドで「装備の枠」を育てる。枠に入れた物が 1レベルごとに {SlotLevels.Rate(kind) * 100f:0}% 強くなる。\n入れ替えても枠の力はそのまま。上限は章をクリアするごとに上がる（今 Lv{SlotLevels.Cap}）";
        int count = SlotLevels.SlotCount(kind);
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, count - 1));
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        for (int i = 0; i < count; i++)
        {
            int slot = i;
            int lv = SlotLevels.Get(kind, i);
            object inSlot = SlotLevels.ItemIn(kind, i);
            bool sel = i == selected;
            // 札は今ある絵（選んでいる＝赤い縁の札、ほか＝クリーム色の札）
            Image card = DetailKit.Tile(grid, sel ? DetailKit.TileStyle.Highlight : DetailKit.TileStyle.Cream, "Slot" + i);
            card.raycastTarget = true;
            RectTransform cr = card.rectTransform;
            cards.Add(cr);
            TextMeshProUGUI head = UITheme.NewText(cr, $"枠{i + 1}", 30f, UITheme.Text, TextAlignmentOptions.Center, "Head");
            head.fontStyle = FontStyles.Bold;
            UITheme.PlaceTopStretch(head.rectTransform, 8f, 8f, 40f);
            Image icon = UITheme.NewPanel(cr, Color.white, "Icon");
            Sprite sp = inSlot != null ? HomeKinds.IconOf(inSlot) : null;
            icon.sprite = sp; icon.type = Image.Type.Simple; icon.preserveAspect = true; icon.raycastTarget = false;
            if (sp == null) icon.color = new Color(0f, 0f, 0f, 0.08f);
            RectTransform ir = icon.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 1f); ir.pivot = new Vector2(0.5f, 1f);
            ir.anchoredPosition = new Vector2(0f, -52f); ir.sizeDelta = new Vector2(96f, 96f);
            string itemName = inSlot != null ? Synthesis.Describe(inSlot).name : "（空き）";
            TextMeshProUGUI nm = UITheme.NewText(cr, itemName, 20f, UITheme.SubText, TextAlignmentOptions.Center, "Name");
            nm.enableAutoSizing = true; nm.fontSizeMin = 14f; nm.fontSizeMax = UITheme.Readable(20f);
            UITheme.PlaceTopStretch(nm.rectTransform, 8f, 152f, 32f);
            TextMeshProUGUI lvt = UITheme.NewText(cr, $"Lv{lv}　<color=#5FD27A>+{(SlotLevels.MulOf(kind, lv) - 1f) * 100f:0}%</color>", 28f, UITheme.Text, TextAlignmentOptions.Center, "Lv");
            lvt.fontStyle = FontStyles.Bold;
            UITheme.PlaceBottomStretch(lvt.rectTransform, 8f, 10f, 44f);
            Button b = card.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { selected = slot; Refresh(); });
        }
        int cur = SlotLevels.Get(kind, selected);
        bool can = SlotLevels.CanLevelUp(kind, selected, out string why);
        int cost = SlotLevels.CostOf(kind, selected);
        info.text = cur >= SlotLevels.Cap ? $"枠{selected + 1}　Lv{cur}　{why}"
            : $"枠{selected + 1}　Lv{cur} → Lv{cur + 1}　ゴールド <color={(gold >= cost ? "#EEF2FF" : "#E5564B")}>{cost:N0}</color>（所持 {gold:N0}）　上限 Lv{SlotLevels.Cap}" + (can ? "" : $"\n{why}");
        upgradeButton.interactable = can;
        TextMeshProUGUI bl = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
        if (bl != null) bl.text = can ? $"レベルアップ（{cost:N0} G）" : "レベルアップ";
    }

    void DoLevelUp()
    {
        int before = SlotLevels.Get(kind, selected);
        object inSlot = SlotLevels.ItemIn(kind, selected);
        float numBefore = SlotNumber(inSlot, before, out _, out _);
        if (!SlotLevels.LevelUp(kind, selected)) { Refresh(); return; }
        Sound.Play(Sound.UiUpgrade);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        if (InventoryManager.Instance != null) InventoryManager.Instance.ApplyEquipmentToSlots();
        if (GameManager.Instance != null) GameManager.Instance.onCurrencyChanged?.Invoke();
        Refresh();
        onChanged?.Invoke();
        int after = SlotLevels.Get(kind, selected);
        float numAfter = SlotNumber(inSlot, after, out string numLabel, out System.Func<float, string> fmt);
        if (flash != null) StopCoroutine(flash);
        flash = StartCoroutine(Flash(SlotCard(selected), before, after, numLabel, numBefore, numAfter, fmt));
        Debug.Log($"{SlotLevels.Name(kind)}の枠{selected + 1}：Lv{before} → Lv{SlotLevels.Get(kind, selected)}");
    }

    // ━━━ 上げた枠がその場で光る（2026-11-19）━━━
    Coroutine flash;

    // 枠の中の物の、枠のレベルで変わる数字（武器＝理論火力、スキル＝理論火力、アクセサリ＝加算の主な 1 つ）。無ければ label は null
    float SlotNumber(object item, int slotLv, out string label, out System.Func<float, string> fmt)
    {
        label = null; fmt = v => v.ToString("0");
        if (item is InventoryItem w)
        {
            if (HomeKinds.IsGuard(w)) return 0f;
            label = "理論火力";
            return HomeKinds.WeaponFirePower(w);   // 今の枠のレベルで計算される（上げる前と後に呼ぶ）
        }
        if (item is SkillInventoryItem s)
        {
            float p = HomeKinds.SkillPower(s.skillData, s.level);
            if (p <= 0f) return 0f;
            label = "理論火力";
            return p * SlotLevels.MulOf(SlotLevels.Kind.Skill, slotLv);
        }
        if (item is AccessoryInventoryItem a && a.accessoryData != null)
        {
            AccessoryLevelData lv = a.accessoryData.GetLevelData(Mathf.Max(1, a.level));
            if (lv == null) return 0f;
            float mul = SlotLevels.MulOf(SlotLevels.Kind.Accessory, slotLv);
            fmt = v => "+" + v.ToString("0");
            if (lv.hpBonus > 0f) { label = "最大HP"; return lv.hpBonus * mul; }
            if (lv.attackBonus > 0f) { label = "攻撃力"; return lv.attackBonus * mul; }
            if (lv.defenseBonus > 0f) { label = "防御力"; return lv.defenseBonus * mul; }
        }
        return 0f;
    }

    IEnumerator Flash(RectTransform card, int lvBefore, int lvAfter, string label, float a, float b, System.Func<float, string> fmt)
    {
        if (card == null) yield break;
        string gold = UpgradeChangeCard.GoldHex;
        Transform lvT = card.Find("Lv"), nameT = card.Find("Name");
        TextMeshProUGUI lvText = lvT != null ? lvT.GetComponent<TextMeshProUGUI>() : null;
        TextMeshProUGUI nameText = nameT != null ? nameT.GetComponent<TextMeshProUGUI>() : null;
        string lvHome = lvText != null ? lvText.text : "", nameHome = nameText != null ? nameText.text : "";
        Color nameColor = nameText != null ? nameText.color : Color.white;
        bool number = label != null && nameText != null && fmt(a) != fmt(b);

        if (lvText != null)
            lvText.text = $"<size=75%>Lv{lvBefore} ＞</size> <color={gold}>Lv{lvAfter}　+{(SlotLevels.MulOf(kind, lvAfter) - 1f) * 100f:0}%</color>";
        if (number) { nameText.richText = true; nameText.color = UITheme.Text; }

        // 金色の光がかぶさって消える・札が少しふくらむ
        Image glow = UITheme.NewPanel(card, UITheme.Gold, "Flash");
        glow.sprite = null; glow.raycastTarget = false;
        UITheme.Stretch(glow.rectTransform);
        const float Pulse = 0.45f;
        for (float t = 0f; t < Pulse; t += Time.unscaledDeltaTime)
        {
            if (card == null) yield break;
            float k = t / Pulse;
            glow.color = new Color(UITheme.Gold.r, UITheme.Gold.g, UITheme.Gold.b, 0.7f * (1f - k));
            card.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(k * Mathf.PI));
            if (number) nameText.text = $"{label}　{fmt(a)} ＞ <color={gold}><b>{fmt(Mathf.Lerp(a, b, k))}</b></color>";
            yield return null;
        }
        if (card == null) yield break;
        Destroy(glow.gameObject);
        card.localScale = Vector3.one;
        if (number) nameText.text = $"{label}　{fmt(a)} ＞ <color={gold}><b>{fmt(b)}</b></color>";

        // 2 秒見せて元に戻す（その間に札が作り直されたら何もしない）
        for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
        {
            if (card == null) yield break;
            yield return null;
        }
        if (lvText != null) lvText.text = lvHome;
        if (number) { nameText.text = nameHome; nameText.color = nameColor; }
        flash = null;
    }
}
