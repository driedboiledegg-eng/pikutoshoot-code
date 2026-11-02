using System.Collections.Generic;
using UnityEngine;

// ★ 4章：反動砲（反動砲の砲手。2026-11-02）
//   狙った向きの扇の中の相手を、大きく後ろへ吹き飛ばす。前衛が後衛にぶつかってダメージ。撃った反動で、守りの武器が stall 秒止まる
//   敵が使うと、こちらの回る武器が押し出されて少しの間遅くなる（守りの武器は止まる）。撃つ合図の間に砲手を倒す
//   Lv3：扇が広い　Lv5：止まる時間が半分
public class RecoilCannonSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Vector2 d;
        if (!AimPreviewDirection(out d)) { Transform t = NearestOpponent(); d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
        d.Normalize();
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(range)))
            if (InCone(c.transform.position, d)) into.Add(c);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Crouch;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.75f, 0.4f, 0.9f);

    [Header("=== 反動砲 ===")]
    public float range = 5f;
    public float halfAngle = 30f;
    public float knockback = 5f;
    public float stall = 3f;
    [Tooltip("押された相手がぶつかった相手に与えるダメージ（スキルのダメージに掛ける）")]
    public float collisionRate = 0.8f;

    float Angle => halfAngle * (currentLevel >= 3 ? 1.4f : 1f);
    bool InCone(Vector3 p, Vector2 d)
    {
        Vector2 rel = p - CasterPosition;
        return rel.magnitude <= LeveledRadius(range) && Vector2.Angle(d, rel) <= Angle;
    }

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(range), Mathf.Tan(Angle * Mathf.Deg2Rad) * LeveledRadius(range));
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;

    protected override void OnActivate()
    {
        float damage = CalculateDamage(LevelData);
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        Vector3 from = CasterPosition;
        float r = LeveledRadius(range);
        SkillFx.Burst(from + (Vector3)(dir * r * 0.5f), 0.6f, r * 1.6f, new Color(1f, 0.85f, 0.5f, 0.6f), 0.35f, SkillFx.Glow);
        SkillParticles.Burst(from + (Vector3)(dir * 0.6f), new Color(0.9f, 0.9f, 0.95f, 0.8f), 24, 6f, 0.5f, 0.18f);
        CameraShake.Shake(0.1f, 0.2f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 0.9f);

        List<Component> hit = new List<Component>();
        foreach (Component c in SkillEffects.OpponentsIn(caster, from, r)) if (InCone(c.transform.position, dir)) hit.Add(c);
        foreach (Component c in hit)
        {
            SkillEffects.Damage(c, damage);
            SkillEffects.Push(c, dir, knockback);
            if (c is EnemyController e) Collide(e, dir, damage * collisionRate);
        }
        if (IsEnemyCast)
        {
            // こちらの武器が押し出される：守りの武器は止まり、ほかは遅くなる
            Chapter4Field.StunPlayerDefense(stall);
            if (player != null) SkillStatus.Of(player).Add(stall * 0.7f, speed: 0.5f);
        }
        else Chapter4Field.StunPlayerDefense(stall * (currentLevel >= 5 ? 0.5f : 1f));
    }

    // 押された敵の先にいる敵にもダメージ
    static void Collide(EnemyController pushed, Vector2 dir, float damage)
    {
        Vector3 o = pushed.transform.position;
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e == pushed || e.IsDeadNow || e.IsCharmed) continue;
            Vector2 rel = e.transform.position - o;
            float along = Vector2.Dot(rel, dir);
            float side = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
            if (along < 0f || along > 2.2f || side > 0.8f) continue;
            e.TakeDamage(damage);
            e.OnMeleeHit(dir, false, 2f);
            SkillFx.Burst(e.transform.position, 0.3f, 1.2f, new Color(1f, 0.85f, 0.5f, 0.8f), 0.25f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("届く", $"{range * Rng(lv):0.#}"));
        o.Add(("扇", $"{Angle * 2f:0}°"));
        o.Add(("守りが止まる", Sec(stall * (level >= 5 ? 0.5f : 1f))));
    }
}
