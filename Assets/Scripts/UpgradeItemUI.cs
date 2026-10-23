using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeItemUI : MonoBehaviour
{
    [Header("=== カード基本 ===")]
    public TextMeshProUGUI itemNameText;  // 武器名
    public TextMeshProUGUI levelText;     // Lvテキスト（左上）
    public Image weaponIcon;             // 武器アイコン
    public Image cardBackground;         // カード背景
    public Image equippedGlow;           // 装備中の緑光り枠

    [Header("=== 3つの球 ===")]
    public Image leftDot;   // 左：遠距離/近距離
    public Image middleDot; // 中：属性
    public Image rightDot;  // 右：攻/防タイプ

    [Header("=== お気に入り ===")]
    public TextMeshProUGUI favoriteIcon;  // ★アイコン
    public Color favoriteOnColor  = new Color(1f, 0.85f, 0f, 1f);    // 金色
    public Color favoriteOffColor = new Color(0.6f, 0.6f, 0.6f, 0f); // 透明

    [Header("=== 色設定 ===")]
    public Color selectedColor  = new Color(1f, 0.9f, 0.3f, 1f); // 選択中：黄
    public Color normalColor    = new Color(1f, 1f, 1f, 1f);      // 通常：白

    // 球の色定義
    private static readonly Color RangedColor   = new Color(0.3f, 0.6f, 1f);
    private static readonly Color MeleeColor    = new Color(1f, 0.3f, 0.3f);
    private static readonly Color PhysicalColor = new Color(0.7f, 0.7f, 0.7f);
    private static readonly Color MagicColor    = new Color(0.3f, 0.5f, 1f);
    private static readonly Color BloodColor    = new Color(0.9f, 0.1f, 0.1f);
    private static readonly Color AttackColor   = new Color(1f, 0.3f, 0.3f);
    private static readonly Color DefenseColor  = new Color(0.3f, 0.5f, 1f);

    private InventoryItem item;
    private UpgradePanelUI parentUI;

    public void Setup(InventoryItem inventoryItem,
                      UpgradePanelUI parent)
    {
        item     = inventoryItem;
        parentUI = parent;
        LongPressDetail.Attach(gameObject, inventoryItem);   // ★ 長押しで詳細（タップは作業台へ。2026-10-23）
        UpdateUI(false);
    }

    public void UpdateUI(bool isSelected)
    {
        if (item == null || item.weaponData == null) return;
        WeaponData data = item.weaponData;

        // ★ カードの見た目は共通部品（ItemCardView）に任せる
        //   色の球ではなく、文字つきのバッジで属性と攻防を表示する
        ItemCardView.Attach(gameObject, ItemCardView.Layout.Quick).Set(new ItemCardView.Info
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
            selected = isSelected,
        });
    }

    // カードをタップした時
    public void OnItemTapped()
    {
        if (parentUI == null || item == null) return;

        DecomposePanelUI decomposeUI = parentUI.decomposePanelUI;

        Debug.Log($"タップ！分解モード：" +
                  $"{(decomposeUI != null ? decomposeUI.isDecomposeMode.ToString() : "UIなし")}");

        if (decomposeUI != null && decomposeUI.isDecomposeMode)
        {
            decomposeUI.OnItemTappedInDecomposeMode(item);
        }
        else
        {
            parentUI.OnItemSelected(item);
            UpdateUI(true);
        }
    }
}