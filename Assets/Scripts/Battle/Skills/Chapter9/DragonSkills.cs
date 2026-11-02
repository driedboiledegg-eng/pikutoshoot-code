using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 9章：炎と行進のスキル（2026-11-02）
//   竜の息（DragonBreath）：狙った向きの扇に炎。当たった相手は燃え、大きい敵ほど長く燃える（巨大生物は3倍）
//   竜の大息（GreatDragonBreath）：竜の息の上位。画面の半分を焼き、燃やす（扇がとても広い）
//   巨獣の行進（MarchOfGiants）：巨大生物の影が画面をゆっくり横切り、通った相手全部に大ダメージ
public class DragonBreathSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Vector2 d;
        if (!AimPreviewDirection(out d)) { Transform t = NearestOpponent(); d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
        d.Normalize();
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(range))) if (InCone(c.transform.position, d)) into.Add(c);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.5f, 0.2f, 0.95f);
    public float range = 5f;
    public float halfAngle = 35f;
    public float burnSeconds = 3f;
    public Sprite coneSprite;

    bool InCone(Vector3 p, Vector2 d)
    {
        Vector2 rel = p - CasterPosition;
        return rel.magnitude <= LeveledRadius(range) && Vector2.Angle(d, rel) <= halfAngle;
    }
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(range), Mathf.Tan(halfAngle * Mathf.Deg2Rad) * LeveledRadius(range));
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;

    protected override void OnActivate()
    {
        float damage = CalculateDamage(LevelData);
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        float r = LeveledRadius(range);
        StartCoroutine(Flames(dir, r));
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, r))
        {
            if (!InCone(c.transform.position, dir)) continue;
            SkillEffects.Damage(c, damage);
            bool big = c is EnemyController e && Chapter9Hits.IsBig(e);
            float burn = burnSeconds * (big ? 3f : 1f) * (currentLevel >= 5 ? 1.3f : 1f);
            Chapter9Burn(c, burn, damage * 0.1f);
        }
    }

    static void Chapter9Burn(Component c, float seconds, float tick)
    {
        // 5章の「燃える」を使う（回復が効かなくなる）
        WeaponData d = ScriptableObject.CreateInstance<WeaponData>();
        d.burnSeconds = seconds;
        if (c is EnemyController e) Chapter5Hits.OnHitEnemy(d, e, tick / 0.15f, null, e.transform.position, WeaponElement.Magic);
        else if (c is PlayerController p) Chapter5Hits.OnHitPlayer(d, p, tick / 0.08f, null);
        Object.Destroy(d);
    }

    IEnumerator Flames(Vector2 dir, float r)
    {
        Vector3 from = CasterPosition;
        for (int i = 0; i < 12; i++)
        {
            float k = (i + 1) / 12f;
            float a = Random.Range(-halfAngle, halfAngle) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(dir.x * Mathf.Cos(a) - dir.y * Mathf.Sin(a), dir.x * Mathf.Sin(a) + dir.y * Mathf.Cos(a));
            SkillFx.Burst(from + (Vector3)(d * r * k), 0.3f, 0.8f + k * 1.2f, SkillColor, 0.35f, coneSprite != null && i == 0 ? coneSprite : SkillFx.Glow);
            SkillParticles.Burst(from + (Vector3)(d * r * k), SkillColor, 6, 2f, 0.4f, 0.12f, 1f);
            yield return new WaitForSeconds(0.03f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("届く", $"{range * Rng(lv):0.#}・扇{halfAngle * 2f:0}°")); o.Add(("燃える", $"{Sec(burnSeconds)}（大きい敵は3倍）"));
    }
}

public class MarchOfGiantsSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 12f)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.4f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => new Color(0.35f, 0.3f, 0.3f, 0.9f);
    public Sprite shadowSprite;
    public float speed = 2.2f;
    public float width = 2.2f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, 10f, width);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(10f) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        StartCoroutine(March(dir, CalculateDamage(LevelData) * (currentLevel >= 5 ? 1.4f : 1f)));
    }

    IEnumerator March(Vector2 dir, float damage)
    {
        GameObject go = new GameObject("GiantShadow");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = shadowSprite != null ? shadowSprite : SkillFx.Glow;
        sr.color = new Color(0.1f, 0.1f, 0.15f, 0.6f);
        RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 50;
        float k = width * 1.4f / Mathf.Max(0.01f, sr.sprite.bounds.size.x);
        go.transform.localScale = new Vector3(k * (dir.x < 0f ? -1f : 1f), k, 1f);
        Vector3 start = CasterPosition - (Vector3)(dir * 4f);
        go.transform.position = start;
        HashSet<Component> hit = new HashSet<Component>();
        float traveled = 0f;
        while (traveled < 18f)
        {
            float step = speed * Time.deltaTime;
            traveled += step;
            go.transform.position += (Vector3)(dir * step);
            if (Time.frameCount % 8 == 0) CameraShake.Shake(0.03f, 0.1f);
            foreach (Component c in SkillEffects.OpponentsIn(caster, go.transform.position, width))
            {
                if (hit.Contains(c)) continue;
                hit.Add(c);
                SkillEffects.Damage(c, damage);
                SkillEffects.Push(c, c.transform.position - go.transform.position, 2.5f);
                SkillFx.Burst(c.transform.position, 0.3f, 1.6f, SkillColor, 0.3f);
            }
            yield return null;
        }
        Destroy(go);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("通った敵へ", $"{CalculateDamage(lv) * (level >= 5 ? 1.4f : 1f):0}")); }
}
