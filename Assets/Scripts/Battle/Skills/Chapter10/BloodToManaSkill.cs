using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class BloodToManaSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(0.6f, 0.4f, 1f, 0.9f);
    float tick;
    protected override void Update()
    {
        base.Update();
        if (!CasterAlive || IsEnemyCast) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        Chapter10Field.KeepBloodToMana(0.5f);
    }
    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("払ったHPの", "20%がMPに")); }
}
