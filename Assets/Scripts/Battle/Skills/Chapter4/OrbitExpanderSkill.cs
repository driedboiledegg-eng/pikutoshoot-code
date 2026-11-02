using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 4章：軌道拡張機（軌道技師。2026-11-02）。4章の新しい仕組み「軌道」
//   duration 秒、武器の軌道が scale 倍に広がり、回っている武器が通った敵全部に当たる（OrbitSweep）。守りの武器も外へ出るので手元が空く
//   敵が使うと、周りの仲間が広く守られ（シールド）、使った本人は守りが手薄（受けるダメージ増）
//   Lv3：時間+30%　Lv5：通った敵へのダメージが強い
public class OrbitExpanderSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into) => AddPlayerWeapons(into);
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => new Color(1f, 0.85f, 0.45f, 0.9f);

    [Header("=== 軌道拡張機 ===")]
    public float duration = 10f;
    public float scale = 2f;
    [Tooltip("通った敵に与えるダメージ（武器の一撃に掛ける）")]
    public float sweepRate = 0.3f;
    public float sweepInterval = 0.3f;
    public float allyRadius = 4f;

    protected override void OnActivate()
    {
        float dur = duration * Dur(LevelData);
        if (IsEnemyCast)
        {
            foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, allyRadius))
            {
                if (c == caster.Transform.GetComponent<EnemyController>()) continue;
                SkillStatus.Of(c).AddShield(((EnemyController)c).maxHP * 0.3f, dur);
                SkillFx.Burst(c.transform.position, 0.6f, 1.6f, SkillColor, 0.4f, SkillFx.Glow);
            }
            SkillStatus.Of(caster.Transform).Add(dur, damageTaken: 1.5f);
            return;
        }
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) return;
        float rate = sweepRate * (currentLevel >= 5 ? 1.6f : 1f);
        foreach (WeaponBase w in slots.ActiveWeapons)
            if (w != null && w.gameObject.activeInHierarchy) OrbitSweep.Begin(w, dur, scale, rate, sweepInterval, SkillColor);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("軌道", Mul(scale)));
        o.Add(("通った敵へ", Pct(sweepRate * (level >= 5 ? 1.6f : 1f))));
        o.Add(("続く", Sec(duration * Dur(lv))));
    }
}

// 軌道が広がった武器：広げた分を戻し、通った敵に当てる
public class OrbitSweep : MonoBehaviour
{
    WeaponBase weapon;
    float until, rate, interval, timer, baseRadius;
    Color color;
    readonly Dictionary<EnemyController, float> lastHit = new Dictionary<EnemyController, float>();

    public static void Begin(WeaponBase w, float duration, float scale, float rate, float interval, Color color)
    {
        OrbitSweep s = w.GetComponent<OrbitSweep>();
        if (s == null)
        {
            s = w.gameObject.AddComponent<OrbitSweep>();
            s.weapon = w; s.baseRadius = w.defaultRadius;
            w.defaultRadius = s.baseRadius * scale;
        }
        s.until = Time.time + duration; s.rate = rate; s.interval = interval; s.color = color;
        SkillFx.Burst(w.transform.position, 0.4f, 1.4f, color, 0.4f, SkillFx.Glow);
    }

    void Update()
    {
        if (weapon == null) { Destroy(this); return; }
        if (Time.time >= until) { weapon.defaultRadius = baseRadius; Destroy(this); return; }
        timer += Time.deltaTime;
        if (Random.value < 0.3f) SkillParticles.Burst(transform.position, color, 1, 0.5f, 0.3f, 0.06f);
        if (timer < interval) return;
        timer = 0f;
        float dmg = weapon.AllOutDamage(out bool crit) * rate;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
            if (Vector2.Distance(e.transform.position, transform.position) > 0.6f) continue;
            if (lastHit.TryGetValue(e, out float t) && Time.time - t < interval * 2f) continue;
            lastHit[e] = Time.time;
            e.TakeDamage(dmg, 0f, crit, weapon.element);
            e.OnMeleeHit(e.transform.position - transform.position, crit, 0.6f, 0.4f);
            MeleeImpactEffect.PlaySlash(e.transform.position + Vector3.up * 0.15f, e.transform.position - transform.position, weapon.element, crit);
        }
    }

    void OnDestroy() { if (weapon != null) weapon.defaultRadius = baseRadius; }
}
