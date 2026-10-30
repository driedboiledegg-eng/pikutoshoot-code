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
                List<InventoryItem> weapons = EquippedFirst(
                    InventoryManager.Instance.GetQuickEquipList(), i => i.isEquipped);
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
        EquippedFirst(InventoryManager.Instance.SkillInventory, i => i.isEquipped))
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
        EquippedFirst(InventoryManager.Instance.AccessoryInventory, i => i.isEquipped))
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

        // ★ 2026-10-29：閉じている（非表示の）時はコルーチンを始められないので、その場で戻す
        if (scrollRect != null)
        {
            if (isActiveAndEnabled) StartCoroutine(RestoreScrollPos());
            else scrollRect.verticalNormalizedPosition = savedScrollPos;
        }
    }

    // ★ 2026-10-29：シーンにある所持品の欄をすべて作り直す（閉じている物も。Prefab の元は除く）
    public static void RefreshAll()
    {
        foreach (QuickEquipUI ui in Resources.FindObjectsOfTypeAll<QuickEquipUI>())
            if (ui != null && ui.gameObject.scene.IsValid()) ui.RefreshList();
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

    // ★ 2026-10-28：装備しているものを一番上に（それぞれの中の順番はそのまま）
    static List<T> EquippedFirst<T>(IEnumerable<T> source, System.Func<T, bool> equipped)
    {
        List<T> on = new List<T>(), off = new List<T>();
        if (source != null)
            foreach (T item in source)
                if (item != null) (equipped(item) ? on : off).Add(item);
        on.AddRange(off);
        return on;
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