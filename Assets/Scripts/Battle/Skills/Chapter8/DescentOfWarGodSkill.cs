using System.Collections.Generic;
using UnityEngine;

// （BloodSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class DescentOfWarGodSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.4f, 0.9f);
    public float seconds = 10f;
    public float rate = 0.03f;
    public Sprite fistSprite;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Chapter8Field.Descent(IsEnemyCast, dur, rate * (currentLevel >= 5 ? 1.5f : 1f));
        Vector3 p = CasterPosition;
        SkillFx.Burst(p + Vector3.up * 2.5f, 1.5f, 3f, SkillColor, 0.6f, fistSprite != null ? fistSprite : SkillFx.Glow);
        SkillFx.Burst(p, 0.4f, 3f, SkillColor, 0.5f, SkillFx.Glow);
        CameraShake.Shake(0.1f, 0.2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("一撃に", $"最大HPの{rate * (level >= 5 ? 1.5f : 1f) * 100f:0.#}%"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}
