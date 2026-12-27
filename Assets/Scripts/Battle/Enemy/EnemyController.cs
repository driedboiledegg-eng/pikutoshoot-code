using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public enum EnemyMovementType
{
    Straight,      // 直進（プレイヤーに向かい続ける）
    KeepDistance,  // 一定距離まで来たら停止（遠距離型）
    Zigzag,        // ジグザグに揺れながら接近
    Charge         // 一定距離まで近づいたら急加速で突進
}

public partial class EnemyController : MonoBehaviour   // ★ 2026-12-16 動きの個性は EnemyMoveStyles.cs
{
    // ★ 2026-10-26：いま出ている敵の名簿（毎フレーム FindObjectsOfType / FindGameObjectsWithTag で探すと重いので）
    public static readonly List<EnemyController> Active = new List<EnemyController>();
    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() => Active.Remove(this);

    [Header("=== 敵の基本設定 ===")]
    public float maxHP = 30f;
    [HideInInspector] public bool tutorialUnkillable;   // ★ 2026-10-23 0章のチュートリアル用
    [HideInInspector] public bool tutorialInvincible;   // ★ 0章③のボス：敵をタップする案内が終わるまで、ダメージを受けない（2026-11-15 ①から③へ）
    // ★ 2026-12-26 薙ぎ払い（長押しを離した一撃）を受けると必ず倒れる敵（0章①で周りを囲む名もなき民）。ふつうの攻撃も効く
    [HideInInspector] public bool sweepFells;
    // ★ 2026-10-28：遠距離武器の溜め撃ち（満タンで放った一撃）が当たっている最中（WeaponProjectile・RangedWeapon が立てる）
    [System.NonSerialized] public bool releaseShotHit;
    [System.NonSerialized] public bool goldSweepHit;   // ★ 2026-12-27 満タンの薙ぎ払いが当たっている間（ChargeHit）
    [System.NonSerialized] public float chargeKnockAt = -10f; [System.NonSerialized] public bool chargeKnockHeavy;   // チャージで押された時刻・近接か
    [System.NonSerialized] public bool chargeShotLanded;   // ★ 2026-11-15 溜め撃ちを一度でも受けた（0章③のボスの案内が見る）
    public void TakePushDamage(float damage, float defenseBreakRate, bool isCritical, WeaponElement? sourceElement)
    {
        TakeDamage(sweepFells ? Mathf.Max(damage, currentHP + 1f) : damage, defenseBreakRate, isCritical, sourceElement);
    }

    // ★ ボスにする（0章③：ボスの演出つきの見回り兵。2026-10-23）。HPと大きさを増やす
    public void MakeBoss(float hpMultiplier, float sizeMultiplier)
    {
        maxHP *= hpMultiplier;
        currentHP = maxHP;
        transform.localScale *= sizeMultiplier;
    }
    public float moveSpeed = 1.5f;

    [Tooltip("敵の基礎攻撃力\n" +
             "体当たり・武器・範囲攻撃すべての基準になる")]
    public float basePower = 10f;

    // 外部から現在HPの割合を読めるようにする
    public float HPRatio => maxHP > 0 ? currentHPPublic / maxHP : 0f;
    private float currentHPPublic => GetCurrentHP();

    // 外部から basePower を読めるようにする（武器から参照）
    public float BasePower => basePower * SkillStatus.Power(this); // ★ スキルの強化（号令・荒熊の怒り）も入る

    // ★ スキルの効果（すくみ・速さ・よけ など）。付いていなければ null
    public SkillStatus Status => GetComponent<SkillStatus>();
    public bool IsDeadNow => isDead;

    // ★ 2026-10-25：プレイヤーに重ならないよう、ここで止まる（中心どうしの距離）
    //   近接武器を持つ敵：武器の射程の少し手前（そこから飛びかかって振り、戻る）
    //   武器を持たない敵：ひっかく・かみつく届く所（EnemyNaturalAttack）
    float stopDistance = -1f;
    float StopDistance
    {
        get
        {
            if (IsFolk) return FolkStop;
            if (stopDistance >= 0f) return stopDistance;
            stopDistance = 0.3f;
            foreach (EnemyMeleeWeapon m in GetComponentsInChildren<EnemyMeleeWeapon>())
                if (m.weaponData != null) stopDistance = Mathf.Max(stopDistance, Mathf.Max(0.9f, m.weaponData.attackRange * 0.85f));
            if (GetComponent<EnemyNaturalAttack>() != null) stopDistance = Mathf.Max(stopDistance, EnemyNaturalAttack.Reach * 0.8f);
            return stopDistance;
        }
    }
    float CurrentSpeed => moveSpeed * (Status != null ? Status.SpeedMul : 1f) * Chapter4Field.EnemyMoveScale;   // ★ 2026-11-02 吹雪の帳
    // ★ 2026-11-09 ボス固有の動き（BossMovement）が読む
    public float MoveSpeedNow => CurrentSpeed;
    public float StopDistanceNow => StopDistance;
    // ★ 2026-11-09 ボス固有の動き。付いていれば、movementType の代わりにこちらが動かす（BossMoves が出現時に付ける）
    [System.NonSerialized] public BossMovement bossMove;
    [System.NonSerialized] public BossBreak breaker;   // ★ 2026-12-18 ボスの崩し（付いているボスだけ）
    [System.NonSerialized] public float untouchableUntil;   // ★ 2026-11-15 この時刻まで攻撃が当たらない（王子の分身が消えている間）

    // ★ 向かう相手：近くにおとり（狐の分身）がいればそちら、いなければプレイヤー
    Transform MoveTarget
    {
        get
        {
            return EnemyTargets.For(transform.position, player);   // ★ 2026-10-26 分身・呼び出した動物がいれば、そちらへ
        }
    }

    // 今向かっている位置（移動の関数が使う）
    Vector3 MoveTargetPos;
    Transform lastStandIn;

    // ★ 最後にダメージを受けた時刻（ボスのHPの枠で、どの敵を出すか決めるのに使う）
    [HideInInspector] public float lastDamagedTime = -1f;

    // ★ 何体も出てくる敵（脅威C・D）の奪える確率の倍率（2026-10-26）
    public const float GroupStealScale = 0.5f;
    // ★ すべての敵の奪える確率の倍率（2026-10-26）
    public const float GlobalStealScale = 0.6f;

    // ★ スキルで呼ばれた敵（魔物使いの「獣の呼び声」）：倒してもWaveの撃破数・奪取・お金に数えない
    [HideInInspector] public bool isSummoned;
    // ★ 2026-11-13 登場の演出がある敵（StageCinematics.BossEntrance が付ける）。倒れた時、この敵だけボスの倒れる音（boss_death）を鳴らす
    [System.NonSerialized] public bool hasEntrance;
    // ★ 2026-11-01 4章〜：陣形の隊（EnemySpawner が付ける。Formation）。後ろの列は前の列より前へ出ない
    [System.NonSerialized] public FormationSquad formation;
    [System.NonSerialized] public int formationRank;
    // ★ 2026-12-16 隊の中での横の位置（隊の真ん中から）。遠くではこの分ずらした所へ向かい、横並びのまま進む
    [System.NonSerialized] public float formationOffsetX;
    // ★ 2026-10-30：壊す置物（火薬の樽・水門の歯車など。ObjectiveTarget が作る）。動かず・攻撃せず・奪えず・Wave の撃破数に数えない
    [HideInInspector] public bool isObjective;
    [HideInInspector] public bool healImmune;   // ★ 2026-11-13 回復と被ダメージ軽減を受けない（聖職者。EnemyTuning）

    // ★ 獣語りで味方になっている間（プレイヤーの味方として、ほかの敵を襲う）
    public bool IsCharmed => Status != null && Status.Charmed;
    bool wasCharmed;
    float charmAttackTimer;
    Vector2 wanderDir;
    float wanderTimer;


    [Tooltip("敵の防御力")]
    public float defensePower = 0f;

    [Header("=== 移動パターン ===")]
    [Tooltip("この敵の移動タイプを選択")]
    public EnemyMovementType movementType =
        EnemyMovementType.Straight;

    [Header("--- KeepDistance用設定 ---")]
    [Tooltip("プレイヤーとの停止距離")]
    public float keepDistanceRange = 4f;
    // ★ 2026-10-28：遠近両方の武器を持つ敵（王子の分身など）。距離を取ったままだと近接の武器が届かないので、
    //   この秒数ごとに一気に近づいて斬りに来て、終わったら離れる。0 なら今までどおり距離を取るだけ
    [Tooltip("0より大きいと、この秒数ごとに近づいて近接の武器で斬りに来る（KeepDistance の敵）")]
    public float meleeRushInterval = 0f;
    [Tooltip("近づいている長さ（秒）")]
    public float meleeRushDuration = 3f;
    float meleeRushTimer;
    float meleeRushLeft;
    EnemyMeleeWeapon rushMelee;

    [Header("--- Zigzag用設定 ---")]
    [Tooltip("左右に揺れる幅")]
    public float zigzagAmplitude = 1.5f;
    [Tooltip("左右に揺れる速さ")]
    public float zigzagFrequency = 2f;

    [Header("--- Charge用設定 ---")]
    [Tooltip("この距離まで近づいたら突進開始")]
    public float chargeTriggerRange = 3f;
    [Tooltip("突進時の速度倍率")]
    public float chargeSpeedMultiplier = 4f;
    [Tooltip("突進の持続時間（秒）")]
    public float chargeDuration = 0.5f;
    [Tooltip("突進後のクールタイム（秒）")]
    public float chargeCooldown = 2f;

    [Header("=== ゴールドドロップ ===")]
    public int goldDrop = 10;

    [Header("=== ダメージエフェクト ===")]
    public GameObject damageTextPrefab;

    [Header("=== 撃破演出 ===")]
    [Tooltip("倒された時の見せ方（敵の重要度で選ぶ）\n" +
             "Default：共通設定（EnemyVisualSettings）に従う\n" +
             "Mist：黒い霧＋小さな破片（雑魚向け）\n" +
             "Shatter：体全体がばらばらに割れて飛び散る\n" +
             "Collapse：大きな塊に割れて下へなだれ落ちる（重要な敵向け）")]
    public EnemyDeathStyleOption deathStyle = EnemyDeathStyleOption.Default;

    [Header("=== 武器の奪取 ===")]
    [Tooltip("この敵から武器を奪う確率の倍率（ボスは高め、など）\n" +
             "実際の確率は 武器データの stealChance × この倍率 × 止めを刺した条件")]
    [Min(0f)] public float stealChanceMultiplier = 1f;

    // 最後に当たった攻撃（止めを刺した攻撃の判定用）
    private WeaponElement? lastHitElement;
    private bool lastHitCritical;

    [Header("=== HPバー ===")]
    public EnemyHPBar hpBar;

    [Header("=== ドロップエフェクト ===")]
    public GameObject goldCoinPrefab;
    public GameObject treasureBoxPrefab;

    [Tooltip("コインの散らばる枚数")]
    public int coinCount = 3;

    [Header("=== アイテムドロップ設定 ===")]
    [Tooltip("ドロップ率（0〜1）例：0.01 = 1%")]
    public float dropRate = 0.01f;

    [Tooltip("ドロップする武器のリスト")]
    public List<WeaponData> dropItems = new List<WeaponData>();

    [Tooltip("ドロップするスキルのリスト")]
    public List<SkillData> dropSkills = new List<SkillData>();

    [Header("=== 初めて倒した時の確定ドロップ（2026-10-28）===")]
    [Tooltip("この敵を初めて倒した時は、持っている武器を必ず奪える（まだ持っていない物だけ）。2章の属性のチュートリアルの敵など")]
    public bool guaranteedFirstWeapon;
    // ★ 2026-11-15：持っている武器とは別に、必ず落とす武器（プレイヤー用のデータ）。まだ持っていない間だけ落とす。
    //   2章1ステージの障壁番が若枝の杖（魔法の守り）を落とす
    [Tooltip("まだ持っていない間、倒すと必ず落とす武器（プレイヤー用のデータ。持っている武器とは別）")]
    public WeaponData guaranteedFirstDrop;
    [Tooltip("この案内（TutorialProgress の ID）が済んだら、もう必ずは落とさない。空なら初めて倒した時だけ")]
    public string guaranteedFirstDropDoneId;

    [Header("=== 身に付けているアクセサリ（2026-10-28）===")]
    [Tooltip("倒した時に奪えることがあるアクセサリ（1つ）。魔物使いの角など")]
    public AccessoryData heldAccessory;
    [Tooltip("アクセサリを奪える確率（0〜1）。武器と同じく、外れるたびに少しずつ上がる【仮】")]
    public float accessoryStealChance = 0.15f;

    [Header("=== 図鑑 ===")]
    [Tooltip("図鑑に表示する名前・アイコン・説明・撃破数で解放されるストーリー")]
    public EnemyEncyclopediaInfo encyclopedia = new EnemyEncyclopediaInfo();

    [Header("=== ストーリー ===")]
    [Tooltip("★ この敵の物語データ（クラス・呼び名・メモ・個体情報など）\n" +
             "設定すると、図鑑の表示が物語仕様（脅威C 狩人／図鑑Lv／メモ）になる。未設定なら従来の図鑑のまま")]
    public EnemyProfile profile;

    // 図鑑用：この敵が画面に出てきたことを記録済みか
    private bool encounterRecorded = false;

    // 内部変数
    private float currentHP;
    private Transform player;
    private bool isDead = false;

    // 状態異常管理
    private float originalMoveSpeed;
    private float originalDefense;
    private bool isSlowed = false;
    private bool isDefenseDown = false;
    public bool IsSlowed => isSlowed;            // ★ 2026-10-26 印（StatusIcons）用
    public bool IsDefenseDown => isDefenseDown;

    // Zigzag用
    private float zigzagTimer = 0f;
    private Vector2 baseDirection;

    // Charge用
    private bool isCharging = false;
    private bool chargeOnCooldown = false;

    // ★ ステージの難しさ（StageData.enemyHpScale・enemyPowerScale）を、ほかの部品が読む前（Awake）に掛ける（2026-10-23）
    void Awake()
    {
        EnemyWeaponFit.Apply(this);   // ★ 2026-11-10 武器の部品・動きを武器のデータに合わせる（Prefab は触らない）
        EnemyTuning.Apply(this);      // ★ 2026-11-13 敵ごとの手直し（聖職者のHP・防御・回復なし。倍率を掛ける前）
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (stage == null) return;
        maxHP *= Mathf.Max(0.1f, stage.enemyHpScale);
        basePower *= Mathf.Max(0.1f, stage.enemyPowerScale);
        if (!isObjective) defensePower *= Mathf.Max(0.1f, stage.enemyDefenseScale);   // ★ 2026-11-16 防御も面で育てる（3章）。置物には掛けない
    }

    // ★ 2026-12-15 群れの 1 体（数を増やした弱い敵）：HP・落とす物・奪える確率・スキルを使う確率を取り分だけ減らす。
    //   出した直後（Start の前）に EnemySpawner が呼ぶ。docs/WEAPON_ENEMY_TYPES_PLAN.md §7
    public void ApplySwarmShare(float share)
    {
        if (share >= 0.999f || share <= 0f) return;
        maxHP = Mathf.Max(1f, maxHP * share);
        basePower *= share;   // ★ 数が増えた分、体当たり・弾も弱く（開発者「群れの攻撃も下げる」）
        goldDrop = Mathf.Max(1, Mathf.RoundToInt(goldDrop * share));
        dropRate *= share;
        stealChanceMultiplier *= share;
        EnemySkillController sc = GetComponent<EnemySkillController>();
        if (sc != null)
            foreach (EnemySkillSlot s in sc.skillSlots)
                if (s != null) s.activationRate *= share;
    }

    void Start()
    {
        currentHP = maxHP;
        originalMoveSpeed = moveSpeed;
        originalDefense = defensePower;
        if (isObjective) return;   // ★ 置物：ボスの枠・登場の演出・魔物化の見た目・ひっかく攻撃は付けない

        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;

        zigzagTimer = Random.Range(0f, 10f); // 揺れの位相をズラす

        // ★ ボス・中ボスは、画面の上に大きなHPの枠を出す（2026-10-22。1つだけ。BossHealthHUD が選ぶ）
        BossHealthHUD.Register(this);
        AttachStatusIcons();   // ★ 2026-10-26：頭の上のHPバーの上に、バフ・デバフの印
        // ★ 2026-12-18 ボス・中ボス（登場の演出がある敵）はひと回り大きく（開発者「ボスのサイズをひと回り大きく」）。1 章のボスはこれに BossMoves.BossSize も掛かる
        if (profile != null && profile.entranceCinematic && !isSummoned && !isObjective) transform.localScale *= BossMoves.BossGrow;
        // ★ ボス・中ボスが初めて出てきた時の登場の演出（2026-10-23）
        StageCinematics.BossEntrance(this);

        // ★ 魔物化フィルター（シルエット・赤い目）。Prefabに無ければ自動で付ける
        if (GetComponent<EnemyVisualController>() == null)
            gameObject.AddComponent<EnemyVisualController>();

        // ★ ストーリーの戦闘中UI（知覚ログ・タップ詳細など）。シーンに1つだけ自動で作る
        StoryUI.Ensure();

        // ★ 2026-10-25：武器を持たない敵は、ためてからひっかく・かみつく攻撃をする（体が触れただけではダメージにしない）
        if (GetComponentInChildren<EnemyWeapon>() == null && GetComponentInChildren<EnemyMeleeWeapon>() == null
            && GetComponent<EnemyNaturalAttack>() == null)
            gameObject.AddComponent<EnemyNaturalAttack>();
        // ★ 2026-11-09 ボス固有の動き（名前で決まる。Prefab に BossMovement が付いていればそれを使う）
        BossMoves.Attach(this);
        BossBreak.Attach(this);   // ★ 2026-12-18 ボスの崩し
        CodeFigureView.TryAttach(this);   // ★ 2026-12-24 コードで描く敵の試し（デバッグの画面で選んだ時だけ）
    }

    // ★ 近接攻撃を受けた：一瞬止まり（ヒットストップ）、白く光って、少し押される（のけぞり）
    float hitStopTimer;
    Vector3 knockbackRemaining;
    float pushGuard;   // ★ 2026-11-16 続けて押された分（0〜PushGuardMax）。大きいほど押されにくい
    const float PushGuardPerHit = 0.35f, PushGuardMax = 0.85f, PushGuardRecover = 0.5f;
    //   knockbackScale：押す強さの倍率（溜めて解放した一撃は大きく押す）
    // hitStopScale：一瞬止まる時間の倍率（2026-10-26。連射の速い遠距離武器は小さく）
    public float KnockbackResist => profile == null ? 0f : Threat.IsBoss(profile.enemyClass) ? 0.6f : profile.enemyClass == EnemyClass.B ? 0.4f : 0f;

    public void OnMeleeHit(Vector2 direction, bool critical, float knockbackScale = 1f, float hitStopScale = 1f)
    {
        if (isDead) return;
        if (isObjective) return;   // ★ 置物は押されない（光るのは ObjectiveTarget）
        LeapInterrupted();         // ★ 2026-12-16 飛び込みのため中に叩かれたら跳ばない
        hitStopTimer = (critical ? 0.09f : 0.06f) * Mathf.Max(1f, Mathf.Sqrt(knockbackScale)) * Mathf.Clamp01(hitStopScale);
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        knockbackRemaining = (Vector3)(dir * (critical ? 0.22f : 0.14f) * knockbackScale);
        // ★ 2026-11-02 ボスは押されにくい（A・S 60%減、B 40%減）。押し続けて攻撃させない戦い方を防ぐ
        float resist = KnockbackResist;
        if (resist > 0f) { knockbackRemaining *= 1f - resist; hitStopTimer *= 1f - resist * 0.5f; }
        if (Status != null && Status.KnockbackImmune) { knockbackRemaining = Vector3.zero; hitStopTimer *= 0.5f; } // ★ 荒熊の怒り
        // ★ 2026-11-16 続けて押されるほど、押されにくく・止まりにくくなる（押し続けて何もさせない状態を防ぐ）。
        //   1 回目はそのまま、続けて受けると 65% → 30% → 15%（下限）。受けない間に 1 秒で 0.5 ずつ戻る（約 1.7 秒で元どおり）。
        //   光る演出はそのまま。武器もスキルも、押すのは全部ここを通る
        knockbackRemaining *= 1f - pushGuard;
        hitStopTimer *= 1f - pushGuard * 0.7f;
        pushGuard = Mathf.Min(PushGuardMax, pushGuard + PushGuardPerHit);
        EnemyVisualController visual = GetComponent<EnemyVisualController>();
        if (visual != null) visual.Flash(critical ? 0.12f : 0.08f);
    }

    // ★ 近接攻撃の踏み込み中は、自分では動かない（踏み込み・戻りは EnemyVisualController が動かす）
    float movementPauseTimer;
    public bool ChargingNow => isCharging && BraceK <= 0f;
    public bool MovementPaused => movementPauseTimer > 0f;
    public void PauseMovement(float duration)
    {
        // 0 以下なら止めるのをやめる（また自分で動き出す）
        movementPauseTimer = duration <= 0f ? 0f : Mathf.Max(movementPauseTimer, duration);
    }

    void Update()
    {
        if (isObjective) return;   // ★ 置物は動かない
        // ★ 図鑑：画面に出てきたら「遭遇済み」にする
        if (!encounterRecorded) CheckEncounter();

        if (movementPauseTimer > 0f) movementPauseTimer -= Time.deltaTime;
        if (pushGuard > 0f) pushGuard = Mathf.Max(0f, pushGuard - PushGuardRecover * Time.deltaTime);

        // ★ ヒットストップ中は動かない（押された分だけ下がる）
        if (hitStopTimer > 0f)
        {
            hitStopTimer -= Time.deltaTime;
            Vector3 step = knockbackRemaining * Mathf.Min(1f, Time.deltaTime * 30f);
            transform.position += step;
            knockbackRemaining -= step;
            return;
        }

        UpdateCharmTag();
        if (player == null || movementPauseTimer > 0f) return;

        // ★ すくみ（遠吠え）の間は動かない（スキルの突進中は PauseMovement で止める）。★ 2026-11-14 縛られている間も動かない（攻撃はできる）
        if (Status != null && (Status.Stunned || Status.Bound)) return;

        // ★ 獣語りで味方になっている間は、ほかの敵を襲う
        if (IsCharmed) { CharmedUpdate(); return; }

        // ★ プレイヤーが羽隠れで姿を隠している間は、見失ってうろつく
        if (SkillStatus.PlayerHidden) { Wander(); return; }

        Transform moveTarget = MoveTarget;
        if (moveTarget == null) return;
        // ★ 2026-11-14 仲間（呼ばれた獣・分身）に狙いを移した瞬間、一瞬赤く縁取られる（§4-8。文字の「！」はやめた）
        if (moveTarget != lastStandIn)
        {
            if (EnemyTargets.IsStandIn(moveTarget))
            {
                EnemyVisualController vc = GetComponent<EnemyVisualController>();
                if (vc != null) vc.SetSkillOutline(new Color(1f, 0.25f, 0.2f, 1f), 0.35f);
            }
            lastStandIn = moveTarget;
        }
        MoveTargetPos = moveTarget.position;
        if (CodeFigureView.Grieve(this)) return;   // ★ 2026-12-27 村長・ルチア：相手が先に倒れた
        if (bossMove != null && bossMove.Tick(MoveTargetPos)) return;          // ★ 2026-11-09 ボス固有の動き
        if (IsFolk && !folkReady) FolkSetup();   // ★ 隊で止められている間も、持ち場は先に決めておく
        if (formation != null && moveStyle != EnemyMoveStyle.File && formation.Holds(this, MoveTargetPos)) { Separate(); return; }   // ★ 陣形：前の列より前へ出ない
        // ★ 2026-12-16 隊は横並びのまま進む：遠いうちは自分の横の位置の分ずらした所へ向かい、近づくと寄せる（近接が届くように）
        //   行進の敵は、遠いうちは真下へ下りる（横の位置はそのまま）
        if (StandBehindMate()) return;   // ★ 2026-12-27 村長の後ろに立つルチア
        if (UpdateFolk()) return;   // ★ 2026-12-26 1 章の近づいて斬る村人（EnemyFolkMoves.cs）
        bool marching = ApplyMarch();
        if (!marching && formation != null && formationOffsetX != 0f)
        {
            float far = Mathf.Clamp01((Vector2.Distance(transform.position, MoveTargetPos) - 1.5f) / 3f);
            MoveTargetPos += Vector3.right * formationOffsetX * far;
        }
        Separate();
        // ★ 2026-12-16 動きの個性（回り込み・飛び込みは、している間ふつうの動きをしない）
        if (UpdateEncircle()) return;
        if (UpdateLeap()) return;
        if (UpdateSkitter() || UpdateProwl()) return;   // ★ 2026-12-26 狐・狼（EnemyAnimalMoves.cs）
        if (UpdateBurrow()) return;   // ★ 2026-12-21 潜って現れる（3 章 土竜）
        Cohere();

        switch (movementType)
        {
            case EnemyMovementType.Straight:
                MoveStraight();
                break;
            case EnemyMovementType.KeepDistance:
                MoveKeepDistance();
                break;
            case EnemyMovementType.Zigzag:
                MoveZigzag();
                break;
            case EnemyMovementType.Charge:
                MoveCharge();
                break;
        }
    }

    // ★ 2026-12-16 押し合い：近くの敵と重ならないよう、少しずつ離れる（1 点へ集まって重なるのを防ぐ。プレイヤーの前で弧に広がる）
    //   ボス・置物は押さないし押されない。押す強さは、重なりが深いほど強い（最大 SeparateSpeed）
    const float SeparateRadius = 0.6f;
    const float SeparateSpeed = 2.2f;
    bool? isBossCache;
    bool IsBossBody => bossMove != null || (isBossCache ??= GetComponent<BossController>() != null);
    void Separate()
    {
        if (IsBossBody) return;
        Vector2 me = transform.position;
        Vector2 push = Vector2.zero;
        for (int i = 0; i < Active.Count; i++)
        {
            EnemyController o = Active[i];
            if (o == this || o == null || o.isDead || o.isObjective || o.IsBossBody) continue;
            Vector2 d = me - (Vector2)o.transform.position;
            float sq = d.sqrMagnitude;
            float rad = SeparateRadiusWith(o);
            if (sq >= rad * rad) continue;
            float dist = Mathf.Sqrt(sq);
            // 同じ所に重なった時は、出た順で左右へ分ける
            Vector2 dir = dist > 0.001f ? d / dist : (GetInstanceID() < o.GetInstanceID() ? Vector2.left : Vector2.right);
            push += dir * (1f - dist / rad);
        }
        if (push.sqrMagnitude < 0.0001f) return;
        if (push.sqrMagnitude > 1f) push.Normalize();
        // 向かう相手（プレイヤーなど）へは、ふだん止まる距離より内側へ押し込まない（横へずれるだけ）
        Transform t = MoveTarget;
        if (t != null)
        {
            Vector2 away = me - (Vector2)t.position;
            float inward = Vector2.Dot(push, away.normalized);
            if (inward < 0f && away.magnitude < StopDistance + 0.3f) push -= away.normalized * inward;
        }
        transform.position += (Vector3)(push * SeparateSpeed * Time.deltaTime);
    }

    // ★ 味方になった・戻った時にタグを付け替える（味方の間はプレイヤーの武器・スキルに狙われない）
    void UpdateCharmTag()
    {
        bool charmed = IsCharmed;
        if (charmed == wasCharmed) return;
        wasCharmed = charmed;
        gameObject.tag = charmed ? "AllyUnit" : "Enemy";
    }

    void CharmedUpdate()
    {
        EnemyController target = null;
        float best = 8f;
        foreach (EnemyController e in Active)
        {
            if (e == this || e.IsCharmed || e.isDead) continue;
            float d = Vector2.Distance(transform.position, e.transform.position);
            if (d < best) { best = d; target = e; }
        }
        if (target == null) { Wander(); return; }

        Vector2 dir = (target.transform.position - transform.position).normalized;
        if (best > 0.5f) transform.position += (Vector3)dir * CurrentSpeed * 1.3f * Time.deltaTime;

        charmAttackTimer -= Time.deltaTime;
        if (best <= 0.75f && charmAttackTimer <= 0f)
        {
            charmAttackTimer = 0.8f;
            target.TakeDamage(BasePower * 1.5f);
            target.OnMeleeHit(dir, false, 1.5f);
        }
    }

    void Wander()
    {
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f)
        {
            wanderTimer = Random.Range(0.6f, 1.2f);
            wanderDir = Random.insideUnitCircle.normalized;
        }
        transform.position += (Vector3)wanderDir * CurrentSpeed * 0.4f * Time.deltaTime;
    }

    // === ① 直進（既存の動き） ===
    void MoveStraight()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, MoveTargetPos);
        if (distToPlayer < StopDistance) return;

        Vector2 direction =
            (MoveTargetPos - transform.position).normalized;
        transform.position +=
            (Vector3)direction * CurrentSpeed * Time.deltaTime;
    }

    // === ② 一定距離で停止（遠距離型） ===
    void MoveKeepDistance()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, MoveTargetPos);

        // ★ 近づいて斬る敵：時々、近接の武器が届く所まで速く寄る
        float stop = keepDistanceRange;
        float speedMul = 1f;
        bool rusher = meleeRushInterval > 0f;
        if (rusher)
        {
            if (rushMelee == null) rushMelee = GetComponentInChildren<EnemyMeleeWeapon>();
            if (meleeRushLeft > 0f)
            {
                meleeRushLeft -= Time.deltaTime;
                stop = rushMelee != null ? rushMelee.attackRange * 0.7f : 1.2f;
                speedMul = 2.6f;
            }
            else if ((meleeRushTimer += Time.deltaTime) >= meleeRushInterval)
            {
                meleeRushTimer = 0f;
                meleeRushLeft = meleeRushDuration;
            }
        }

        // ★ 2026-12-16 撃っては下がる：寄る番は近くまで速く寄り、下がる番は元の距離まで下がる
        bool hitRun = moveStyle == EnemyMoveStyle.HitAndRun && !rusher;
        if (hitRun)
        {
            stop = HitAndRunStop(keepDistanceRange, distToPlayer);
            speedMul = hitRunNear ? 1.8f : 1.5f;
        }

        Vector2 direction = (MoveTargetPos - transform.position).normalized;
        // 設定距離より遠ければ近づく、近ければ動かない
        if (distToPlayer > stop)
            transform.position += (Vector3)direction * CurrentSpeed * speedMul * Time.deltaTime;
        else if (hitRun && !hitRunNear && distToPlayer < stop * 0.95f)
            transform.position -= (Vector3)direction * CurrentSpeed * speedMul * Time.deltaTime;
        else if (moveStyle == EnemyMoveStyle.Strafe && !rusher)
            Strafe(direction);   // ★ 2026-12-16 横歩き撃ち
        // 斬り終わったら、元の距離まで下がる（近づいて斬る敵だけ）
        else if (rusher && meleeRushLeft <= 0f && distToPlayer < keepDistanceRange * 0.8f)
            transform.position -= (Vector3)direction * CurrentSpeed * 1.4f * Time.deltaTime;
    }

    // === ③ ジグザグ接近 ===
    void MoveZigzag()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, MoveTargetPos);
        if (distToPlayer < StopDistance) return;

        Vector2 forward = (
            MoveTargetPos - transform.position
        ).normalized;

        // 進行方向に対して垂直なベクトルを計算
        Vector2 perpendicular =
            new Vector2(-forward.y, forward.x);

        zigzagTimer += Time.deltaTime * zigzagFrequency;
        float sway = Mathf.Sin(zigzagTimer) * zigzagAmplitude;

        Vector2 finalDir =
            (forward + perpendicular * sway * 0.3f).normalized;

        transform.position +=
            (Vector3)finalDir * CurrentSpeed * Time.deltaTime;
    }

    // === ④ 突進型 ===
    void MoveCharge()
    {
        float distToPlayer = Vector2.Distance(
            transform.position, MoveTargetPos);

        if (isCharging) return; // 突進中はコルーチンが移動を担当

        if (!chargeOnCooldown &&
            distToPlayer <= chargeTriggerRange)
        {
            StartCoroutine(ChargeCoroutine());
            return;
        }

        // 通常時はゆっくり接近
        if (distToPlayer > StopDistance)
        {
            Vector2 direction = (
                MoveTargetPos - transform.position
            ).normalized;
            transform.position +=
                (Vector3)direction
                * (CurrentSpeed * 0.5f) * Time.deltaTime;
        }
    }

    IEnumerator ChargeCoroutine()
    {
        isCharging = true;
        chargeOnCooldown = true;
        if (Braces)   // ★ 2026-12-26 猪：頭を下げて、構えてから走る
        {
            braceAt = Time.time;
            yield return new WaitForSeconds(BraceTime);
            if (isDead || (Status != null && Status.Stunned)) { isCharging = false; yield return new WaitForSeconds(chargeCooldown); chargeOnCooldown = false; yield break; }
        }

        // 突進開始時点の方向に向かって直進する
        Vector2 chargeDir = (
            MoveTargetPos - transform.position
        ).normalized;

        float timer = 0f;
        while (timer < chargeDuration)
        {
            timer += Time.deltaTime;
            // ★ 相手の目の前で止まる（突き抜けて体当たりしない。そこからひっかく・かみつく）
            if (Vector2.Distance(transform.position, MoveTargetPos) <= StopDistance) break;
            transform.position +=
                (Vector3)chargeDir
                * (CurrentSpeed * chargeSpeedMultiplier)
                * Time.deltaTime;
            yield return null;
        }

        isCharging = false;

        yield return new WaitForSeconds(chargeCooldown);
        chargeOnCooldown = false;
    }

    // 現在HPを取得する（外部公開用）
    public float GetCurrentHP() => currentHP;

    // ★ 2026-11-16 プレイヤーの武器が当たった（敵、防御で引く前のダメージ、引いた後のダメージ）
    public static event System.Action<EnemyController, float, float> WeaponHitTaken;

    // ★ sourceElement：攻撃したプレイヤーの武器の属性（奪取の確率に使う。スキル等は null）
    public void TakeDamage(float damage,
                       float defenseBreakRate = 0f,
                       bool isCritical = false,
                       WeaponElement? sourceElement = null)
    {
        // ★ ヒット音を再生する（2026-10-26 会心は enemy_hit_crit があればそれ）
        Sound.PlayFirst(isCritical ? Sound.EnemyHitCrit : Sound.EnemyHit, Sound.EnemyHit, 0.8f,
            AudioManager.Instance != null ? AudioManager.Instance.hitSE : null);


        if (isDead) return;
        if (PlayerController.Downed) return;      // ★ 2026-10-28：ゲームオーバーの演出中は、敵は減らない（倒れてクリアにならない）
        if (tutorialInvincible) return;
        if (Untouchable) return;   // ★ 2026-11-15 消えている間（王子の分身）。2026-12-21 潜っている間（土竜）も

        // ★ よけ（脱兎）：1回よける。受けるダメージの倍率（祈りの灯・遠吠えLv5など）
        //   身代わり（身代わりの群れ）：近くの動物が代わりに受ける
        SkillStatus st = Status;
        if (st != null)
        {
            if (st.Invincible) return;   // ★ 2026-10-29 不倒の角の無敵
            damage = st.TryDodge(damage, maxHP);   // ★ 2026-11-14 脱兎：まるごとよける／消せる量だけ減らす
            if (damage <= 0f) return;
            damage *= st.DamageTakenMul;
            if (breaker != null && breaker.Broken) damage *= BossBreak.BrokenDamageMul;   // ★ 2026-12-18 崩れている間
            damage = st.FilterIncoming(damage, false);   // ★ 2026-11-16 3章 §0：鉄壁・岩の鱗（敵版）
            if (damage <= 0f) return;
            if (st.TryRedirect(damage)) return;
            if (sourceElement == WeaponElement.Magic) damage *= st.MagicTakenMul;   // ★ 2026-10-28 樹の帳
            if (sourceElement == WeaponElement.Blood) damage *= BloodMark.Mul(this);   // ★ 2026-11-09 血盟の聖典の印
            damage = st.AbsorbShield(damage);   // ★ 2026-10-29 泡の守りのシールド（防御の前に吸う）
            if (damage <= 0f) return;
        }

        lastDamagedTime = Time.time;

        // ★ シールド中はダメージ無効
        if (isShielded)
        {
            GameLog.Verbose($"🛡️ {gameObject.name} シールドでダメージ無効！");
            return;
        }

        float effectiveDefense =
            defensePower * (1f - defenseBreakRate);
        if (SkillStatus.PlayerPiercesNow) effectiveDefense = 0f;   // ★ 2026-10-30 焼き入れ：プレイヤーの攻撃は防御を無視（2026-11-16：Lv2 までは武器の当たりだけ）
        effectiveDefense = Mathf.Max(0f, effectiveDefense - CurrentShred);   // ★ 2026-10-30 つるはしで砕いた分
        if (IsShattered) damage *= shatterMul;                               // ★ 砕けた：受けるダメージが増える
        if (Chapter6Field.PlayerExecution && HPRatio < 0.5f) damage *= 2f;   // ★ 2026-11-02 6章 正義の執行
        float finalDamage =
            Mathf.Max(1f, damage - effectiveDefense);
        finalDamage = ShellHit(finalDamage);   // ★ 2026-12-21 硬い殻（3 章 岩とかげ）：割れるまでは小さく

        // ★ チュートリアルで倒れない敵（HPは1より下がらない）。最低ダメージ1の後で決めないと、HP1から倒れてしまう
        //   ・tutorialUnkillable：0章①の最初の名もなき民
        bool keepAlive = tutorialUnkillable || Chapter0Tutorial.NotYet(this);
        if (keepAlive) finalDamage = Mathf.Min(finalDamage, Mathf.Max(0f, currentHP - 1f));
        if (releaseShotHit) chargeShotLanded = true;   // ★ 2026-11-15 0章③：溜め撃ちが当たった

        // ★ 2026-11-16 3章 §0：武器の当たりが防御でどれだけ減ったか（焼き入れの発動の条件）
        if (HitContext.IsWeaponHit && HitContext.weapon != null) WeaponHitTaken?.Invoke(this, damage, finalDamage);
        // ★ 2026-11-16 3章 §0：ダメージを後に回す（不屈の酒の敵版）。HP から引かずに溜める
        if (st != null && st.Deferring)
        {
            st.Defer(finalDamage);
            lastHitElement = sourceElement; lastHitCritical = isCritical;
            return;
        }

        currentHP -= finalDamage;
        FolkHurt();   // ★ 2026-12-26 羊飼い：石が軽くなる
        if (currentHP <= 0f && st != null && st.TryLastStand()) currentHP = 1f;
        if (breaker != null && currentHP > 0f) breaker.OnHit(finalDamage);   // ★ 2026-12-18 崩しのゲージ

        // ★ 止めを刺した攻撃を判定できるよう、最後に当たった攻撃を覚える
        lastHitElement = sourceElement;
        lastHitCritical = isCritical;

        ShowDamageText(finalDamage, isCritical);
        TryShowDyingLine();
        Chapter6Hits.ShareLinked(this, finalDamage, sourceElement);   // ★ 2026-11-02 6章 捕縛の鎖：つながった敵にも入る
        Chapter8Field.Record(this, finalDamage);   // ★ 8章 武神の拳

        GameLog.Verbose($"{gameObject.name} " +
                  $"ダメージ:{finalDamage} " +
                  $"HP:{currentHP}/{maxHP}");

        if (currentHP <= 0f) Die();

        if (hpBar != null)
            hpBar.UpdateHP(currentHP, maxHP);
    }

    // ★ 2026-11-16 3章 §5 不屈の酒（敵版）：後に回したダメージを一気に受ける。防御・軽減はもう掛かっているので、そのまま HP から引く
    public void PayDeferred(float amount)
    {
        if (isDead || amount <= 0f) return;
        currentHP -= amount;
        SkillStatus st = SkillStatus.Find(this);
        if (currentHP <= 0f && st != null && st.TryLastStand()) currentHP = 1f;
        ShowDamageText(amount, false);
        if (currentHP <= 0f) Die();
        if (hpBar != null) hpBar.UpdateHP(currentHP, maxHP);
    }

    void ShowDamageText(float damage, bool isCritical)
    {
        if (damageTextPrefab == null) return;

        Vector3 spawnPos = transform.position +
            new Vector3(Random.Range(-0.3f, 0.3f), 0.5f, 0f);

        GameObject obj = Instantiate(
            damageTextPrefab, spawnPos, Quaternion.identity);
        if (releaseShotHit || ReleaseImpact.BigNumber) obj.transform.localScale *= 1.45f;   // ★ 2026-12-08 溜め撃ち・薙ぎ払いの数字は大きく

        DamageText dt = obj.GetComponent<DamageText>();
        if (dt != null)
        {
            // ★ 2026-11-21 効き目の見分け：数字の種類（武器・会心・スキル・刻印／紋・重なった一撃）と、効いた物の光
            DamageText.Kind kind = HitFeedback.Resolve(this, isCritical, out bool follow);
            dt.Setup(damage, kind, follow);
        }
    }

    // ★ 2026-11-13 コイン：倒れた（バラバラになった）瞬間に数枚ばら撒き、少し経ってから吸い込まれる
    //   枚数は落とすゴールドで決める（3〜8枚。Prefab の coinCount は使わない）。絵は Prefab のまま（黄色い硬貨）
    //   ゴールドは Die() で加算済みなので、コインは見た目だけ
    void SpawnDropEffects()
    {
        if (goldCoinPrefab == null) return;
        int n = Mathf.Clamp(2 + goldDrop / 6, 3, 8);
        for (int i = 0; i < n; i++)
        {
            GameObject coin = Instantiate(goldCoinPrefab, transform.position + (Vector3)(Random.insideUnitCircle * 0.15f), Quaternion.identity);
            coin.transform.localScale *= 0.7f;
            DropItem drop = coin.GetComponent<DropItem>();
            if (drop != null)
            {
                drop.scatterForce = Random.Range(1.6f, 2.6f);   // 1枚ずつ違う勢いで弾ける（跳ねて落ちて転がる。倒れた所の周りに止まる程度）
                drop.attractDelay = 0.45f + i * 0.08f;          // 止まってから少し待ち、順に吸い込まれる（遅く始まって加速）
                drop.attractSpeed = 14f;
            }
        }
    }

    // 画面内に入ったら図鑑に「遭遇済み」として記録する
    void CheckEncounter()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) return;

        encounterRecorded = true;
        EncyclopediaProgress.MarkEncountered(
            EncyclopediaDatabase.GetEnemyId(gameObject));
        StoryUI.OnEnemyAppear(this);
        BattleEvents.RaiseEnemyAppeared(this);
    }

    // ★ 断末魔：HPが2割を切ったら1回だけ、頭上に一言出す（5章以降。設定は StorySettings）
    //   知覚が崩れる前は、図鑑のメモと同じように一部が文字化け・黒塗りになる
    bool dyingLineShown;
    void TryShowDyingLine()
    {
        if (dyingLineShown || profile == null || string.IsNullOrEmpty(profile.dyingLine)) return;
        if (hasEntrance) return;   // ★ 2026-11-13 ボス・中ボスは倒れる瞬間に出す（Die）
        if (currentHP <= 0f || currentHP > maxHP * 0.2f) return;
        if (StoryProgress.CurrentStageChapter < StorySettings.Instance.dyingLineFromChapter) return;

        dyingLineShown = true;
        string enemyId = EncyclopediaDatabase.GetEnemyId(gameObject);
        int kills = EncyclopediaProgress.GetKills(enemyId);
        string text = StoryText.Redact(profile.dyingLine,
            StoryText.GetRevealRatio(profile, kills), StoryText.SeedFor(enemyId, "dying"));
        StoryUI.ShowDyingLine(transform, text);
    }

    // ★ 2026-11-14 敵が倒れた知らせ（号令 Lv5 の勢い・半魔の目覚め Lv5 の魔の渇き）。置物は含まない
    public static event System.Action<EnemyController> AnyDied;

    // ★ 2026-12-23 からくりの番兵：動力炉が壊れて止まる（倒した扱い。倒れる芝居・落とし物も出る）
    public void PowerDown()
    {
        if (isDead) return;
        currentHP = 0f;
        Die();
    }

    void Die()
    {
        Chapter6Field.NotifyEnemyDied(this);   // ★ 2026-11-02 6章（実力の証明の重ね）
        if (isDead) return;
        if (PlayerController.Downed) return;   // ★ ゲームオーバーの後は倒れない
        isDead = true;
        if (!isObjective) AnyDied?.Invoke(this);
        FolkMateDied();

        // ★ 2026-10-30 置物：壊れる演出だけ（図鑑・奪取・お金・撃破数は無し）
        if (isObjective)
        {
            ObjectiveTarget o = GetComponent<ObjectiveTarget>();
            if (o != null) o.Broken();
            Destroy(gameObject);
            return;
        }

        // ★ 2026-10-26 倒れた音（ボス・中ボスは boss_death があればそれ）
        // ★ 2026-11-13 開発者「脅威 B の狼なども死んだ時にボスの死亡音声が流れている。登場演出がある敵のみ流れるように」→ 格（S・A・B）ではなく、登場の演出があった敵だけ
        Sound.PlayFirst(hasEntrance ? Sound.BossDeath : Sound.EnemyDeath, Sound.EnemyDeath, 0.9f);

        // ★ 図鑑：撃破数を記録する（画面外で倒された場合も遭遇扱いにする）
        string enemyId = EncyclopediaDatabase.GetEnemyId(gameObject);
        EncyclopediaProgress.MarkEncountered(enemyId);
        EncyclopediaProgress.AddKill(enemyId);
        StoryUI.OnEnemyKilled(this);   // 知覚ログ「脅威を排除」など

        // ★ 武器・能力の奪取を抽選する（演出で「奪えた／奪えなかった」を見せるので先に決める）
        //   持っていない物（追加のドロップ）も同じ一覧に入れ、同じように地面に落としてから吸い寄せる
        // ★ スキルで呼ばれた敵は、奪えず・落とさない
        List<StealResult> steals = isSummoned ? new List<StealResult>() : RollSteals();
        if (!isSummoned) steals.AddRange(RollExtraDrops());

        // ★ キルエフェクト：魔物化した敵は「黒い霧になって散る」演出（亡骸へ引き継ぐ）。
        //   持っていた武器は、奪えたら光ってプレイヤーへ飛び、奪えなかったら落ちて崩れる。
        //   見た目の制御が無い敵だけ、従来の閃光エフェクトにする
        EnemyVisualController visual = GetComponent<EnemyVisualController>();
        float lineAt = CodeFigureView.IsGate(this) ? CodeFigureView.HeadOf(this) + 0.2f : CodeFigureView.IsTamer(this) ? CodeFigureView.HeadOf(this) + 0.45f : 0.9f;   // ★ 2026-12-26 門番：最後の言葉が、鐘の光に重ならないように上へ
        if (visual == null || !visual.PlayDeathEffect(deathStyle, steals, hasEntrance))
            HitEffectManager.PlayKillEffect(transform.position);

        // ★ 2026-11-13 ボス・中ボス（登場の演出がある敵）：倒れる瞬間の一言（1章から。目の光が消える頃に出て、倒れ終わるまで残る）
        if (hasEntrance && profile != null && !string.IsNullOrEmpty(profile.dyingLine) && !dyingLineShown)
        {
            dyingLineShown = true;
            int kills = EncyclopediaProgress.GetKills(enemyId);
            string text = StoryText.Redact(profile.dyingLine, StoryText.GetLineReveal(profile, kills), StoryText.SeedFor(enemyId, "dying"));
            Transform follow = visual != null && visual.LastRemains != null ? visual.LastRemains : transform;
            // ★ 2026-11-18 倒れる芝居がある敵は、芝居の分だけ長く残す
            StoryUI.ShowDyingLine(follow, text, 0.4f, 2.6f + EnemyDeathEffect.ActLength(profile.deathAct), lineAt);
        }

        // 撃破演出で見せなかった物（見た目の無い武器・能力）は、ここで光らせて飛ばす
        foreach (StealResult steal in steals)
            if (steal.success && !steal.handled)
                SpawnLoot(steal, transform.position + new Vector3(0f, 0.3f, 0f));

        StageScrollManager manager =
            FindObjectOfType<StageScrollManager>();
        if (manager != null && !isSummoned)   // ★ 呼ばれた敵はWaveの撃破数に数えない
            manager.OnEnemyDefeated();
        if (GameManager.Instance != null)
            GameManager.Instance.AddGold(Chapter6Field.ScaleGold(goldDrop));

        if (ResultManager.Instance != null)
            ResultManager.Instance.AddGold(goldDrop);

        SpawnDropEffects();

        if (hpBar != null)
            hpBar.SetVisible(false);

        Destroy(gameObject);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 武器・能力の奪取
    //
    // 持っている武器（EnemyWeapon / EnemyMeleeWeapon）と能力（EnemySkillController）ごとに抽選する。
    //   確率 ＝ 基本の確率 × この敵の倍率
    //          × 同じ属性の武器で止めを刺したら stealSameElementMultiplier 倍
    //          ＋ クリティカルで止めを刺したら stealCriticalBonus
    // 奪えた物は、この時点で入手を登録する（演出の途中でゲームオーバーになっても消えない）。
    // 「奪い取った！」の帯は、奪った物がプレイヤーに届いた時に出す。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    List<StealResult> RollSteals()
    {
        List<StealResult> results = new List<StealResult>();
        EnemyVisualSettings s = EnemyVisualSettings.Instance;

        // ★ ボス・中ボス（脅威SSS・S・A）を初めて倒した時は、必ず1つ奪える（2026-10-22。撃破数はこの直前に数えている）
        // ★ 0章（2026-10-23）：まだ持っていない物だけ、必ず落とす。持っている物・ほかの物は落とさない（0章で手に入るのは1つずつ）
        bool chapter0 = Chapter0.IsPlaying;
        bool firstBossKill = !chapter0 && profile != null &&
            Threat.IsBoss(profile.enemyClass) &&   // ★ 2026-12-25 ボス（SSS・S・A）だけ。B（強い雑魚）は外した
            EncyclopediaProgress.GetKills(EncyclopediaDatabase.GetEnemyId(gameObject)) <= 1;

        // ★ 2026-10-26：何体も出てくる敵（職業名の敵・名もなき民・弱い動物＝脅威C・D）は、奪える確率を半分に
        float groupScale = profile == null || profile.enemyClass == EnemyClass.C || profile.enemyClass == EnemyClass.D ? GroupStealScale : 1f;
        groupScale *= GlobalStealScale;   // ★ 2026-10-26 すべての敵を下げる

        // 武器
        List<WeaponData> held = new List<WeaponData>();
        foreach (EnemyWeapon w in GetComponentsInChildren<EnemyWeapon>(true))
            if (w.weaponData != null) held.Add(w.weaponData);
        foreach (EnemyMeleeWeapon w in GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (w.weaponData != null) held.Add(w.weaponData);

        foreach (WeaponData data in held)
        {
            if (data.stealResult == null || RetiredContent.IsRetired(data.stealResult)) continue;   // 奪えない武器・今は使わない武器

            float chance = data.stealChance * stealChanceMultiplier;
            if (lastHitElement.HasValue && lastHitElement.Value == data.element)
                chance *= s.stealSameElementMultiplier;
            if (lastHitCritical) chance += s.stealCriticalBonus;

            StealResult r = new StealResult { enemyWeapon = data, weapon = data.stealResult };
            if (chapter0)
            {
                r.success = IsNewItem(data.stealResult, null);
                // ★ 2026-12-26 武器なしで始まる①は、やり直した時も同じ場面になるように、その場で借りる
                StageData stage = GameManager.Instance.currentStageData;
                if (!r.success && stage != null && stage.startWithoutWeapons) r.success = r.loan = true;
            }
            // ★ 2026-10-28：初めて倒した時の確定ドロップ（撃破数はこの直前に数えている）
            else if (guaranteedFirstWeapon && IsNewItem(data.stealResult, null) &&
                     EncyclopediaProgress.GetKills(EncyclopediaDatabase.GetEnemyId(gameObject)) <= 1)
                r.success = true;
            else
            {
                chance += StealPity.Bonus(data.name);   // ★ 外れるたびに少しずつ上がる
                chance *= groupScale;
                r.success = Random.value < Mathf.Min(chance, s.stealMaxChance);
                StealPity.Record(data.name, r.success);
            }
            results.Add(r);
        }

        // 能力（スキル）
        EnemySkillController skills = GetComponent<EnemySkillController>();
        if (skills != null)
        {
            // ★ 1回倒して奪えるスキルは1つだけ（2026-10-22）。当たった中から、まだ持っていない物を優先して選ぶ
            //   （ボスは複数のスキルを持つ。何周かして全部そろえ、重ねてレベル上げの材料にする）
            List<StealResult> wins = new List<StealResult>();
            // ★ 2026-10-26：スキルをいくつも持つ敵（魔物使いは5つ）は、1つずつ別に当たりを引くと、ほぼ毎回何か奪えていた。
            //   確率をスキルの数で割り、何か1つ奪える確率が、スキル1つの敵と同じくらいになるようにする
            int stealable = 0;
            foreach (EnemySkillSlot slot in skills.skillSlots)
                if (slot != null && slot.skillData != null && slot.stealChance > 0f && !RetiredContent.IsRetired(slot.skillData)) stealable++;
            float perSlot = 1f / Mathf.Max(1, stealable);
            foreach (EnemySkillSlot slot in skills.skillSlots)
            {
                if (slot == null || slot.skillData == null || slot.stealChance <= 0f || RetiredContent.IsRetired(slot.skillData)) continue;

                float chance = slot.stealChance * stealChanceMultiplier * perSlot;
                if (lastHitCritical) chance += s.stealCriticalBonus * perSlot;

                bool hit;
                if (chapter0) hit = IsNewItem(null, slot.skillData);
                else
                {
                    chance += StealPity.Bonus(slot.skillData.name);   // ★ 外れるたびに少しずつ上がる
                    chance *= groupScale;
                    hit = Random.value < Mathf.Min(chance, s.stealMaxChance);
                    StealPity.Record(slot.skillData.name, hit);
                }
                if (hit) wins.Add(new StealResult { skill = slot.skillData, success = true });
            }
            // ★ ボス・中ボスを初めて倒した時：何も奪えていなければ、スキルを1つ必ず（持っていない物を優先）
            if (firstBossKill && wins.Count == 0 && !results.Exists(r => r.success))
                foreach (EnemySkillSlot slot in skills.skillSlots)
                    if (slot != null && slot.skillData != null && slot.stealChance > 0f && !RetiredContent.IsRetired(slot.skillData))
                        wins.Add(new StealResult { skill = slot.skillData, success = true });
            if (wins.Count > 0)
            {
                List<StealResult> fresh = wins.FindAll(w => IsNewItem(null, w.skill));
                List<StealResult> pool = fresh.Count > 0 ? fresh : wins;
                results.Add(pool[Random.Range(0, pool.Count)]);
            }
        }

        // ★ 2026-10-28：身に付けていたアクセサリ（武器と同じように、確率で奪える。0章はまだ持っていない時だけ）
        if (heldAccessory != null)
        {
            StealResult r = new StealResult { accessory = heldAccessory };
            if (chapter0) r.success = IsNewAccessory(heldAccessory);
            else
            {
                float chance = accessoryStealChance * stealChanceMultiplier + StealPity.Bonus(heldAccessory.name);
                if (lastHitCritical) chance += s.stealCriticalBonus;
                chance *= groupScale;
                r.success = Random.value < Mathf.Min(chance, s.stealMaxChance);
                StealPity.Record(heldAccessory.name, r.success);
            }
            results.Add(r);
        }

        // ★ 2026-11-15：必ず落とす武器（まだ持っていない間だけ。負けて持ち帰れなかった時は、次も落とす）
        if (!chapter0 && guaranteedFirstDrop != null && !RetiredContent.IsRetired(guaranteedFirstDrop) &&
            IsNewItem(guaranteedFirstDrop, null) &&
            (string.IsNullOrEmpty(guaranteedFirstDropDoneId)
                ? EncyclopediaProgress.GetKills(EncyclopediaDatabase.GetEnemyId(gameObject)) <= 1
                : !TutorialProgress.IsCompleted(guaranteedFirstDropDoneId)))
            results.Add(new StealResult { weapon = guaranteedFirstDrop, success = true });

        // ★ ボス・中ボスを初めて倒した時：スキルが無く、何も奪えていなければ、持っていた武器を1つ必ず
        if (firstBossKill && !results.Exists(r => r.success))
        {
            StealResult w = results.Find(r => r.weapon != null);
            if (w != null) w.success = true;
        }

        // 奪えた物を登録する（NEWかどうかは、登録する前に調べる）
        foreach (StealResult r in results)
        {
            if (!r.success) continue;
            r.isNew = r.accessory != null ? IsNewAccessory(r.accessory) : IsNewItem(r.weapon, r.skill);
            if (ResultManager.Instance == null || r.loan) continue;
            if (r.weapon != null) ResultManager.Instance.AddDropItem(r.weapon, showBanner: false);
            else if (r.accessory != null) ResultManager.Instance.AddDropAccessory(r.accessory);
            else ResultManager.Instance.AddDropSkill(r.skill, showBanner: false);
            GameLog.Verbose($"奪取！{r.ItemName}");
        }
        return results;
    }

    // 手持ちにも、このプレイ中に手に入れた物にも無ければ NEW
    static bool IsNewItem(WeaponData weapon, SkillData skill)
    {
        if (ResultManager.Instance != null &&
            (ResultManager.Instance.HasDropped(weapon) || ResultManager.Instance.HasDropped(skill)))
            return false;

        if (InventoryManager.Instance == null) return true;
        if (weapon != null)
            return !InventoryManager.Instance.WeaponInventory.Exists(i => i.weaponData == weapon);
        return !InventoryManager.Instance.SkillInventory.Exists(i => i.skillData == skill);
    }

    static bool IsNewAccessory(AccessoryData a)
    {
        if (a == null) return false;
        if (ResultManager.Instance != null && ResultManager.Instance.HasDropped(a)) return false;
        if (InventoryManager.Instance == null) return true;
        return !InventoryManager.Instance.AccessoryInventory.Exists(i => i.accessoryData == a);
    }

    // 奪った物（見た目の無い物）を、アイコンで光らせてプレイヤーへ飛ばす
    static void SpawnLoot(StealResult steal, Vector3 position)
    {
        steal.handled = true;
        StolenLoot loot = StolenLoot.FromIcon(steal.Icon, position, 0.6f, steal.Rarity, steal.ShowCollected);
        if (steal.skill != null) Chapter0Tutorial.CatchSkill(steal.skill, loot);   // ★ 2026-12-26 0 章②：ボタンの場所へ飛ぶ
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 追加のドロップ（dropItems / dropSkills）。持っている武器とは別に、確率で手に入る物
    // （門番の血の大砲など）。宝箱は廃止し、持っていた武器と同じように
    // 「地面に落ちる → 光に包まれて吸い寄せられる」で見せる（撃破演出に渡す）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    List<StealResult> RollExtraDrops()
    {
        List<StealResult> results = new List<StealResult>();
        if (ResultManager.Instance == null) return results;
        if (Chapter0.IsPlaying) return results;   // ★ 0章は確率で落とす物は無し（2026-10-23）
        dropItems.RemoveAll(RetiredContent.IsRetired);    // ★ 今は使わない物は落とさない
        dropSkills.RemoveAll(RetiredContent.IsRetired);

        // 武器ドロップの抽選
        if (dropItems.Count > 0 && Random.value <= dropRate)
        {
            WeaponData item = dropItems[Random.Range(0, dropItems.Count)];
            if (item != null)
            {
                results.Add(new StealResult { weapon = item, success = true, isNew = IsNewItem(item, null) });
                ResultManager.Instance.AddDropItem(item, showBanner: false);
                GameLog.Verbose($"💎 武器ドロップ！{item.weaponName}");
            }
        }

        // ★ スキルドロップの抽選
        if (dropSkills.Count > 0 && Random.value <= dropRate)
        {
            SkillData skill = dropSkills[Random.Range(0, dropSkills.Count)];
            if (skill != null)
            {
                results.Add(new StealResult { skill = skill, success = true, isNew = IsNewItem(null, skill) });
                ResultManager.Instance.AddDropSkill(skill, showBanner: false);
                GameLog.Verbose($"✨ スキルドロップ！{skill.skillName}");
            }
        }
        return results;
    }

    // ★ 2026-10-26：頭の上のHPバー（小さいキャンバス）の上に、バフ・デバフの印の行を置く
    void AttachStatusIcons()
    {
        if (hpBar == null) return;
        Canvas c = hpBar.GetComponentInParent<Canvas>();
        RectTransform bar = c != null ? (RectTransform)c.transform : hpBar.transform as RectTransform;
        if (bar == null) return;
        float s = Mathf.Max(0.01f, Mathf.Abs(bar.lossyScale.x));
        float size = 0.24f / s;   // 敵の大きさに関わらず、画面での大きさをそろえる
        GameObject self = gameObject;
        StatusIconRow row = StatusIconRow.Create(bar, size, size * 0.12f, false, () => self);
        RectTransform r = row.Rect;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = new Vector2(0f, size * 0.15f);
    }

    // ★ 2026-12-15 朝露の祈り（敵の巫女）：遅さ・防御ダウン・守りを砕かれた分を消す
    Coroutine slowCo, defCo;
    public void ClearDebuffs()
    {
        if (slowCo != null) { StopCoroutine(slowCo); slowCo = null; }
        if (isSlowed) { moveSpeed = originalMoveSpeed; isSlowed = false; }
        if (defCo != null) { StopCoroutine(defCo); defCo = null; }
        if (isDefenseDown) { defensePower = originalDefense; isDefenseDown = false; }
        shredUntil = 0f;
    }

    public void ApplySlow(float multiplier, float duration)
    {
        if (isSlowed) return;
        slowCo = StartCoroutine(SlowCoroutine(multiplier, duration));
    }

    IEnumerator SlowCoroutine(float multiplier, float duration)
    {
        isSlowed = true;
        moveSpeed = originalMoveSpeed * multiplier;
        yield return new WaitForSeconds(duration);
        moveSpeed = originalMoveSpeed;
        isSlowed = false;
    }

    // ━━━ 2026-10-30 守りを砕く（つるはし）━━━
    //   当てるたびに防御を amount だけ下げて重ねる。4秒当てないと元に戻る。防御が0になったら「砕けた」
    float shredAmount, shredUntil, shatterMul = 1.3f;
    bool shatterShown;
    public float CurrentShred => Time.time < shredUntil ? shredAmount : 0f;
    public bool IsShattered => Time.time < shredUntil && originalDefense > 0f && shredAmount >= defensePower;

    public void ShredArmor(float amount, float bonus, float duration = 4f)
    {
        if (isDead || amount <= 0f || originalDefense <= 0f) return;
        if (Time.time >= shredUntil) { shredAmount = 0f; shatterShown = false; }
        bool was = IsShattered;
        shredAmount = Mathf.Min(shredAmount + amount, originalDefense * 2f);
        shredUntil = Time.time + duration;
        shatterMul = Mathf.Max(1f, bonus);
        Vector3 p = transform.position + new Vector3(0f, 0.25f, 0f);
        SkillParticles.Burst(p, new Color(0.75f, 0.78f, 0.85f, 0.9f), 5, 2f, 0.3f, 0.08f, 3f);
        if (!was && IsShattered && !shatterShown)
        {
            shatterShown = true;
            SkillParticles.Burst(p, new Color(1f, 0.7f, 0.35f, 1f), 18, 3.5f, 0.5f, 0.12f, 4f);
            SkillFx.Burst(p, 0.3f, 1.4f, new Color(1f, 0.75f, 0.4f, 0.8f), 0.3f);
            WorldPopup.Show(p + new Vector3(0f, 0.45f, 0f), "砕けた！", new Color(1f, 0.72f, 0.3f));
            CameraShake.Shake(0.05f, 0.1f);
        }
    }

    public void ApplyDefenseDown(float reduction, float duration)
    {
        if (isDefenseDown) return;
        defCo = StartCoroutine(DefenseDownCoroutine(reduction, duration));
    }

    IEnumerator DefenseDownCoroutine(
        float reduction, float duration)
    {
        isDefenseDown = true;
        defensePower = originalDefense * (1f - reduction);
        yield return new WaitForSeconds(duration);
        defensePower = originalDefense;
        isDefenseDown = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // ① プレイヤーへの体当たり：2026-10-25 にやめた（体が触れただけではダメージにしない。
        //    武器を持たない敵は EnemyNaturalAttack で、ためてから攻撃する）
        if (other.CompareTag("Player")) { }

        // ★ ② 味方のドローン・ペットへの体当たり
        // 敵は「AllyUnit」タグのオブジェクトにもダメージを与える
        else if (other.CompareTag("AllyUnit"))
        {
            // ドローンの場合
            DroneController drone =
                other.GetComponent<DroneController>();
            if (drone != null)
            {
                drone.TakeDamage(basePower);
                GameLog.Verbose($"👾 {gameObject.name} → " +
                          $"味方ドローンに体当たり！ " +
                          $"ダメージ:{basePower}");
            }

            // ペット（狼など）の場合
            PetBase pet = other.GetComponent<PetBase>();
            if (pet != null)
            {
                pet.TakeDamage(basePower);
                GameLog.Verbose($"👾 {gameObject.name} → " +
                          $"味方ペットに体当たり！ " +
                          $"ダメージ:{basePower}");
            }
        }
    }

    // ★ HPを払う（荒熊の怒りなど）。HPは1より下げない
    public void PayHP(float amount)
    {
        currentHP = Mathf.Max(1f, currentHP - Mathf.Max(0f, amount));
        if (hpBar != null) hpBar.UpdateHP(currentHP, maxHP);
    }

    // HP回復（スキルから呼ばれる）
    public void HealHP(float amount)
    {
        if (healImmune) return;   // ★ 2026-11-13 聖職者は自分の祈りの灯でも回復しない
        if (Chapter5Hits.IsBurning(this)) return;   // ★ 2026-11-02 5章：燃えている間は回復しない
        if (Chapter8Field.HealBlocked(this)) return;   // ★ 8章 武神の試練
        amount *= SkillStatus.HealBoost(this);   // ★ 2026-10-28 若葉の祝福
        currentHP += amount;
        currentHP = Mathf.Min(currentHP, maxHP);

        if (hpBar != null)
            hpBar.UpdateHP(currentHP, maxHP);

        GameLog.Verbose($"💚 {gameObject.name} HP回復 +{amount} " +
                  $"→ {currentHP}/{maxHP}");
    }

    // バフ（攻撃力・速度アップ）
    public IEnumerator ApplyBuff(
        float multiplier, float duration)
    {
        moveSpeed *= multiplier;
        basePower *= multiplier;

        GameLog.Verbose($"⬆️ {gameObject.name} バフ！" +
                  $"速度×{multiplier} 攻撃力×{multiplier}");

        yield return new WaitForSeconds(duration);

        moveSpeed /= multiplier;
        basePower /= multiplier;

        GameLog.Verbose($"⬆️ {gameObject.name} バフ終了");
    }

    // シールド（ダメージ無効）
    private bool isShielded = false;

    public void SetShield(bool active)
    {
        isShielded = active;
        GameLog.Verbose($"🛡️ {gameObject.name} " +
                  $"シールド:{(active ? "ON" : "OFF")}");
    }

    // レイジ（移動速度・攻撃速度大幅アップ）
    private bool isRaging = false;

    public void SetRage(bool active, float multiplier)
    {
        if (active && !isRaging)
        {
            isRaging = true;
            moveSpeed *= multiplier;
            GameLog.Verbose($"😡 {gameObject.name} レイジ！" +
                      $"速度×{multiplier}");
        }
        else if (!active && isRaging)
        {
            isRaging = false;
            moveSpeed /= multiplier;
            GameLog.Verbose($"😡 {gameObject.name} レイジ終了");
        }
    }

    void OnValidate()
    {
        dropRate = Mathf.Clamp01(dropRate);
    }
}