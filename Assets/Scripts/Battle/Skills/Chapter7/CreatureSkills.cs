using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 7章：原生生物のスキル（2026-11-02）
//   擬態（Mimicry・自動）：HPが50%を切ると seconds 秒、狙われなくなる（範囲の攻撃は当たる）。プレイヤーは姿を隠す（羽隠れと同じ）
//   丸呑み（SwallowWhole）：敵1体を seconds 秒飲み込んで戦いから外し、吐き出す時に大ダメージ（ボスは飲めない）。敵が使うと、こちらの武器を1本飲み込む
public class MimicrySkill : AutoSkillBase
{
    protected override Color SkillColor => new Color(0.5f, 0.7f, 0.4f, 0.9f);
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.2f;
    protected override float PlayerChargeTime => 0.2f;
    public float seconds = 4f;
    public float hpBelow = 0.5f;

    protected override bool CheckCondition() => caster != null && caster.HPRatio < hpBelow;
    protected override bool AIWantsToCast() => CheckCondition();

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        if (IsEnemyCast) Chapter7Field.Hide(caster.Transform, dur);
        else SkillStatus.HidePlayer(dur);
        StartCoroutine(Fade(dur));
    }

    IEnumerator Fade(float dur)
    {
        Transform t = CasterTransform;
        SpriteRenderer[] rs = t != null ? t.GetComponentsInChildren<SpriteRenderer>() : null;
        if (rs == null) yield break;
        foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(r.color.r, r.color.g, r.color.b, 0.3f);
        yield return new WaitForSeconds(dur);
        foreach (SpriteRenderer r in rs) if (r != null) r.color = new Color(r.color.r, r.color.g, r.color.b, 1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HPが", $"{hpBelow * 100f:0}%を切ると"));
        o.Add(("狙われない", Sec(seconds * Dur(lv))));
    }
}

public class SwallowWholeSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { Transform t = Target(); if (t != null) into.Add(t); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.4f, 0.6f, 0.3f, 0.9f);
    public float seconds = 5f;
    public float range = 3.5f;
    public Sprite jawSprite;

    Transform Target()
    {
        if (IsEnemyCast)
        {
            WeaponSlotManager slots = WeaponSlotManager.Instance;
            if (slots == null) return null;
            Transform best = null; float bd = range;
            foreach (WeaponBase w in slots.ActiveWeapons)
            {
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                float d = Vector2.Distance(CasterPosition, w.transform.position);
                if (d < bd) { bd = d; best = w.transform; }
            }
            return best;
        }
        Transform best2 = null; float bd2 = LeveledRadius(range);
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective || SkillEffects.IsBoss(e)) continue;
            float d = Vector2.Distance(CasterPosition, e.transform.position);
            if (d < bd2) { bd2 = d; best2 = e.transform; }
        }
        return best2;
    }

    protected override bool AIWantsToCast() => Target() != null;

    protected override void OnActivate()
    {
        Transform t = Target();
        if (t == null) return;
        StartCoroutine(Swallow(t, seconds * Dur(LevelData), CalculateDamage(LevelData) * (currentLevel >= 5 ? 1.5f : 1f)));
    }

    IEnumerator Swallow(Transform t, float dur, float damage)
    {
        Vector3 at = t.position;
        SkillFx.Burst(at, 0.3f, 2f, SkillColor, 0.4f, jawSprite != null ? jawSprite : SkillFx.Glow);
        CameraShake.Shake(0.08f, 0.15f);
        GameObject go = t.gameObject;
        go.SetActive(false);
        float left = dur;
        while (left > 0f && go != null)
        {
            left -= 0.25f;
            if (Random.value < 0.5f) SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, SkillColor, 2, 1f, 0.4f, 0.08f);
            yield return new WaitForSeconds(0.25f);
        }
        if (go == null) yield break;
        go.SetActive(true);
        go.transform.position = CasterAlive ? CasterPosition + Vector3.down * 0.8f : at;
        SkillFx.Burst(go.transform.position, 0.3f, 2.2f, SkillColor, 0.4f, SkillFx.Glow);
        EnemyController e = go.GetComponent<EnemyController>();
        if (e != null) { e.TakeDamage(damage, 0.5f, true, WeaponElement.Physical); e.OnMeleeHit(Vector2.down, true, 3f); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("飲み込む", Sec(seconds * Dur(lv))));
        o.Add(("吐き出す時", $"{CalculateDamage(lv) * (level >= 5 ? 1.5f : 1f):0}"));
    }
}
