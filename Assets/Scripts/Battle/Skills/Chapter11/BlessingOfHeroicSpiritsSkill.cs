using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DeadSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class BlessingOfHeroicSpiritsSkill : AutoSkillBase
{
    protected override Color SkillColor => new Color(0.6f, 0.95f, 1f, 0.95f);
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override float PlayerChargeTime => 0f;
    protected override float DefaultEnemyWindup => 0f;
    public float ghostSeconds = 10f;
    public int killsToRevive = 5;
    public float reviveRatio = 0.3f;
    bool armed, inGhost, usedThisBattle; int kills; bool hooked;

    protected override void Start() { base.Start(); if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; } }
    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    // 戦いの始めに1回だけ「構える」（倒れるダメージでHPが1残る）
    protected override bool CheckCondition() => !armed && !usedThisBattle && CasterAlive && !IsEnemyCast;
    protected override bool AIWantsToCast() => !armed && !usedThisBattle && CasterAlive;

    protected override void OnActivate()
    {
        if (armed || usedThisBattle) return;
        armed = true;
        SkillStatus st = SkillStatus.Of(caster.Transform);
        st.ArmLastStand(ghostSeconds * Dur(LevelData));
        st.OnLastStand += OnGhost;
        SkillFx.Burst(CasterPosition, 0.3f, 1.6f, SkillColor, 0.5f, SkillFx.Glow);
    }

    void OnGhost()
    {
        if (inGhost) return;
        inGhost = true; usedThisBattle = true; kills = 0;
        float dur = ghostSeconds * Dur(LevelData);
        SkillFx.Burst(CasterPosition, 0.5f, 3f, SkillColor, 0.8f, SkillFx.Glow);
        StartCoroutine(Ghost(dur));
    }

    IEnumerator Ghost(float dur)
    {
        float t = 0f;
        SpriteRenderer[] rs = CasterTransform != null ? CasterTransform.GetComponentsInChildren<SpriteRenderer>() : null;
        if (rs != null) foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(0.6f, 0.95f, 1f, 0.6f);
        int need = killsToRevive - (currentLevel >= 5 ? 2 : 0);
        while (t < dur && CasterAlive)
        {
            t += Time.deltaTime;
            if (Random.value < 0.4f) SkillParticles.Burst(CasterPosition + (Vector3)(Random.insideUnitCircle * 0.5f), SkillColor, 1, 1f, 0.5f, 0.07f, -0.5f);
            if (kills >= need)
            {
                if (rs != null) foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
                caster.Heal(caster.MaxHP * reviveRatio);
                SkillFx.Burst(CasterPosition, 0.4f, 2.6f, SkillColor, 0.6f, SkillFx.Glow);
                inGhost = false;
                yield break;
            }
            yield return null;
        }
        if (rs != null) foreach (SpriteRenderer r in rs) if (r != null) r.color = Color.white;
        inGhost = false;
        if (!CasterAlive) yield break;
        if (IsEnemyCast) { if (caster is EnemySkillCaster ec && ec.Enemy != null) ec.Enemy.TakeDamage(ec.Enemy.maxHP * 3f, 1f, false, WeaponElement.Magic); }
        else if (player != null) player.ForceDown();
    }

    void OnDied(EnemyController e) { if (inGhost) kills++; }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("倒れた後", $"霊として{Sec(ghostSeconds * Dur(lv))}")); o.Add(("起き上がる", $"敵を{killsToRevive - (level >= 5 ? 2 : 0)}体倒すとHP{Pct(reviveRatio)}"));
    }
}
