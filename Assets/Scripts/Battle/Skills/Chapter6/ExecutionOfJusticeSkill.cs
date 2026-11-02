using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （LeaderSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class ExecutionOfJusticeSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        foreach (EnemyController e in EnemyController.Active) if (e != null && e.HPRatio < 0.5f) into.Add(e);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 1f, 0.9f, 0.9f);
    public float seconds = 8f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Chapter6Field.Execution(IsEnemyCast, dur);
        if (IsEnemyCast && player != null) StartCoroutine(Judge(dur));
        SkillFx.Burst(CasterPosition, 0.5f, 3f, SkillColor, 0.5f, SkillFx.Glow);
    }

    // 敵が使う：プレイヤーのHPが半分以下の間、受けるダメージ×2
    IEnumerator Judge(float dur)
    {
        float t = 0f;
        while (t < dur && player != null)
        {
            if (player.HPRatio < 0.5f) SkillStatus.Of(player).Keep(this, 0.35f, damageTaken: 2f);
            t += 0.25f;
            yield return new WaitForSeconds(0.25f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HP半分以下の敵へ", "×2"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}
