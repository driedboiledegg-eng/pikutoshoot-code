using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// （DeadSkills.cs から分けた。Unity は MonoBehaviour のクラス名とファイル名が同じでないと Prefab に保存できない）
public class CurseSkill : DragSkillBase
{
    public override void CollectHighlights(List<Component> into) { Transform t = Target(); if (t != null) into.Add(t); }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(0.5f, 0.2f, 0.6f, 0.95f);
    public float seconds = 20f, taken = 1.3f, range = 7f;
    bool hooked; readonly HashSet<EnemyController> cursed = new HashSet<EnemyController>(); float cursedUntil;

    Transform Target()
    {
        Vector2 d = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;
        Transform best = null; float bs = float.MaxValue;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, range))
        {
            Vector2 rel = c.transform.position - CasterPosition;
            float score = Vector2.Angle(d, rel) + rel.magnitude * 5f;
            if (score < bs) { bs = score; best = c.transform; }
        }
        return best;
    }
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        AimPreview.ShowLane(CasterTransform, d, range, 0.3f, endCircle: true, endRadius: 0.6f);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override bool AIWantsToCast() => NearestOpponent(range) != null;
    protected override void Start() { base.Start(); if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; } }
    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    protected override void OnActivate()
    {
        Transform t = Target();
        if (t == null) return;
        float dur = seconds * Dur(LevelData);
        cursedUntil = Time.time + dur;
        Apply(t, dur);
    }

    void Apply(Transform t, float dur)
    {
        Component c = (Component)t.GetComponent<EnemyController>() ?? t.GetComponent<PlayerController>();
        if (c == null) return;
        SkillStatus.Of(c).Add(dur, damageTaken: taken * (currentLevel >= 5 ? 1.15f : 1f));
        if (c is EnemyController e) cursed.Add(e);
        SkillFx.Burst(t.position, 0.3f, 1.4f, SkillColor, 0.5f, SkillFx.Glow);
        SkillParticles.Burst(t.position + Vector3.up * 0.5f, SkillColor, 8, 1.5f, 0.5f, 0.09f);
    }

    // 呪われた敵が倒れると近くの敵へ移る
    void OnDied(EnemyController e)
    {
        if (e == null || !cursed.Remove(e) || Time.time >= cursedUntil || IsEnemyCast) return;
        EnemyController next = null; float bd = 4f;
        foreach (EnemyController o in EnemyController.Active)
        {
            if (o == null || o == e || o.IsDeadNow || cursed.Contains(o)) continue;
            float d = Vector2.Distance(e.transform.position, o.transform.position);
            if (d < bd) { bd = d; next = o; }
        }
        if (next != null) { Chapter4Runner.Line(e.transform.position, next.transform.position, SkillColor, 0.05f, 0.3f); Apply(next.transform, cursedUntil - Time.time); }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { o.Add(("受けるダメージ", Mul(taken * (level >= 5 ? 1.15f : 1f)))); o.Add(("続く", Sec(seconds * Dur(lv)))); }
}
