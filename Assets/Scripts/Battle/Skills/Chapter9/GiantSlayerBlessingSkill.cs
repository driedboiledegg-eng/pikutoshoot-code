using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （BeastSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class GiantSlayerBlessingSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.5f, 0.9f);
    public float bonus = 0.15f;
    float tick;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        if (!IsEnemyCast) Chapter9Field.KeepGiantSlayer(0.5f);
        else SkillStatus.Of(caster.Transform).Keep(this, 0.45f, power: 1f + bonus);
    }
    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("大きい敵へ", $"+{bonus * 100f:0}%")); }
}
