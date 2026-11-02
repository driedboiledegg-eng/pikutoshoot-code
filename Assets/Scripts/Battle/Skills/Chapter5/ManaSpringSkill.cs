using System.Collections.Generic;
using UnityEngine;

// （ChantSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class ManaSpringSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(0.5f, 0.75f, 1f, 0.9f);
    public float power = 1.15f;
    public float allyRadius = 4f;
    float tick;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        float p = power * (1f + 0.02f * (currentLevel - 1));
        if (!IsEnemyCast)
        {
            if (player == null || player.MPRatio < 0.999f) return;
            SkillStatus.Of(player).Keep(this, 0.45f, power: p);
            if (Random.value < 0.4f) SkillParticles.Burst(player.transform.position + Vector3.up * 0.3f, SkillColor, 1, 0.8f, 0.5f, 0.07f);
            return;
        }
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && Vector2.Distance(e.transform.position, CasterPosition) <= allyRadius) SkillStatus.Of(e).Keep(this, 0.45f, power: p);
    }

    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("MP満タンの間", Mul(power * (1f + 0.02f * (level - 1)))));
    }
}
