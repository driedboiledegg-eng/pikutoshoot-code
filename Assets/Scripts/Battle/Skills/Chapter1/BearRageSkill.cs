using System.Collections.Generic;
using UnityEngine;

// ★ 熊：荒熊の怒り（2026-10-22）HPを使うスキル
//   HPを払い（SkillBase.hpCostRatio：15%、Lv3で12%）、しばらく攻撃力1.5倍・ノックバックされない
//   敵が使う：HPが半分を切ると怒る（EnemySkillSlot の「HPが減った時」で使う）
//   Lv5：時間+5秒
public class BearRageSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff;   // ★ 2026-11-13 紋の経路

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        AddPlayerWeapons(into);   // 攻撃が上がる＝武器が強くなる
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rage;
    protected override float DefaultEnemyWindup => 0.9f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;
    [Header("=== 荒熊の怒り ===")]
    [Tooltip("続く時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 10f;
    [Tooltip("攻撃力の倍率")]
    public float powerMultiplier = 1.5f;
    [Tooltip("払うHP（最大HPに対する割合）。Lv3からはこちら")]
    public float hpCostLv3 = 0.12f;
    public Color color = new Color(1f, 0.15f, 0.1f, 0.85f);

    protected override void Start()
    {
        base.Start();
        if (currentLevel >= 3) hpCostRatio = hpCostLv3;
    }

    protected override void OnActivate()
    {
        if (!CasterAlive) return;
        SkillLevelData lv = LevelData;
        float d = (duration + (currentLevel >= 5 ? 5f : 0f)) * (lv != null ? lv.durationMultiplier : 1f);

        Component self = caster is EnemySkillCaster ec ? (Component)ec.Enemy
                       : caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self != null) SkillStatus.Of(self).Add(d, power: powerMultiplier, knockbackImmune: true);

        // 赤い衝撃と、湯気のように立ちのぼる赤い光（怒っている間のオーラは SkillStatusVisual が出す）
        Vector3 pos = CasterPosition;
        SkillFx.Burst(pos, 0.5f, 3f, color, 0.5f);
        SkillFx.Burst(pos, 0.8f, 2.2f, SkillFx.A(color, 0.6f), 0.35f, SkillFx.Glow);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 40, 5f, 0.8f, 0.2f, -0.5f);
        CameraShake.Shake(IsEnemyCast ? 0.1f : 0.15f, 0.3f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("払うHP", "最大HPの" + Pct(level >= 3 ? hpCostLv3 : hpCostRatio)));
        o.Add(("攻撃", Mul(powerMultiplier)));
        o.Add(("時間", Sec((duration + (level >= 5 ? 5f : 0f)) * Dur(lv))));
        o.Add(("ほか", "はじかれない"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        o.power = powerMultiplier;
        o.duration = (duration + (level >= 5 ? 5f : 0f)) * Dur(lv);
        o.heal = -(level >= 3 ? hpCostLv3 : hpCostRatio) * maxHP;   // 払うHP（マイナスの回復）
        return true;
    }
}
