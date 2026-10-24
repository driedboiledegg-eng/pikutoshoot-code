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

    // 並べ替え・絞り込みの帯（コードで一覧の上に作る）
    private ItemSortBar sortBar;

    private InventoryItem selectedWeaponItem = null;
    private List<GameObject> listUIItems = new List<GameObject>();

    // パネルを開く
    public void OpenPanel()
    {
        upgradePanel.SetActive(true);
        FixLayout();
        currentTab = StrengthenTab.Weapon;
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
                }
                GridLayoutGroup g = itemListContent.GetComponent<GridLayoutGroup>();
                // ★ 横4列に。札を大きくしてアイコンを見やすく（以前は5列で小さかった）
                if (g != null) { g.cellSize = new Vector2(248f, 260f); g.constraintCount = 4; g.spacing = new Vector2(12f, 12f); }
            }
        }
        Transform title = list.Find("TitleText");
        if (title != null) title.gameObject.SetActive(false);   // 下のタブ「強化」で分かるので出さない
        RectTransform decompose = list.Find("DecomposeModeButton") as RectTransform;
        if (decompose != null)
        {
            // 右下に浮かぶボタンにする
            decompose.anchorMin = decompose.anchorMax = new Vector2(1f, 0f);
            decompose.pivot = new Vector2(1f, 0f);
            decompose.anchoredPosition = new Vector2(-24f, 24f);
            decompose.sizeDelta = new Vector2(220f, 72f);
            decompose.SetAsLastSibling();
            if (decomposePanelUI != null)
            {
                decomposePanelUI.modeOnColor = new Color(1f, 0.6f, 0.55f);   // ON：赤み（紙の札に掛ける色）
                decomposePanelUI.modeOffColor = Color.white;
            }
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
        currentTab = StrengthenTab.Weapon;
        RefreshItemList();
    }

    public void OnSkillTabButton()
    {
        currentTab = StrengthenTab.Skill;
        RefreshItemList();
    }

    public void OnAccessoryTabButton()
    {
        currentTab = StrengthenTab.Accessory;
        RefreshItemList();
    }

    // リストを更新する
    void RefreshItemList()
    {
        foreach (GameObject obj in listUIItems)
            Destroy(obj);
        listUIItems.Clear();

        if (InventoryManager.Instance == null) return;
        if (bench != null) bench.Validate();

        if (sortBar == null)
            sortBar = ItemSortBar.Attach(itemListContent, RefreshItemList);

        switch (currentTab)
        {
            case StrengthenTab.Weapon:
                foreach (InventoryItem item in SortWeapons(
                    InventoryManager.Instance.WeaponInventory))
                {
                    if (upgradeItemPrefab == null) break;
                    if (bench != null && bench.IsOnBench(item)) continue;   // 作業台の上の物は一覧に出さない
                    GameObject ui = Instantiate(
                        upgradeItemPrefab, itemListContent);
                    UpgradeItemUI itemUI =
                        ui.GetComponent<UpgradeItemUI>();
                    if (itemUI != null)
                        itemUI.Setup(item, this);
                    listUIItems.Add(ui);
                }
                break;

            case StrengthenTab.Skill:
                foreach (SkillInventoryItem item in SortSkills(
                    InventoryManager.Instance.SkillInventory))
                {
                    if (skillUpgradeItemPrefab == null) break;
                    if (bench != null && bench.IsOnBench(item)) continue;
                    GameObject ui = Instantiate(
                        skillUpgradeItemPrefab, itemListContent);
                    SkillEquipItemUI itemUI =
                        ui.GetComponent<SkillEquipItemUI>();
                    if (itemUI != null)
                        // ★ 強化画面用のSetupを呼ぶ
                        itemUI.SetupSkillForUpgrade(item, this);
                    listUIItems.Add(ui);
                }
                break;

            case StrengthenTab.Accessory:
                foreach (AccessoryInventoryItem item in SortAccessories(
                    InventoryManager.Instance.AccessoryInventory))
                {
                    if (skillUpgradeItemPrefab == null) break;
                    if (bench != null && bench.IsOnBench(item)) continue;
                    GameObject ui = Instantiate(
                        skillUpgradeItemPrefab, itemListContent);
                    SkillEquipItemUI itemUI =
                        ui.GetComponent<SkillEquipItemUI>();
                    if (itemUI != null)
                        // ★ 強化画面用のSetupを呼ぶ
                        itemUI.SetupAccessoryForUpgrade(item, this);
                    listUIItems.Add(ui);
                }
                break;
        }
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
        if (bench != null) { bench.Pick(item); return; }
        if (accessoryDetailPanelUI != null)
            accessoryDetailPanelUI.OpenDetail(item, this);
        else
            Debug.Log("accessoryDetailPanelUIが未設定です！");
    }

    // ★ スキルが選択された時（今後スキル詳細画面を追加予定）
    public void OnSkillSelected(SkillInventoryItem item)
    {
        if (bench != null) { bench.Pick(item); return; }
        if (skillDetailPanelUI != null)
            skillDetailPanelUI.OpenDetail(item, this);
        else
            Debug.Log("skillDetailPanelUIが未設定です！");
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