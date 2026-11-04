using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の変更（2026-11-04。討伐タブの「装備」で開く。武器・スキル・アクセサリの3つで同じ型）
//
//   上の枠（装備ごとに中身が替わる）
//     武器　　：左に軌道の窓（装備中＝金の輪、見比べ＝青の輪、長押しの軌道は薄い輪）、右に「基準 VS 見比べ」
//     スキル　：ステージと同じ並びの窓＋コストのゲージ（行を押すと「入れたらこうなる」）。下の札をドラッグで並び替え
//     アクセサリ：人相書き（能力の合計）。行を押すと「付けたらこうなる」を差分で
//   絞り込みの札：3つの印の分類だけ
//   一覧：装備中 → 持ち物。行を押す＝上の枠で見比べ（もう一度押す＝付け外し）、長押し＝詳細
//   下の一段：くわしく／入れ替える（装備する・外す）／ビルド
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EquipView : HomeScreen
{
    public int StartTab;
    int tab;                 // 0 武器 1 スキル 2 アクセサリ
    HomeKit.Frame frame;
    RectTransform segRow, topArea, chipRow, listContent;
    Button[] segs;
    Button detailButton, mainButton, buildButton;
    object focused, baseItem;
    string filter = "全部";
    bool equippedOnly;
    readonly List<HomeRow> rows = new List<HomeRow>();

    // 武器の上の枠
    WeaponPreview preview;
    RectTransform ringLayer;
    RectTransform baseSlot, cmpSlot;
    // スキルの上の枠
    SkillBarPreview skillPreview;
    TextMeshProUGUI costText; Image costFill; RectTransform orderStrip;
    // アクセサリの上の枠
    RectTransform profileList, accSlots;

    public Button SkillTabButton => segs != null && segs.Length > 1 ? segs[1] : null;
    public Button CloseButton => frame != null ? frame.close : null;
    public Button MainButton => mainButton;
    public int Tab => tab;
    public object Focused => focused;

    static readonly string[] TabNames = { "武器", "スキル", "アクセサリ" };
    static readonly string[][] Filters =
    {
        new[] { "全部", "物理", "魔法", "血", "攻撃", "守り", "近接", "遠距離" },
        new[] { "全部", "選んで使う", "自動", "常時", "攻撃", "回復", "補助" },
        new[] { "全部", "攻撃", "守り", "スキル", "その他" },
    };

    protected override void Build()
    {
        frame = HomeKit.MakeFrame(Root, "装備の変更", () => HomeShell.Instance.Pop(), true, "Equip");
        RectTransform body = frame.body;

        segRow = HomeKit.Rect(body, "SegRow");
        HomeKit.Top(segRow, 0f, 64f);
        topArea = HomeKit.Rect(body, "TopArea");
        HomeKit.Top(topArea, 74f, 420f);
        Image topBg = HomeKit.Box(topArea, HomeKit.Paper2, "Bg");
        HomeKit.Fill(topBg.rectTransform);

        chipRow = HomeKit.Rect(body, "Chips");
        HomeKit.Top(chipRow, 504f, HomeKit.ChipH + 6f);

        RectTransform listArea = HomeKit.Rect(body, "ListArea");
        HomeKit.Fill(listArea, 0f, 504f + HomeKit.ChipH + 14f, 0f, 0f);
        Image back = HomeKit.Box(listArea, HomeKit.Paper2, "Back");
        HomeKit.Fill(back.rectTransform);
        ScrollRect scroll = HomeKit.Scroll(listArea, out listContent, 6f, 8);
        HomeKit.Fill((RectTransform)scroll.transform);

        detailButton = HomeKit.FooterButton(frame.footer, "くわしく", false, () => { object o = focused ?? baseItem; if (o != null) ItemSheet.Open(o); else HomeKit.Toast("行を押して選ぶ"); });
        mainButton = HomeKit.FooterButton(frame.footer, "選ぶ", true, MainAction);
        buildButton = HomeKit.FooterButton(frame.footer, "ビルド", false, () => BuildPanelUI.Open(gameObject, () => { focused = null; Refresh(); }));
    }

    protected override void OnShow()
    {
        tab = Mathf.Clamp(StartTab, 0, 2);
        focused = null; baseItem = null; filter = "全部"; equippedOnly = false;
        BuildTop();
        Refresh();
    }

    protected override void OnHide()
    {
        if (preview != null) { Destroy(preview.gameObject); preview = null; }
    }

    void SetTab(int t)
    {
        tab = t; focused = null; baseItem = null; filter = "全部"; equippedOnly = false;
        BuildTop();
        Refresh();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 上の枠
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildTop()
    {
        HomeKit.Clear(segRow);
        segs = HomeKit.Segments(segRow, TabNames, tab, SetTab);
        HomeKit.Fill((RectTransform)segs[0].transform.parent);
        if (preview != null) { Destroy(preview.gameObject); preview = null; }
        skillPreview = null;
        for (int i = topArea.childCount - 1; i >= 1; i--) { GameObject g = topArea.GetChild(i).gameObject; g.SetActive(false); Destroy(g); }

        if (tab == 0) BuildWeaponTop();
        else if (tab == 1) BuildSkillTop();
        else BuildAccessoryTop();
    }

    void BuildWeaponTop()
    {
        Image win = HomeKit.Box(topArea, HomeKit.Window, "Window", true);
        HomeKit.TL(win.rectTransform, 12f, 12f, 396f, 396f);
        preview = WeaponPreview.Attach(win.rectTransform, 4f);
        ringLayer = HomeKit.Rect(win.transform, "Rings");
        HomeKit.Fill(ringLayer);
        TextMeshProUGUI lg = HomeKit.Text(win.transform, "<color=#E0B040>●</color> 装備中　<color=#60C0F0>●</color> 見比べ　薄い輪＝長押し", 16f, HomeKit.Light, TextAlignmentOptions.TopLeft, "Legend");
        HomeKit.TL(lg.rectTransform, 10f, 8f, 380f, 24f);

        baseSlot = Slot(topArea, "基準（装備中）", 420f, 12f, HomeKit.Gold);
        cmpSlot = Slot(topArea, "見比べ", 420f, 214f, new Color(0.38f, 0.75f, 0.94f));
    }

    RectTransform Slot(Transform parent, string title, float x, float y, Color edge)
    {
        Image box = HomeKit.Box(parent, HomeKit.Card, "Slot_" + title);
        HomeKit.TL(box.rectTransform, x, y, 520f, 194f);
        HomeKit.Outline(box.transform, edge, "Edge");
        TextMeshProUGUI t = HomeKit.Text(box.transform, title, 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Head");
        HomeKit.TL(t.rectTransform, 12f, 6f, 300f, 28f);
        RectTransform content = HomeKit.Rect(box.transform, "Content");
        HomeKit.Fill(content, 12f, 36f, 12f, 8f);
        return content;
    }

    void BuildSkillTop()
    {
        Image win = HomeKit.Box(topArea, HomeKit.Window, "Window", true);
        HomeKit.TL(win.rectTransform, 12f, 12f, 928f, 250f);
        skillPreview = SkillBarPreview.Attach(win.rectTransform);
        RectTransform costRow = HomeKit.Rect(topArea, "CostRow");
        HomeKit.TL(costRow, 12f, 270f, 928f, 50f);
        TextMeshProUGUI ck = HomeKit.Text(costRow, "スキルコスト", 22f, HomeKit.Sub, TextAlignmentOptions.TopLeft, "Key");
        HomeKit.TL(ck.rectTransform, 0f, 0f, 300f, 30f);
        costText = HomeKit.Text(costRow, "", 26f, HomeKit.Ink, TextAlignmentOptions.TopRight, "Value", true);
        HomeKit.TR(costText.rectTransform, 0f, -2f, 600f, 32f);
        Image back = HomeKit.Box(costRow, new Color(0f, 0f, 0f, 0.15f), "Bar");
        HomeKit.Bottom(back.rectTransform, 0f, 12f);
        costFill = HomeKit.Box(back.transform, HomeKit.Sup, "Fill");
        HomeKit.Fill(costFill.rectTransform);
        TextMeshProUGUI hint = HomeKit.Text(topArea, "並び（左が先頭）：札をドラッグで入れ替え", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Hint");
        HomeKit.TL(hint.rectTransform, 12f, 326f, 600f, 28f);
        orderStrip = HomeKit.HRow(topArea, 60f, 8f, TextAnchor.MiddleLeft, 0, 0, "Order");
        HomeKit.TL(orderStrip, 12f, 354f, 928f, 60f);
    }

    void BuildAccessoryTop()
    {
        TextMeshProUGUI ph = HomeKit.Text(topArea, "人相書き（能力の合計）", 24f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Head", true);
        HomeKit.TL(ph.rectTransform, 16f, 10f, 500f, 34f);
        TextMeshProUGUI hint = HomeKit.Text(topArea, "行を押すと「付けたらこうなる」", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineRight, "Hint");
        HomeKit.TR(hint.rectTransform, 16f, 12f, 400f, 30f);
        profileList = HomeKit.VList(topArea, 4f, 0, "Profile");
        profileList.anchorMin = new Vector2(0f, 1f); profileList.anchorMax = new Vector2(1f, 1f); profileList.pivot = new Vector2(0.5f, 1f);
        profileList.offsetMin = new Vector2(16f, 0f); profileList.offsetMax = new Vector2(-330f, -52f);
        TextMeshProUGUI sh = HomeKit.Text(topArea, "装備中（押すと基準）", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "SlotsHead");
        HomeKit.TR(sh.rectTransform, 16f, 52f, 300f, 30f);
        accSlots = HomeKit.VList(topArea, 6f, 0, "AccSlots");
        accSlots.anchorMin = accSlots.anchorMax = new Vector2(1f, 1f); accSlots.pivot = new Vector2(1f, 1f);
        accSlots.anchoredPosition = new Vector2(-16f, -86f); accSlots.sizeDelta = new Vector2(300f, 0f);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 描き直す
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Refresh()
    {
        if (frame == null) return;
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return;
        if (baseItem != null && !HomeKinds.EquippedOf(baseItem)) baseItem = null;
        if (baseItem == null) baseItem = FirstEquipped();
        if (focused != null && HomeKinds.EquippedOf(focused)) { baseItem = focused; focused = null; }

        RefreshChips();
        RefreshList();
        if (tab == 0) RefreshWeaponTop();
        else if (tab == 1) RefreshSkillTop();
        else RefreshAccessoryTop();
        RefreshFooter();
        frame.sub.text = SlotText();
    }

    string SlotText()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (tab == 0) return $"武器 {inv.GetEquippedWeapons().Count}/{GameManager.WeaponEquipSlots}";
        if (tab == 1) return $"コスト {HomeKinds.SkillCostUsed()}/{HomeKinds.SkillCostMax()}";
        int n = 0; foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a.isEquipped) n++;
        return $"アクセサリ {n}/{(GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3)}";
    }

    object FirstEquipped()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (tab == 0) { foreach (InventoryItem w in inv.WeaponInventory) if (w.isEquipped) return w; }
        else if (tab == 1) { SkillInventoryItem best = null; foreach (SkillInventoryItem s in inv.SkillInventory) if (s.isEquipped && (best == null || s.equipOrder < best.equipOrder)) best = s; return best; }
        else { foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a.isEquipped) return a; }
        return null;
    }

    void RefreshChips()
    {
        HomeKit.Clear(chipRow);
        RectTransform row = HomeKit.HRow(chipRow, HomeKit.ChipH, 6f, TextAnchor.MiddleLeft, 0, 0, "Row");
        HomeKit.Fill(row);
        HomeKit.Chip(row, "装備中", equippedOnly, () => { equippedOnly = !equippedOnly; Refresh(); }, HomeKit.Gold, 20f);
        foreach (string f in Filters[tab])
        {
            string name = f;
            HomeKit.Chip(row, f, filter == f, () => { filter = name; Refresh(); }, null, 20f);
        }
    }

    // ─── 一覧 ───
    List<object> AllItems()
    {
        InventoryManager inv = InventoryManager.Instance;
        List<object> list = new List<object>();
        if (tab == 0) foreach (InventoryItem w in inv.WeaponInventory) { if (w != null && w.weaponData != null) list.Add(w); }
        else if (tab == 1) foreach (SkillInventoryItem s in inv.SkillInventory) { if (s != null && s.skillData != null) list.Add(s); }
        else foreach (AccessoryInventoryItem a in inv.AccessoryInventory) { if (a != null && a.accessoryData != null) list.Add(a); }
        return list;
    }

    bool Pass(object o)
    {
        if (equippedOnly && !HomeKinds.EquippedOf(o)) return false;
        if (filter == "全部") return true;
        if (o is InventoryItem w)
        {
            WeaponData d = w.weaponData;
            switch (filter)
            {
                case "物理": return d.element == WeaponElement.Physical;
                case "魔法": return d.element == WeaponElement.Magic;
                case "血": return d.element == WeaponElement.Blood;
                case "攻撃": return d.weaponType == WeaponType.Attack;
                case "守り": return d.weaponType == WeaponType.Defense;
                case "近接": return d.moveType == WeaponMoveType.Melee;
                case "遠距離": return d.moveType != WeaponMoveType.Melee;
            }
        }
        else if (o is SkillInventoryItem s)
        {
            string use = HomeKinds.SkillUse(s.skillData), role = HomeKinds.SkillRole(s.skillData);
            return filter == use || filter == role;
        }
        else if (o is AccessoryInventoryItem a)
        {
            var main = HomeKinds.AccessoryMain(a.accessoryData, a.level);
            string g = main.type != null ? HomeKinds.AccessoryGroup(main.type.Value) : "その他";
            return filter == g;
        }
        return true;
    }

    float ValueOf(object o)
    {
        if (o is InventoryItem w) return HomeKinds.IsGuard(w) ? HomeKinds.WeaponGuard(w) : HomeKinds.WeaponFirePower(w);
        if (o is SkillInventoryItem s) return HomeKinds.SkillPower(s.skillData, s.level);
        if (o is AccessoryInventoryItem a) return HomeKinds.AccessoryMain(a.accessoryData, a.level).number;
        return 0f;
    }

    void RefreshList()
    {
        HomeKit.Clear(listContent);
        rows.Clear();
        List<object> all = AllItems();
        List<object> eq = new List<object>(), rest = new List<object>();
        foreach (object o in all) { if (!Pass(o)) continue; if (HomeKinds.EquippedOf(o)) eq.Add(o); else rest.Add(o); }
        if (tab == 1) eq.Sort((x, y) => ((SkillInventoryItem)x).equipOrder.CompareTo(((SkillInventoryItem)y).equipOrder));
        else eq.Sort((x, y) => ValueOf(y).CompareTo(ValueOf(x)));
        rest.Sort((x, y) => { int c = ValueOf(y).CompareTo(ValueOf(x)); return c != 0 ? c : HomeKinds.RarityOf(y).CompareTo(HomeKinds.RarityOf(x)); });

        HomeKit.Section(listContent, "装備中", $"{eq.Count}", 40f);
        foreach (object o in eq) rows.Add(HomeRow.Make(listContent, RowInfo(o)));
        HomeKit.Section(listContent, "持ち物", $"{rest.Count}　押す＝見比べ　長押し＝詳細", 40f);
        foreach (object o in rest) rows.Add(HomeRow.Make(listContent, RowInfo(o)));
        if (rest.Count == 0 && eq.Count == 0) HomeKit.Paragraph(listContent, "この条件の物は無い", 24f, HomeKit.Sub);
    }

    HomeRow.Info RowInfo(object o)
    {
        HomeRow.Info i = new HomeRow.Info
        {
            item = o, icon = HomeKinds.IconOf(o), rarity = HomeKinds.RarityOf(o), level = HomeKinds.LevelOf(o),
            name = HomeKinds.NameOf(o), badges = HomeKinds.BadgesOf(o), mark = HomeKinds.Mark(o),
            equipped = HomeKinds.EquippedOf(o), selected = o == focused || o == baseItem,
            onTap = () => TapRow(o), onLongPress = () => ItemSheet.Open(o),
        };
        if (o is InventoryItem w)
        {
            bool guard = HomeKinds.IsGuard(w);
            float v = ValueOf(o);
            i.value = $"{v:0}"; i.valueLabel = guard ? "守り" : "火力";
            if (baseItem is InventoryItem b && b != w && HomeKinds.IsGuard(b) == guard) i.diff = HomeKit.Diff(v - ValueOf(b));
            else if (o == baseItem) i.diff = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>基準</color>";
        }
        else if (o is SkillInventoryItem s)
        {
            SkillLevelData lv = s.skillData.GetLevelData(s.level);
            float p = HomeKinds.SkillPower(s.skillData, s.level);
            i.value = $"{s.skillData.skillCost}"; i.valueLabel = "コスト";
            string heal = HomeKinds.SkillHealText(lv);
            i.note = p > 0f ? $"火力 {p:0}" : heal != "" ? $"回復 {heal}" : "";
            if (!s.isEquipped)
            {
                int after = HomeKinds.SkillCostUsed() + s.skillData.skillCost, max = HomeKinds.SkillCostMax();
                i.diff = $"<color=#{HomeKit.Hex(after > max ? HomeKit.Bad : HomeKit.Good)}>{after}/{max}</color>";
            }
            else i.diff = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>{s.equipOrder}番</color>";
        }
        else if (o is AccessoryInventoryItem a)
        {
            var main = HomeKinds.AccessoryMain(a.accessoryData, a.level);
            i.value = main.value; i.valueLabel = main.label;
            if (baseItem is AccessoryInventoryItem b && b != a)
            {
                var bm = HomeKinds.AccessoryMain(b.accessoryData, b.level);
                if (bm.type == main.type && main.type != null) i.diff = HomeKit.Diff(main.number - bm.number, HomeKinds.AccessoryHow(main.type.Value) == "数" ? "" : "%", HomeKinds.AccessoryHow(main.type.Value) == "数" ? "0" : "0.#");
            }
            else if (o == baseItem) i.diff = $"<color=#{HomeKit.Hex(HomeKit.Sub)}>基準</color>";
        }
        return i;
    }

    void TapRow(object o)
    {
        if (HomeKinds.EquippedOf(o))
        {
            if (baseItem == o) { Toggle(o); return; }   // もう一度押す＝外す
            baseItem = o; focused = null;
        }
        else
        {
            if (focused == o) { Toggle(o); return; }    // もう一度押す＝装備する
            focused = o;
        }
        Refresh();
    }

    // ─── 付け外し ───
    void Toggle(object o)
    {
        InventoryManager inv = InventoryManager.Instance;
        bool was = HomeKinds.EquippedOf(o);
        bool ok = o is InventoryItem w ? inv.ToggleEquip(w.uniqueId)
                : o is SkillInventoryItem s ? inv.ToggleSkillEquip(s.uniqueId)
                : o is AccessoryInventoryItem a && inv.ToggleAccessoryEquip(a.uniqueId);
        if (!ok)
        {
            if (o is SkillInventoryItem) HomeKit.Toast("スキルコストが足りない（外してから）");
            else HomeKit.Toast("枠がいっぱい（外してから）");
            return;
        }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        HomeKit.Toast(was ? $"{HomeKinds.NameOf(o)} を外した" : $"{HomeKinds.NameOf(o)} を装備した");
        if (!was) { baseItem = o; focused = null; }
        else { if (baseItem == o) baseItem = null; }
        Refresh();
    }

    void MainAction()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (focused != null)
        {
            if (SlotsFull() && baseItem != null && !(focused is SkillInventoryItem))
            {
                // 入れ替える：基準を外して、見比べの物を付ける
                object b = baseItem;
                Toggle(b);
                if (!HomeKinds.EquippedOf(b)) Toggle(focused);
                return;
            }
            Toggle(focused);
        }
        else if (baseItem != null) Toggle(baseItem);
        else HomeKit.Toast("行を押して選ぶ");
    }

    bool SlotsFull()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (tab == 0) return inv.GetEquippedWeapons().Count >= GameManager.WeaponEquipSlots;
        if (tab == 2) { int n = 0; foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a.isEquipped) n++; return n >= (GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3); }
        return false;
    }

    void RefreshFooter()
    {
        string label; bool on = true;
        if (focused != null)
        {
            if (focused is SkillInventoryItem) label = "装備する";
            else label = SlotsFull() && baseItem != null ? "入れ替える" : "装備する";
        }
        else if (baseItem != null) label = "外す";
        else { label = "行を押して選ぶ"; on = false; }
        HomeKit.SetLabel(mainButton, label);
        mainButton.interactable = on;
    }

    // ─── 武器の上の枠 ───
    void RefreshWeaponTop()
    {
        if (baseSlot == null) return;
        FillWeaponSlot(baseSlot, baseItem as InventoryItem, null);
        FillWeaponSlot(cmpSlot, focused as InventoryItem, baseItem as InventoryItem);
        HomeKit.Clear(ringLayer);
        RectTransform win = (RectTransform)ringLayer.parent;
        float ppu = (win.rect.height / 2f) / Mathf.Max(0.5f, preview != null ? preview.CameraSize : 3f);
        if (baseItem is InventoryItem b)
        {
            HomeKit.RingImage(ringLayer, new Color(0.88f, 0.70f, 0.25f, 0.9f), b.weaponData.defaultRadius * 2f * ppu, "Base");
            HomeKit.RingImage(ringLayer, new Color(0.88f, 0.70f, 0.25f, 0.3f), b.weaponData.altRadius * 2f * ppu, "BaseAlt");
        }
        if (focused is InventoryItem c)
        {
            HomeKit.RingImage(ringLayer, new Color(0.38f, 0.75f, 0.94f, 0.9f), c.weaponData.defaultRadius * 2f * ppu, "Cmp");
            HomeKit.RingImage(ringLayer, new Color(0.38f, 0.75f, 0.94f, 0.3f), c.weaponData.altRadius * 2f * ppu, "CmpAlt");
        }
    }

    void FillWeaponSlot(RectTransform slot, InventoryItem w, InventoryItem vs)
    {
        HomeKit.Clear(slot);
        if (w == null)
        {
            TextMeshProUGUI e = HomeKit.Text(slot, vs == null && slot == baseSlot ? "装備中の武器が無い" : "下の行を押すと、ここで見比べ", 22f, HomeKit.Sub, TextAlignmentOptions.Center, "Empty", false, true);
            HomeKit.Fill(e.rectTransform);
            return;
        }
        WeaponData d = w.weaponData;
        WeaponLevelData lv = d.GetLevelData(w.level);
        RectTransform icon = HomeKit.IconFrame(slot, d.iconSprite != null ? d.iconSprite : d.weaponSprite, (int)d.rarity, 64f, w.level);
        HomeKit.TL(icon, 0f, 0f, 64f, 64f);
        TextMeshProUGUI n = HomeKit.Text(slot, d.weaponName, 24f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name", true);
        HomeKit.TL(n.rectTransform, 74f, 0f, 420f, 34f);
        RectTransform badges = HomeKit.Badges(slot, HomeKinds.Weapon(d), 22f);
        HomeKit.TL(badges, 74f, 38f, 200f, 22f);
        bool guard = HomeKinds.IsGuard(w);
        float v = guard ? HomeKinds.WeaponGuard(w) : HomeKinds.WeaponFirePower(w);
        string diff = vs != null && HomeKinds.IsGuard(vs) == guard ? "　" + HomeKit.Diff(v - (guard ? HomeKinds.WeaponGuard(vs) : HomeKinds.WeaponFirePower(vs))) : "";
        Line(slot, 72f, guard ? "守り" : "火力", $"{v:0}{diff}");
        string orbitDiff = vs != null ? "　" + HomeKit.Diff(d.defaultRadius - vs.weaponData.defaultRadius, "", "0.0") : "";
        Line(slot, 102f, "軌道", $"{d.defaultRadius:0.0} → {d.altRadius:0.0}{orbitDiff}");
        float cycle = d.firingDuration + d.postFireDuration;
        string cycDiff = vs != null ? "　" + HomeKit.Diff(-(cycle - (vs.weaponData.firingDuration + vs.weaponData.postFireDuration)), "秒", "0.0") : "";
        Line(slot, 132f, "攻撃の間隔", $"{cycle:0.0}秒{cycDiff}");
    }

    void Line(Transform parent, float y, string k, string v)
    {
        TextMeshProUGUI kt = HomeKit.Text(parent, k, 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "K_" + k);
        HomeKit.TL(kt.rectTransform, 0f, y, 160f, 28f);
        TextMeshProUGUI vt = HomeKit.Text(parent, v, 22f, HomeKit.Ink, TextAlignmentOptions.MidlineRight, "V_" + k, true);
        HomeKit.TR(vt.rectTransform, 0f, y, 340f, 28f);
    }

    // ─── スキルの上の枠 ───
    void RefreshSkillTop()
    {
        if (costText == null) return;
        int used = HomeKinds.SkillCostUsed(), max = HomeKinds.SkillCostMax();
        if (focused is SkillInventoryItem f)
        {
            int after = used + f.skillData.skillCost;
            costText.text = $"{used} → <color=#{HomeKit.Hex(after > max ? HomeKit.Bad : HomeKit.Good)}>{after}</color> / {max}";
            HomeKit.SetMeter(costFill, max > 0 ? (float)after / max : 0f);
            costFill.color = after > max ? HomeKit.Bad : HomeKit.Sup;
        }
        else
        {
            costText.text = $"{used} / {max}";
            HomeKit.SetMeter(costFill, max > 0 ? (float)used / max : 0f);
            costFill.color = used > max ? HomeKit.Bad : HomeKit.Sup;
        }
        HomeKit.Clear(orderStrip);
        List<SkillInventoryItem> eq = new List<SkillInventoryItem>();
        foreach (SkillInventoryItem s in InventoryManager.Instance.SkillInventory) if (s.isEquipped && s.skillData != null) eq.Add(s);
        eq.Sort((x, y) => x.equipOrder.CompareTo(y.equipOrder));
        foreach (SkillInventoryItem s in eq)
        {
            bool auto = SkillSlotManager.IsAutoOrPassive(s.skillData);
            Image holder = HomeKit.Box(orderStrip, new Color(0f, 0f, 0f, 0f), "Card", true);
            HomeKit.Size(holder, auto ? 44f : 60f, 60f);
            RectTransform fr = HomeKit.IconFrame(holder.transform, s.skillData.iconSprite, s.skillData.rarity, auto ? 44f : 60f);
            HomeKit.Fill(fr, 0f, auto ? 8f : 0f, 0f, auto ? 8f : 0f);
            SkillCardDrag.Attach(holder.gameObject, s.uniqueId, (a, b) =>
            {
                if (InventoryManager.Instance.SwapSkillOrder(a, b)) Refresh();
            });
        }
        if (eq.Count == 0) { TextMeshProUGUI e = HomeKit.Text(orderStrip, "装備中のスキルが無い", 20f, HomeKit.Sub); HomeKit.Size(e, 400f, 60f); }
    }

    // ─── アクセサリの上の枠 ───
    void RefreshAccessoryTop()
    {
        if (profileList == null) return;
        HomeKit.Clear(profileList); HomeKit.Clear(accSlots);
        AccessoryInventoryItem b = baseItem as AccessoryInventoryItem, f = focused as AccessoryInventoryItem;
        float hp = HomeKinds.PlayerMaxHp(), mp = HomeKinds.PlayerMaxMp(), atk = HomeKinds.PlayerAttack(), def = HomeKinds.PlayerDefense(), crit = HomeKinds.PlayerCrit();
        float dHp = 0f, dMp = 0f, dAtk = 0f, dDef = 0f, dCrit = 0f;
        if (f != null)
        {
            bool full = SlotsFull();
            AccessoryInventoryItem swapOut = full ? b : null;
            Delta(f, 1f, ref dHp, ref dMp, ref dAtk, ref dDef, ref dCrit);
            if (swapOut != null) Delta(swapOut, -1f, ref dHp, ref dMp, ref dAtk, ref dDef, ref dCrit);
        }
        ProfileLine("体力", $"{hp:0}", dHp, "");
        ProfileLine("魔力", $"{mp:0}", dMp, "");
        ProfileLine("攻撃力", $"{atk:0}", dAtk, "");
        ProfileLine("防御（被ダメ）", HomeKinds.DefenseText(def), dDef, "");
        ProfileLine("会心", $"{crit * 100f:0}%", dCrit * 100f, "%");
        int n = 0, max = GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3;
        foreach (AccessoryInventoryItem a in InventoryManager.Instance.AccessoryInventory)
        {
            if (!a.isEquipped || a.accessoryData == null) continue;
            n++;
            AccessoryInventoryItem it = a;
            Image box = HomeKit.Box(accSlots, a == b ? HomeKit.CardOn : HomeKit.Card, "Slot", true);
            HomeKit.Size(box, -1f, 56f);
            if (a == b) HomeKit.Outline(box.transform, HomeKit.Gold, "Edge");
            Button bt = box.gameObject.AddComponent<Button>(); bt.targetGraphic = box; bt.transition = Selectable.Transition.None;
            bt.onClick.AddListener(() => { baseItem = it; Refresh(); });
            RectTransform ic = HomeKit.IconFrame(box.transform, a.accessoryData.iconSprite, a.accessoryData.rarity, 48f, a.level);
            HomeKit.TL(ic, 4f, 4f, 48f, 48f);
            TextMeshProUGUI t = HomeKit.Text(box.transform, a.accessoryData.accessoryName, 20f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name");
            HomeKit.Fill(t.rectTransform, 60f, 0f, 6f, 0f);
        }
        for (int i = n; i < max; i++)
        {
            Image e = HomeKit.Box(accSlots, new Color(0f, 0f, 0f, 0.1f), "Empty");
            HomeKit.Size(e, -1f, 56f);
            TextMeshProUGUI t = HomeKit.Text(e.transform, "空き", 20f, HomeKit.Sub, TextAlignmentOptions.Center, "T");
            HomeKit.Fill(t.rectTransform);
        }
    }

    static void Delta(AccessoryInventoryItem a, float sign, ref float hp, ref float mp, ref float atk, ref float def, ref float crit)
    {
        AccessoryLevelData lv = a.accessoryData.GetLevelData(a.level);
        if (lv != null) { hp += sign * lv.hpBonus; atk += sign * lv.attackBonus * ChapterClearBonus.AttackMultiplier; def += sign * lv.defenseBonus; }
        foreach (AccessoryUniqueEffect e in a.accessoryData.GetAllEffects(a.level))
        {
            if (e == null) continue;
            switch (e.effectType)
            {
                case AccessoryEffectType.HPUp: hp += sign * e.effectValue; break;
                case AccessoryEffectType.MaxMPUp: mp += sign * e.effectValue; break;
                case AccessoryEffectType.AttackUp: atk += sign * e.effectValue; break;
                case AccessoryEffectType.DefenseUp: def += sign * e.effectValue; break;
                case AccessoryEffectType.CriticalRateUp: crit += sign * e.effectValue; break;
            }
        }
    }

    void ProfileLine(string k, string v, float d, string unit)
    {
        string text = v;
        if (Mathf.Abs(d) > 0.001f) text += "　" + HomeKit.Diff(d, unit, "0");
        HomeKit.KV(profileList, k, text, null, 40f, 22f);
    }

    // 案内（チュートリアル）が探す：その物の行
    public RectTransform FindRow(object item)
    {
        foreach (HomeRow r in rows) if (r != null && r.Item == item && r.gameObject.activeInHierarchy) return (RectTransform)r.transform;
        return null;
    }

    public RectTransform FindRow(System.Func<object, bool> match)
    {
        foreach (HomeRow r in rows) if (r != null && r.Item != null && r.gameObject.activeInHierarchy && match(r.Item)) return (RectTransform)r.transform;
        return null;
    }
}
