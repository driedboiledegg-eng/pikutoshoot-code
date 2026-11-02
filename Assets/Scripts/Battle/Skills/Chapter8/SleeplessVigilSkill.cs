using System.Collections.Generic;
using UnityEngine;

// （BloodSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class SleeplessVigilSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.5f, 0.9f);
    public float maxBonus = 0.15f;
    public float fullAt = 60f;
    float tick;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        float k = Mathf.Clamp01(Time.timeSinceLevelLoad / fullAt);
        float p = 1f + maxBonus * (1f + 0.1f * (currentLevel - 1)) * k;
        SkillStatus.Of(caster.Transform).Keep(this, 0.45f, power: p);
    }

    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(($"{fullAt:0}秒で", $"攻撃+{maxBonus * (1f + 0.1f * (level - 1)) * 100f:0}%"));
    }
}
