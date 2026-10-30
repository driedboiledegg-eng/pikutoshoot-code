using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：受けたダメージを相手に返す（鉄壁・山の守り。2026-10-30）
//   敵が受けた時：プレイヤーへ返す（敵の相手はプレイヤーだけ）
//   プレイヤーが受けた時：いちばん近い敵へ返す
//   返した物がまた返らないよう、返している間は返さない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SkillReflect
{
    static bool busy;
    static readonly Color Spark = new Color(1f, 0.8f, 0.4f, 0.9f);
    const float PlayerReach = 5f;

    public static void FromEnemy(EnemyController self, float amount)
    {
        if (busy || self == null || amount < 0.5f) return;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        PlayerController pc = p != null ? p.GetComponent<PlayerController>() : null;
        if (pc == null) return;
        Hit(self.transform.position, pc, amount);
    }

    public static void FromPlayer(PlayerController self, float amount)
    {
        if (busy || self == null || amount < 0.5f) return;
        EnemyController best = null;
        float bestD = PlayerReach;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.isObjective || e.IsCharmed) continue;
            float d = Vector2.Distance(self.transform.position, e.transform.position);
            if (d < bestD) { bestD = d; best = e; }
        }
        if (best != null) Hit(self.transform.position, best, amount);
    }

    static void Hit(Vector3 from, Component target, float amount)
    {
        busy = true;
        try
        {
            Vector3 to = target.transform.position;
            SkillFx.Beam(from + Vector3.up * 0.3f, to + Vector3.up * 0.3f, Spark, 0.18f, 0.18f);
            SkillParticles.Burst(to + Vector3.up * 0.2f, Spark, 8, 2.5f, 0.3f, 0.1f);
            SkillEffects.Damage(target, amount);
        }
        finally { busy = false; }
    }
}
