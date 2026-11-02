using System.Collections.Generic;
using UnityEngine;

// （ChantSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
//   連唱（DoubleChant）：次に使うスキルが2回続けて出る（MPは1回分。seconds の間に使う）
//   詠唱連鎖（ChantChain・常時）：スキルを使うたびに、ほかのスキルのCTが reduce 秒縮む（敵が持つと、周りの仲間のスキルが早く回る）
//   魔力の泉（ManaSpring・常時）：MPが満タンの間、攻撃 ×power（敵は周りの仲間の攻撃がいつも ×power）
public class DoubleChantSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.7f, 0.85f, 1f, 0.9f);
    public float seconds = 12f;

    protected override void OnActivate()
    {
        Chapter5Field.ArmDoubleChant(IsEnemyCast, seconds * Dur(LevelData));
        SkillFx.Burst(CasterPosition, 0.4f, 2f, SkillColor, 0.5f, SkillFx.Glow);
    }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("次のスキル", "2回出る"));
        o.Add(("使える間", Sec(seconds * Dur(lv))));
    }
}
