using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public enum EquipmentTab { Weapon, Skill, Accessory }

public class EquipmentPanelUI : MonoBehaviour
{
    [Header("=== パネル ===")]
    public GameObject equipmentPanel;

    [Header("=== タブボタン ===")]
    public Button weaponTabButton;
    public Button skillTabButton;
    public Button accessoryTabButton;

    [Header("=== アイテム一覧 ===")]
    public Transform itemGridContent;
    public GameObject equipItemPrefab;

    [Header("=== スキル・アクセサリPrefab ===")]
    public GameObject skillEquipItemPrefab;

    [Header("=== スロット表示 ===")]
    public TextMeshProUGUI slotCountText;

    [Header("=== エラーメッセージ ===")]
    public GameObject errorPanel;
    public TextMeshProUGUI errorText;

    [Header("=== スキルコスト表示 ===")]
    public TextMeshProUGUI skillCostText;

    // 並べ替え・絞り込みの帯（コードで一覧の上に作る）
    private ItemSortBar sortBar;
    // ★ 2026-11-01 右上の枠：今装備している物（押すと外す）
    private EquippedListUI equippedList;
    // ★ 2026-11-03 左上の窓：スキルのタブではステージと同じ並びのスキル（SkillBarPreview）、ほかのタブでは武器が回る様子（WeaponPreview）
    private SkillBarPreview skillPreview;
    private WeaponPreview weaponPreview;
    private bool topFitted;

    private EquipmentTab currentTab = EquipmentTab.Weapon;
    private List<GameObject> itemUIList = new List<GameObject>();
    private ScrollRect scrollRect;
    private float savedScrollPos = 1f;

    // ★ 2026-11-04 「そうびを変える」はビルドを組む専用の画面（BuildScreen）。古い中身はその下に隠す
    public static bool UseBuildScreen = true;

    public void OpenPanel()
    {
        equipmentPanel.SetActive(true);
        if (UseBuildScreen) { BuildScreen.Open(this); return; }

        // ★ 古い紙の見た目に塗り直す（2026-10-22）。一覧を「閉じる」ボタンの上までにして重ならないように
        PaperSkin.Apply(equipmentPanel);
        RectTransform list = equipmentPanel.transform.Find("ItemScrollView") as RectTransform;
        if (list != null && list.anchoredPosition.y < 100f)
        {
            list.anchoredPosition = new Vector2(list.anchoredPosition.x, 130f);
            list.sizeDelta = new Vector2(list.sizeDelta.x, list.sizeDelta.y - 110f);
        }

        // ★ 上の左の枠：今の装備の武器が実際に回る様子のプレビュー（押すと軌道が変わる）
        RectTransform previewArea = equipmentPanel.transform.Find("TopArea/PreviewArea") as RectTransform;
        if (previewArea != null)
        {
            UITheme.MakePanel(previewArea.gameObject, UITheme.Window);
            weaponPreview = WeaponPreview.Attach(previewArea, 6f);
            skillPreview = SkillBarPreview.Attach(previewArea);
        }

        // ★ 2026-11-01 上の右の枠：今装備している物を、クイック装備と同じ札で並べる
        RectTransform slotArea = equipmentPanel.transform.Find("TopArea/QuickSlotArea") as RectTransform;
        if (slotArea != null && equippedList == null)
            equippedList = EquippedListUI.Attach(slotArea, this, slotCountText, skillCostText);

        // ★ 2026-11-01 左下の「ビルド」：今の装備を名前をつけて保存・呼び出し（BuildPanelUI）
        BuildPanelUI.AttachButton(equipmentPanel, () => SwitchTab(currentTab));
        Transform buildPanel = equipmentPanel.transform.Find("BuildPanel");
        if (buildPanel != null) buildPanel.gameObject.SetActive(false);

        if (scrollRect == null)
            scrollRect = itemGridContent
                .GetComponentInParent<ScrollRect>();

        savedScrollPos = 1f;
        // ★ 2026-10-29：タブは左から 武器 → スキル → アクセサリ
        if (weaponTabButton != null && skillTabButton != null && accessoryTabButton != null)
            TabOrder.Arrange(weaponTabButton.transform, skillTabButton.transform, accessoryTabButton.transform);
        SwitchTab(EquipmentTab.Weapon);
        if (!topFitted) StartCoroutine(FitTopArea());
    }

    // ★ 2026-11-01 上の枠（プレビュー・装備中）を、並べ替えの帯のすぐ上まで伸ばす（間が空いていた）
    System.Collections.IEnumerator FitTopArea()
    {
        yield return null;
        RectTransform top = equipmentPanel.transform.Find("TopArea") as RectTransform;
        RectTransform bar = equipmentPanel.transform.Find("ItemSortBar") as RectTransform;
        RectTransform parent = top != null ? top.parent as RectTransform : null;
        if (top == null || bar == null || parent == null) yield break;
        Canvas.ForceUpdateCanvases();
        Vector3[] t = new Vector3[4], b = new Vector3[4], p = new Vector3[4];
        top.GetWorldCorners(t); bar.GetWorldCorners(b); parent.GetWorldCorners(p);
        float scale = Mathf.Max(0.0001f, top.lossyScale.y);
        float inset = (p[1].y - t[1].y) / scale;
        float height = (t[1].y - b[1].y) / scale - 10f;
        if (height > top.rect.height) top.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, inset, height);
        topFitted = true;
        if (equippedList != null) equippedList.Refresh(currentTab);
    }

    public void ClosePanel()
    {
        equipmentPanel.SetActive(false);

        QuickEquipUI quickEquipUI =
            FindObjectOfType<QuickEquipUI>();
        if (quickEquipUI != null)
            quickEquipUI.RefreshList();
    }

    // ★ 2026-10-28：タブを開いた時に装備していた物（一覧の一番上に並べる）。
    //   装備を付け外ししても、タブを開き直すまで並びは変えない（押した札が動くと操作しにくい）
    readonly HashSet<object> pinnedAtOpen = new HashSet<object>();

    void RememberEquipped()
    {
        pinnedAtOpen.Clear();
        if (InventoryManager.Instance == null) return;
        foreach (InventoryItem i in InventoryManager.Instance.WeaponInventory) if (i != null && i.isEquipped) pinnedAtOpen.Add(i);
        foreach (SkillInventoryItem i in InventoryManager.Instance.SkillInventory) if (i != null && i.isEquipped) pinnedAtOpen.Add(i);
        foreach (AccessoryInventoryItem i in InventoryManager.Instance.AccessoryInventory) if (i != null && i.isEquipped) pinnedAtOpen.Add(i);
    }

    bool Pinned(object item) => pinnedAtOpen.Contains(item);

    public void SwitchTab(EquipmentTab tab)
    {
        if (tab != currentTab) OpenPopups.CloseDetails();   // ★ 2026-11-01 ほかのタブの詳細を開いたままにしない
        currentTab = tab;
        savedScrollPos = 1f;
        RememberEquipped();
        RefreshItemGrid();
        UpdateTabButtons();

        if (skillCostText != null)
            skillCostText.gameObject.SetActive(
                tab == EquipmentTab.Skill);

        // ★ 2026-11-03 左上の窓を切り替える
        if (weaponPreview != null) weaponPreview.gameObject.SetActive(tab != EquipmentTab.Skill);
        if (skillPreview != null) { skillPreview.gameObject.SetActive(tab == EquipmentTab.Skill); if (tab == EquipmentTab.Skill) skillPreview.Refresh(); }

        UpdateSlotDisplay();
    }

    // ★ 2026-11-03 右上の札のドラッグで、スキルの並び（ステージのカードの順）を入れ替える
    public void OnSwapSkillOrder(string idA, string idB)
    {
        if (InventoryManager.Instance == null) return;
        if (!InventoryManager.Instance.SwapSkillOrder(idA, idB)) return;
        if (equippedList != null) equippedList.Refresh(currentTab);
        if (skillPreview != null) skillPreview.Refresh();
    }

    public void OnWeaponTabButton()
        => SwitchTab(EquipmentTab.Weapon);
    public void OnSkillTabButton()
        => SwitchTab(EquipmentTab.Skill);
    public void OnAccessoryTabButton()
        => SwitchTab(EquipmentTab.Accessory);

    void RefreshItemGrid()
    {
        if (scrollRect != null)
            savedScrollPos =
                scrollRect.verticalNormalizedPosition;

        foreach (GameObject obj in itemUIList)
            Destroy(obj);
        itemUIList.Clear();

        if (InventoryManager.Instance == null) return;

        if (sortBar == null)
            sortBar = ItemSortBar.Attach(itemGridContent, RefreshItemGrid);

        switch (currentTab)
        {
            case EquipmentTab.Weapon:
                foreach (InventoryItem item in SortWeapons(
                    InventoryManager.Instance.WeaponInventory))
                {
                    if (equipItemPrefab == null) break;
                    GameObject ui = Instantiate(
                        equipItemPrefab, itemGridContent);
                    EquipItemUI itemUI =
                        ui.GetComponent<EquipItemUI>();
                    if (itemUI != null)
                        itemUI.Setup(item, this);
                    itemUIList.Add(ui);
                }
                break;

            case EquipmentTab.Skill:
                foreach (SkillInventoryItem item in SortSkills(
                    InventoryManager.Instance.SkillInventory))
                {
                    if (skillEquipItemPrefab == null) break;
                    GameObject ui = Instantiate(
                        skillEquipItemPrefab, itemGridContent);
                    SkillEquipItemUI itemUI =
                        ui.GetComponent<SkillEquipItemUI>();
                    if (itemUI != null)
                        itemUI.SetupSkill(item, this);
                    itemUIList.Add(ui);
                }
                break;

            case EquipmentTab.Accessory:
                foreach (AccessoryInventoryItem item in SortAccessories(
                    InventoryManager.Instance.AccessoryInventory))
                {
                    if (skillEquipItemPrefab == null) break;
                    GameObject ui = Instantiate(
                        skillEquipItemPrefab, itemGridContent);
                    SkillEquipItemUI itemUI =
                        ui.GetComponent<SkillEquipItemUI>();
                    if (itemUI != null)
                        itemUI.SetupAccessory(item, this);
                    itemUIList.Add(ui);
                }
                break;
        }

        UpdateSlotDisplay();

        if (currentTab == EquipmentTab.Skill)
            UpdateSkillCostDisplay();
        if (equippedList != null) equippedList.Refresh(currentTab);
        if (skillPreview != null && currentTab == EquipmentTab.Skill) skillPreview.Refresh();   // ★ 2026-11-03 付け外しで左上の窓も

        if (scrollRect != null)
            StartCoroutine(RestoreScrollPos());
    }

    // ─── 並べ替え・絞り込み（型ごとに取り出し方を渡す）───
    List<InventoryItem> SortWeapons(List<InventoryItem> source)
    {
        if (sortBar == null) return source;
        return sortBar.Apply(source,
            i => i.weaponData != null ? (int)i.weaponData.rarity : 0,
            i => i.level,
            i => i.isEquipped,
            i => Pinned(i));
    }

    List<SkillInventoryItem> SortSkills(List<SkillInventoryItem> source)
    {
        if (sortBar == null) return source;
        return sortBar.Apply(source,
            i => i.skillData != null ? i.skillData.rarity : 0,
            i => i.level,
            i => i.isEquipped,
            i => Pinned(i));
    }

    List<AccessoryInventoryItem> SortAccessories(
        List<AccessoryInventoryItem> source)
    {
        if (sortBar == null) return source;
        return sortBar.Apply(source,
            i => i.accessoryData != null ? i.accessoryData.rarity : 0,
            i => i.level,
            i => i.isEquipped,
            i => Pinned(i));
    }

    void UpdateSlotDisplay()
    {
        if (slotCountText == null) return;

        switch (currentTab)
        {
            case EquipmentTab.Weapon:
                int equippedWeapons = InventoryManager.Instance
                    .GetEquippedWeapons().Count;
                int maxSlots = GameManager.WeaponEquipSlots;
                slotCountText.text =
                    $"武器：{equippedWeapons}/{maxSlots}";
                break;

            case EquipmentTab.Skill:
                int equippedSkills = InventoryManager.Instance
                    .SkillInventory
                    .FindAll(i => i.isEquipped).Count;
                slotCountText.text = $"スキル：{equippedSkills}個";
                break;

            case EquipmentTab.Accessory:
                int equippedAcc = InventoryManager.Instance
                    .AccessoryInventory
                    .FindAll(i => i.isEquipped).Count;
                int maxAcc = GameManager.Instance != null
                    ? GameManager.Instance.maxAccessorySlots : 3;
                slotCountText.text =
                    $"アクセサリ：{equippedAcc}/{maxAcc}";
                break;
        }
    }

    void UpdateSkillCostDisplay()
    {
        if (skillCostText == null) return;
        if (InventoryManager.Instance == null) return;

        int current =
            InventoryManager.Instance.GetTotalEquippedSkillCost();
        int max = GameManager.SkillCostLimit;

        skillCostText.text = $"コスト：{current} / {max}";
        skillCostText.color = current >= max
            ? UITheme.Danger : UITheme.Text;
    }

    System.Collections.IEnumerator RestoreScrollPos()
    {
        yield return null;
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = savedScrollPos;
    }

    void UpdateTabButtons()
    {
        if (weaponTabButton != null)
            weaponTabButton.interactable =
                currentTab != EquipmentTab.Weapon;
        if (skillTabButton != null)
            skillTabButton.interactable =
                currentTab != EquipmentTab.Skill;
        if (accessoryTabButton != null)
            accessoryTabButton.interactable =
                currentTab != EquipmentTab.Accessory;
    }

    public void OnEquipItem(string itemId)
    {
        if (InventoryManager.Instance == null) return;

        bool success =
            InventoryManager.Instance.ToggleEquip(itemId);

        if (!success)
        {
            int equipped = InventoryManager.Instance
                .GetEquippedWeapons().Count;
            int max = GameManager.WeaponEquipSlots;
            ShowError($"武器スロットが満杯です！（{equipped}/{max}）");
        }
        else
        {
            InventoryManager.Instance.ApplyEquipmentToSlots();
        }

        RefreshItemGrid();
    }

    public void OnEquipSkill(string itemId)
    {
        if (InventoryManager.Instance == null) return;

        bool success =
            InventoryManager.Instance.ToggleSkillEquip(itemId);

        if (!success)
        {
            int current =
                InventoryManager.Instance
                    .GetTotalEquippedSkillCost();
            int max = GameManager.SkillCostLimit;
            ShowError($"コスト超過！（{current}/{max}）");
        }

        UpdateSkillCostDisplay();
        RefreshItemGrid();
    }

    public void OnEquipAccessory(string itemId)
    {
        if (InventoryManager.Instance == null) return;

        bool success =
            InventoryManager.Instance.ToggleAccessoryEquip(itemId);

        if (!success)
            ShowError("アクセサリはこれ以上装備できません！");

        RefreshItemGrid();
    }

    void ShowError(string message)
    {
        if (errorPanel == null) return;
        if (errorText != null) errorText.text = message;
        errorPanel.SetActive(true);
        Invoke(nameof(HideError), 2f);
    }

    void HideError()
    {
        if (errorPanel != null)
            errorPanel.SetActive(false);
    }
}