using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （SpiritSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class ManaOverloadSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { foreach (Component c in SkillEffects.OpponentsIn(caster, AimPoint(), Radius())) into.Add(c); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.5f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(0.4f, 0.6f, 1f, 0.95f);
    public float distance = 4f;
    [Tooltip("MP 100 で半径がこの値（画面の半分）。MP が少ないと小さい")]
    public float radiusAt100 = 4.5f;
    public float enemyMp = 60f;
    Vector3 aimWorld;

    float Mp => IsEnemyCast ? enemyMp : (player != null ? player.CurrentMP : 0f);
    float Radius() => Mathf.Lerp(0.8f, radiusAt100, Mathf.Clamp01(Mp / 100f)) * Rng(LevelData);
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
        AimPreview.ShowLane(CasterTransform, d, distance, 0.3f, endCircle: true, endRadius: Radius());
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction) { aimWorld = worldPos; }
    protected override bool AIWantsToCast() => NearestOpponent(distance + 3f) != null;

    protected override void OnActivate()
    {
        float mp = Mp;
        float r = Radius();
        float damage = CalculateDamage(LevelData) * (0.5f + mp / 100f);
        if (!IsEnemyCast && player != null) player.ConsumeMP(Mathf.FloorToInt(player.CurrentMP));
        Vector3 at = IsEnemyCast && aimWorld != Vector3.zero ? aimWorld : AimPoint();
        SkillFx.Burst(at, 0.5f, r * 2.2f, SkillColor, 0.5f, SkillFx.Glow);
        SkillFx.Burst(at, 0.4f, r * 2.5f, new Color(1f, 1f, 1f, 0.6f), 0.4f);
        SkillParticles.Burst(at, SkillColor, 30, 5f, 0.6f, 0.14f);
        CameraShake.Shake(0.12f + r * 0.02f, 0.3f);
        Sound.PlayFirst("explosion", Sound.EnemyHit, 1f);
        foreach (Component c in SkillEffects.OpponentsIn(caster, at, r)) { SkillEffects.Damage(c, damage); SkillEffects.Push(c, c.transform.position - at, 2.5f); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("MP", "全部使う")); o.Add(("MP100で半径", $"{radiusAt100 * Rng(lv):0.#}")); }
}
