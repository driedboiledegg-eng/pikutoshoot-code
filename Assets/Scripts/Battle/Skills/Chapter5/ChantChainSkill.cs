using System.Collections.Generic;
using UnityEngine;

// （ChantSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class ChantChainSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(0.8f, 0.7f, 1f, 0.9f);
    public float reduce = 2f;
    public float allyRadius = 4f;
    bool hooked;
    float enemyTick;

    protected override void Start()
    {
        base.Start();
        if (!hooked) { SkillBase.PlayerSkillUsed += OnUsed; hooked = true; }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (hooked) { SkillBase.PlayerSkillUsed -= OnUsed; hooked = false; }
    }

    void OnUsed(SkillBase used)
    {
        if (IsEnemyCast || used == this || !CasterAlive) return;
        float r = reduce * (currentLevel >= 5 ? 1.5f : 1f);
        foreach (SkillBase s in FindObjectsOfType<SkillBase>())
            if (s != null && s != used && s != this && !s.IsEnemyCast && !s.IsPassive) s.ReduceCooldown(r);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.4f, SkillColor, 6, 1.5f, 0.4f, 0.08f);
    }

    protected override void Update()
    {
        base.Update();
        // 敵が持つ：周りの仲間のスキルのクールタイムが少し早く進む（0.5秒ごとに reduce×0.2 秒）
        if (!IsEnemyCast || !CasterAlive) return;
        enemyTick += Time.deltaTime;
        if (enemyTick < 0.5f) return;
        enemyTick = 0f;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || Vector2.Distance(e.transform.position, CasterPosition) > allyRadius) continue;
            EnemySkillController c = e.GetComponent<EnemySkillController>();
            if (c == null) continue;
            foreach (EnemySkillSlot slot in c.skillSlots)
                if (slot != null && slot.skill != this) slot.cooldownTimer += reduce * 0.2f;
        }
    }

    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("使うたび", $"ほかのCT −{reduce * (level >= 5 ? 1.5f : 1f):0.#}秒"));
    }
}
