using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 5章：範囲に効く弱体のスキル（2026-11-02）。ドラッグで狙った所の円の中の相手に効く
//   沈黙（Silence）：seconds 秒スキルを使えない
//   消散（Dispel）：強化・結界・シールドを消す
//   氷結の詠唱（Freeze）：freezeSeconds 秒凍る（動かず攻撃もしない。ボスは遅くなるだけ）。プレイヤーが受けると武器が止まる
//   敵が使う時は、詠唱（ため）の後、プレイヤーの所に効く。氷結は、ゆっくり飛ぶ詠唱の弾が届いたら効く（魔法の守りで消せる）
//   Lv3：範囲+20%　Lv5：時間+30%
public class AreaDebuffSkill : DragSkillBase
{
    public enum Kind { Silence, Dispel, Freeze }

    public override void CollectHighlights(List<Component> into)
    {
        foreach (Component c in SkillEffects.OpponentsIn(caster, AimPoint(), LeveledRadius(radius) * (currentLevel >= 3 ? 1.2f : 1f))) into.Add(c);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => kind != Kind.Dispel;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 1.1f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => kind == Kind.Freeze ? new Color(0.6f, 0.85f, 1f, 0.9f) : kind == Kind.Dispel ? new Color(1f, 0.9f, 0.6f, 0.9f) : new Color(0.65f, 0.45f, 0.9f, 0.9f);

    [Header("=== 範囲の弱体 ===")]
    public Kind kind = Kind.Silence;
    public float radius = 2.2f;
    public float distance = 4f;
    public float seconds = 6f;
    public float freezeSeconds = 2f;
    [Tooltip("氷結：敵が使う時の詠唱の弾の速さ")]
    public float boltSpeed = 4f;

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
        AimPreview.ShowLane(CasterTransform, d, distance, 0.3f, endCircle: true, endRadius: LeveledRadius(radius) * (currentLevel >= 3 ? 1.2f : 1f));
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection); }
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction) { aimWorld = worldPos; }
    protected override bool AIWantsToCast() => NearestOpponent(distance + radius + 2f) != null;

    protected override void OnActivate()
    {
        float r = LeveledRadius(radius) * (currentLevel >= 3 ? 1.2f : 1f);
        float dur = (kind == Kind.Freeze ? freezeSeconds : seconds) * Dur(LevelData) * (currentLevel >= 5 ? 1.3f : 1f);
        Vector3 at = IsEnemyCast ? (aimWorld != Vector3.zero ? aimWorld : AimPoint()) : AimPoint();
        if (IsEnemyCast && kind == Kind.Freeze)
        {
            StartCoroutine(FrostBolt(at, r, dur));
            return;
        }
        Apply(at, r, dur);
    }

    void Apply(Vector3 at, float r, float dur)
    {
        Color c = SkillColor;
        MagicCircleFx.Spawn(at, r * 2f, SkillFx.A(c, 0.7f), CastCircle.Value, 0.8f, unfold: 0.2f);
        SkillFx.Burst(at, 0.4f, r * 2.2f, SkillFx.A(c, 0.6f), 0.5f, SkillFx.Glow);
        SkillParticles.Burst(at, c, 20, 3f, 0.5f, 0.12f);
        foreach (Component t in SkillEffects.OpponentsIn(caster, at, r))
        {
            switch (kind)
            {
                case Kind.Silence:
                    Chapter5Field.Silence(t, dur);
                    SkillParticles.Burst(t.transform.position + Vector3.up * 0.5f, c, 6, 1.5f, 0.4f, 0.08f);
                    break;
                case Kind.Dispel:
                    SkillStatus.Of(t).Dispel();
                    SkillFx.Burst(t.transform.position, 0.3f, 1.4f, SkillFx.A(c, 0.8f), 0.3f);
                    break;
                case Kind.Freeze:
                    if (t is EnemyController e)
                    {
                        if (e.isObjective) break;
                        if (SkillEffects.IsBoss(e)) e.ApplySlow(0.3f, dur); else SkillStatus.Of(e).Stun(dur);
                    }
                    else if (t is PlayerController pc) SkillStatus.Of(pc).Add(dur, speed: 0.02f);
                    SkillFx.Burst(t.transform.position, 0.4f, 1.5f, SkillFx.A(c, 0.8f), dur * 0.5f, SkillFx.Glow);
                    break;
            }
        }
    }

    // 敵の氷結：詠唱の弾がゆっくり飛び、プレイヤーの魔法の守りの武器が触れると消える
    IEnumerator FrostBolt(Vector3 to, float r, float dur)
    {
        GameObject go = new GameObject("FrostBolt");
        go.transform.position = CasterPosition;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SkillFx.Glow; sr.color = SkillColor;
        RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 40;
        go.transform.localScale = Vector3.one * 0.6f;
        bool blocked = false;
        while (go != null && Vector2.Distance(go.transform.position, to) > 0.1f)
        {
            go.transform.position = Vector3.MoveTowards(go.transform.position, to, boltSpeed * Time.deltaTime);
            SkillParticles.Burst(go.transform.position, SkillColor, 1, 0.5f, 0.3f, 0.07f);
            WeaponSlotManager slots = WeaponSlotManager.Instance;
            if (slots != null)
                foreach (WeaponBase w in slots.ActiveWeapons)
                {
                    if (w == null || !w.gameObject.activeInHierarchy || w.weaponType != WeaponType.Defense) continue;
                    if (WeaponAttributeSystem.GetResult(WeaponElement.Magic, w.element, WeaponType.Defense) != CollisionResult.Cancel) continue;
                    if (Vector2.Distance(w.transform.position, go.transform.position) < 0.6f) { blocked = true; break; }
                }
            if (blocked) break;
            yield return null;
        }
        if (go == null) yield break;
        if (blocked)
        {
            MeleeImpactEffect.PlayParry(go.transform.position, Vector2.up);
            BattleEvents.RaisePlayerBlocked(go.transform.position);
            Destroy(go);
            yield break;
        }
        Vector3 at = go.transform.position;
        Destroy(go);
        Apply(at, r, dur);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("範囲", $"{radius * Rng(lv) * (level >= 3 ? 1.2f : 1f):0.#}"));
        if (kind != Kind.Dispel) o.Add(("続く", Sec((kind == Kind.Freeze ? freezeSeconds : seconds) * Dur(lv) * (level >= 5 ? 1.3f : 1f))));
    }
}
