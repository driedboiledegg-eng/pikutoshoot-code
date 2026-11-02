using System.Collections.Generic;
using UnityEngine;

// ★ 5章のスキルが場にかける効き目（2026-11-02）
//   ・沈黙：その相手はしばらくスキルを使えない（EnemySkillController・SkillBase が読む）
//   ・連唱：その側の次のスキルが2回続けて出る（SkillBase.InvokeActivate が消費する）
public static class Chapter5Field
{
    static readonly Dictionary<Transform, float> silenced = new Dictionary<Transform, float>();
    static float playerDoubleUntil, enemyDoubleUntil;

    public static void Silence(Component c, float seconds)
    {
        if (c == null) return;
        silenced[c.transform] = Time.time + seconds;
    }

    public static bool IsSilenced(Component c)
    {
        if (c == null) return false;
        return silenced.TryGetValue(c.transform, out float until) && Time.time < until;
    }

    public static void ArmDoubleChant(bool enemySide, float seconds)
    {
        if (enemySide) enemyDoubleUntil = Time.time + seconds; else playerDoubleUntil = Time.time + seconds;
    }

    public static bool DoubleChantArmed(bool enemySide) => Time.time < (enemySide ? enemyDoubleUntil : playerDoubleUntil);

    // 次のスキルが2回出る：1回だけ使える
    public static bool ConsumeDoubleChant(bool enemySide)
    {
        if (!DoubleChantArmed(enemySide)) return false;
        if (enemySide) enemyDoubleUntil = 0f; else playerDoubleUntil = 0f;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { silenced.Clear(); playerDoubleUntil = enemyDoubleUntil = 0f; }
}
