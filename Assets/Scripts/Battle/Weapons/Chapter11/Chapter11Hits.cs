using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 11章の武器の小さな仕組み：朽ちた英雄弓（2体目を探す）・英雄の血槍（攻撃力が一番高い敵）・救世の血剣（自分の残りHPとの比較で倒す）
public static class Chapter11Hits
{
    // 狙っている敵の次に近い敵（射程内）。いなければ null
    public static GameObject SecondNearest(Vector3 from, GameObject first, float range)
    {
        GameObject best = null; float bestD = range;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.gameObject == first) continue;
            float d = Vector2.Distance(from, e.transform.position);
            if (d < bestD) { bestD = d; best = e.gameObject; }
        }
        return best;
    }

    // 候補の中で攻撃力（持っている武器の攻撃力）が一番高い敵
    public static GameObject Strongest(List<GameObject> candidates)
    {
        GameObject best = null; float bestA = -1f;
        foreach (GameObject g in candidates)
        {
            EnemyController e = g != null ? g.GetComponent<EnemyController>() : null;
            if (e == null || e.IsDeadNow) continue;
            float a = MeleeWeapon.EnemyAttackOf(e);
            if (a > bestA) { bestA = a; best = g; }
        }
        return best;
    }

    // この敵が、今いる敵の中で攻撃力が一番高いか
    public static bool IsStrongest(EnemyController enemy)
    {
        if (enemy == null) return false;
        float mine = MeleeWeapon.EnemyAttackOf(enemy);
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && e != enemy && !e.IsDeadNow && MeleeWeapon.EnemyAttackOf(e) > mine) return false;
        return true;
    }

    // 救世の血剣：当てた敵の残りHPが自分の残りHPより少なければ倒す。大きい敵には残りHPの1割
    public static void Execute(EnemyController enemy, PlayerController pc, WeaponElement element)
    {
        if (enemy == null || pc == null || enemy.IsDeadNow) return;
        float hp = enemy.GetCurrentHP();
        if (Chapter9Hits.IsBig(enemy))
        {
            enemy.TakeDamage(hp * 0.1f, 1f, true, element);
            SkillFx.Burst(enemy.transform.position, 0.3f, 1.6f, new Color(0.7f, 0.1f, 0.2f, 0.8f), 0.3f, SkillFx.Glow);
            return;
        }
        if (hp < pc.CurrentHP)
        {
            enemy.TakeDamage(hp * 3f + 10f, 1f, true, element);
            SkillFx.Burst(enemy.transform.position, 0.4f, 2.2f, new Color(0.9f, 0.1f, 0.2f, 0.9f), 0.4f, SkillFx.Glow);
            CameraShake.Shake(0.06f, 0.12f);
        }
    }
}
