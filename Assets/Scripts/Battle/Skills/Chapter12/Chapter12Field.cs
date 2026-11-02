using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 12章（空島）の仕組み（2026-11-02）：ラスボス「勇者の子孫＋精霊」の2形態
//   第1形態：精霊（partner）が子孫に守りの膜を張る（受けるダメージ×0.05）。精霊に当てると膜が割れ、rearm 秒後に張り直す
//   第2形態：精霊のHPが0になるか子孫のHPが半分を切ると、精霊が光になって剣に変わる。子孫の近接の武器が封印の精霊剣になり、封印の一閃を使い始める
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter12Field
{
    public static bool Phase2 { get; private set; }
    public static void EnterPhase2() => Phase2 = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => Phase2 = false;
}

// 勇者の子孫に付ける
public class GuardianMembrane : MonoBehaviour
{
    public string partnerName = "精霊";
    public float rearmSeconds = 6f;
    public float takenWhileGuarded = 0.05f;
    public WeaponData phase2Weapon;      // 封印の精霊剣（敵用）
    public Sprite membraneSprite;

    EnemyController self, partner;
    float partnerHp = -1f, brokenUntil;
    bool phase2;
    SpriteRenderer membrane;

    void Start()
    {
        self = GetComponent<EnemyController>();
        GameObject go = new GameObject("Membrane");
        go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.3f;
        membrane = go.AddComponent<SpriteRenderer>();
        membrane.sprite = membraneSprite != null ? membraneSprite : SkillFx.Glow;
        membrane.color = new Color(0.7f, 0.9f, 1f, 0.35f);
        RenderLayers.Set(membrane, "Effect"); membrane.sortingOrder = 25;
        go.transform.localScale = Vector3.one * (membraneSprite != null ? 1.2f : 2.2f);
    }

    void Update()
    {
        if (self == null || self.IsDeadNow || phase2) return;
        if (partner == null || partner.IsDeadNow)
        {
            partner = null;
            foreach (EnemyController e in EnemyController.Active)
                if (e != null && !e.IsDeadNow && e != self && e.name.StartsWith(partnerName)) { partner = e; partnerHp = e.GetCurrentHP(); break; }
        }
        // 第2形態へ
        if (partner == null || self.HPRatio < 0.5f) { StartCoroutine(ToPhase2()); return; }
        // 精霊に当たると膜が割れる
        float hp = partner.GetCurrentHP();
        if (hp < partnerHp - 0.01f && Time.time >= brokenUntil)
        {
            brokenUntil = Time.time + rearmSeconds;
            SkillParticles.Burst(transform.position + Vector3.up * 0.3f, new Color(0.7f, 0.9f, 1f, 0.9f), 14, 2.5f, 0.4f, 0.08f);
            BattleEvents.RaisePlayerBlocked(transform.position);
        }
        partnerHp = hp;
        bool guarded = Time.time >= brokenUntil;
        if (guarded) SkillStatus.Of(self).Add(0.2f, damageTaken: takenWhileGuarded);
        if (membrane != null)
        {
            membrane.enabled = guarded;
            membrane.color = new Color(0.7f, 0.9f, 1f, 0.25f + 0.1f * Mathf.Sin(Time.time * 5f));
        }
    }

    IEnumerator ToPhase2()
    {
        phase2 = true;
        Chapter12Field.EnterPhase2();
        if (membrane != null) membrane.enabled = false;
        Vector3 at = partner != null ? partner.transform.position : transform.position + Vector3.up;
        SkillFx.Burst(at, 0.6f, 3f, new Color(0.8f, 0.95f, 1f, 0.9f), 0.8f, SkillFx.Glow);
        if (partner != null) partner.TakeDamage(partner.maxHP * 3f, 1f, false, WeaponElement.Magic);   // 光になって剣に変わる
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            Vector3 p = Vector3.Lerp(at, transform.position, t / 0.8f);
            SkillParticles.Burst(p, new Color(0.8f, 0.95f, 1f, 0.9f), 2, 1f, 0.3f, 0.08f);
            yield return null;
        }
        if (self == null || self.IsDeadNow) yield break;
        foreach (EnemyMeleeWeapon m in GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (phase2Weapon != null) m.weaponData = phase2Weapon;
        SkillStatus.Of(self).Add(9999f, power: 1.3f, speed: 1.15f);
        SkillFx.Burst(transform.position, 0.5f, 3.2f, new Color(0.8f, 0.95f, 1f, 0.9f), 0.8f, SkillFx.Glow);
        CameraShake.Shake(0.2f, 0.4f);
        BattleEvents.RaisePlayerBlocked(transform.position);
    }
}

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
