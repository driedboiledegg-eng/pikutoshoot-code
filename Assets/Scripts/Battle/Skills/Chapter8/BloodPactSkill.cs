using System.Collections.Generic;
using UnityEngine;

// （BloodSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   血の契約（BloodPact）：最大HPの15%を払い、最大MPの40%を回復（敵が使うと、周りの仲間のスキルがすぐ使える）
//   血の刃（BloodBlade）：最大HPの10%を払い、seconds 秒、全部の攻撃に出血（Chapter8Field.Bleed）
//   武神の降臨（Descent）：seconds 秒、全部の武器の一撃に最大HP×rate が足される（Chapter8Field.Descent）
//   不眠の行（SleeplessVigil・常時）：戦いが長いほど攻撃が上がる（60秒で +max）
//   救済（Salvation）：HPが少ないほど多く回復（30%以下なら40%、70%以上なら10%）。敵が使うと、いちばん傷ついた仲間を回復
public class BloodPactSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.9f, 0.15f, 0.25f, 0.9f);
    public float mpRatio = 0.4f;
    public float allyRadius = 4f;

    protected override void OnActivate()
    {
        float r = mpRatio * (currentLevel >= 5 ? 1.25f : 1f);
        if (!IsEnemyCast)
        {
            if (player != null) player.RecoverMPInstant(player.MaxMP * r);
            SkillFx.Burst(CasterPosition, 0.4f, 2f, new Color(0.4f, 0.6f, 1f, 0.8f), 0.5f, SkillFx.Glow);
            return;
        }
        // 敵：周りの仲間のスキルの待ち時間を大きく進める
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || Vector2.Distance(e.transform.position, CasterPosition) > allyRadius) continue;
            EnemySkillController c = e.GetComponent<EnemySkillController>();
            if (c == null) continue;
            foreach (EnemySkillSlot slot in c.skillSlots) if (slot != null && slot.skill != this) slot.cooldownTimer += 6f;
            SkillParticles.Burst(e.transform.position + Vector3.up * 0.4f, SkillColor, 6, 1.5f, 0.4f, 0.08f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HPを払う", Pct(hpCostRatio)));
        o.Add(("MPを回復", Pct(mpRatio * (level >= 5 ? 1.25f : 1f))));
    }
}
