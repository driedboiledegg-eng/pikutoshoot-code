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
        if (bench != null && bench.HasTarget) bench.SetTarget(null);   // ★ 2026-11-12 別のタブへ行って戻ったら、選択は解除
        TabOrder.Arrange(upgradePanel.transform, this);   // ★ 2026-10-29：タブは左から 武器 → スキル → アクセサリ
        currentTab = StrengthenTab.Weapon;
        StyleTabs();
        RefreshItemList();

        if (decomposePanelUI != null)
            decomposePanelUI.SetParent(this);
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
            bench = UpgradeWorkbench.Attach(this, (RectTransform)list, 104f);
            if (bench != null && itemListContent != null)
            {
                ScrollRect sr = itemListContent.GetComponentInParent<ScrollRect>(true);
                if (sr != null)
                {
                    RectTransform r = (RectTransform)sr.transform;
                    r.offsetMax = new Vector2(r.offsetMax.x, -(104f + UpgradeWorkbench.Height + 8f));
                    r.offsetMin = new Vector2(r.offsetMin.x, Mathf.Max(r.offsetMin.y, ToolbarHeight + 16f));   // ★ 2026-11-12 下の帯の分だけ一覧を上げる
                }
                GridLayoutGroup g = itemListContent.GetComponent<GridLayoutGroup>();
                // ★ 横4列に。札を大きくしてアイコンを見やすく（以前は5列で小さかった）
                if (g != null) { g.cellSize = new Vector2(248f, 260f); g.constraintCount = 4; g.spacing = new Vector2(12f, 12f); }
            }
        }
        Transform title = list.Find("TitleText");
        if (title != null) title.gameObject.SetActive(false);   // 下のタブ「強化」で分かるので出さない
        // ★ 2026-11-12 下の帯：「枠のレベルアップ」「まとめて強化」「分解モード」を同じ大きさで横に並べる
        //   （以前は左下・右下に小さく浮いていて見つけにくかった。枠のレベルアップは古いホームには無かった）
        EnsureToolbar(list);
        RectTransform decompose = list.Find("DecomposeModeButton") as RectTransform;
        if (decompose != null)
        {
            decompose.SetParent(toolbar, false);
            // ★ 2026-11-15 分解はいちばん小さく（右の 2 割・背も低い）
            decompose.anchorMin = new Vector2(0.8f, 0f); decompose.anchorMax = new Vector2(1f, 0.72f);
            decompose.pivot = new Vector2(0.5f, 0.5f);
            decompose.offsetMin = new Vector2(6f, 0f); decompose.offsetMax = new Vector2(0f, 0f);
            decompose.SetAsLastSibling();
            if (decomposePanelUI != null)
            {
                decomposePanelUI.modeOnColor = new Color(1f, 0.6f, 0.55f);   // ON：赤み（紙の札に掛ける色）
                decomposePanelUI.modeOffColor = Color.white;
                if (decomposePanelUI.decomposeModeButtonText != null)
                {
                    decomposePanelUI.decomposeModeButtonText.fontSize = 22f;
                    decomposePanelUI.decomposeModeButtonText.enableAutoSizing = true;
                    decomposePanelUI.decomposeModeButtonText.fontSizeMin = 16f; decomposePanelUI.decomposeModeButtonText.fontSizeMax = 22f;
                }
            }
        }
        AddLevelUpButton();
        AddBulkUpgradeButton(list);
    }

    // ━━━ ★ 2026-11-12 下の帯 ━━━
    public const float ToolbarHeight = 110f;   // ★ 2026-11-15 84 → 110（枠のレベルアップを 2 行の大きな札に）
    RectTransform toolbar;
    Button levelUpButton;
    public RectTransform LevelUpButton => levelUpButton != null ? (RectTransform)levelUpButton.transform : null;   // チュートリアルが使う
    void EnsureToolbar(Transform list)
    {
        if (toolbar != null) return;
        toolbar = UITheme.NewRect("Toolbar", list);
        UITheme.PlaceBottomStretch(toolbar, 16f, 12f, ToolbarHeight);
        toolbar.SetAsLastSibling();
    }

    // minX・maxX・maxY：帯の中の場所（割合）。大事な物ほど広く・高くする（2026-11-15）
    static Button ToolbarButton(RectTransform toolbar, string name, string label, Color color, Color textColor, float minX, float maxX, float maxY, float size)
    {
        RectTransform rt = UITheme.NewRect(name, toolbar);
        rt.gameObject.AddComponent<Image>();
        Button b = rt.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = UITheme.NewText(rt, label, size, textColor, TextAlignmentOptions.Center, "Label");
        t.enableAutoSizing = true; t.fontSizeMin = 18f; t.fontSizeMax = size;
        UITheme.Stretch(t.rectTransform, 6f, 0f, 6f, 0f);
        UITheme.StyleButton(b, color, textColor, size, label);
        rt.anchorMin = new Vector2(minX, 0f); rt.anchorMax = new Vector2(maxX, maxY);
        rt.offsetMin = new Vector2(minX <= 0f ? 0f : 6f, 0f); rt.offsetMax = new Vector2(maxX >= 1f ? 0f : -6f, 0f);
        return b;
    }

    // ボタンの右上に乗せる小さな札（Kit/tag_pill。「上げられる」・件数）
    static RectTransform ToolbarBadge(Button on, string text)
    {
        RectTransform pill = DetailKit.Pill(on.transform, text, UITheme.Gold, UITheme.DarkText, 38f, 22f);
        LayoutElement le = pill.GetComponent<LayoutElement>();
        if (le != null) le.ignoreLayout = true;
        pill.anchorMin = pill.anchorMax = new Vector2(1f, 1f); pill.pivot = new Vector2(1f, 0.5f);
        pill.anchoredPosition = new Vector2(-6f, -4f);
        pill.gameObject.SetActive(false);
        return pill;
    }
    static void SetBadge(RectTransform pill, string text)
    {
        if (pill == null) return;
        bool on = !string.IsNullOrEmpty(text);
        pill.gameObject.SetActive(on);
        if (!on) return;
        TextMeshProUGUI t = pill.GetComponentInChildren<TextMeshProUGUI>(true);
        if (t == null) return;
        if (t.text != text)
        {
            t.text = text;
            pill.sizeDelta = new Vector2(Mathf.Max(t.GetPreferredValues(text).x + 44f, pill.sizeDelta.y * 1.4f), pill.sizeDelta.y);
        }
    }

    // ★ 2026-11-15 下の帯の文字と札を今の状態に合わせる（次の費用・上げられるか・まとめて強化できる数）
    TextMeshProUGUI levelUpSub;
    RectTransform levelUpBadge, bulkBadge;
    void RefreshToolbar()
    {
        SlotLevels.Kind k = (SlotLevels.Kind)(int)currentTab;
        if (levelUpSub != null)
        {
            int cost = SlotLevels.CheapestCost(k);
            levelUpSub.text = cost < 0 ? "入れた物が強くなる・今は上限" : $"入れた物が強くなる・次 {cost:N0} G";
        }
        SetBadge(levelUpBadge, SlotLevels.AnyCanLevelUp(k) ? "上げられる" : null);
        int n = BulkUpgrade.Plan(true, (int)currentTab).Count;
        SetBadge(bulkBadge, n > 0 ? n.ToString() : null);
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
            UIArt.Tab(tabs[i], on);
            Image bg = tabs[i].targetGraphic as Image;
            if (bg != null) bg.color = on ? Color.white : new Color(0.86f, 0.82f, 0.76f);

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

    // 「枠のレベルアップ」（SlotLevelDialog。金色で一番左）
    void AddLevelUpButton()
    {
        if (levelUpButton != null) return;
        // ★ 2026-11-15 いちばん大事なので、左半分の大きな赤い札（Kit/btn_primary）に。2 行（名前＋何が起きるか・次の費用）
        levelUpButton = ToolbarButton(toolbar, "SlotLevelButton", "枠のレベルアップ", UITheme.Accent, UITheme.LightText, 0f, 0.5f, 1f, 36f);
        TextMeshProUGUI main = levelUpButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (main != null)
        {
            main.fontStyle = FontStyles.Bold;
            main.rectTransform.anchorMin = new Vector2(0f, 0.42f); main.rectTransform.anchorMax = Vector2.one;
            main.rectTransform.offsetMin = new Vector2(10f, 0f); main.rectTransform.offsetMax = new Vector2(-10f, -8f);
        }
        levelUpSub = UITheme.NewText(levelUpButton.transform, "", 22f, UITheme.LightText, TextAlignmentOptions.Center, "Sub");
        levelUpSub.enableAutoSizing = true; levelUpSub.fontSizeMin = 14f; levelUpSub.fontSizeMax = 22f;
        levelUpSub.raycastTarget = false;
        levelUpSub.rectTransform.anchorMin = Vector2.zero; levelUpSub.rectTransform.anchorMax = new Vector2(1f, 0.42f);
        levelUpSub.rectTransform.offsetMin = new Vector2(10f, 12f); levelUpSub.rectTransform.offsetMax = new Vector2(-10f, 0f);
        levelUpBadge = ToolbarBadge(levelUpButton, "上げられる");
        levelUpButton.onClick.AddListener(() =>
        {
            if (IsDecomposing) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform root = canvas != null ? canvas.rootCanvas.transform : transform;
            SlotLevelDialog.Open(root, (int)currentTab, () => { QuickEquipUI.RefreshAll(); RefreshItemList(); });
        });
    }

    // ★ 2026-10-29：左下に「まとめて強化」（かけらを使わずに上げられる物を一覧で見せて、一斉に上げる）
    Button bulkButton;
    void AddBulkUpgradeButton(Transform list)
    {
        if (bulkButton != null) return;
        EnsureToolbar(list);
        bulkButton = ToolbarButton(toolbar, "BulkUpgradeButton", "まとめて強化", UITheme.PanelRaised, UITheme.Text, 0.5f, 0.8f, 0.86f, 28f);   // ★ 2026-11-15 中くらい
        bulkBadge = ToolbarBadge(bulkButton, "0");
        bulkButton.onClick.AddListener(() =>
        {
            if (IsDecomposing) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            Transform root = canvas != null ? canvas.rootCanvas.transform : transform;
            BulkUpgradeDialog.Open(root, (int)currentTab, () =>
            {
                if (bench != null && bench.HasTarget) bench.SetTarget(null);
                QuickEquipUI.RefreshAll();
                RefreshItemList();
            });
        });
    }

    // パネルを閉じる
    public void ClosePanel()
    {
        upgradePanel.SetActive(false);
    }

    // タブ切り替え
    public void OnWeaponTabButton()
    {
        currentTab = StrengthenTab.Weapon;
        StyleTabs();
        OnTabChanged();
        RefreshItemList();
    }

    public void OnSkillTabButton()
    {
        currentTab = StrengthenTab.Skill;
        StyleTabs();
        OnTabChanged();
        RefreshItemList();
    }

    public void OnAccessoryTabButton()
    {
        currentTab = StrengthenTab.Accessory;
        StyleTabs();
        OnTabChanged();
        RefreshItemList();
    }

    // リストを更新する
    //   ★ 2026-10-25：強化する物を選んでいる時は、材料にできる物だけを並べる。選んだ材料・分解に選んだ物は消さずに「選択中」で暗くする
    readonly Dictionary<object, RectTransform> cardOf = new Dictionary<object, RectTransform>();

    void RefreshItemList()
    {
        // ★ 2026-11-13 札を全部作り直すのをやめ、升だけ並べて見えた所から作る（札は使い回す）
        if (lazy == null) { lazy = LazyGrid.On(itemListContent); lazy.onRecycle = c => SetPickedMark(c, false); }
        lazy.Clear();
        cardOf.Clear();

        if (InventoryManager.Instance == null) return;
        if (bench != null) bench.Validate();

        if (sortBar == null)
            sortBar = ItemSortBar.Attach(itemListContent, RefreshItemList);
        RefreshToolbar();

        bool decomposing = IsDecomposing;
        bool choosing = !decomposing && bench != null && bench.HasTarget;

        switch (currentTab)
        {
            // ★ 2026-11-12 強化する物を選んでいる時：材料にできる物を先に、その下に「ほかの物」（押すとその物の強化へ）
            case StrengthenTab.Weapon:
                {
                    List<InventoryItem> others = new List<InventoryItem>();
                    foreach (InventoryItem item in SortWeapons(InventoryManager.Instance.WeaponInventory))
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
                    foreach (SkillInventoryItem item in SortSkills(InventoryManager.Instance.SkillInventory))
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
                    foreach (AccessoryInventoryItem item in SortAccessories(InventoryManager.Instance.AccessoryInventory))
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
            Image band = UITheme.NewPanel(cell, new Color(0.35f, 0.22f, 0.1f, 0.85f), "Band");
            band.raycastTarget = false;
            RectTransform br = band.rectTransform;
            br.anchorMin = new Vector2(0f, 0.5f); br.anchorMax = new Vector2(0f, 0.5f); br.pivot = new Vector2(0f, 0.5f);
            float cellW = g != null ? g.cellSize.x : 248f, sp = g != null ? g.spacing.x : 12f;
            br.anchoredPosition = Vector2.zero;
            br.sizeDelta = new Vector2(cellW * cols + sp * (cols - 1), 64f);
            TextMeshProUGUI t = UITheme.NewText(br, $"▼ {label}　<size=75%>押すと、その{label.Replace("ほかの", "")}の強化に切り替わる</size>", 28f, UITheme.LightText, TextAlignmentOptions.Center, "Label");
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
    TextMeshProUGUI decomposeSummary, decomposeNote;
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
        UITheme.PlaceTopStretch(decomposeArea, 30f, 104f + 60f, UpgradeWorkbench.Height - 120f);
        Image frame = decomposeArea.gameObject.AddComponent<Image>();
        Sprite wood = UIArt.Get("Kit/frame_wood");
        frame.sprite = wood != null ? wood : GeneratedSprites.RoundedRect;
        frame.type = Image.Type.Sliced;
        frame.pixelsPerUnitMultiplier = wood != null ? 0.25f : 1f;
        frame.color = wood != null ? Color.white : new Color(0.25f, 0.15f, 0.08f, 0.95f);

        TextMeshProUGUI title = UITheme.NewText(decomposeArea, "分解", 48f, UITheme.LightText, TextAlignmentOptions.Center, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(title.rectTransform, 40f, 40f, 64f);
        TextMeshProUGUI how = UITheme.NewText(decomposeArea, "下の一覧から、分解する物をタップで選ぶ（いくつでも）\nもう一度タップすると外れる", 26f,
            new Color(0.95f, 0.88f, 0.75f), TextAlignmentOptions.Center, "How");
        UITheme.PlaceTopStretch(how.rectTransform, 40f, 112f, 80f);
        decomposeSummary = UITheme.NewText(decomposeArea, "", 32f, UITheme.LightText, TextAlignmentOptions.Center, "Summary");
        decomposeSummary.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopStretch(decomposeSummary.rectTransform, 40f, 210f, 50f);
        decomposeNote = UITheme.NewText(decomposeArea, "", 24f, new Color(1f, 0.65f, 0.6f), TextAlignmentOptions.Center, "Note");
        UITheme.PlaceTopStretch(decomposeNote.rectTransform, 40f, 266f, 40f);

        RectTransform br = UITheme.NewRect("DecomposeButton", decomposeArea);
        br.gameObject.AddComponent<Image>();
        decomposeButton = br.gameObject.AddComponent<Button>();
        TextMeshProUGUI bt = UITheme.NewText(br, "分解する", 36f, Color.white, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(bt.rectTransform);
        UITheme.StyleButton(decomposeButton, UITheme.Danger, Color.white, 36f, "分解する");
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
        br.pivot = new Vector2(0.5f, 0f);
        br.anchoredPosition = new Vector2(0f, 50f);
        br.sizeDelta = new Vector2(340f, 96f);
        decomposeButton.onClick.AddListener(ShowDecomposeConfirm);

        // ★ 2026-11-15 一括分解：自動分解と同じ条件に合う物にまとめて印を付ける／条件を決める画面を開く
        SmallDecomposeButton("条件でまとめて選ぶ", -1f, SelectByRule);
        SmallDecomposeButton("条件を決める", 1f, () => AutoDecomposePanel.Open(transform));
        decomposeArea.gameObject.SetActive(false);
    }

    void SmallDecomposeButton(string label, float side, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform r = UITheme.NewRect(label, decomposeArea);
        r.gameObject.AddComponent<Image>();
        Button b = r.gameObject.AddComponent<Button>();
        TextMeshProUGUI t = UITheme.NewText(r, label, 26f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        t.enableAutoSizing = true; t.fontSizeMin = 16f; t.fontSizeMax = 26f;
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
            SayDecompose("まだ条件が決まっていません（「条件を決める」から）", true);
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
        decomposeSummary.text = decomposeSelection.Count == 0
            ? "まだ選んでいません"
            : $"{decomposeSelection.Count}個　→　ゴールド +{g:N0}　かけら +{sh}" + (eng > 0 ? $"　刻印のカケラ +{eng}" : "");
        if (decomposeButton != null) decomposeButton.interactable = decomposeSelection.Count > 0;
    }

    void SayDecompose(string text, bool bad)
    {
        if (decomposeNote == null) return;
        decomposeNote.text = text;
        decomposeNote.color = bad ? new Color(1f, 0.65f, 0.6f) : new Color(0.75f, 1f, 0.75f);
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
        Image dim = UITheme.NewPanel(parent, new Color(0.08f, 0.05f, 0.03f, 0.55f), "DecomposeConfirm", true);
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
        body.enableAutoSizing = true; body.fontSizeMin = 16f; body.fontSizeMax = 28f;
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