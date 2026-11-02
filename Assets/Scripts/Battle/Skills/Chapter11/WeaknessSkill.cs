using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DeadSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class WeaknessSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, AimPoint(), LeveledRadius(radius))) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.4f, 0.45f, 0.55f, 0.95f);
    public float radius = 2.4f, distance = 4f, seconds = 8f, power = 0.7f;
    Vector3 aimWorld;
    Vector3 AimPoint()
    {
        if (fireDirection.sqrMagnitude > 0.0001f) return CasterPosition + (Vector3)(fireDirection.normalized * distance);
        Transform t = NearestOpponent();
        return t != null ? t.position : CasterPosition + Vector3.up * distance;
    }
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, distance, 0.3f, endCircle: true, endRadius: LeveledRadius(radius));
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction) { aimWorld = worldPos; }
    protected override bool AIWantsToCast() => NearestOpponent(distance + radius) != null;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Vector3 at = IsEnemyCast && aimWorld != Vector3.zero ? aimWorld : AimPoint();
        MagicCircleFx.Spawn(at, LeveledRadius(radius) * 2f, SkillFx.A(SkillColor, 0.7f), CastCircle.Value, 0.8f, unfold: 0.2f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, LeveledRadius(radius))) { SkillStatus.Of(c).Add(dur, power: power); SkillParticles.Burst(c.transform.position + Vector3.up * 0.4f, SkillColor, 6, 1.2f, 0.5f, 0.08f, 1f); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("攻撃", Mul(power))); o.Add(("続く", Sec(seconds * Dur(lv)))); }
}
