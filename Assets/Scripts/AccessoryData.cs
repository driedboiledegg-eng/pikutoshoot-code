using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(
    fileName = "NewAccessory",
    menuName = "Game/AccessoryData")]
public class AccessoryData : ScriptableObject
{
    [Header("=== 基本情報 ===")]
    [Tooltip("アクセサリの名前")]
    public string accessoryName = "新しいアクセサリ";

    [Tooltip("アクセサリの説明文")]
    [TextArea(2, 4)]
    public string description = "アクセサリの説明";

    [Tooltip("アクセサリのレアリティ\n" +
             "0=Common 1=Uncommon 2=Rare 3=Epic 4=Legendary")]
    public int rarity = 0;

    [Tooltip("ショップでの販売価格（ゴールド）")]
    public int shopPrice = 100;

    [Tooltip("アクセサリのアイコン（UI用）")]
    public Sprite iconSprite;

    [Header("=== レベルデータ（Lv1〜5）===")]
    [Tooltip("レベル1〜5のデータ（必ず5つ設定してください）")]
    public AccessoryLevelData[] levelData =
        new AccessoryLevelData[5];

    // 指定レベルのデータを取得（1〜5を渡す）
    public AccessoryLevelData GetLevelData(int level)
    {
        int index = Mathf.Clamp(level - 1, 0, 4);
        return levelData[index];
    }

    // 指定レベルまでに解放された全特殊効果を返す
    // Lv3なら Lv1+Lv2+Lv3 の効果をまとめて返す
    public List<AccessoryUniqueEffect> GetAllEffects(int level)
    {
        List<AccessoryUniqueEffect> result =
            new List<AccessoryUniqueEffect>();

        for (int i = 1; i <= level; i++)
        {
            AccessoryLevelData lvData = GetLevelData(i);
            if (lvData == null) continue;

            foreach (AccessoryUniqueEffect effect
                in lvData.unlockedEffects)
            {
                result.Add(effect);
            }
        }
        return result;
    }

    // レアリティの色を返す
    public Color GetRarityColor()
    {
        switch (rarity)
        {
            case 0: return Color.white;
            case 1: return Color.green;
            case 2: return Color.blue;
            case 3: return new Color(0.5f, 0f, 1f);
            case 4: return Color.yellow;
            default: return Color.white;
        }
    }

    // 効果の説明文を返す（UI表示用）
    public string GetEffectDescription(int level = 1)
    {
        AccessoryLevelData lvData = GetLevelData(level);
        if (lvData == null) return "";

        string desc = "";

        if (lvData.attackBonus > 0)
            desc += $"攻撃力+{lvData.attackBonus:F0}  ";
        if (lvData.defenseBonus > 0)
            desc += $"防御力+{lvData.defenseBonus:F0}  ";
        if (lvData.hpBonus > 0)
            desc += $"HP+{lvData.hpBonus:F0}  ";

        return desc.TrimEnd();
    }
}