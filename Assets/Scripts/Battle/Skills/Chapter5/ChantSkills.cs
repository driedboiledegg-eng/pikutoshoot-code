using System.Collections.Generic;
using UnityEngine;

// ★ 5章：詠唱のスキル（詠唱の研究者・魔力の研究者。2026-11-02）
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
