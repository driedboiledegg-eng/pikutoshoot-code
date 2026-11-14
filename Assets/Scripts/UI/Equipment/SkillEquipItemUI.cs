using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SkillEquipItemUI : MonoBehaviour
{
    [Header("=== UI要素 ===")]
    public TextMeshProUGUI itemNameText;
    public TextMeshProUGUI effectText;
    public Image itemIcon;
    public Image backgroundImage;
    public Image rarityBorder;

    [Header("=== ★お気に入りボタン ===")]
    public Image favoriteButtonImage;
    public Color favoriteOnColor  = new Color(1f, 0.85f, 0f, 1f);
    public Color favoriteOffColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Header("=== 🔒ロックボタン ===")]
    public Image lockButtonImage;
    public Color lockOnColor  = new Color(1f, 0.4f, 0.4f, 1f);
    public Color lockOffColor = new Color(0.6f, 0.6f, 0.6f, 1f);

    [Header("=== 色設定 ===")]
    public Color equippedColor = new Color(0.2f, 0.8f, 0.2f);
    public Color normalColor   = new Color(1f, 1f, 1f);

    private SkillInventoryItem skillItem;
    public SkillInventoryItem SkillItem => skillItem;   // チュートリアルの案内で、どのスキルのカードかを調べる
    private AccessoryInventoryItem accessoryItem;
    private EquipmentPanelUI parentUI;
    private QuickEquipUI quickEquipParentUI;
    private UpgradePanelUI upgradeParentUI; // ★ 強化画面用

    // ===== 装備画面用セットアップ =====
    public void SetupSkill(
        SkillInventoryItem item, EquipmentPanelUI parent)
    {
        skillItem       = item;
        accessoryItem   = null;
        parentUI        = parent;
        quickEquipParentUI = null;
        upgradeParentUI = null;
        LongPressDetail.Attach(gameObject, item);   // ★ 長押しで詳細（2026-10-23）
        UpdateUI();
    }

    public void SetupAccessory(
        AccessoryInventoryItem item, EquipmentPanelUI parent)
    {
        accessoryItem   = item;
        skillItem       = null;
        parentUI        = parent;
        quickEquipParentUI = null;
        upgradeParentUI = null;
        LongPressDetail.Attach(gameObject, item);   // ★ 長押しで詳細（2026-10-23）
        UpdateUI();
    }

    // ===== クイック装備リスト用セットアップ =====
    public void SetupSkillForQuickEquip(
        SkillInventoryItem item, QuickEquipUI parent)
    {
        skillItem          = item;
        accessoryItem      = null;
        quickEquipParentUI = parent;
        parentUI           = null;
        upgradeParentUI    = null;
        LongPressDetail.Attach(gameObject, item);   // ★ 長押しで詳細（2026-10-23）
        UpdateUI();
    }

    public void SetupAccessoryForQuickEquip(
        AccessoryInventoryItem item, QuickEquipUI parent)
    {
        accessoryItem      = item;
        skillItem          = null;
        quickEquipParentUI = parent;
        parentUI           = null;
        upgradeParentUI    = null;
        LongPressDetail.Attach(gameObject, item);   // ★ 長押しで詳細（2026-10-23）
        UpdateUI();
    }

    // ===== 強化画面用セットアップ =====
    public void SetupSkillForUpgrade(
        SkillInventoryItem item, UpgradePanelUI parent)
    {
        LongPressDetail.Attach(gameObject, item);
        skillItem          = item;
        accessoryItem      = null;
        upgradeParentUI    = parent;
        parentUI           = null;
        quickEquipParentUI = null;
        UpdateUI();
    }

    public void SetupAccessoryForUpgrade(
        AccessoryInventoryItem item, UpgradePanelUI parent)
    {
        LongPressDetail.Attach(gameObject, item);
        accessoryItem      = item;
        skillItem          = null;
        upgradeParentUI    = parent;
        parentUI           = null;
        quickEquipParentUI = null;
        UpdateUI();
    }

    // クイック装備の枠は横長（460x140）なので置き方を変える
    // ★ 2026-10-23：クイック装備もレア度の枠の絵（縦長）にそろえる
    ItemCardView.Layout CardLayout => quickEquipParentUI != null || upgradeParentUI != null ? ItemCardView.Layout.Quick : ItemCardView.Layout.Card;   // クイック装備は専用の小さな札

    // ===== UI更新 =====
    void UpdateUI()
    {
        if (skillItem != null)
            UpdateSkillUI();
        else if (accessoryItem != null)
            UpdateAccessoryUI();
    }

    public void RefreshUI()
    {
        UpdateUI();
    }

    // ★ カードの見た目は武器と共通の部品（ItemCardView）に任せる
    void UpdateSkillUI()
    {
        SkillData data = skillItem.skillData;
        if (data == null) return;

        ItemCardView.Attach(gameObject, CardLayout).Set(new ItemCardView.Info
        {
            icon = data.iconSprite,
            name = data.skillName,
            levelLabel = $"Lv {skillItem.level}",
            subLabel = $"コスト {SkillEngravings.CostOf(skillItem)}　MP {data.mpCost}",
            costLabel = $"コスト{SkillEngravings.CostOf(skillItem)}",   // ★ 2026-11-01 一覧でコストが見えるように。2026-11-13 突破で下がった後の値
            badges = ItemCardView.SkillBadges(data),   // ★ 自動か選択か・消費（2026-10-23）
            rarity = data.rarity,
            equipped = skillItem.isEquipped,
            favorite = skillItem.isFavorite,
            locked = skillItem.isLocked,
            // ★ 2026-10-28：一覧では★・鍵を押せない（詳細画面でだけ切り替える。付いている時は印だけ出る）
        });
    }

    void UpdateAccessoryUI()
    {
        AccessoryData data = accessoryItem.accessoryData;
        if (data == null) return;

        ItemCardView.Attach(gameObject, CardLayout).Set(new ItemCardView.Info
        {
            icon = data.iconSprite,
            name = data.accessoryName,
            levelLabel = $"Lv {accessoryItem.level}",
            subLabel = data.GetEffectDescription(accessoryItem.level),
            rarity = data.rarity,
            equipped = accessoryItem.isEquipped,
            favorite = accessoryItem.isFavorite,
            locked = accessoryItem.isLocked,
            // ★ 2026-10-28：一覧では★・鍵を押せない（詳細画面でだけ切り替える。付いている時は印だけ出る）
        });
    }

    // ===== タップ処理 =====
    public void OnItemTapped()
    {
        Debug.Log($"OnItemTapped呼ばれた！ " +
                  $"upgrade={upgradeParentUI != null} " +
                  $"skill={skillItem != null} " +
                  $"accessory={accessoryItem != null}");

        // 強化画面からのタップ → 詳細画面へ
        if (upgradeParentUI != null)
        {
            if (skillItem != null)
                upgradeParentUI.OnSkillSelected(skillItem);
            else if (accessoryItem != null)
                upgradeParentUI.OnAccessorySelected(accessoryItem);
            return;
        }

        // 装備画面からのタップ → 装備ON/OFF
        if (parentUI != null)
        {
            if (skillItem != null)
                parentUI.OnEquipSkill(skillItem.uniqueId);
            else if (accessoryItem != null)
                parentUI.OnEquipAccessory(accessoryItem.uniqueId);
        }
        else if (quickEquipParentUI != null)
        {
            if (skillItem != null)
                quickEquipParentUI.OnSkillEquipButtonPressed(
                    skillItem.uniqueId);
            else if (accessoryItem != null)
                quickEquipParentUI.OnAccessoryEquipButtonPressed(
                    accessoryItem.uniqueId);
        }

        UpdateUI();
    }

    // ===== お気に入りボタン =====
    public void OnFavoriteButtonTapped()
    {
        if (InventoryManager.Instance == null) return;

        if (skillItem != null)
            InventoryManager.Instance
                .ToggleSkillFavorite(skillItem.uniqueId);
        else if (accessoryItem != null)
            InventoryManager.Instance
                .ToggleAccessoryFavorite(accessoryItem.uniqueId);

        UpdateUI();

        QuickEquipUI[] allQuickEquipUIs =
            Resources.FindObjectsOfTypeAll<QuickEquipUI>();
        foreach (QuickEquipUI ui in allQuickEquipUIs)
            ui.RefreshList();
    }

    // ===== ロックボタン =====
    public void OnLockButtonTapped()
    {
        if (InventoryManager.Instance == null) return;

        if (skillItem != null)
            InventoryManager.Instance
                .ToggleSkillLock(skillItem.uniqueId);
        else if (accessoryItem != null)
            InventoryManager.Instance
                .ToggleAccessoryLock(accessoryItem.uniqueId);

        UpdateUI();
    }
}