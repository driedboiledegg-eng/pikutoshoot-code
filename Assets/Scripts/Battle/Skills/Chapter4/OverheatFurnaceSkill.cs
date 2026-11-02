using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 4章：過熱炉（機関士。2026-11-02）
//   duration 秒、全部の武器の攻撃の間隔が半分（速さ×2）。終わると全部の武器が stall 秒止まる（オーバーヒート）
//   敵が使うと、周りの仲間が速く攻め、その後の stall 秒は止まる（そこが攻め時）
//   Lv3：時間+30%　Lv5：止まる時間が半分
public class OverheatFurnaceSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.5f, 0.2f, 0.9f);

    [Header("=== 過熱炉 ===")]
    public float duration = 8f;
    public float speed = 2f;
    public float stall = 4f;
    [Tooltip("敵が使う時に、速くする仲間の半径")]
    public float allyRadius = 3.5f;

    protected override void OnActivate()
    {
        float dur = duration * Dur(LevelData);
        float stop = stall * (currentLevel >= 5 ? 0.5f : 1f);
        List<Component> targets = IsEnemyCast ? SkillEffects.AlliesIn(caster, CasterPosition, allyRadius) : new List<Component>();
        if (!IsEnemyCast && player != null) targets.Add(player);
        foreach (Component c in targets)
        {
            SkillStatus.Of(c).Add(dur, speed: speed);
            if (c is EnemyController e) e.StartCoroutine(e.ApplyBuff(1.3f, dur));
            SkillFx.Burst(c.transform.position, 0.4f, 1.8f, SkillColor, 0.4f, SkillFx.Glow);
        }
        StartCoroutine(Overheat(targets, dur, stop));
    }

    IEnumerator Overheat(List<Component> targets, float dur, float stop)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            if (Random.value < 0.3f)
                foreach (Component c in targets)
                    if (c != null) SkillParticles.Burst(c.transform.position + Vector3.up * 0.3f, new Color(1f, 0.6f, 0.3f, 0.9f), 1, 1.5f, 0.3f, 0.07f);
            yield return null;
        }
        foreach (Component c in targets)
        {
            if (c == null) continue;
            Vector3 p = c.transform.position;
            SkillFx.Burst(p, 0.4f, 2f, new Color(1f, 1f, 1f, 0.8f), 0.5f, SkillFx.Glow);
            SkillParticles.Burst(p + Vector3.up * 0.3f, new Color(0.95f, 0.95f, 1f, 0.8f), 16, 2.5f, 0.8f, 0.2f, -1f);
            if (c is PlayerController pc) SkillStatus.Of(pc).Add(stop, speed: 0.02f);
            else SkillStatus.Of(c).Stun(stop);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("速さ", Mul(speed)));
        o.Add(("続く", Sec(duration * Dur(lv))));
        o.Add(("止まる", Sec(stall * (level >= 5 ? 0.5f : 1f))));
    }
}
