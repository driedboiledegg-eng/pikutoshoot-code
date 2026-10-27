using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EquipItemUI : MonoBehaviour
{
    [Header("=== UI要素 ===")]
    public TextMeshProUGUI itemNameText;
    public Image itemIcon;
    public Image backgroundImage;
    public Image equippedBorder;

    [Header("=== ★お気に入りボタン ===")]
    public Button favoriteButton;
    public Image  favoriteButtonImage;
    public Color favoriteOnColor  = new Color(1f, 0.85f, 0f);
    public Color favoriteOffColor = new Color(0.6f, 0.6f, 0.6f);

    [Header("=== 🔒ロックボタン ===")]
    public Button lockButton;
    public Image  lockButtonImage;
    public Color lockOnColor  = new Color(1f, 0.4f, 0.4f);
    public Color lockOffColor = new Color(0.6f, 0.6f, 0.6f);

    [Header("=== 色設定 ===")]
    public Color equippedColor = new Color(0.2f, 0.8f, 0.2f);
    public Color normalColor   = new Color(0.8f, 0.6f, 0.2f);

    private InventoryItem item;
    public InventoryItem Item => item;   // チュートリアルの案内で、どの武器のカードかを調べる
    private EquipmentPanelUI parentUI;

    public void Setup(InventoryItem inventoryItem,
                      EquipmentPanelUI parent)
    {
        item     = inventoryItem;
        parentUI = parent;
        LongPressDetail.Attach(gameObject, inventoryItem);   // ★ 長押しで詳細（2026-10-23）
        UpdateUI();
    }

    void UpdateUI()
    {
        if (item == null || item.weaponData == null) return;
        WeaponData data = item.weaponData;

        // ★ カードの見た目は強化画面と共通の部品（ItemCardView）に任せる
        ItemCardView.Attach(gameObject).Set(new ItemCardView.Info
        {
            icon = data.iconSprite != null ? data.iconSprite : data.weaponSprite,
            name = data.weaponName,
            levelLabel = $"Lv {item.level}",
            rarity = (int)data.rarity,
            badges = new[]
            {
                ItemCardView.ElementBadge(data.element),
                ItemCardView.WeaponTypeBadge(data.weaponType),
                ItemCardView.MoveTypeBadge(data.moveType),
            },
            gems = ItemCardView.WeaponGems(data, item.level),   // ★ 特殊能力の宝石（2026-10-23）
            equipped = item.isEquipped,
            favorite = item.isFavorite,
            locked = item.isLocked,
            onFavorite = OnFavoriteButtonTapped,
            onLock = OnLockButtonTapped,
        });
    }

    // カードをタップ → 装備ON/OFF
    public void OnItemTapped()
    {
        if (parentUI != null && item != null)
        {
            parentUI.OnEquipItem(item.uniqueId);
            UpdateUI();
        }
    }

    // ★ボタンをタップ
    public void OnFavoriteButtonTapped()
    {
        if (InventoryManager.Instance == null || item == null) return;
        InventoryManager.Instance.ToggleFavorite(item.uniqueId);
        UpdateUI();
        Debug.Log($"★お気に入り切替：{item.GetDisplayName()} → {item.isFavorite}");
    }

    // 🔒ボタンをタップ
    public void OnLockButtonTapped()
    {
        if (InventoryManager.Instance == null || item == null) return;
        InventoryManager.Instance.ToggleLock(item.uniqueId);
        UpdateUI();
        Debug.Log($"🔒ロック切替：{item.GetDisplayName()} → {item.isLocked}");
    }
}