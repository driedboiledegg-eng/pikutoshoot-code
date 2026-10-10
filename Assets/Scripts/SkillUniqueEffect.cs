using UnityEngine;

// スキルの特殊効果の種類
public enum SkillEffectType
{
    // === 時間系 ===
    DurationUp,       // 持続時間延長（バリア・レーザーなど）
    DebuffDurationUp, // デバフ持続時間延長（スロウ・防御ダウン）
    AreaDurationUp,   // 特殊エリア持続時間延長（爆発エリアなど）

    // === 攻撃系 ===
    ExtraProjectile,  // 発射回数増加
    SplashRadius,     // 爆発・範囲拡大
    ChainCount,       // 連鎖回数増加

    // === 弱体系 ===
    SlowOnHit,        // 命中時スロウ付与
    DefDownOnHit,     // 命中時防御ダウン付与

    // === 回復・補助系 ===
    HealBonus,        // 回復量ボーナス（固定値追加）
    MPCostDown,       // このスキルのMP消費削減
    CooldownDown,     // このスキルのCT短縮

    // === 特殊 ===
    DoubleCast,       // 確率で2回発動
    Piercing,         // 貫通付与（レーザーなど）
}

// スキルの特殊効果1つ分のデータ
[System.Serializable]
public class SkillUniqueEffect
{
    [Tooltip("効果の種類")]
    public SkillEffectType effectType;

    [Tooltip("効果の強さ\n" +
             "DurationUp: 延長秒数（例:2=2秒延長）\n" +
             "DebuffDurationUp: 延長秒数（例:1=1秒延長）\n" +
             "AreaDurationUp: 延長秒数（例:0.5=0.5秒延長）\n" +
             "ExtraProjectile: 追加発射数（例:1=1発追加）\n" +
             "SplashRadius: 範囲拡大量（例:0.5=半径+0.5）\n" +
             "ChainCount: 追加連鎖回数（例:1=1回追加）\n" +
             "SlowOnHit: スロウ倍率（例:0.5=50%速度低下）\n" +
             "DefDownOnHit: 防御ダウン率（例:0.3=30%低下）\n" +
             "HealBonus: 固定回復量追加（例:20=+20HP）\n" +
             "MPCostDown: MP消費削減率（例:0.1=10%削減）\n" +
             "CooldownDown: CT短縮率（例:0.1=10%短縮）\n" +
             "DoubleCast: 2回発動確率（例:0.2=20%）\n" +
             "Piercing: 貫通ON（例:1=有効）")]
    public float effectValue = 0f;
}