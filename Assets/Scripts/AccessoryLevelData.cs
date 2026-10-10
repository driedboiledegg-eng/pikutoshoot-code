using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class AccessoryLevelData
{
    [Header("=== 強化費用 ===")]
    [Tooltip("このレベルにするのに必要なゴールド（Lv1は0）")]
    public int upgradeCost = 0;

    [Header("=== 基礎ステータスアップ量 ===")]
    [Tooltip("このレベルで加算される基礎攻撃力")]
    public float attackBonus = 0f;

    [Tooltip("このレベルで加算される基礎防御力")]
    public float defenseBonus = 0f;

    [Tooltip("このレベルで加算される最大HP")]
    public float hpBonus = 0f;

    [Header("=== このレベルで新たに解放される特殊効果 ===")]
    [Tooltip("Lv1なら最初から持つ効果\n" +
             "Lv2以降は前のレベルの効果に追加される")]
    public List<AccessoryUniqueEffect> unlockedEffects
        = new List<AccessoryUniqueEffect>();

    [Header("=== レベルアップ説明文 ===")]
    [Tooltip("強化画面に表示する説明")]
    [TextArea(2, 3)]
    public string levelDescription = "";
}