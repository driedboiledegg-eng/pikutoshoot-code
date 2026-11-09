using System.Collections.Generic;
using UnityEngine;

// ★ 9章（巨大生物の大陸）の武器の仕組み（2026-11-02）。大きい敵＝当たり判定の半径 0.45 以上（巨大生物・中ボス・ボス）
//   ・大角の破城槌：当てた所にひび。3回で部位が割れ、その敵は10秒、受けるダメージ×1.5（部位破壊）
//   ・雷鹿の角剣：斬るたびに雷がたまり（大きい敵は5倍）、満ちると周りの小さい敵全部に落雷
//   ・巨獣の加護（スキル・常時）：大きい敵へのダメージ +15%
public static class Chapter9Hits
{
    static readonly Color Spark = new Color(0.7f, 0.9f, 1f, 1f);
    static readonly Dictionary<EnemyController, int> cracks = new Dictionary<EnemyController, int>();        // 岩穿ちの投槍（CrackAny）
    static readonly Dictionary<EnemyController, int> shellCracks = new Dictionary<EnemyController, int>();   // 大亀の甲片（殻割れ）
    static int charge;

    public static bool IsBig(GameObject g)
    {
        if (g == null) return false;
        CircleCollider2D col = g.GetComponent<CircleCollider2D>();
        return col != null && col.radius >= 0.45f;
    }
    public static bool IsBig(EnemyController e) => e != null && IsBig(e.gameObject);

    // ★ 2026-11-09 巨獣の角投げ：敵の大きさの段階（当たり判定の半径が0.3を超えた0.1ごとに1）。ふつうの敵は0、巨大生物は2〜4
    public static float SizeSteps(EnemyController e)
    {
        if (e == null) return 0f;
        CircleCollider2D col = e.GetComponent<CircleCollider2D>();
        float r = col != null ? col.radius : 0.25f;
        return Mathf.Max(0f, (r - 0.3f) / 0.1f);
    }

    // ★ 2026-11-09 岩穿ちの投槍：敵の大きさに関係なく、同じ敵に当て続けるとひびが入り、crackHits 回目で大ダメージ
    public static void CrackAny(WeaponData d, EnemyController enemy, float damage, WeaponElement element)
    {
        if (d == null || enemy == null || enemy.IsDeadNow) return;
        if (!cracks.TryGetValue(enemy, out int n)) n = 0;
        n++;
        if (n >= d.crackHits)
        {
            cracks.Remove(enemy);
            enemy.TakeDamage(damage * 2.5f, 0.5f, true, element);
            SkillFx.Burst(enemy.transform.position, 0.4f, 1.8f, new Color(1f, 0.9f, 0.6f, 0.9f), 0.3f, SkillFx.Glow);
            CameraShake.Shake(0.05f, 0.1f);
        }
        else
        {
            cracks[enemy] = n;
            SkillParticles.Burst(enemy.transform.position, new Color(0.9f, 0.85f, 0.7f, 1f), 2 + n, 1.5f, 0.2f, 0.06f);
        }
    }

    // melee=false は弾から（殻割れは近接だけ。2026-11-09 大亀の甲片は crackAnySize でどの敵にも、続く秒数は大きいほど長い）
    public static void OnHitEnemy(WeaponData d, EnemyController enemy, float damage, WeaponElement element, bool melee = true)
    {
        if (d == null || enemy == null) return;
        bool big = IsBig(enemy);
        if (Chapter9Field.GiantSlayer && big) enemy.TakeDamage(damage * 0.15f, 1f, false, element);
        if (d.crackHits > 0 && melee && (big || d.crackAnySize) && !enemy.isObjective)
        {
            shellCracks.TryGetValue(enemy, out int n);
            n++;
            SkillParticles.Burst(enemy.transform.position + Vector3.up * 0.4f, new Color(0.8f, 0.75f, 0.7f, 0.9f), 4 + n * 2, 2f, 0.3f, 0.08f, 2f);
            if (n >= d.crackHits)
            {
                n = 0;
                float seconds = d.crackAnySize ? Mathf.Clamp(5f + SizeSteps(enemy) * 2.5f, 5f, 14f) : 10f;
                SkillStatus.Of(enemy).Add(seconds, damageTaken: 1.5f);
                if (d.placedSprites != null && d.placedSprites.Length > 0) ShellCrackMark.Attach(enemy, d.placedSprites[0], seconds);
                SkillFx.Burst(enemy.transform.position, 0.4f, 2.4f, new Color(1f, 0.6f, 0.4f, 0.8f), 0.5f, SkillFx.Glow);
                CameraShake.Shake(0.08f, 0.15f);
                Sound.PlayFirst("crack", Sound.EnemyHitCrit, 1f);
            }
            shellCracks[enemy] = n;
        }
        if (d.chargeToStrike > 0)
        {
            charge += big ? 5 : 1;
            if (Random.value < 0.5f) SkillParticles.Burst(enemy.transform.position + Vector3.up * 0.3f, Spark, 2, 1.5f, 0.25f, 0.06f);
            if (charge >= d.chargeToStrike)
            {
                charge = 0;
                Vector3 c = enemy.transform.position;
                foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
                {
                    if (e == null || e.IsDeadNow || e.IsCharmed || IsBig(e) || Vector2.Distance(e.transform.position, c) > 4f) continue;
                    Chapter4Runner.Bolt(e.transform.position + Vector3.up * 3f, e.transform.position, Spark, 0.1f);
                    e.TakeDamage(damage * 1.5f, 0.5f, true, WeaponElement.Magic);
                    e.OnMeleeHit(Vector2.down, true, 1f);
                }
                CameraShake.Shake(0.06f, 0.15f);
            }
        }
    }

    // 古亀の甲羅を装備しているか（巨大生物の大技を受け止める）
    public static bool HasGiantGuard()
    {
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) return false;
        foreach (WeaponBase w in slots.ActiveWeapons)
            if (w != null && w.gameObject.activeInHierarchy && w.weaponData != null && w.weaponData.giantGuard) return true;
        return false;
    }
}
