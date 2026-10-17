using UnityEngine;

// プレイヤーが使う範囲攻撃武器
// 敵をターゲットにして、その地点に範囲攻撃を発動する
public class AreaAttackWeapon : WeaponBase
{
    // 敵が呼んだペットには当たり判定が無いので、狙わない
    protected override bool CanTargetEnemyPets => false;

    [Header("=== 範囲攻撃設定 ===")]
    [Tooltip("攻撃範囲の半径")]
    public float areaRadius = 2f;

    [Tooltip("予告を表示してから実際に発動するまでの時間（秒）")]
    public float warningDuration = 0.6f;

    [Header("=== 予告エフェクト ===")]
    public GameObject warningIndicatorPrefab;

    [Header("=== 攻撃エフェクト ===")]
    public GameObject attackEffectPrefab;

    protected override void OnFiringEnter()
    {
        Debug.Log($"{gameObject.name} 範囲攻撃の構え...");
    }

    protected override void OnAttack(
        GameObject target,
        float damage,
        float defenseBreakRate,
        bool isCritical = false)
    {
        if (target == null) return;

        // ターゲットの位置に範囲攻撃を発動する
        Vector3 targetPos = target.transform.position;

        AreaAttackExecutor.Execute(
            this,
            targetPos,
            areaRadius,
            warningDuration,
            damage,
            defenseBreakRate,
            AreaAttackCaster.Player,
            warningIndicatorPrefab,
            attackEffectPrefab);
    }
}