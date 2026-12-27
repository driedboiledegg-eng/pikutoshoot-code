using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class WeaponProjectile : MonoBehaviour
{
    // ★ 2026-10-26：いま飛んでいる弾の名簿（防御武器が毎フレーム FindObjectsOfType で探していたので）
    public static readonly List<WeaponProjectile> Active = new List<WeaponProjectile>();
    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable()
    {
        Active.Remove(this);
        if (hiddenLauncher != null) hiddenLauncher.enabled = true;   // ★ 2026-11-08 手元に戻る
    }

    // ★ 2026-11-08 守護結晶：当たった弾を削り、残った防ぐ力を片に分けて周りの弾へ飛ばす
    void SplitGuard(WeaponProjectile first)
    {
        float pool = projectileHP * blockMultiplier;
        if (first != null && WeaponAttributeSystem.GetResult(first.element, element, WeaponType.Defense) == CollisionResult.Cancel)
        {
            HitEffectManager.PlayClashEffect(first.transform.position);
            BattleEvents.RaisePlayerBlocked(first.transform.position);
            if (pool < first.projectileHP) { first.projectileHP -= pool; pool = 0f; }
            else { pool -= first.projectileHP; ProjectileFall.Drop(first, transform.position); }
        }
        int n = source.splitGuardCount;
        if (pool > 0f && n > 0)
        {
            // 散る先：近くの敵の弾（無ければ放射状）
            List<WeaponProjectile> near = new List<WeaponProjectile>();
            foreach (WeaponProjectile p in WeaponProjectile.Active)
                if (p != null && p != this && p != first && p.isEnemyProjectile && Vector2.Distance(p.transform.position, transform.position) < 3f) near.Add(p);
            near.Sort((a, b) => Vector2.Distance(a.transform.position, transform.position).CompareTo(Vector2.Distance(b.transform.position, transform.position)));
            float each = pool / n / Mathf.Max(0.01f, blockMultiplier);
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = i < near.Count ? ((Vector2)(near[i].transform.position - transform.position)).normalized
                    : (Vector2)(Quaternion.Euler(0f, 0f, 360f / n * i) * Vector2.up);
                GameObject g = Instantiate(gameObject, transform.position, Quaternion.identity);
                g.transform.localScale = transform.localScale * 0.6f;
                WeaponProjectile s = g.GetComponent<WeaponProjectile>();
                s.source = null;   // 片はもう砕けない
                s.element = element; s.weaponType = weaponType; s.isEnemyProjectile = false; s.blockMultiplier = blockMultiplier;
                s.uniqueEffects = uniqueEffects;
                SpriteRenderer ssr = g.GetComponentInChildren<SpriteRenderer>();
                if (ssr != null && source.splitSprite != null) ssr.sprite = source.splitSprite;
                s.Launch(dir, each, defenseBreakRate, speed * 1.3f, false);
            }
        }
        Destroy(gameObject);
    }

    // ★ 2026-11-09 天翔の風槍：刻印に関係なく、貫いた敵から次の敵へ威力を落とさず跳ぶ（跳ねる仕組みを使う。回数は渡る敵の数−1）
    public void SetWindJumps(int enemies)
    {
        if (enemies <= 1) return;
        isBouncing = true;
        remainingBounces = Mathf.Max(remainingBounces, enemies - 1);
    }

    // ★ 2026-11-09 星屑の礫：当たった所で小さな破片に割れて周りに散る（割れた元の敵には当たらない）
    void SpawnFragments(EnemyController hitEnemy)
    {
        int n = source.fragmentCount;
        float each = damage * source.fragmentRate;
        float baseAng = Random.Range(0f, 360f);
        for (int i = 0; i < n; i++)
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, baseAng + 360f / n * i) * Vector2.up;
            GameObject g = Instantiate(gameObject, transform.position + (Vector3)dir * 0.15f, Quaternion.identity);
            g.transform.localScale = transform.localScale * 0.6f;
            WeaponProjectile s = g.GetComponent<WeaponProjectile>();
            s.source = null; s.fragmentChild = true; s.ignoreEnemy = hitEnemy;
            s.element = element; s.weaponType = weaponType; s.isEnemyProjectile = false; s.blockMultiplier = blockMultiplier;
            s.uniqueEffects = new List<UniqueEffect>();
            SpriteRenderer ssr = g.GetComponentInChildren<SpriteRenderer>();
            if (ssr != null && source.splitSprite != null) ssr.sprite = source.splitSprite;
            s.Launch(dir, each, defenseBreakRate, speed * 1.1f, false);
            Destroy(g, 0.45f);
        }
        SkillParticles.Burst(transform.position, new Color(1f, 0.95f, 0.7f, 1f), 6, 2.5f, 0.3f, 0.06f);
    }

    // ★ 2026-11-08 迎撃砲：破裂。防ぐ力（弾HP×倍率）を近い弾から順に使う
    void BurstGuard()
    {
        float pool = projectileHP * blockMultiplier;
        float r = source.burstGuardRadius;
        PlacedFrames.Play(transform.position, source.placedSprites, 0.4f, r, Color.white);
        CameraShake.Shake(0.05f, 0.1f);
        List<WeaponProjectile> near = new List<WeaponProjectile>();
        foreach (WeaponProjectile p in WeaponProjectile.Active)
        {
            if (p == null || p == this || !p.isEnemyProjectile) continue;
            if (Vector2.Distance(p.transform.position, transform.position) > r) continue;
            if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
            near.Add(p);
        }
        near.Sort((a, b) => Vector2.Distance(a.transform.position, transform.position).CompareTo(Vector2.Distance(b.transform.position, transform.position)));
        foreach (WeaponProjectile p in near)
        {
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            if (pool < p.projectileHP) { p.projectileHP -= pool; pool = 0f; break; }
            pool -= p.projectileHP;
            ProjectileFall.Drop(p, transform.position);
            if (pool <= 0f) break;
        }
        Destroy(gameObject);
    }

    // ★ 2026-11-08 鉱石の杖：敵に当たらずに消える時、結晶の柱を残す
    void ExpireUnhit()
    {
        if (source != null && source.burstGuardRadius > 0f && !isEnemyProjectile && weaponType == WeaponType.Defense) { BurstGuard(); return; }
        if (source != null && source.missPlaceSeconds > 0f && !isEnemyProjectile && hitEnemies.Count == 0)
            CrystalPillar.Place(transform.position, source, damage, element, transform.lossyScale);
        Destroy(gameObject);
    }

    [Header("=== 弾の属性設定 ===")]
    public WeaponElement element = WeaponElement.Physical;
    public WeaponType weaponType = WeaponType.Attack;

    // 弾のHP（攻撃力=HP）
    [HideInInspector] public float projectileHP;

    // ダメージ設定
    private float damage;
    private float defenseBreakRate;
    private float speed;
    private Vector2 moveDirection;
    private bool isCritical = false;

    // 外部から弾の移動方向を読めるようにする
    public Vector2 MoveDirection => moveDirection;
    public float Speed => speed;   // ★ 盾が先回りするため
    
    [Tooltip("最大飛距離")]
    public float maxDistance = 15f;
    private float traveledDistance = 0f;

    // 自分を撃ったのが敵かプレイヤーか
    [HideInInspector] public bool isEnemyProjectile = false;

    // ★ 2026-11-13 当たり判定を絵に合わせる（プレイヤーの弾・敵の弾で共通）。
    //   ひな形の判定（矢の 0.3×1、槍の 2.2×2.2 など）のままだと、細長い槍が横に広く当たり、盾が防いでいても体に触れていた
    public static void FitColliderToSprite(GameObject proj, Sprite look)
    {
        if (proj == null || look == null) return;
        SpriteRenderer psr = proj.GetComponentInChildren<SpriteRenderer>();
        Vector2 b = look.bounds.size;
        if (psr != null && psr.transform != proj.transform) b = Vector2.Scale(b, psr.transform.localScale);
        BoxCollider2D box = proj.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.size = b * 0.9f;
            box.offset = Vector2.zero;
            return;
        }
        CircleCollider2D circle = proj.GetComponent<CircleCollider2D>();
        if (circle != null)
        {
            circle.radius = Mathf.Min(b.x, b.y) * 0.45f;
            circle.offset = Vector2.zero;
        }
    }

    // 固有効果リスト
    // ★ 当たった手応えの強さ（0.15〜1。連射の速い武器ほど小さい。RangedWeapon が入れる）
    [HideInInspector] public float hitFeel = 1f;
    [System.NonSerialized] public EnemyController passTo;   // ★ 2026-12-27 大技を構えている敵へ撃った溜め撃ち：その敵に届くまで、手前の敵を抜ける（ChargeHit）
    [HideInInspector] public bool releaseShot;   // ★ 2026-10-28：溜め撃ち（満タンで放った一撃）の弾
    [HideInInspector] public bool forgeHot, forgeLast;   // ★ 2026-11-16 鍛え直し：熱い溜め撃ちの弾（当たった所で飛び火・仕上げの一打）
    [HideInInspector] public bool allOutComet, allOutLast;   // ★ 2026-11-16 総掛かりの号令：金の彗星（当たりの手応えは AllOutChargeSkill.OnCometHit）
    [HideInInspector] public int extraPierce;                // ★ 同上 Lv3 突き抜け：貫かない弾が、もう何体貫くか

    [Tooltip("弾の絵が向いている方向（度）。90＝上向き（矢など、今までの弾）、0＝右向き（葉の球など）。進む向きに絵の先を合わせる")]
    public float spriteForwardAngle = 90f;
    // ★ 防御の弾が防ぐ時の倍率（撃った武器の WeaponData.blockMultiplier。2026-10-26）
    [HideInInspector] public float blockMultiplier = 3f;

    [HideInInspector] public List<UniqueEffect> uniqueEffects =
        new List<UniqueEffect>();

    // フェーズ1
    private bool isPenetrating = false;
    [HideInInspector] public bool forcePenetrate;   // ★ 2026-11-08 刻印に関係なく貫く（潮見の槍の大槍）
    public bool IsDamaged => projectileHP < damage - 0.01f;   // ★ 2026-11-08 守りに削られて弾HPが減っている（翠玉の指輪が先に狙う）
    [HideInInspector] public bool forceBoomerang;            // ★ 2026-11-08 刻印に関係なく手元へ戻る（両刃投げ斧・鉄砕きの大槌）
    [HideInInspector] public int shotIndex;                  // ★ 2026-11-08 何発目か（錬金投射器の赤青）
    [HideInInspector] public float returnPowerMul = 1f;      // ★ 戻る時の威力の倍率
    float strongBaseSpeed;                                   // ★ 2026-11-09 大鷲の羽矢：撃った時の速さ（加速の上限の元）
    [HideInInspector] public bool ignoreBullets;             // ★ 2026-11-09 弾同士の当たりを無視（流星の魔導書・血星の護符の撃ち返し）
    [HideInInspector] public EnemyController ignoreEnemy;    // ★ 2026-11-09 星屑の破片：割れた元の敵には当たらない
    bool fragmentChild, trailInit;                           // ★ 2026-11-09 星屑の礫・彗星の杖
    // ★ 2026-11-12 刻印の作り直し：狙い直し・追い消し（1回）、追い撃ちの子弾、守りの連鎖（1回）、粘り（1回）、静止（遅くなる）
    bool retargeted, chainedGuard, tenacityUsed;
    float slowUntil, slowMul = 1f;
    float SpeedMul => Time.time < slowUntil ? slowMul : 1f;
    public void Slow(float mul, float seconds) { slowMul = Mathf.Min(mul, Time.time < slowUntil ? slowMul : 1f); slowUntil = Time.time + seconds; }
    WeaponBase launcherWeapon; bool launcherLooked;
    WeaponBase LauncherWeapon { get { if (!launcherLooked) { launcherLooked = true; launcherWeapon = launcherTransform != null ? launcherTransform.GetComponent<WeaponBase>() : null; } return launcherWeapon; } }
    Vector3 lastTrailPos;
    [HideInInspector] public SpriteRenderer hiddenLauncher;  // ★ 飛んでいる間隠している武器本体（消える時に戻す）
    private List<GameObject> hitEnemies = new List<GameObject>();

    // フェーズ2：追尾
    private bool isHoming = false;
    private Transform homingTarget;
    private float homingStrength = 3f;

    // フェーズ2：跳弾
    private bool isBouncing = false;
    private int remainingBounces = 0;

    // ★追加：ブーメラン
    private bool isBoomerang = false;
    private bool isReturning = false; // 戻り始めたか
    private Transform boomerangOwner; // 発射した人（戻る先）
    private float boomerangDistance = 0f; // ★追加：戻るまでの距離
    private float boomerangCurveStrength = 3f; // ★追加：弧の曲がり具合

    // ★追加：戻ってくる先の武器（弓など）
    // 未設定の場合は、今まで通りプレイヤーを目指す
    public Transform launcherTransform;

    // ★追加：この距離より近づいたら、
    //         カーブをやめて一直線に向かう（通り過ぎ防止）
    private float boomerangCatchRadius = 1.2f;

    // ★追加：発射されてから、何秒たったかを数える場所
    private float totalFlightTime = 0f;

    // ★追加：ブーメランが最初に狙う敵
    private Transform boomerangTarget;

    // ★追加：曲がる向き（右回りか左回りか）
    //         発射された瞬間に1回だけ決める
    private int boomerangTurnSign = 1;

    [Tooltip("弧の曲がりの強さ\n" +
             "数字が大きいほど、大きく弧を描きます")]
    public float boomerangCurveMagnitude = 1.5f;

    [Tooltip("この距離より近づいたら、\n" +
             "だんだんまっすぐ相手に向かうようにします\n" +
             "（これがないと、近くで通り過ぎてしまいます）")]
    public float boomerangCurveFadeDistance = 2.5f;
    // ★追加：ダメージ分配システム
    [Tooltip("この弾が攻撃できる敵の最大数\n" +
             "0以下にすると無制限（今まで通り）")]
    public int maxTargetCount = 0;

    [Tooltip("この弾が発揮できる合計ダメージの割合（%）\n" +
             "例：300 = 基礎ダメージの300%分を、\n" +
             "上の「最大数」で割って1体ずつに配る")]
    public float maxDamagePercent = 100f;

    // ★ 火の呪符：軌跡に炎エリアを生成するか
    [HideInInspector] public bool hasFlameTrail = false;
    // ★ 炎エリアのダメージ（弾のダメージを元に設定される）
    [HideInInspector] public float flameTrailDamage = 0f;
    // ★ 何秒ごとに炎エリアを置くか
    private float flameTrailTimer = 0f;
    private const float flameTrailInterval = 0.15f; // 0.15秒ごとに1つ置く

    // ★ 2026-10-29 咲く種（咲き種の魔導書）：敵か敵の弾に当たった所で止まり、薔薇が咲く（RoseBloom）
    [HideInInspector] public WeaponData bloom;
    // ★ 2026-11-02 4章：撃った武器のデータ（鉤縄・衝角・歯車・雷などの仕組みに使う。Chapter4Hits）
    [HideInInspector] public WeaponData source;
    [HideInInspector] public EnemyController ownerEnemy;   // ★ 2026-11-02 5章：撃った敵（錫杖の回復など）

    // ★ 2026-11-02 4章：魔導の避雷針が、飛ぶ向きを少しずつ曲げる
    public void Steer(Vector2 toward, float rate)
    {
        if (toward.sqrMagnitude < 0.0001f) return;
        moveDirection = Vector2.Lerp(moveDirection, toward.normalized, Mathf.Clamp01(rate * Time.deltaTime)).normalized;
        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        if (spinSpeed == 0f) transform.rotation = Quaternion.Euler(0, 0, angle - spriteForwardAngle);
    }
    bool bloomed;

    public bool TryBloom()
    {
        if (bloom == null || bloomed) return false;
        bloomed = true;
        RoseBloom.Spawn(transform.position, bloom, damage, element, isEnemyProjectile);
        Destroy(gameObject);
        return true;
    }

    private int currentHitCount = 0; // 今まで何体に当てたか
    private float perHitDamage;      // 1体あたりの実際のダメージ

    // ★ 飛びながら回る速さ（度/秒）。0なら進む方向を向く。発射する武器が WeaponData.projectileSpinSpeed から入れる
    [HideInInspector] public float spinSpeed;
    float spinAngle;

    // 回る弾は、進む方向ではなく回転で向きを決める（当たり判定も一緒に回る）
    void LateUpdate()
    {
        if (spinSpeed == 0f) return;
        spinAngle += spinSpeed * Time.deltaTime;
        transform.rotation = Quaternion.Euler(0f, 0f, spinAngle);
    }

    // 投げた向きに合わせて回す向きを決める（右へ投げたら時計回り、左へ投げたら反時計回り）
    // ★ 2026-12-15 曲射（ArcFlight）：落ちた所の範囲にいる相手に、ふつうの当たりと同じ処理で当てる
    public void HitCollider(Collider2D c) { if (c != null) OnTriggerEnter2D(c); }
    public void ResetHits() { hitEnemies.Clear(); currentHitCount = 0; }   // ★ 葉の渦：同じ敵にまた当てる

    public Vector2 Heading => moveDirection;
    public void SetSpin(float speed, Vector2 direction)
    {
        spinSpeed = direction.x >= 0f ? -Mathf.Abs(speed) : Mathf.Abs(speed);
        spinAngle = transform.eulerAngles.z;
    }

    // 発射する
    public void Launch(Vector2 direction,
                       float dmg,
                       float breakRate,
                       float spd,
                       bool critical = false)
    {
        GameLog.Verbose($"Launch呼ばれた！speed={spd} dir={direction}"); // ← 追加
        moveDirection = direction.normalized;
        moveDirection = direction.normalized;
        damage = dmg;
        projectileHP = dmg;
        defenseBreakRate = breakRate;
        speed = spd;
        isCritical = critical;

        // 貫通チェック
        isPenetrating = HasEffect(UniqueEffectType.Penetrate) || forcePenetrate;

        // 追尾チェック
        isHoming = HasEffect(UniqueEffectType.Homing);
        if (isHoming)
        {
            homingTarget = FindNearestEnemyTransform();

            foreach (UniqueEffect e in uniqueEffects)
            {
                if (e.effectType == UniqueEffectType.Homing)
                    homingStrength = e.effectValue;
            }
        }

        // 跳弾チェック
        foreach (UniqueEffect e in uniqueEffects)
        {
            if (e.effectType == UniqueEffectType.Bounce)
            {
                isBouncing = true;
                remainingBounces = (int)e.effectValue;
            }
        }

        // ★追加：ブーメランチェック
        isBoomerang = HasEffect(UniqueEffectType.Boomerang) || forceBoomerang;
        if (isBoomerang)
        {
            // ★変更：まず「発射した武器」を戻り先にする
            //         武器の情報がない場合だけ、
            //         今まで通りプレイヤーを戻り先にする
            if (launcherTransform != null)
            {
                boomerangOwner = launcherTransform;
            }
            else
            {
                GameObject playerObj =
                    GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                    boomerangOwner = playerObj.transform;
            }
            
            // ★追加：最初に狙う敵を1体だけ決めておく
            //         （行きは、この敵に向かって弧を描く）
            boomerangTarget = FindNearestEnemyTransform();

            // ★追加：曲がる向きを、発射した瞬間に1回だけ決める
            //         行き・帰りで同じ向きに曲がることで
            //         1つの輪っかのような、自然な軌道になる
            boomerangTurnSign = Random.value < 0.5f ? 1 : -1;

            // ★追加：Effect Valueに入れた数字を
            //         「戻るまでの距離」として使う
            foreach (UniqueEffect e in uniqueEffects)
            {
                if (e.effectType == UniqueEffectType.Boomerang)
                    boomerangDistance = e.effectValue;
            }

            // もし0（未入力）だったら、今まで通りの距離を使う
            if (boomerangDistance <= 0f)
                boomerangDistance = maxDistance;
        }

        // ★追加：1体あたりの実際のダメージを計算する
        // 例：合計300%を、最大3体で分けるなら
        //     1体あたり100%（＝基礎ダメージそのまま）
        // 例：合計300%を、最大6体で分けるなら
        //     1体あたり50%（＝基礎ダメージの半分）
        if (maxTargetCount > 0)
        {
            float percent =
                maxDamagePercent > 0f ? maxDamagePercent : 100f;

            float perHitMultiplier = Mathf.Min(
                (percent / 100f) / maxTargetCount, 1f);

            perHitDamage = damage * perHitMultiplier;
        }
        else
        {
            // 上限を設定していない場合は今まで通り
            perHitDamage = damage;
        }

        float angle = Mathf.Atan2(direction.y, direction.x)
                      * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle - spriteForwardAngle);

        // ★ 属性に応じた色の軌跡パーティクルを付ける
        AttachElementTrailParticle();
    }

    void Update()
    {
        // 発射されてからの時間を、毎フレーム数える
        totalFlightTime += Time.deltaTime;
        // ★ 火の呪符：軌跡に炎エリアを定期的に生成する
        if (hasFlameTrail && !isEnemyProjectile)
        {
            flameTrailTimer += Time.deltaTime;
            if (flameTrailTimer >= flameTrailInterval)
            {
                flameTrailTimer = 0f;
                SpawnFlameArea();
            }
        }

        // ★ 2026-11-09 大鷲の羽矢：刻印が無くてもしっかり曲がって追い、追いながら速くなる（最大2倍）
        bool strongHoming = source != null && !isEnemyProjectile && source.strongHoming > 0f && !isReturning;
        if (strongHoming && (homingTarget == null || !homingTarget.gameObject.activeInHierarchy)) homingTarget = FindNearestEnemyTransform();
        if (strongHoming && homingTarget != null)
        {
            if (strongBaseSpeed <= 0f) strongBaseSpeed = speed;
            speed = Mathf.Min(strongBaseSpeed * 2f, speed * (1f + source.homingAccel * Time.deltaTime));
            Vector2 targetDir = ((Vector2)homingTarget.position - (Vector2)transform.position).normalized;
            moveDirection = ((Vector2)Vector3.RotateTowards(moveDirection, targetDir, source.strongHoming * Mathf.Deg2Rad * Time.deltaTime, 0f)).normalized;
            float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle - spriteForwardAngle);
            if (Random.value < 0.3f) SkillParticles.Burst(transform.position, new Color(0.85f, 0.95f, 1f, 0.6f), 1, 0.5f, 0.2f, 0.04f);
        }
        // 通常のホーミング効果（ブーメラン以外の武器用）
        else if (isHoming && homingTarget != null)
        {
            Vector2 targetDir = (
                homingTarget.position - transform.position
            ).normalized;

            moveDirection = Vector2.Lerp(
                moveDirection,
                targetDir,
                homingStrength * Time.deltaTime
            ).normalized;

            float angle = Mathf.Atan2(
                moveDirection.y, moveDirection.x)
                * Mathf.Rad2Deg;
            transform.rotation =
                Quaternion.Euler(0, 0, angle - spriteForwardAngle);
        }

        // ★変更：ブーメランの動き（弧を描きながら進む）
        if (isBoomerang)
        {
            if (!isReturning && boomerangTarget != null)
            {
                // 行き：狙った敵に向かって弧を描く
                moveDirection = ComputeCurveSeekDirection(
                    boomerangTarget.position);

                float angleOut = Mathf.Atan2(
                    moveDirection.y, moveDirection.x)
                    * Mathf.Rad2Deg;
                transform.rotation =
                    Quaternion.Euler(0, 0, angleOut - 90f);

                // ★追加：狙っていた敵にかなり近づいたら
                //         それ以上は追いかけず、
                //         すぐに「戻るモード」へ切り替える
                //         （これで的の上で暴れなくなる）
                float distToTarget = Vector2.Distance(
                    transform.position,
                    boomerangTarget.position);

                if (distToTarget < 0.5f)
                {
                    isReturning = true;
                    traveledDistance = 0f;
                    hitEnemies.Clear();
                    GameLog.Verbose("🎯 目標に到達したので折り返し！");
                }
            }
            else if (isReturning && boomerangOwner != null)
            {
                // 帰り：発射した武器（今の位置）に向かって弧を描く
                moveDirection = ComputeCurveSeekDirection(
                    boomerangOwner.position);

                float angleBack = Mathf.Atan2(
                    moveDirection.y, moveDirection.x)
                    * Mathf.Rad2Deg;
                transform.rotation =
                    Quaternion.Euler(0, 0, angleBack - 90f);

                // 武器にかなり近づいたら消える
                float distToOwner = Vector2.Distance(
                    transform.position, boomerangOwner.position);
                if (distToOwner < 0.4f)
                {
                    Destroy(gameObject);
                    return;
                }
            }
        }

        // ★ 2026-11-09 返し鉤の投索：近くの敵の弾を鉤へ引き寄せる（引っ掛けて戻る）
        if (source != null && source.hookPullRadius > 0f && !isEnemyProjectile && weaponType == WeaponType.Defense)
        {
            for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
            {
                WeaponProjectile p = WeaponProjectile.Active[i];
                if (p == null || !p.isEnemyProjectile) continue;
                if (Vector2.Distance(p.transform.position, transform.position) > source.hookPullRadius) continue;
                if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
                p.Steer(transform.position - p.transform.position, 6f);
            }
        }

        float step = speed * SpeedMul * Time.deltaTime;   // ★ 2026-11-12 静止で遅くなる
        step *= Chapter4Field.BulletSpeedScale(isEnemyProjectile);   // ★ 2026-11-02 吹雪の帳
        transform.position += (Vector3)moveDirection * step;
        // ★ 2026-11-09 彗星の杖：通り道に尾を残す
        if (source != null && !isEnemyProjectile && source.trailSeconds > 0f)
        {
            if (!trailInit) { trailInit = true; lastTrailPos = transform.position; }
            else if (Vector2.Distance(lastTrailPos, transform.position) >= 0.3f)
            {
                lastTrailPos = transform.position;
                CometTrail.Drop(transform.position, source, damage * source.trailRate, element, transform.lossyScale);
            }
        }
        if (Chapter9Field.WindOn) transform.position += (Vector3)(Chapter9Field.Wind * Time.deltaTime);   // ★ 9章 嵐：横に流される
        traveledDistance += step;

        // ブーメランは専用の距離（boomerangDistance）で判定する
        float turnDistance =
            isBoomerang ? boomerangDistance : maxDistance;

        if (traveledDistance >= turnDistance)
        {
            if (isBoomerang && !isReturning)
            {
                isReturning = true;
                traveledDistance = 0f;
                hitEnemies.Clear();
                GameLog.Verbose("🪃 ブーメラン折り返し！");
            }
            else if (!isBoomerang)
            {
                if (TryRetarget()) return;   // ★ 2026-11-12 狙い直し・追い消し
                ExpireUnhit();   // ★ 2026-11-08 外れた弾（鉱石の杖は柱になる）
                return;
            }
        }

        // 3秒以上飛び続けていたら、保険として自動で消す
        if (isBoomerang && totalFlightTime > 3f)
        {
            GameLog.Verbose("🪃 3秒たったので消えました");
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // 弾同士の衝突
        WeaponProjectile otherProj =
            other.GetComponent<WeaponProjectile>();

        if (otherProj != null)
        {
            if (otherProj.isEnemyProjectile == isEnemyProjectile)
                return;
            if (ignoreBullets || otherProj.ignoreBullets) return;   // ★ 2026-11-09 頭上から落ちる弾・撃ち返した血の弾は守りの弾に触れない

            // ★ 2026-11-08 迎撃砲：敵の弾に触れると破裂し、周りの弾を近い順に防ぐ力が尽きるまで消す
            if (!isEnemyProjectile && weaponType == WeaponType.Defense && source != null && source.burstGuardRadius > 0f)
            {
                BurstGuard();
                return;
            }
            // ★ 2026-11-08 守護結晶：敵の弾に当たると砕けて結晶の片が周りの弾へ散る（残った防ぐ力を片で分ける）
            if (!isEnemyProjectile && weaponType == WeaponType.Defense && source != null && source.splitGuardCount > 0)
            {
                SplitGuard(otherProj);
                return;
            }

            HandleProjectileCollision(otherProj);
            return;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // プレイヤーの弾が「Enemy」または「EnemyUnit」に当たった
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        if (!isEnemyProjectile &&
            (other.CompareTag("Enemy") ||
             other.CompareTag("EnemyUnit")))
        {
            // 貫通中・跳弾時は同じ敵に2回当たらない
            if (hitEnemies.Contains(other.gameObject)) return;
            hitEnemies.Add(other.gameObject);

            // ① 通常の敵
            EnemyController enemy =
                other.GetComponent<EnemyController>();
            // ② 敵のドローン
            DroneController drone =
                other.GetComponent<DroneController>();
            // ③ 敵のペット（狼など）
            PetBase pet =
                other.GetComponent<PetBase>();

            if (enemy != null && passTo != null && enemy != passTo && !passTo.IsDeadNow) return;
            if (enemy != null && enemy == ignoreEnemy) return;   // ★ 2026-11-09 星屑の破片：割れた元の敵には当たらない
            if (enemy != null)
            {
                // ★ 弾の属性も渡す（止めを刺した属性で、武器を奪う確率が上がる）
                enemy.releaseShotHit = releaseShot;
                // ★ 2026-11-08 両刃投げ斧：帰りの方が強い。投げ槌：当てた敵を気絶させる
                if (isReturning && returnPowerMul != 1f) perHitDamage *= returnPowerMul;
                // ★ 2026-11-08 4章：宝石銃（防御力で伸びる）・錬金投射器（赤は燃やし青は遅くし、両方で弾ける）・投擲式ハンマー（衝撃波）
                if (source != null && !isEnemyProjectile)
                {
                    if (source.armorPowerRate > 0f) perHitDamage *= 1f + source.armorPowerRate * Mathf.Max(0f, enemy.defensePower);
                    if (source.sizePowerRate > 0f) perHitDamage *= 1f + source.sizePowerRate * Chapter9Hits.SizeSteps(enemy);   // ★ 2026-11-09 巨獣の角投げ：大きい敵ほど痛い
                    if (source.fragmentCount > 0 && !fragmentChild) SpawnFragments(enemy);   // ★ 2026-11-09 星屑の礫：割れて散る
                    // ★ 2026-11-09 11章 英雄の血槍：一番攻撃力の高い敵に+。12章 血盟の聖典：血の印
                    if (source.targetStrongest && Chapter11Hits.IsStrongest(enemy)) { perHitDamage *= 1f + source.strongestBonus; SkillParticles.Burst(transform.position, new Color(0.9f, 0.2f, 0.2f, 0.9f), 5, 2f, 0.25f, 0.07f); }
                    if (source.bloodMarkSeconds > 0f && !enemy.isObjective) BloodMark.Apply(enemy, source);
                    if (source.alchemyBurstRadius > 0f && source.moveType == WeaponMoveType.Ranged)
                    {
                        bool red = shotIndex % 2 == 1;
                        Chapter4Hits.Alchemy(enemy, red, perHitDamage, source.alchemyBurstRadius, source.alchemyBurstRate, element);
                        if (red) Chapter5Hits.Ignite(enemy, 3f, perHitDamage * 0.15f, false, element);
                        else Chapter5Hits.AddChill(enemy, 0.15f);
                    }
                    if (source.impactShockRadius > 0f) Chapter4Hits.ImpactShock(transform.position, source, perHitDamage, element);
                    if (source.stickySeconds > 0f && !enemy.isObjective) StickyTalisman.Attach(enemy, source, perHitDamage, element, source.stickySeconds);   // ★ 影札
                    if (source.miasmaSeconds > 0f) MiasmaCloud.Place(transform.position, source, element, transform.lossyScale);   // ★ 瘴気の呪玉
                    // ★ 2026-11-09 8章：血脈の数珠（当たった時に払う）・祈石の杖（攻撃ダウン）
                    if (source.bloodCostOnHit && source.bloodCost > 0f && PlayerController.Current != null)
                    {
                        PlayerController.Current.PayHP(PlayerController.Current.MaxHP * source.bloodCost);
                        SkillParticles.Burst(transform.position, new Color(0.9f, 0.1f, 0.15f, 0.9f), 4, 1.5f, 0.25f, 0.07f);
                    }
                    if (source.attackDownRate > 0f && !enemy.isObjective) SkillStatus.Of(enemy).Add(source.attackDownSeconds, power: 1f - source.attackDownRate);
                    if (source.bleedPerHit > 0f && !enemy.isObjective) Chapter7Hits.AddPoison(enemy, Mathf.Max(1f, perHitDamage * source.bleedPerHit), 3, 4f);   // ★ 出血（毒の仕組み）
                }
                if (source != null && source.stunOnHit > 0f && !isEnemyProjectile && !enemy.isObjective && source.moveType == WeaponMoveType.Ranged)
                    SkillEffects.Stun(enemy, source.stunOnHit);
                // ★ 2026-11-12 刻印：初撃・止め・対弾はこの敵にだけ掛ける。貫通の持ち越しのために当てる前のHPを覚える
                float hpBefore = enemy.GetCurrentHP();
                float keepHit = perHitDamage;
                if (!isEnemyProjectile) perHitDamage *= EngraveRuntime.HitMul(uniqueEffects, enemy) * (LauncherWeapon != null ? RangedWeapon.DistanceMul(source, enemy.transform.position) : 1f);
                HitContext.Saved hc = HitContext.Push(HitContext.Kind.Projectile, isEnemyProjectile ? (Component)ownerEnemy : PlayerController.Current, isEnemyProjectile ? null : LauncherWeapon);   // ★ 2026-11-16 3章 §0
                enemy.TakeDamage(
                    perHitDamage, defenseBreakRate, isCritical, element);
                HitContext.Pop(hc);
                if (enemy != null) enemy.releaseShotHit = false;
                if (forgeHot && !isEnemyProjectile && enemy != null) ForgeHeat.Hit(LauncherWeapon, enemy, perHitDamage, transform.position, forgeLast);   // ★ 2026-11-16 鍛え直し
                if (allOutComet && !isEnemyProjectile && enemy != null) { AllOutChargeSkill.OnCometHit(enemy, transform.position, isCritical, allOutLast); allOutLast = false; }   // ★ 2026-11-16 総掛かりの号令
                ApplyEffectsToEnemy(enemy);
                if (!isEnemyProjectile)
                {
                    EngraveRuntime.OnHit(uniqueEffects, source, LauncherWeapon, enemy, perHitDamage, transform.position);
                    // 貫通（刻印）：倒した時だけ、余った攻撃力を持ち越して進む。倒せなければ止まる（forcePenetrate は今まで通り全部貫く）
                    if (isPenetrating && !forcePenetrate && HasEffect(UniqueEffectType.Penetrate))
                    {
                        float left = enemy.IsDeadNow ? perHitDamage - Mathf.Max(0f, hpBefore) : 0f;
                        if (left > 1f) { perHitDamage = left; damage = left; keepHit = left; }
                        else { if (isCritical) HitEffectManager.PlayCriticalHit(transform.position); else HitEffectManager.PlayNormalHit(transform.position); currentHitCount++; Destroy(gameObject); return; }
                    }
                }
                perHitDamage = keepHit;
                HitFeedback(enemy);   // ★ 2026-10-26 当たった手応え
                // ★ 2026-12-08 溜め撃ちの弾は重い手応え（貫いた時は 2 体目から軽く）
                if (releaseShot && !isEnemyProjectile && source != null && enemy != null)
                    ReleaseImpact.Hit(enemy.transform.position, moveDirection, 1f, isCritical, LauncherWeapon != null ? LauncherWeapon.ElementBaseColor : Color.white, hitEnemies.Count);
                if (source != null) Chapter2Hits.OnProjectileHitEnemy(source, enemy);   // ★ 2026-11-08 2章 森枝の杖
                if (!isEnemyProjectile) { BattleEvents.RaiseEnemyHitByPlayer(source, enemy); if (LauncherWeapon != null) HitEffectManager.PlayLevelHit(transform.position, LauncherWeapon.ElementBaseColor, LauncherWeapon.currentLevel); }   // ★ 2026-11-08 結晶の杖が数える
                if (source != null && !isEnemyProjectile && source.crackHits > 0) Chapter9Hits.CrackAny(source, enemy, perHitDamage, element);   // ★ 2026-11-09 岩穿ちの投槍：大きさに関係なくひび
                if (source != null) Chapter5Hits.OnHitEnemy(source, enemy, perHitDamage, PlayerController.Current, transform.position, element);   // ★ 2026-11-02 5章
                if (source != null) Chapter6Hits.OnHitEnemy(source, enemy);   // ★ 6章 金貨袋・鎖
                if (source != null) Chapter7Hits.OnHitEnemy(source, enemy, perHitDamage, PlayerController.Current);   // ★ 7章 毒・縫い止め
                Chapter8Field.OnHitEnemy(enemy, perHitDamage, PlayerController.Current, element);   // ★ 8章 出血・降臨・試練
                if (source != null) Chapter9Hits.OnHitEnemy(source, enemy, perHitDamage, element, false);   // ★ 9章 雷ため（殻割れは近接だけ。投げ物は CrackAny）
                if (source != null && source.soulDrain) Chapter11Field.SoulDrainHit(enemy, perHitDamage, element);   // ★ 11章 宰相の王笏
                // ★ 2026-11-02 4章：鉤縄・衝角・歯車・雷。true なら弾はここで役目を終える（歯車が食い込む・雷が跳ねる）
                if (source != null && Chapter4Hits.OnProjectileHitEnemy(this, enemy, perHitDamage))
                {
                    if (isCritical) HitEffectManager.PlayCriticalHit(transform.position);
                    else HitEffectManager.PlayNormalHit(transform.position);
                    Destroy(gameObject);
                    return;
                }
            }
            else if (drone != null)
            {
                drone.TakeDamage(perHitDamage);
            }
            else if (pet != null)
            {
                pet.TakeDamage(perHitDamage);
            }

            // ★ 今まで何体に当てたかを数える
            currentHitCount++;
            if (TryBloom()) return;   // ★ 2026-10-29 咲く種：当たった所で薔薇が咲く

            // ★ ヒットエフェクト
            if (isCritical)
                HitEffectManager.PlayCriticalHit(transform.position);
            else
                HitEffectManager.PlayNormalHit(transform.position);

            // 跳弾処理（通常の敵のみ）
            if (isBouncing && remainingBounces > 0 && enemy != null)
            {
                EnemyController nextEnemy =
                    FindNearestOtherEnemy(enemy);

                if (nextEnemy != null)
                {
                    remainingBounces--;
                    traveledDistance = 0f;

                    moveDirection = (
                        nextEnemy.transform.position -
                        transform.position
                    ).normalized;

                    float angle = Mathf.Atan2(
                        moveDirection.y, moveDirection.x)
                        * Mathf.Rad2Deg;
                    transform.rotation =
                        Quaternion.Euler(0, 0, angle - spriteForwardAngle);

                    if (isHoming)
                        homingTarget = nextEnemy.transform;
                    if (source != null && source.windJumps > 0) WindGust.Show(transform.position, source, transform.lossyScale);   // ★ 2026-11-09 天翔の風槍：風の渦

                    GameLog.Verbose($"🏀 跳弾！ 残り:{remainingBounces}回");
                    return;
                }
            }

            // ★ 最大攻撃数に到達したかチェック
            if (maxTargetCount > 0 &&
                currentHitCount >= maxTargetCount)
            {
                HandleTargetCapReached();
                return;
            }

            if (!isPenetrating && !isBoomerang)
            {
                if (extraPierce > 0) extraPierce--;   // ★ 2026-11-16 総掛かりの号令 Lv3：もう 1 体貫く
                else Destroy(gameObject);
            }
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // 敵の弾がプレイヤーに当たった
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        if (isEnemyProjectile && other.CompareTag("Player"))
        {
            PlayerController player =
                other.GetComponent<PlayerController>();
            HitContext.Saved hcp = HitContext.Push(HitContext.Kind.Projectile, ownerEnemy);   // ★ 2026-11-16 3章 §0
            if (player != null)
                player.TakeDamage(damage, element, defenseBreakRate);   // ★ 属性つき（魔法は樹の帳で減る）。2026-11-04 防御貫通も
            HitContext.Pop(hcp);
            if (player != null) BattleEvents.RaiseEnemyShotHitPlayer(element, transform.position);   // ★ 2026-11-15 知らせ「魔法：物理の守りを通る」
            if (source != null && player != null) Chapter4Hits.OnProjectileHitPlayer(this, player);   // ★ 2026-11-02 4章
            if (source != null && player != null) Chapter5Hits.OnHitPlayer(source, player, damage, ownerEnemy);   // ★ 2026-11-02 5章
            if (source != null && player != null) Chapter6Hits.OnHitPlayer(source, player);   // ★ 6章
            if (source != null && player != null) Chapter7Hits.OnHitPlayer(source, player, damage, ownerEnemy);   // ★ 7章
            if (player != null) Chapter8Field.OnHitPlayer(player, damage, ownerEnemy);   // ★ 8章

            HitEffectManager.PlayNormalHit(transform.position);
            if (TryBloom()) return;   // ★ 2026-10-29 咲く種
            Destroy(gameObject);
        }

        // ★ 2026-10-26：敵の弾が、プレイヤーが呼び出した動物（AllyBeast）に当たった
        if (isEnemyProjectile)
        {
            AllyBeast ally = other.GetComponent<AllyBeast>();
            if (ally != null && ally.Alive)
            {
                ally.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        // 敵の弾が味方ユニット（AllyUnit）に当たった
        // ドローンやペットへのダメージはそれぞれの
        // OnTriggerEnter2D側で処理する
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    }

    // ★ 2026-10-26：プレイヤーの弾が当たった手応え（近接と同じく、敵が一瞬止まって白く光り、押される）。
    //   重い一撃・会心は、火花を多く、画面を少し揺らし、手に小さく振動
    static float lastHitHaptic;
    void HitFeedback(EnemyController enemy)
    {
        if (enemy == null) return;
        // 2026-10-26：連射の速い武器ほど、押し返し・足止め・火花・揺れ・振動を弱く（弓が敵を止め続けて強すぎた）
        float feel = Mathf.Clamp(hitFeel, 0.1f, 1f);
        float weight = Mathf.Clamp(perHitDamage / 25f, 0.5f, 2.2f) * feel;
        if (ChargeHit.Active && releaseShot) ChargeHit.Push(enemy, moveDirection, isCritical, source, false);   // ★ 2026-12-27 押す強さは武器ごと
        else if (ChargeHit.Active && enemy.breaker != null) enemy.OnMeleeHit(moveDirection, isCritical, 0f, feel);   // ふつうの攻撃は、ボスを押さない
        else enemy.OnMeleeHit(moveDirection, isCritical, weight, feel);
        bool heavy = (isCritical || perHitDamage >= 40f) && feel >= 0.6f;
        Vector3 at = enemy.transform.position + new Vector3(0f, 0.15f, 0f);
        Color spark = isCritical ? new Color(1f, 0.85f, 0.35f, 1f) : new Color(1f, 0.95f, 0.8f, 1f);
        SkillParticles.Burst(at, spark, heavy ? 14 : Mathf.Max(3, Mathf.RoundToInt(7 * feel)), heavy ? 4f : 2.6f, 0.25f, 0.08f);
        SkillFx.Burst(at, 0.2f, heavy ? 1.3f : Mathf.Lerp(0.5f, 0.8f, feel), new Color(1f, 1f, 1f, 0.6f * Mathf.Lerp(0.5f, 1f, feel)), 0.15f, SkillFx.Glow);
        if (heavy) CameraShake.Shake(0.04f, 0.1f);
        if (Time.unscaledTime - lastHitHaptic > 0.08f)
        {
            lastHitHaptic = Time.unscaledTime;
            if (heavy) Haptics.Medium(); else if (feel >= 0.4f) Haptics.Light();   // 連射の速い武器は振動させない
        }
    }

    // 弾同士の衝突処理
    void HandleProjectileCollision(WeaponProjectile other)
    {
        WeaponProjectile attacker;
        WeaponProjectile defender;

        if (other.weaponType == WeaponType.Defense)
        {
            attacker = this;
            defender = other;
        }
        else if (weaponType == WeaponType.Defense)
        {
            attacker = other;
            defender = this;
        }
        else
        {
            return;
        }

        CollisionResult result = WeaponAttributeSystem.GetResult(
            attacker.element,
            defender.element,
            defender.weaponType
        );

        switch (result)
        {
            case CollisionResult.Cancel:
                HandleCancel(attacker, defender);
                break;

            case CollisionResult.Penetrate:
                GameLog.Verbose($"💨 貫通！ " +
                          $"{attacker.element}攻 vs " +
                          $"{defender.element}防");
                break;
        }
    }

    // 相殺処理
    void HandleCancel(WeaponProjectile attacker,
                  WeaponProjectile defender)
{
    // ★ 2026-11-12 盾砕き：敵の守りの弾と削り合う時だけ、弾の力を倍率（2倍）で数える。抜けて残った分は倍率で割って元に戻す
    float breakMul = !attacker.isEnemyProjectile && defender.isEnemyProjectile ? Mathf.Max(1f, attacker.GetEffectValue(UniqueEffectType.ShieldBreak, 1f)) : 1f;
    float atkHP = attacker.projectileHP * breakMul;
    float atkHPBefore = attacker.projectileHP;

    bool isDefenseType =
        defender.weaponType == WeaponType.Defense;
    float defMultiplier = isDefenseType ? defender.blockMultiplier : 1f;   // 2026-10-26 武器ごとの倍率
    float defEffectiveHP =
        defender.projectileHP * defMultiplier;

    // ★ 2026-11-09 血砂の数珠：消した弾のHPに比例して持ち主がHPを払う（0.5〜3%）
    if (!defender.isEnemyProjectile && defender.source != null && defender.source.bloodCostPerBulletHp > 0f && PlayerController.Current != null)
    {
        float used = Mathf.Min(atkHP, defEffectiveHP);
        float rate = Mathf.Clamp(used * defender.source.bloodCostPerBulletHp, 0.005f, 0.03f);
        PlayerController.Current.PayHP(PlayerController.Current.MaxHP * rate);
    }

    GameLog.Verbose($"⚔️ 相殺！ 攻HP:{atkHP} vs " +
              $"防HP:{defEffectiveHP}" +
              $"（元:{defender.projectileHP}×{defMultiplier}）");

    if (atkHP >= defEffectiveHP)
    {
        // ★ 相殺エフェクト
        HitEffectManager.PlayClashEffect(defender.transform.position);

        // 攻撃が上回る → 防御弾消滅・攻撃弾HP減少
        attacker.projectileHP = (atkHP - defEffectiveHP) / breakMul;
        if (breakMul > 1f && atkHPBefore > 0f) attacker.perHitDamage *= Mathf.Clamp01(attacker.projectileHP / atkHPBefore);   // ★ 盾砕き：抜けた分は半分
        // ★ 2026-11-12 粘り：守りの弾がHPを使い切る時、1回だけ HP3割で持ちこたえる
        if (!defender.isEnemyProjectile && !defender.tenacityUsed && defender.HasEffect(UniqueEffectType.Tenacity))
        {
            defender.tenacityUsed = true;
            defender.projectileHP = Mathf.Max(1f, defender.damage * defender.GetEffectValue(UniqueEffectType.Tenacity, 0.3f));
            SkillFx.Burst(defender.transform.position, 0.25f, 1.2f, new Color(0.8f, 0.9f, 1f, 0.7f), 0.25f, SkillFx.Glow);
        }
        else ProjectileFall.Drop(defender, attacker.transform.position);   // ★ 2026-10-26 はじかれて回って落ちる

        if (attacker.projectileHP <= 0)
            ProjectileFall.Drop(attacker, defender.transform.position);   // 相打ち：両方落ちる
    }
    else
    {
        // 防御が上回る
        // ✅ 相殺と同じ計算で防弾のHPを減らす
        float hpReduction = atkHP / defMultiplier;
        defender.projectileHP -= hpReduction;

        GameLog.Verbose($"🛡️ 防弾残りHP：{defender.projectileHP}");
        // ★ 2026-11-12 守りの刻印（消した時）：癒しの守り・守りの吸収・血の盟約・報復・静止・反発・返礼・連防。喰らい：消した弾のHPの3割を足す。連鎖：残りで次の弾へ
        if (!defender.isEnemyProjectile && defender.uniqueEffects != null)
        {
            EngraveRuntime.OnBlockWin(defender.uniqueEffects, defender.source, attacker, atkHPBefore, defender.transform.position);
            float dev = defender.GetEffectValue(UniqueEffectType.Devour, 0f);
            if (dev > 0f) defender.projectileHP += hpReduction * dev;
            if (!defender.chainedGuard && defender.projectileHP > 0f && defender.HasEffect(UniqueEffectType.Chain))
            {
                WeaponProjectile next = defender.FindNearestEnemyBullet(attacker, 5f);
                if (next != null)
                {
                    defender.chainedGuard = true;
                    defender.traveledDistance = 0f;
                    defender.Steer(next.transform.position - defender.transform.position, 1000f);
                    SkillFx.Burst(defender.transform.position, 0.2f, 1f, new Color(0.9f, 1f, 0.8f, 0.6f), 0.2f, SkillFx.Glow);
                }
            }
        }

        // 反射チェック
        // ★ 2026-11-09 賢聖の血典：消した弾を撃った敵は silenceSeconds、次を撃てない。消すたび bloodCost を払う
        if (!defender.isEnemyProjectile && defender.source != null && defender.source.silenceSeconds > 0f)
        {
            if (attacker.ownerEnemy != null && !attacker.ownerEnemy.IsDeadNow) MeleeWeapon.DelayEnemyAttack(attacker.ownerEnemy, defender.source.silenceSeconds);
            if (defender.source.bloodCost > 0f && PlayerController.Current != null) PlayerController.Current.PayHP(PlayerController.Current.MaxHP * defender.source.bloodCost);
        }
        // ★ 2026-11-09 血星の護符：削り切った弾を血の弾に変えて敵へ撃ち返す（敵の守りの弾をすり抜ける）。撃ち返すたび bloodCost を払う
        if (!defender.isEnemyProjectile && defender.source != null && defender.source.talismanReflect)
        {
            WeaponData td = defender.source;
            attacker.isEnemyProjectile = false; attacker.ignoreBullets = true; attacker.source = null;
            attacker.weaponType = WeaponType.Attack; attacker.element = defender.element;
            SpriteRenderer asr = attacker.GetComponentInChildren<SpriteRenderer>();
            if (asr != null && td.altProjectileSprite != null)
            {
                asr.sprite = td.altProjectileSprite;
                foreach (Animator an in attacker.GetComponentsInChildren<Animator>()) an.enabled = false;
            }
            EnemyController near = null; float best = 99f;
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || e.IsCharmed) continue;
                float dd = Vector2.Distance(e.transform.position, attacker.transform.position);
                if (dd < best) { best = dd; near = e; }
            }
            if (near != null) attacker.Steer(near.transform.position - attacker.transform.position, 100f);
            else attacker.ReflectDirection();
            if (td.bloodCost > 0f && PlayerController.Current != null) PlayerController.Current.PayHP(PlayerController.Current.MaxHP * td.bloodCost);
            SkillParticles.Burst(attacker.transform.position, new Color(0.8f, 0.15f, 0.4f, 0.9f), 6, 2f, 0.3f, 0.07f);
            HitEffectManager.PlayClashEffect(attacker.transform.position);
            if (defender.projectileHP <= 0) ProjectileFall.Drop(defender, attacker.transform.position);
            return;
        }
        bool hasReflect = CheckReflect(defender);

        if (hasReflect)
        {
            // ✅ 反射：敵弾を跳ね返す
            attacker.isEnemyProjectile = false;
            attacker.ReflectDirection();
            GameLog.Verbose($"🪞 反射！ 防弾残りHP：" +
                      $"{defender.projectileHP}");

            // ✅ 防弾のHPが0以下になったら消滅
            if (defender.projectileHP <= 0)
            {
                GameLog.Verbose("🛡️ 防弾消滅！");
                ProjectileFall.Drop(defender, attacker.transform.position);
            }
        }
        else
        {
            // ★ 相殺エフェクト
            HitEffectManager.PlayClashEffect(attacker.transform.position);

            // 通常相殺：攻撃弾がはじかれて回って落ちる（防弾も力尽きたら、両方落ちる）
            ProjectileFall.Drop(attacker, defender.transform.position);

            if (defender.projectileHP <= 0)
                ProjectileFall.Drop(defender, attacker.transform.position);
        }
    }

    // ★ 2026-10-29 咲く種：敵の弾に当たったら、勝ち負けに関係なく、その場で止まって薔薇が咲く
    if (defender != null && defender.bloom != null) defender.TryBloom();
}

// 反射効果を持っているか確認する
bool CheckReflect(WeaponProjectile proj)
{
    if (proj.uniqueEffects == null) return false;

    foreach (UniqueEffect e in proj.uniqueEffects)
    {
        if (e.effectType == UniqueEffectType.Reflect)
            return true;
    }
    return false;
}

    // 固有効果を敵に適用する
    void ApplyEffectsToEnemy(EnemyController enemy)
    {
        if (uniqueEffects == null) return;

        foreach (UniqueEffect effect in uniqueEffects)
        {
            switch (effect.effectType)
            {
                case UniqueEffectType.SlowEnemy:
                    enemy.ApplySlow(
                        effect.effectValue,
                        effect.duration);
                    GameLog.Verbose($"🐌 速度ダウン！" +
                              $"×{effect.effectValue}" +
                              $" {effect.duration}秒");
                    break;

                case UniqueEffectType.DefenseDown:
                    enemy.ApplyDefenseDown(
                        effect.effectValue,
                        effect.duration);
                    GameLog.Verbose($"🛡️↓ 防御ダウン！" +
                              $"{effect.duration}秒");
                    break;

                case UniqueEffectType.Explosion:
                    Collider2D[] hits =
                        Physics2D.OverlapCircleAll(
                            transform.position,
                            effect.effectValue);
                    foreach (Collider2D hit in hits)
                    {
                        if (hit.CompareTag("Enemy"))
                        {
                            EnemyController e =
                                hit.GetComponent<EnemyController>();
                            if (e != null && e != enemy)
                                e.TakeDamage(damage * 0.5f);
                        }
                    }
                    GameLog.Verbose($"💥 爆発！ 半径:{effect.effectValue}");
                    break;

                case UniqueEffectType.Lifesteal:
                    float healAmount = damage * effect.effectValue;
                    PlayerController player =
                        FindObjectOfType<PlayerController>();
                    if (player != null)
                        player.Heal(healAmount);
                    GameLog.Verbose($"🩸 吸血！ +{healAmount}HP");
                    break;

                case UniqueEffectType.Chain:
                    StartCoroutine(ChainAttack(
                        enemy,
                        effect.effectValue,
                        damage));
                    GameLog.Verbose($"⚡ 連鎖発動！ {effect.effectValue}回");
                    break;
            }
        }
    }

    // 連鎖攻撃コルーチン
    IEnumerator ChainAttack(
        EnemyController originEnemy,
        float chainCount,
        float chainDamage)
    {
        yield return new WaitForSeconds(0.1f);

        EnemyController currentEnemy = originEnemy;
        int remaining = (int)chainCount;

        while (remaining > 0)
        {
            EnemyController nextEnemy =
                FindNearestOtherEnemy(currentEnemy);

            if (nextEnemy == null) break;

            // 連鎖弾を生成
            GameObject chainProj = Instantiate(
                gameObject,
                currentEnemy != null
                    ? currentEnemy.transform.position
                    : transform.position,
                Quaternion.identity);

            WeaponProjectile wp =
                chainProj.GetComponent<WeaponProjectile>();

            if (wp != null)
            {
                wp.element = element;
                wp.weaponType = weaponType;
                wp.isEnemyProjectile = false;
                // 連鎖弾は連鎖しない（無限ループ防止）。★ 2026-11-01 共鳴「連鎖する火」などの時だけ、ほかの刻印を引き継ぐ
                wp.uniqueEffects = Engravings.ForChain(uniqueEffects);

                Vector2 dir = (
                    nextEnemy.transform.position -
                    chainProj.transform.position
                ).normalized;

                wp.Launch(dir, chainDamage * 0.7f, 0f, speed);
            }

            GameLog.Verbose($"⚡ 連鎖！ 残り:{remaining - 1}回");

            currentEnemy = nextEnemy;
            remaining--;

            yield return new WaitForSeconds(0.1f);
        }
    }

    // ★追加：ダメージの上限に達した時の処理
    void HandleTargetCapReached()
    {
        if (isBoomerang && !isReturning)
        {
            // ブーメランなら、遠くまで飛ばずに
            // その場ですぐ折り返す
            isReturning = true;
            traveledDistance = 0f;
            hitEnemies.Clear();
            GameLog.Verbose("🪃 ダメージを使い切ったので早期折り返し！");
        }
        else
        {
            // それ以外の武器は、もう仕事を終えたので消える
            Destroy(gameObject);
        }
    }

    // 弾の方向を反転する（反射用）
    public void ReflectDirection()
    {
        moveDirection = -moveDirection;

        float angle = Mathf.Atan2(
            moveDirection.y, moveDirection.x)
            * Mathf.Rad2Deg;
        transform.rotation =
            Quaternion.Euler(0, 0, angle - spriteForwardAngle);
    }

    // ★追加：ある地点に向かって、弧を描きながら進む方向を計算する
    //         遠いときは大きく曲がり、
    //         近づくにつれてまっすぐになる
    //         （なので、通り過ぎたり、ぐるぐる回り続けたりしない）
    Vector2 ComputeCurveSeekDirection(Vector3 targetPos)
    {
        Vector2 toTarget =
            (Vector2)(targetPos - transform.position);
        float dist = toTarget.magnitude;

        if (dist < 0.05f)
            return moveDirection;

        Vector2 dirToTarget = toTarget.normalized;

        // 進む向きに対して真横（90度）の向き
        Vector2 perpendicular = new Vector2(
            -dirToTarget.y, dirToTarget.x) * boomerangTurnSign;

        // 遠いときほど大きく曲げて、
        // 近づいたらだんだんまっすぐにする（0〜1の割合）
        float curveRatio = Mathf.Clamp01(
            dist / boomerangCurveFadeDistance);

        Vector2 desiredDir = (
            dirToTarget +
            perpendicular * curveRatio * boomerangCurveMagnitude
        ).normalized;

        return desiredDir;
    }
    // ヘルパー関数

    bool HasEffect(UniqueEffectType type)
    {
        if (uniqueEffects == null) return false;
        foreach (UniqueEffect e in uniqueEffects)
            if (e.effectType == type) return true;
        return false;
    }

    // ★ 2026-11-12 刻印の値（無ければ def）
    public float GetEffectValue(UniqueEffectType type, float def)
    {
        if (uniqueEffects == null) return def;
        foreach (UniqueEffect e in uniqueEffects) if (e != null && e.effectType == type) return e.effectValue;
        return def;
    }

    // 近くの敵の弾（守りの連鎖・追い消し用）。exclude 以外で、消せる属性の物
    public WeaponProjectile FindNearestEnemyBullet(WeaponProjectile exclude, float range)
    {
        WeaponProjectile best = null; float bestD = range;
        foreach (WeaponProjectile p in Active)
        {
            if (p == null || p == exclude || p == this || !p.isEnemyProjectile) continue;
            if (WeaponAttributeSystem.GetResult(p.element, element, weaponType) != CollisionResult.Cancel) continue;
            float d = Vector2.Distance(transform.position, p.transform.position);
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    // ★ 2026-11-12 狙い直し（攻撃：いちばん近い敵へ）・追い消し（守り：近くの別の弾へ）。外した弾が射程の終わりで1回だけ向き直り、残りの距離を飛ぶ
    bool TryRetarget()
    {
        if (retargeted || isEnemyProjectile || hitEnemies.Count > 0 || !HasEffect(UniqueEffectType.Retarget)) return false;
        Vector3 to;
        if (weaponType == WeaponType.Defense)
        {
            WeaponProjectile b = FindNearestEnemyBullet(null, 6f);
            if (b == null) return false;
            to = b.transform.position;
        }
        else
        {
            Transform t = FindNearestEnemyTransform();
            if (t == null) return false;
            to = t.position;
            if (isHoming) homingTarget = t;
        }
        retargeted = true;
        traveledDistance = Mathf.Max(0f, maxDistance * 0.4f);   // 残り6割の距離だけ飛ぶ
        Steer(to - transform.position, 1000f);
        SkillFx.Burst(transform.position, 0.2f, 0.9f, new Color(1f, 0.95f, 0.7f, 0.6f), 0.2f, SkillFx.Glow);
        return true;
    }

    Transform FindNearestEnemyTransform()
    {
        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");
        Transform nearest = null;
        float minDist = float.MaxValue;

        foreach (GameObject enemy in enemies)
        {
            float dist = Vector2.Distance(
                transform.position,
                enemy.transform.position);

            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy.transform;
            }
        }
        return nearest;
    }

    EnemyController FindNearestOtherEnemy(
        EnemyController exclude)
    {
        EnemyController nearest = null;
        float minDist = 8f; // 連鎖・跳弾の最大距離

        EnemyController[] enemies =
            FindObjectsOfType<EnemyController>();

        foreach (EnemyController enemy in enemies)
        {
            if (enemy == exclude) continue;
            if (enemy == null) continue;

            float dist = Vector2.Distance(
                exclude != null
                    ? exclude.transform.position
                    : transform.position,
                enemy.transform.position);

            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy;
            }
        }
        return nearest;
    }

    void SpawnFlameArea()
    {
        GameObject areaObj = new GameObject("FlameArea");
        areaObj.transform.position = transform.position;

        CircleCollider2D col =
            areaObj.AddComponent<CircleCollider2D>();
        col.radius    = 0.6f;
        col.isTrigger = true;

        FlameArea flame = areaObj.AddComponent<FlameArea>();
        flame.damage   = flameTrailDamage;
        flame.duration = 3f;
        flame.tickRate = 0.5f;
    }
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 属性に応じた色の軌跡パーティクルを弾に付ける
    //
    // 【プレイヤーの弾】
    //   属性の色 と 紫色 がランダムに混ざって出る
    //   → 紫が混ざっているのでプレイヤーの弾と分かる！
    //
    // 【敵の弾】
    //   属性の色のみ（紫は混ざらない）
    //   → 紫がないので敵の弾と分かる！
    //
    // 属性と色の対応：
    //   Physical（物理） → 緑色
    //   Magic（魔法）    → 青紫色
    //   Blood（血）      → 赤色
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void AttachElementTrailParticle()
    {
        if (GetComponent<CodeShot>() != null) return;   // ★ 2026-12-26 コードで描く弾：光の粒は付けない
        // ─── ① 属性に応じた色を決める ───────────────
        // この色は、プレイヤーの弾でも敵の弾でも同じ
        Color trailColor;
        switch (element)
        {
            case WeaponElement.Magic:
                trailColor = new Color(0.5f, 0.3f, 1f, 1f);
                break;
            case WeaponElement.Blood:
                trailColor = new Color(1f, 0.2f, 0.2f, 1f);
                break;
            default: // Physical
                trailColor = new Color(0.2f, 1f, 0.3f, 1f);
                break;
        }

        // ─── ② プレイヤーの弾は紫も混ぜる ──────────
        // MinMaxGradient の TwoColors モードを使うと
        // 2色のどちらかをランダムに選んで粒を出せる
        // → 属性の色と紫がランダムに混ざる！
        ParticleSystem.MinMaxGradient startColorSetting;

        if (!isEnemyProjectile)
        {
            // ★ プレイヤーの弾：属性色 と 紫 をランダムに出す
            Color purpleColor = new Color(0.6f, 0.0f, 1f, 1f);

            startColorSetting =
                new ParticleSystem.MinMaxGradient(
                    trailColor,  // 色1：属性の色
                    purpleColor  // 色2：紫色
                );
        }
        else
        {
            // ★ 敵の弾：属性の色のみ（紫は出さない）
            startColorSetting =
                new ParticleSystem.MinMaxGradient(trailColor);
        }

        // ─── ③ 軌跡用の子オブジェクトを作る ──────────
        GameObject particleObj = new GameObject("ElementTrail");
        particleObj.transform.SetParent(transform);
        particleObj.transform.localPosition = Vector3.zero;

        // ─── ④ パーティクルの部品を追加する ──────────
        ParticleSystem ps =
            particleObj.AddComponent<ParticleSystem>();

        // ─── ⑤ 粒の基本動作を設定する ─────────────────
        var main = ps.main;
        main.loop = true;

        // 粒が消えるまでの時間
        main.startLifetime = 0.4f;

        // 粒の速さ
        main.startSpeed = 1.5f;

        // 粒の大きさ
        // プレイヤーの弾は少し小さめ・敵の弾は少し大きめ
        // ★ Glowテクスチャは縁がやわらかくフェードしているため、
        //   無地の四角より少し大きめにしないと見えづらい
        main.startSize =
            isEnemyProjectile ? 0.1f : 0.08f;

        // ★ 2色をランダムに出す設定を適用する
        main.startColor = startColorSetting;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;
        main.emitterVelocityMode =
            ParticleSystemEmitterVelocityMode.Transform;

        // ★ 弾のScaleの影響を受けないようにする
        // これで敵によって弾の大きさが違っても
        // パーティクルのサイズは常に一定になる
        main.scalingMode =
            ParticleSystemScalingMode.Local;

        // ─── ⑥ 粒の出る量 ────────────────────────────
        var emission = ps.emission;
        // プレイヤーの弾は多め・敵の弾は少し少なめ
        emission.rateOverTime =
            isEnemyProjectile ? 30f : 40f;

        // ─── ⑦ 粒が出る形（弾の後ろに流れるように） ─
        var shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle     = 8f;
        shape.radius    = 0.05f;

        // 弾の進行方向と逆向き（後ろ）に粒を出す
        particleObj.transform.localRotation =
            Quaternion.Euler(180f, 0f, 0f);

        // ─── ⑧ 粒が時間とともに小さくなる ────────────
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, curve);

        // ─── ⑨ 粒が時間とともに透明になる ──────────
        // （色の変化はstartColorのランダム設定で行うので
        //   ここでは透明度の変化だけ設定する）
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                // 色は白（粒自体の色はstartColorで決まる）
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f,  0f),  // 最初：不透明
                new GradientAlphaKey(0.7f, 0.5f), // 中間：少し薄く
                new GradientAlphaKey(0f,  1f)   // 最後：透明に消える
            }
        );
        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // ─── ⑩ 表示レイヤーの設定 ───────────────────
        // ★ 無地の四角い粒（仮実装）から、Glowテクスチャを使った
        //   加算合成の柔らかい光の粒に変更
        var renderer =
            ps.GetComponent<ParticleSystemRenderer>();
        Shader trailShader = Shader.Find("Particles/Additive");
        if (trailShader == null) trailShader = Shader.Find("Sprites/Default");
        renderer.material = new Material(trailShader);
        if (CommonEffectSprites.Glow != null)
            renderer.material.mainTexture = CommonEffectSprites.Glow.texture;
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder     = 100;

        // ─── ⑪ 再生開始 ────────────────────────────
        ps.Play();

        string colorName =
            element == WeaponElement.Magic ? "青紫（魔法）" :
            element == WeaponElement.Blood ? "赤（血）"     :
                                             "緑（物理）";
        string bulletType = isEnemyProjectile
            ? "敵の弾（属性色のみ）"
            : "プレイヤーの弾（属性色＋紫のランダム）";
        GameLog.Verbose($"✨ {bulletType}に{colorName}の軌跡を付けた！");
    }
}