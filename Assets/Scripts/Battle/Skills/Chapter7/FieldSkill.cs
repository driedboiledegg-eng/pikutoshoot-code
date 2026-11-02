using System.Collections.Generic;
using UnityEngine;

// ★ 7章：フィールドを置くスキル（2026-11-02）。種類は FieldZone.Kind
//   毒霧・牢獄・墨の帳・処刑場・猛毒の沼・対等の卓：ドラッグで狙った所に置く。溶岩溜まり：自分の周り（使い手に付いて動く）
//   Lv3：範囲+20%　Lv5：時間+30%
public class FieldSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        foreach (Component c in SkillEffects.OpponentsIn(caster, AimPoint(), Radius)) into.Add(c);
    }
    protected override SkillCastFx.Motif CastMotif => kind == FieldZone.Kind.Lava ? SkillCastFx.Motif.Rage : SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.9f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== フィールド ===")]
    public FieldZone.Kind kind = FieldZone.Kind.Poison;
    public float radius = 2.2f, distance = 4f, seconds = 6f;
    [Tooltip("0.8秒ごとのダメージ（毒は1つあたり）。スキルのダメージに掛ける")]
    public float tickRate = 0.15f;
    public int maxStacks = 5;
    public float growPerSecond = 0f;
    public bool aroundSelf = false;
    public Sprite look;
    public Color color = new Color(0.55f, 0.95f, 0.3f, 0.9f);
    Vector3 aimWorld;

    float Radius => LeveledRadius(radius) * (currentLevel >= 3 ? 1.2f : 1f);
    Vector3 AimPoint()
    {
        if (aroundSelf) return CasterPosition;
        if (fireDirection.sqrMagnitude > 0.0001f) return CasterPosition + (Vector3)(fireDirection.normalized * distance);
        Transform t = NearestOpponent();
        return t != null ? t.position : CasterPosition + Vector3.up * distance;
    }

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, aroundSelf ? 0.1f : distance, 0.3f, endCircle: true, endRadius: Radius);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (!aroundSelf && screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction) { aimWorld = worldPos; }
    protected override bool AIWantsToCast() => NearestOpponent(distance + radius + 1f) != null;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData) * (currentLevel >= 5 ? 1.3f : 1f);
        Vector3 at = aroundSelf ? CasterPosition : IsEnemyCast && aimWorld != Vector3.zero ? aimWorld : AimPoint();
        float tick = CalculateDamage(LevelData) * tickRate;
        FieldZone z = FieldZone.Spawn(caster, kind, at, Radius, dur, tick, look, color, aroundSelf ? CasterTransform : null);
        z.maxStacks = maxStacks; z.growPerSecond = growPerSecond;
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"{radius * Rng(lv) * (level >= 3 ? 1.2f : 1f):0.#}"));
        o.Add(("続く", Sec(seconds * Dur(lv) * (level >= 5 ? 1.3f : 1f))));
        if (kind == FieldZone.Kind.Poison || kind == FieldZone.Kind.Swamp) o.Add(("毒", $"{maxStacks}まで"));
    }
}
