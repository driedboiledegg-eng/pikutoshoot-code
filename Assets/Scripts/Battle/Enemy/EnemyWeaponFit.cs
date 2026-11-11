using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-11-10 敵の武器の部品と動きを、武器のデータに合わせる（出現時にコードで直す。Prefab は触らない）
//
//   ① 部品の付け違い：武器のデータが「遠距離（投げる）」なのに近接の部品（EnemyMeleeWeapon）が付いている敵
//      （木こりの手斧）は遠距離の部品（EnemyWeapon）に、データが「近接」なのに遠距離の部品が付いている敵
//      （農民の鍬）は近接の部品に付け替える。プレイヤーが使う時と同じ動きにするため。
//      0章・1章の武器（E_～・E1_～）だけ。ほかの章の付け違い（エルフの王子・王国の兵（槍）・酒場の用心棒）は
//      わざとの可能性があるので、決めてから広げる（docs/TEST_CHECKLIST.md その155）
//   ② 遠距離の攻撃の武器しか持たない敵が「直進」だと、射程を無視してプレイヤーに密着してしまう
//      （漁師・手斧を投げる敵）。射程の少し手前で止まる「KeepDistance」に変える。ボスの型（BossMovement）が
//      付く敵は型が間合いを決めるので触らない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyWeaponFit
{
    public static void Apply(EnemyController ec)
    {
        if (ec == null || ec.isObjective) return;
        FixComponents(ec);
        FixMovement(ec);
    }

    static bool EarlyChapterWeapon(WeaponData d) => d != null && (d.name.StartsWith("E_") || d.name.StartsWith("E1_"));

    static void FixComponents(EnemyController ec)
    {
        foreach (EnemyMeleeWeapon m in ec.GetComponentsInChildren<EnemyMeleeWeapon>(true))
        {
            WeaponData d = m.weaponData;
            if (!EarlyChapterWeapon(d) || d.weaponType == WeaponType.Defense) continue;
            if (d.moveType != WeaponMoveType.Ranged || d.projectilePrefab == null) continue;
            EnemyWeapon r = m.gameObject.AddComponent<EnemyWeapon>();
            r.weaponData = d;
            r.weaponLevel = m.weaponLevel;
            r.attackRange = d.attackRange;
            r.weaponOffset = m.weaponOffset;
            // Start が呼ばれる前に消す（Destroy だとこのフレームの間は残り、浮かべる武器が2本になる）
            Object.DestroyImmediate(m);
        }
        foreach (EnemyWeapon r in ec.GetComponentsInChildren<EnemyWeapon>(true))
        {
            WeaponData d = r.weaponData;
            if (!EarlyChapterWeapon(d) || d.weaponType == WeaponType.Defense) continue;
            if (d.moveType != WeaponMoveType.Melee) continue;
            EnemyMeleeWeapon m = r.gameObject.AddComponent<EnemyMeleeWeapon>();
            m.weaponData = d;
            m.weaponLevel = r.weaponLevel;
            m.attackRange = d.attackRange;
            m.weaponOffset = r.weaponOffset;
            Object.DestroyImmediate(r);
        }
    }

    static void FixMovement(EnemyController ec)
    {
        if (ec.movementType != EnemyMovementType.Straight) return;
        if (ec.GetComponent<BossMovement>() != null || BossMoves.HasPattern(ec)) return;
        foreach (EnemyMeleeWeapon m in ec.GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (m.weaponData != null && m.weaponData.weaponType == WeaponType.Attack) return;   // 近接で攻める武器があるなら寄ってよい
        float range = 0f;
        foreach (EnemyWeapon r in ec.GetComponentsInChildren<EnemyWeapon>(true))
        {
            if (r.weaponData == null || r.weaponData.weaponType != WeaponType.Attack) continue;
            float w = r.weaponData.attackRange > 0f ? r.weaponData.attackRange : r.attackRange;
            if (range <= 0f || w < range) range = w;   // 短い方の武器が届く所まで寄る
        }
        if (range <= 0f) return;
        ec.movementType = EnemyMovementType.KeepDistance;
        ec.keepDistanceRange = Mathf.Clamp(range * 0.75f, 1.6f, 4.5f);
    }
}
