using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 4章：吹雪の帳（雪原の斥候。2026-11-02）
//   duration 秒、吹雪を起こす。相手の弾と相手の動きが半分の速さになる。その間、自分の側の遠距離の武器の射程も半分（Chapter4Field）
//   敵が使うと、こちらの弾が遅く、遠距離の射程が半分。近接の武器と守りで耐える
//   Lv3：時間+30%　Lv5：吹雪の中の相手が少しずつ凍えてダメージ
public class BlizzardVeilSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 12f)) into.Add(c);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.8f, 0.92f, 1f, 0.9f);

    [Header("=== 吹雪の帳 ===")]
    public float duration = 6f;

    protected override void OnActivate()
    {
        float dur = duration * Dur(LevelData);
        Chapter4Field.Blizzard(!IsEnemyCast, dur);
        StartCoroutine(Snow(dur, currentLevel >= 5 ? CalculateDamage(LevelData) * 0.15f : 0f));
    }

    IEnumerator Snow(float dur, float tickDamage)
    {
        float t = 0f, tick = 0f;
        Vector3 center = CasterPosition;
        SkillFx.Burst(center, 0.5f, 14f, new Color(0.9f, 0.95f, 1f, 0.35f), 0.8f, SkillFx.Glow);
        while (t < dur)
        {
            t += Time.deltaTime; tick += Time.deltaTime;
            Camera cam = Camera.main;
            Vector3 top = cam != null ? cam.transform.position + new Vector3(Random.Range(-4f, 4f), 6f, 10f) : center + Vector3.up * 6f;
            top.z = 0f;
            for (int i = 0; i < 3; i++)
                SkillParticles.Burst(top + new Vector3(Random.Range(-4f, 4f), Random.Range(-6f, 0f), 0f), new Color(1f, 1f, 1f, 0.8f), 1, 0.6f, 1.2f, 0.07f, -2.5f);
            if (tickDamage > 0f && tick >= 0.5f)
            {
                tick = 0f;
                foreach (Component c in SkillEffects.OpponentsIn(caster, center, 12f)) SkillEffects.Damage(c, tickDamage);
            }
            yield return null;
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("相手の弾・動き", Mul(Chapter4Field.BlizzardSlow)));
        o.Add(("自分の遠距離の射程", "半分"));
        o.Add(("続く", Sec(duration * Dur(lv))));
    }
}
