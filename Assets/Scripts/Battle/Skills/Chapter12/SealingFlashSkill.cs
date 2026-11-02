using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （Chapter12Field.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
// 封印の一閃：なぞった向きへ大きな一閃。当たった敵を封印（動けない）し、鎖の光でつなぐ。子孫は第2形態になってから使う
public class SealingFlashSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Vector2 d;
        if (!AimPreviewDirection(out d)) { Transform t = NearestOpponent(); d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
        d.Normalize();
        Vector2 o = CasterPosition;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(length) + 1f))
        {
            Vector2 p = (Vector2)c.transform.position - o;
            float along = Vector2.Dot(p, d);
            if (along > 0f && along <= LeveledRadius(length) && Mathf.Abs(d.x * p.y - d.y * p.x) <= width) into.Add(c);
        }
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Attack;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(0.85f, 0.95f, 1f, 0.95f);
    public float length = 7f, width = 1.3f, sealSeconds = 2.5f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(length), width * 1.6f);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => (!IsEnemyCast || Chapter12Field.Phase2 || !(caster is EnemySkillCaster ec && ec.Enemy != null && ec.Enemy.GetComponent<GuardianMembrane>() != null)) && NearestOpponent(length) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        float len = LeveledRadius(length), damage = CalculateDamage(LevelData), seal = sealSeconds * Dur(LevelData);
        Vector3 from = CasterPosition, to = from + (Vector3)(dir * len);
        Chapter4Runner.Line(from, to, SkillColor, 0.2f, 0.35f);
        Chapter4Runner.Line(from + Vector3.up * 0.1f, to + Vector3.up * 0.1f, new Color(1f, 0.95f, 0.6f, 0.9f), 0.08f, 0.35f);
        CameraShake.Shake(0.15f, 0.3f);
        Sound.PlayFirst("slash", Sound.SkillCast, 1f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, from, len + 1f))
        {
            Vector2 rel = c.transform.position - from;
            float along = Vector2.Dot(rel, dir);
            if (along < 0f || along > len || Mathf.Abs(dir.x * rel.y - dir.y * rel.x) > width) continue;
            SkillEffects.Damage(c, damage);
            SkillEffects.Stun(c, seal);
            MeleeImpactEffect.PlaySlash(c.transform.position + Vector3.up * 0.15f, dir, WeaponElement.Magic, true);
            // 鎖の光
            Vector3 p = c.transform.position;
            Chapter4Runner.Line(p + new Vector3(-0.5f, 0.3f), p + new Vector3(0.5f, -0.2f), new Color(0.7f, 0.85f, 1f, 0.9f), 0.05f, seal);
            Chapter4Runner.Line(p + new Vector3(-0.5f, -0.2f), p + new Vector3(0.5f, 0.3f), new Color(0.7f, 0.85f, 1f, 0.9f), 0.05f, seal);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("届く", $"{length * Rng(lv):0.#}")); o.Add(("封印", Sec(sealSeconds * Dur(lv)))); }
}
