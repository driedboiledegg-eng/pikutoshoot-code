using System.Collections.Generic;
using UnityEngine;

// ★ 魔物使い：半魔の目覚め（2026-10-22）HPが減ると、魔族の血が目覚める（自動・1ステージに1回）
//   敵が使う：倒れるまで強いまま（ボス戦の2段階目）
//   プレイヤーが使う：しばらく攻撃と速さが上がり、HPが少しずつ回復する
//   2026-10-26：目覚めた瞬間に最大HPの2割を回復。持続回復は合計で最大HPの5割まで（そこで止まる）。
//   代わりに防御が大きく下がる（目覚めている間、受けるダメージ1.5倍）。敵（ボス）もプレイヤーも同じ
//   Lv3：時間+3秒　Lv5：回復が1.5倍
public class HalfDemonSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Heal | SkillChannel.Buff;   // ★ 2026-11-13 紋の経路
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Dark;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override float PlayerChargeTime => 0.15f;   // 危ない時の助けなので、ためは短く
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rage;
    protected override float DefaultEnemyWindup => 1.2f;   // ボスの2段階目なので、じっくり見せる
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => color;

    [Header("=== 半魔の目覚め ===")]
    [Tooltip("このHPの割合以下で目覚める")]
    public float triggerHPRatio = 0.4f;
    [Tooltip("プレイヤーが目覚めている時間（秒）")]
    public float duration = 12f;
    public float powerMultiplier = 1.4f;
    public float speedMultiplier = 1.25f;
    [Tooltip("毎秒、最大HPのこの割合を回復する")]
    public float regenPerSecond = 0.02f;
    [Tooltip("目覚めた瞬間に回復する（最大HPの割合）")]
    public float instantHealRatio = 0.2f;
    [Tooltip("持続回復で回復する合計の上限（最大HPの割合）")]
    public float regenCapRatio = 0.5f;
    [Tooltip("目覚めている間の受けるダメージの倍率（防御が大きく下がる）")]
    public float damageTakenMultiplier = 1.5f;
    public Color color = new Color(0.7f, 0.25f, 1f, 0.95f);

    bool used;

    protected override bool CheckCondition() => !used && CasterAlive && caster.HPRatio <= AutoHp(triggerHPRatio);   // ★ 2026-11-13 紋「気配」

    protected override void OnActivate()
    {
        if (used || !CasterAlive) return;
        used = true;
        SkillLevelData lv = LevelData;
        float d = IsEnemyCast ? 9999f : (duration + (currentLevel >= 3 ? 3f : 0f)) * (lv != null ? lv.durationMultiplier : 1f);
        float regen = regenPerSecond * (currentLevel >= 5 ? 1.5f : 1f);

        Component self = caster is EnemySkillCaster ec ? (Component)ec.Enemy
                       : caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) return;
        SkillStatus.Of(self).Add(d, speed: speedMultiplier, power: powerMultiplier, damageTaken: damageTakenMultiplier,
            regen: regen, regenCap: regenCapRatio);

        // 目覚めた瞬間の回復
        if (self is EnemyController enemy) enemy.HealHP(enemy.maxHP * instantHealRatio);
        else if (self is PlayerController player) player.Heal(player.MaxHP * instantHealRatio);

        // 紫の魔力が噴き出す：大きな星の魔法陣・衝撃・立ちのぼる紫の光
        Vector3 pos = CasterPosition;
        MagicCircleFx.Spawn(pos, 3.2f, color, MagicCircleTextures.Style.Star, 1.6f, unfold: 0.35f);
        SkillFx.Burst(pos, 0.5f, 4f, color, 0.6f);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 60, 6f, 1f, 0.22f, -0.4f);
        CameraShake.Shake(0.2f, 0.4f);
        RallyGlow.Attach(self.transform, d, color, 2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("目覚める", "HPが" + Pct(triggerHPRatio) + "以下"));
        o.Add(("すぐ回復", "最大HPの" + Pct(instantHealRatio)));
        o.Add(("持続回復", $"毎秒{Pct(regenPerSecond * (level >= 5 ? 1.5f : 1f))}（合計{Pct(regenCapRatio)}まで）"));
        o.Add(("攻撃・速さ", $"{Mul(powerMultiplier)}・{Mul(speedMultiplier)}"));
        o.Add(("受けるダメージ", Mul(damageTakenMultiplier)));
        o.Add(("時間", Sec((duration + (level >= 3 ? 3f : 0f)) * Dur(lv))));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        float d = (duration + (level >= 3 ? 3f : 0f)) * Dur(lv);
        o.power = powerMultiplier; o.speed = speedMultiplier; o.taken = damageTakenMultiplier; o.duration = d;
        o.heal = (instantHealRatio + Mathf.Min(regenPerSecond * (level >= 5 ? 1.5f : 1f) * d, regenCapRatio)) * maxHP;
        return true;
    }
}
