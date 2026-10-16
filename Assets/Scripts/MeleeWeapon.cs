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
        {
            targetPosition = currentTarget.transform.position;
            lastTargetPosition = targetPosition;
        }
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

    // ━━━ 1回の攻撃（斬撃を slashCount 回）━━━
    // この攻撃の間だけ使う値（斬撃ごとの処理 Strike で使う）
    float strikeDamage, strikeBreakRate;
    bool strikeCritical;
    int strikeMaxTargets, strikeMaxBullets;
    float strikeMaxDamagePercent;
    Vector3 lastTargetPosition;

    IEnumerator PerformSlashes(
        float damage, float defenseBreakRate,
        bool isCritical = false)
    {
        isAttacking = true;

        // WeaponDataから斬撃回数の追加・多段制限値を取得
        int totalSlashCount = slashCount;
        strikeMaxTargets = 0;
        strikeMaxBullets = 0;
        strikeMaxDamagePercent = 100f;
        strikeDamage = damage;
        strikeBreakRate = defenseBreakRate;
        strikeCritical = isCritical;

        if (weaponData != null)
        {
            WeaponLevelData lvData =
                weaponData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                strikeMaxTargets = lvData.maxTargetCount;
                strikeMaxBullets = lvData.maxBulletIntercept;
                strikeMaxDamagePercent = lvData.maxDamagePercent;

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
            if (UsesMeleeMotion)
            {
                // ★ 型ごとの動き（溜め → 速い一撃 → 余韻）。一撃の瞬間に Strike を呼ぶ
                yield return StartCoroutine(PlayMotion(i));
                yield return new WaitForSeconds(0.02f);
                continue;
            }

            // ─── 以前の動き（その場で拡大・縮小）───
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

            Strike(i, totalSlashCount);
            yield return new WaitForSeconds(slashInterval);
        }

        transform.localScale = BaseLocalScale;
        if (swingTrail != null) swingTrail.emitting = false;
        isAttacking = false;
        ChangeState(WeaponState.PostFire);
    }

    // 斬撃1回分の当たり判定・ダメージ・当たりの演出。敵に当たったら true
    bool Strike(int index, int total)
    {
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
            .LimitTargets(enemyTargets, strikeMaxTargets);

        // ★ ダメージを分配して攻撃
        float perEnemyDamage =
            DamageDistributionHelper.CalculatePerTargetDamage(
                strikeDamage, enemyTargets.Count, strikeMaxDamagePercent);

        foreach (EnemyController enemy in enemyTargets)
        {
            Vector3 enemyPos = enemy.transform.position;
            Vector2 dir = enemyPos - transform.position;
            if (dir.sqrMagnitude < 0.01f && player != null) dir = enemyPos - player.position;

            enemy.TakeDamage(
                perEnemyDamage, strikeBreakRate, strikeCritical, element);

            // ★ 手応え：敵が一瞬止まり、白く光って少し押される
            if (UsesMeleeMotion) enemy.OnMeleeHit(dir, strikeCritical);

            if (useImpactEffects)
            {
                // ★ 斬った時：細い斬り跡と、斬った向きへ散る火花
                MeleeImpactEffect.PlaySlash(enemyPos + new Vector3(0f, 0.15f, 0f), dir, element, strikeCritical);
                if (strikeCritical)
                {
                    HitEffectManager.PlayCriticalHit(enemyPos);
                    CameraShake.Shake(0.06f, 0.14f);   // 会心の時だけ、画面を少し揺らす
                }
                continue;
            }

            if (strikeCritical)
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
            .LimitTargets(bulletTargets, strikeMaxBullets);

        // ★ ダメージを分配して迎撃
        float perBulletDamage =
            DamageDistributionHelper.CalculatePerTargetDamage(
                strikeDamage, bulletTargets.Count, strikeMaxDamagePercent);

        foreach (WeaponProjectile proj in bulletTargets)
        {
            HandleBulletIntercept(proj, perBulletDamage);
        }

        Debug.Log($"⚔️ 斬撃 {index + 1}/{total}！ " +
            $"敵{enemyTargets.Count}体・弾{bulletTargets.Count}個");
        return enemyTargets.Count > 0;
    }

    // ━━━ 型ごとの動き ━━━
    //   どの型も「溜め → 速い一撃 → 余韻」。位置は毎フレーム目標の位置から決め直す（敵が動いても追う）
    //   一撃が当たったら、少しだけ止まる（ヒットストップ）
    const float HitStopTime = 0.05f;

    // 目標の今の位置（倒れて消えたら最後の位置）
    Vector3 TargetPos()
    {
        if (currentTarget != null) lastTargetPosition = currentTarget.transform.position;
        return lastTargetPosition;
    }

    IEnumerator PlayMotion(int index)
    {
        Vector3 target = TargetPos();
        Vector2 dir = target - transform.position;
        if (dir.sqrMagnitude < 0.01f && player != null) dir = target - player.position;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        dir.Normalize();

        switch (weaponData.meleeMotion)
        {
            case MeleeMotion.Thrust: yield return Thrust(dir); break;
            case MeleeMotion.Smash: yield return Smash(dir, index); break;
            case MeleeMotion.Bash: yield return Bash(dir); break;
            default: yield return Swing(dir, index); break;
        }
    }

    // 0→1 を duration 秒かけて step に渡す（最後は必ず1）
    IEnumerator Tween(float duration, System.Action<float> step)
    {
        float t = 0f;
        while (t < duration)
        {
            step(t / duration);
            yield return null;
            t += Time.deltaTime;
        }
        step(1f);
    }

    static float EaseOutQ(float t) => 1f - (1f - t) * (1f - t);
    static float EaseInQ(float t) => t * t;

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), sn = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * sn, v.x * sn + v.y * c);
    }

    // 振り抜き：敵の手前の「肩」を支点に、刃を弧を描いて振る。連続で斬る時は左右交互
    IEnumerator Swing(Vector2 dir, int index)
    {
        float side = index % 2 == 0 ? 1f : -1f;
        const float PivotBack = 1.0f, Reach = 0.75f;
        Vector3 startPos = transform.position;
        float startAngle = facingAngle;

        void Place(float sweep, float blend)
        {
            Vector2 d = Rotate(dir, sweep);
            Vector3 pos = TargetPos() - (Vector3)(dir * PivotBack) + (Vector3)(d * Reach);
            transform.position = Vector3.Lerp(startPos, pos, blend);
            SetMotionRotation(Mathf.LerpAngle(startAngle, MotionAngle(d), blend));
        }

        // 溜め：反対側へ振りかぶる
        yield return Tween(0.08f, t => Place(Mathf.Lerp(-side * 20f, -side * 85f, EaseOutQ(t)), EaseOutQ(t)));

        // 一撃：一気に振り抜く（真ん中を通った瞬間に当てる）
        bool struck = false, hit = false;
        if (swingTrail != null) { swingTrail.Clear(); swingTrail.emitting = true; }
        yield return Tween(0.07f, t =>
        {
            float sweep = Mathf.Lerp(-side * 85f, side * 80f, EaseInQ(t));
            Place(sweep, 1f);
            if (!struck && sweep * side >= 0f) { struck = true; hit = Strike(index, slashCount); }
        });
        if (hit) yield return new WaitForSeconds(HitStopTime);

        // 余韻：少し行き過ぎて戻る
        yield return Tween(0.07f, t => Place(Mathf.Lerp(side * 80f, side * 62f, EaseOutQ(t)), 1f));
        if (swingTrail != null) swingTrail.emitting = false;
    }

    // 突き：少し引いてから、まっすぐ素早く突き出し、すぐ引き戻す
    IEnumerator Thrust(Vector2 dir)
    {
        Vector3 startPos = transform.position;
        float startAngle = facingAngle;
        float aim = MotionAngle(dir);
        Vector3 Back() => TargetPos() - (Vector3)(dir * 0.9f);
        Vector3 Front() => TargetPos() - (Vector3)(dir * 0.12f);

        yield return Tween(0.09f, t =>
        {
            transform.position = Vector3.Lerp(startPos, Back(), EaseOutQ(t));
            SetMotionRotation(Mathf.LerpAngle(startAngle, aim, EaseOutQ(t)));
        });

        if (swingTrail != null) { swingTrail.Clear(); swingTrail.emitting = true; }
        yield return Tween(0.05f, t => transform.position = Vector3.Lerp(Back(), Front(), EaseInQ(t)));
        bool hit = Strike(0, 1);
        yield return new WaitForSeconds(hit ? HitStopTime + 0.03f : 0.04f);
        if (swingTrail != null) swingTrail.emitting = false;

        Vector3 from = transform.position;
        yield return Tween(0.08f, t => transform.position = Vector3.Lerp(from, TargetPos() - (Vector3)(dir * 0.55f), EaseOutQ(t)));
    }

    // 叩きつけ：大きく振り上げて、上から叩きつける。当たった瞬間に武器がつぶれ、画面が少し揺れる
    IEnumerator Smash(Vector2 dir, int index)
    {
        float side = index % 2 == 0 ? 1f : -1f;
        const float PivotBack = 0.95f, Reach = 0.8f;
        Vector3 startPos = transform.position;
        float startAngle = facingAngle;
        Vector3 baseScale = BaseLocalScale;

        void Place(float sweep, float blend)
        {
            Vector2 d = Rotate(dir, sweep);
            Vector3 pos = TargetPos() - (Vector3)(dir * PivotBack) + (Vector3)(d * Reach);
            transform.position = Vector3.Lerp(startPos, pos, blend);
            SetMotionRotation(Mathf.LerpAngle(startAngle, MotionAngle(d), blend));
        }

        // 溜め：大きく振り上げる（少しゆっくり）
        yield return Tween(0.13f, t => Place(Mathf.Lerp(-side * 30f, -side * 120f, EaseOutQ(t)), EaseOutQ(t)));

        if (swingTrail != null) { swingTrail.Clear(); swingTrail.emitting = true; }
        yield return Tween(0.06f, t => Place(Mathf.Lerp(-side * 120f, side * 5f, EaseInQ(t)), 1f));
        bool hit = Strike(index, slashCount);
        CameraShake.Shake(hit ? 0.035f : 0.02f, 0.08f);
        if (swingTrail != null) swingTrail.emitting = false;

        // 当たった瞬間につぶれて、ゆっくり戻る
        transform.localScale = new Vector3(baseScale.x * 1.18f, baseScale.y * 0.82f, baseScale.z);
        if (hit) yield return new WaitForSeconds(HitStopTime);
        yield return Tween(0.1f, t => transform.localScale = Vector3.Lerp(
            new Vector3(baseScale.x * 1.18f, baseScale.y * 0.82f, baseScale.z), baseScale, EaseOutQ(t)));
    }

    // 押し出し：盾の面を敵に向けて少し引き、体当たりのように前へ押す
    IEnumerator Bash(Vector2 dir)
    {
        Vector3 startPos = transform.position;
        float startAngle = facingAngle;
        float face = MotionAngle(new Vector2(-dir.y, dir.x));   // 長い方を、向きと直角に（面を敵へ）
        Vector3 baseScale = BaseLocalScale;
        Vector3 Back() => TargetPos() - (Vector3)(dir * 0.75f);
        Vector3 Front() => TargetPos() - (Vector3)(dir * 0.2f);

        yield return Tween(0.08f, t =>
        {
            transform.position = Vector3.Lerp(startPos, Back(), EaseOutQ(t));
            SetMotionRotation(Mathf.LerpAngle(startAngle, face, EaseOutQ(t)));
        });
        yield return Tween(0.06f, t =>
        {
            transform.position = Vector3.Lerp(Back(), Front(), EaseInQ(t));
            transform.localScale = baseScale * Mathf.Lerp(1f, 1.12f, t);
        });
        bool hit = Strike(0, 1);
        if (hit) yield return new WaitForSeconds(HitStopTime);

        Vector3 from = transform.position;
        yield return Tween(0.08f, t =>
        {
            transform.position = Vector3.Lerp(from, TargetPos() - (Vector3)(dir * 0.45f), EaseOutQ(t));
            transform.localScale = baseScale * Mathf.Lerp(1.12f, 1f, EaseOutQ(t));
        });
    }

    // ━━━ 振った軌跡（一撃の間だけ出す細い残像の弧）━━━
    TrailRenderer swingTrail;

    protected override void Start()
    {
        base.Start();
        CreateSwingTrail();
    }

    void CreateSwingTrail()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        GameObject obj = new GameObject("SwingTrail");
        obj.transform.SetParent(transform, false);

        // 刃の先寄り（絵の長い方の6割）から出す
        if (sr != null && sr.sprite != null)
        {
            Vector2 ext = sr.sprite.bounds.extents;
            if (ext.y > ext.x * 1.6f) obj.transform.localPosition = new Vector3(0f, ext.y * 0.6f, 0f);
            else if (ext.x > ext.y * 1.6f) obj.transform.localPosition = new Vector3(ext.x * 0.6f, 0f, 0f);
        }

        swingTrail = obj.AddComponent<TrailRenderer>();
        swingTrail.time = 0.09f;
        swingTrail.minVertexDistance = 0.02f;
        swingTrail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.12f), new Keyframe(1f, 0f));
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) swingTrail.material = new Material(shader);
        Color tint = Color.Lerp(Color.white, GetElementBaseColor(), 0.3f);
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(tint, 1f) },
            new[] { new GradientAlphaKey(0.65f, 0f), new GradientAlphaKey(0f, 1f) });
        swingTrail.colorGradient = g;
        GetBelowWeaponSorting(1, out string layer, out int order);
        swingTrail.sortingLayerName = layer;
        swingTrail.sortingOrder = order;
        swingTrail.emitting = false;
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

        float stopDistance = UsesMeleeMotion ? 0.6f : 0.3f;
        if (dist < stopDistance)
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