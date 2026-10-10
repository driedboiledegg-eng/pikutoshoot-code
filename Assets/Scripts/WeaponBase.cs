using UnityEngine;

public enum WeaponState
{
    Ready,
    Preparing,
    Firing,
    PostFire,
    Charging
}

public abstract class WeaponBase : MonoBehaviour
{
    [Header("=== 周回設定 ===")]
    public float orbitSpeed = 90f;
    public float orbitSpeedAtMaxRadius = 45f;
    public float orbitSpeedAtMinRadius = 180f;
    public float defaultRadius = 1.5f;
    public float maxRadius = 3.5f;
    public float radiusChangeSpeed = 3f;

    [Header("=== 軌道の形（個性付け） ===")]
    public OrbitShape orbitShape = OrbitShape.Circle;
    public float orbitEllipseRatio = 1f;

    // ★ 楕円軌道（Ellipse）とこのorbitPrecessionSpeedを組み合わせると、
    //   楕円の向きが少しずつ回転していき、花びら状の軌跡を疑似的に再現できる
    public float orbitPrecessionSpeed = 0f;

    // 軌道自体の向き（歳差）。orbitPrecessionSpeedで少しずつ進む
    protected float precessionAngle = 0f;

    [Header("=== 武器基本4ステータス ===")]
    public float attackPower = 10f;
    public float attackReferenceRate = 0.5f;
    public float defensePower = 0f;
    public float defenseBreakRate = 0f;

    [Header("=== 武器固有ステータス ===")]
    public float criticalRate = 0.1f;
    public float criticalMultiplier = 2f;

    [Header("=== 攻撃設定 ===")]
    public float attackRange = 1f;
    public string enemyTag = "Enemy";
    [HideInInspector] public bool enableFlameTrail = false;

    [Header("=== 武器属性設定 ===")]
    [Tooltip("この武器の属性")]
    public WeaponElement element = WeaponElement.Physical;

    [Tooltip("攻タイプ or 防タイプ")]
    public WeaponType weaponType = WeaponType.Attack;

    [Header("=== 状態遷移の時間設定（秒）===")]
    [Tooltip("発射状態の時間")]
    public float firingDuration = 0.3f;

    [Tooltip("発射後余韻の時間")]
    public float postFireDuration = 3f;

    [Tooltip("チャージ中の時間")]
    public float chargingDuration = 3.7f;

    [Header("=== 武器データ ===")]
    [Tooltip("このWeaponのScriptableObjectデータ")]
    public WeaponData weaponData;

    [Header("=== 演出：発射の構え・解き放ちアニメーション ===")]
    [Tooltip("発射に合わせて武器が縮んでから弾けるように拡大する演出を有効にするか")]
    public bool enableFireSquash = true;

    [Tooltip("構え中（Preparing/Firing）に縮む倍率\n" +
             "1より小さいほど大きく縮む")]
    public float fireAnticipationScale = 0.8f;

    [Tooltip("発射の瞬間に一気に膨らむ倍率\n" +
             "1より大きいほど大きく弾ける")]
    public float fireReleaseScale = 1.3f;

    [Tooltip("縮み・膨らみから通常サイズへ戻る速さ\n" +
             "大きいほどキビキビ戻る（小さいほどふわっと戻る）")]
    public float fireScaleSettleSpeed = 3f;

    [Header("=== 演出：待機中の回転（個性付け）===")]
    [Tooltip("敵をターゲットしていない間、武器がくるくる回転する演出を有効にするか")]
    public bool enableIdleSpin = true;

    [Tooltip("待機回転の基準速度（度/秒）")]
    public float idleSpinSpeed = 140f;

    [Tooltip("速度のブレ幅（基準速度に対する割合）\n" +
             "1以上にすると、時々回転方向が逆転することがある")]
    public float idleSpinVariation = 1.4f;

    [Tooltip("次の速度に切り替わるまでの平均間隔（秒）\n" +
             "短いほどせわしなく動きが変わる")]
    public float idleSpinChangeInterval = 1.2f;

    [Tooltip("新しい速度へ加速・減速する速さ\n" +
             "大きいほど「カクッ」と急に切り替わり、小さいほどふわっと滑らかに変化する")]
    public float idleSpinAccel = 400f;

    // ★ 待機回転の「今の速度」「次に切り替わるまでの残り時間」「目標速度」
    private float idleSpinCurrentSpeed = 0f;
    private float idleSpinTargetSpeed = 0f;
    private float idleSpinChangeTimer = 0f;

    [Header("=== 演出：軌道のゴーストパス ===")]
    [Tooltip("今通っている軌道の形がうっすら見える、薄い光の軌跡を残す演出を有効にするか")]
    public bool enableOrbitGhostTrail = true;

    [Tooltip("ゴーストパスの太さ")]
    public float ghostTrailWidth = 0.05f;

    [Tooltip("ゴーストパスの濃さ（最大アルファ値）\n" +
             "小さいほど薄く、瞬間的な位置よりも軌跡の「形」がうっすら見えるようになる")]
    [Range(0f, 1f)]
    public float ghostTrailAlpha = 0.35f;

    [HideInInspector] public int currentLevel = 1;
    [HideInInspector] public float startAngle = 90f;

    private WeaponState currentState = WeaponState.Ready;
    private float stateTimer = 0f;

    protected float currentAngle = 0f;
    protected float currentRadius;

    // ★ カメラの自動ズームなど、外部から現在の公転半径を
    //   読み取りたい場合に使う（読み取り専用）
    public float CurrentRadius => currentRadius;

    protected GameObject currentTarget;
    private bool isHolding = false;
    private bool dragStartedOnUI = false;
    protected Transform player;

    // ★ 発射の構え・解き放ちアニメーション用
    // weaponScale（データ由来の元サイズ）に対する倍率として
    // currentScaleMultiplierを毎フレーム乗算する
    private Vector3 baseLocalScale = Vector3.one;
    private float currentScaleMultiplier = 1f;
    private float targetScaleMultiplier = 1f;

    public WeaponState CurrentState => currentState;

    protected virtual bool InvertHoldRadius => false;
    protected virtual float MinRadius => 0.5f;

    protected virtual void Start()
    {
        currentRadius = defaultRadius;
        player = transform.parent;
        currentAngle = startAngle;

        // ★ ApplyWeaponDataが既に呼ばれていればそのサイズを、
        //   まだなら現在のlocalScaleを「元サイズ」として記録する
        baseLocalScale = transform.localScale;

        // ★ 属性に応じた色のもやもやパーティクルを付ける
        AttachElementParticle();

        // ★ 今通っている軌道の形がうっすら見えるゴーストパスを付ける
        if (enableOrbitGhostTrail)
            AttachOrbitGhostTrail();
    }

    void Update()
    {
        HandleRadius();

        // ★ 軌道上の「本来の位置（角度）」は攻撃中も進め続ける。
        // こうしないと、攻撃にかかった時間の分だけ武器ごとに
        // 角度がズレていき、繰り返すうちに間隔が崩れて重なってしまう。
        AdvanceOrbitAngle();

        bool shouldOrbit;
        if (InvertHoldRadius)
        {
            shouldOrbit = (currentState == WeaponState.Ready ||
                           currentState == WeaponState.Charging);
        }
        else
        {
            shouldOrbit = true;
        }

        if (shouldOrbit) ApplyOrbitPosition();
        UpdateState();

        // ★ 発射の構え・解き放ちスケール演出
        UpdateFireScaleAnimation();

        // ★ ターゲット未確保時のくるくる回転演出
        UpdateIdleSpin();
    }

    void UpdateState()
    {
        stateTimer += Time.deltaTime;

        switch (currentState)
        {
            case WeaponState.Ready:      UpdateReady();    break;
            case WeaponState.Preparing:  OnPreparingUpdate(); break;
            case WeaponState.Firing:     UpdateFiring();   break;
            case WeaponState.PostFire:   UpdatePostFire(); break;
            case WeaponState.Charging:   UpdateCharging(); break;
        }
    }

    void UpdateReady()
    {
        currentTarget = FindNearestEnemy();
        if (currentTarget != null) EnterFiring();
    }

    void UpdateFiring()
    {
        if (InvertHoldRadius) return;

        if (stateTimer >= firingDuration)
        {
            ExecuteAttack();
            ChangeState(WeaponState.PostFire);
        }
    }

    void UpdatePostFire()  { OnPostAttackUpdate(); }

    void UpdateCharging()
    {
        if (stateTimer >= chargingDuration)
        {
            currentTarget = FindNearestEnemy();
            if (currentTarget != null) EnterFiring();
            else ChangeState(WeaponState.Ready);
        }
    }

    void EnterFiring()
    {
        if (InvertHoldRadius)
            ChangeState(WeaponState.Preparing);
        else
            ChangeState(WeaponState.Firing);

        OnFiringEnter();

        // ★ 構え始めたので、発射の瞬間まで少し縮んでいく
        PlayFireAnticipation();
    }

    protected void ChangeState(WeaponState newState)
    {
        currentState = newState;
        stateTimer = 0f;
        Debug.Log($"{gameObject.name} → {newState}");
    }

    protected void ExecuteAttack()
    {
        if (currentTarget == null)
            currentTarget = FindNearestEnemy();
        if (currentTarget == null) return;

        PlayerController playerCtrl =
            FindObjectOfType<PlayerController>();
        float totalPlayerPower = playerCtrl != null
            ? playerCtrl.TotalAttackPower : 0f;

        float damage = attackPower +
            (totalPlayerPower * attackReferenceRate);

        bool isCritical = Random.value < criticalRate;
        if (isCritical)
        {
            damage *= criticalMultiplier;
            Debug.Log("クリティカル！");
        }

        // ★ 発射の瞬間、縮んだ状態から一気に弾けるように拡大させる
        PlayFireRelease();

        OnAttack(currentTarget, damage, defenseBreakRate, isCritical);
    }

    // ─── 発射の構え・解き放ちスケール演出 ─────────────
    // ①構え中（Preparing/Firing）：少しずつ縮んでいく
    // ②発射の瞬間：縮んだ状態から一気に膨らんで、そこから通常サイズへ戻っていく
    // MeleeWeaponのように1回の攻撃で複数回攻撃判定がある場合は、
    // 各ヒットのタイミングでPlayFireRelease()を追加で呼ぶとより気持ちよくなる
    void PlayFireAnticipation()
    {
        if (!enableFireSquash) return;
        targetScaleMultiplier = fireAnticipationScale;
    }

    protected void PlayFireRelease()
    {
        if (!enableFireSquash) return;
        currentScaleMultiplier = fireReleaseScale; // 一気に膨らませる
        targetScaleMultiplier = 1f;                // そこから通常サイズへ戻す
    }

    void UpdateFireScaleAnimation()
    {
        if (!enableFireSquash) return;

        currentScaleMultiplier = Mathf.MoveTowards(
            currentScaleMultiplier, targetScaleMultiplier,
            fireScaleSettleSpeed * Time.deltaTime);

        transform.localScale = baseLocalScale * currentScaleMultiplier;
    }

    // ─── ターゲット未確保時のくるくる回転（個性付け）───────
    // Ready状態（＝まだ誰もターゲットしておらず軌道上で待機中）の間だけ
    // 自転させる。一定速度ではなく、一定間隔でランダムな目標速度を
    // 引き直し、そこへidleSpinAccelの速さで加速・減速することで
    // 「急に速くなったり遅くなったりする」個性のある動きにする。
    // これらの数値はWeaponDataからApplyWeaponDataで武器ごとに設定される。
    void UpdateIdleSpin()
    {
        if (!enableIdleSpin) return;

        if (currentState != WeaponState.Ready)
        {
            // 攻撃に入ったら、次にReadyへ戻った瞬間すぐ
            // 新しい目標速度を引き直せるようにしておく
            idleSpinChangeTimer = 0f;
            return;
        }

        idleSpinChangeTimer -= Time.deltaTime;
        if (idleSpinChangeTimer <= 0f)
        {
            float range = idleSpinSpeed * idleSpinVariation;
            idleSpinTargetSpeed = idleSpinSpeed + Random.Range(-range, range);
            idleSpinChangeTimer = Random.Range(
                idleSpinChangeInterval * 0.5f,
                idleSpinChangeInterval * 1.5f);
        }

        idleSpinCurrentSpeed = Mathf.MoveTowards(
            idleSpinCurrentSpeed, idleSpinTargetSpeed,
            idleSpinAccel * Time.deltaTime);

        transform.Rotate(0f, 0f, idleSpinCurrentSpeed * Time.deltaTime);
    }

    void HandleRadius()
    {
        if (Input.GetMouseButtonDown(0) ||
            (Input.touchCount > 0 &&
             Input.GetTouch(0).phase == TouchPhase.Began))
        {
            dragStartedOnUI = IsPointerOverUI();
        }

        if (Input.GetMouseButtonUp(0) ||
            (Input.touchCount > 0 &&
             Input.GetTouch(0).phase == TouchPhase.Ended))
        {
            dragStartedOnUI = false;
        }

        if (dragStartedOnUI || IsPointerOverUI())
            isHolding = false;
        else if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            isHolding = (touch.phase == TouchPhase.Stationary
                      || touch.phase == TouchPhase.Moved);
        }
        else
            isHolding = Input.GetMouseButton(0);

        float targetRadius;
        if (InvertHoldRadius)
            targetRadius = isHolding ? MinRadius : defaultRadius;
        else
            targetRadius = isHolding ? maxRadius : defaultRadius;

        currentRadius = Mathf.MoveTowards(
            currentRadius, targetRadius,
            radiusChangeSpeed * Time.deltaTime);
    }

    // 軌道上の「本来の角度」を進める（見た目の反映はしない）
    void AdvanceOrbitAngle()
    {
        float speed;
        if (InvertHoldRadius)
        {
            float t = 1f - Mathf.InverseLerp(
                MinRadius, defaultRadius, currentRadius);
            speed = Mathf.Lerp(orbitSpeed, orbitSpeedAtMinRadius, t);
        }
        else
        {
            float t = Mathf.InverseLerp(
                defaultRadius, maxRadius, currentRadius);
            speed = Mathf.Lerp(orbitSpeed, orbitSpeedAtMaxRadius, t);
        }

        currentAngle += speed * Time.deltaTime;
        if (currentAngle >= 360f) currentAngle -= 360f;

        if (orbitPrecessionSpeed != 0f)
        {
            precessionAngle += orbitPrecessionSpeed * Time.deltaTime;
            if (precessionAngle >= 360f) precessionAngle -= 360f;
            else if (precessionAngle <= -360f) precessionAngle += 360f;
        }
    }

    // 現在の角度・半径から、軌道の形（真円/楕円/バラ曲線）に沿った
    // プレイヤーからの相対オフセットを計算する
    protected Vector2 CalculateOrbitOffset(float angleDeg, float radius)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        float x = Mathf.Cos(rad) * radius;
        float y = Mathf.Sin(rad) * radius;

        switch (orbitShape)
        {
            case OrbitShape.Ellipse:
                y *= orbitEllipseRatio;
                break;
        }

        // 軌道全体の向き（歳差）をゆっくり回転させる
        if (precessionAngle != 0f)
        {
            float pRad = precessionAngle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(pRad);
            float sin = Mathf.Sin(pRad);
            float rx = x * cos - y * sin;
            float ry = x * sin + y * cos;
            x = rx;
            y = ry;
        }

        return new Vector2(x, y);
    }

    // 軌道上の現在位置を、実際にtransform.positionへ反映する
    void ApplyOrbitPosition()
    {
        if (player == null) return;

        Vector2 offset = CalculateOrbitOffset(currentAngle, currentRadius);
        transform.position = new Vector3(
            player.position.x + offset.x,
            player.position.y + offset.y,
            player.position.z);
    }

    protected Vector3 GetCurrentOrbitPosition()
    {
        if (player == null) return transform.position;

        Vector2 offset = CalculateOrbitOffset(currentAngle, currentRadius);
        return new Vector3(
            player.position.x + offset.x,
            player.position.y + offset.y,
            player.position.z);
    }

    protected void NotifyReachedTarget()
    {
        ChangeState(WeaponState.Firing);
        OnFiringEnter();
        ExecuteAttack();
    }

    protected void NotifyReturnedToOrbit()
    {
        ChangeState(WeaponState.Charging);
    }

    protected void ForceReturnToOrbit()
    {
        ChangeState(WeaponState.PostFire);
    }

    public virtual void ApplyWeaponData(WeaponData data, int level)
    {
        if (data == null) return;

        weaponData = data;
        currentLevel = level;

        WeaponLevelData lvData = data.GetLevelData(level);
        if (lvData == null) return;

        attackPower = lvData.attackPower;
        attackReferenceRate = lvData.attackReferenceRate;
        criticalRate = lvData.criticalRate;
        criticalMultiplier = lvData.criticalMultiplier;
        defenseBreakRate = lvData.defenseBreakRate;

        element = data.element;
        weaponType = data.weaponType;

        orbitSpeed = data.orbitSpeed;
        orbitSpeedAtMaxRadius = data.orbitSpeedAtMax;
        defaultRadius = data.defaultRadius;
        // ★ バグ修正：altRadius（長押し時に広がる半径）が
        //   maxRadiusに反映されておらず、全武器が同じ拡大半径になっていた
        maxRadius = data.altRadius;
        attackRange = data.attackRange;
        firingDuration = data.firingDuration;
        postFireDuration = data.postFireDuration;
        chargingDuration = data.chargingDuration;

        orbitShape = data.orbitShape;
        orbitEllipseRatio = data.orbitEllipseRatio;
        orbitPrecessionSpeed = data.orbitPrecessionSpeed;

        idleSpinSpeed = data.idleSpinSpeed;
        idleSpinVariation = data.idleSpinVariation;
        idleSpinChangeInterval = data.idleSpinChangeInterval;
        idleSpinAccel = data.idleSpinAccel;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && data.weaponSprite != null)
            sr.sprite = data.weaponSprite;

        if (data.weaponScale != Vector2.zero)
            transform.localScale = new Vector3(
                data.weaponScale.x, data.weaponScale.y, 1f);

        // ★ 発射スケール演出の基準サイズも合わせて更新する
        // （レベルアップ等で既存インスタンスに再適用された場合も
        //   正しいサイズを基準に縮み・膨らみするように）
        baseLocalScale = transform.localScale;

        Debug.Log($"{data.weaponName} Lv{level} データ適用！");
    }

    GameObject FindNearestEnemy()
    {
        GameObject nearest = null;
        float minDist = attackRange;

        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag(enemyTag);

        foreach (GameObject enemy in enemies)
        {
            float dist = Vector2.Distance(
                transform.position, enemy.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy;
            }
        }

        if (weaponType == WeaponType.Defense)
        {
            WeaponProjectile[] projectiles =
                FindObjectsOfType<WeaponProjectile>();

            Vector3 searchCenter = transform.position;
            PlayerController playerCtrl =
                FindObjectOfType<PlayerController>();
            if (playerCtrl != null)
                searchCenter = playerCtrl.transform.position;

            foreach (WeaponProjectile proj in projectiles)
            {
                if (!proj.isEnemyProjectile) continue;

                CollisionResult result =
                    WeaponAttributeSystem.GetResult(
                        proj.element, element, weaponType);

                if (result != CollisionResult.Cancel) continue;

                if (!DamageDistributionHelper.IsApproaching(
                    searchCenter, proj)) continue;

                float dist = Vector2.Distance(
                    searchCenter, proj.transform.position);

                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = proj.gameObject;
                }
            }
        }

        return nearest;
    }

    bool IsPointerOverUI()
    {
        if (Input.touchCount > 0)
        {
            return UnityEngine.EventSystems.EventSystem.current
                .IsPointerOverGameObject(
                    Input.GetTouch(0).fingerId);
        }
        return UnityEngine.EventSystems.EventSystem.current
            .IsPointerOverGameObject();
    }

    protected virtual void OnFiringEnter() { }

    protected abstract void OnAttack(
        GameObject target,
        float damage,
        float defenseBreakRate,
        bool isCritical = false);

    public virtual void OnPreparingUpdate() { }

    public virtual void OnPostAttackUpdate()
    {
        if (stateTimer >= postFireDuration)
            ChangeState(WeaponState.Charging);
    }

    [Header("=== 見た目の向き調整 ===")]
    [Tooltip("スプライトの正面が右向き以外の場合に調整するオフセット角度")]
    public float spriteAngleOffset = 0f;

    protected void FaceDirection(Vector2 direction)
    {
        if (direction == Vector2.zero) return;

        float angle = Mathf.Atan2(direction.y, direction.x)
                      * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(
            0, 0, angle + spriteAngleOffset);
    }

    protected virtual void DrawAdditionalGizmos() { }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        DrawAdditionalGizmos();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 武器の公転軌跡パーティクルを付ける
    //
    // 【仕組みの説明】
    // 武器がプレイヤーの周りを円を描いて回るとき、
    // 武器が通った場所に粒を「その場に残す」ことで
    // 軌跡のように見せます。
    //
    // ポイントは「粒の速さをほぼゼロにして空中に置いていく」こと。
    // 武器が移動するたびに粒を置いていくので、
    // 公転の弧を描いた光の軌跡になります。
    //
    // 属性と色の対応：
    //   Physical（物理） → 緑色
    //   Magic（魔法）    → 青紫色
    //   Blood（血）      → 赤色
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ─── 軌道のゴーストパス：今通っている軌道の形をうっすら描く ───
    // TrailRenderer1本で実現する（ProjectileTrailHelperを流用）。
    // 遅い武器も速い武器も軌道の形がひと目でわかるくらいの長さになるよう、
    // orbitSpeedに応じて残す時間を変える（360度の3/4周分くらいが目安）。
    void AttachOrbitGhostTrail()
    {
        Color baseColor = GetElementBaseColor();
        Color startColor = new Color(baseColor.r, baseColor.g, baseColor.b, ghostTrailAlpha);
        Color endColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);

        float trailTime = Mathf.Clamp(270f / Mathf.Max(20f, orbitSpeed), 1f, 4f);

        ProjectileTrailHelper.AddTrail(
            gameObject, startColor, endColor, trailTime,
            ghostTrailWidth, ghostTrailWidth * 0.2f,
            sortingLayer: "Effect", sortingOrder: 2);
    }

    // 属性に応じた基準色を返す（ゴーストパスなど、他の演出とも共通で使う）
    Color GetElementBaseColor()
    {
        switch (element)
        {
            case WeaponElement.Magic: return new Color(0.5f, 0.3f, 1f);
            case WeaponElement.Blood: return new Color(1f, 0.2f, 0.2f);
            default: return new Color(0.2f, 1f, 0.3f);
        }
    }

    void AttachElementParticle()
    {
        // ─── ① 属性に応じた色を決める ───────────────
        Color particleColor;
        Color fadeColor;

        switch (element)
        {
            case WeaponElement.Magic:
                particleColor = new Color(0.5f, 0.3f, 1f,  1f); // 青紫
                fadeColor     = new Color(0.6f, 0.5f, 1f,  0f); // 薄い青紫
                break;
            case WeaponElement.Blood:
                particleColor = new Color(1f,   0.2f, 0.2f, 1f); // 赤
                fadeColor     = new Color(1f,   0.6f, 0.2f, 0f); // オレンジ
                break;
            default: // Physical
                particleColor = new Color(0.2f, 1f,   0.3f, 1f); // 緑
                fadeColor     = new Color(0.6f, 1f,   0.4f, 0f); // 黄緑
                break;
        }

        // ─── ② パーティクル用の子オブジェクトを作る ──
        GameObject particleObj = new GameObject("ElementParticle");
        particleObj.transform.SetParent(transform);
        particleObj.transform.localPosition = Vector3.zero;

        // ─── ③ パーティクルの部品を追加する ──────────
        ParticleSystem ps =
            particleObj.AddComponent<ParticleSystem>();

        // ─── ④ 粒の基本動作を設定する ─────────────────
        var main = ps.main;
        main.loop = true;

        // ★ 軌跡に見せるコツ①：粒が残る時間を少し長めにする
        // この時間が長いほど、軌跡が長く残る
        main.startLifetime =
            new ParticleSystem.MinMaxCurve(0.3f, 0.5f);

        // ★ 軌跡に見せるコツ②：粒の速さをほぼゼロにする
        // 速さをゼロにすると、粒は飛ばずに「その場に置かれる」
        // 武器が動くたびに粒を置いていくので軌跡のように見える
        main.startSpeed =
            new ParticleSystem.MinMaxCurve(0f, 0.05f);

        // 粒の大きさ（少しランダムにすると自然に見える）
        // ★ Glowテクスチャは縁がやわらかくフェードしているため、
        //   無地の四角より少し大きめにしないと見えづらい
        main.startSize =
            new ParticleSystem.MinMaxCurve(0.03f, 0.06f);

        main.startColor = particleColor;

        // ★ 軌跡に見せるコツ③：ワールド座標で粒を残す
        // これがないと粒が武器と一緒に動いてしまい軌跡にならない
        // ワールド座標にすることで「空中に置いた粒」として残る
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.emitterVelocityMode =
            ParticleSystemEmitterVelocityMode.Transform;

        // ─── ⑤ 粒の出る量 ────────────────────────────
        var emission = ps.emission;
        // 1秒あたり50粒（多めにして軌跡をきれいに繋げる）
        emission.rateOverTime = 50f;

        // ─── ⑥ 粒が出る場所の形 ─────────────────────
        // 武器の中心からまとめて出るように「Point（点）」にする
        // 球形にすると粒が散らばって軌跡がぼやけてしまう
        var shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius    = 0.01f; // ほぼ点から出る
        shape.radiusThickness = 1f;

        // ─── ⑦ 粒が時間とともに小さくなる ────────────
        // 最初は大きく、だんだん小さくなって消える
        // これで軌跡が「フワッと消えていく」感じになる
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f,   1f); // 最初は100%の大きさ
        curve.AddKey(0.5f, 0.8f);
        curve.AddKey(1f,   0f); // 最後は消える
        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, curve);

        // ─── ⑧ 粒の色が時間とともに透明になる ──────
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
                new GradientAlphaKey(0.7f, 0f),   // 最初：ほぼ不透明
                new GradientAlphaKey(0.5f, 0.4f), // 中間：少し薄く
                new GradientAlphaKey(0f,   1f)    // 最後：透明に消える
            }
        );
        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // ─── ⑨ 表示レイヤーの設定 ───────────────────
        // ★ 無地の四角い粒（仮実装）から、Glowテクスチャを使った
        //   加算合成の柔らかい光の粒に変更
        var pRenderer = ps.GetComponent<ParticleSystemRenderer>();
        Shader trailShader = Shader.Find("Particles/Additive");
        if (trailShader == null) trailShader = Shader.Find("Sprites/Default");
        pRenderer.material = new Material(trailShader);
        if (CommonEffectSprites.Glow != null)
            pRenderer.material.mainTexture = CommonEffectSprites.Glow.texture;
        pRenderer.sortingLayerName = "Effect";
        pRenderer.sortingOrder     = 100;

        // ─── ⑩ 再生開始 ────────────────────────────
        ps.Play();

        string colorName =
            element == WeaponElement.Magic ? "青紫（魔法）" :
            element == WeaponElement.Blood ? "赤（血）"     :
                                             "緑（物理）";
        Debug.Log($"✨ 武器に{colorName}の公転軌跡パーティクルを付けた！");
    }
}