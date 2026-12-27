using UnityEngine;
using System.Collections.Generic;

// 敵が装備する近接武器スクリプト（WeaponData方式）
// EnemyWeapon（遠距離）の近接版
// weaponType=Defenseの場合はプレイヤーの弾を防ぐ動きになる
public class EnemyMeleeWeapon : MonoBehaviour
{
    [Header("=== 武器データ ===")]
    [Tooltip("この敵が持つ武器のデータ\n" +
             "プレイヤー用と同じWeaponDataを使い回せる")]
    public WeaponData weaponData;

    [Tooltip("武器のレベル（1〜5）")]
    public int weaponLevel = 1;

    [Header("=== 射程設定 ===")]
    [Tooltip("この距離以内にプレイヤーが来たら攻撃する")]
    public float attackRange = 1.2f;

    [Header("=== 表示位置 ===")]
    [Tooltip("敵本体からの武器のオフセット位置")]
    public Vector2 weaponOffset = new Vector2(0.5f, 0f);

    // ★ 2026-12-08 この敵だけの重さ（同じ武器を持つほかの敵は変えない）。村長：振る間を長く・一撃を重く
    [Tooltip("攻撃の間隔の倍率（1＝武器のまま）")]
    public float cooldownScale = 1f;
    [Tooltip("一撃の威力の倍率（1＝武器のまま）")]
    public float damageScale = 1f;

    // 内部変数（WeaponDataから読み込んだ値）
    private float attackPower;
    private float attackReferenceRate;
    private float attackCooldown;
    private GameObject slashEffectPrefab;

    [Header("=== ヒットエフェクト設定 ===")]
    [Tooltip("攻撃が当たった位置に出るエフェクト\n" +
             "HitSlashEffect Prefabをドラッグしてください")]
    public GameObject hitSlashEffectPrefab;
    private float slashRadius;
    // ★ 2026-11-10 1回の攻撃で振る回数（プレイヤーと同じ WeaponData.slashCount。草刈り鎌は3回）。一撃の威力は回数で割る（合計は変えない）
    private int slashCount = 1;
    private WeaponType weaponType;
    private WeaponElement element;

    // ★ 多段攻撃の制限値
    private int maxBulletIntercept = 0;
    private float maxDamagePercent = 100f;

    private float attackTimer = 0f;
    public void DelayAttack(float seconds) => attackTimer -= seconds;   // ★ 2026-11-08 魔法剣：次の攻撃を遅らせる
    public void HurryAttack(float share) => attackTimer = Mathf.Max(attackTimer, attackCooldown * share);   // 次の攻撃を早める
    public bool Ready => attackTimer >= attackCooldown;
    EnemyController folk;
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

        // ★ 属性に応じた色のパーティクルを敵自身に付ける
        AttachEnemyElementParticle();

        attackTimer = Random.Range(0f, attackCooldown);
    }

    void SetupWeaponVisual()
    {

    }

    void ApplyWeaponStats()
    {
        if (weaponData == null)
        {
            attackPower = 10f;
            attackReferenceRate = 0.5f;
            attackCooldown = 2f;
            slashRadius = 1f;
            weaponType = WeaponType.Attack;
            element = WeaponElement.Physical;
            return;
        }

        WeaponLevelData lvData =
            weaponData.GetLevelData(weaponLevel);

        // ★ 親オブジェクトの EnemyController から basePower を取得
        EnemyController enemyCtrl =
            GetComponentInParent<EnemyController>();
        float basePower = enemyCtrl != null
            ? enemyCtrl.BasePower : 0f;

        if (lvData != null)
        {
            // ★ attackPowerはWeaponDataの基礎ダメージのみ
            // basePowerはFireAtPlayer()で参照率と計算する
            attackPower = lvData.attackPower;
            attackReferenceRate = lvData.attackReferenceRate;
            maxBulletIntercept = lvData.maxBulletIntercept;
            maxDamagePercent = lvData.maxDamagePercent;
        }
        else
        {
            attackPower = 10f;
            attackReferenceRate = 0.5f;
        }

        attackCooldown =
            (weaponData.firingDuration +
            weaponData.postFireDuration +
            weaponData.chargingDuration) * Mathf.Max(0.1f, cooldownScale);

        slashEffectPrefab = weaponData.slashEffectPrefab;
        slashRadius = weaponData.slashRadius > 0
            ? weaponData.slashRadius : 1f;
        weaponType = weaponData.weaponType;
        element = weaponData.element;

        if (weaponData.attackRange > 0)
            attackRange = weaponData.attackRange;
        slashCount = Mathf.Max(1, weaponData.slashCount);
    }

    void Update()
    {
        if (player == null) return;
        // ★ プレイヤーが姿を隠している（羽隠れ）・持ち主が味方になっている（獣語り）間は攻撃しない
        if (SkillStatus.PlayerHidden || SkillStatus.IsCharmed(this)) return;
        if (SkillStatus.AttacksHeld(this)) return;   // ★ 2026-11-16 3章 §10 王の玉座：座っている間は攻撃しない

        attackTimer += Time.deltaTime;

        // ★ 2026-12-27 村長：矢を弾くのは、剣を振る体の動きで（構える → 刃が届く所で弾き落とす）。攻撃の待ちとは別に数える
        guardTimer += Time.deltaTime;
        CodeFigureView bodyGuard = weaponType == WeaponType.Defense ? BodyGuard() : null;
        if (bodyGuard != null) { if (GuardTick(bodyGuard)) return; }
        // ★ 防御タイプは常に弾を探す（クールタイム関係なし）
        else if (weaponType == WeaponType.Defense)
        {
            List<WeaponProjectile> bullets =
                FindIncomingPlayerBullets();

            if (bullets.Count > 0 &&
                attackTimer >= attackCooldown)
            {
                attackTimer = 0f;
                AttackBullets(bullets);
                GetComponentInParent<EnemyController>()?.FolkBlocked();   // ★ 2026-12-26 盾持ち：盾が下がる
                return;
            }
            // 弾がなければプレイヤーを通常攻撃
        }

        // クールタイムチェック
        if (attackTimer < attackCooldown) return;
        if (!Chapter7Field.EnemyMayAttack(GetComponentInParent<EnemyController>())) return;   // ★ 7章 対等の卓

        // ★ 2026-10-26：近くに分身（化かし）・呼び出した動物がいれば、プレイヤーより先にそちらを攻撃する
        if (folk == null) folk = GetComponentInParent<EnemyController>();
        if (folk != null && folk.IsFolk) { if (!folk.FolkMayStrike()) return; folk.FolkStruck(); }   // ★ 2026-12-26 1 章の村人（EnemyFolkMoves）
        Transform standIn = EnemyTargets.For(transform.position, null);
        if (standIn != null)
        {
            if (Vector2.Distance(transform.position, standIn.position) <= attackRange)
            {
                attackTimer = 0f;
                AttackStandIn(standIn);
            }
            return;
        }

        // 弾が無い、または攻撃タイプの場合：プレイヤーを直接攻撃
        float dist = Vector2.Distance(
            transform.position, player.position);

        if (dist <= attackRange)
        {
            attackTimer = 0f;
            strikeScale = 1f;   // ふつうの一撃（StrikeNow の倍率を残さない）
            AttackPlayer();
        }
    }

    // ★ 2026-10-30 総掛かりの号令（王）：距離に関係なく、武器がプレイヤーへ飛んでいって斬る
    public Vector3 WeaponPosition => transform.position;
    // ★ 2026-11-16 3章 §11：号令の 1 撃のダメージ（スキルなので武器では防げない。当てるのは AllOutChargeSkill）。次の攻撃までの待ちは最初から
    public float AllOutDamage()
    {
        attackTimer = 0f;
        strikeScale = 1f;
        return StrikeDamage();
    }
    public bool AllOutStrike()
    {
        if (player == null) return false;
        attackTimer = 0f;
        return StrikePlayer();
    }

    // ★ 2026-11-09 ボス固有の動き（BossMovement）：いま振る（距離は呼び出し側が詰めてある）。
    //   scale は一撃の倍率（居合など）。型の動きで振れれば一撃の瞬間に、振れなければその場で当てる
    [System.NonSerialized] public float strikeScale = 1f;
    public bool StrikeNow(float scale = 1f)
    {
        if (player == null) return false;
        attackTimer = 0f;
        strikeScale = Mathf.Max(0.1f, scale);
        AttackPlayer();
        return true;
    }

    // ★ 2026-12-23 鍛冶の名工の打ち直し（BossMovementSmith）：この弾を消せる属性か
    public bool CanCancel(WeaponProjectile p) => p != null && WeaponAttributeSystem.GetResult(p.element, element, weaponType) == CollisionResult.Cancel;

    const float BulletWatchRange = 2.2f;

    // ★ 防ぐ力：プレイヤーの武器と同じ計算（武器の威力＋持ち主の攻撃力×参照率）。以前は持ち主の攻撃力が入っておらず、弾を消しきれなかった
    float GuardPower()
    {
        EnemyController ec = GetComponentInParent<EnemyController>();
        float basePower = ec != null ? ec.BasePower : 0f;
        return (attackPower + basePower * attackReferenceRate) * SkillStatus.Power(this);
    }

    // ★ 2026-10-26：弾の名簿から探す（以前は毎フレーム OverlapCircleAll で配列を作り、1つずつ GetComponent していた）
    readonly List<WeaponProjectile> incomingBuffer = new List<WeaponProjectile>();
    List<WeaponProjectile> FindIncomingPlayerBullets(float watch = BulletWatchRange)
    {
        List<WeaponProjectile> result = incomingBuffer;
        result.Clear();
        Vector3 center = transform.position;
        float radius = Mathf.Max(attackRange, watch);
        foreach (WeaponProjectile proj in WeaponProjectile.Active)
        {
            if (proj == null || proj.isEnemyProjectile) continue;
            if (Vector2.Distance(center, proj.transform.position) > radius) continue;
            if (!DamageDistributionHelper.IsApproaching(transform.position, proj, 75f)) continue;
            // ★ 2026-10-30 実機：消せない属性の弾（物理の盾に魔法の弾など）にも振りに行き、消そうとしているように見えた。狙わない
            if (WeaponAttributeSystem.GetResult(proj.element, element, weaponType) != CollisionResult.Cancel) continue;
            result.Add(proj);
        }
        return result;
    }

    // ─── 体の動きで弾く（村長）───
    Collider2D body;
    float guardTimer = 99f, guardWind = -1f; Vector3 guardFrom;
    const float GuardSee = 3.4f, GuardLast = 0.45f;
    float GuardWait => attackCooldown / Mathf.Max(0.1f, cooldownScale);   // 弾く間は武器のデータのまま（この敵だけの「攻撃の重さ」は掛けない）
    CodeFigureView BodyGuard() { if (folk == null) folk = GetComponentInParent<EnemyController>(); CodeFigureView v = folk != null ? CodeFigureView.For(folk) : null; return v != null && v.GuardsByBody ? v : null; }
    bool GuardTick(CodeFigureView v)
    {
        if (guardWind < 0f && (guardTimer < GuardWait || !v.MayGuard || (folk.bossMove != null && folk.bossMove.Acting))) return false;
        List<WeaponProjectile> bullets = FindIncomingPlayerBullets(GuardSee);
        float near = 99f, fast = 0f; foreach (WeaponProjectile b in bullets) { float d = Vector2.Distance(transform.position, b.transform.position); if (d < near) { near = d; fast = b.Speed; guardFrom = b.transform.position; } }
        if (guardWind < 0f)
        {
            if (bullets.Count == 0) return false;
            guardWind = 0f; v.GuardWind(guardFrom); folk.PauseMovement(0.75f);
        }
        guardWind += Time.deltaTime;
        if (bullets.Count == 0) { if (guardWind > GuardLast) { guardWind = -1f; guardTimer = GuardWait * 0.6f; v.GuardDrop(); } return true; }
        if (body == null) body = folk.GetComponentInChildren<Collider2D>();
        float reach = (body != null ? Mathf.Max(body.bounds.extents.x, body.bounds.extents.y) : 0.5f) + 0.25f + fast * 0.05f;   // 体に当たる少し手前で払う
        if (near > reach && guardWind < GuardLast) return true;
        guardWind = -1f; guardTimer = 0f; attackTimer = Mathf.Min(attackTimer, attackCooldown - 0.6f);
        bullets.RemoveAll(b => Vector2.Distance(transform.position, b.transform.position) > near + 0.6f);   // 刃の届く所だけ
        InterceptBullets(bullets); v.Guarded(guardFrom); Sound.Play(Sound.MeleeSwing, 0.45f, null, 0.05f, 0.05f);
        return true;
    }

    // ★ 浮かべている武器を、型ごとの動き（振り抜き・突き・叩きつけ・押し出し）で振る。
    //   一撃の瞬間に strike を呼ぶ。動かせない時（武器を浮かべていない・Legacy）は false
    bool PlayMotion(System.Func<Vector3> target, System.Func<bool> strike, bool defend = false)
    {
        EnemyVisualController visual = GetComponentInParent<EnemyVisualController>();
        return visual != null && visual.PlayHeldWeaponMotion(weaponData, target, strike, defend);
    }

    // 複数の弾を斬る（多段制限・ダメージ分配あり）
    void AttackBullets(List<WeaponProjectile> bullets)
    {
        // ★ 弾は速いので、防ぐのはその場で行い（以前と同じ強さ）、
        //   見た目として、盾などを一番近い弾のいた方へ型ごとの動きで振る
        Vector3 aim = bullets.Count > 0 && bullets[0] != null ? bullets[0].transform.position : transform.position;
        InterceptBullets(bullets);
        PlayMotion(() => aim, () => true, defend: true);
    }

    void InterceptBullets(List<WeaponProjectile> bullets)
    {
        bullets.RemoveAll(b => b == null);

        // ★ 防ぐ時は、弾ごとに弾く演出（MeleeImpactEffect）を出すので、大きな斬撃の絵は出さない

        // ★ 迎撃数を制限
        bullets = DamageDistributionHelper.LimitTargets(
            bullets, maxBulletIntercept);

        float fullDamage = GuardPower();

        // ★ ダメージを分配
        float perBulletDamage =
            DamageDistributionHelper.CalculatePerTargetDamage(
                fullDamage, bullets.Count, maxDamagePercent);

        foreach (WeaponProjectile proj in bullets)
        {
            HandleBulletIntercept(proj, perBulletDamage);
        }
    }

    // 1個の弾を迎撃する処理（分配後のダメージを使う）
    void HandleBulletIntercept(
        WeaponProjectile proj, float myDamage)
    {
        CollisionResult result =
            WeaponAttributeSystem.GetResult(
                proj.element, element, weaponType);

        if (result != CollisionResult.Cancel)
        {
            // ★ 2026-10-28：盾（防御の武器）が、属性のちがう弾を防げなかった。すり抜けたと分かるように見せる
            if (weaponType == WeaponType.Defense && proj.element != element) GuardFailed(proj);
            return;
        }

        float myEffectiveHP = myDamage * BlockMultiplier;   // 2026-10-26 武器ごとの倍率
        float projHP = proj.projectileHP;

        // ★ 防いだ時：弾を弾くような光と火花（プレイヤーの近接武器と同じ演出）
        MeleeImpactEffect.PlayParry(proj.transform.position, proj.transform.position - transform.position);
        BattleEvents.RaiseEnemyBlocked(proj.transform.position);

        if (myEffectiveHP >= projHP)
        {
            ProjectileFall.Drop(proj, transform.position);   // ★ 2026-10-26 はじかれて回って落ちる
        }
        else
        {
            proj.projectileHP -= myDamage;
            GameLog.Verbose("🛡️ 敵の近接防御で弾HP減少：" +
                proj.projectileHP);
        }
    }

    // 防げなかった時：すり抜けた所に小さな光（2026-10-29：頭の上の「防げない」の文字はやめた）
    float guardFailShown = -10f;
    void GuardFailed(WeaponProjectile proj)
    {
        if (Time.time - guardFailShown < 1.5f) return;
        guardFailShown = Time.time;
        SkillParticles.Burst(proj.transform.position, new Color(0.75f, 0.5f, 1f, 0.9f), 10, 2.5f, 0.35f, 0.1f);
        BattleEvents.RaiseEnemyGuardFailed(proj.transform.position);
    }

    // ★ プレイヤーの近接の一撃を、この盾（防御の近接武器）で受け止める（2026-10-23。MeleeParry）
    public bool TryParryMelee(Vector3 attackerPos, ref float damage)
    {
        CodeFigureView v = weaponType == WeaponType.Defense ? BodyGuard() : null;
        if (weaponType != WeaponType.Defense || (v != null ? guardTimer < GuardWait || !v.MayGuard || (folk.bossMove != null && folk.bossMove.Acting) : attackTimer < attackCooldown)) return false;
        if (v != null) { guardTimer = 0f; v.Guarded(attackerPos); folk.PauseMovement(0.4f); } else attackTimer = 0f;
        float power = GuardPower();
        damage = MeleeParry.Reduce(damage, power, BlockMultiplier);
        Vector3 at = Vector3.Lerp(transform.position, attackerPos, 0.35f);
        MeleeImpactEffect.PlayParry(at, attackerPos - at);
        BattleEvents.RaiseEnemyBlocked(at);
        if (v == null) PlayMotion(() => attackerPos, () => true, defend: true);
        GetComponentInParent<EnemyController>()?.FolkBlocked();
        return true;
    }

    const float FissureStrikeBonus = 0.6f;   // 地割れのある武器の一撃は +60%
    const float FissureOffset = 1.5f;        // 地割れの中心は、プレイヤーから叩いた敵の方へ 1.5

    // ★ 2026-10-31 プレイヤーの発破筒を、この盾（防御の近接武器・打ち消せる属性）で弾く（FuseBomb）
    public bool TryParryBomb(Vector3 bombPos, WeaponElement bombElement)
    {
        if (weaponType != WeaponType.Defense || attackTimer < attackCooldown) return false;
        if (WeaponAttributeSystem.GetResult(bombElement, element, WeaponType.Defense) != CollisionResult.Cancel) return false;
        attackTimer = 0f;
        PlayMotion(() => bombPos, () => true, defend: true);
        GetComponentInParent<EnemyController>()?.FolkBlocked();
        return true;
    }

    // ★ 2026-10-26：近接の一撃 ＝（武器の威力 ＋ 敵の攻撃力 × 0.5）× 参照率。
    //   以前は敵の攻撃力（ステージの倍率込み）が入らず、村長などの近接のボスが弱すぎた
    const float OwnerPowerShare = 0.5f;
    float BlockMultiplier => weaponData != null && weaponData.blockMultiplier > 0f ? weaponData.blockMultiplier : 5f;
    float lastStrikeDamage;
    float StrikeDamage()
    {
        EnemyController ec = GetComponentInParent<EnemyController>();
        float bp = ec != null ? ec.BasePower : 0f;   // スキルの強化込み
        lastStrikeDamage = (attackPower * SkillStatus.Power(this) + bp * OwnerPowerShare) * attackReferenceRate * strikeScale * damageScale;
        // ★ 2026-11-02 8章：体で撃つ・返す拳
        if (weaponData != null && ec != null)
        {
            if (weaponData.hpPowerRate > 0f) lastStrikeDamage += ec.maxHP * weaponData.hpPowerRate * 0.5f;
            if (weaponData.counterRate > 0f) lastStrikeDamage += Chapter8Field.ConsumeStored(ec) * weaponData.counterRate;
        }
        SkillStatus.UsedAttack(this);   // ★ 2026-11-16 3章 §1：「次の 1 回の攻撃だけ」の強化を使った
        return lastStrikeDamage;
    }

    // 分身・呼び出した動物を攻撃（プレイヤーと同じ動き。一撃の瞬間に当てる）
    void AttackStandIn(Transform target)
    {
        float damage = StrikeDamage();
        Vector3 last = target.position;
        bool Strike()
        {
            if (!EnemyTargets.Alive(target)) return false;
            Vector3 from = this != null ? transform.position : last;
            MeleeImpactEffect.PlaySlash(target.position + new Vector3(0f, 0.15f, 0f), target.position - from, element, false);
            EnemyTargets.HitStandIn(target, damage);
            return true;
        }
        if (PlayMotion(() => target != null ? (last = target.position) : last, Strike)) return;
        Strike();
    }

    // プレイヤーを直接攻撃
    void AttackPlayer()
    {
        // ★ 浮かべている武器で、型ごとの動きで攻撃する（一撃の瞬間にダメージ）
        // ★ 目標の位置は、この敵が倒れた後も安全に読めるよう、ここで取った物だけを使う
        //   （斬撃の波は敵が倒れた後も飛び続けるので、消えた敵の transform に触れない）
        Transform target = player;
        Vector3 fallback = transform.position;
        // ★ 2026-11-10 プレイヤーと同じく slashCount 回振る（一撃は 1/回数。2回目からは少し間を置いて続ける）
        if (slashCount > 1)
        {
            strikeScale /= slashCount;
            StartCoroutine(ExtraSlashes(slashCount - 1, () => target != null ? target.position : fallback));
        }
        if (PlayMotion(() => target != null ? target.position : fallback, StrikePlayer))
            return;

        float damage = StrikeDamage(); // ★ スキルの強化・敵の攻撃力も入る
        damage = MeleeParry.DefendPlayer(transform.position, damage);   // ★ プレイヤーの盾が受け止める
        if (damage <= 0f) return;

        PlayerController pc =
            player.GetComponent<PlayerController>();
        if (pc != null)
        {
            // ★ 2026-11-04 敵の近接の武器の防御貫通（Lv1 の値）
            WeaponLevelData wl = weaponData != null ? weaponData.GetLevelData(1) : null;
            HitContext.Saved hc = HitContext.Push(HitContext.Kind.Melee, GetComponentInParent<EnemyController>());   // ★ 2026-11-16 3章 §0
            pc.TakeDamage(damage, null, wl != null ? wl.defenseBreakRate : 0f);
            HitContext.Pop(hc);
        }

        HitEffectManager.PlayNormalHit(player.position);
    }
    // ★ 2026-11-10 2回目以降の振り。前の振りが終わるのを少し待ち、待ちきれなければその場で当てる
    System.Collections.IEnumerator ExtraSlashes(int count, System.Func<Vector3> target)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSeconds(0.14f);
            if (player == null) yield break;
            float waited = 0f;
            while (waited < 0.5f && !PlayMotion(target, StrikePlayer))
            {
                waited += 0.05f;
                yield return new WaitForSeconds(0.05f);
            }
            if (waited >= 0.5f) StrikePlayer();
        }
    }

    // 型ごとの動きの一撃：プレイヤーにダメージと、斬った時の火花
    //   斬撃の波が届く前にこの敵が倒れていても呼ばれる（波は飛び続ける）。消えた自分の transform には触れない
    Vector3 lastPosition;
    bool StrikePlayer()
    {
        if (player == null) return false;
        if (this != null) lastPosition = transform.position;
        float damage = this != null ? StrikeDamage() : lastStrikeDamage; // ★ スキルの強化・敵の攻撃力も入る
        // ★ 2026-10-31 地割れはプレイヤーに当たらなくなったので、その分を叩いた一撃に移す（地割れの合計の半分）
        if (weaponData != null && weaponData.fissureSeconds > 0f) damage *= 1f + FissureStrikeBonus;
        float raw = damage;
        damage = MeleeParry.DefendPlayer(lastPosition, damage);   // ★ プレイヤーの盾が受け止める（2026-10-23）
        // ★ 2026-11-02 4章：杭打ち機は、守りの武器ごと貫く（受け止められても6割は通る）
        if (weaponData != null && weaponData.pierceBehind > 0f) damage = Mathf.Max(damage, raw * 0.6f);
        if (damage <= 0f) return true;
        PlayerController pc = player.GetComponent<PlayerController>();
        HitContext.Saved hc = HitContext.Push(HitContext.Kind.Melee, this != null ? GetComponentInParent<EnemyController>() : null);   // ★ 2026-11-16 3章 §0
        if (pc != null) pc.TakeDamage(damage);
        HitContext.Pop(hc);
        if (weaponData != null) Chapter4Hits.EnemyAlchemyOnPlayer(this, weaponData, pc, damage);   // ★ 2026-11-02 王子の双剣の薬
        if (weaponData != null && this != null) Chapter5Hits.OnHitPlayer(weaponData, pc, damage, GetComponentInParent<EnemyController>());   // ★ 5章
        if (weaponData != null) Chapter6Hits.OnHitPlayer(weaponData, pc);   // ★ 6章
        if (weaponData != null && this != null) Chapter7Hits.OnHitPlayer(weaponData, pc, damage, GetComponentInParent<EnemyController>());   // ★ 7章
        if (this != null) Chapter8Field.OnHitPlayer(pc, damage, GetComponentInParent<EnemyController>());   // ★ 8章
        // ★ 2026-10-30 3章：戦鎚の気絶（プレイヤーは武器が遅くなる。短め）・大地砕きの地割れ
        if (weaponData != null && pc != null)
        {
            if (weaponData.stunOnHit > 0f) SkillEffects.Stun(pc, weaponData.stunOnHit * 0.5f);
            // ★ 2026-11-10 鍬：土ごとかき寄せる。プレイヤーの武器が少し止まる（遠距離の鉤縄と同じ扱い。短め）
            if (weaponData.pullDistance > 0f) SkillEffects.Stun(pc, 0.6f);
            if (weaponData.fissureSeconds > 0f)
            {
                // ★ 2026-10-31 プレイヤーの足元ではなく、手前（叩いた敵の側）の武器が回る辺りにできる
                Vector2 toward = lastPosition - player.position;
                if (toward.sqrMagnitude < 0.0001f) toward = Vector2.up;
                Vector3 at = player.position + (Vector3)(toward.normalized * FissureOffset);
                Fissure.Spawn(at, weaponData.fissureRadius, weaponData.fissureSeconds, 0f, true, weaponData.fissureSprite);
            }
        }

        Vector2 dir = player.position - lastPosition;
        MeleeImpactEffect.PlaySlash(player.position + new Vector3(0f, 0.15f, 0f), dir, element, false);
        return true;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 属性に応じた色のパーティクルを敵自身に付ける
    //
    // EnemyWeapon.cs の AttachEnemyElementParticle と
    // まったく同じ仕組みです。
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
                particleColor = new Color(0.5f, 0.3f, 1f,  1f);
                break;
            case WeaponElement.Blood:
                // 血 → 赤色
                particleColor = new Color(1f,   0.2f, 0.2f, 1f);
                break;
            default:
                // Physical（物理）→ 緑色
                particleColor = new Color(0.2f, 1f,   0.3f, 1f);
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
        main.loop          = true;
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
        emission.rateOverTime = 40f;

        // ─── ⑥ 粒が出る形（敵の周り全体から出る） ────
        var shape = ps.shape;
        shape.enabled         = true;
        shape.shapeType       = ParticleSystemShapeType.Sphere;
        shape.radius          = 0.2f;
        shape.radiusThickness = 1f;

        // ─── ⑦ 粒が時間とともに小さくなる ────────────
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, curve);

        // ─── ⑧ 粒の色が時間とともに透明になる ──────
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

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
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
        GameLog.Verbose($"⚔️ 敵近接武器に{colorName}のパーティクルを付けた！");
    }

}