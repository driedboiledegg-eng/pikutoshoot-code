using UnityEngine;

// ★ 熊：荒熊の怒り（2026-10-22）HPを使うスキル
//   HPを払い（SkillBase.hpCostRatio：15%、Lv3で12%）、しばらく攻撃力1.5倍・ノックバックされない
//   敵が使う：HPが半分を切ると怒る（EnemySkillSlot の「HPが減った時」で使う）
//   Lv5：時間+5秒
public class BearRageSkill : SkillBase
{

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rage;
    protected override float DefaultEnemyWindup => 0.9f;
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

        Vector3 pos = CasterPosition;
        SkillFx.Burst(pos, 0.5f, 2.6f, color, 0.5f);
        SkillFx.Burst(pos, 0.8f, 1.8f, SkillFx.A(color, 0.6f), 0.35f, SkillFx.Glow);
        RallyGlow.Attach(CasterTransform, d, color, 1.8f);
    }
}
