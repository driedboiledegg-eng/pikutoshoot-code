using UnityEngine;
using UnityEngine.UI;
using TMPro;

// リザルト画面のドロップ品カード
//
// 見た目は装備一覧と同じ共通部品（ItemCardView）に任せる。
// 以前は緑一色の札に名前が出るだけで、レア度も種類も分からなかった。
public class DropItemCardUI : MonoBehaviour
{
    [Header("=== 旧Prefab用のスロット（今は使わない）===")]
    public Image itemIcon;
    public TextMeshProUGUI itemNameText;
    public TextMeshProUGUI rarityText;
    public Image rarityBorder;

    // 武器データをセット
    public void Setup(WeaponData data)
    {
        if (data == null) return;

        ItemCardView.Attach(gameObject).Set(new ItemCardView.Info
        {
            icon = data.iconSprite != null ? data.iconSprite : data.weaponSprite,
            name = data.weaponName,
            subLabel = "武器",
            rarity = (int)data.rarity,
        });
    }

    // スキルデータをセット
    public void SetupSkill(SkillData data)
    {
        if (data == null) return;

        ItemCardView.Attach(gameObject).Set(new ItemCardView.Info
        {
            icon = data.iconSprite,
            name = data.skillName,
            subLabel = "スキル",
            rarity = data.rarity,
        });
    }

    // ★ 2026-10-28：アクセサリ
    public void SetupAccessory(AccessoryData data)
    {
        if (data == null) return;
        ItemCardView.Attach(gameObject).Set(new ItemCardView.Info
        {
            icon = data.iconSprite,
            name = data.accessoryName,
            subLabel = "アクセサリ",
            rarity = data.rarity,
        });
    }

    // ★ 2026-10-28：ゴールド・死神コイン（名前の所に量、下に種類）
    public void SetupCurrency(Sprite icon, int amount, string label)
    {
        ItemCardView.Attach(gameObject).Set(new ItemCardView.Info
        {
            icon = icon,
            name = $"{amount:N0}",
            subLabel = label,
            rarity = 0,
            noRarity = true,
        });
    }

    // ドロップなし表示
    public void SetupNoDrop()
    {
        ItemCardView.Attach(gameObject).Set(new ItemCardView.Info
        {
            icon = null,
            name = "ドロップなし",
            subLabel = "",
            noRarity = true,
            rarity = 0,
        });
    }
}
