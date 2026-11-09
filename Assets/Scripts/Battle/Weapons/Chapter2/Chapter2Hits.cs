using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章（聖樹の閉ざされた国）の武器の作り直しの仕組み（2026-11-08。docs/WEAPON_128_TALLY.md）
//   ・森枝の杖：当てた敵に枝が絡み、しばらく当たり判定が大きくなる（HitboxGrow）
//   近接の背後1.5倍（木葉の短剣）・全方位の一振り（千年樹の大剣）は MeleeWeapon、
//   弱った弾を先に狙う（翠玉の指輪）は WeaponBase.FindIncomingBullet、分身の剣（白枝の近衛剣）は WeaponSlotManager
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter2Hits
{
    public static void OnProjectileHitEnemy(WeaponData d, EnemyController enemy)
    {
        if (d == null || enemy == null || enemy.IsDeadNow) return;
        if (d.hitboxGrowScale > 1f)
        {
            Sprite overlay = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null;
            HitboxGrow.Apply(enemy, d.hitboxGrowScale, d.hitboxGrowSeconds, overlay);
        }
    }
}
