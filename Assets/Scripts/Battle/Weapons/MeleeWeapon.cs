using UnityEngine;
using System.Collections;

public class MeleeWeapon : WeaponBase
{
    [Header("=== 近接武器設定 ===")]
    [Tooltip("攻撃準備時の武器の移動速度")]
    public float dashSpeed = 15f;

    [Tooltip("斬撃の回数（2〜3）")]
    public int slashCount = 2;

    // ★ 1回の攻撃で振る回数：武器のデータの slashCount ＋ そのレベルの「斬撃回数+」（ExtraSlash）。
    //   武器ごとに違う（木の枝は1回、木剣は2回、鎌は3回など）。敵の近接攻撃も同じ数え方（EnemyVisualController）
    public const int BaseSlashCount = 2;
    public static int SlashCountFor(WeaponData data, int level, int baseCount = -1)
    {
        int count = baseCount > 0 ? baseCount : (data != null ? data.slashCount : BaseSlashCount);
        WeaponLevelData lv = data != null ? data.GetLevelData(level) : null;
        if (lv != null)
            foreach (UniqueEffect effect in lv.uniqueEffects)
                if (effect.effectType == UniqueEffectType.ExtraSlash) count += (int)effect.effectValue;
        return Mathf.Max(1, count);
    }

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
        slashCount = Mathf.Max(1, data.slashCount);   // ★ 振る回数は武器ごと（以前は Prefab の2回に固定）
        if (data.slashRadius > 0f) slashRadius = data.slashRadius;   // ★ 当たる広さも武器ごと（村長の木剣は広い）
    }

    // 目標の位置を記録
    private Vector3 targetPosition;

    // 攻撃中フラグ（斬撃コルーチン中）
    private bool isAttacking = false;
    bool blockingBullet;   // 盾が弾に触れた：振りかぶらずに弾く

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
                        GameLog.Verbose($"⚔️ 斬撃回数+{(int)effect.effectValue}！" +
                                  $" 合計:{totalSlashCount}回");
                    }
                }
            }
        }

        // ★ 弾を弾く時：触れた瞬間に1回当てて弾を消し（間に合わせるため）、
        //   そのまま武器の振る動きを本来の回数だけ振る（2026-10-25。以前は動きを省いて1回当てるだけで、村長の木剣も1回しか振らなかった）。
        //   弾いた後は、次まで早く戻る
        bool blocked = blockingBullet;
        if (blockingBullet)
        {
            blockingBullet = false;
            Strike(0, totalSlashCount);
        }

        // ★ 2026-10-29 対の剣：もう1本の刃を出して、並んで振る（対の近衛剣）
        bool twin = UsesMeleeMotion && weaponData != null && weaponData.twinStrike && holdSource == null;
        if (twin) CreateTwin();

        for (int i = 0; i < totalSlashCount; i++)
        {
            if (UsesMeleeMotion)
            {
                // ★ 型ごとの動き（溜め → 速い一撃 → 余韻）。一撃の瞬間に Strike を呼ぶ
                if (twin && twinBlade != null)
                {
                    bool twinDone = false;
                    StartCoroutine(PlayTwinMotion(i, totalSlashCount, () => twinDone = true));
                    yield return StartCoroutine(PlayMotion(i));
                    while (!twinDone) yield return null;
                    yield return new WaitForSeconds(0.02f);
                    continue;
                }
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
        if (twinBlade != null) StartCoroutine(FadeTwin(twinBlade));
        twinBlade = null;
        isAttacking = false;
        if (blocked) extraChargingTime = -chargingDuration * 0.6f;
        ChangeState(WeaponState.PostFire);
    }

    // 斬撃1回分の当たり判定・ダメージ・当たりの演出。敵に当たったら true
    bool Strike(int index, int total) => Strike(index, total, transform.position);

    bool Strike(int index, int total, Vector3 center)
    {
        // ★ 近接攻撃音を再生する
        if (holdSource == null)
            Sound.Play(Sound.MeleeSwing, 0.8f, AudioManager.Instance != null ? AudioManager.Instance.meleeAttackSE : null);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            center, slashRadius);

        // ★ 敵キャラと敵弾を別々にリストアップ
        System.Collections.Generic.List<EnemyController>
            enemyTargets =
            new System.Collections.Generic.List
                <EnemyController>();

        System.Collections.Generic.List<WeaponProjectile>
            bulletTargets =
            new System.Collections.Generic.List
                <WeaponProjectile>();

        bool hitPet = false;
        foreach (Collider2D hit in hits)
        {
            // ★ 敵が呼んだペット（狼など）も斬る
            if (hit.CompareTag(EnemyPetTag) && !(blockOnly && weaponType == WeaponType.Defense))
            {
                PetBase pet = hit.GetComponent<PetBase>();
                if (pet != null && pet.isEnemyPet)
                {
                    pet.TakeDamage(strikeDamage);
                    hitPet = true;
                    if (useImpactEffects)
                        MeleeImpactEffect.PlaySlash(pet.transform.position, pet.transform.position - transform.position,
                            element, strikeCritical);
                }
                continue;
            }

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

        // ★ 2026-10-26：防ぐだけの武器は、弾を消すだけで敵には当てない
        if (blockOnly && weaponType == WeaponType.Defense) enemyTargets.Clear();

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
            Vector2 dir = enemyPos - center;
            if (dir.sqrMagnitude < 0.01f && player != null) dir = enemyPos - player.position;

            // ★ 相手の盾が受け止める（2026-10-23。MeleeParry）。全部消されたら当たらない
            float dealt = weaponType == WeaponType.Attack ? MeleeParry.DefendEnemy(enemy, center, perEnemyDamage) : perEnemyDamage;
            if (dealt <= 0f) continue;
            enemy.TakeDamage(
                dealt, strikeBreakRate, strikeCritical, element);
            ApplyMeleeEngravings(enemy, dealt);   // ★ 2026-10-26 刻印（鈍足・防御ダウン・吸血）

            // ★ 手応え：敵が一瞬止まり、白く光って少し押される
            if (UsesMeleeMotion) enemy.OnMeleeHit(dir, strikeCritical, weaponData != null ? weaponData.hitKnockback : 1f);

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

        GameLog.Verbose($"⚔️ 斬撃 {index + 1}/{total}！ " +
            $"敵{enemyTargets.Count}体・弾{bulletTargets.Count}個");
        return enemyTargets.Count > 0 || hitPet;
    }

    // ━━━ 型ごとの動き（MeleeMotionRunner。敵の近接武器と共通）━━━

    // 目標の今の位置（倒れて消えたら最後の位置）
    Vector3 TargetPos()
    {
        DropReflectedTarget();
        if (currentTarget != null) lastTargetPosition = currentTarget.transform.position;
        return lastTargetPosition;
    }

    // ★ 2026-10-28：狙っていた敵の弾が反射されて（自分の弾になって）飛んでいったら、もう追わない。
    //   以前は、盾・村長の木剣が反射した弾を追いかけ、2回目以降の斬撃が弾の飛ぶ先（射程の外の敵）まで届いていた
    bool DropReflectedTarget()
    {
        if (currentTarget == null) return false;
        WeaponProjectile p = currentTarget.GetComponent<WeaponProjectile>();
        if (p == null || p.isEnemyProjectile) return false;
        currentTarget = null;   // 斬る位置は、反射した時の位置（lastTargetPosition）のまま
        return true;
    }

    IEnumerator PlayMotion(int index)
    {
        Vector3 target = TargetPos();
        Vector2 dir = target - transform.position;
        if (dir.sqrMagnitude < 0.01f && player != null) dir = target - player.position;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;

        MeleeMotionContext c = new MeleeMotionContext
        {
            transform = transform,
            motion = weaponData.meleeMotion,
            targetPos = TargetPos,
            dir = dir.normalized,
            index = index,
            angleOf = MotionAngle,
            setRotation = SetMotionRotation,
            startAngle = facingAngle,
            baseScale = BaseLocalScale,
            strike = () => Strike(index, slashCount),
            trail = swingTrail,
        };
        yield return StartCoroutine(MeleeMotionRunner.Run(c));
    }

    // ━━━ 2026-10-29 対の剣（twinStrike）━━━
    //   もう1本の刃（光る写し）が、射程の中の別の敵を同時に斬る。1体しかいなければ、同じ敵を反対側から斬る
    Transform twinBlade;
    GameObject twinTarget;
    Vector3 twinLastPos;

    void CreateTwin()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        GameObject g = new GameObject("TwinBlade");
        SpriteRenderer t = g.AddComponent<SpriteRenderer>();
        t.sprite = sr.sprite;
        t.color = new Color(1f, 0.97f, 0.85f, 0.85f);
        t.sharedMaterial = sr.sharedMaterial;
        RenderLayers.Set(t, RenderLayers.GetName(sr));
        t.sortingOrder = sr.sortingOrder - 1;
        g.transform.localScale = transform.lossyScale;
        Vector2 side = player != null ? (Vector2)(transform.position - player.position) : Vector2.right;
        side = side.sqrMagnitude > 0.0001f ? new Vector2(-side.y, side.x).normalized : Vector2.right;
        g.transform.position = transform.position + (Vector3)(side * 0.45f);
        g.transform.rotation = transform.rotation;
        twinBlade = g.transform;
        twinTarget = null;   // 攻撃ごとに選び直す
        MeleeImpactEffect.PlayParry(g.transform.position, side);   // 現れる時に小さく光る
    }

    // もう1本が狙う相手：射程の中で、今の目標とは別の、目標にいちばん近い敵。いなければ同じ目標
    GameObject PickTwinTarget()
    {
        Vector3 from = player != null ? player.position : transform.position;
        Vector3 near = TargetPos();
        EnemyController best = null;
        float bestD = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.gameObject == currentTarget) continue;
            if (Vector2.Distance(e.transform.position, from) > attackRange) continue;
            float d = Vector2.Distance(e.transform.position, near);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best != null ? best.gameObject : currentTarget;
    }

    Vector3 TwinTargetPos()
    {
        if (twinTarget != null) twinLastPos = twinTarget.transform.position;
        return twinLastPos;
    }

    IEnumerator PlayTwinMotion(int index, int total, System.Action done)
    {
        Transform t = twinBlade;
        if (t == null) { done(); yield break; }
        if (twinTarget == null || twinTarget == currentTarget || !twinTarget.activeInHierarchy) twinTarget = PickTwinTarget();
        twinLastPos = twinTarget != null ? twinTarget.transform.position : TargetPos();
        Vector2 dir = TwinTargetPos() - t.position;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        Vector3 baseScale = t.localScale;
        MeleeMotionContext c = new MeleeMotionContext
        {
            transform = t,
            motion = weaponData.meleeMotion,
            targetPos = TwinTargetPos,
            dir = dir.normalized,
            index = index + 1,   // 反対側から
            angleOf = MotionAngle,
            setRotation = a => { if (t != null) t.rotation = Quaternion.Euler(0f, 0f, a); },
            startAngle = t.eulerAngles.z,
            baseScale = baseScale,
            strike = () => t != null && Strike(index, total, t.position),
            trail = null,
            shake = false,
        };
        yield return StartCoroutine(MeleeMotionRunner.Run(c));
        done();
    }

    IEnumerator FadeTwin(Transform t)
    {
        SpriteRenderer sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
        Color c0 = sr != null ? sr.color : Color.white;
        for (float k = 0f; k < 1f && t != null; k += Time.deltaTime / 0.2f)
        {
            if (sr != null) sr.color = new Color(c0.r, c0.g, c0.b, c0.a * (1f - k));
            t.position = Vector3.Lerp(t.position, transform.position, 0.2f);
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (twinBlade != null) Destroy(twinBlade.gameObject);
        twinBlade = null;
    }

    // ━━━ 振った軌跡（一撃の間だけ出す細い残像の弧）━━━
    TrailRenderer swingTrail;

    protected override void Start()
    {
        base.Start();
        GetBelowWeaponSorting(1, out string layer, out int order);
        swingTrail = MeleeMotionRunner.CreateTrail(transform, GetComponent<SpriteRenderer>(),
            Color.Lerp(Color.white, GetElementBaseColor(), 0.3f), 0.12f, layer, order);
    }

    // 1個の弾を迎撃する処理（分配後のダメージを使う）
    void HandleBulletIntercept(
        WeaponProjectile proj, float myDamage)
    {
        CollisionResult result =
            WeaponAttributeSystem.GetResult(
                proj.element, element, weaponType);

        if (result != CollisionResult.Cancel) return;

        float myEffectiveHP = myDamage * BlockMultiplier;   // 2026-10-26 武器ごとの倍率
        float projHP = proj.projectileHP;

        GameLog.Verbose($"⚔️ 斬撃相殺！ " +
             $"斬撃HP:{myEffectiveHP} vs 弾HP:{projHP}");

        bool hasReflect = CheckHasReflect();

        BattleEvents.RaisePlayerBlocked(proj.transform.position);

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
                GameLog.Verbose("🪞 反射！敵の弾を跳ね返した！");
            }
            else
            {
                if (!useImpactEffects)
                    HitEffectManager.PlayNormalHit(
                        proj.transform.position);
                ProjectileFall.Drop(proj, transform.position);   // ★ 2026-10-26 はじかれて回って落ちる
                GameLog.Verbose("⚔️ 敵の弾を斬撃で相殺！");
            }
        }
        else
        {
            proj.projectileHP -= myDamage;
            GameLog.Verbose($"⚔️ 弾HP残り：{proj.projectileHP}");
        }
    }

    // ★ 2026-10-26：近接の刻印を、当たった敵に（鈍足・防御ダウン）、自分に（吸血）
    void ApplyMeleeEngravings(EnemyController enemy, float dealt)
    {
        if (weaponData == null || enemy == null || holdSource != null) return;
        WeaponLevelData lv = weaponData.GetLevelData(currentLevel);
        if (lv == null || lv.uniqueEffects == null) return;
        foreach (UniqueEffect e in lv.uniqueEffects)
        {
            switch (e.effectType)
            {
                case UniqueEffectType.SlowEnemy: enemy.ApplySlow(e.effectValue, e.duration); break;
                case UniqueEffectType.DefenseDown: enemy.ApplyDefenseDown(e.effectValue, e.duration); break;
                case UniqueEffectType.Lifesteal:
                    PlayerController pc = player != null ? player.GetComponent<PlayerController>() : null;
                    if (pc != null) pc.Heal(dealt * e.effectValue);
                    break;
            }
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
        DropReflectedTarget();   // ★ ほかの武器が反射した弾は追わない
        if (currentTarget == null)
        {
            // 目標を見失ったら帰還
            ForceReturnToOrbit();
            return;
        }

        // ★ 弾を迎えに行く盾：弾の来る先へ先回りし、触れる距離に入ったら振りかぶらずにすぐ弾く（2026-10-25）
        WeaponProjectile bullet = weaponType == WeaponType.Defense ? currentTarget.GetComponent<WeaponProjectile>() : null;
        if (bullet != null)
        {
            Vector3 bp = bullet.transform.position;
            float gap = Vector3.Distance(transform.position, bp);
            if (gap <= slashRadius)
            {
                blockingBullet = true;
                NotifyReachedTarget();
                return;
            }
            float lead = gap / Mathf.Max(1f, dashSpeed);
            targetPosition = bp + (Vector3)(bullet.MoveDirection * bullet.Speed * lead);
            Vector3 toward = (targetPosition - transform.position).normalized;
            transform.position += toward * dashSpeed * Time.deltaTime;
            FaceDirection(toward);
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
            GameLog.Verbose($"⚔️ {gameObject.name} 目標に到達！");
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
            GameLog.Verbose($"⚔️ {gameObject.name} 軌道に戻った！");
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