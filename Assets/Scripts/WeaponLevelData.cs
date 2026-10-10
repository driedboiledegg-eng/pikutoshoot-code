using UnityEngine;
using System.Collections.Generic;

// 武器の1レベル分のデータ
[System.Serializable]
public class WeaponLevelData
{
    [Header("=== 基礎ステータス ===")]
    [Tooltip("攻撃力")]
    public float attackPower = 10f;

    [Tooltip("基礎防御力")]
    public float defensePower = 10f;

    [Tooltip("攻撃力参照率")]
    public float attackReferenceRate = 0.5f;

    [Tooltip("クリティカル率（0〜1）")]
    public float criticalRate = 0.1f;

    [Tooltip("クリティカル倍率")]
    public float criticalMultiplier = 2f;

    [Tooltip("防御貫通率（0〜1）")]
    public float defenseBreakRate = 0f;

    [Header("=== 多段攻撃の制限（近接・範囲攻撃用）===")]
    [Tooltip("一度の攻撃で同時にダメージを与える最大の敵キャラ数\n" +
             "0以下にすると無制限")]
    public int maxTargetCount = 0;

    [Tooltip("一度に迎撃できる敵の弾の最大数（防御タイプ用）\n" +
             "0以下にすると無制限")]
    public int maxBulletIntercept = 0;

    [Tooltip("1回の攻撃の総ダメージ上限（%）\n" +
             "例：200 = 武器の基礎ダメージの200%分まで発揮可能\n" +
             "対象数で割って分配されるが、1体あたりは100%が上限\n" +
             "0以下にすると無制限（常に100%）")]
    public float maxDamagePercent = 100f;

    [Header("=== 強化費用 ===")]
    [Tooltip("このレベルにするのに必要なゴールド")]
    public int upgradeCost = 100;

    [Header("=== 固有効果 ===")]
    [Tooltip("このレベルで追加される固有効果")]
    public List<UniqueEffect> uniqueEffects =
        new List<UniqueEffect>();
}