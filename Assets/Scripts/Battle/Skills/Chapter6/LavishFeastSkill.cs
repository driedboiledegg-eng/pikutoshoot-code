using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （GoldSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class LavishFeastSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.35f, 0.9f);
    public int gold = 600;
    public float seconds = 20f;
    public float power = 1.3f, speed = 1.2f, taken = 0.8f;
    public float allyRadius = 9f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        List<Component> targets = IsEnemyCast ? SkillEffects.AlliesIn(caster, CasterPosition, allyRadius) : new List<Component>();
        if (!IsEnemyCast)
        {
            if (!Chapter6Field.TrySpend(gold)) { SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, Color.gray, 6, 1.5f, 0.3f, 0.08f); return; }
            if (player != null) targets.Add(player);
        }
        foreach (Component c in targets)
        {
            SkillStatus.Of(c).Add(dur, speed: speed, power: power, damageTaken: taken);
            SkillFx.Burst(c.transform.position, 0.4f, 1.8f, SkillColor, 0.5f, SkillFx.Glow);
        }
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.6f, SkillColor, 30, 3.5f, 0.8f, 0.1f, -2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("ゴールド", $"{gold}"));
        o.Add(("攻撃・速さ", $"{Mul(power)}・{Mul(speed)}"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}
