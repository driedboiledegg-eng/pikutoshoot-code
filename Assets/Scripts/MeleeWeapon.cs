using UnityEngine;
using System.Collections;

public class MeleeWeapon : WeaponBase
{
    [Header("=== 近接武器設定 ===")]
    [Tooltip("攻撃準備時の武器の移動速度")]
    public float dashSpeed = 15f;

    [Tooltip("斬撃の回数（2〜3）")]
    public int slashCount = 2;

    [Tooltip("斬撃の間隔（秒）")]
    public float slashInterval = 0.15f;

    [Tooltip("斬撃エフェクトのPrefab")]
    public GameObject slashEffectPrefab;

    [Tooltip("攻撃が当たった位置に出るエフェクト\n" +
             "HitSlashEffect Prefabをドラッグしてください")]
    public GameObject hitSlashEffectPrefab;

    [Tooltip("斬撃の範囲（半径）")]
    public float slashRadius = 0.8f;

    [Tooltip("ONなら新しい当たりの演出（斬った時は火花、防いだ時は弾く光）を使う（MeleeImpactEffect）\n" +
             "OFFなら以前の斬撃エフェクトのPrefab")]
    public bool useImpactEffects = true;

    [Tooltip("軌道に戻る速さ")]
    public float returnSpeed = 5f;

    [Tooltip("長押し時の最小半径")]
    public float minRadius = 0.5f;

    // 近接武器は長押しで半径が小さくなる
    protected override bool InvertHoldRadius => true;
    protected override float MinRadius => minRadius;

    // ★ バグ修正：WeaponBaseのmaxRadius/orbitSpeedAtMaxRadiusは
    //   近接武器では使われず、代わりにminRadius/orbitSpeedAtMinRadiusが
    //   使われるため、ここでWeaponDataの値を明示的に反映する
    public override void ApplyWeaponData(WeaponData data, int level)
    {
        base.ApplyWeaponData(data, level);
        if (data == null) return;

        minRadius = data.altRadius;
        orbitSpeedAtMinRadius = data.orbitSpeedAtMax;
    }

    // 目標の位置を記録
    private Vector3 targetPosition;

    // 攻撃中フラグ（斬撃コルーチン中）
    private bool isAttacking = false;

    // Firing状態に入った瞬間
    protected override void OnFiringEnter()
    {
        if (currentTarget != null)
            targetPosition = currentTarget.transform.position;
    }

    // 攻撃処理
    protected override void OnAttack(
        GameObject target,
        float damage,
        float defenseBreakRate,
        bool isCritical = false)
    {
        if (!isAttacking)
        StartCoroutine(PerformSlashes(
            damage, defenseBreakRate, isCritical));
    }

    // 複数回斬撃するコルーチン
    IEnumerator PerformSlashes(
        float damage, float defenseBreakRate,
        bool isCritical = false)
    {
        isAttacking = true;

        // WeaponDataから斬撃回数の追加・多段制限値を取得
        int totalSlashCount = slashCount;
        int maxTargetCount = 0;
        int maxBulletIntercept = 0;
        float maxDamagePercent = 100f;

        if (weaponData != null)
        {
            WeaponLevelData lvData =
                weaponData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                maxTargetCount = lvData.maxTargetCount;
                maxBulletIntercept = lvData.maxBulletIntercept;
                maxDamagePercent = lvData.maxDamagePercent;

                foreach (UniqueEffect effect in lvData.uniqueEffects)
                {
                    if (effect.effectType ==
                        UniqueEffectType.ExtraSlash)
                    {
                        totalSlashCount += (int)effect.effectValue;
                        Debug.Log($"⚔️ 斬撃回数+{(int)effect.effectValue}！" +
                                  $" 合計:{totalSlashCount}回");
                    }
                }
            }
        }

        for (int i = 0; i < totalSlashCount; i++)
        {
            // ★ 2回目以降の斬撃でも、一撃ごとに弾けるような演出を入れる
            //   （1回目はExecuteAttackで既に再生されている）
            if (i > 0) PlayFireRelease();

            // 以前の大きな斬撃の絵は、目立ちすぎて見にくいので新しい演出の時は出さない
            if (!useImpactEffects && slashEffectPrefab != null)
            {
                Instantiate(slashEffectPrefab,
                    transform.position,
                    transform.rotation);
            }

            // ★ 近接攻撃音を再生する
            if (AudioManager.Instance != null)
                AudioManager.Instance
                    .PlayMeleeAttackSE();

            Collider2D[] hits = Physics2D.OverlapCircleAll(
                transform.position, slashRadius);

            // ★ 敵キャラと敵弾を別々にリストアップ
            System.Collections.Generic.List<EnemyController>
                enemyTargets =
                new System.Collections.Generic.List
                    <EnemyController>();

            System.Collections.Generic.List<WeaponProjectile>
                bulletTargets =
                new System.Collections.Generic.List
                    <WeaponProjectile>();

            foreach (Collider2D hit in hits)
            {
                if (hit.CompareTag(enemyTag))
                {
                    EnemyController enemy =
                        hit.GetComponent<EnemyController>();
                    if (enemy != null)
                        enemyTargets.Add(enemy);
                }

                if (weaponType != WeaponType.Defense) continue;

                WeaponProjectile proj =
                    hit.GetComponent<WeaponProjectile>();

                if (proj != null && proj.isEnemyProjectile)
                    bulletTargets.Add(proj);
            }

            // ★ 敵キャラへの攻撃数を制限
            enemyTargets = DamageDistributionHelper
                .LimitTargets(enemyTargets, maxTargetCount);

            // ★ ダメージを分配して攻撃
            float perEnemyDamage =
                DamageDistributionHelper.CalculatePerTargetDamage(
                    damage, enemyTargets.Count, maxDamagePercent);

            foreach (EnemyController enemy in enemyTargets)
            {
                enemy.TakeDamage(
                    perEnemyDamage, defenseBreakRate, isCritical, element);

                if (useImpactEffects)
                {
                    // ★ 斬った時：細い斬り跡と、斬った向きへ散る火花
                    Vector3 enemyPos = enemy.transform.position;
                    Vector2 dir = enemyPos - transform.position;
                    if (dir.sqrMagnitude < 0.01f && player != null) dir = enemyPos - player.position;
                    MeleeImpactEffect.PlaySlash(enemyPos + new Vector3(0f, 0.15f, 0f), dir, element, isCritical);
                    if (isCritical) HitEffectManager.PlayCriticalHit(enemyPos);
                    continue;
                }

                if (isCritical)
                    HitEffectManager.PlayCriticalHit(
                        enemy.transform.position);
                else
                    HitEffectManager.PlayNormalHit(
                        enemy.transform.position);

                // ★ 敵の位置にヒット用エフェクトを出す
                if (hitSlashEffectPrefab != null)
                    Instantiate(
                        hitSlashEffectPrefab,
                        enemy.transform.position,
                        Quaternion.identity);
            }

            // ★ 敵弾への迎撃数を制限
            bulletTargets = DamageDistributionHelper
                .LimitTargets(bulletTargets, maxBulletIntercept);

            // ★ ダメージを分配して迎撃
            float perBulletDamage =
                DamageDistributionHelper.CalculatePerTargetDamage(
                    damage, bulletTargets.Count, maxDamagePercent);

            foreach (WeaponProjectile proj in bulletTargets)
            {
                HandleBulletIntercept(proj, perBulletDamage);
            }

            Debug.Log($"⚔️ 斬撃 {i + 1}/{totalSlashCount}！ " +
                $"敵{enemyTargets.Count}体・弾{bulletTargets.Count}個");

            yield return new WaitForSeconds(slashInterval);
        }

        isAttacking = false;
        ChangeState(WeaponState.PostFire);
    }

    // 1個の弾を迎撃する処理（分配後のダメージを使う）
    void HandleBulletIntercept(
        WeaponProjectile proj, float myDamage)
    {
        CollisionResult result =
            WeaponAttributeSystem.GetResult(
                proj.element, element, weaponType);

        if (result != CollisionResult.Cancel) return;

        float myEffectiveHP = myDamage * 5f;
        float projHP = proj.projectileHP;

        Debug.Log($"⚔️ 斬撃相殺！ " +
             $"斬撃HP:{myEffectiveHP} vs 弾HP:{projHP}");

        bool hasReflect = CheckHasReflect();

        // ★ 防いだ時：弾を弾くような光と火花
        if (useImpactEffects)
            MeleeImpactEffect.PlayParry(proj.transform.position, proj.transform.position - transform.position);
        else if (hitSlashEffectPrefab != null)
            Instantiate(
                hitSlashEffectPrefab,
                proj.transform.position,
                Quaternion.identity);

        if (myEffectiveHP >= projHP)
        {
            if (hasReflect)
            {
                proj.isEnemyProjectile = false;
                proj.ReflectDirection();
                Debug.Log("🪞 反射！敵の弾を跳ね返した！");
            }
            else
            {
                if (!useImpactEffects)
                    HitEffectManager.PlayNormalHit(
                        proj.transform.position);
                Destroy(proj.gameObject);
                Debug.Log("⚔️ 敵の弾を斬撃で相殺！");
            }
        }
        else
        {
            proj.projectileHP -= myEffectiveHP / 5f;
            Debug.Log($"⚔️ 弾HP残り：{proj.projectileHP}");
        }
    }

    // 反射効果を持っているか確認する
    bool CheckHasReflect()
    {
        if (weaponData == null) return false;

        WeaponLevelData lvData =
            weaponData.GetLevelData(currentLevel);

        if (lvData == null) return false;

        foreach (UniqueEffect e in lvData.uniqueEffects)
        {
            if (e.effectType == UniqueEffectType.Reflect)
                return true;
        }
        return false;
    }

    // ── Preparing：目標に向かって飛ぶ ──
    public override void OnPreparingUpdate()
    {
        if (currentTarget == null)
        {
            // 目標を見失ったら帰還
            ForceReturnToOrbit();
            return;
        }

        // 目標位置を更新
        targetPosition = currentTarget.transform.position;

        // 目標に向かって移動
        Vector3 dir = (targetPosition - transform.position).normalized;
        transform.position += dir * dashSpeed * Time.deltaTime;

        // ★ 目標の方向を向く
        FaceDirection(dir);

        // 目標に十分近づいたら攻撃開始
        float dist = Vector3.Distance(
            transform.position, targetPosition);

        if (dist < 0.3f)
        {
            Debug.Log($"⚔️ {gameObject.name} 目標に到達！");
            NotifyReachedTarget();
        }
    }

    // ── PostFire：軌道にゆっくり戻る ──
    public override void OnPostAttackUpdate()
    {
        // 現在の軌道上の位置を計算
        Vector3 orbitPos = GetCurrentOrbitPosition();
        float dist = Vector3.Distance(
            transform.position, orbitPos);

        // ★ 戻る方向を向く（移動前に計算）
        Vector3 returnDir = (orbitPos - transform.position).normalized;
        if (returnDir != Vector3.zero)
            FaceDirection(returnDir);

        // ゆっくり軌道に向かって移動
        transform.position = Vector3.MoveTowards(
            transform.position,
            orbitPos,
            returnSpeed * Time.deltaTime);

        // 軌道に十分近づいたら完了
        if (dist < 0.1f)
        {
            Debug.Log($"⚔️ {gameObject.name} 軌道に戻った！");
            NotifyReturnedToOrbit();
        }
    }

    // Sceneビューで斬撃範囲を表示
    protected override void DrawAdditionalGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, slashRadius);
    }
}