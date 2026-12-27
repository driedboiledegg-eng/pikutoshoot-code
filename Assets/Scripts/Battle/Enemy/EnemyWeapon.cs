using UnityEngine;
using System.Collections.Generic;

// 敵が装備する武器スクリプト（WeaponData方式）
// 敵Prefabの子オブジェクトとして配置する
public class EnemyWeapon : MonoBehaviour
{
    [Header("=== 武器データ ===")]
    [Tooltip("この敵が持つ武器のデータ\n" +
             "プレイヤー用と同じWeaponDataを使い回せる")]
    public WeaponData weaponData;
    // ★ 2026-11-13 弾を撃つ武器か（盾などの守りは含めない）。EnemySpawner が「1章は遠距離の敵を同時に2体まで」に使う
    public bool IsRangedAttack => weaponData != null && weaponData.weaponType != WeaponType.Defense && weaponData.projectilePrefab != null;

    [Tooltip("武器のレベル（1〜5）")]
    public int weaponLevel = 1;

    [Header("=== 射程設定 ===")]
    [Tooltip("この距離以内にプレイヤーが来たら攻撃する\n" +
             "0以下にすると無制限になる（非推奨）")]
    public float attackRange = 5f;

    [Header("=== 表示位置 ===")]
    [Tooltip("敵本体からの武器のオフセット位置")]
    public Vector2 weaponOffset = new Vector2(0.5f, 0f);

    // 内部変数（WeaponDataから読み込んだ値）
    private float attackPower;
    private float attackReferenceRate;
    private float attackCooldown;
    // ★ 2026-11-09 ボス固有の動き（BossMovement）が、HPが減った後に撃つ間隔を縮めるのに使う（1 で元のまま）
    [System.NonSerialized] public float cooldownScale = 1f;
    // ★ 2026-12-08 弾の 1 発の重さの倍率（敵ごとの Prefab の値。1 で元のまま）。遠くから撃つ敵の弾は「武器の攻撃力＋敵の攻撃」がそのまま乗るので、
    //   プレイヤー用には軽い連射の武器（梢の短弓など）でも 1 発が重くなる。章ごとの敵の強さはこれで合わせる（近接は EnemyMeleeWeapon.damageScale）
    [Tooltip("弾の 1 発の重さの倍率（1 で元のまま）")]
    public float damageScale = 1f;
    private GameObject projectilePrefab;
    private float projectileSpeed;
    private WeaponElement element;
    private WeaponType weaponType;
    private GameObject slashEffectPrefab;
    private float slashRadius;

    // 多段攻撃の制限値
    private int maxBulletIntercept = 0;
    private float maxDamagePercent = 100f;

    private float attackTimer = 0f;
    // ★ 2026-11-11 投石紐（idleChargeMax）：プレイヤーと同じく、撃たずに待った時間で威力が上がる（8秒で最大）。
    //   敵は間隔が決まっているので、撃てるようになってからも 2〜5 秒のどこかまで待ってから放つ（待った分だけ強い石。2026-11-12 満タン5秒）
    float lastShotTime = -99f, chargeWait = 4f;
    public float IdleCharge01 => weaponData != null && weaponData.idleChargeMax > 1f ? Mathf.Clamp01((Time.time - lastShotTime) / SlingSpin.ChargeSeconds - chargeLost) : 0f;
    // ★ 2026-12-26 羊飼い：回している間に当てられると、溜まりが 1 段（1/3）落ちる
    float chargeLost;
    public bool LoseCharge() { if (weaponData == null || weaponData.idleChargeMax <= 1f || IdleCharge01 < 0.08f) return false; chargeLost += Mathf.Min(1f / 3f, IdleCharge01); return true; }
    // 離れて撃つ村人は、溜まりの上限を 2 倍に抑える（3 倍だと 1 発で HP の 2 割を超えた）
    float ChargeMax => folkGun ? Mathf.Min(weaponData.idleChargeMax, 2f) : weaponData.idleChargeMax;
    bool folkGun;
    int thrown; bool greatNow;   // 何本目か・今投げているのが大槍か
    public void DelayAttack(float seconds) => attackTimer -= seconds;   // ★ 2026-11-08 魔法剣：次の攻撃を遅らせる
    private Transform player;
    private SpriteRenderer weaponSprite;

    void Start()
    {
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        SetupWeaponVisual();
        ApplyWeaponStats();

        // ★ 属性に応じた色のもやもやパーティクルを敵自身に付ける
        AttachEnemyElementParticle();

        attackTimer = Random.Range(0f, attackCooldown);
        lastShotTime = Time.time - attackTimer;   // 溜めは出た時から始まる
        chargeWait = Random.Range(2f, 5f);   // 2026-11-12 満タン5秒に合わせて
    }

    void SetupWeaponVisual()
    {
        // 武器の見た目は表示しない
    }

    void ApplyWeaponStats()
    {
        EnemyController enemyCtrl =
            GetComponentInParent<EnemyController>();
        float basePower = enemyCtrl != null
            ? enemyCtrl.BasePower : 0f;

        if (weaponData == null)
        {
            attackPower = 8f;
            attackReferenceRate = 0.5f;
            attackCooldown = 3f;
            projectileSpeed = 5f;
            element = WeaponElement.Physical;
            weaponType = WeaponType.Attack;
            slashRadius = 1f;
            return;
        }

        WeaponLevelData lvData =
            weaponData.GetLevelData(weaponLevel);

        if (lvData != null)
        {
            attackPower = lvData.attackPower + basePower;
            attackReferenceRate = lvData.attackReferenceRate;
            maxBulletIntercept = lvData.maxBulletIntercept;
            maxDamagePercent = lvData.maxDamagePercent;
        }
        else
        {
            attackPower = 8f + basePower;
            attackReferenceRate = 0.5f;
        }

        attackCooldown =
            weaponData.firingDuration +
            weaponData.postFireDuration +
            weaponData.chargingDuration;

        projectilePrefab = weaponData.projectilePrefab;
        projectileSpeed = weaponData.projectileSpeed;
        element = weaponData.element;
        weaponType = weaponData.weaponType;
        slashEffectPrefab = weaponData.slashEffectPrefab;
        slashRadius = weaponData.slashRadius > 0
            ? weaponData.slashRadius : 1f;

        if (weaponData.attackRange > 0)
            attackRange = weaponData.attackRange;
    }

    void Update()
    {
        if (player == null) return;
        // ★ プレイヤーが姿を隠している（羽隠れ）・持ち主が味方になっている（獣語り）間は攻撃しない
        if (SkillStatus.PlayerHidden || SkillStatus.IsCharmed(this)) return;
        if (SkillStatus.AttacksHeld(this)) return;   // ★ 2026-11-16 3章 §10 王の玉座：座っている間は攻撃しない

        attackTimer += Time.deltaTime;

        // 防御タイプは常に弾を探す
        if (weaponType == WeaponType.Defense)
        {
            List<WeaponProjectile> bullets =
                FindIncomingPlayerBullets();

            EnemyController look = GetComponentInParent<EnemyController>();
            if (look != null && look.IsLookout) { if (bullets.Count > 0 && look.FolkMayFlick()) { AttackBullets(bullets); look.FolkFlicked(); return; } }   // ★ 2026-12-26 見張り番：撃つ番とは別に、石で落とす
            else if (bullets.Count > 0 &&
                attackTimer >= attackCooldown * cooldownScale)
            {
                attackTimer = 0f;
                AttackBullets(bullets);
                return;
            }
        }

        if (attackTimer < attackCooldown * cooldownScale) return;
        if (!Chapter7Field.EnemyMayAttack(GetComponentInParent<EnemyController>())) return;   // ★ 7章 対等の卓
        EnemyController folk = GetComponentInParent<EnemyController>();
        if (folk != null && folk.IsFolkGunner ? !folk.FolkMayShoot() : !CodeFigureView.MayShoot(folk, attackCooldown)) return;   // ★ 2026-12-25 コードで描く敵：跳ぶ・スキルの構えの途中と、撃つ合間の歩く番では撃ち始めない

        // ★ 2026-10-26：近くに呼び出した動物がいれば、プレイヤーより先に動物を撃つ
        Transform target = EnemyTargets.For(transform.position, player, Mathf.Max(AllyBeast.AggroRadius, attackRange));
        aimTarget = target;

        if (attackRange > 0)
        {
            float dist = Vector2.Distance(
                transform.position, target.position);
            if (dist > attackRange * Chapter4Field.RangedRangeScale(true)) return;   // ★ 2026-11-02 吹雪の帳
        }

        // ★ 2026-11-02 発破筒・霜の機雷は弾の Prefab を使わない（以前はここで止まって、投げていなかった）
        if (projectilePrefab == null && (weaponData == null || weaponData.fuseSeconds <= 0f)) return;
        // ★ 2026-11-11 投石紐：溜まるまで待つ
        if (weaponData != null && weaponData.idleChargeMax > 1f && Time.time - lastShotTime < chargeWait) return;

        attackTimer = 0f;
        // ★ 浮かべている武器で、型に合わせて構えてから撃つ（弓は引き絞る、投げる武器は振りかぶる…）。
        //   弾は放った瞬間の武器の位置から出る。動きが無い時はその場で撃つ
        // ★ 2026-12-27 門番：自機の潮見の槍と同じく、N 本に 1 本が大槍（絵と動きだけ大きい。威力は bigShotPower）
        thrown++; greatNow = weaponData != null && weaponData.bigShotEvery > 0 && CodeFigureView.ReadyGreat(folk, thrown % weaponData.bigShotEvery == 0);
        EnemyVisualController ev = GetComponentInParent<EnemyVisualController>();
        if (ev != null && ev.PlayHeldRangedMotion(weaponData, () => AimPos,
                                                  from => FireAtPlayer(from)))
            return;
        FireAtPlayer(BodyMuzzle);
    }

    // ★ 2026-12-25 その場で撃つ時の弾の出る所：コードで描く敵は、描いた矢・杖の先。ほかは体の真ん中
    Vector3 BodyMuzzle => CodeFigureView.MuzzleOf(GetComponentInParent<EnemyController>(), transform.position);

    // ★ 2026-10-30 総掛かりの号令（王）：射程・間隔に関係なく、いまプレイヤーへ撃つ
    // ★ 2026-11-16 3章 §11：号令の 1 撃のダメージ（弾は撃たない。スキルなので武器では防げない）。守りの武器は 0
    public float AllOutDamage()
    {
        if (projectilePrefab == null || weaponType == WeaponType.Defense) return 0f;
        attackTimer = 0f;
        EnemyController ec = GetComponentInParent<EnemyController>();
        return attackPower * SkillStatus.Power(this) + (ec != null ? ec.BasePower : 0f) * attackReferenceRate;
    }
    public bool AllOutFire()
    {
        if (player == null || projectilePrefab == null || weaponType == WeaponType.Defense) return false;
        attackTimer = 0f;
        aimTarget = player;
        FireAtPlayer(BodyMuzzle);
        return true;
    }

    // ★ 2026-10-26：弾の名簿から探す（以前は毎フレーム OverlapCircleAll で配列を作り、1つずつ GetComponent していた）
    readonly List<WeaponProjectile> incomingBuffer = new List<WeaponProjectile>();
    List<WeaponProjectile> FindIncomingPlayerBullets()
    {
        List<WeaponProjectile> result = incomingBuffer;
        result.Clear();
        // ★ 2026-11-11 以前はプレイヤーの周りの弾を全部「来る弾」にしていたので、プレイヤーの武器が回っているだけで
        //   ずっと弾ばかり撃ち、プレイヤーを撃つ番が来なかった（見張り番の投石器）。自分へ向かって来る弾だけにする
        Vector3 center = transform.position;
        float radius = Mathf.Max(attackRange > 0 ? attackRange : 5f, 3f);
        EnemyController look = GetComponentInParent<EnemyController>(); if (look != null && !look.IsLookout) look = null;
        foreach (WeaponProjectile proj in WeaponProjectile.Active)
        {
            if (proj == null || proj.isEnemyProjectile) continue;
            if (proj.source != null && proj.source.ignoreGuard) continue;   // ★ 2026-11-02 6章 隠し短剣
            if (Vector2.Distance(center, proj.transform.position) > radius) continue;
            if (look != null ? !DamageDistributionHelper.IsApproaching(center, proj, 14f) && !look.FolkCovers(proj) : !DamageDistributionHelper.IsApproaching(center, proj, 75f)) continue;
            // ★ 2026-10-28：打ち消せない属性の弾は狙わない
            if (WeaponAttributeSystem.GetResult(proj.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            result.Add(proj);
        }
        return result;
    }

    void AttackBullets(List<WeaponProjectile> bullets)
    {
        if (projectilePrefab == null) return;

        // ★ 2026-10-30 実機：プレイヤーが2つの弾を撃つと、同時に2発撃っていた。1回に撃つのは1発だけ。
        //   狙うのは、いちばんプレイヤーに近い（いちばん危ない）弾
        WeaponProjectile pick = null;
        float best = float.MaxValue;
        Vector3 guard = transform.position;   // ★ 2026-11-11 自分にいちばん近い（いちばん早く届く）弾
        foreach (WeaponProjectile b in bullets)
        {
            if (b == null) continue;
            float d = Vector2.Distance(guard, b.transform.position);
            if (d < best) { best = d; pick = b; }
        }
        if (pick == null) return;
        bullets = new List<WeaponProjectile> { pick };

        // ★ 2026-10-25：プレイヤーの武器と同じ計算（武器の威力＋持ち主の攻撃力×参照率）
        EnemyController ec = GetComponentInParent<EnemyController>();
        float fullDamage = (attackPower + (ec != null ? ec.BasePower : 0f) * attackReferenceRate) * SkillStatus.Power(this);

        float perBulletDamage =
            DamageDistributionHelper.CalculatePerTargetDamage(
                fullDamage, bullets.Count, maxDamagePercent);

        foreach (WeaponProjectile incomingProj in bullets)
            FireInterceptProjectile(incomingProj, perBulletDamage);

        GameLog.Verbose($"🛡️ 敵が防御弾を{bullets.Count}発発射！");
    }

    void FireInterceptProjectile(
        WeaponProjectile incomingProj, float damage)
    {
        if (incomingProj == null) return;
        // ★ 2026-11-02 結界の魔導書（学院の守衛）：自分と弾の間に光の板を張る
        if (weaponData != null && weaponData.barrierPanels > 0)
        {
            if (!BarrierPanel.CanPlace(this, weaponData.barrierPanels)) return;
            Vector3 at = Vector3.Lerp(transform.position, incomingProj.transform.position, 0.4f);
            BarrierPanel.Place(this, at, (Vector2)(incomingProj.transform.position - at), weaponData.barrierHits, weaponData.barrierSeconds,
                weaponData.barrierSprite, element, true);
            return;
        }

        EnemyController look = GetComponentInParent<EnemyController>(); if (look != null && !look.IsLookout) look = null;
        Vector3 hand = look != null ? BodyMuzzle : transform.position;
        GameObject proj = Instantiate(
            projectilePrefab,
            hand,
            Quaternion.identity);
        ApplyBulletLook(proj);
        CodeShot drawn = CodeShot.Attach(proj, weaponData, GetComponentInParent<EnemyController>()) ? proj.GetComponent<CodeShot>() : null;   // ★ 2026-12-26 敵と同じドットで描く矢・手斧・石
        if (drawn == null) ApplyBulletRim(proj);

        WeaponProjectile wp =
            proj.GetComponent<WeaponProjectile>();

        if (wp != null)
        {
            wp.element = element;
            wp.weaponType = weaponType;
            wp.isEnemyProjectile = true;
            wp.blockMultiplier = weaponData != null && weaponData.blockMultiplier > 0f ? weaponData.blockMultiplier : 5f;   // 2026-10-26
            wp.bloom = weaponData != null && weaponData.HasBloom ? weaponData : null;   // ★ 2026-10-29 咲く種（樹の巫女の咲き種の魔導書）

            Vector3 meet = incomingProj.transform.position;
            if (look != null) for (int i = 0; i < 3; i++) meet = incomingProj.transform.position + (Vector3)(incomingProj.MoveDirection.normalized * incomingProj.Speed * (Vector2.Distance(hand, meet) / Mathf.Max(1f, projectileSpeed)));   // 弾の行く先へ投げる
            Vector2 dir = (meet - hand).normalized;

            wp.Launch(dir, damage, 0f, projectileSpeed);
            if (look != null) StartCoroutine(DropAfter(wp, Vector2.Distance(hand, meet) / Mathf.Max(1f, projectileSpeed) + 0.12f));   // 落とすための石なので、自機までは飛ばない
            if (weaponData != null && weaponData.projectileSpinSpeed != 0f)
                wp.SetSpin(weaponData.projectileSpinSpeed, dir);
            if (weaponData != null && weaponData.rangedMotion == RangedMotion.Throw) ThrownLook.Attach(proj, true, CodeFigureView.ThrownSizeOf(GetComponentInParent<EnemyController>()));   // ★ 2026-12-08 投げた武器を見やすく
        }
    }

    System.Collections.IEnumerator DropAfter(WeaponProjectile stone, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (stone != null) ProjectileFall.Drop(stone, stone.transform.position + Vector3.up);
    }

    // ★ 続けて放つ（WeaponData.burstCount）。2発目からは同じ構えの位置から
    void FireAtPlayer(Vector3 from)
    {
        EnemyController folk = GetComponentInParent<EnemyController>(); if (folk != null && folk.IsFolkGunner) folk.FolkShot();
        FireOne(from);
        int burst = weaponData != null ? weaponData.burstCount : 1;
        if (burst > 1) StartCoroutine(FireRest(from - transform.position, burst - 1, weaponData.burstInterval));
    }

    System.Collections.IEnumerator FireRest(Vector3 offset, int count, float interval)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSeconds(interval);
            if (player == null || SkillStatus.PlayerHidden) yield break;
            EnemyController tamer = GetComponentInParent<EnemyController>();   // ★ 2026-12-27 獣使い：2 枚目は、払い返した手の所から
            FireOne(CodeFigureView.IsTamer(tamer) ? CodeFigureView.MuzzleOf(tamer, transform.position + offset) : transform.position + offset);
        }
    }

    // ★ 2026-11-12 弾の絵を WeaponData.projectileSprite に差し替える（プレイヤーの RangedWeapon と同じ。大きさも絵の設定に合わせる）。
    //   以前は弾の Prefab の絵のままだったので、同じ武器でもプレイヤーと敵で弾の絵が違った
    void ApplyBulletLook(GameObject proj)
    {
        StarTrail.AttachIf(proj, weaponData);   // ★ 2026-12-15 星穿ちの長弓：星屑の尾
        if (proj == null || weaponData == null || weaponData.projectileSprite == null) return;
        SpriteRenderer psr = proj.GetComponentInChildren<SpriteRenderer>();
        if (psr != null) psr.sprite = weaponData.projectileSprite;
        foreach (Animator an in proj.GetComponentsInChildren<Animator>()) an.enabled = false;
        proj.transform.localScale = new Vector3(weaponData.projectileSpriteScale, weaponData.projectileSpriteScale, 1f);
        // ★ 2026-11-13 当たり判定も絵に合わせる。潮見の槍（敵）の判定がひな形の 2.2×2.2 のままで、盾が防いでいても横から体に触れていた
        WeaponProjectile.FitColliderToSprite(proj, weaponData.projectileSprite);
    }

    // ★ 2026-12-20 敵の弾は赤橙の縁と暗い外の縁（EnemyBulletRim。docs/BOSS_READABILITY_PLAN.md 案 D）
    void ApplyBulletRim(GameObject proj) => EnemyBulletRim.Attach(proj);

    // 撃つ先（動物が消えていればプレイヤー）
    Transform aimTarget;
    Vector3 AimPos => aimTarget != null ? aimTarget.position : player != null ? player.position : transform.position;

    void FireOne(Vector3 from)
    {
        if (player == null) return;
        // ★ 2026-10-30 発破師：落ちてから爆発する筒を、プレイヤーの所へ投げる（弾の Prefab は使わない）
        if (weaponData != null && weaponData.fuseSeconds > 0f)
        {
            BattleEvents.RaiseEnemyFired(GetComponentInParent<EnemyController>());
        SkillStatus.UsedAttack(this);   // ★ 2026-11-16 3章 §1：「次の 1 回の攻撃だけ」の強化を使った
            EnemyController owner = GetComponentInParent<EnemyController>();
            float dmg = attackPower * SkillStatus.Power(this) + (owner != null ? owner.BasePower : 0f) * attackReferenceRate;
            Sprite tube = weaponData.fuseSprite != null ? weaponData.fuseSprite : weaponData.weaponSprite;
            FuseBomb bomb = FuseBomb.Throw(from, AimPos, weaponData.projectileSpeed, weaponData.fuseSeconds, weaponData.fuseRadius, dmg, 0f, false,
                element, tube, new Vector3(weaponData.weaponScale.x, weaponData.weaponScale.y, 1f), false);
            if (bomb != null) bomb.triggerRadius = weaponData.mineTriggerRadius;   // ★ 2026-11-02 霜の機雷：プレイヤーの武器が触れると爆発
            return;
        }
        if (projectilePrefab == null) return;
        BattleEvents.RaiseEnemyFired(GetComponentInParent<EnemyController>());
        SkillStatus.UsedAttack(this);   // ★ 2026-11-16 3章 §1：「次の 1 回の攻撃だけ」の強化を使った
        // ★ 2026-11-02 5章：血の武器は撃つたびにHPを払う
        if (weaponData != null && weaponData.bloodCost > 0f)
        {
            EnemyController o = GetComponentInParent<EnemyController>();
            if (o != null) o.PayHP(o.maxHP * weaponData.bloodCost);
        }

        GameObject proj = Instantiate(
            projectilePrefab,
            from,
            Quaternion.identity);
        ApplyBulletLook(proj);
        if (greatNow) proj.transform.localScale *= weaponData.bigShotScale;
        CodeShot drawn = CodeShot.Attach(proj, weaponData, GetComponentInParent<EnemyController>(), greatNow) ? proj.GetComponent<CodeShot>() : null;   // ★ 2026-12-26 敵と同じドットで描く矢・手斧・石
        if (drawn == null) ApplyBulletRim(proj);

        WeaponProjectile wp =
            proj.GetComponent<WeaponProjectile>();

        if (wp != null)
        {
            wp.element = element;
            wp.weaponType = weaponType;
            wp.isEnemyProjectile = true;
            wp.blockMultiplier = weaponData != null && weaponData.blockMultiplier > 0f ? weaponData.blockMultiplier : 5f;   // 2026-10-26
            wp.bloom = weaponData != null && weaponData.HasBloom ? weaponData : null;   // ★ 2026-10-29 咲く種（樹の巫女の咲き種の魔導書）
            wp.source = weaponData;   // ★ 2026-11-02 4章：鉤縄・衝角・歯車の、当たった時の仕組み
            wp.ownerEnemy = GetComponentInParent<EnemyController>();   // ★ 2026-11-02 5章：聖者の錫杖の回復
            wp.maxTargetCount = maxBulletIntercept > 0
                ? maxBulletIntercept : 0;
            wp.maxDamagePercent = maxDamagePercent;

            Vector2 dir = (
                AimPos - from
            ).normalized;

            EnemyController enemyCtrl =
                GetComponentInParent<EnemyController>();
            float basePower = enemyCtrl != null
                ? enemyCtrl.BasePower : 0f;

            // ★ スキルの強化（BasePower には既に入っているので、武器の攻撃力にだけ掛ける）
            float damage = (attackPower * SkillStatus.Power(this) +
                (basePower * attackReferenceRate)) * damageScale;
            if (greatNow) damage *= weaponData.bigShotPower;
            // ★ 2026-11-11 投石紐：待った時間で威力が上がる（プレイヤーと同じ。8秒で idleChargeMax 倍）
            if (weaponData != null && weaponData.idleChargeMax > 1f)
            {
                float idle = IdleCharge01;
                folkGun = enemyCtrl != null && enemyCtrl.IsFolkGunner;
                damage *= Mathf.Lerp(1f, ChargeMax, idle); chargeLost = 0f;
                if (drawn != null) drawn.Weight(idle);
                else if (idle > 0.5f) SkillFx.Burst(from, 0.2f, 1f + idle, new Color(1f, 0.9f, 0.6f, 0.7f), 0.25f);
                lastShotTime = Time.time;
                chargeWait = folkGun ? Random.Range(4.2f, 5.2f) : Random.Range(2f, 5f);   // 2026-11-12 満タン5秒に合わせて
            }
            // ★ 2026-11-10 狩猟弓：遠いほど威力が上がる（プレイヤーと同じ。射程いっぱいで distancePowerMax 倍）
            if (weaponData != null && weaponData.distancePowerMax > 1f && attackRange > 0.01f)
            {
                float t = Mathf.Clamp01(Vector2.Distance(from, AimPos) / attackRange);
                damage *= Mathf.Lerp(1f, weaponData.distancePowerMax, t);
            }
            wp.Launch(dir, damage, 0f, drawn != null && drawn.Slows ? projectileSpeed * CodeShot.Pace : projectileSpeed);   // ★ 2026-12-26 目で追える速さに
            // ★ 2026-12-15 曲射：山なりに越えて、狙った所に落ちる（落ちる所に予告の輪。守りの決まりは ArcFlight）
            if (weaponData != null && weaponData.arcShot)
            {
                ArcFlight.Begin(wp, AimPos, weaponData.arcRadius, 1, weaponData.projectileSpinSpeed);
                return;
            }
            if (weaponData != null && weaponData.projectileSpinSpeed != 0f)
                wp.SetSpin(weaponData.projectileSpinSpeed, dir);
            if (weaponData != null && weaponData.rangedMotion == RangedMotion.Throw) ThrownLook.Attach(proj, true, CodeFigureView.ThrownSizeOf(GetComponentInParent<EnemyController>()));   // ★ 2026-12-08 投げた武器を見やすく
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 属性に応じた色の軌跡パーティクルを敵自身に付ける
    //
    // 【仕組みの説明】
    // 敵が画面に出てきたとき、敵の周りに色のついた粒が出ます。
    // 武器の軌跡パーティクルと同じスタイルで、
    // 敵がどの属性かが分かりやすく見えます。
    //
    // 属性と色の対応：
    //   Physical（物理） → 緑色
    //   Magic（魔法）    → 青紫色
    //   Blood（血）      → 赤色
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void AttachEnemyElementParticle()
    {
        // ─── ① 属性に応じた色を決める ───────────────
        Color particleColor;
        switch (element)
        {
            case WeaponElement.Magic:
                // 魔法 → 青紫色
                particleColor = new Color(0.5f, 0.3f, 1f, 1f);
                break;
            case WeaponElement.Blood:
                // 血 → 赤色
                particleColor = new Color(1f, 0.2f, 0.2f, 1f);
                break;
            default:
                // Physical（物理）→ 緑色
                particleColor = new Color(0.2f, 1f, 0.3f, 1f);
                break;
        }

        // ─── ② パーティクルは「敵自身」に付ける ──────
        // このスクリプトは敵の子オブジェクトに付いているので
        // transform.parent = 敵本体を指す
        Transform enemyTransform = transform.parent;
        if (enemyTransform == null)
            enemyTransform = transform;

        GameObject particleObj =
            new GameObject("EnemyElementParticle");
        particleObj.transform.SetParent(enemyTransform);
        particleObj.transform.localPosition = Vector3.zero;

        // ─── ③ パーティクルの部品を追加する ──────────
        ParticleSystem ps =
            particleObj.AddComponent<ParticleSystem>();

        // ─── ④ 粒の基本動作を設定する ─────────────────
        var main = ps.main;
        main.loop = true;

        // 弾の軌跡と同じ設定にする
        main.startLifetime = 0.25f;
        main.startSpeed    = 1.5f;
        main.startSize     = 0.05f;
        main.startColor    = particleColor;

        // ワールド座標で動かす
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;
        main.emitterVelocityMode =
            ParticleSystemEmitterVelocityMode.Transform;

        // ─── ⑤ 粒の出る量 ────────────────────────────
        var emission = ps.emission;
        // 1秒あたり40粒（弾の軌跡と同じ量）
        emission.rateOverTime = 25f;

        // ─── ⑥ 粒が出る形 ───────────────────────────
        // 敵の周りをぐるっと囲むように「Circle（円形）」にする
        // 武器と違い、敵は止まっているので
        // 「Sphere（球形）」でも良いが、
        // 見た目を統一するためCircleを使う
        var shape = ps.shape;
        shape.enabled         = true;
        shape.shapeType       = ParticleSystemShapeType.Sphere;
        shape.radius          = 0.2f;  // 敵の大きさに合わせた範囲
        shape.radiusThickness = 1f;    // 表面全体から出る

        // ─── ⑦ 粒が時間とともに小さくなる ────────────
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f); // 最初は100%の大きさ
        curve.AddKey(1f, 0f); // 最後は0%（見えなくなる）
        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, curve);

        // ─── ⑧ 粒の色が時間とともに透明になる ──────
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();

        Color fadeColor;
        switch (element)
        {
            case WeaponElement.Magic:
                fadeColor = new Color(0.6f, 0.5f, 1f, 0f);
                break;
            case WeaponElement.Blood:
                fadeColor = new Color(1f, 0.6f, 0.2f, 0f);
                break;
            default:
                fadeColor = new Color(0.6f, 1f, 0.4f, 0f);
                break;
        }

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(particleColor, 0f),
                new GradientColorKey(fadeColor,     1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.9f, 0f),
                new GradientAlphaKey(0f,   1f)
            }
        );
        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // ─── ⑨ 表示レイヤーの設定 ───────────────────
        var pRenderer = ps.GetComponent<ParticleSystemRenderer>();
        pRenderer.material = new Material(
            Shader.Find("Hidden/Internal-Colored"));
        pRenderer.material.color   = particleColor;
        RenderLayers.Set(pRenderer, "Effect");
        pRenderer.sortingOrder     = 100;

        // ─── ⑩ 再生開始 ────────────────────────────
        ps.Play();

        string colorName =
            element == WeaponElement.Magic ? "青紫（魔法）" :
            element == WeaponElement.Blood ? "赤（血）"     :
                                             "緑（物理）";
        GameLog.Verbose($"👾 敵に{colorName}の軌跡パーティクルを付けた！");
    }
}