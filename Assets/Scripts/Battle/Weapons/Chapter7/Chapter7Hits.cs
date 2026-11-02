using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 7章（流刑の島）の武器の仕組み（2026-11-02）。値は WeaponData の「7章」の項目
//   ・毒の吹き矢：当てるたびに毒を重ね（最大 maxStacks）、毒は防御を無視して少しずつ削る。スキルの毒霧・猛毒の沼もここを使う
//   ・剛弓：当てた敵を2秒その場に縫い止める（プレイヤーの武器は遅くなる）
//   ・黒曜の血剣：払ったHPを、その一振りで倒した時に倍にして取り戻す
public static class Chapter7Hits
{
    static readonly Color Venom = new Color(0.55f, 0.95f, 0.3f, 0.95f);

    class Poison { public int stacks; public float until, damage; public int max; }
    static readonly Dictionary<Component, Poison> poisons = new Dictionary<Component, Poison>();
    static bool runnerOn;

    public static int PoisonStacks(Component c) => c != null && poisons.TryGetValue(c, out Poison p) && Time.time < p.until ? p.stacks : 0;
    public static void Cure(Component c) { if (c != null) poisons.Remove(c); }   // ★ 9章 脱皮

    // 毒を1つ重ねる（tickDamage：1つにつき0.5秒ごとのダメージ。防御を無視する）
    public static void AddPoison(Component c, float tickDamage, int max = 5, float seconds = 6f)
    {
        if (c == null) return;
        if (c is EnemyController e && e.isObjective) return;
        if (!poisons.TryGetValue(c, out Poison p) || Time.time >= p.until) poisons[c] = p = new Poison();
        p.max = Mathf.Max(p.max, max);
        p.stacks = Mathf.Min(p.max, p.stacks + 1);
        p.damage = Mathf.Max(p.damage, tickDamage);
        p.until = Time.time + seconds;
        SkillParticles.Burst(c.transform.position + Vector3.up * 0.4f, Venom, 2 + p.stacks, 1.2f, 0.4f, 0.07f, -0.5f);
        if (!runnerOn) { runnerOn = true; Chapter4Runner.Run(Loop()); }
    }

    static IEnumerator Loop()
    {
        List<Component> gone = new List<Component>();
        while (true)
        {
            yield return new WaitForSeconds(0.5f);
            gone.Clear();
            foreach (var kv in poisons)
            {
                Component c = kv.Key; Poison p = kv.Value;
                if (c == null || Time.time >= p.until || (c is EnemyController d && d.IsDeadNow)) { gone.Add(c); continue; }
                float dmg = p.damage * p.stacks;
                if (c is EnemyController e) e.TakeDamage(dmg, 1f, false, WeaponElement.Physical);   // 防御を無視
                else if (c is PlayerController pc) pc.TakeDamage(dmg);
                SkillParticles.Burst(c.transform.position + Vector3.up * 0.3f, Venom, 2, 1f, 0.35f, 0.07f, -0.5f);
            }
            foreach (Component c in gone) poisons.Remove(c);
            if (poisons.Count == 0) { runnerOn = false; yield break; }
        }
    }

    // ━━━ 当たった（プレイヤーの武器 → 敵）━━━
    public static void OnHitEnemy(WeaponData d, EnemyController enemy, float damage, PlayerController owner)
    {
        if (d == null || enemy == null) return;
        if (d.poisonPerHit > 0f) AddPoison(enemy, damage * d.poisonPerHit, 5);
        if (d.pinSeconds > 0f && !enemy.isObjective) Chapter4Runner.Run(Pin(enemy, d.pinSeconds));
        if (d.bloodRefund && d.bloodCost > 0f && owner != null && enemy.IsDeadNow)
        {
            owner.Heal(owner.MaxHP * d.bloodCost * 2f);
            SkillParticles.Burst(owner.transform.position + Vector3.up * 0.4f, new Color(0.9f, 0.15f, 0.2f, 0.9f), 10, 2f, 0.5f, 0.09f);
        }
    }

    // ━━━ 当たった（敵の武器 → プレイヤー）━━━
    public static void OnHitPlayer(WeaponData d, PlayerController pc, float damage, EnemyController owner)
    {
        if (d == null || pc == null) return;
        if (d.poisonPerHit > 0f) AddPoison(pc, damage * d.poisonPerHit * 0.5f, 5);
        if (d.pinSeconds > 0f) SkillStatus.Of(pc).Add(d.pinSeconds, speed: 0.3f);   // 武器が縫い止められて回れない
    }

    static IEnumerator Pin(EnemyController e, float seconds)
    {
        Vector3 at = e.transform.position;
        Chapter4Runner.Line(at + Vector3.up * 1.4f, at, new Color(0.9f, 0.85f, 0.7f, 0.9f), 0.05f, 0.5f);
        float t = 0f;
        while (t < seconds && e != null && !e.IsDeadNow)
        {
            e.PauseMovement(0.3f);
            t += 0.2f;
            yield return new WaitForSeconds(0.2f);
        }
    }
}
