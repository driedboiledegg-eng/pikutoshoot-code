using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 9章：動物と巨大生物のスキル（2026-11-02）
//   咆哮（Roar）：周りの相手の弾を全部消し、近くの相手を1秒すくませる
//   脱皮（Molt）：最大HPの15%を回復し、自分の弱体（遅い・燃える・毒・印）を全部消す
//   巨獣の足踏み（GiantStomp）：画面全体の相手を3秒遅くし、少し傷つける（弾は遅くならない）
//   巨獣の加護（GiantSlayerBlessing・常時）：大きい敵へのダメージ +15%（敵が持つと、こちらの呼び出し・おとりに強い＝攻撃×1.15）
//   山崩し（MountainCollapse）：画面全体に衝撃と1秒の気絶。大亀が使うと、古亀の甲羅でだけ受けられる大ダメージ
//   嵐（Storm）：seconds 秒、画面に横風。弾が横へ流される（敵味方とも）
//   竜の叡智（DragonsWisdom）：seconds 秒、全部の武器が強くなる（レベル+2の代わりに攻撃×1.3）。ドラゴンが使うと周りの民が強くなる
public class RoarSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, radius)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(1f, 0.8f, 0.5f, 0.9f);
    public float radius = 4f;
    public float stun = 1f;

    protected override void OnActivate()
    {
        float r = LeveledRadius(radius);
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.5f, r * 2.2f, SkillColor, 0.5f, SkillFx.Glow);
        CameraShake.Shake(0.08f, 0.2f);
        bool enemySide = IsEnemyCast;
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile b = WeaponProjectile.Active[i];
            if (b == null || b.isEnemyProjectile == enemySide) continue;
            if (Vector2.Distance(b.transform.position, p) > r) continue;
            SkillParticles.Burst(b.transform.position, SkillColor, 3, 1.5f, 0.2f, 0.07f);
            Destroy(b.gameObject);
        }
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, r * 0.6f))
        {
            if (c is EnemyController e) { if (!e.isObjective) SkillEffects.Stun(e, stun * (currentLevel >= 5 ? 1.5f : 1f)); }
            else SkillEffects.Stun(c, stun);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"{radius * Rng(lv):0.#}")); o.Add(("すくむ", Sec(stun * (level >= 5 ? 1.5f : 1f))));
    }
}

public class MoltSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.6f, 0.95f, 0.6f, 0.9f);
    public float healRatio = 0.15f;

    protected override void OnActivate()
    {
        Component t = caster != null ? caster.Transform : null;
        if (t == null) return;
        caster.Heal(caster.MaxHP * healRatio * (currentLevel >= 5 ? 1.5f : 1f));
        SkillStatus.Of(t).ClearDebuffs();
        Chapter5Hits.Cure(t); Chapter7Hits.Cure(t);
        if (t is EnemyController e) e.ApplySlow(1f, 0.1f);
        SkillFx.Burst(t.transform.position, 0.4f, 2f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(t.transform.position + Vector3.up * 0.3f, new Color(0.8f, 0.75f, 0.6f, 0.8f), 16, 2f, 0.6f, 0.12f, -1f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("回復", Pct(healRatio * (level >= 5 ? 1.5f : 1f)))); o.Add(("弱体", "全部消す"));
    }
}

public class GiantStompSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 20f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.75f, 0.6f, 0.45f, 0.9f);
    public float seconds = 3f;
    public float slow = 0.5f;
    public Sprite rippleSprite;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        float damage = CalculateDamage(LevelData);
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.5f, 10f, SkillColor, 0.6f, rippleSprite != null ? rippleSprite : SkillFx.Glow);
        CameraShake.Shake(0.15f, 0.3f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, 20f))
        {
            SkillEffects.Damage(c, damage);
            SkillEffects.Slow(c, slow, dur);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("遅く", $"{Mul(slow)}・{Sec(seconds * Dur(lv))}"));
    }
}

public class GiantSlayerBlessingSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.5f, 0.9f);
    public float bonus = 0.15f;
    float tick;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        if (!IsEnemyCast) Chapter9Field.KeepGiantSlayer(0.5f);
        else SkillStatus.Of(caster.Transform).Keep(this, 0.45f, power: 1f + bonus);
    }
    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("大きい敵へ", $"+{bonus * 100f:0}%")); }
}

public class MountainCollapseSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 20f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 1.6f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.6f, 0.55f, 0.45f, 0.95f);
    public float stun = 1f;

    protected override void OnActivate()
    {
        float damage = CalculateDamage(LevelData);
        Vector3 p = CasterPosition;
        SkillFx.Burst(p, 0.5f, 14f, SkillColor, 0.7f, SkillFx.Glow);
        CameraShake.Shake(0.25f, 0.45f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 1f);
        if (IsEnemyCast)
        {
            // 古亀の甲羅でだけ受けられる
            if (player == null) return;
            if (Chapter9Hits.HasGiantGuard()) { BattleEvents.RaisePlayerBlocked(player.transform.position); MeleeImpactEffect.PlayParry(player.transform.position, Vector2.up); return; }
            player.TakeDamage(damage);
            SkillEffects.Stun(player, stun);
            return;
        }
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, 20f))
        {
            SkillEffects.Damage(c, damage);
            if (c is EnemyController e && !e.isObjective) SkillEffects.Stun(e, stun * (currentLevel >= 5 ? 1.5f : 1f));
            SkillEffects.Push(c, c.transform.position - p, 2f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("気絶", Sec(stun * (level >= 5 ? 1.5f : 1f)))); }
}

public class StormSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Spread;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.8f, 0.9f, 1f, 0.9f);
    public float seconds = 10f;
    public float windSpeed = 2.5f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData) * (currentLevel >= 3 ? 1.3f : 1f);
        Chapter9Field.Blow(new Vector2(Random.value < 0.5f ? -windSpeed : windSpeed, 0f), dur);
        StartCoroutine(Gust(dur));
    }

    IEnumerator Gust(float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            Vector3 at = CasterPosition + new Vector3(Random.Range(-6f, 6f), Random.Range(-4f, 6f), 0f);
            SkillParticles.Burst(at, new Color(0.9f, 0.95f, 1f, 0.5f), 1, Mathf.Abs(Chapter9Field.Wind.x) * 2f, 0.5f, 0.08f);
            yield return null;
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("横風", Sec(seconds * Dur(lv) * (level >= 3 ? 1.3f : 1f)))); }
}

public class DragonsWisdomSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.2f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 0.9f, 0.5f, 0.9f);
    public float seconds = 10f;
    public float power = 1.3f;
    public float allyRadius = 8f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        List<Component> targets = IsEnemyCast ? SkillEffects.AlliesIn(caster, CasterPosition, allyRadius) : new List<Component>();
        if (!IsEnemyCast && player != null) targets.Add(player);
        foreach (Component c in targets)
        {
            SkillStatus.Of(c).Add(dur, power: power, speed: 1.1f);
            SkillFx.Burst(c.transform.position, 0.4f, 1.8f, SkillColor, 0.5f, SkillFx.Glow);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("武器", Mul(power))); o.Add(("続く", Sec(seconds * Dur(lv)))); }
}
