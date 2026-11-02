using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 6章：団長のスキル（2026-11-02）
//   実力の証明（ProofOfStrength）：seconds 秒、敵を倒すたびに攻撃 +5%（最大10回）。敵が使うと、その間に倒れた仲間の数だけ強くなる
//   影縫い（ShadowStitch）：狙った所の範囲の敵を seconds 秒その場に縫い止める（動けないが攻撃はする）。プレイヤーが受けると武器が遅くなる
//   正義の執行（ExecutionOfJustice）：seconds 秒、HPが半分以下の敵へのダメージ×2
//   少数精鋭（EliteFew・常時）：装備している武器が3本以下なら攻撃 ×1.2（敵はいつも）
public class ProofOfStrengthSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rage;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => new Color(1f, 0.35f, 0.3f, 0.9f);
    public float seconds = 10f;
    public float perKill = 0.05f;
    public int maxStacks = 10;
    int stacks; float until; bool hooked;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        stacks = 0; until = Time.time + dur;
        if (!hooked) { Chapter6Field.EnemyDied += OnDied; hooked = true; }
        StartCoroutine(Hold(dur));
    }

    void OnDied(EnemyController e)
    {
        if (Time.time >= until || !CasterAlive || stacks >= maxStacks) return;
        if (IsEnemyCast == (e != null && e.CompareTag("Enemy")) == false) { }   // 敵が使う時は仲間が倒れた数、プレイヤーは倒した数（どちらも敵が倒れた数）
        stacks++;
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, SkillColor, 4 + stacks, 2f, 0.4f, 0.09f);
    }

    IEnumerator Hold(float dur)
    {
        Component t = caster != null ? caster.Transform : null;
        while (Time.time < until && t != null)
        {
            SkillStatus.Of(t).Keep(this, 0.35f, power: 1f + perKill * (currentLevel >= 5 ? 1.5f : 1f) * stacks);
            yield return new WaitForSeconds(0.25f);
        }
    }

    protected override void OnDestroy() { base.OnDestroy(); if (hooked) Chapter6Field.EnemyDied -= OnDied; }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("倒すたび", $"攻撃+{perKill * (level >= 5 ? 1.5f : 1f) * 100f:0}%（{maxStacks}回まで）"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}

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

public class ExecutionOfJusticeSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        foreach (EnemyController e in EnemyController.Active) if (e != null && e.HPRatio < 0.5f) into.Add(e);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => new Color(1f, 1f, 0.9f, 0.9f);
    public float seconds = 8f;

    protected override void OnActivate()
    {
        float dur = seconds * Dur(LevelData);
        Chapter6Field.Execution(IsEnemyCast, dur);
        if (IsEnemyCast && player != null) StartCoroutine(Judge(dur));
        SkillFx.Burst(CasterPosition, 0.5f, 3f, SkillColor, 0.5f, SkillFx.Glow);
    }

    // 敵が使う：プレイヤーのHPが半分以下の間、受けるダメージ×2
    IEnumerator Judge(float dur)
    {
        float t = 0f;
        while (t < dur && player != null)
        {
            if (player.HPRatio < 0.5f) SkillStatus.Of(player).Keep(this, 0.35f, damageTaken: 2f);
            t += 0.25f;
            yield return new WaitForSeconds(0.25f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("HP半分以下の敵へ", "×2"));
        o.Add(("続く", Sec(seconds * Dur(lv))));
    }
}

public class EliteFewSkill : SkillBase
{
    public override bool IsPassive => true;
    protected override Color SkillColor => new Color(0.4f, 0.6f, 1f, 0.9f);
    public float power = 1.2f;
    public int maxWeapons = 3;
    float tick;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        tick += Time.deltaTime;
        if (tick < 0.3f) return;
        tick = 0f;
        float p = power * (1f + 0.02f * (currentLevel - 1));
        if (IsEnemyCast) { SkillStatus.Of(caster.Transform).Keep(this, 0.45f, power: p); return; }
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null || player == null) return;
        int n = 0;
        foreach (WeaponBase w in slots.ActiveWeapons) if (w != null && w.gameObject.activeInHierarchy) n++;
        if (n <= maxWeapons) SkillStatus.Of(player).Keep(this, 0.45f, power: p);
    }

    protected override void OnActivate() { }
    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(($"武器{maxWeapons}本以下で", Mul(power * (1f + 0.02f * (level - 1)))));
    }
}
