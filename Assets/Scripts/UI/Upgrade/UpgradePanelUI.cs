using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UpgradePanelUI : MonoBehaviour
{
    [Header("=== パネル ===")]
    public GameObject upgradePanel;

    [Header("=== 武器リスト ===")]
    public Transform itemListContent;
    public GameObject upgradeItemPrefab;

    [Header("=== スキル・アクセサリ ===")]
    public GameObject skillUpgradeItemPrefab;

    [Header("=== メッセージ ===")]
    public GameObject messagePanel;
    public TextMeshProUGUI messageText;

    [Header("=== 詳細パネル ===")]
    public WeaponDetailPanelUI detailPanelUI;

    [Header("=== アクセサリ詳細パネル ===")]
    public AccessoryDetailPanelUI accessoryDetailPanelUI;

    [Header("=== スキル詳細パネル ===")]
    public SkillDetailPanelUI skillDetailPanelUI;


    [Header("=== 分解パネル ===")]
    public DecomposePanelUI decomposePanelUI;

    // 現在のタブ
    public enum StrengthenTab { Weapon, Skill, Accessory }
    private StrengthenTab currentTab = StrengthenTab.Weapon;
    private UpgradeWorkbench bench;
    public UpgradeWorkbench Bench => bench;   // ★ 2026-10-29 強化のチュートリアルが使う

    // 並べ替え・絞り込みの帯（コードで一覧の上に作る）
    private ItemSortBar sortBar;

    private InventoryItem selectedWeaponItem = null;
    LazyGrid lazy;   // ★ 2026-11-13 見えている分だけ札を作る（武器が増えても重くならない）

    // パネルを開く
    public void OpenPanel()
    {
        upgradePanel.SetActive(true);
        FixLayout();
        TabOrder.Arrange(upgradePanel.transform, this);   // ★ 2026-10-29：タブは左から 武器 → スキル → アクセサリ
        // ★ 2026-11-26 装備の 3 枚：種類は 3 枚で同じ（EquipSheets.Kind）。「分解」の枚から来た時は分解にする
        currentTab = (StrengthenTab)Mathf.Clamp(EquipSheets.Kind, 0, 2);
        StyleTabs();
        if (decomposePanelUI != null) decomposePanelUI.SetParent(this);
        bool decompose = EquipSheets.TakeDecompose() && decomposePanelUI != null;
        if (decomposePanelUI != null) decomposePanelUI.SetMode(decompose);
        OnDecomposeModeChanged(decompose);   // 選択を解除して、一覧を作り直す
        // ★ 2026-12-08 装備の枚で選んでいた物を作業台に置く。無ければ、今鍛えられる物の一番上を置く
        object carry = EquipSheets.TakeCarry();
        if (!decompose) PlaceFirst(carry);
    }

    // ★ 2026-10-22：古い紙の見た目に塗り直し、上の帯に重なっていた見出し・分解ボタンを直す
    void FixLayout()
    {
        PaperSkin.Apply(upgradePanel);
        Transform list = upgradePanel.transform.Find("WeaponListPanel");
        if (list == null) list = upgradePanel.transform;
        // ★ 2026-10-23：上半分を作業台に、下半分を小さな札の一覧に（UpgradeWorkbench）
        if (bench == null)
        {
            bench = UpgradeWorkbench.Attach(this, (RectTransform)list, 104f + RowTop);
            if (bench != null && itemListContent != null)
            {
                ScrollRect sr = itemListContent.GetComponentInParent<ScrollRect>(true);
                if (sr != null)
                {
                    RectTransform r = (RectTransform)sr.transform;
                    r.offsetMax = new Vector2(r.offsetMax.x, -(104f + RowTop + UpgradeWorkbench.Height + 8f));
                }
                GridLayoutGroup g = itemListContent.GetComponent<GridLayoutGroup>();
                // ★ 横4列に。札を大きくしてアイコンを見やすく（以前は5列で小さかった）
                if (g != null)
                {
                    g.cellSize = new Vector2(248f, 260f); g.constraintCount = 4; g.spacing = new Vector2(12f, 12f);
                    // 選んだ札・装備中の札の外の線が、上と下で切れないように
                    g.padding.top = Mathf.Max(g.padding.top, 8);
                    g.padding.bottom = Mathf.Max(g.padding.bottom, 8);
                }
            }
        }
        Transform title = list.Find("TitleText");
        if (title != null) title.gameObject.SetActive(false);   // 下のタブ「強化」で分かるので出さない
        // ★ 2026-11-26 装備の 3 枚（docs/SCREEN_PLAN.md §10・§16）：下の帯（枠のレベルアップ・まとめて強化・分解モード）は無くした
        //   1 段目＝戻る＋装備／鍛える／分解（EquipSheets）、2 段目＝種類＋その枚だけのボタン（まとめて／条件）
        Transform oldMode = list.Find("DecomposeModeButton");
        if (oldMode != null) oldMode.gameObject.SetActive(false);
        if (sheetRow == null)
        {
            sheetRow = UITheme.NewRect("SheetRow", list);
            UITheme.PlaceTopStretch(sheetRow, 16f, 8f, EquipSheets.RowH);
            sideHolder = UITheme.NewRect("SideButton", list);
            sideHolder.anchorMin = sideHolder.anchorMax = new Vector2(1f, 1f); sideHolder.pivot = new Vector2(1f, 1f);
            sideHolder.anchoredPosition = new Vector2(-16f, -(RowTop + 6f)); sideHolder.sizeDelta = new Vector2(SideW, 88f);
            RectTransform tabBar = list.Find("TabButtons") as RectTransform;
            if (tabBar != null)
            {
                tabBar.anchorMin = new Vector2(0f, 1f); tabBar.anchorMax = new Vector2(1f, 1f); tabBar.pivot = new Vector2(0.5f, 1f);
                tabBar.offsetMin = new Vector2(12f, -(RowTop + 100f)); tabBar.offsetMax = new Vector2(-(SideW + 28f), -RowTop);
            }
        }
    }

    // ━━━ ★ 2026-11-26 上の 2 段（装備の 3 枚）━━━
    const float RowTop = EquipSheets.RowH + 16f;   // 1 段目の分だけ、種類のタブ・作業台・一覧を下げる
    const float SideW = 200f;
    RectTransform sheetRow, sideHolder;

    void RefreshTopRows()
    {
        if (sheetRow == null) return;
        bool dec = IsDecomposing;
        EquipSheets.BuildRow(sheetRow, dec ? 2 : 1, () => { if (HomeSceneManager.Instance != null) HomeSceneManager.Instance.SwitchTab(HomeTab.Expedition); }, out _, out _);
        HomeKit.Clear(sideHolder);
        Button side = HomeKit.Button(sideHolder, dec ? "条件" : "まとめて", HomeKit.Btn.Normal, dec ? (UnityEngine.Events.UnityAction)OpenRule : OpenBulk, 30f, dec ? "RuleButton" : "BulkUpgradeButton");
        HomeKit.Fill((RectTransform)side.transform);
        if (!dec)
        {
            int n = BulkUpgrade.Plan(true, (int)currentTab).Count;
            if (n > 0) EquipSheets.Mark(side.transform, n.ToString());
        }
        EquipSheets.Protect(sideHolder);
    }

    void OpenRule() => AutoDecomposePanel.Open(transform);

    // まとめて強化（かけらを使わずに上げられる物を一覧で見せて、一斉に上げる）
    void OpenBulk()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform root = canvas != null ? canvas.rootCanvas.transform : transform;
        BulkUpgradeDialog.Open(root, (int)currentTab, () =>
        {
            if (bench != null && bench.HasTarget) bench.SetTarget(null);
            QuickEquipUI.RefreshAll();
            RefreshItemList();
        });
    }

    // ━━━ ★ 2026-11-15 上のタブ（武器・スキル・アクセサリ）━━━
    //   選んでいるタブを大きく・濃く（Paper/tab_on）、ほかを小さく・うすく（Paper/tab_off）。左に種類の印を置く
    static readonly string[] TabMethods = { "OnWeaponTabButton", "OnSkillTabButton", "OnAccessoryTabButton" };
    static readonly string[] TabNames = { "武器", "スキル", "アクセサリ" };
    readonly Button[] tabs = new Button[3];
    void StyleTabs()
    {
        if (tabs[0] == null && upgradePanel != null)
            foreach (Button b in upgradePanel.GetComponentsInChildren<Button>(true))
                for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                {
                    if (b.onClick.GetPersistentTarget(i) != this) continue;
                    int k = System.Array.IndexOf(TabMethods, b.onClick.GetPersistentMethodName(i));
                    if (k >= 0 && tabs[k] == null) tabs[k] = b;
                }
        foreach (Button b in tabs) if (b == null) return;
        if (tabs[0].transform.parent != tabs[1].transform.parent || tabs[1].transform.parent != tabs[2].transform.parent) return;

        int sel = (int)currentTab;
        const float wide = 0.4f, narrow = 0.3f;
        float x = 0f;
        for (int i = 0; i < 3; i++)
        {
            bool on = i == sel;
            float w = on ? wide : narrow;
            RectTransform rt = (RectTransform)tabs[i].transform;
            rt.anchorMin = new Vector2(x, 0f); rt.anchorMax = new Vector2(x + w, on ? 1f : 0.8f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(4f, 0f); rt.offsetMax = new Vector2(-4f, 0f);
            x += w;

            if (tabs[i].GetComponent<PaperSkinned>() == null) tabs[i].gameObject.AddComponent<PaperSkinned>();
            UIArt.Tab(tabs[i], on);   // 選んだ札＝金の縁、ほか＝暗い縁

            Transform iconT = rt.Find("KindIcon");
            Image icon = iconT != null ? iconT.GetComponent<Image>() : null;
            if (icon == null)
            {
                icon = UIArt.Icon(rt, UIArt.KindIcon(i), "KindIcon");
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            }
            float size = on ? 56f : 40f;
            icon.rectTransform.sizeDelta = new Vector2(size, size);
            icon.rectTransform.anchoredPosition = new Vector2(on ? 22f : 16f, 0f);
            icon.color = on ? Color.white : new Color(1f, 1f, 1f, 0.7f);
            icon.gameObject.SetActive(icon.sprite != null);

            TextMeshProUGUI label = null;
            foreach (TextMeshProUGUI t in rt.GetComponentsInChildren<TextMeshProUGUI>(true)) { label = t; break; }
            if (label == null) continue;
            label.text = TabNames[i];
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMax = on ? 40f : 28f; label.fontSizeMin = 18f;
            label.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
            label.color = on ? UITheme.Text : UITheme.SubText;
            UITheme.Stretch(label.rectTransform, (icon.sprite != null ? size : 0f) + (on ? 30f : 22f), 0f, 14f, 0f);
        }
    }

    // パネルを閉じる
    public void ClosePanel()
    {
        upgradePanel.SetActive(false);
    }

    // タブ切り替え
    public void OnWeaponTabButton()
    {
        currentTab = StrengthenTab.Weapon; EquipSheets.Kind = (int)currentTab;
        StyleTabs();
        OnTabChanged();
        RefreshItemList();
        PlaceFirst(null);
    }

    public void OnSkillTabButton()
    {
        currentTab = StrengthenTab.Skill; EquipSheets.Kind = (int)currentTab;
        StyleTabs();
        OnTabChanged();
        RefreshItemList();
        PlaceFirst(null);
    }

    public void OnAccessoryTabButton()
    {
        currentTab = StrengthenTab.Accessory; EquipSheets.Kind = (int)currentTab;
        StyleTabs();
        OnTabChanged();
        RefreshItemList();
        PlaceFirst(null);
    }

    // リストを更新する
    //   ★ 2026-10-25：強化する物を選んでいる時は、材料にできる物だけを並べる。選んだ材料・分解に選んだ物は消さずに「選択中」で暗くする
    readonly Dictionary<object, RectTransform> cardOf = new Dictionary<object, RectTransform>();

    void RefreshItemList()
    {
        // ★ 2026-11-13 札を全部作り直すのをやめ、升だけ並べて見えた所から作る（札は使い回す）
        if (lazy == null) { lazy = LazyGrid.On(itemListContent); lazy.onRecycle = c => { SetPickedMark(c, false); SetReadyMark(c, false); }; }
        lazy.Clear();
        cardOf.Clear();

        if (InventoryManager.Instance == null) return;
        if (bench != null) bench.Validate();

        if (sortBar == null)
            sortBar = ItemSortBar.Attach(itemListContent, RefreshItemList);
        RefreshTopRows();

        bool decomposing = IsDecomposing;
        bool choosing = !decomposing && bench != null && bench.HasTarget;
        ready = decomposing ? new HashSet<object>() : ReadySet((int)currentTab);

        switch (currentTab)
        {
            // ★ 2026-11-12 強化する物を選んでいる時：材料にできる物を先に、その下に「ほかの物」（押すとその物の強化へ）
            case StrengthenTab.Weapon:
                {
                    List<InventoryItem> others = new List<InventoryItem>();
                    foreach (InventoryItem item in ReadyFirst(SortWeapons(InventoryManager.Instance.WeaponInventory)))
                    {
                        if (upgradeItemPrefab == null) break;
                        if (choosing && !bench.IsCandidate(item)) { if (!bench.IsOnBench(item)) others.Add(item); continue; }
                        AddWeaponCard(item, choosing);
                    }
                    if (others.Count > 0) { AddOthersHeader("ほかの武器"); foreach (InventoryItem o in others) AddWeaponCard(o, choosing); }
                }
                break;

            case StrengthenTab.Skill:
                {
                    List<SkillInventoryItem> others = new List<SkillInventoryItem>();
                    foreach (SkillInventoryItem item in ReadyFirst(SortSkills(InventoryManager.Instance.SkillInventory)))
                    {
                        if (skillUpgradeItemPrefab == null) break;
                        if (choosing && !bench.IsCandidate(item)) { if (!bench.IsOnBench(item)) others.Add(item); continue; }
                        AddSkillCard(item, choosing);
                    }
                    if (others.Count > 0) { AddOthersHeader("ほかのスキル"); foreach (SkillInventoryItem o in others) AddSkillCard(o, choosing); }
                }
                break;

            case StrengthenTab.Accessory:
                {
                    List<AccessoryInventoryItem> others = new List<AccessoryInventoryItem>();
                    foreach (AccessoryInventoryItem item in ReadyFirst(SortAccessories(InventoryManager.Instance.AccessoryInventory)))
                    {
                        if (skillUpgradeItemPrefab == null) break;
                        if (choosing && !bench.IsCandidate(item)) { if (!bench.IsOnBench(item)) others.Add(item); continue; }
                        AddAccessoryCard(item, choosing);
                    }
                    if (others.Count > 0) { AddOthersHeader("ほかのアクセサリ"); foreach (AccessoryInventoryItem o in others) AddAccessoryCard(o, choosing); }
                }
                break;
        }
        if (decomposing) RefreshDecomposeSummary();
    }

    void AddWeaponCard(InventoryItem item, bool choosing)
    {
        RectTransform slot = lazy.AddSlot(upgradeItemPrefab, ui => { UpgradeItemUI u = ui.GetComponent<UpgradeItemUI>(); if (u != null) u.Setup(item, this); }, "W");
        AddCard(item, slot, choosing);
    }
    void AddSkillCard(SkillInventoryItem item, bool choosing)
    {
        RectTransform slot = lazy.AddSlot(skillUpgradeItemPrefab, ui => { SkillEquipItemUI u = ui.GetComponent<SkillEquipItemUI>(); if (u != null) u.SetupSkillForUpgrade(item, this); }, "S");
        AddCard(item, slot, choosing);
    }
    void AddAccessoryCard(AccessoryInventoryItem item, bool choosing)
    {
        RectTransform slot = lazy.AddSlot(skillUpgradeItemPrefab, ui => { SkillEquipItemUI u = ui.GetComponent<SkillEquipItemUI>(); if (u != null) u.SetupAccessoryForUpgrade(item, this); }, "A");
        AddCard(item, slot, choosing);
    }

    // ★ 2026-11-12 「ほかの物」の見出し：行の残りを空の升で埋めてから、1行まるごとの帯を置く（押すとその物の強化へ、と添える）
    void AddOthersHeader(string label)
    {
        GridLayoutGroup g = itemListContent.GetComponent<GridLayoutGroup>();
        int cols = g != null ? Mathf.Max(1, g.constraintCount) : 4;
        while (lazy.SlotCount % cols != 0)
        {
            RectTransform spacer = UITheme.NewRect("Spacer", itemListContent);
            lazy.AddRaw(spacer.gameObject);
        }
        for (int i = 0; i < cols; i++)
        {
            RectTransform cell = UITheme.NewRect(i == 0 ? "OthersHeader" : "OthersHeaderPad", itemListContent);
            lazy.AddRaw(cell.gameObject);
            if (i != 0) continue;
            Image band = UITheme.NewPanel(cell, UITheme.FillRaised, "Band");
            band.raycastTarget = false;
            RectTransform br = band.rectTransform;
            br.anchorMin = new Vector2(0f, 0.5f); br.anchorMax = new Vector2(0f, 0.5f); br.pivot = new Vector2(0f, 0.5f);
            float cellW = g != null ? g.cellSize.x : 248f, sp = g != null ? g.spacing.x : 12f;
            br.anchoredPosition = Vector2.zero;
            br.sizeDelta = new Vector2(cellW * cols + sp * (cols - 1), 64f);
            TextMeshProUGUI t = UITheme.NewText(br, $"▼ {label}", 28f, UITheme.SubText, TextAlignmentOptions.Center, "Label");
            t.richText = true; t.raycastTarget = false;
            UITheme.Stretch(t.rectTransform, 12f, 0f, 12f, 0f);
        }
    }

    // ★ 2026-11-12 限界突破の後の詳細：武器は変わった所を緑で出した詳細。スキル・アクセサリはふつうの詳細
    //   2026-11-19：強化の直後に自動では開かない（変わった所だけの札 UpgradeChangeCard の「詳細」から開く）
    public void OpenDetailAfterUpgrade(object item, int fromLevel)
    {
        if (item is InventoryItem w && detailPanelUI != null) detailPanelUI.OpenDetail(w, this, false, fromLevel);
        else if (item != null) ItemDetailOverlay.Open(item, transform);
    }

    void AddCard(object item, RectTransform slot, bool choosing)
    {
        cardOf[item] = slot;   // 升（札がまだ無くても場所は分かる）
        bool picked = IsDecomposing ? decomposeSelection.Contains(item) : (choosing && bench.IsMaterial(item));
        if (picked) lazy.Apply(slot, ui => SetPickedMark(ui, true));
        else if (ready.Contains(item) && !(bench != null && bench.IsOnBench(item))) lazy.Apply(slot, ui => SetReadyMark(ui, true));
    }

    // ━━━ ★ 2026-12-08 今鍛えられる物（かけらを使わず、同じ物の重複とゴールドで 1 段上げられる物。同じ物では 1 つだけ）━━━
    //   一覧の先頭に並べ、札の右上に金槌の印。強化の画面を開いた時・種類を替えた時は、その一番上を作業台に置く
    HashSet<object> ready = new HashSet<object>();

    static HashSet<object> ReadySet(int kind)
    {
        HashSet<object> set = new HashSet<object>();
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        foreach (BulkUpgrade.Step st in BulkUpgrade.Plan(false, kind))
            if (st.target != null && Synthesis.GoldFor(st.fromLevel, st.rarity) <= gold) set.Add(st.target);
        return set;
    }

    List<T> ReadyFirst<T>(List<T> source) where T : class
    {
        if (ready.Count == 0) return source;
        List<T> list = new List<T>(source.Count);
        foreach (T o in source) if (ready.Contains(o)) list.Add(o);
        foreach (T o in source) if (!ready.Contains(o)) list.Add(o);
        return list;
    }

    // 作業台に最初に置く物：carry（装備の枚で選んでいた物）が今の種類なら、それ。無ければ今鍛えられる物の一番上
    void PlaceFirst(object carry)
    {
        if (bench == null || IsDecomposing || TutorialInputBlock.IsActive || InventoryManager.Instance == null) return;
        if (carry != null && KindIndex(carry) == (int)currentTab && Owned(carry)) { bench.SetTarget(carry); return; }
        if (bench.HasTarget) return;
        object first = null;
        switch (currentTab)
        {
            case StrengthenTab.Weapon: first = ReadyFirst(SortWeapons(InventoryManager.Instance.WeaponInventory)).Find(o => ready.Contains(o)); break;
            case StrengthenTab.Skill: first = ReadyFirst(SortSkills(InventoryManager.Instance.SkillInventory)).Find(o => ready.Contains(o)); break;
            case StrengthenTab.Accessory: first = ReadyFirst(SortAccessories(InventoryManager.Instance.AccessoryInventory)).Find(o => ready.Contains(o)); break;
        }
        if (first != null) bench.SetTarget(first);
    }

    static int KindIndex(object o) => o is InventoryItem ? 0 : o is SkillInventoryItem ? 1 : o is AccessoryInventoryItem ? 2 : -1;

    static bool Owned(object o)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return false;
        if (o is InventoryItem w) return inv.WeaponInventory.Contains(w);
        if (o is SkillInventoryItem s) return inv.SkillInventory.Contains(s);
        if (o is AccessoryInventoryItem a) return inv.AccessoryInventory.Contains(a);
        return false;
    }

    // 金槌の印（札の右上。暗い丸に金の金槌）
    static void SetReadyMark(GameObject card, bool on)
    {
        Transform old = card.transform.Find("ReadyMark");
        if (!on) { if (old != null) Destroy(old.gameObject); return; }
        if (old != null) return;
        Image dot = Pix.Box(card.transform, Pix.Shape.Solid, new Color(0.10f, 0.08f, 0.05f, 0.92f), "ReadyMark", false, true);
        RectTransform rt = dot.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-8f, -8f);
        rt.sizeDelta = new Vector2(60f, 60f);
        Image rim = Pix.Box(rt, Pix.Shape.OutlineThick, UITheme.Gold, "Rim", false, true);
        UITheme.Stretch(rim.rectTransform);
        Image ham = UIArt.Icon(rt, PixIcons.Get("hammer"), "Hammer");
        ham.color = UITheme.Gold;
        ham.raycastTarget = false;
        UITheme.Stretch(ham.rectTransform, 9f, 9f, 9f, 9f);
        dot.transform.SetAsLastSibling();
    }

    // 一覧の札の場所（作業台へ飛んでいく演出に使う）
    public RectTransform FindListCard(object item)
        => item != null && cardOf.TryGetValue(item, out RectTransform rt) ? (lazy != null ? lazy.RectOf(rt) : rt) : null;

    // 選んだ札：暗くして「選択中」
    static void SetPickedMark(GameObject card, bool on)
    {
        Transform old = card.transform.Find("PickedMark");
        if (!on) { if (old != null) Destroy(old.gameObject); return; }
        if (old != null) return;
        Image dim = UITheme.NewPanel(card.transform, new Color(0f, 0f, 0f, 0.6f), "PickedMark");
        dim.sprite = null; dim.type = Image.Type.Simple;
        dim.raycastTarget = false;
        UITheme.Stretch(dim.rectTransform);
        TextMeshProUGUI t = UITheme.NewText(dim.rectTransform, "選択中", 34f, UITheme.LightText, TextAlignmentOptions.Center, "Label");
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        UITheme.Stretch(t.rectTransform);
        dim.transform.SetAsLastSibling();
    }

    // ─── 並べ替え・絞り込み（型ごとに取り出し方を渡す）───
    List<InventoryItem> SortWeapons(List<InventoryItem> source)
    {
        if (sortBar == null) return source;
        return sortBar.Apply(source,
            i => i.weaponData != null ? (int)i.weaponData.rarity : 0,
            i => i.level,
            i => i.isEquipped);
    }

    List<SkillInventoryItem> SortSkills(List<SkillInventoryItem> source)
    {
        if (sortBar == null) return source;
        return sortBar.Apply(source,
            i => i.skillData != null ? i.skillData.rarity : 0,
            i => i.level,
            i => i.isEquipped);
    }

    List<AccessoryInventoryItem> SortAccessories(
        List<AccessoryInventoryItem> source)
    {
        if (sortBar == null) return source;
        return sortBar.Apply(source,
            i => i.accessoryData != null ? i.accessoryData.rarity : 0,
            i => i.level,
            i => i.isEquipped);
    }

    // 武器が選択された時 → 武器詳細画面を開く
    public void OnItemSelected(InventoryItem item)
    {
        if (IsDecomposing) { ToggleDecompose(item); return; }
        selectedWeaponItem = item;
        if (bench != null) { bench.Pick(item); return; }   // ★ 作業台へ（詳細は長押し）

        if (detailPanelUI != null)
            detailPanelUI.OpenDetail(item, this);
        else
            Debug.Log("detailPanelUIが未設定です！");
    }

    // ★ アクセサリが選択された時 → アクセサリ詳細画面を開く
    public void OnAccessorySelected(AccessoryInventoryItem item)
    {
        if (IsDecomposing) { ToggleDecompose(item); return; }
        if (bench != null) { bench.Pick(item); return; }
        if (accessoryDetailPanelUI != null)
            accessoryDetailPanelUI.OpenDetail(item, this);
        else
            Debug.Log("accessoryDetailPanelUIが未設定です！");
    }

    // ★ スキルが選択された時（今後スキル詳細画面を追加予定）
    public void OnSkillSelected(SkillInventoryItem item)
    {
        if (IsDecomposing) { ToggleDecompose(item); return; }
        if (bench != null) { bench.Pick(item); return; }
        if (skillDetailPanelUI != null)
            skillDetailPanelUI.OpenDetail(item, this);
        else
            Debug.Log("skillDetailPanelUIが未設定です！");
    }

    // ★ 2026-10-28：詳細の「合成する」から：強化タブへ移り、その物の種類のタブを開いて、作業台に置いた状態にする
    public static void OpenOnBench(object item)
    {
        if (item == null) return;
        if (!FeatureUnlock.IsOpen(FeatureUnlock.Feature.Strengthen))   // ★ 2026-10-29 強化がまだ開いていない
        {
            StoryUI.Ensure();
            StoryUI.Whisper(FeatureUnlock.LockedMessage(FeatureUnlock.Feature.Strengthen));
            return;
        }
        if (HomeSceneManager.Instance != null) HomeSceneManager.Instance.SwitchTab(HomeTab.Strengthen);   // 開いていた詳細も閉じる
        UpgradePanelUI up = FindObjectOfType<UpgradePanelUI>(true);
        if (up == null) return;
        if (up.upgradePanel != null && !up.upgradePanel.activeSelf) up.OpenPanel();
        if (item is SkillInventoryItem) up.OnSkillTabButton();
        else if (item is AccessoryInventoryItem) up.OnAccessoryTabButton();
        else up.OnWeaponTabButton();
        if (up.bench != null) up.bench.SetTarget(item);
    }

    // ★ 2026-11-01 作業台の「刻印」：その武器の詳細を、刻印の所まで送って開く
    public void OpenEngrave(InventoryItem item)
    {
        if (item == null || detailPanelUI == null) return;
        detailPanelUI.OpenDetail(item, this, true);
    }

    // ★ 2026-11-14 作業台の「紋」：そのスキルの詳細を、紋の所まで送って開く
    public void OpenEngraveSkill(SkillInventoryItem item)
    {
        if (item == null || skillDetailPanelUI == null) return;
        skillDetailPanelUI.OpenDetail(item, this, true);
    }

    // 詳細画面から戻ってきた時
    public void ShowListPanel()
    {
        upgradePanel.SetActive(true);
        RefreshItemList();
    }

    // 詳細画面での強化後にリストを更新
    public void RefreshListFromDetail()
    {
        RefreshItemList();
    }

    void OnTabChanged()
    {
        OpenPopups.CloseDetails();   // ★ 2026-11-01 ほかのタブの詳細を開いたままにしない
        decomposeSelection.Clear();
        if (bench != null && bench.HasTarget) bench.SetTarget(null);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 分解（2026-10-25 作り直し）：札をタップして複数選ぶ → 「分解する」 → 確かめる → 分解
    //   以前は1つ押すたびにシーンの確認の画面を出していて、「いいえ」の後に画面が真っ白になって戻れなかった
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    readonly HashSet<object> decomposeSelection = new HashSet<object>();
    RectTransform decomposeArea;
    TextMeshProUGUI decomposeSummary, decomposeNote, decomposeCount;
    RectTransform decomposeStrip;
    Image decomposeEmpty;
    TextMeshProUGUI gainGold, gainShard, gainEngrave;

    // 手に入る物の札（絵＋大きな数字）
    static TextMeshProUGUI GainChip(Transform parent, string icon, Color color)
    {
        Image chip = HomeKit.Plate(parent, Pix.Shape.Well, UITheme.PanelSunken, "Gain_" + icon);
        HomeKit.Size(chip, 0f, -1f, 1f);
        Image ic = HomeKit.Picture(chip.transform, PixIcons.Get(icon), "Icon");
        RectTransform ir = ic.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f); ir.pivot = new Vector2(0f, 0.5f);
        ir.anchoredPosition = new Vector2(14f, 0f); ir.sizeDelta = new Vector2(52f, 52f);
        TextMeshProUGUI t = HomeKit.Text(chip.transform, "+0", 38f, color, TextAlignmentOptions.Right, "Value", true);
        HomeKit.Fill(t.rectTransform, 72f, 0f, 16f, 0f);
        t.enableAutoSizing = true; t.fontSizeMin = 22f; t.fontSizeMax = 38f;
        return t;
    }
    Button decomposeButton;
    GameObject decomposeConfirm;

    bool IsDecomposing => decomposePanelUI != null && decomposePanelUI.isDecomposeMode;

    // 分解モードのオン・オフ（DecomposePanelUI のボタンから）
    public void OnDecomposeModeChanged(bool on)
    {
        decomposeSelection.Clear();
        if (bench != null)
        {
            if (bench.HasTarget) bench.SetTarget(null);
            bench.SetVisible(!on);
        }
        EnsureDecomposeArea();
        if (decomposeArea != null) decomposeArea.gameObject.SetActive(on);
        if (decomposeConfirm != null) Destroy(decomposeConfirm);
        RefreshItemList();
    }

    void ToggleDecompose(object item)
    {
        if (item == null) return;
        if (decomposeSelection.Contains(item)) decomposeSelection.Remove(item);
        else
        {
            string why = CannotDecompose(item);
            if (why != null) { SayDecompose(why, true); return; }
            decomposeSelection.Add(item);
        }
        RefreshItemList();
    }

    static string CannotDecompose(object item)
    {
        bool eq = false, fav = false, lk = false;
        if (item is InventoryItem w) { eq = w.isEquipped; fav = w.isFavorite; lk = w.isLocked; }
        else if (item is SkillInventoryItem s) { eq = s.isEquipped; fav = s.isFavorite; lk = s.isLocked; }
        else if (item is AccessoryInventoryItem a) { eq = a.isEquipped; fav = a.isFavorite; lk = a.isLocked; }
        if (eq) return "装備中の物は分解できません";
        if (fav) return "お気に入りの物は分解できません";
        if (lk) return "ロック中の物は分解できません";
        return null;
    }

    static int LevelOfItem(object item) => Synthesis.Describe(item).level;
    static int DecomposeGold(int level) => level switch { 1 => 50, 2 => 120, 3 => 250, 4 => 450, 5 => 700, _ => 50 };
    static int DecomposeShards(int level) => level switch { 1 => 1, 2 => 3, 3 => 6, 4 => 10, 5 => 15, _ => 1 };

    (int gold, int shards) SelectionRewards()
    {
        int g = 0, sh = 0;
        foreach (object o in decomposeSelection) { int lv = LevelOfItem(o); g += DecomposeGold(lv); sh += DecomposeShards(lv); }
        return (g, sh);
    }

    void EnsureDecomposeArea()
    {
        if (decomposeArea != null || upgradePanel == null) return;
        Transform list = upgradePanel.transform.Find("WeaponListPanel");
        if (list == null) list = upgradePanel.transform;
        decomposeArea = UITheme.NewRect("DecomposeArea", list);
        // 作業台と同じ所に同じ大きさの板（2026-11-27 絵をやめてコードの板に）
        UITheme.PlaceTopStretch(decomposeArea, 16f, 104f + RowTop + 4f, UpgradeWorkbench.Height - 52f);
        Image frame = decomposeArea.gameObject.AddComponent<Image>();
        Pix.Apply(frame, Pix.Shape.Frame, UITheme.Panel);
        PixFit.Add(frame);

        // ★ 2026-11-28 並べ直し（UI の作り直し ②-10）：前は「選択中 0個」の字だけが真ん中にあり、何を選んだか見えなかった。
        //   上から ① 選んだ物（絵が横に並ぶ・数）→ ② 手に入る物（ゴールド・かけら・刻印のカケラを大きな数字で）→ ③「条件で選ぶ」「分解する」
        const float pad = 24f;
        decomposeSummary = HomeKit.Text(decomposeArea, "選んだ物", 28f, UITheme.SubText, TextAlignmentOptions.Left, "Head", true);
        HomeKit.Top(decomposeSummary.rectTransform, 18f, 44f, pad + 4f, pad);
        decomposeCount = HomeKit.Text(decomposeArea, "0", 34f, UITheme.Text, TextAlignmentOptions.Right, "Count", true);
        HomeKit.Top(decomposeCount.rectTransform, 18f, 44f, pad, pad + 4f);

        Image strip = HomeKit.Plate(decomposeArea, Pix.Shape.Well, UITheme.PanelSunken, "Picked");
        HomeKit.Top(strip.rectTransform, 66f, 140f, pad, pad);
        ScrollRect sr = strip.gameObject.AddComponent<ScrollRect>();
        RectTransform vp = HomeKit.Rect(strip.transform, "Viewport");
        HomeKit.Fill(vp, 10f, 10f, 10f, 10f);
        vp.gameObject.AddComponent<RectMask2D>();
        Image vi = vp.gameObject.AddComponent<Image>(); vi.color = new Color(0f, 0f, 0f, 0f);
        decomposeStrip = HomeKit.HRow(vp, 120f, 8f, TextAnchor.MiddleLeft, 0, 0, "Icons");
        decomposeStrip.anchorMin = new Vector2(0f, 0f); decomposeStrip.anchorMax = new Vector2(0f, 1f); decomposeStrip.pivot = new Vector2(0f, 0.5f);
        decomposeStrip.offsetMin = decomposeStrip.offsetMax = Vector2.zero;
        decomposeStrip.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.viewport = vp; sr.content = decomposeStrip; sr.horizontal = true; sr.vertical = false;
        sr.movementType = ScrollRect.MovementType.Clamped;
        decomposeEmpty = HomeKit.Picture(strip.transform, PixIcons.Get("down"), "Down");
        decomposeEmpty.color = new Color(UITheme.Gold.r, UITheme.Gold.g, UITheme.Gold.b, 0.6f);
        HomeKit.Center(decomposeEmpty.rectTransform, 56f, 56f);

        // ② 手に入る物（3 つの札）
        RectTransform gains = HomeKit.HRow(decomposeArea, 96f, 12f, TextAnchor.MiddleLeft, 0, 0, "Gains");
        HomeKit.Top(gains, 222f, 96f, pad, pad);
        gains.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
        gainGold = GainChip(gains, "coin", UITheme.Gold);
        gainShard = GainChip(gains, "shard", new Color(0.55f, 0.85f, 1f));
        gainEngrave = GainChip(gains, "socket", new Color(0.85f, 0.7f, 1f));

        decomposeNote = HomeKit.Text(decomposeArea, "", 26f, UITheme.Danger, TextAlignmentOptions.Center, "Note");
        HomeKit.Top(decomposeNote.rectTransform, 326f, 40f, pad, pad);

        // ③ ボタン（左＝条件で選ぶ、右＝分解する）
        RectTransform br = UITheme.NewRect("DecomposeButton", decomposeArea);
        br.gameObject.AddComponent<Image>();
        decomposeButton = br.gameObject.AddComponent<Button>();
        TextMeshProUGUI bt = UITheme.NewText(br, "分解する", 36f, Color.white, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(bt.rectTransform);
        UITheme.StyleButton(decomposeButton, UITheme.Danger, Color.white, 36f, "分解する");
        br.anchorMin = new Vector2(0.4f, 0f); br.anchorMax = new Vector2(1f, 0f); br.pivot = new Vector2(0.5f, 0f);
        br.offsetMin = new Vector2(6f, 24f); br.offsetMax = new Vector2(-pad, 24f + 92f);
        decomposeButton.onClick.AddListener(ShowDecomposeConfirm);

        // ★ 2026-11-15 一括分解：自動分解と同じ条件に合う物にまとめて印を付ける（条件を決める画面は 2 段目の「条件」から）
        Button rule = HomeKit.Button(decomposeArea, "条件で選ぶ", HomeKit.Btn.Normal, SelectByRule, 30f, "条件で選ぶ");
        RectTransform rr = (RectTransform)rule.transform;
        rr.anchorMin = new Vector2(0f, 0f); rr.anchorMax = new Vector2(0.4f, 0f); rr.pivot = new Vector2(0.5f, 0f);
        rr.offsetMin = new Vector2(pad, 24f); rr.offsetMax = new Vector2(-6f, 24f + 92f);
        decomposeArea.gameObject.SetActive(false);
    }

    void SmallDecomposeButton(string label, float side, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform r = UITheme.NewRect(label, decomposeArea);
        r.gameObject.AddComponent<Image>();
        Button b = r.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = UITheme.NewText(r, label, 26f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        t.enableAutoSizing = true; t.fontSizeMin = 16f; t.fontSizeMax = UITheme.Readable(26f);
        UITheme.Stretch(t.rectTransform, 8f, 0f, 8f, 0f);
        UITheme.StyleButton(b, UITheme.PanelRaised, UITheme.Text, 26f, label);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.pivot = new Vector2(side < 0f ? 1f : 0f, 0f);
        r.anchoredPosition = new Vector2(side * 190f, 62f);
        r.sizeDelta = new Vector2(250f, 72f);
        b.onClick.AddListener(onClick);
    }

    // 条件（AutoDecompose）に合う物を、持ち物の全部から選ぶ。選んだ後で、残したい物はタップで外せる
    void SelectByRule()
    {
        if (AutoDecompose.NothingChosen)
        {
            SayDecompose("条件が未設定", true);
            return;
        }
        Engravings.LearnOwned();
        SkillEngravings.LearnOwned();
        List<object> hit = AutoDecompose.Plan(null);
        decomposeSelection.Clear();
        foreach (object o in hit) if (CannotDecompose(o) == null) decomposeSelection.Add(o);
        RefreshItemList();
        SayDecompose(decomposeSelection.Count > 0 ? $"条件に合う {decomposeSelection.Count}個を選んだ（タップで外せる）" : "条件に合う物はありません", decomposeSelection.Count == 0);
    }

    void RefreshDecomposeSummary()
    {
        if (decomposeSummary == null) return;
        var (g, sh) = SelectionRewards();
        int eng = 0;   // ★ 2026-11-01 刻印のカケラの数
        foreach (object o in decomposeSelection)
            if (o is InventoryItem w && w.engravings != null) foreach (UniqueEffect e in w.engravings) if (e != null) eng++;
        decomposeCount.text = decomposeSelection.Count.ToString();
        gainGold.text = "+" + g.ToString("N0");
        gainShard.text = "+" + sh;
        gainEngrave.text = "+" + eng;
        gainGold.alpha = g > 0 ? 1f : 0.4f; gainShard.alpha = sh > 0 ? 1f : 0.4f; gainEngrave.alpha = eng > 0 ? 1f : 0.4f;
        // 選んだ物の絵（多ければ横に送れる）
        HomeKit.Clear(decomposeStrip);
        decomposeEmpty.gameObject.SetActive(decomposeSelection.Count == 0);
        foreach (object o in decomposeSelection)
        {
            var d = Synthesis.Describe(o);
            RectTransform f = HomeKit.IconFrame(decomposeStrip, d.icon, d.rarity, 116f, d.level, "Pick");
            HomeKit.Size(f, 116f, 116f);
        }
        if (decomposeButton != null) decomposeButton.interactable = decomposeSelection.Count > 0;
    }

    void SayDecompose(string text, bool bad)
    {
        if (decomposeNote == null) return;
        decomposeNote.text = text;
        decomposeNote.color = bad ? UITheme.Danger : UITheme.Good;
        CancelInvoke(nameof(ClearDecomposeNote));
        Invoke(nameof(ClearDecomposeNote), 2.5f);
    }

    void ClearDecomposeNote() { if (decomposeNote != null) decomposeNote.text = ""; }

    void ShowDecomposeConfirm()
    {
        if (decomposeSelection.Count == 0) return;
        if (decomposeConfirm != null) Destroy(decomposeConfirm);
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform parent = canvas != null ? canvas.rootCanvas.transform : transform;
        Image dim = UITheme.NewPanel(parent, HomeKit.Dim, "DecomposeConfirm", true);
        dim.sprite = null; dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);
        decomposeConfirm = dim.gameObject;

        Image box = UITheme.NewPanel(dim.rectTransform, UITheme.Panel, "Box", true);
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(820f, 600f);
        TextMeshProUGUI t = UITheme.NewText(br, $"{decomposeSelection.Count}個を分解しますか？", 38f, UITheme.Danger, TextAlignmentOptions.Center, "Title");
        UITheme.PlaceTopStretch(t.rectTransform, 30f, 40f, 56f);
        List<string> names = new List<string>();
        foreach (object o in decomposeSelection) { var d = Synthesis.Describe(o); names.Add($"Lv{d.level} {d.name}"); }
        var (g, sh) = SelectionRewards();
        TextMeshProUGUI body = UITheme.NewText(br, string.Join("、", names) + $"\n\nゴールド +{g:N0}　かけら +{sh}\n分解した物は戻りません。",
            28f, UITheme.Text, TextAlignmentOptions.Center, "Body");
        body.enableAutoSizing = true; body.fontSizeMin = 16f; body.fontSizeMax = UITheme.Readable(28f);
        UITheme.Stretch(body.rectTransform, 40f, 120f, 40f, 130f);

        Button no = UpgradeWorkbench.DialogButton(br, "やめる", UITheme.PanelRaised, 0.06f);
        no.onClick.AddListener(() => { Destroy(decomposeConfirm); decomposeConfirm = null; });
        Button yes = UpgradeWorkbench.DialogButton(br, "分解する", UITheme.Danger, 0.54f);
        yes.onClick.AddListener(() => { Destroy(decomposeConfirm); decomposeConfirm = null; DoDecompose(); });
    }

    void DoDecompose()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return;
        Sound.Play(Sound.UiDecompose);   // ★ 2026-10-26
        var (g, sh) = SelectionRewards();
        int done = 0;
        Dictionary<UniqueEffectType, int> frag = new Dictionary<UniqueEffectType, int>();   // ★ 2026-11-01 刻印のカケラ
        foreach (object o in new List<object>(decomposeSelection))
        {
            if (CannotDecompose(o) != null) continue;
            if (o is InventoryItem w)
            {
                if (inv.WeaponInventory.Remove(w))
                {
                    done++;
                    foreach (var kv in Engravings.Salvage(w)) frag[kv.Key] = (frag.TryGetValue(kv.Key, out int n) ? n : 0) + kv.Value;
                }
            }
            else if (o is SkillInventoryItem s) { if (inv.SkillInventory.Remove(s)) { done++; SkillEngravings.Salvage(s); } }   // ★ 2026-11-13 紋のカケラ
            else if (o is AccessoryInventoryItem a) { if (inv.AccessoryInventory.Remove(a)) done++; }
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddGold(g);
            GameManager.Instance.skillPoints += sh;
        }
        decomposeSelection.Clear();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        QuickEquipUI.RefreshAll();
        RefreshItemList();
        string fragText = Engravings.SalvageText(frag);
        SayDecompose($"{done}個を分解した　ゴールド +{g:N0}　かけら +{sh}" + (fragText.Length > 0 ? "　" + fragText : ""), false);
    }

    void ShowMessage(string msg)
    {
        if (messagePanel == null) return;
        if (messageText != null) messageText.text = msg;
        messagePanel.SetActive(true);
        Invoke(nameof(HideMessage), 2f);
    }

    void HideMessage()
    {
        if (messagePanel != null)
            messagePanel.SetActive(false);
    }
}