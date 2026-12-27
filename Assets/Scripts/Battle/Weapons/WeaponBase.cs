using System.Collections.Generic;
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
    [Tooltip("長押しで軌道が切り替わる、武器ごとの時間（秒）。WeaponData.radiusChangeTime で上書き")]
    public float radiusChangeTime = 0.3f;

    [Tooltip("加速・減速のために足す時間 ＝ radiusChangeTime × この値（秒）。\n" +
             "変わり切る時間は radiusChangeTime ×（1＋この値）。いちばん速い時の速さは、ほぼ武器ごとの速さのまま")]
    public float radiusEaseExtra = 1.2f;

    [Tooltip("溜める時（長押しで行き先へ動く時）は、この倍の時間をかけて、ていねいに加速・減速する")]
    public float holdTimeScale = 2.5f;

    [Tooltip("解放する時（手を離して元へ戻る時）は、この倍の時間ですばやく戻る")]
    public float releaseTimeScale = 0.45f;

    [Tooltip("解放する時に、元の大きさを行き過ぎる量（元へ戻る距離に対する割合）。\n" +
             "ばねのように行き過ぎて、揺り戻して止まる（慣性）。0で行き過ぎない")]
    [Range(0.01f, 0.6f)] public float releaseOvershoot = 0.35f;   // 2026-10-21：0.15 から、もっと慣性を感じるように

    [Tooltip("戻っている途中で押し直した時に、残った勢いで行き過ぎてよい量（溜めで動く距離に対する割合）。\n" +
             "勢いをそのまま持ち越すと、軌道が画面の外まで広がってしまうため、ここで抑える")]
    [Range(0f, 0.5f)] public float carryOvershoot = 0.15f;

    [Header("=== 溜めと解放（長押し＝溜め、離した瞬間＝解放）===")]
    [Tooltip("満タンまで溜まる時間（秒）の範囲。\n" +
             "満タン＝軌道が広がり切った（縮み切った）時、にそろえる。軽い武器ほど早く、重い武器ほどじっくり溜まる")]
    public Vector2 chargeTimeRange = new Vector2(1.2f, 3f);
    [Tooltip("これより溜まっていないと、離しても解放の一撃にならない（連打では強くならない）")]
    [Range(0f, 1f)] public float minReleaseCharge = 0.3f;
    [Tooltip("満タンで解放した時に足す威力（1＋この値 倍。溜まった分に比例）")]
    public float releaseDamageBonus = 2f;
    [Tooltip("解放の一撃が当たる範囲（武器の周り、ユニット）")]
    public float releaseHitRadius = 0.45f;
    [Tooltip("解放の一撃で敵を押す強さ（ふつうの近接攻撃の何倍か）")]
    public float releaseKnockback = 2.5f;
    [Tooltip("（遠距離武器）満タン＋撃てる状態で離した時の、射程を無視した一撃のあと、\n" +
             "次の攻撃までの時間を何倍にするか")]
    public float releaseShotCooldownScale = 2f;
    [Tooltip("（近接武器）薙ぎ払いの後、次に溜められるまでの時間。武器の攻撃の間隔（撃った後＋次の構え）の何倍か。\n" +
             "待っている間は長押ししても溜まらない（短く押して離すだけで薙ぎ払いを続けられないように）")]
    public float meleeReleaseCooldownScale = 1f;

    [Tooltip("（遠距離武器）満タン＋撃てる状態の目印：武器の縁取りの色")]
    public Color releaseReadyColor = new Color(1f, 0.85f, 0.35f, 1f);

    [Tooltip("長押しで軌道が変わる時に、武器がその場で回る回数（周）。0で回らない")]
    public int radiusChangeSpinTurns = 1;

    [Tooltip("長押し・長押しの解除のあと、この時間（秒）操作が続かなければ回し始める。\n" +
             "連打した時に、回転が細かく切り替わってカクカクしないように")]
    public float radiusChangeSpinDelay = 0.15f;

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

    [Header("=== 演出：向き（自転させない）===")]
    [Tooltip("ON：待機中は外側（プレイヤーから離れる向き）に固定し、攻撃時だけ敵の方を向く\n" +
             "OFF：旧来の「待機中にくるくる回転する」演出")]
    public bool faceOutwardWhenIdle = true;

    [Tooltip("向きを変える速さ（度/秒）")]
    public float turnSpeed = 900f;

    [Tooltip("撃った後、その向きを保つ時間（秒）。過ぎたら外側へ戻る")]
    public float attackFacingHold = 0.25f;

    [Header("=== 演出：ホバリング ===")]
    [Tooltip("上下にゆらゆら揺れる幅（ユニット）。0で揺れない")]
    public float hoverAmplitude = 0.06f;

    [Tooltip("ゆらゆらの速さ（往復/秒）")]
    public float hoverFrequency = 0.8f;

    [Header("=== 演出：速度の揺らぎ ===")]
    [Tooltip("攻撃した瞬間に公転がグッと進む強さ（度/秒の勢い）。0で加速しない\n" +
             "一時的に先へ進んでから元の位置へ戻るので、武器同士の間隔は崩れない")]
    public float attackOrbitKick = 260f;

    [Tooltip("加速した分が元に戻る速さ（大きいほどすぐ戻る）")]
    public float orbitKickReturn = 40f;

    [Tooltip("プレイヤーが被弾した時に武器がブレる大きさ（ユニット）")]
    public float hitShakeAmount = 0.18f;

    [Tooltip("ブレが収まるまでの時間（秒）")]
    public float hitShakeDuration = 0.35f;

    [Header("=== 演出：魔法陣リング ===")]
    [Tooltip("軌道上に魔法陣のリングを表示する（ONの間はゴーストパスは出さない）")]
    public bool enableOrbitRing = true;

    // ★ ホバリング・加速・ブレの内部状態
    private float hoverPhase;
    private float orbitLead;          // 本来の角度より先に進んでいる量（度）
    private float orbitLeadVelocity;
    private float shakeTimer;
    private PlayerController ownerPlayer;
    public PlayerController OwnerPlayer => ownerPlayer;   // ★ 2026-11-16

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

    // ★ 2026-11-01 刻印：持ち物の1本ずつに付いた物（WeaponSlotManager が渡す）。無ければ元のデータのレベルの固有効果
    [HideInInspector] public List<UniqueEffect> engravings;
    public List<UniqueEffect> Engravings
    {
        get
        {
            if (engravings != null) return engravings;
            WeaponLevelData lv = weaponData != null ? weaponData.GetLevelData(currentLevel) : null;
            return lv != null && lv.uniqueEffects != null ? lv.uniqueEffects : empty;
        }
    }
    static readonly List<UniqueEffect> empty = new List<UniqueEffect>();
    [HideInInspector] public float startAngle = 90f;

    // ━━━ ★ 2026-11-12 刻印の作り直し（docs/ENGRAVING_PLAN.md）：この武器に効いている刻印の、武器そのものに掛かる分 ━━━
    //   便利枠（逆回り・広い軌道・速い公転・射程・踏み込み・連射・先回り・狙い・弾の優先）は WeaponSlotManager が刻印を渡した時に1回だけ掛ける（ApplyEngravings）
    //   背水・同調・血の契約・血の昂り・返礼・連防は撃つたびに（EngraveRuntime.AttackMul）。ストック・早撃ち・構えはここで数える
    [System.NonSerialized] public int engraveAttackMarks;      // ★ 2026-11-21 効き目の見分け：直前の攻撃で条件の合った刻印の数（見た目だけ）
    [System.NonSerialized] public float lastEngraveFlash = -9f;   // ★ 武器が光った時刻（続けて光らせない）
    [HideInInspector] public float lastBloodPaid;      // 血の回収：直前の一撃で払ったHP
    float hasteUntil, hasteAmount;                      // 血の加速
    public float HasteMul => Time.time < hasteUntil ? 1f + hasteAmount : 1f;
    public void Haste(float amount, float seconds) { hasteAmount = Mathf.Max(amount, Time.time < hasteUntil ? hasteAmount : 0f); hasteUntil = Time.time + seconds; }
    float baseAttackRange = -1f, stanceSince;          // 構え
    int stocks; float stockTimer;                       // ストック
    GameObject quickTarget; int quickHits;              // 早撃ち
    protected UniqueEffectType bulletPick = UniqueEffectType.None;   // 大弾優先・近弾優先
    public int Stocks => stocks;
    protected bool EngraveOn(UniqueEffectType t) => holdSource == null && EngraveRuntime.Has(Engravings, t);
    protected float EngraveValue(UniqueEffectType t, float def = 0f) => holdSource == null ? EngraveRuntime.Value(Engravings, t, def) : def;

    // 刻印を受け取り、武器そのものに掛かる分（便利枠など）を掛ける。ApplyWeaponData の後に呼ぶ
    public void ApplyEngravings(List<UniqueEffect> list)
    {
        engravings = list;
        if (list == null || holdSource != null) return;
        bool melee = this is MeleeWeapon;
        if (EngraveRuntime.Has(list, UniqueEffectType.ReverseOrbit) && !isPhantom) orbitDirection = -orbitDirection;
        float v;
        if ((v = EngraveRuntime.Value(list, UniqueEffectType.WideOrbit, 1f)) != 1f) { defaultRadius *= v; maxRadius *= v; currentRadius = defaultRadius; }
        if ((v = EngraveRuntime.Value(list, UniqueEffectType.FastOrbit, 1f)) != 1f) { orbitSpeed *= v; orbitSpeedAtMaxRadius *= v; orbitSpeedAtMinRadius *= v; }
        if (!melee && (v = EngraveRuntime.Value(list, UniqueEffectType.RangeUp, 1f)) != 1f) attackRange *= v;
        if (melee && (v = EngraveRuntime.Value(list, UniqueEffectType.StepIn, 1f)) != 1f) attackRange *= v;
        if ((v = EngraveRuntime.Value(list, UniqueEffectType.RapidFire, 1f)) != 1f) { postFireDuration *= v; chargingDuration *= v; }
        criticalRate += EngraveRuntime.CritAdd(list);
        if (EngraveRuntime.Has(list, UniqueEffectType.AimFar)) targetPriority = TargetPriority.Farthest;
        else if (EngraveRuntime.Has(list, UniqueEffectType.AimWeak)) targetPriority = TargetPriority.LeastHP;
        else if (EngraveRuntime.Has(list, UniqueEffectType.AimBig)) targetPriority = TargetPriority.MostHP;
        else if (EngraveRuntime.Has(list, UniqueEffectType.AimShooter)) targetPriority = TargetPriority.RangedFirst;
        bulletPick = EngraveRuntime.Has(list, UniqueEffectType.PreferBigBullet) ? UniqueEffectType.PreferBigBullet
                   : EngraveRuntime.Has(list, UniqueEffectType.PreferNearBullet) ? UniqueEffectType.PreferNearBullet : UniqueEffectType.None;
        baseAttackRange = attackRange;
        stanceSince = Time.time;
        OnEngravingsApplied(list);
        // ★ 2026-11-12 確認用：この武器に効いている刻印（開いていない枠の予告は入らない）
        if (weaponData != null)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (UniqueEffect e in list) if (e != null) sb.Append(sb.Length > 0 ? "・" : "").Append(global::Engravings.Label(e, weaponData));
            Debug.Log($"刻印 {weaponData.weaponName}：{(sb.Length > 0 ? sb.ToString() : "なし")}　公転 {orbitSpeed:0}/秒　射程 {attackRange:0.0}　間隔 {firingDuration + postFireDuration + chargingDuration:0.00}秒　会心 {criticalRate * 100:0}%");
        }
    }
    protected virtual void OnEngravingsApplied(List<UniqueEffect> list) { }

    // 構え：攻撃しない間、届く距離がゆっくり広がる（上限 effectValue 倍）。ストック：敵がいない間に弾をためる
    void UpdateEngraveIdle()
    {
        if (holdSource != null || engravings == null) return;
        UniqueEffect st = EngraveRuntime.Get(engravings, UniqueEffectType.Stance);
        if (st != null && baseAttackRange > 0f)
        {
            bool idle = currentState == WeaponState.Ready || currentState == WeaponState.Charging;
            if (!idle) stanceSince = Time.time;
            attackRange = baseAttackRange * Mathf.Min(st.effectValue, 1f + 0.1f * (Time.time - stanceSince));
        }
        UniqueEffect sk = EngraveRuntime.Get(engravings, UniqueEffectType.Stock);
        if (sk != null && currentState == WeaponState.Ready && currentTarget == null && stocks < Mathf.RoundToInt(sk.effectValue))
        {
            stockTimer += Time.deltaTime;
            float need = (firingDuration + postFireDuration + chargingDuration) * Mathf.Max(1f, sk.duration);
            if (stockTimer >= need) { stockTimer = 0f; stocks++; SkillFx.Burst(transform.position, 0.2f, 0.8f + 0.2f * stocks, new Color(0.9f, 0.95f, 1f, 0.6f), 0.2f, SkillFx.Glow); }
        }
    }

    private WeaponState currentState = WeaponState.Ready;
    private float stateTimer = 0f;
    // ★ 2026-11-12 投石紐（SlingSpin）：構え（Firing）の進み 0〜1。構えていない時は -1
    protected float FiringProgress01 => currentState == WeaponState.Firing && firingDuration > 0f ? Mathf.Clamp01(stateTimer / firingDuration) : -1f;

    protected float currentAngle = 0f;
    public float CurrentAngle => currentAngle;

    // ★ 2026-10-29 分身の幻影（SplitImageSkill）：元の武器の写し。強さは powerScale 倍、回る向きは orbitDirection（-1 で逆回り）
    [HideInInspector] public bool isPhantom;
    [HideInInspector] public float powerScale = 1f;
    [HideInInspector] public float orbitDirection = 1f;
    protected float currentRadius;

    // ★ カメラの自動ズームなど、外部から現在の公転半径を
    //   読み取りたい場合に使う（読み取り専用）
    public float CurrentRadius => currentRadius;
    float radiusVelocity;
    float radiusAcceleration;
    // 今の変わり方（MoveRadius）：始めの大きさ・速さ・加速と、行き先・かかる時間・経過
    float segStart, segStartVelocity, segStartAcceleration, segTarget = float.NaN, segDuration, segTime;
    // 解放の動き（ばね）：固有の速さ・減衰の強さ。springMode の間は、曲線の代わりにばねで動かす
    bool springMode;
    float springOmega, springZeta;
    const float HermiteMaxV = 0.227f;   // 7次の曲線で、始めの速さ 1 が生む行き過ぎの最大（h1 の最大値）
    // ★ 軌道の半径が変わっている速さ（ユニット/秒）。魔法陣の広がり方の演出に使う
    public float RadiusChangeRate => radiusVelocity;
    // ★ 長押しで目指している半径（魔法陣が、広がる先を先に示すのに使う）
    public float TargetRadius { get; private set; }

    // ★ 長押し中かを決める所。ふだんは画面全体の長押し（HoldInputManager）。
    //   ホーム・装備画面のプレビュー（WeaponPreview）では、プレビューの枠を押している間だけにする
    public System.Func<bool> holdSource;

    // ★ 溜め（0〜1）と、解放の一撃。魔法陣（OrbitRingRenderer）が見た目に使う
    public float Charge01 { get; private set; }
    public float ReleasePower { get; private set; }      // 解放の一撃の強さ（0＝一撃中ではない）
    public event System.Action OnChargeFull;              // 満タンになった瞬間
    public event System.Action<float> OnRelease;          // 解放した瞬間（溜まった量）
    bool wasHolding;
    readonly System.Collections.Generic.HashSet<EnemyController> releaseHits =
        new System.Collections.Generic.HashSet<EnemyController>();
    // ★ 2026-10-28：チュートリアルで説明する前・タップの案内中は、長押しが効かない（近接と遠距離は別々。TutorialGate）
    public bool IsHoldInput => holdSource != null ? holdSource()
        : HoldInputManager.Instance.IsHolding && TutorialGate.HoldAllowed(this is MeleeWeapon);
    // ★ 軌道が変わる時の回転（ApplyRadiusChangeSpin）
    float spinAngle;            // 今の回転のずれ（度）
    float spinGoal;             // 回し終わる角度（1周ごとに360度ずつ足す）
    float spinVelocity;
    float spinWaitTimer = -1f;  // 操作のあとの待ち時間（-1 は待っていない）
    float spinPendingDirection;

    protected GameObject currentTarget;
    // ★ 2026-10-30：カメラが、狙っている敵まで写るように引くため
    public GameObject CurrentTarget => currentTarget;
    protected Transform player;

    // ★ 発射の構え・解き放ちアニメーション用
    // weaponScale（データ由来の元サイズ）に対する倍率として
    // currentScaleMultiplierを毎フレーム乗算する
    private Vector3 baseLocalScale = Vector3.one;

    // ★ 軌道を回る武器の見た目の大きさの倍率（WeaponData.weaponScale に掛ける）。
    //   スマホの画面では小さくて見にくかったので、全体を大きくする。投げた武器の弾もこれに合わせる
    public const float SizeMultiplier = 1.4f;
    private float currentScaleMultiplier = 1f;
    private float targetScaleMultiplier = 1f;

    public WeaponState CurrentState => currentState;

    protected virtual bool InvertHoldRadius => false;
    protected virtual float MinRadius => 0.5f;

    protected virtual void Start()
    {
        currentRadius = defaultRadius;
        TargetRadius = defaultRadius;
        player = transform.parent;
        currentAngle = startAngle;

        // ★ ApplyWeaponDataが既に呼ばれていればそのサイズを、
        //   まだなら現在のlocalScaleを「元サイズ」として記録する
        baseLocalScale = transform.localScale;

        // ★ 属性に応じた色のもやもやパーティクルを付ける
        if (!WeaponLook.On || weaponData == null || WeaponArt.For(weaponData.name) == WeaponArt.Kind.None) AttachElementParticle();   // ★ 2026-12-27 コードで描く武器には、光る丸い粒を付けない

        // ★ 茶色い地面の上でも見分けやすいよう、白っぽい縁取りと足元の暗いかげを付ける
        if (GetComponent<WeaponOutline>() == null)
            gameObject.AddComponent<WeaponOutline>();
        bool drawn = WeaponLook.Attach(this);   // ★ 2026-12-27 敵と同じドットで描く武器（弦も自分で描く）
        if (!drawn && weaponData != null && weaponData.bowString && GetComponentInChildren<BowString>() == null)
            BowString.Attach(GetComponent<SpriteRenderer>(), () => RangedWind, BowString.ColorFor(weaponData), BowString.EndsFor(weaponData)).arrow = () => weaponData != null && (chargePose > 0f || (weaponData.motionStyle == WeaponMotionStyle.HunterBow && RangedWind > 0.15f)) ? weaponData.projectileSprite : null;   // ★ 2026-12-08 弦をコードで描く

        // ★ 長押しを離した時に当たる所を見せる（プレイヤーに1つ）
        if (holdSource == null && player != null && player.GetComponent<ReleaseRangePreview>() == null && player.CompareTag("Player"))
            player.gameObject.AddComponent<ReleaseRangePreview>();

        // ★ 溜め（光が集まって大きくなる・満タンで金色に光る）と、溜められない時間（オーバーヒート：赤く熱を持ち、湯気）（2026-10-23）
        //   2026-10-29：近接にも付けた（遠距離と同じ見た目。前の近接の待ちの見た目 MeleeRecoverFx はやめた）
        if (holdSource == null && GetComponent<WeaponChargeFx>() == null)
            gameObject.AddComponent<WeaponChargeFx>().weapon = this;
        // ★ 2026-11-18 薙ぎ払いの見た目（通った所の帯・残像・風の筋）
        if (holdSource == null && GetComponent<ReleaseSweepFx>() == null)
            gameObject.AddComponent<ReleaseSweepFx>().weapon = this;

        // ★ 軌道上の魔法陣リング。ゴーストパスと役割が重なるので、リングがある時はパスを出さない
        if (enableOrbitRing && player != null)
            OrbitRingRenderer.Attach(this, player, GetElementBaseColor());
        else if (enableOrbitGhostTrail)
            AttachOrbitGhostTrail();

        // ★ ホバリングは武器ごとに位相をずらして、揃って上下しないようにする
        hoverPhase = Random.value * Mathf.PI * 2f;

        // ★ プレイヤーの被弾を受け取ってブレる
        ownerPlayer = player != null ? player.GetComponent<PlayerController>() : null;
        if (ownerPlayer != null)
            ownerPlayer.OnDamaged += OnOwnerDamaged;
    }

    void OnDisable()
    {
        if (holdSource == null) Haptics.SetHold(false);   // 武器が止められた時（倒れる演出など）も震えを止める
    }

    protected virtual void OnDestroy()
    {
        if (holdSource == null) Haptics.SetHold(false);   // 震え続けたまま画面が変わらないように
        if (ownerPlayer != null)
            ownerPlayer.OnDamaged -= OnOwnerDamaged;
    }

    void OnOwnerDamaged()
    {
        Shake();
    }

    // ─── 外部から呼べる演出フック ───
    // 公転を一時的に加速させる（攻撃時など）。間隔は崩れない
    public void KickOrbit(float strength)
    {
        orbitLeadVelocity += strength;
    }

    // 武器をブレさせる（被弾時など）
    public void Shake()
    {
        shakeTimer = hitShakeDuration;
    }

    void Update()
    {
        HandleRadius();
        UpdateChargePose();
        UpdateHoldHaptics();

        // ★ 軌道上の「本来の位置（角度）」は攻撃中も進め続ける。
        // こうしないと、攻撃にかかった時間の分だけ武器ごとに
        // 角度がズレていき、繰り返すうちに間隔が崩れて重なってしまう。
        bool frozen = WeaponsFrozen;   // ★ 2026-11-16 3章 §0：武器が止まる（回るのも攻撃も）
        if (!frozen) AdvanceOrbitAngle();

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
        if (!frozen) UpdateState();
        UpdateReleaseReadyMark();

        // ★ 発射の構え・解き放ちスケール演出
        UpdateFireScaleAnimation();

        // ★ 向き：待機中は外側固定、攻撃時は敵の方へ（OFFなら旧来のくるくる回転）
        if (faceOutwardWhenIdle)
            UpdateFacing();
        else
            UpdateIdleSpin();

        // ★ 遠距離武器の攻撃の動き（引き絞る・投げる・念じる・反動）
        if (!InvertHoldRadius) ApplyRangedPose();

        // ★ 長押しで軌道が変わる間は、武器をその場で素早く回す
        ApplyRadiusChangeSpin();
        ApplyReleaseSwing();   // ★ 2026-11-21 薙ぎ払いの間は、回る代わりに武器を振る
        ApplyKneel();

        if (shakeTimer > 0f) shakeTimer -= Time.deltaTime;
    }

    // ━━━ 攻撃の動き（共通）━━━
    // 向きは facingAngle に持ち、動きのずれ（poseAngle）は表示の時だけ足す（ずれが向きに溜まらないように）
    protected float facingAngle;
    protected bool facingInitialized;
    float lastReleaseTime = -10f;
    public float SinceShot => Time.time - lastReleaseTime;   // ★ 2026-12-27 投石紐・投石器の受けが空になる（WeaponLook）

    protected Vector3 BaseLocalScale => baseLocalScale;

    // 近接・遠距離それぞれ、新しい動きを使うか（Legacy なら以前の拡大・縮小）
    protected bool UsesMeleeMotion => weaponData != null && weaponData.meleeMotion != MeleeMotion.Legacy;
    protected bool UsesRangedMotion => weaponData != null && weaponData.rangedMotion != RangedMotion.Legacy;

    // 武器の絵の「長い方」を dir の向きに合わせる角度（突き・振り抜きで使う）
    //   縦長の絵は上が先端、横長の絵は右が先端とみなす。正方形に近い絵は spriteAngleOffset を使う
    protected float MotionAngle(Vector2 dir)
    {
        float theta = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            Vector2 size = sr.sprite.bounds.size;
            // ★ 2026-11-13 1.6 → 1.3：草刈り鎌（40×64）が境界で外れ、刃が向かないまま振っていた
            if (size.y > size.x * 1.3f) return theta - 90f;
            if (size.x > size.y * 1.3f) return theta;
        }
        return theta + spriteAngleOffset;
    }

    // 動きの中で向きを直接決める（向きの記録も合わせる）
    protected void SetMotionRotation(float angle)
    {
        facingAngle = angle;
        facingInitialized = true;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

    // ★ 2026-12-08 今の構えの深さ（0〜1。弓の弦を引く BowString が見る）と、撃った回数（手引書の左右交互）
    public float RangedWind { get; private set; }
    protected int shotCounterForPose;

    // 遠距離：構え → 予告 → 一撃 → 戻る（RangedPose。敵の武器と共通）。位置・向き・大きさを少しずらす
    // ★ 2026-12-08（2）構えを少し長く、軌道から滑らかに入り、武器ごとの分かりやすい予告を見せる。槍・銛は長い方を狙いへ向ける
    MagicCircleFx poseCircle;
    bool posePeakDone, poseStarDone;
    // ━━━ ★ 2026-12-26 溜め撃ちの構え ━━━
    //   溜め：その場で 1 回転して相手の方を向き、ふだんの構え（RangedPose。武器ごと）を、溜まるのに合わせてゆっくり深く取る。満タンで震えてこらえる
    //   放つ：振り抜いた形から、反動で大きく後ろへ跳ね、1 回転して軌道へ戻る
    public bool ChargePosed => IsPlayerBattleWeapon && !InvertHoldRadius && UsesRangedMotion && weaponType != WeaponType.Defense;
    float chargePose, chargeDepth, releaseShotAt = -10f;
    const float ShotStay = 0.7f;
    Vector3 releaseShotFrom; Vector2 releaseShotAim;   // 撃った場所（自機から）と、撃った向き
    GameObject chargeTarget;
    public GameObject ChargeTarget => chargeTarget;
    public bool IsChargeAiming => ChargePosed && IsHoldInput && Charge01 > 0f && OnOrbit && !IsOverheated;

    void UpdateChargePose()
    {
        if (!ChargePosed) return;
        bool on = IsChargeAiming;
        if (on) { chargeTarget = ReleaseShotTarget(); chargeDepth = Charge01; }
        chargePose = Mathf.MoveTowards(chargePose, on ? 1f : 0f, Time.deltaTime / 0.18f);
    }

    bool ApplyChargePose()
    {
        if (chargePose <= 0f || !OnOrbit) return false;
        Vector2 aim = chargeTarget != null ? (Vector2)(chargeTarget.transform.position - transform.position) : (Vector2)(transform.position - player.position);
        aim = aim.sqrMagnitude < 0.0001f ? Vector2.up : aim.normalized;
        float alt = (shotCounterForPose % 2 == 0) ? 1f : -1f, c = chargeDepth;
        RangedPoseValue pose = RangedPose.Windup(weaponData, aim, alt, c * 0.91f, 1f, Time.time, out float alongK, out float spin, out _);
        if (spin == 0f) spin = -orbitDirection * 360f * (1f - Mathf.SmoothStep(0f, 1f, c / 0.5f));
        transform.position += (Vector3)(pose.offset * (chargePose * (1f + 1.2f * c)));
        if (faceOutwardWhenIdle && facingInitialized)
        {
            float a = alongK > 0f ? Mathf.LerpAngle(facingAngle, MotionAngle(aim), alongK * chargePose) : facingAngle;
            transform.rotation = Quaternion.Euler(0f, 0f, a + pose.angle * chargePose + spin);
        }
        if (!enableFireSquash) transform.localScale = baseLocalScale * (1f + (pose.scale + 0.12f * c) * chargePose);
        RangedWind = chargePose * c;
        return true;
    }

    // 放った瞬間：武器の前へ抜ける光の筋と、弾ける輪
    void ReleaseShotFx(Vector2 aim)
    {
        Vector3 at = transform.position;
        Color gold = new Color(1f, 0.81f, 0.33f, 1f);
        SkillFx.Burst(at, 0.3f, 1.9f, SkillFx.A(gold, 0.9f), 0.24f, SkillFx.Ring);
        SkillFx.Burst(at, 1.3f, 0.3f, SkillFx.A(Color.white, 0.9f), 0.1f, SkillFx.Glow);
        for (int i = -2; i <= 2; i++)
        {
            Vector3 d = Quaternion.Euler(0f, 0f, i * 13f) * aim;
            SkillFx.Beam(at + d * 0.3f, at + d * (1.9f - Mathf.Abs(i) * 0.4f), SkillFx.A(i == 0 ? Color.white : gold, 0.9f), 0.16f, i == 0 ? 0.1f : 0.06f);
        }
    }

    float? steadyAngle;
    void ApplyRangedPose()
    {
        if (!UsesRangedMotion || player == null) return;
        if (Time.time - lastReleaseTime >= RangedPose.RecoverTime && ApplyChargePose()) return;

        Vector2 aim = currentTarget != null
            ? (Vector2)(currentTarget.transform.position - transform.position)
            : (Vector2)(transform.position - player.position);
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.up;
        aim.Normalize();

        bool firing = currentState == WeaponState.Firing && firingDuration > 0f;
        float alt = (shotCounterForPose % 2 == 0) ? 1f : -1f;
        float alongK, spin = 0f;
        RangedPoseValue pose;
        if (firing)
        {
            pose = RangedPose.Windup(weaponData, aim, alt, stateTimer, firingDuration, Time.time, out alongK, out spin, out float hold);
            RangedWind = Mathf.Clamp01(stateTimer / Mathf.Max(0.01f, firingDuration - RangedPose.StrikeTime));
            if (!posePeakDone && hold >= 0.8f) { posePeakDone = true; RangedPose.PeakCue(weaponData, transform.position); }
            if (!poseStarDone && hold >= RangedPose.StarCueHold) { poseStarDone = true; RangedPose.StarCue(weaponData, transform.position, aim, false); }   // ★ 2026-12-15 星穿ちの長弓
        }
        else
        {
            // 撃った後は、手引書の左右は「今撃った方」（撃った時に数が進むので戻して使う）
            pose = RangedPose.Recover(weaponData, aim, -alt, Time.time - lastReleaseTime, out alongK);
            RangedWind = 0f;
            float since = Time.time - releaseShotAt;
            if (since < ShotStay)   // ★ 溜め撃ちの後：撃った場所に踏みとどまって大きく後ろへ跳ね、それから 1 回転して軌道へ戻る
            {
                float go = Mathf.SmoothStep(0f, 1f, (since - 0.3f) / (ShotStay - 0.3f));
                Vector2 held = (Vector2)(player.position + releaseShotFrom - transform.position);
                float back = since < 0.07f ? since / 0.07f : 1f - Mathf.SmoothStep(0f, 1f, (since - 0.07f) / 0.35f);
                pose.offset += held * (1f - go) - releaseShotAim * (0.6f * back);
                spin = orbitDirection * 360f * go;
            }
        }

        transform.position += (Vector3)pose.offset;
        if (faceOutwardWhenIdle && facingInitialized)
        {
            float baseAngle = alongK > 0f ? Mathf.LerpAngle(facingAngle, MotionAngle(aim), alongK) : facingAngle;
            float still = SteadyAim;   // ★ 2026-12-27 狩猟弓：弓の背を狙いへ向ける（弦の側が手前）
            if (still > 0f)
            {
                if (firing || steadyAngle == null) steadyAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + 180f;
                baseAngle = Mathf.LerpAngle(facingAngle, steadyAngle.Value, still);
            }
            else steadyAngle = null;
            transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + pose.angle + spin);
        }
        if (!enableFireSquash)
            transform.localScale = baseLocalScale * (1f + pose.scale);
    }

    // 構え始め・放った時の飾り（手引書の魔法陣など）
    void RangedCueOnState(WeaponState newState)
    {
        if (!UsesRangedMotion || InvertHoldRadius) return;
        if (newState == WeaponState.Firing)
        {
            posePeakDone = false; poseStarDone = false;
            if (poseCircle != null) RangedPose.ReleaseCue(poseCircle);
            poseCircle = RangedPose.BeginCue(weaponData, transform, firingDuration, false);
        }
        else
        {
            RangedPose.FireCue(transform);   // ★ 2026-12-15 咲き種の魔導書：つぼみが弾ける
        }
        if (newState != WeaponState.Firing && poseCircle != null)
        {
            RangedPose.ReleaseCue(poseCircle);
            poseCircle = null;
        }
    }

    // ─── 軌道が変わる時の回転 ───
    // 長押し・解除のあと radiusChangeSpinDelay 秒、操作が続かなければ radiusChangeSpinTurns 周回す。
    // 回転は、回し終わる角度（spinGoal）へなめらかに追いかけるだけなので、途中で次の回転が来ても飛ばずにつながる。
    // 向き（facingAngle）は毎フレーム決め直しているので、表示の向きに足すだけでずれは溜まらない。
    void ApplyRadiusChangeSpin()
    {
        if (radiusChangeSpinTurns <= 0 || !faceOutwardWhenIdle) return;

        // 操作が落ち着いたら、回し始める（行き先とほぼ同じ半径なら回さない）
        if (spinWaitTimer >= 0f)
        {
            spinWaitTimer += Time.deltaTime;
            if (spinWaitTimer >= radiusChangeSpinDelay)
            {
                spinWaitTimer = -1f;
                // ★ 2026-11-21 薙ぎ払いの間は回さない（振る動きで見せる。ApplyReleaseSwing）
                if (Mathf.Abs(TargetRadius - currentRadius) > 0.05f && !SweepsAround && !ChargePosed)   // ★ 2026-12-26 薙ぎ払う武器は、溜めに合わせて回す（ApplyReleaseSwing）
                    spinGoal += spinPendingDirection * 360f * radiusChangeSpinTurns;
            }
        }

        // 回し終わる角度へ、軌道の切り替えと同じくらいの時間で追いかける
        if (Time.deltaTime > 0f)   // 時間が止まっている間は動かさない（SmoothDamp が NaN になる）
            spinAngle = Mathf.SmoothDamp(spinAngle, spinGoal, ref spinVelocity, Mathf.Max(0.08f, radiusChangeTime * (1f + radiusEaseExtra) * 0.4f));
        if (Mathf.Abs(spinGoal - spinAngle) < 0.5f)
        {
            // 回り終わった：元の向き（360度の倍数）に戻して、数を小さくしておく
            spinAngle = 0f;
            spinGoal = 0f;
            spinVelocity = 0f;
            return;
        }

        if (currentState != WeaponState.Ready && currentState != WeaponState.Charging) return;   // 攻撃中は回さない
        transform.rotation *= Quaternion.Euler(0f, 0f, spinAngle);
    }

    // ─── 溜めと薙ぎ払いの、武器の回転（2026-12-26。2026-11-21 の「振る」から作り直し）───
    //   溜め：溜まるのに合わせて、武器が回る向きと逆へ 1 回転して巻き上がり、刃を後ろへ引いた所で止まる。満タンの間は小さく震える。
    //   薙ぎ払い：引いた刃が前へほどけて、武器そのものが 1 回転しながら、軌道を回って敵にぶつかる。
    //   途中で離した・押し直した時は、今の向きからなめらかにつなぐ（swingCarry）。見た目だけ（当たりは変えない）
    const float WindBack = 460f;   // 1 回転 ＋ 後ろへ引く 100 度
    float swingShown, swingCarry, swingFrom, swingTo;
    int swingPhase;                // 0＝ふだん 1＝溜め 2＝薙ぎ払い
    public bool IsReleaseSwinging => swingPhase == 2;

    void ApplyReleaseSwing()
    {
        if (player == null || !SweepsAround || !faceOutwardWhenIdle) return;
        int phase = ReleasePower > 0f ? 2 : Charge01 > 0f && IsHoldInput ? 1 : 0;
        if (phase == 2 && swingPhase != 2)
        {
            swingFrom = Mathf.Repeat(swingShown, 360f) - 360f;                  // 今の向き（-360〜0）から、前へ
            swingTo = ReleasePower >= 1f || swingFrom > -60f ? 360f : 0f;
        }
        float target = 0f;
        if (phase == 1)
        {
            target = -WindBack * Mathf.SmoothStep(0f, 1f, Charge01);
            if (Charge01 >= 1f) target += Mathf.Sin(Time.time * 55f) * 3f;
        }
        else if (phase == 2) target = Mathf.Lerp(swingFrom, swingTo, sweepTotal > 0f ? swept / sweepTotal : 1f);
        if (phase != swingPhase) swingCarry = Mathf.DeltaAngle(target, swingShown);
        swingPhase = phase;
        swingCarry = Mathf.MoveTowards(swingCarry, 0f, 900f * Time.deltaTime);
        swingShown = target + swingCarry;
        if (OnOrbit && facingInitialized && swingShown != 0f)   // 突進・帰還の間は MeleeWeapon が向きを決める
            transform.rotation = Quaternion.Euler(0f, 0f, facingAngle + orbitDirection * swingShown);
    }

    // ━━━ ★ 2026-12-26 薙ぎ払い：溜めた分だけ、自機の周りを回る（満タンで一周）━━━
    //   離した所から、回る向きへ 360 度 × 溜まった量。届く距離（ReleaseReach）の内側で、武器が通った角度の敵に 1 回ずつ当たる。
    //   以前は、軌道が元へ戻る短い間に武器の近くにいた敵だけに当たり（円の約 1/3）、どこに当たるか分かりにくかった。
    //   当たり（ReleaseSweep）・足元の印と輪（ReleaseRangePreview）・チュートリアルは、同じ CollectSweep で決める
    public bool SweepsAround => InvertHoldRadius && !BlockOnly;
    bool OnOrbit => currentState == WeaponState.Ready || currentState == WeaponState.Charging;
    // 一周にかかる時間：軽い武器は速く、重い武器は重く
    float SweepSeconds => Mathf.Clamp(0.3f + 0.4f * radiusChangeTime, 0.3f, 0.65f);
    float sweepTotal, swept, sweepT, sweepWait, sweepStart;
    float orbitOwed;     // 薙ぎ払いで崩れた武器どうしの間隔を、後で戻す分（度）
    float circleBlend;   // 溜め・薙ぎ払いの間は、楕円の軌道も真円にする（輪どうしが交わらないように）
    readonly List<EnemyController> sweepFound = new List<EnemyController>();
    static readonly Collider2D[] sweepOverlap = new Collider2D[64];

    // ★ 2026-12-26 軌道の上の場所（奪った武器が飛んでくる先。WeaponSlotManager.JoinPoint）
    public Vector3 OrbitPoint(float angleDeg, float radius) =>
        (player != null ? player.position : transform.position) + (Vector3)CalculateOrbitOffset(angleDeg, radius);

    // 今の武器の、自機から見た角度（輪の溜まり始め・薙ぎ払いの始まり）
    public float SweepAngle
    {
        get { Vector2 o = CalculateOrbitOffset(currentAngle + orbitLead, 1f); return Mathf.Atan2(o.y, o.x) * Mathf.Rad2Deg; }
    }
    public float OrbitDirection => orbitDirection;
    public float ChargeSeconds => ChargeDuration;

    void BeginSweep()
    {
        sweepTotal = 360f * Charge01;
        swept = sweepT = sweepWait = 0f;
        sweepStart = SweepAngle;
        orbitOwed += 360f;
    }

    void AdvanceSweep(float normalStep)
    {
        if (!OnOrbit)   // 攻撃から戻る途中で離した：軌道に戻ってから薙ぎ払う（待ちすぎたらやめる）
        {
            currentAngle += normalStep * orbitDirection;
            sweepStart = SweepAngle;
            sweepWait += Time.deltaTime;
            if (sweepWait > 1.2f) sweepT = 1f;
            return;
        }
        sweepT = Mathf.Min(1f, sweepT + Time.deltaTime / SweepSeconds);
        float now = sweepTotal * (1f - (1f - sweepT) * (1f - sweepT));   // 一気に出て、最後はゆるむ
        currentAngle += (now - swept) * orbitDirection;
        orbitOwed += normalStep - (now - swept);
        swept = now;
        ReleaseSweep();
    }

    // fromDeg から、回る向きへ length 度の間に体が入っている、届く距離の敵
    public void CollectSweep(float fromDeg, float length, List<EnemyController> result, float margin = 0f)
    {
        result.Clear();
        if (player == null) return;
        int count = Physics2D.OverlapCircleNonAlloc(player.position, ReleaseReach + margin, sweepOverlap);
        for (int i = 0; i < count; i++)
        {
            EnemyController enemy = sweepOverlap[i].GetComponentInParent<EnemyController>();
            if (enemy == null || result.Contains(enemy)) continue;
            Vector2 d = enemy.transform.position - player.position;
            float half = Mathf.Atan2(0.3f, Mathf.Max(0.3f, d.magnitude)) * Mathf.Rad2Deg;   // 体の幅の分
            float a = Mathf.Repeat((Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - fromDeg) * orbitDirection + half, 360f);
            if (ReleasePower >= 1f && ChargeHit.Active && enemy.bossMove != null && enemy.bossMove.Rushing) length = 360f;   // ★ 2026-12-27 回っている刃の中へ踏み込んで来た：もう通り過ぎた向きでも当たる
            if (length >= 359.9f || a <= length + half * 2f) result.Add(enemy);
        }
    }
    // 今離したら当たる敵
    public void CollectSweepNow(List<EnemyController> result, float margin = 0f) => CollectSweep(SweepAngle, 360f * Charge01, result, margin);

    // ─── 向きの制御 ───
    // Ready / Charging（軌道上で待機・充填中）：プレイヤーから離れる向き（外側）
    // Firing / Preparing（構え中）：狙っている敵の方
    // PostFire（撃った後）：少しだけ撃った向きを保ち、外側へ戻る
    // 近接武器の突進・帰還中：MeleeWeapon の FaceDirection に任せる
    void UpdateFacing()
    {
        if (player == null) return;

        Vector2 dir;
        switch (currentState)
        {
            case WeaponState.Ready:
            case WeaponState.Charging:
                dir = transform.position - player.position;
                if (chargePose > 0f && chargeTarget != null) dir = chargeTarget.transform.position - transform.position;   // ★ 溜めている間は、撃つ相手の方を向く
                break;

            case WeaponState.Firing:
            case WeaponState.Preparing:
                // 近接武器（InvertHoldRadius）は突進中に自分で向きを決める
                if (InvertHoldRadius || currentTarget == null) return;
                dir = currentTarget.transform.position - transform.position;
                break;

            case WeaponState.PostFire:
                // 近接武器は帰還中に自分で向きを決める。
                // それ以外は撃った向きを少しだけ保ってから、外側へ戻す
                if (InvertHoldRadius || stateTimer < attackFacingHold) return;
                dir = transform.position - player.position;
                break;

            default:
                return;
        }

        if (dir.sqrMagnitude < 0.0001f) return;

        float target = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + spriteAngleOffset;
        float current = facingInitialized ? facingAngle : transform.eulerAngles.z;
        facingAngle = ReleasePower > 0f && SweepsAround ? target : Mathf.MoveTowardsAngle(current, target, turnSpeed * Time.deltaTime);   // 薙ぎ払いは速いので、遅れずに外を向く
        facingInitialized = true;
        transform.rotation = Quaternion.Euler(0f, 0f, facingAngle);
    }

    // ★ 2026-10-31 この武器だけ少しの間鈍る（敵の地割れに触れている間。回る速さと攻撃の間隔）
    float hinderUntil, hinderRate = 1f;
    public void Hinder(float rate, float seconds)
    {
        hinderRate = Mathf.Clamp(rate, 0.1f, 1f);
        hinderUntil = Mathf.Max(hinderUntil, Time.time + seconds);
    }
    float HinderRate => Time.time < hinderUntil ? hinderRate : 1f;

    // ━━━ ★ 2026-11-16 3章 §0-7：武器が止まる・溜めを消す（プレイヤーの武器だけ。ホームのプレビュー・敵の武器には効かない）━━━
    float frozenUntil;
    static float playerFrozenUntil;
    bool IsPlayerBattleWeapon => holdSource == null && ownerPlayer != null;
    // この武器が止まっているか（1 本だけ：鉄壁の敵版ではじかれた／全部：王の玉座・王の咆哮）
    public bool WeaponsFrozen => IsPlayerBattleWeapon && (Time.time < frozenUntil || Time.time < playerFrozenUntil);
    public static bool PlayerWeaponsFrozen => Time.time < playerFrozenUntil;
    // この 1 本を止める
    public void Freeze(float seconds) { if (IsPlayerBattleWeapon) frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds); }
    // プレイヤーの武器を全部止める／解く
    public static void FreezePlayerWeapons(float seconds) => playerFrozenUntil = Mathf.Max(playerFrozenUntil, Time.time + seconds);
    public static void UnfreezePlayerWeapons() => playerFrozenUntil = 0f;
    // ━━━ ★ 2026-11-16 3章 §10 王の玉座・王の咆哮：武器が決まった所に降りて、刃を下に向けて控える（止めるのは Freeze の方。ここは位置と向きだけ）━━━
    Vector3 kneelOffset; bool kneeling; float kneelBlend;
    public bool Kneeling => kneeling;
    // spot：控える所（ワールド）。null なら今いる所でひざまずく
    public void Kneel(Vector3? spot = null)
    {
        if (!IsPlayerBattleWeapon || player == null) return;
        kneelOffset = (spot ?? transform.position) - player.position;
        kneeling = true;
    }
    public void Rise() { kneeling = false; }
    void ApplyKneel()
    {
        if (!kneeling && kneelBlend <= 0f) return;
        if (player == null) { kneeling = false; kneelBlend = 0f; return; }
        kneelBlend = Mathf.MoveTowards(kneelBlend, kneeling ? 1f : 0f, Time.deltaTime / 0.3f);
        float k = kneelBlend * kneelBlend * (3f - 2f * kneelBlend);
        transform.position = Vector3.Lerp(transform.position, player.position + kneelOffset, k);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(transform.eulerAngles.z, MotionAngle(Vector2.down), k));
    }
    // 溜めを消す：この武器の溜めを 0 に戻す（押し続けていれば、また 0 から溜まる）
    public void ClearCharge() { Charge01 = 0f; }
    // プレイヤーの武器の溜めを全部消す。消した武器を out に入れる（見た目用）。1 本でも溜まっていたら true
    public static bool ClearPlayerCharge(List<WeaponBase> cleared = null)
    {
        PlayerController pc = PlayerController.Current;
        if (pc == null) return false;
        bool any = false;
        pc.GetComponentsInChildren(weaponBuffer);
        foreach (WeaponBase w in weaponBuffer)
        {
            if (w == null || !w.enabled || !w.IsPlayerBattleWeapon || w.Charge01 <= 0f) continue;
            w.ClearCharge();
            any = true;
            if (cleared != null) cleared.Add(w);
        }
        return any;
    }
    public bool Hindered => Time.time < hinderUntil;
    public void ClearHinder() => hinderUntil = 0f;   // ★ 2026-12-15 朝露の祈り

    void UpdateState()
    {
        // ★ 2026-11-02 反動砲：プレイヤーの守りの武器が止まる
        if (weaponType == WeaponType.Defense && holdSource == null && Chapter4Field.PlayerDefenseStunned) return;
        // ★ 2026-11-14 羽隠れ：隠れている間は自分の武器も攻撃しない（§4-9 のリスク）
        if (ownerPlayer != null && SkillStatus.PlayerHidden && currentState == WeaponState.Ready) return;
        stateTimer += Time.deltaTime * SkillStatus.Speed(ownerPlayer) * HinderRate * HasteMul; // ★ スキルの速さ（号令・遠吠えのすくみ など）・地割れで鈍る・血の加速
        UpdateEngraveIdle();   // ★ 2026-11-12 構え・ストック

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
        // ★ 2026-11-05 近接武器は、長押しで手元に集めている間は普通の攻撃をしない（離した時の薙ぎ払いだけ）。
        //   「集める＝力を溜める」を見せるため。遠距離は溜め中も普通の弾を撃つ（射程の短い武器の個性）
        //   ★ 2026-11-12 投石紐（idleChargeMax）は遠距離でも、長押しの間は撃たない（待って溜める武器なので、長押しで溜められる）
        if (HoldWait) return;
        if (ReleasePower > 0f && SweepsAround) return;   // ★ 2026-12-26 薙ぎ払いが回り切るまで、ふだんの攻撃に移らない（途中で止まっていた）
        // ★ 2026-11-18 0 章③の溜め撃ちの案内の間は、遠距離武器は普通の弾を撃たない（溜め撃ちだけ）
        if (TutorialGate.RangedNormalLocked && holdSource == null && HasPlayerHold && !IsMeleeOrbit && weaponType != WeaponType.Defense) return;
        currentTarget = FindNearestEnemy();
        if (currentTarget != null)
        {
            // ★ 2026-11-12 ストック：ため途中なら、その割合だけ次の発射が早い
            if (stockTimer > 0f && EngraveOn(UniqueEffectType.Stock))
            {
                float need = (firingDuration + postFireDuration + chargingDuration) * Mathf.Max(1f, EngraveRuntime.Duration(engravings, UniqueEffectType.Stock, 1.5f));
                extraChargingTime = Mathf.Min(extraChargingTime, -(postFireDuration + chargingDuration) * Mathf.Clamp01(stockTimer / need));
                stockTimer = 0f;
            }
            EnterFiring();
        }
    }

    bool HoldWait => HasPlayerHold && IsHoldInput && (InvertHoldRadius || (ChargePosed && Charge01 > 0f) || (weaponData != null && weaponData.idleChargeMax > 1f));

    void UpdateFiring()
    {
        if (InvertHoldRadius) return;

        // ★ 2026-12-27 押したら、撃ちかけの弾はやめて、すぐ溜めに入る
        if (ChargePosed && HoldWait) { ChangeState(WeaponState.Ready); return; }

        if (stateTimer >= firingDuration)
        {
            ExecuteAttack();
            ChangeState(WeaponState.PostFire);
        }
    }

    void UpdatePostFire()  { OnPostAttackUpdate(); }

    void UpdateCharging()
    {
        // ★ 2026-12-27 満タンまで溜めたら、撃ち直しの待ちは終わり（金になるのが遅れて、構えに間に合わなかった）。溜め撃ちの後の休みは、そのまま待つ
        if (ChargePosed && HoldWait && Charge01 >= 1f && !IsOverheated) { ChangeState(WeaponState.Ready); return; }
        if (stateTimer >= chargingDuration + extraChargingTime)
        {
            extraChargingTime = 0f;
            if (HoldWait) { ChangeState(WeaponState.Ready); return; }   // ★ 2026-11-12 投石紐は長押しの間は撃たない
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
        ApplyAttackSprite(newState);
        RangedCueOnState(newState);   // ★ 2026-12-08（2）手引書の魔法陣
        GameLog.Verbose($"{gameObject.name} → {newState}");
    }

    // ★ 2026-11-08 作り直しの絵：攻撃している間（構え・発射・直後）だけ attackSprite に差し替える
    void ApplyAttackSprite(WeaponState state)
    {
        if (weaponData == null || weaponData.attackSprite == null) return;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        bool attacking = state == WeaponState.Preparing || state == WeaponState.Firing || state == WeaponState.PostFire;
        Sprite want = attacking ? weaponData.attackSprite : weaponData.weaponSprite;
        // ★ 2026-12-08 手引書：開く・閉じる時はページが舞う絵、撃つたびに真ん中のページがめくれる絵を一瞬はさむ
        Sprite[] pages = weaponData.pageFrames;
        if (pages != null && pages.Length >= 2 && pages[0] != null && pages[1] != null && want != null)
        {
            if (state == WeaponState.Firing) { PageFlip.Show(sr, pages[1], want, 0.09f); return; }
            Sprite going = PageFlip.Pending(sr) ?? sr.sprite;
            if (going != want) { PageFlip.Show(sr, pages[0], want, 0.07f); return; }
            return;
        }
        if (want != null && sr.sprite != want) sr.sprite = want;
    }

    // ━━━ 2026-11-09 魔導手甲：殴るたびに全武器の公転が速くなる（しばらく当てないと戻る）━━━
    static float orbitBoost, orbitBoostUntil;
    public static float OrbitBoost => Time.time < orbitBoostUntil ? orbitBoost : 0f;
    public static void AddOrbitBoost(float amount, float max)
    {
        orbitBoost = Mathf.Min(max, OrbitBoost + amount);
        orbitBoostUntil = Time.time + 2f;
    }

    // ━━━ 2026-10-30 総掛かりの号令：射程・攻撃の間隔に関係なく、いま1回攻撃する ━━━
    public bool IsMeleeWeapon => this is MeleeWeapon;

    // 1回の攻撃のダメージ（ExecuteAttack と同じ計算。解放の一撃の倍率は入れない）
    public float AllOutDamage(out bool critical)
    {
        if (ownerPlayer == null && player != null) ownerPlayer = player.GetComponent<PlayerController>();
        float total = ownerPlayer != null ? ownerPlayer.TotalAttackPower : attackPower;
        float damage = total * attackReferenceRate * SkillStatus.Power(ownerPlayer);
        critical = Random.value < criticalRate + SkillStatus.Crit(ownerPlayer);
        if (critical) damage *= criticalMultiplier;
        return damage * powerScale * WarBanner.PlayerBoost(transform.position);
    }

    // 遠距離：target へいま撃つ（弾は射程の外まで飛ぶ）
    //   ★ 2026-11-16 3章 §11：comet＝弾を金の彗星にする（当たりの手応えは AllOutChargeSkill）。pierce＝もう何体貫くか（Lv3 突き抜け）。last＝最後の 1 撃
    protected bool allOutShot, allOutLast;
    protected int allOutPierce;
    public void AllOutFire(GameObject target, float multiplier, bool comet = false, int pierce = 0, bool last = false)
    {
        if (target == null) return;
        float keep = attackDamageMultiplier;
        attackDamageMultiplier = keep * multiplier;
        currentTarget = target;
        allOutShot = comet; allOutPierce = pierce; allOutLast = last;
        ExecuteAttack();
        allOutShot = false; allOutPierce = 0; allOutLast = false;
        attackDamageMultiplier = keep;
        ChangeState(WeaponState.PostFire);
    }

    // 近接：飛んでいって斬った後、次の攻撃までの待ちから始める
    public void AllOutRest() => ChangeState(WeaponState.PostFire);

    protected void ExecuteAttack()
    {
        if (currentTarget == null)
            currentTarget = FindNearestEnemy();
        if (currentTarget == null) return;

        if (ownerPlayer == null && player != null) ownerPlayer = player.GetComponent<PlayerController>();
        PlayerController playerCtrl = ownerPlayer;   // ★ 2026-10-26 攻撃のたびに FindObjectOfType していた
        float totalPlayerPower = playerCtrl != null
            ? playerCtrl.TotalAttackPower : attackPower;

        float damage = totalPlayerPower * attackReferenceRate;   // ★ 攻撃力（武器の基礎攻撃力の合計を含む）× 参照率
        damage *= SkillStatus.Power(playerCtrl); // ★ スキルの強化（号令・荒熊の怒り）

        bool isCritical = Random.value < criticalRate + SkillStatus.Crit(playerCtrl);   // ★ 鷹の目
        if (isCritical)
        {
            damage *= criticalMultiplier;
            GameLog.Verbose("クリティカル！");
        }
        // ★ 2026-11-02 8章：体で撃つ（最大HP×割合を足す）・返す拳（受けたダメージを足す）
        if (weaponData != null && playerCtrl != null && holdSource == null)
        {
            if (weaponData.paidHpPowerRate > 0f) damage += Chapter10Field.PaidBonus(playerCtrl, weaponData, this);   // ★ 10章
            if (weaponData.hpPowerRate > 0f) damage += playerCtrl.MaxHP * weaponData.hpPowerRate;
            if (weaponData.counterRate > 0f) damage += Chapter8Field.ConsumeStored(playerCtrl) * weaponData.counterRate;
            // ★ 2026-11-09 血祷の聖槍：自分のHPが満タンに近いほど強い（満タンで fullHpPower、半分で1倍、0で lowHpPower）
            if (weaponData.fullHpPower > 0f)
            {
                float r = playerCtrl.HPRatio;
                damage *= r >= 0.5f ? Mathf.Lerp(1f, weaponData.fullHpPower, (r - 0.5f) * 2f) : Mathf.Lerp(weaponData.lowHpPower, 1f, r * 2f);
            }
        }
        // ★ 2026-11-02 5章：血の武器は攻撃するたびに最大HPの一部を払う（2026-11-09 血脈の数珠は当たった時に払う）
        if (weaponData != null && weaponData.bloodCost > 0f && playerCtrl != null && holdSource == null && !weaponData.bloodCostOnHit && !weaponData.talismanReflect && !weaponData.laneFlow && weaponData.silenceSeconds <= 0f && !weaponData.blockToPower)   // ★ 2026-11-09 血星の護符・海王星の環・賢聖の血典・聖樹の木剣は消した時に払う
        {
            float pay = playerCtrl.MaxHP * weaponData.bloodCost * EngraveRuntime.BloodCostMul(engravings);   // ★ 2026-11-12 血の契約・節約
            playerCtrl.PayHP(pay);
            EngraveRuntime.OnPaid(engravings, this, playerCtrl, pay);   // ★ 還元・加速・回収
            SkillParticles.Burst(transform.position, new Color(0.9f, 0.1f, 0.15f, 0.9f), 5, 1.5f, 0.3f, 0.07f);
        }
        damage *= attackDamageMultiplier;   // 解放の一撃（遠距離・射程無視）の時だけ大きい
        damage *= powerScale;               // ★ 2026-10-29 分身の幻影は半分
        engraveAttackMarks = 0;
        if (holdSource == null) { damage *= EngraveRuntime.AttackMul(engravings, weaponData, playerCtrl); engraveAttackMarks = EngraveRuntime.LastAttackMarks; }   // ★ 2026-11-12 背水・同調・血の契約・血の昂り・返礼・連防
        if (ownerPlayer != null) damage *= WarBanner.PlayerBoost(transform.position);   // ★ 2026-10-30 戦旗の輪の中

        // ★ 発射の瞬間、縮んだ状態から一気に弾けるように拡大させる（新しい動きの武器では使わない）
        PlayFireRelease();
        lastReleaseTime = Time.time; shotCounterForPose++;   // ★ 2026-12-08 手引書の左右交互

        // ★ 攻撃の勢いで公転が一瞬加速する
        if (attackOrbitKick > 0f)
            KickOrbit(attackOrbitKick);

        OnAttack(currentTarget, damage, defenseBreakRate, isCritical);
        AfterEngraveAttack();
    }

    // ★ 2026-11-12 撃った（振った）後：ストックを1つ使えば次はすぐ、早撃ちは同じ敵を狙い続けるほど次が早い、構えは元に戻る
    void AfterEngraveAttack()
    {
        if (holdSource != null || engravings == null) return;
        if (stocks > 0 && EngraveRuntime.Has(engravings, UniqueEffectType.Stock))
        {
            stocks--;
            extraChargingTime = -(postFireDuration + chargingDuration);
        }
        UniqueEffect q = EngraveRuntime.Get(engravings, UniqueEffectType.QuickDraw);
        if (q != null)
        {
            if (currentTarget != null && currentTarget == quickTarget) quickHits++; else { quickHits = 0; quickTarget = currentTarget; }
            float cut = Mathf.Min(q.effectValue, 0.1f * quickHits);
            if (cut > 0f) extraChargingTime = Mathf.Min(extraChargingTime, -(postFireDuration + chargingDuration) * cut);
        }
        if (baseAttackRange > 0f && EngraveRuntime.Has(engravings, UniqueEffectType.Stance)) { attackRange = baseAttackRange; stanceSince = Time.time; }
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
        // ★ 長押しの判定はHoldInputManagerに一元化（UI上のタッチ除外もそちらで行う）
        bool isHolding = IsHoldInput;
        UpdateCharge(isHolding);

        float targetRadius;
        if (InvertHoldRadius)
            targetRadius = isHolding ? MinRadius : defaultRadius;
        else
            targetRadius = isHolding ? maxRadius : defaultRadius;

        // ★ 行き先が変わったら、少し待ってから回す（連打の間は待ち直す）
        if (!Mathf.Approximately(targetRadius, TargetRadius))
        {
            spinWaitTimer = 0f;
            spinPendingDirection = targetRadius > currentRadius ? -1f : 1f;   // 広がる時は時計回り、縮む時は反時計回り
        }

        TargetRadius = targetRadius;
        MoveRadius(targetRadius, Time.deltaTime);
    }

    // ━━━ 溜めと解放 ━━━
    // 長押しの間は溜まり、離した瞬間に、溜まった分だけ強い「解放の一撃」になる。
    // 一撃は、軌道が元へ戻っていく間だけ。武器が通った所の敵に1回ずつ当たり、強く押し返す。
    // 溜まりが minReleaseCharge に満たない時（連打など）は、一撃にならない。
    void UpdateCharge(bool isHolding)
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (meleeRecoverTimer > 0f)
        {
            meleeRecoverTimer = Mathf.Max(0f, meleeRecoverTimer - dt);
            if (meleeRecoverTimer <= 0f) OnMeleeRecovered?.Invoke();
        }

        // ★ 2026-11-16 3章 §1 鍛え直し：熱があるうちは長押しですぐ満タン（待ち・オーバーヒートも無い）。冷える間は溜められない
        bool forgeHot = IsPlayerBattleWeapon && ForgeHeat.Hot;
        if (WeaponsFrozen) { Charge01 = 0f; ReleasePower = 0f; }   // ★ 2026-11-16 止まっている間は溜まらず、解放もしない
        else if (isHolding && IsPlayerBattleWeapon && (ForgeHeat.Cooling || (forgeHot && ForgeHeat.InGap)))
        {
            Charge01 = 0f;   // 冷えている 4 秒・熱い解放の直後の 0.4 秒
        }
        else if (isHolding && !forgeHot && (IsMeleeRecovering || IsOverheated))
        {
            // ★ 薙ぎ払いの後の待ち・溜め撃ちの後のオーバーヒートの間は、長押ししても溜まらない（溜めの光も出ない）
            Charge01 = 0f;
        }
        else if (isHolding)
        {
            bool wasFull = Charge01 >= 1f;
            Charge01 = forgeHot ? 1f : Mathf.Min(1f, Charge01 + dt / ChargeDuration);
            if (!wasFull && Charge01 >= 1f)
            {
                OnChargeFull?.Invoke();
                // ★ 2026-10-25：武器が1本満タンになるたびに軽く震え、全部が満タンになったらはっきり震える
                //   （以前は1本目の武器が満タンになった時だけだった）
                if (holdSource == null)
                {
                    if (AllPlayerWeaponsFull()) Haptics.Heavy();
                    else Haptics.Light();
                    Sound.Play(Sound.ChargeFull, 0.7f, null, 0.12f);   // ★ 2026-10-26
                }
            }
        }
        else if (wasHolding)
        {
            if (Charge01 >= minReleaseCharge)
            {
                OnRelease?.Invoke(Charge01);
                // ★ 2026-10-25：放った瞬間は強く震え、画面も揺れる（1回の離しで1回だけ）
                if (holdSource == null && Time.frameCount != lastReleaseFeedbackFrame)
                {
                    lastReleaseFeedbackFrame = Time.frameCount;
                    Sound.Play(Sound.Release, Charge01 >= 1f ? 1f : 0.7f);   // ★ 2026-10-26
                    // 震え続けている（全部満タン）時に放ったら、いちばん強く。そうでなければ強めの1回
                    if (Haptics.IsHolding) { Haptics.SetHold(false); Haptics.Burst(); }
                    else Haptics.Heavy();
                    CameraShake.Shake(Charge01 >= 1f ? 0.14f : 0.08f, 0.18f);
                }
                // ★ 2026-11-16 鍛え直し：熱い解放（熱を 1 つ使う。同じフレームの武器はまとめて 1 つ）
                forgeMul = IsPlayerBattleWeapon && Charge01 >= 1f ? ForgeHeat.Release() : 1f;
                forgeLast = forgeMul > 1f && ForgeHeat.LastWasFinal;
                // 遠距離武器が満タン＋撃てる状態なら、射程を無視して一番近い敵へ強い一撃（薙ぎ払いの代わり）
                // ★ 2026-12-17 遠距離武器は、溜め撃ちが撃てない時も薙ぎ払いの当たりを出さない（範囲の表示も振りも無い、見えない当たりだった）
                if (!(IsReleaseShotReady && FireReleaseShot()) && InvertHoldRadius)
                {
                    ReleasePower = Charge01;
                    releaseHits.Clear();
                    if (SweepsAround) BeginSweep();
                    // ★ 近接：薙ぎ払いの後は、しばらく溜められない（溜まった分だけ長く。満タンで攻撃の間隔×倍率）。熱い解放の後は待たない
                    if (InvertHoldRadius && holdSource == null && forgeMul <= 1f)
                    {
                        meleeRecoverDuration = (postFireDuration + chargingDuration) * meleeReleaseCooldownScale
                                               * Mathf.Lerp(0.5f, 1f, Charge01);
                        meleeRecoverTimer = meleeRecoverDuration;
                    }
                }
            }
            Charge01 = 0f;
        }
        wasHolding = isHolding;

        if (ReleasePower > 0f)
        {
            // 軌道が元へ戻り切った・また押した時は、一撃は終わり
            //   （離した瞬間は、まだ前の行き先のまま。戻りが始まるのは次の MoveRadius から）
            bool returned = SweepsAround ? sweepT >= 1f : Mathf.Approximately(segTarget, defaultRadius) && segTime >= segDuration;
            if (isHolding || returned) ReleasePower = 0f;   // 当たりは AdvanceSweep で
        }
    }

    // ━━━ 遠距離武器の、解放の一撃（射程無視）━━━
    // 遠距離武器は長押しで軌道が広がると敵に届かず、撃てるのに撃てない時間が長くなる。
    // そこで、満タン＋撃てる状態（次の攻撃までの待ちが終わり、敵を待っている）で離すと、
    // 縮む瞬間に、射程を無視して一番近い敵へ（1＋releaseDamageBonus）倍の一撃を撃つ。撃った後は次の攻撃まで長く待つ。
    protected float attackDamageMultiplier = 1f;   // ExecuteAttack の威力に掛ける（解放の一撃の時だけ 1 より大きい）
    // ★ 2026-11-16 3章 §1 鍛え直し：今の解放が熱い解放か（威力の倍率・最後の熱か）。forgeShot は、熱い溜め撃ちを撃っている間だけ true（弾に印を付ける）
    float forgeMul = 1f;
    bool forgeLast;
    protected bool forgeShot, forgeShotLast;
    public bool IsPlayerBattle => IsPlayerBattleWeapon;
    protected float extraChargingTime;   // 解放の一撃のあと、次の攻撃までに足す待ち時間（盾が弾を弾いた後はマイナス＝早く戻る）

    // ★ オーバーヒート中か（溜め撃ちの後、撃てずに冷めるのを待っている間）。0〜1で残り（1＝撃った直後）
    public bool IsOverheated => extraChargingTime > 0f;
    public float OverheatRemaining01
    {
        get
        {
            if (extraChargingTime <= 0f) return 0f;
            float elapsed = currentState == WeaponState.Charging ? postFireDuration + stateTimer : stateTimer;
            return Mathf.Clamp01(1f - elapsed / Mathf.Max(0.01f, postFireDuration + chargingDuration + extraChargingTime));
        }
    }
    public bool IsHoldingCharge => IsHoldInput && Charge01 > 0f;

    // ★ 近接の薙ぎ払いの後の待ち（2026-10-23）。0〜1で残り（1＝薙ぎ払った直後）
    float meleeRecoverTimer, meleeRecoverDuration;
    public bool IsMeleeRecovering => meleeRecoverTimer > 0f;
    public float MeleeRecoverRemaining01 => meleeRecoverDuration > 0f ? Mathf.Clamp01(meleeRecoverTimer / meleeRecoverDuration) : 0f;
    public System.Action OnMeleeRecovered;

    // ━━━ ★ 長押しを離した時に当たる所（見せるため。2026-10-23 ReleaseRangePreview）━━━
    public bool IsMeleeOrbit => InvertHoldRadius;
    public bool HasPlayerHold => holdSource == null;
    // 近接：離すと武器が元の軌道へ広がりながら薙ぎ払う。届くのは、元の軌道＋当たりの半径まで
    public float ReleaseReach => defaultRadius + releaseHitRadius * SizeMultiplier;
    public bool ReleaseCharged => Charge01 >= minReleaseCharge;
    public float SweepHitRadius => releaseHitRadius * SizeMultiplier;
    // ★ 2026-11-18 薙ぎ払いの見た目（ReleaseSweepFx）が見る
    public bool IsBlockOnly => BlockOnly;
    public Color ElementBaseColor => GetElementBaseColor();
    public Transform OrbitCenter => player;

    // 遠距離：満タンで離すと、射程を無視して一番近い敵を撃つ。その敵
    public GameObject ReleaseShotTarget()
    {
        float range = attackRange;
        attackRange = float.MaxValue;
        GameObject t = ChargeHit.Aim(player) ?? FindNearestEnemy();
        attackRange = range;
        return t;
    }

    // ━━━ ★ 近接の攻撃を、近接の防御武器で受け止める（2026-10-23。敵も味方も同じ決まり）━━━
    //   防御武器が動ける（待っている）時だけ。打ち消す量は、飛んでくる攻撃を消す時と同じ計算
    //   （自分の一撃×5 が相手のダメージ以上なら全部消す。足りなければ、自分の一撃の分だけ減らす）
    public bool CanParryMelee =>
        weaponType == WeaponType.Defense && InvertHoldRadius && holdSource == null && currentState == WeaponState.Ready;

    // ★ 2026-10-26：防ぐ時の倍率（武器ごと）
    public float BlockMultiplier => (weaponData != null && weaponData.blockMultiplier > 0f ? weaponData.blockMultiplier : 5f) + EngraveValue(UniqueEffectType.Bulwark);   // ★ 2026-11-12 堅守

    public float ParryPower
    {
        get
        {
            if (ownerPlayer == null && player != null) ownerPlayer = player.GetComponent<PlayerController>();
            return (ownerPlayer != null ? ownerPlayer.TotalAttackPower : attackPower) * attackReferenceRate * SkillStatus.Power(ownerPlayer);
        }
    }

    // 受け止めた：火花と光、少しの間は動けない（次の攻撃までの待ちに入る）
    public void PlayParry(Vector3 attackerPos)
    {
        Vector3 at = Vector3.Lerp(player != null ? player.position : transform.position, attackerPos, 0.35f);
        MeleeImpactEffect.PlayParry(at, attackerPos - at);
        SkillFx.Burst(transform.position, 0.3f, 1.2f, new Color(1f, 0.95f, 0.7f, 0.8f), 0.2f, SkillFx.Glow);
        BattleEvents.RaisePlayerBlocked(at);
        ChangeState(WeaponState.PostFire);
    }

    public bool IsReleaseShotReady =>
        !InvertHoldRadius && holdSource == null && Charge01 >= 1f && currentState == WeaponState.Ready && !BlockOnly;

    bool FireReleaseShot()
    {
        float range = attackRange;
        attackRange = float.MaxValue;   // 射程を無視する（単発・3方向・複数ロック・光線・範囲のどれでも同じに狙える）
        currentTarget = ChargeHit.Aim(player) ?? FindNearestEnemy();   // ★ 2026-12-27 大技を構えている敵がいれば、そちらへ
        bool fired = currentTarget != null;
        if (fired)
        {
            attackDamageMultiplier = (1f + releaseDamageBonus) * forgeMul;
            forgeShot = forgeMul > 1f; forgeShotLast = forgeLast;
            if (ChargePosed) { releaseShotAt = Time.time; releaseShotFrom = transform.position - player.position; releaseShotAim = ((Vector2)(currentTarget.transform.position - transform.position)).normalized; ReleaseShotFx(releaseShotAim); }
            ExecuteAttack();
            attackDamageMultiplier = 1f;
            forgeShot = false; forgeShotLast = false;
            ChangeState(WeaponState.PostFire);
            // 撃った後は次の攻撃まで長く待つ（オーバーヒート）。熱い解放の後は待たない
            extraChargingTime = forgeMul > 1f ? 0f : (postFireDuration + chargingDuration) * Mathf.Max(0f, releaseShotCooldownScale - 1f);
            CameraShake.Shake(0.05f, 0.12f);   // 強い一撃なので、画面を少し揺らす
        }
        attackRange = range;
        return fired;
    }

    // 満タンまでの時間：軌道が端から端まで変わり切る時間（溜め）に合わせ、chargeTimeRange に収める
    float ChargeDuration =>
        Mathf.Clamp(radiusChangeTime * (1f + radiusEaseExtra) * holdTimeScale, chargeTimeRange.x, Mathf.Max(chargeTimeRange.x, chargeTimeRange.y));

    // 満タン＋撃てる状態の目印：武器の縁取りを、金色に脈打たせる
    WeaponOutline outline;
    Color outlineDefault;
    bool outlineReady;
    void UpdateReleaseReadyMark()
    {
        if (outline == null)
        {
            outline = GetComponent<WeaponOutline>();
            if (outline == null) return;
            outlineDefault = outline.outlineColor;
        }
        bool ready = IsReleaseShotReady || (SweepsAround && holdSource == null && IsHoldInput && Charge01 >= 1f);   // ★ 2026-12-26 近接も、満タンで縁が金
        if (ready)
        {
            float k = 0.55f + 0.45f * Mathf.Sin(Time.time * 10f);
            outline.outlineColor = Color.Lerp(outlineDefault, releaseReadyColor, k);
        }
        else if (outlineReady)
            outline.outlineColor = outlineDefault;
        outlineReady = ready;
    }

    // 振動は、武器が何本あっても1回だけ（いちばん上の武器が鳴らす）
    bool IsMainWeapon() => player == null || transform.GetSiblingIndex() == FirstWeaponIndex();

    static int lastReleaseFeedbackFrame = -1;

    // プレイヤーの武器（軌道を回っている物）が、全部満タンか（待ち・オーバーヒート中の武器は数えない。満タンが1本も無ければ false）
    static readonly List<WeaponBase> weaponBuffer = new List<WeaponBase>();
    bool AllPlayerWeaponsFull()
    {
        if (player == null) return false;
        int full = 0;
        player.GetComponentsInChildren(weaponBuffer);   // ★ 2026-10-26 毎フレーム配列を作らない
        foreach (WeaponBase w in weaponBuffer)
        {
            if (w == null || !w.enabled || w.holdSource != null || w.IsOverheated || w.IsMeleeRecovering) continue;
            // ★ 満タンで、構えて待っている時だけ数える（攻撃中・攻撃の後の構え直しの間は数えない）
            if (w.Charge01 < 1f || w.currentState != WeaponState.Ready) return false;
            full++;
        }
        return full > 0;
    }

    // ★ 2026-10-25：全部の武器が満タンの間、手に震え続ける振動（いちばん前の武器だけが見張る）
    void UpdateHoldHaptics()
    {
        if (holdSource != null || player == null || !IsMainWeapon()) return;
        bool on = IsHoldInput && Time.timeScale > 0f && AllPlayerWeaponsFull()
                  && !PlayerDeathFx.Playing;
        Haptics.SetHold(on);
    }

    int FirstWeaponIndex()
    {
        for (int i = 0; i < player.childCount; i++)
            if (player.GetChild(i).GetComponent<WeaponBase>() != null) return i;
        return transform.GetSiblingIndex();
    }

    // 解放の一撃：武器が通った角度の敵に、1回ずつ当てる
    void ReleaseSweep()
    {
        if (BlockOnly) return;   // 防ぐだけの武器は、薙ぎ払いでも敵を攻撃しない
        if (holdSource != null) return;   // ホームのプレビューでは当てない
        CollectSweep(sweepStart, swept, sweepFound);
        foreach (EnemyController enemy in sweepFound)
        {
            if (enemy == null || releaseHits.Contains(enemy)) continue;
            releaseHits.Add(enemy);

            if (ownerPlayer == null && player != null) ownerPlayer = player.GetComponent<PlayerController>();
            float damage = (ownerPlayer != null ? ownerPlayer.TotalAttackPower : attackPower) * attackReferenceRate;
            damage *= SkillStatus.Power(ownerPlayer); // ★ スキルの強化
            bool critical = Random.value < criticalRate + SkillStatus.Crit(ownerPlayer);
            if (critical) damage *= criticalMultiplier;
            damage *= 1f + releaseDamageBonus * ReleasePower;
            damage *= forgeMul;   // ★ 2026-11-16 鍛え直し：熱い解放

            Vector3 enemyPos = enemy.transform.position;
            Vector2 away = player != null ? (Vector2)(enemyPos - player.position) : Vector2.up;
            HitContext.Saved hc = HitContext.Push(HitContext.Kind.Melee, ownerPlayer, this);   // ★ 2026-11-16 3章 §0
            ReleaseImpact.BigNumber = true;   // ★ 2026-12-08 数字を大きく
            enemy.goldSweepHit = ReleasePower >= 1f;   // ★ 2026-12-27 ChargeHit
            enemy.TakePushDamage(damage, defenseBreakRate, critical, element);   // ★ 押し出しの一撃（0章①の押し出しだけ効く敵にも効く）
            ReleaseImpact.BigNumber = false;
            if (enemy != null) enemy.goldSweepHit = false;
            HitContext.Pop(hc);
            if (ReleasePower >= 1f && ChargeHit.Active) ChargeHit.Push(enemy, away, critical, weaponData, true);   // ★ 2026-12-27 押す強さは武器ごと
            else enemy.OnMeleeHit(away, critical, releaseKnockback * (0.5f + 0.5f * ReleasePower));
            OnReleaseHit(enemy, damage, releaseHits.Count == 1, ReleasePower >= 1f);   // ★ 2026-10-30 戦鎚の衝撃波など
            if (forgeMul > 1f) ForgeHeat.Hit(this, enemy, damage, enemyPos, forgeLast);   // ★ 2026-11-16 鍛え直し：飛び火・仕上げの一打
            MeleeImpactEffect.PlaySlash(enemyPos + new Vector3(0f, 0.15f, 0f), away, element, critical || ReleasePower >= 1f);
            ReleaseSweepFx.Hit(enemyPos, away, ReleasePower, critical, GetElementBaseColor(), releaseHits.Count);   // ★ 2026-11-18 薙ぎ払いが当たった演出

            // ★ 2026-12-08 重い手応え（一瞬の止め・閃光・衝撃波・光の筋・揺れ・振動・音。1 体目に強く）
            ReleaseImpact.Hit(enemyPos, away, ReleasePower, critical, GetElementBaseColor(), releaseHits.Count);
        }
    }

    // ★ 軌道の大きさを、ゆっくり動き出して加速 → 行き先の手前から減速 → ゆっくり止まる、の順に変える。
    //   行き先が変わるたびに、今の大きさ・速さ・加速から、行き先で速さ・加速・加速の変わり方まで0になる曲線
    //   （7次エルミート）を作り直す。5次より、動き出しと止まり際がさらにゆっくりで、真ん中が速い（極端な加速・減速）。
    //   なので、途中で手を離した・押し直した時も、今の勢いを落としてから向きを変え、同じように止まる（跳ばない）。
    //   かかる時間：radiusChangeTime（武器ごと）＋ 加速・減速の分（radiusChangeTime × radiusEaseExtra）。
    //   動く距離が短い時（途中で切り替えた時）は、そのぶん短くする
    void MoveRadius(float target, float dt)
    {
        if (dt <= 0f) return;   // 時間が止まっている間（クリア画面・一時停止）は動かさない

        if (!Mathf.Approximately(target, segTarget))
        {
            float span = Mathf.Max(0.1f, Mathf.Abs((InvertHoldRadius ? MinRadius : maxRadius) - defaultRadius));
            float fullTime = Mathf.Max(0.2f, radiusChangeTime * (1f + radiusEaseExtra));
            float fraction = Mathf.Clamp01(Mathf.Abs(target - currentRadius) / span);
            bool releasing = Mathf.Approximately(target, defaultRadius) && !float.IsNaN(segTarget);
            segStart = currentRadius;
            segTarget = target;
            segTime = 0f;
            if (releasing)
            {
                // ★ 解放：ばねのように、離した瞬間に一気に戻り、元の大きさを少し行き過ぎて、揺り戻して止まる（慣性）。
                //   行き過ぎる量が releaseOvershoot になる減衰の強さにし、行き先へ初めて届くのが
                //   およそ fullTime × releaseTimeScale になる速さにする。今の勢いは、ばねがそのまま引き継ぐ
                springMode = true;
                float lnOvershoot = Mathf.Log(Mathf.Clamp(releaseOvershoot, 0.01f, 0.6f));
                springZeta = -lnOvershoot / Mathf.Sqrt(Mathf.PI * Mathf.PI + lnOvershoot * lnOvershoot);
                float reachTime = Mathf.Max(0.08f, fullTime * releaseTimeScale);
                if (SweepsAround) reachTime = Mathf.Min(reachTime, SweepSeconds * 0.4f);   // 回り切る前に、届く所まで出る
                float dampedOmega = Mathf.PI / (reachTime * 1.6f);
                springOmega = dampedOmega / Mathf.Sqrt(1f - springZeta * springZeta);
                segDuration = reachTime * 2.2f;   // 解放の一撃（薙ぎ払い）が続く時間
            }
            else
            {
                // ★ 溜め：時間をかけて、ていねいに加速・減速する。短い距離ほど短く（ただし短くしすぎない）。
                //   戻っている途中で押し直した時は、残った勢いを持ち越すが、行き過ぎが carryOvershoot に収まるよう抑える
                //   （以前は解放の強い加速まで長い時間に持ち越して、軌道が画面の外まで広がっていた）。加速は持ち越さない
                springMode = false;
                segDuration = fullTime * holdTimeScale * Mathf.Max(0.5f, Mathf.Pow(fraction, 0.3f));
                float maxCarry = carryOvershoot * span / (HermiteMaxV * segDuration);
                segStartVelocity = Mathf.Clamp(radiusVelocity, -maxCarry, maxCarry);
                segStartAcceleration = 0f;
            }
        }

        if (springMode)
        {
            // ばね：細かく刻んで計算する（速いばねでも、フレームの長さで暴れないように）
            const int Steps = 4;
            float h = dt / Steps;
            float acceleration = 0f;
            for (int i = 0; i < Steps; i++)
            {
                acceleration = -springOmega * springOmega * (currentRadius - segTarget) - 2f * springZeta * springOmega * radiusVelocity;
                radiusVelocity += acceleration * h;
                currentRadius += radiusVelocity * h;
            }
            radiusAcceleration = acceleration;
            segTime += dt;
            if (Mathf.Abs(currentRadius - segTarget) < 0.002f && Mathf.Abs(radiusVelocity) < 0.02f)
            {
                currentRadius = segTarget;   // 止まったら、ぴったり元の大きさに
                radiusVelocity = 0f;
                radiusAcceleration = 0f;
                springMode = false;
                segTime = Mathf.Max(segTime, segDuration);
            }
            return;
        }

        if (segTime >= segDuration)
        {
            currentRadius = segTarget;
            radiusVelocity = 0f;
            radiusAcceleration = 0f;
            return;
        }

        segTime = Mathf.Min(segTime + dt, segDuration);
        float T = segDuration;
        float u = segTime / T;
        float u2 = u * u, u3 = u2 * u, u4 = u3 * u, u5 = u4 * u;
        float v0 = segStartVelocity * T;            // 曲線の上での速さ・加速（時間を0〜1に直したもの）
        float a0 = segStartAcceleration * T * T;
        float move = segTarget - segStart;

        // 位置：始め（大きさ・速さ・加速）から、行き先（速さ0・加速0・加速の変わり方0）へ
        float u6 = u5 * u, u7 = u6 * u;
        float h7 = 35f * u4 - 84f * u5 + 70f * u6 - 20f * u7;
        float h1 = u - 20f * u4 + 45f * u5 - 36f * u6 + 10f * u7;
        float h2 = 0.5f * u2 - 5f * u4 + 10f * u5 - 7.5f * u6 + 2f * u7;
        currentRadius = segStart + move * h7 + v0 * h1 + a0 * h2;

        float d7 = 140f * u3 - 420f * u4 + 420f * u5 - 140f * u6;
        float d1 = 1f - 80f * u3 + 225f * u4 - 216f * u5 + 70f * u6;
        float d2 = u - 20f * u3 + 50f * u4 - 45f * u5 + 14f * u6;
        radiusVelocity = (move * d7 + v0 * d1 + a0 * d2) / T;

        float e7 = 420f * u2 - 1680f * u3 + 2100f * u4 - 840f * u5;
        float e1 = -240f * u2 + 900f * u3 - 1080f * u4 + 420f * u5;
        float e2 = 1f - 60f * u2 + 200f * u3 - 225f * u4 + 84f * u5;
        radiusAcceleration = (move * e7 + v0 * e1 + a0 * e2) / (T * T);
    }

    // ★ 2026-12-27 狩猟弓：狙いを定める度合い（0〜1）。引き始めに滑らかに止まり、放つまで保つ。撃った後は 0.3 秒で戻る
    float SteadyAim
    {
        get
        {
            if (weaponData == null || weaponData.motionStyle != WeaponMotionStyle.HunterBow || holdSource != null || chargePose > 0f) return 0f;
            if (currentState == WeaponState.Firing) return currentTarget != null ? Mathf.SmoothStep(0f, 1f, stateTimer / 0.35f) : 0f;
            return 1f - Mathf.SmoothStep(0f, 1f, (Time.time - lastReleaseTime) / RangedPose.RecoverTime);
        }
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

        float normalStep = speed * (1f + OrbitBoost) * Time.deltaTime * HinderRate * HasteMul * SkillStatus.OrbitMul(ownerPlayer);   // ★ 2026-10-29 幻影は逆回り。2026-10-31 地割れで鈍る。2026-11-09 魔導手甲の加速。2026-11-14 縛られると公転が半分
        if (ReleasePower > 0f && SweepsAround) AdvanceSweep(normalStep);
        else
        {
            // 薙ぎ払いで崩れた間隔を、ゆっくり戻す
            if (orbitOwed >= 360f) orbitOwed %= 360f;
            float pay = Mathf.Min(orbitOwed, Mathf.Min(orbitOwed * 2f + 5f, 140f) * Time.deltaTime);
            // ★ 2026-12-27 狩猟弓：引き絞る間は軌道の上でぴたりと止まる（遅れた分は、撃った後にゆっくり追いつく）
            float still = SteadyAim;
            if (still > 0f) { orbitOwed += normalStep * still; normalStep *= 1f - still; pay *= 1f - still; }
            orbitOwed -= pay;
            currentAngle += (normalStep + pay) * orbitDirection;
        }
        bool round = SweepsAround && (ReleasePower > 0f || (IsHoldInput && !IsMeleeRecovering));
        circleBlend = Mathf.MoveTowards(circleBlend, round ? 1f : 0f, Time.deltaTime / 0.25f);
        if (currentAngle >= 360f) currentAngle -= 360f;
        if (currentAngle < 0f) currentAngle += 360f;

        // ★ 攻撃時の加速：本来の角度は変えず、「先へ進んだ量」をばねで0へ戻す。
        //   これで一瞬速く回ってから減速して元の位置に収まり、武器同士の間隔が崩れない
        float k = orbitKickReturn;
        float damping = 2f * Mathf.Sqrt(Mathf.Max(k, 0.01f));
        // ★ 2026-12-27 短く刻んで計算する（4 倍速で 1 コマが長いと、ばねが暴れて武器が画面から消えていた）。ふだんの長さのコマは 1 回のまま
        int leadSteps = Mathf.Clamp(Mathf.CeilToInt(Time.deltaTime * Mathf.Sqrt(Mathf.Max(k, 0.01f)) / 0.45f), 1, 12); float leadDt = Time.deltaTime / leadSteps;
        for (int i = 0; i < leadSteps; i++)
        {
            orbitLeadVelocity += (-k * orbitLead - damping * orbitLeadVelocity) * leadDt;
            orbitLead += orbitLeadVelocity * leadDt;
        }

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
                y *= Mathf.Lerp(orbitEllipseRatio, 1f, circleBlend);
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
        transform.position = GetCurrentOrbitPosition();
    }

    // 軌道上の今の位置（加速による先行・ホバリング・被弾のブレを含む見た目の位置）
    protected Vector3 GetCurrentOrbitPosition()
    {
        if (player == null) return transform.position;

        Vector2 offset = CalculateOrbitOffset(currentAngle + orbitLead, currentRadius);
        offset += VisualJitter();
        return new Vector3(
            player.position.x + offset.x,
            player.position.y + offset.y,
            player.position.z);
    }

    // ホバリング（上下のゆらゆら）＋被弾時のブレ
    Vector2 VisualJitter()
    {
        Vector2 jitter = Vector2.zero;

        if (hoverAmplitude > 0f)
            jitter.y += Mathf.Sin(Time.time * hoverFrequency * Mathf.PI * 2f + hoverPhase)
                        * hoverAmplitude;

        if (shakeTimer > 0f && hitShakeDuration > 0f)
            jitter += Random.insideUnitCircle * hitShakeAmount * (shakeTimer / hitShakeDuration);

        return jitter;
    }

    // ★ 魔法陣リング用：軌道の形（楕円・歳差を含む）に沿った、指定角度でのオフセット
    public Vector2 GetOrbitShapeOffset(float angleDeg)
        => CalculateOrbitOffset(angleDeg, currentRadius);

    public float OrbitPrecessionAngle => precessionAngle;
    public OrbitShape CurrentOrbitShape => orbitShape;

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

        // ★ 2026-11-04 狙う敵は武器のデータで決まる（以前はプレイヤーが武器ごとに選んでいた）
        targetPriority = data.targetPriority;
        enemiesBeforeBullets = data.enemiesBeforeBullets;
        blockOnly = data.blockOnly;

        WeaponLevelData lvData = data.GetLevelData(level);
        if (lvData == null) return;

        // ★ 2026-10-26：本（念じる武器）は回さず、まっすぐ立てたまま
        bool upright = data.moveType == WeaponMoveType.Ranged && data.rangedMotion == RangedMotion.Cast;
        KeepUpright keep = GetComponent<KeepUpright>();
        if (upright && keep == null) gameObject.AddComponent<KeepUpright>();
        else if (!upright && keep != null) Destroy(keep);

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
        radiusChangeTime = data.radiusChangeTime;
        attackRange = data.attackRange;
        firingDuration = data.firingDuration;
        postFireDuration = data.postFireDuration;
        chargingDuration = data.chargingDuration;
        // ★ 2026-12-08（2）遠距離は構えを少し長く（武器ごとの予告を見せる）。攻撃の間隔は変えない（撃った後の待ちから引く）
        if (!(this is MeleeWeapon) && data.rangedMotion != RangedMotion.Legacy)
        {
            float add = Mathf.Min(RangedPose.ExtraWindup(data), postFireDuration + chargingDuration - 0.1f);
            if (add > 0f)
            {
                firingDuration += add;
                float fromPost = Mathf.Min(add, Mathf.Max(0f, postFireDuration - 0.05f));
                postFireDuration -= fromPost;
                chargingDuration = Mathf.Max(0.05f, chargingDuration - (add - fromPost));
            }
        }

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
                data.weaponScale.x * SizeMultiplier, data.weaponScale.y * SizeMultiplier, 1f);
        if (data.chainBallLook) ChainBallLook.Build(this, data);   // ★ 2026-11-08 鉄球鎖

        // ★ 攻撃の動き：新しい動き（振り抜き・引き絞るなど）を使う武器は、以前の拡大・縮小を止める
        enableFireSquash = InvertHoldRadius
            ? data.meleeMotion == MeleeMotion.Legacy
            : data.rangedMotion == RangedMotion.Legacy;

        // ★ 発射スケール演出の基準サイズも合わせて更新する
        // （レベルアップ等で既存インスタンスに再適用された場合も
        //   正しいサイズを基準に縮み・膨らみするように）
        baseLocalScale = transform.localScale;

        GameLog.Verbose($"{data.weaponName} Lv{level} データ適用！");
    }

    [Tooltip("（防御武器）向かってくる敵の弾を見張る広さ（プレイヤーから）。射程より広く見て、早めに迎えに行く")]
    public float bulletWatchRange = 3.5f;

    [Tooltip("狙い方（武器のデータで決まる。WeaponTargeting。ApplyWeaponData で写す）")]
    public TargetPriority targetPriority = TargetPriority.Nearest;
    [Tooltip("（防御武器）敵の弾より、敵を先に狙う")]
    public bool enemiesBeforeBullets;
    [Tooltip("（防御武器）防ぐだけ：敵を攻撃しない（弾を消し、近接の一撃を受け止めるだけ。長押しを離した薙ぎ払いもしない）")]
    public bool blockOnly;
    bool BlockOnly => blockOnly && weaponType == WeaponType.Defense;

    static readonly List<GameObject> targetCandidates = new List<GameObject>();

    // ★ 2026-10-25：名前は「いちばん近い敵」のままだが、狙い方（targetPriority）に合わせて射程の中の敵から選ぶ
    // ★ 2026-11-02 ふつうの狙い・攻撃をしない武器（蒸気の噴出口：弾がたまった時だけ、別の係が噴く）
    protected virtual bool SuppressTargeting => false;

    // ★ 2026-12-17 敵を探す中心。ふつうは武器の所。自分の周りに当たる武器（大樹薙ぎの大剣）は自分（MeleeWeapon で変える）
    protected virtual Vector3 TargetSearchOrigin => transform.position;

    protected GameObject FindNearestEnemy()
    {
        if (SuppressTargeting) return null;
        if (holdSource == null && !Chapter7Field.WeaponAllowed(this)) return null;   // ★ 7章 対等の卓：2本だけ攻撃できる
        // ★ 2026-10-26：防ぐだけ：弾だけを狙う
        if (BlockOnly) return FindIncomingBullet();

        // 防御武器は、向かってくる弾を敵より先に狙う（設定で「敵を先に」にもできる）
        if (weaponType == WeaponType.Defense && !enemiesBeforeBullets)
        {
            GameObject bullet = FindIncomingBullet();
            if (bullet != null) return bullet;
        }

        // ★ 2026-10-26：敵の名簿から探す（以前は毎フレーム、タグで全体を探していた）。敵の分身（タグ Enemy）も含める
        targetCandidates.Clear();
        // ★ 2026-11-02 吹雪の帳：遠距離の武器の射程が半分
        float reach = this is RangedWeapon ? attackRange * Chapter4Field.RangedRangeScale(holdSource != null) : attackRange;
        Vector3 from = TargetSearchOrigin;
        foreach (EnemyController ec in EnemyController.Active)
            if (ec != null && ec.CompareTag(enemyTag) && !Chapter7Field.IsHidden(ec) && !ec.Untouchable && Vector2.Distance(from, ec.transform.position) < reach)   // ★ 7章 擬態
                targetCandidates.Add(ec.gameObject);
        if (enemyTag == "Enemy")
        {
            int before = targetCandidates.Count;
            SkillDecoy.AddEnemySide(targetCandidates);
            for (int i = targetCandidates.Count - 1; i >= before; i--)
                if (Vector2.Distance(from, targetCandidates[i].transform.position) >= attackRange) targetCandidates.RemoveAt(i);
        }

        // ★ 敵が呼んだペット（狼など。タグ EnemyUnit）も狙う
        if (CanTargetEnemyPets && PetBase.Count > 0)   // ★ 2026-10-26 ペットがいない時は探さない
            foreach (GameObject pet in GameObject.FindGameObjectsWithTag(EnemyPetTag))
                if (Vector2.Distance(from, pet.transform.position) < attackRange)
                    targetCandidates.Add(pet);

        Vector3 playerPos = player != null ? player.position : transform.position;
        // ★ 2026-11-09 英雄の血槍：攻撃力が一番高い敵を優先（狙いの刻印より先）
        if (weaponData != null && weaponData.targetStrongest && holdSource == null)
        {
            GameObject strong = Chapter11Hits.Strongest(targetCandidates);
            if (strong != null) { targetCandidates.Clear(); return strong; }
        }
        GameObject chosen = WeaponTargeting.Choose(targetCandidates, targetPriority, transform.position, playerPos);
        targetCandidates.Clear();
        if (chosen != null) return chosen;

        // 「敵を先に」の防御武器：狙える敵がいなければ弾を
        if (weaponType == WeaponType.Defense && enemiesBeforeBullets)
            return FindIncomingBullet();
        return null;
    }

    // 向かってくる敵の弾（打ち消せる属性だけ）のうち、プレイヤーにいちばん近い物
    protected GameObject FindIncomingBullet(GameObject exclude = null)
    {
        Vector3 center = player != null ? player.position : transform.position;
        float range = Mathf.Max(attackRange, bulletWatchRange);
        GameObject nearest = null;
        float minDist = range;
        foreach (WeaponProjectile proj in WeaponProjectile.Active)   // ★ 2026-10-26 弾の名簿から（以前は毎フレーム FindObjectsOfType）
        {
            if (proj == null || !proj.isEnemyProjectile || proj.gameObject == exclude) continue;
            if (proj.source != null && proj.source.ignoreGuard) continue;   // ★ 2026-11-02 6章 隠し短剣：守りの武器は狙わない
            if (WeaponAttributeSystem.GetResult(proj.element, element, weaponType) != CollisionResult.Cancel) continue;
            if (!DamageDistributionHelper.IsApproaching(center, proj)) continue;
            float dist = Vector2.Distance(center, proj.transform.position);
            // ★ 2026-11-08 翠玉の指輪：他の守りが削って残した弾（HPが減った弾）を先に狙う
            if (weaponData != null && weaponData.preferDamagedBullets && proj.IsDamaged) dist -= 1000f;
            // ★ 2026-11-12 便利枠：大弾優先（攻撃力の高い弾から）・近弾優先（自分に近い弾から＝そのまま）
            if (bulletPick == UniqueEffectType.PreferBigBullet) dist -= proj.projectileHP * 10f;
            if (dist < minDist) { minDist = dist; nearest = proj.gameObject; }
        }
        // ★ 2026-12-15 敵の曲射（空の石を狙う。近距離の守りは落ちる直前にしか届かない：ArcFlight）
        foreach (ArcFlight arc in ArcFlight.Active)
        {
            if (arc == null || !arc.ByEnemy) continue;
            if (WeaponAttributeSystem.GetResult(arc.Element, element, weaponType) != CollisionResult.Cancel) continue;
            float dist = Vector2.Distance(center, arc.transform.position);
            if (dist < minDist) { minDist = dist; nearest = arc.gameObject; }
        }
        // ★ 2026-10-31 敵の発破筒も弾く（飛んでいる間と、落ちて燃えている間）
        foreach (FuseBomb bomb in FuseBomb.Active)
        {
            if (bomb == null || bomb.ByPlayer || bomb.Knocked) continue;
            if (WeaponAttributeSystem.GetResult(bomb.Element, element, weaponType) != CollisionResult.Cancel) continue;
            float dist = Vector2.Distance(center, bomb.transform.position);
            if (dist < minDist) { minDist = dist; nearest = bomb.gameObject; }
        }
        return nearest;
    }

    // ★ 敵が呼んだペットのタグ。ペットを攻撃できる武器（近接・遠距離）だけが狙う
    public const string EnemyPetTag = "EnemyUnit";
    protected virtual bool CanTargetEnemyPets => true;

    protected virtual void OnFiringEnter() { }

    // ★ 2026-10-30 長押しを離した一撃が敵に当たった（first：この一撃で最初の敵、full：満タンの溜め）
    protected virtual void OnReleaseHit(EnemyController enemy, float damage, bool first, bool full) { }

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

    // ★ 2026-12-08（2）向きを degPerSec の速さで dir へ回す（近接武器が軌道から飛び出す時、向きが一瞬で変わらないように）
    protected void TurnToward(Vector2 direction, float degPerSec)
    {
        if (direction == Vector2.zero) return;
        float target = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + spriteAngleOffset;
        float current = facingInitialized ? facingAngle : transform.eulerAngles.z;
        SetMotionRotation(Mathf.MoveTowardsAngle(current, target, degPerSec * Time.deltaTime));
    }
    protected float StateTime => stateTimer;

    protected void FaceDirection(Vector2 direction)
    {
        if (direction == Vector2.zero) return;

        float angle = Mathf.Atan2(direction.y, direction.x)
                      * Mathf.Rad2Deg;
        SetMotionRotation(angle + spriteAngleOffset);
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
        float lvGlow = HitEffectManager.LevelGlow(currentLevel);   // ★ 2026-11-22 強化した武器は、回る軌跡も少し濃く太く
        Color startColor = new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Min(0.8f, ghostTrailAlpha * (1f + 0.8f * lvGlow)));
        Color endColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);

        float trailTime = Mathf.Clamp(270f / Mathf.Max(20f, orbitSpeed), 1f, 4f);

        // ★ 武器の絵より下に描く（軌跡で武器が見えなくならないように）
        GetBelowWeaponSorting(2, out string layer, out int order);
        ProjectileTrailHelper.AddTrail(
            gameObject, startColor, endColor, trailTime,
            ghostTrailWidth * (1f + 0.6f * lvGlow), ghostTrailWidth * 0.2f,
            sortingLayer: layer, sortingOrder: order);
    }

    // ★ 軌跡などを「この武器の絵の下」に描くための描画順。武器の絵が無ければ従来どおり Effect
    protected void GetBelowWeaponSorting(int below, out string layer, out int order)
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            layer = "Effect";
            order = 2;
            return;
        }
        layer = RenderLayers.GetName(sr);
        order = sr.sortingOrder - below;
    }

    // 属性に応じた基準色を返す（ゴーストパスなど、他の演出とも共通で使う）
    protected Color GetElementBaseColor()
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
                // ★ 武器が見えにくくなるので控えめにした（以前は 0.7 → 0.5 → 0）
                new GradientAlphaKey(0.4f, 0f),   // 最初
                new GradientAlphaKey(0.25f, 0.4f), // 中間：少し薄く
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
        // ★ 以前は Effect の100番（武器より上）に描いていて、武器が軌跡に埋もれていた。武器の絵の下に描く
        GetBelowWeaponSorting(1, out string particleLayer, out int particleOrder);
        RenderLayers.Set(pRenderer, particleLayer);
        pRenderer.sortingOrder     = particleOrder;

        // ─── ⑩ 再生開始 ────────────────────────────
        ps.Play();

        string colorName =
            element == WeaponElement.Magic ? "青紫（魔法）" :
            element == WeaponElement.Blood ? "赤（血）"     :
                                             "緑（物理）";
        GameLog.Verbose($"✨ 武器に{colorName}の公転軌跡パーティクルを付けた！");
    }
}