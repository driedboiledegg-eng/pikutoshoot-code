using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class EbbAndFlowSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.4f, 0.7f, 1f, 0.95f);

    protected override bool AIWantsToCast() => caster != null && caster.HPRatio < 0.45f;

    protected override void OnActivate()
    {
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.4f, 2.4f, new Color(0.9f, 0.3f, 0.4f, 0.8f), 0.5f, SkillFx.Glow);
        SkillFx.Burst(p, 0.4f, 2.4f, SkillColor, 0.7f, SkillFx.Glow);
        if (IsEnemyCast)
        {
            if (caster is EnemySkillCaster ec && ec.Enemy != null) ec.Enemy.HealHP(ec.Enemy.maxHP * 0.5f);
            return;
        }
        if (player == null) return;
        float hp = player.HPRatio, mp = player.MPRatio;
        // HPの割合とMPの割合を入れ替える
        float newHp = Mathf.Max(0.05f, mp), newMp = hp;
        float dh = newHp * player.MaxHP - player.MaxHP * hp;
        if (dh >= 0f) player.Heal(dh); else player.PayHP(-dh);
        player.ConsumeMP(Mathf.FloorToInt(player.CurrentMP));
        player.RecoverMPInstant(player.MaxMP * newMp);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("HPとMP", "割合を入れ替える")); }
}
