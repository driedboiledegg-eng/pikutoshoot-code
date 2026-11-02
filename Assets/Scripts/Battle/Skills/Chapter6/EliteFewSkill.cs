using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （LeaderSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class EliteFewSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(0.4f, 0.6f, 1f, 0.9f);
    public float power = 1.2f;
    public int maxWeapons = 3;
    float tick;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        float p = power * (1f + 0.02f * (currentLevel - 1));
        if (IsEnemyCast) { SkillStatus.Of(caster.Transform).Keep(this, 0.45f, power: p); return; }
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null || player == null) return;
        int n = 0;
        foreach (WeaponBase w in slots.ActiveWeapons) if (w != null && w.gameObject.activeInHierarchy) n++;
        if (n <= maxWeapons) SkillStatus.Of(player).Keep(this, 0.45f, power: p);
    }

    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(($"武器{maxWeapons}本以下で", Mul(power * (1f + 0.02f * (level - 1)))));
    }
}
