using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 チャージ（金まで溜めた薙ぎ払い・溜め撃ち）が当たった時の決まり（docs/CHAPTER0_REWORK.md §3-9-2）
//   ・敵を押し返す：近接は重く、遠距離は軽く。強さは武器ごと（WeaponData.ChargeKnock。攻撃の間隔が長い武器ほど強い）
//   ・ボスは崩しのゲージが溜まる（BossBreak.OnHit）。大技・スキルの構えに合わせると多く溜まる。技は、満タンで崩れた時だけ止まる
//   ・ふつうの敵は押されるだけ（スキルは止まらない）
//   まず 1 章の面だけで試す（Active）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ChargeHit
{
    public const float RangedOpen = 0.35f, RangedIdle = 0.10f;   // ゲージ：構えに当てた・それ以外
    public const float MeleeOpen = 0.50f, MeleeIdle = 0.15f;
    public const float NormalOpen = 0.03f, NormalIdle = 0.005f;  // ふつうの攻撃
    public const float SameRelease = 0.5f, ExtraFill = 0.05f;    // 1 回離して何本も当たった時：いちばん大きい分だけ数え、ほかは 5% ずつ

    public static bool Active
    {
        get
        {
            StageData s = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
            return s != null && s.name.StartsWith("C1_");
        }
    }

    public static bool Hit(EnemyController e) => e != null && (e.releaseShotHit || e.goldSweepHit) && Active;

    // 今、チャージを当てるとゲージが多く溜まるか（ボスの大技・スキルの構え、走って来る間）
    public static bool Winding(EnemyController e)
    {
        if (e == null || e.breaker == null || e.IsDeadNow || e.Untouchable || e.breaker.Broken) return false;
        return e.breaker.Opening || (e.bossMove != null && e.bossMove.CanStop);
    }

    // 溜め撃ちの狙い：構えているボスがいれば、手前の敵より先に狙う。いなければ null（今までどおり近い敵）
    public static GameObject Aim(Transform from)
    {
        if (from == null || !Active) return null;
        Camera cam = Camera.main;
        EnemyController best = null;
        float near = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (!Winding(e)) continue;
            if (cam != null) { Vector3 v = cam.WorldToViewportPoint(e.transform.position); if (v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) continue; }
            float d = (e.transform.position - from.position).sqrMagnitude;
            if (d < near) { near = d; best = e; }
        }
        return best != null ? best.gameObject : null;
    }

    // 押し返す。ボスが構えている時は、のけぞって見せる（技は続く）
    public static void Push(EnemyController e, Vector2 dir, bool critical, WeaponData weapon, bool melee)
    {
        e.OnMeleeHit(dir, critical, weapon != null ? weapon.ChargeKnock : melee ? 4.5f : 1.5f);
        e.chargeKnockAt = Time.time;
        e.chargeKnockHeavy = melee;
    }
}
