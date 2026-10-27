using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class QuickEquipUI : MonoBehaviour
{
    [Header("=== スクロールビューのContent ===")]
    public Transform itemListContent;

    [Header("=== Prefab ===")]
    public GameObject quickEquipItemPrefab;
    public GameObject skillEquipItemPrefab;

    [Header("=== スロット上限表示 ===")]
    public TextMeshProUGUI slotCountText;

    [Header("=== エラーメッセージ ===")]
    public GameObject errorMessagePanel;
    public TextMeshProUGUI errorMessageText;
    public float errorDisplayTime = 2f;

    // 現在のタブ
    public enum QuickEquipTab { Weapon, Skill, Accessory }
    private QuickEquipTab currentTab = QuickEquipTab.Weapon;

    // 選択中のタブ（今どのタブを見ているかを見た目に出すため）
    public QuickEquipTab CurrentTab => currentTab;

    private List<GameObject> itemUIList = new List<GameObject>();
    private List<string> displayedItemIds = new List<string>();

    private ScrollRect scrollRect;
    private float savedScrollPos = 1f;

    void Start()
    {
        RefreshList();
    }

    // タブ切り替え
    public void OnWeaponTabButton()
    {
        currentTab = QuickEquipTab.Weapon;
        RefreshList();
    }

    public void OnSkillTabButton()
    {
        currentTab = QuickEquipTab.Skill;
        RefreshList();
    }

    // スキル装備ボタンが押された時
public void OnSkillEquipButtonPressed(string itemId)
{
    if (InventoryManager.Instance == null) return;

    InventoryManager.Instance.ToggleSkillEquip(itemId);

    // 見た目を更新
    foreach (GameObject obj in itemUIList)
    {
        SkillEquipItemUI itemUI =
            obj.GetComponent<SkillEquipItemUI>();
        if (itemUI != null)
            itemUI.RefreshUI();
    }
}

// アクセサリ装備ボタンが押された時
public void OnAccessoryEquipButtonPressed(string itemId)
{
    if (InventoryManager.Instance == null) return;

    InventoryManager.Instance.ToggleAccessoryEquip(itemId);

    foreach (GameObject obj in itemUIList)
    {
        SkillEquipItemUI itemUI =
            obj.GetComponent<SkillEquipItemUI>();
        if (itemUI != null)
            itemUI.RefreshUI();
    }
}

    public void OnAccessoryTabButton()
    {
        currentTab = QuickEquipTab.Accessory;
        RefreshList();
    }

    // リストを更新する
    public void RefreshList()
    {
        if (scrollRect == null)
            scrollRect = itemListContent
                .GetComponentInParent<ScrollRect>();
        if (scrollRect != null)
            savedScrollPos = scrollRect.verticalNormalizedPosition;

        foreach (GameObject obj in itemUIList)
            Destroy(obj);
        itemUIList.Clear();
        displayedItemIds.Clear();

        if (InventoryManager.Instance == null) return;

        switch (currentTab)
        {
            case QuickEquipTab.Weapon:
                List<InventoryItem> weapons =
                    InventoryManager.Instance.GetQuickEquipList();
                foreach (InventoryItem item in weapons)
                {
                    if (quickEquipItemPrefab == null) break;
                    GameObject ui = Instantiate(
                        quickEquipItemPrefab, itemListContent);
                    QuickEquipItemUI itemUI =
                        ui.GetComponent<QuickEquipItemUI>();
                    if (itemUI != null)
                        itemUI.Setup(item, this);
                    itemUIList.Add(ui);
                    displayedItemIds.Add(item.uniqueId);
                }
                break;

            case QuickEquipTab.Skill:
    // ★ お気に入りのスキルのみ表示
    foreach (SkillInventoryItem item in
        InventoryManager.Instance.SkillInventory)
    {
        if (!item.isFavorite && !item.isEquipped) continue; // ← 追加
        if (skillEquipItemPrefab == null) break;
        GameObject ui = Instantiate(
            skillEquipItemPrefab, itemListContent);
        SkillEquipItemUI itemUI =
            ui.GetComponent<SkillEquipItemUI>();
        if (itemUI != null)
            itemUI.SetupSkillForQuickEquip(item, this);
        itemUIList.Add(ui);
    }
    break;

case QuickEquipTab.Accessory:
    // ★ お気に入りのアクセサリのみ表示
    foreach (AccessoryInventoryItem item in
        InventoryManager.Instance.AccessoryInventory)
    {
        if (!item.isFavorite && !item.isEquipped) continue; // ← 追加
        if (skillEquipItemPrefab == null) break;
        GameObject ui = Instantiate(
            skillEquipItemPrefab, itemListContent);
        SkillEquipItemUI itemUI =
            ui.GetComponent<SkillEquipItemUI>();
        if (itemUI != null)
            itemUI.SetupAccessoryForQuickEquip(item, this);
        itemUIList.Add(ui);
    }
    break;
        }

        UpdateSlotDisplay();

        if (scrollRect != null)
            StartCoroutine(RestoreScrollPos());
    }

    System.Collections.IEnumerator RestoreScrollPos()
    {
        yield return null;
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = savedScrollPos;
    }

    void UpdateSlotDisplay()
    {
        if (slotCountText == null) return;
        if (InventoryManager.Instance == null) return;
        int equipped = InventoryManager.Instance
            .GetEquippedWeapons().Count;
        int unlocked = GameManager.WeaponEquipSlots;

        slotCountText.text = $"{equipped}/{unlocked}";
    }

    // 装備ボタンが押された時
    public void OnEquipButtonPressed(string itemId)
    {
        if (InventoryManager.Instance == null) return;

        bool success =
            InventoryManager.Instance.ToggleEquip(itemId);

        if (!success)
        {
            ShowError("これ以上装備できません！");
            return;
        }

        InventoryManager.Instance.ApplyEquipmentToSlots();

        foreach (GameObject obj in itemUIList)
        {
            QuickEquipItemUI itemUI =
                obj.GetComponent<QuickEquipItemUI>();
            if (itemUI != null)
                itemUI.RefreshUI();
        }

        UpdateSlotDisplay();
    }

    void ShowError(string message)
    {
        if (errorMessagePanel == null) return;
        errorMessageText.text = message;
        errorMessagePanel.SetActive(true);
        Invoke(nameof(HideError), errorDisplayTime);
    }

    void HideError()
    {
        if (errorMessagePanel != null)
            errorMessagePanel.SetActive(false);
    }
}