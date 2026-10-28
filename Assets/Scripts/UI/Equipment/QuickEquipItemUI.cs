using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuickEquipItemUI : MonoBehaviour
{
    [Header("=== UI要素 ===")]
    public TextMeshProUGUI itemNameText;   // 武器名
    public Image itemIcon;                // アイコン画像
    public Image backgroundImage;         // 背景（装備中は緑）

    [Header("=== ★お気に入りボタン ===")]
    public Button favoriteButton;         // ★ボタン本体
    public Image favoriteButtonImage;     // ★の画像

    [Header("=== 色設定 ===")]
    public Color equippedColor    = new Color(0.2f, 0.8f, 0.2f, 1f); // 緑
    public Color normalColor      = new Color(0.8f, 0.6f, 0.2f, 1f); // 茶色
    public Color favoriteOnColor  = new Color(1f, 0.85f, 0f, 1f);    // 金色
    public Color favoriteOffColor = new Color(0.6f, 0.6f, 0.6f, 1f); // グレー

    // このアイテムのデータ
    private InventoryItem item;
    public InventoryItem Item => item;   // チュートリアルの案内で、どの武器のカードかを調べる
    private QuickEquipUI parentUI;

    // セットアップ（生成直後に呼ばれる）
    public void Setup(InventoryItem inventoryItem,
                      QuickEquipUI parent)
    {
        item     = inventoryItem;
        parentUI = parent;
        LongPressDetail.Attach(gameObject, inventoryItem);   // ★ 長押しで詳細（2026-10-23）
        UpdateUI();
    }

    // UIを更新する
    //
    // ★ 見た目は他の一覧と同じ共通部品（ItemCardView）に任せる。
    //   クイック装備の枠は幅460×高さ140と横長なので、
    //   縦長用の置き方だと名前が潰れてしまう。横長版を使う。
    void UpdateUI()
    {
        if (item == null || item.weaponData == null) return;
        WeaponData data = item.weaponData;

        ItemCardView.Attach(gameObject, ItemCardView.Layout.Quick)   // ★ 2026-10-23：クイック装備専用の小さな札
            .Set(new ItemCardView.Info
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
                // ★ 2026-10-28：一覧では★・鍵を押せない（詳細画面でだけ切り替える。付いている時は印だけ出る）
            });
    }

    // 外から見た目の更新を呼べるようにする
    public void RefreshUI()
    {
        UpdateUI();
    }

    // カードをタップ → 装備ON/OFF
    public void OnItemTapped()
    {
        if (parentUI != null && item != null)
            parentUI.OnEquipButtonPressed(item.uniqueId);
    }

    // ★ボタンをタップ → お気に入りON/OFF
    public void OnFavoriteButtonTapped()
    {
        if (InventoryManager.Instance == null || item == null) return;

        InventoryManager.Instance.ToggleFavorite(item.uniqueId);

        // ★の見た目をすぐ更新
        UpdateUI();

        Debug.Log($"★お気に入り切替：{item.GetDisplayName()} → {item.isFavorite}");
    }
}