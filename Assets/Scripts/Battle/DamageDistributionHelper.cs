using UnityEngine;

// 多段攻撃時のダメージ分配・対象数制限を計算する共通クラス
// 近接武器・遠距離武器・範囲攻撃すべてで共通利用する
public static class DamageDistributionHelper
{
    // 対象リストを、最大数の制限に合わせて絞り込む
    // maxCount が 0以下なら制限なし（そのまま全部返す）
    public static System.Collections.Generic.List<T> LimitTargets<T>(
        System.Collections.Generic.List<T> targets,
        int maxCount)
    {
        if (maxCount <= 0) return targets;
        if (targets.Count <= maxCount) return targets;

        return targets.GetRange(0, maxCount);
    }

    // 1体あたりのダメージを計算する
    // baseDamage：武器の基礎ダメージ（通常の1体攻撃時のダメージ）
    // targetCount：実際に攻撃する対象数
    // maxDamagePercent：1回の攻撃の総ダメージ上限（%）
    public static float CalculatePerTargetDamage(
        float baseDamage,
        int targetCount,
        float maxDamagePercent)
    {
        if (targetCount <= 0) return 0f;

        // maxDamagePercentが0以下なら常に100%（通常ダメージ）
        float percent =
            maxDamagePercent > 0f ? maxDamagePercent : 100f;

        // 総ダメージ倍率を対象数で割る
        float perTargetMultiplier =
            (percent / 100f) / targetCount;

        // 1体あたりの上限は100%（通常ダメージ）
        perTargetMultiplier =
            Mathf.Min(perTargetMultiplier, 1f);

        return baseDamage * perTargetMultiplier;
    }

    // 弾が指定位置に向かって飛んできているかを判定する
    // defenderPosition：判定する側（防御者）の位置
    // projectile：判定対象の弾
    // toleranceAngle：許容する角度のずれ（度数）
    //   緩めの基準として60度程度がおすすめ
    public static bool IsApproaching(
        Vector3 defenderPosition,
        WeaponProjectile projectile,
        float toleranceAngle = 60f)
    {
        if (projectile == null) return false;

        Vector2 moveDir = projectile.MoveDirection;
        if (moveDir == Vector2.zero) return false;

        // 弾から防御者への方向
        Vector2 toDefender = (
            defenderPosition - projectile.transform.position
        ).normalized;

        // 弾の進行方向と「弾→防御者方向」の角度差を計算
        float angle = Vector2.Angle(moveDir, toDefender);

        // 角度差が許容範囲内なら「向かってきている」と判定
        return angle <= toleranceAngle;
    }
}