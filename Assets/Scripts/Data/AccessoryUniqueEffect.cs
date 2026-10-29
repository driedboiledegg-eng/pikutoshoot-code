using UnityEngine;

// アクセサリの特殊効果の種類
public enum AccessoryEffectType
{
    // === 基礎ステータス系 ===
    AttackUp,           // 基礎攻撃力アップ
    DefenseUp,          // 基礎防御力アップ
    HPUp,               // 最大HPアップ

    // === MP系 ===
    MaxMPUp,            // 最大MPアップ
    MPRecoveryUp,       // MP回復速度アップ

    // === 攻撃系 ===
    AttackSpeedUp,      // 攻撃速度アップ（武器のチャージ時間短縮）
    CriticalRateUp,     // クリティカル率アップ
    CriticalDamageUp,   // クリティカル倍率アップ
    GoldUp,             // ゴールド獲得量アップ

    // === スキル系 ===
    CooldownDown,       // スキルクールタイム短縮
    MPCostDown,         // スキルMP消費量ダウン

    // === 状態異常付与系 ===
    WeaponSlowChance,   // 武器攻撃に確率でスロウ付与
    WeaponDefDownChance,// 武器攻撃に確率で防御ダウン付与

    // === 特殊・防御系 ===
    DamageNullifyChance,// 確率でダメージ無効
    LifestealRate,      // 武器攻撃に吸血効果付与
    HPRegenPerWave,     // Wave開始時にHP回復
    ExplosionOnHit,     // 武器攻撃時に確率で爆発
    FlameTrail,         // 弾の軌跡に炎エリアを生成
    RangedAttackSpeedUp,// ★ 2026-10-28 遠距離の武器だけ攻撃速度アップ（鷹羽の矢筒）
    HealBoost,          // ★ 2026-10-29 受ける回復が増える（世界樹の若葉。0.15＝+15%）
}

// アクセサリの特殊効果1つ分のデータ
[System.Serializable]
public class AccessoryUniqueEffect
{
    [Tooltip("効果の種類")]
    public AccessoryEffectType effectType;

    [Tooltip("効果の強さ\n" +
             "AttackUp: 加算する攻撃力（例:10）\n" +
             "CriticalRateUp: 加算するクリ率（例:0.05=5%）\n" +
             "CriticalDamageUp: 加算するクリ倍率（例:0.5）\n" +
             "AttackSpeedUp: チャージ時間の短縮率（例:0.1=10%短縮）\n" +
             "CooldownDown: CT短縮率（例:0.1=10%短縮）\n" +
             "MPCostDown: MP消費短縮率（例:0.1=10%削減）\n" +
             "MPRecoveryUp: 毎秒回復量への加算（例:2）\n" +
             "MaxMPUp: 最大MPへの加算（例:20）\n" +
             "DamageNullifyChance: 無効化確率（例:0.1=10%）\n" +
             "WeaponSlowChance: スロウ付与確率（例:0.2=20%）\n" +
             "WeaponDefDownChance: 防御ダウン確率（例:0.2=20%）\n" +
             "LifestealRate: 吸血率（例:0.1=10%）\n" +
             "HPRegenPerWave: Wave開始時の回復量（例:20）\n" +
             "GoldUp: ゴールド倍率加算（例:0.1=10%増）\n" +
             "ExplosionOnHit: 爆発確率（例:0.1=10%）")]
    public float effectValue = 0f;
}