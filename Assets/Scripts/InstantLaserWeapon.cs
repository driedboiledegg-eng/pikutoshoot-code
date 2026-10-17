using UnityEngine;
using System.Collections.Generic;

// 一瞬でビームを出す武器
// ためらわずに攻撃したい敵や、確実に落としたい敵弾に向けて
// その場ですぐビームが届く（今までの弓のような「飛んでいく時間」がない）
public class InstantLaserWeapon : WeaponBase
{
    // 敵が呼んだペットには当たり判定が無いので、狙わない
    protected override bool CanTargetEnemyPets => false;

    [Header("=== 瞬間レーザー設定 ===")]
    [Tooltip("ビームの届く長さ")]
    public float laserRange = 12f;

    [Tooltip("ビームの太さ（見た目・当たり判定の太さ）")]
    public float laserWidth = 0.3f;

    [Header("=== 見た目 ===")]
    [Tooltip("ビームの見た目にするPrefab（細長い光の板など）")]
    public GameObject laserVisualPrefab;

    [Tooltip("ビームが見えている時間（秒）")]
    public float laserVisualDuration = 0.15f;

    protected override void OnFiringEnter()
    {
        Debug.Log(gameObject.name + " レーザーを構える...");
    }

    // ターゲットに向けて、一瞬でビームを出す
    protected override void OnAttack(
        GameObject target,
        float damage,
        float defenseBreakRate,
        bool isCritical = false)
    {
        if (target == null) return;

        Vector2 dir = (
            target.transform.position - transform.position
        ).normalized;

        FireInstantLaser(dir, damage, defenseBreakRate, isCritical);
    }

    // ビームの本体：見た目を出しつつ、通り道にいる敵に効果を与える
    void FireInstantLaser(
        Vector2 dir, float damage,
        float defenseBreakRate, bool isCritical)
    {
        // 見た目のビームを一瞬だけ表示する
        ShowLaserVisual(dir);

        // このビームの通り道にある物を、全部まとめて調べる
        RaycastHit2D[] hits = Physics2D.RaycastAll(
            transform.position, dir, laserRange);

        // 一度に何体まで攻撃できるかは
        // 武器のレベルデータの数字を使う（今までの武器と共通の仕組み）
        int maxTargetCount = GetMaxTargetCount();
        float maxDamagePercent = GetMaxDamagePercent();

        List<EnemyController> hitEnemyList =
            new List<EnemyController>();

        foreach (RaycastHit2D hit in hits)
        {
            // 攻撃タイプなら：通り道にいる敵をリストに集める
            if (weaponType == WeaponType.Attack &&
                hit.collider.CompareTag("Enemy"))
            {
                EnemyController enemy =
                    hit.collider.GetComponent<EnemyController>();
                if (enemy != null &&
                    !hitEnemyList.Contains(enemy))
                    hitEnemyList.Add(enemy);
            }

            // 防御タイプなら：通り道にいる敵の弾をその場で消す
            if (weaponType == WeaponType.Defense)
            {
                WeaponProjectile proj = hit.collider
                    .GetComponent<WeaponProjectile>();

                if (proj != null && proj.isEnemyProjectile)
                {
                    CollisionResult result =
                        WeaponAttributeSystem.GetResult(
                            proj.element, element, weaponType);

                    if (result == CollisionResult.Cancel)
                    {
                        HitEffectManager.PlayNormalHit(
                            proj.transform.position);
                        Destroy(proj.gameObject);
                        Debug.Log("⚡ 瞬間レーザーで弾を迎撃！");
                    }
                }
            }
        }

        // 集めた敵たちに、上限のルールに沿ってダメージを分配する
        if (hitEnemyList.Count > 0)
        {
            hitEnemyList = DamageDistributionHelper
                .LimitTargets(hitEnemyList, maxTargetCount);

            float perEnemyDamage = DamageDistributionHelper
                .CalculatePerTargetDamage(
                    damage, hitEnemyList.Count, maxDamagePercent);

            foreach (EnemyController enemy in hitEnemyList)
            {
                enemy.TakeDamage(
                    perEnemyDamage, defenseBreakRate, isCritical, element);

                if (isCritical)
                    HitEffectManager.PlayCriticalHit(
                        enemy.transform.position);
                else
                    HitEffectManager.PlayNormalHit(
                        enemy.transform.position);
            }
        }
    }

    // ビームの見た目を、一瞬だけ表示する
    void ShowLaserVisual(Vector2 dir)
    {
        if (laserVisualPrefab == null) return;

        GameObject visual = Instantiate(
            laserVisualPrefab,
            transform.position,
            Quaternion.identity);

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        visual.transform.rotation =
            Quaternion.Euler(0, 0, angle - 90f);

        visual.transform.localScale = new Vector3(
            laserWidth, laserRange, 1f);

        // ビームの中心を、武器の位置から進行方向へずらす
        visual.transform.position =
            (Vector3)((Vector2)transform.position +
            dir * (laserRange / 2f));

        Destroy(visual, laserVisualDuration);
    }

    // 武器のレベルデータから「最大何体まで攻撃できるか」を取り出す
    int GetMaxTargetCount()
    {
        if (weaponData == null) return 0;
        WeaponLevelData lvData =
            weaponData.GetLevelData(currentLevel);
        return lvData != null ? lvData.maxTargetCount : 0;
    }

    // 武器のレベルデータから「合計ダメージの割合」を取り出す
    float GetMaxDamagePercent()
    {
        if (weaponData == null) return 100f;
        WeaponLevelData lvData =
            weaponData.GetLevelData(currentLevel);
        return lvData != null ? lvData.maxDamagePercent : 100f;
    }
}