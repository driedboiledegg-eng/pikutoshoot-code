using System.Collections.Generic;
using UnityEngine;

// ★ 8章（教皇国の岩場）の仕組み（2026-11-02）
//   ・武神の拳：受けたダメージをためて、次の一撃で返す（Record / ConsumeStored）
//   ・血の刃：その側の全部の攻撃に出血（防御を無視する持続ダメージ）が付く
//   ・武神の降臨：その側の全部の一撃に最大HP×割合が足される
//   ・武神の試練（領域）：中では回復が効かず、与えたダメージの20%だけ回復する（FieldZone.Kind.Trial）
public static class Chapter8Field
{
    static readonly Dictionary<Component, float> stored = new Dictionary<Component, float>();
    static float playerBleedUntil, enemyBleedUntil, playerDescentUntil, enemyDescentUntil, playerDescentRate, enemyDescentRate;

    public static void Record(Component c, float damage)
    {
        if (c == null || damage <= 0f) return;
        stored.TryGetValue(c, out float v);
        stored[c] = Mathf.Min(v + damage, 600f);
    }

    public static float ConsumeStored(Component c)
    {
        if (c == null || !stored.TryGetValue(c, out float v)) return 0f;
        stored[c] = 0f;
        if (v > 0f) SkillFx.Burst(c.transform.position, 0.3f, 1.4f + v * 0.004f, new Color(1f, 0.85f, 0.4f, 0.8f), 0.3f, SkillFx.Glow);
        return v;
    }

    public static void Bleed(bool enemySide, float seconds) { if (enemySide) enemyBleedUntil = Time.time + seconds; else playerBleedUntil = Time.time + seconds; }
    public static void Descent(bool enemySide, float seconds, float rate)
    {
        if (enemySide) { enemyDescentUntil = Time.time + seconds; enemyDescentRate = rate; }
        else { playerDescentUntil = Time.time + seconds; playerDescentRate = rate; }
    }

    static bool Bleeding(bool enemySide) => Time.time < (enemySide ? enemyBleedUntil : playerBleedUntil);
    static float DescentRate(bool enemySide) => Time.time < (enemySide ? enemyDescentUntil : playerDescentUntil) ? (enemySide ? enemyDescentRate : playerDescentRate) : 0f;

    // 試練の領域の中（相手が置いた物）なら回復しない
    public static bool HealBlocked(Component c)
    {
        if (c == null || FieldZone.all.Count == 0) return false;
        bool enemy = c is EnemyController;
        return FieldZone.Inside(FieldZone.Kind.Trial, c.transform.position, !enemy);
    }

    // プレイヤーの攻撃が敵に当たった
    public static void OnHitEnemy(EnemyController enemy, float damage, PlayerController owner, WeaponElement element)
    {
        if (enemy == null) return;
        if (Bleeding(false)) Chapter7Hits.AddPoison(enemy, damage * 0.08f, 5, 5f);
        float rate = DescentRate(false);
        if (rate > 0f && owner != null) enemy.TakeDamage(owner.MaxHP * rate, 1f, false, element);
        if (owner != null && FieldZone.Inside(FieldZone.Kind.Trial, enemy.transform.position, false)) owner.Heal(damage * 0.2f);
    }

    // 敵の攻撃がプレイヤーに当たった
    public static void OnHitPlayer(PlayerController pc, float damage, EnemyController owner)
    {
        if (pc == null) return;
        if (Bleeding(true)) Chapter7Hits.AddPoison(pc, damage * 0.04f, 5, 5f);
        float rate = DescentRate(true);
        if (rate > 0f && owner != null) pc.TakeDamage(owner.maxHP * rate * 0.3f);
        if (owner != null && FieldZone.Inside(FieldZone.Kind.Trial, pc.transform.position, true)) owner.HealHP(damage * 0.2f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { stored.Clear(); playerBleedUntil = enemyBleedUntil = playerDescentUntil = enemyDescentUntil = 0f; }
}
