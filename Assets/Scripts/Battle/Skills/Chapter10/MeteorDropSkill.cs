using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class MeteorDropSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, length)) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(0.6f, 0.75f, 1f, 0.95f);
    public int count = 5;
    public float length = 7f, radius = 1.0f, warn = 0.6f;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(length), radius * 2f);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(length) != null;

    protected override void OnActivate()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        StartCoroutine(Drop(dir, LeveledRadius(length), CalculateDamage(LevelData), count + (currentLevel >= 5 ? 2 : 0)));
    }

    IEnumerator Drop(Vector2 dir, float len, float damage, int n)
    {
        Vector3 from = CasterPosition + (Vector3)(dir * 1.2f);
        for (int i = 0; i < n; i++)
        {
            Vector3 at = from + (Vector3)(dir * (len - 1.2f) * i / Mathf.Max(1, n - 1));
            SkillFx.Burst(at, radius * 2f, radius * 2f, SkillFx.A(SkillColor, 0.4f), warn);
            StartCoroutine(Fall(at, damage));
            yield return new WaitForSeconds(0.25f);
        }
    }

    IEnumerator Fall(Vector3 at, float damage)
    {
        yield return new WaitForSeconds(warn);
        Chapter4Runner.Line(at + Vector3.up * 4f, at, SkillColor, 0.1f, 0.2f);
        SkillFx.Burst(at, 0.3f, radius * 2.4f, SkillColor, 0.35f, SkillFx.Glow);
        SkillParticles.Burst(at, SkillColor, 12, 3f, 0.4f, 0.1f);
        CameraShake.Shake(0.04f, 0.1f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, radius)) { SkillEffects.Damage(c, damage); SkillEffects.Push(c, c.transform.position - at, 1.5f); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("流れ星", $"{count + (level >= 5 ? 2 : 0)}つ")); o.Add(("線の長さ", $"{length * Rng(lv):0.#}")); }
}
