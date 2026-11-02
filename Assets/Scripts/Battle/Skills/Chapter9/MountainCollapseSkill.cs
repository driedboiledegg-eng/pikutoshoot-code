using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （BeastSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class MountainCollapseSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 20f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 1.6f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.6f, 0.55f, 0.45f, 0.95f);
    public float stun = 1f;

    protected override void OnActivate()
    {
        float damage = CalculateDamage(LevelData);
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.5f, 14f, SkillColor, 0.7f, SkillFx.Glow);
        CameraShake.Shake(0.25f, 0.45f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 1f);
        if (IsEnemyCast)
        {
            // 古亀の甲羅でだけ受けられる
            if (player == null) return;
            if (Chapter9Hits.HasGiantGuard()) { BattleEvents.RaisePlayerBlocked(player.transform.position); MeleeImpactEffect.PlayParry(player.transform.position, Vector2.up); return; }
            player.TakeDamage(damage);
            SkillEffects.Stun(player, stun);
            return;
        }
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, 20f))
        {
            SkillEffects.Damage(c, damage);
            if (c is EnemyController e && !e.isObjective) SkillEffects.Stun(e, stun * (currentLevel >= 5 ? 1.5f : 1f));
            SkillEffects.Push(c, c.transform.position - p, 2f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("気絶", Sec(stun * (level >= 5 ? 1.5f : 1f)))); }
}
