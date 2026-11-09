using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-08 騎士の長剣（5章）：他の近接武器が直前（1秒）に当てた敵に当てると威力が上がる（連携）。
//   どの近接が最後にいつ当てたかを敵ごとに覚える（MeleeWeapon から）
public static class MeleeCombo
{
    struct Mark { public Object weapon; public float time; }
    static readonly Dictionary<EnemyController, Mark> last = new Dictionary<EnemyController, Mark>();

    public static bool WasHitByOther(EnemyController enemy, Object me, float within)
    {
        return enemy != null && last.TryGetValue(enemy, out Mark m) && m.weapon != me && Time.time - m.time <= within;
    }

    public static void Record(EnemyController enemy, Object weapon)
    {
        if (enemy == null) return;
        last[enemy] = new Mark { weapon = weapon, time = Time.time };
        if (last.Count > 64)
        {
            List<EnemyController> dead = new List<EnemyController>();
            foreach (var kv in last) if (kv.Key == null || Time.time - kv.Value.time > 5f) dead.Add(kv.Key);
            foreach (EnemyController e in dead) last.Remove(e);
        }
    }
}
