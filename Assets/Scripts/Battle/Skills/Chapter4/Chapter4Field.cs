using UnityEngine;

// ★ 4章のスキルが場全体にかける効き目（2026-11-02）。時刻で管理し、各所から読む
//   ・吹雪の帳：片方の側の弾が遅くなり、その側の遠距離の武器の射程が半分になる（プレイヤーが使うと敵の弾と動きが遅く、プレイヤーの遠距離の射程が半分）
//   ・大実験：物理と魔法が入れ替わる（WeaponAttributeSystem が読む）
//   ・反動砲：プレイヤーの守りの武器が止まる
public static class Chapter4Field
{
    // 吹雪：敵の側が遅い（プレイヤーが使った）／プレイヤーの側が遅い（敵が使った）
    static float enemySlowUntil, playerSlowUntil;
    public const float BlizzardSlow = 0.5f;

    public static void Blizzard(bool byPlayer, float seconds)
    {
        float until = Time.time + seconds;
        if (byPlayer) enemySlowUntil = Mathf.Max(enemySlowUntil, until);
        else playerSlowUntil = Mathf.Max(playerSlowUntil, until);
    }

    // 弾の速さの倍率（isEnemyProjectile：敵の弾か）
    public static float BulletSpeedScale(bool isEnemyProjectile)
    {
        if (isEnemyProjectile) return Time.time < enemySlowUntil ? BlizzardSlow : 1f;
        return Time.time < playerSlowUntil ? BlizzardSlow : 1f;
    }

    // 敵の歩く速さの倍率
    public static float EnemyMoveScale => Time.time < enemySlowUntil ? BlizzardSlow : 1f;

    // 遠距離の武器の射程の倍率（どちらの側も、吹雪の中では半分）
    public static float RangedRangeScale(bool enemySide)
    {
        if (enemySide) return Time.time < enemySlowUntil ? 0.5f : 1f;
        return Time.time < playerSlowUntil ? 0.5f : 1f;
    }

    public static bool BlizzardActive => Time.time < enemySlowUntil || Time.time < playerSlowUntil;

    // 大実験：物理と魔法が入れ替わる
    static float swapUntil;
    public static bool ElementSwapped => Time.time < swapUntil;
    public static void SwapElements(float seconds) => swapUntil = Mathf.Max(swapUntil, Time.time + seconds);
    public static WeaponElement Swap(WeaponElement e)
    {
        if (!ElementSwapped) return e;
        if (e == WeaponElement.Physical) return WeaponElement.Magic;
        if (e == WeaponElement.Magic) return WeaponElement.Physical;
        return e;
    }

    // 反動砲：プレイヤーの守りの武器が止まる
    static float defenseStunUntil;
    public static bool PlayerDefenseStunned => Time.time < defenseStunUntil;
    public static void StunPlayerDefense(float seconds) => defenseStunUntil = Mathf.Max(defenseStunUntil, Time.time + seconds);

    // 場面が変わったら全部忘れる
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { enemySlowUntil = playerSlowUntil = swapUntil = defenseStunUntil = 0f; }
}
