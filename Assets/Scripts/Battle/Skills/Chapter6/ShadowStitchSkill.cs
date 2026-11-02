using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （LeaderSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class ShadowStitchSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        foreach (Component c in SkillEffects.OpponentsIn(caster, AimPoint(), LeveledRadius(radius))) into.Add(c);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.3f, 0.2f, 0.4f, 0.95f);
    public float radius = 2.2f, distance = 4f, seconds = 3f;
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
        float r = LeveledRadius(radius);
        float dur = seconds * Dur(LevelData) * (currentLevel >= 5 ? 1.3f : 1f);
        Vector3 at = IsEnemyCast && aimWorld != Vector3.zero ? aimWorld : AimPoint();
        MagicCircleFx.Spawn(at, r * 2f, SkillFx.A(SkillColor, 0.8f), CastCircle.Value, dur, unfold: 0.2f);
        SkillParticles.Burst(at, SkillColor, 16, 2.5f, 0.5f, 0.1f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, r))
        {
            if (c is EnemyController e) StartCoroutine(Pin(e, dur));
            else if (c is PlayerController pc) SkillStatus.Of(pc).Add(dur, speed: 0.5f);
            Chapter4Runner.Line(c.transform.position + Vector3.up * 1.2f, c.transform.position, SkillColor, 0.05f, 0.4f);
        }
    }

    static IEnumerator Pin(EnemyController e, float dur)
    {
        float t = 0f;
        while (t < dur && e != null && !e.IsDeadNow)
        {
            e.PauseMovement(0.3f);
            t += 0.2f;
            yield return new WaitForSeconds(0.2f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"{radius * Rng(lv):0.#}"));
        o.Add(("止める", Sec(seconds * Dur(lv) * (level >= 5 ? 1.3f : 1f))));
    }
}
