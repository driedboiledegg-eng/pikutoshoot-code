using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ボス固有の動き（2026-11-09）
//   今までのボスは「固くて攻撃の強い雑魚」と同じ動き（直進・一定距離で止まる）だった。
//   このスクリプトが付いている敵は、EnemyController の movementType の代わりにこちらが動かす（Tick が true を返している間）。
//   Prefab に付けなくても、BossMoves（敵の名前 → 型と値）が出現時に付ける。Prefab に付けてあれば Inspector の値をそのまま使う。
//
//   GateGuard（村の門番）：
//     ・槍の間合い（holdRange）を保ち、横に歩いて狙いを外す（周回する武器に当たりにくい）
//     ・lungeInterval ごとに「踏み込み」：赤く光ってため → 一気に近づいて槍で突く（BasePower × lungeDamageRate）→ 元の間合いまで下がる
//     ・HP が phase2Hp を切ると、踏み込みの間隔が短く・横歩きが速く・槍を投げる間隔も短くなる
//   Swordsman（村長）：
//     ・中距離（holdRange。周回する武器の外側）を保ち、ゆっくり横に歩く
//     ・lungeInterval ごとに「切り込み」：短くためて一気に近づき、近接の武器（EnemyMeleeWeapon）で斬って、すぐ退避
//     ・iaiEvery 回に1回は「居合」：長くためて白く光り（予兆）、とても速く踏み込んで iaiDamageRate 倍の一撃。その後退避
//   Tamer（魔族の動物使い）：
//     ・間合い（holdRange）を保って横に歩き、手引書で撃つ。踏み込みはしない
//     ・スキル（獣使いの笛・羽隠れ）を使った瞬間にさっと後退（skillBackstep の距離を速く下がる）→ また間合いを取り直す
//   画面の外へは出ない（カメラの範囲の内側で止まる）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class BossMovement : MonoBehaviour
{
    public enum Pattern { GateGuard, Swordsman, Tamer, Skirmisher, Shelter, Bulwark, Phantom, Foreman, Smith, Sentinel, King }   // Skirmisher〜Phantom は 2章、Foreman は 3章（BossMovementElf.cs）、Smith・Sentinel・King は 3章（BossMovementSmith.cs・BossMovementSentinel.cs・BossMovementKing.cs）

    [Tooltip("動きの型")]
    public Pattern pattern = Pattern.GateGuard;

    [Header("=== 間合い ===")]
    [Tooltip("ここで止まって撃つ（中心どうしの距離）")]
    public float holdRange = 4.2f;
    [Tooltip("この幅の中なら近づきも離れもしない")]
    public float holdSlack = 0.6f;
    [Tooltip("横歩きの速さ（moveSpeed に対する倍率。0 で横に歩かない）")]
    public float strafeSpeed = 0.9f;
    [Tooltip("横歩きの向きを変える間隔（秒。最小〜最大）")]
    public Vector2 strafeFlip = new Vector2(1.8f, 3.2f);

    [Header("=== 踏み込み ===")]
    [Tooltip("踏み込みの間隔（秒）。0 以下で踏み込まない")]
    public float lungeInterval = 7f;
    [Tooltip("ため（赤く光る予兆）の長さ（秒）")]
    public float lungeWindup = 0.55f;
    [Tooltip("近づく速さ（moveSpeed に対する倍率）")]
    public float lungeSpeedMul = 3.2f;
    [Tooltip("近づくのにかける最長の時間（秒。届かなければ空振り）")]
    public float lungeMaxSeconds = 1.3f;
    [Tooltip("この距離まで来たら突く")]
    public float lungeReach = 1.35f;
    [Tooltip("突きのダメージ（BasePower に対する倍率）")]
    public float lungeDamageRate = 1.6f;
    [Tooltip("下がる速さ（moveSpeed に対する倍率）")]
    public float retreatSpeedMul = 1.9f;

    [Header("=== 居合（Swordsman）===")]
    [Tooltip("何回に1回を居合にするか（0 で居合なし）")]
    public int iaiEvery = 2;
    [Tooltip("居合のため（秒）")]
    public float iaiWindup = 0.9f;
    [Tooltip("居合の踏み込みの速さ（moveSpeed に対する倍率）")]
    public float iaiSpeedMul = 5.5f;
    [Tooltip("居合の一撃の倍率（近接の武器の一撃に掛ける）")]
    public float iaiDamageRate = 2f;

    [Header("=== スキルを使った後の後退（Tamer）===")]
    [Tooltip("スキルを使った瞬間に下がる（true のパターン用）")]
    public bool backstepOnSkill = false;
    [Tooltip("下がる距離")]
    public float skillBackstep = 2.2f;
    [Tooltip("下がる速さ（moveSpeed に対する倍率）")]
    public float skillBackstepSpeedMul = 3.5f;

    [Header("=== HP が減ってから ===")]
    [Tooltip("この HP 割合を切ると構えを変える（0 で変えない）")]
    public float phase2Hp = 0.5f;
    [Tooltip("踏み込みの間隔の倍率")]
    public float phase2IntervalRate = 0.65f;
    [Tooltip("遠距離の武器を撃つ間隔の倍率")]
    public float phase2FireRate = 0.7f;
    [Tooltip("横歩きの速さの倍率")]
    public float phase2StrafeRate = 1.4f;
    [Tooltip("構えを変えた後にまとう光の色（透明なら無し）。文字は出さず、見た目で分かるようにする")]
    public Color phase2Aura = new Color(1f, 0.4f, 0.2f, 0.45f);
    [Tooltip("★ 2026-12-18 構え直しの時、スキルのクールタイムに掛ける倍率（1 で変えない）")]
    public float phase2SkillCdRate = 1f;

    [Header("=== 3 段目（2026-12-18 開発者「ボス戦の楽しさが少ない」→ HP の段階）===")]
    [Tooltip("このHPの割合以下で 3 段目：ひるんで（強いひるみ）、踏み込みが 2 回続けてになる（門番＝二段突き、村長＝切り込み→居合）。0 で無し")]
    public float stage3Hp = 0f;
    [Tooltip("HP で一度だけ使うスキル（半魔の目覚めなど）を使う HP の割合をここに変える。0 で変えない")]
    public float stage3SkillHpAt = 0f;

    enum State { Hold, Lunge, Retreat }

    EnemyController enemy;
    EnemyVisualController visual;
    EnemyWeapon[] weapons;
    EnemyMeleeWeapon melee;      // Swordsman：近接の武器で斬る
    int lungeCount;
    State state = State.Hold;
    float lungeTimer;
    float strafeDir = 1f;
    float strafeTimer;
    bool phase2;
    bool stage3, chained;   // ★ 2026-12-18 3 段目・続けての踏み込みの 2 回目
    public int Stage => stage3 ? 3 : phase2 ? 2 : 1;
    bool busy;          // コルーチン（踏み込み）が動かしている間
    public bool Acting => busy;   // 大技・傷みの芝居の最中（続けての突きの、間の一瞬も）
    public bool InWindup { get; private set; }
    // ★ 2026-12-27 崩れた時に止まる（BossBreak）。踏み込みの構えと、走って来る間
    public bool Rushing { get; private set; }
    bool lunging, stopAsked;
    public bool CanStop => lunging && !stopAsked && (InWindup || Rushing);
    public bool StopLunge() { if (!CanStop) return false; stopAsked = true; return true; }
    public bool Retreating => !busy && state == State.Retreat;
    public void Delay(float seconds) { if (!busy) lungeTimer = Mathf.Max(lungeTimer, seconds); }
    public void Hurry(float seconds) { if (!busy) lungeTimer = Mathf.Min(lungeTimer, seconds); }   // 案内の間だけ、次の踏み込みを早める
    [System.NonSerialized] public float ExtraWindup;   // 案内の間だけ構えを長くする（GateLesson）
    public float LungeIn => !busy && state == State.Hold && lungeInterval > 0f ? lungeTimer : 99f;   // 次の踏み込みまでの秒
    public int LungeCount => lungeCount;
    // ★ 2026-12-19 2 章の段階（BossMovementElf.cs）：2 段目で揺れ幅を変える・3 段目でスキルのクールタイムを縮めてすぐもう一度使う
    [HideInInspector] public float phase2SwayWidth = 0f;
    [HideInInspector] public float stage3SkillCdRate = 1f;
    [HideInInspector] public float phase2SlamRate = 1f;
    [HideInInspector] public Color enrageAura = new Color(0f, 0f, 0f, 0f);   // ★ 2026-12-18 踏み込み・居合の構えの最中（ボスの崩し BossBreak が見る）

    void Awake()
    {
        enemy = GetComponent<EnemyController>();
    }

    void OnEnable() { EnemySkillController.OnCast += OnSkillCast; ObjectiveTarget.OnBroken += OnCoreBroken; EnemyController.AnyDied += OnAnyDied; }
    void OnDisable() { EnemySkillController.OnCast -= OnSkillCast; ObjectiveTarget.OnBroken -= OnCoreBroken; EnemyController.AnyDied -= OnAnyDied; KingCleanup(); }
    // ★ 2026-12-23 王：倒れた瞬間（倒れる芝居が武器を拾う前）に、投げた斧を片付けて手元の斧を見せる
    void OnAnyDied(EnemyController who) { if (who == enemy && pattern == Pattern.King) KingCleanup(); }

    // 自分がスキルを使った：さっと後退（Tamer）
    void OnSkillCast(EnemyController who, SkillData skill)
    {
        if (who == enemy && pattern == Pattern.King) { KingSkillCast(); return; }   // ★ 2026-12-23 王：号令の間は一投を始めない
        if (who != enemy || !backstepOnSkill || busy || Dead) return;
        StartCoroutine(Backstep());
    }

    IEnumerator Backstep()
    {
        busy = true;
        bool blows = pattern == Pattern.Tamer && CodeFigureView.IsTamer(enemy);   // ★ 2026-12-27 獣使い：吹いている間は動かず、吹き終わってから静かに下がる
        if (blows)   // 呼ばれるのは構えの始まり。吹き終わる（崩された時は起き上がる）まで待つ
        {
            yield return null; yield return null; CodeFigureView v = CodeFigureView.For(enemy); bool blown = false;
            for (float w = 0f; w < 8f && v != null && v.TamerStill; w += Time.deltaTime) { blown |= v.Blowing; if (Dead) { busy = false; yield break; } yield return null; }
            if (!blown) { busy = false; yield break; }   // 崩された：下がらない
        }
        Transform target = PlayerTransform;
        Vector3 start = transform.position;
        float moved = 0f;
        float t = 0f;
        while (moved < skillBackstep && t < 1.2f)
        {
            if (Dead) { busy = false; yield break; }
            if (enemy.Status != null && enemy.Status.Stunned) { yield return null; continue; }
            Vector3 away = target != null ? transform.position - target.position : Vector3.up; away.z = 0f;
            if (away.sqrMagnitude < 0.0001f) away = Vector3.up;
            Vector3 step = away.normalized * enemy.MoveSpeedNow * (blows ? 1.4f : skillBackstepSpeedMul) * Time.deltaTime;
            Vector3 next = ClampToView(transform.position + step);
            if ((next - transform.position).sqrMagnitude < 0.000001f) break;   // 画面の端
            transform.position = next;
            moved = Vector3.Distance(start, transform.position);
            t += Time.deltaTime;
            yield return null;
        }
        if (visual != null && !blows) visual.Flash(0.08f);
        state = State.Hold;   // ここから間合いを取り直す（遠ければ Hold が近づく）
        busy = false;
    }

    void Start()
    {
        visual = GetComponent<EnemyVisualController>();
        weapons = GetComponentsInChildren<EnemyWeapon>();
        melee = GetComponentInChildren<EnemyMeleeWeapon>();
        lungeTimer = lungeInterval * 0.6f;   // 出てきてすぐには踏み込まない
        if (stage3SkillHpAt > 0f)
        {
            EnemySkillController sc = GetComponent<EnemySkillController>();
            if (sc != null)
                foreach (EnemySkillSlot slot in sc.skillSlots)
                    if (slot != null && slot.triggerType == SkillTriggerType.HPThreshold) slot.hpThreshold = stage3SkillHpAt;
        }
        strafeDir = Random.value < 0.5f ? -1f : 1f;
        strafeTimer = Random.Range(strafeFlip.x, strafeFlip.y);
        ClampHoldRangeToWeapons();
    }

    // 保つ間合いが遠距離の武器の射程より遠いと撃たないので、射程の内側（揺れ幅込み）に収める
    void ClampHoldRangeToWeapons()
    {
        float shortest = 0f;
        if (weapons != null)
            foreach (EnemyWeapon w in weapons)
                if (w != null && w.attackRange > 0f && (shortest <= 0f || w.attackRange < shortest)) shortest = w.attackRange;
        if (shortest <= 0f) return;
        float max = shortest * 0.9f - holdSlack;
        if (holdRange > max) holdRange = Mathf.Max(1f, max);
    }

    // EnemyController.Update から毎フレーム呼ばれる。true を返すと EnemyController は自分では動かない
    public bool Tick(Vector3 target)
    {
        if (enemy == null || enemy.IsDeadNow) return false;
        if (SentinelPowerCheck()) return true;   // ★ 2026-12-23 からくりの番兵：動力炉が壊れたら止まる
        // ★ 2026-12-19 構え直しは、今の動き（跳ぶ・薙ぐ・消える）が終わってから（同時に動かすと busy が先に戻り、動きが重なる）
        if (busy) { }
        else if (HoldWound || pattern == Pattern.Tamer && !phase2 && CodeFigureView.For(enemy) is CodeFigureView blower && blower.TamerStill) { }   // 獣使い：笛・手引書の途中では、傷みの芝居を待つ
          // ★ 2026-12-26 門番：槍を投げる途中・すくみの間・屋根の下では、鐘を打つ芝居を待つ
        else if (!phase2 && phase2Hp > 0f && enemy.HPRatio <= phase2Hp) EnterPhase2();
        else if (phase2 && !stage3 && stage3Hp > 0f && enemy.HPRatio <= stage3Hp) { stage3 = true; EnterStage3Skills(); StartCoroutine(Phase2Act(true)); }
        else if (!stage3 && stage3SkillHpAt > 0f && enemy.HPRatio <= stage3SkillHpAt) stage3 = true;   // 3 段目はスキル（半魔の目覚め）が演じる。回復しても戻らない
        if (busy) return true;
        if (pattern == Pattern.Tamer && CodeFigureView.For(enemy) is CodeFigureView tamer && tamer.TamerStill) return true;   // ★ 2026-12-27 獣使い：笛を吹く・ページを払う間は動かない
        if (ElfTick(target)) return true;   // ★ 2026-11-15 2章のボス（BossMovementElf.cs）

        float dt = Time.deltaTime;
        Vector3 pos = transform.position;
        Vector3 to = target - pos; to.z = 0f;
        float dist = to.magnitude;
        Vector3 dir = dist > 0.001f ? to / dist : Vector3.up;
        float speed = enemy.MoveSpeedNow;
        // ★ 2026-12-26 鐘を被った門番：門の屋根の下では鐘を打つ姿が隠れるので、くぐり抜けた所を間合いにする。屋根の下・槍を投げる途中では大技を始めない
        CodeFigureView bell = pattern == Pattern.GateGuard ? CodeFigureView.For(enemy) : null;
        float hold = holdRange;
        if (bell != null && StageScenery.Gate(bell.Feet.y, out float gateFoot, out _) && gateFoot > target.y) hold = Mathf.Clamp(gateFoot - 0.3f + (pos.y - bell.Feet.y) - target.y - holdSlack, 2.4f, holdRange);

        switch (state)
        {
            case State.Hold:
                if (lungeInterval > 0f)
                {
                    lungeTimer -= dt;
                    if (lungeTimer <= 0f && dist <= holdRange + 2.5f && !Calling && !(bell != null && (UnderRoof(bell) || Throwing))) { StartCoroutine(Lunge()); return true; }
                }
                if (dist > hold + holdSlack) pos += dir * speed * dt;
                else if (dist < hold - holdSlack) pos -= dir * speed * 0.8f * dt;
                if (strafeSpeed > 0f)
                {
                    strafeTimer -= dt;
                    if (strafeTimer <= 0f) { strafeDir = -strafeDir; strafeTimer = Random.Range(strafeFlip.x, strafeFlip.y); }
                    Vector3 side = new Vector3(-dir.y, dir.x, 0f) * strafeDir;
                    pos += side * speed * strafeSpeed * (phase2 ? phase2StrafeRate : 1f) * dt;
                }
                Vector3 clamped = ClampToView(pos);
                if ((clamped - pos).sqrMagnitude > 0.0001f) { strafeDir = -strafeDir; strafeTimer = Random.Range(strafeFlip.x, strafeFlip.y); }   // 端に着いたら向きを変える
                transform.position = clamped;
                return true;

            case State.Retreat:
                if (dist >= hold + holdSlack * 0.5f) { state = State.Hold; return true; }
                Vector3 next = ClampToView(pos - dir * speed * retreatSpeedMul * dt);
                if ((next - pos).sqrMagnitude < 0.000001f) { state = State.Hold; return true; }   // 画面の端で下がれない
                transform.position = next;
                return true;
        }
        return true;
    }

    // ★ 2026-12-27 村長：号令で剣を掲げている間は、踏み込みを始めない（体は 1 つなので）
    bool Calling { get { EnemyPartsVisual p = pattern == Pattern.Swordsman ? GetComponent<EnemyPartsVisual>() : null; return p != null && p.PoseNow != EnemyPartsVisual.SkillPose.None && CodeFigureView.For(enemy) != null; } }
    bool HoldWound { get { if (pattern == Pattern.Swordsman && CodeFigureView.For(enemy) is CodeFigureView s) return s.Engaged || CodeFigureView.Grieving(enemy);   // 村長：掲げている・斬っている・崩れている間は待つ
        CodeFigureView b = pattern == Pattern.GateGuard ? CodeFigureView.For(enemy) : null; return b != null && (Throwing || UnderRoof(b) || (enemy.Status != null && enemy.Status.Stunned)); } }
    static bool UnderRoof(CodeFigureView who) => StageScenery.Gate(who.Feet.y, out float foot, out _) && who.Feet.y >= foot;
    bool Throwing => visual != null && Mathf.Max(visual.GetHeldWindup(0), visual.GetHeldWeaponDraw(0)) > 0.01f;

    // ★ 2026-12-20 ボスの技の共通の予告（縁の光）。形は BossWarnMark
    static readonly Color TellWhite = new Color(0.92f, 0.96f, 1f, 1f);
    void TellStart(float seconds, Color? c = null) { if (visual != null) visual.SetCastOutline(c ?? BossWarnMark.Red, seconds + 0.15f); }
    void TellEnd() { if (visual != null) visual.ClearCastOutline(); }

    // ★ 2026-12-26 コードで描く門番が読む：踏み込みの構え（0〜1）・走っている間は 2・していない間は 0、突いた時刻
    [System.NonSerialized] public float LungeK, ThrustAt = -10f, StoppedAt = -10f;   // StoppedAt：構えを止められた時刻
    [System.NonSerialized] public float WindT, WindLen = 0.9f; [System.NonSerialized] public int Tolls;   // 門番：構えに入ってからの秒・構えの長さ・この構えで鐘を打つ数（鳴った数＝突いて来る数。続けての 2 回目は 0）
    const float TollAt = (float)GatekeeperFigure.TollAt, TollGap = (float)GatekeeperFigure.TollGap, StuckSeconds = 0.6f, GlideSeconds = 0.6f, TollExtra = 0.7f;   // 門番：突いた槍が地面に刺さっている秒・構えと隙が延びた分（次の大技までの間隔から引く）

    [System.NonSerialized] public bool Iai;   // 村長：今の踏み込みは居合（構え〜斬り終わるまで）
    IEnumerator Lunge()
    {
        busy = true;
        state = State.Lunge;
        lungeCount++; lunging = true; stopAsked = false;
        CodeFigureView bell = pattern == Pattern.GateGuard ? CodeFigureView.For(enemy) : null; int tolled = 0;   // ★ 2026-12-26 鐘を被った門番：鐘を打ってから来る
        bool swords = pattern == Pattern.Swordsman && melee != null;
        bool iai = swords && iaiEvery > 0 && lungeCount % iaiEvery == 0;
        CodeFigureView chief = swords ? CodeFigureView.For(enemy) : null; Iai = iai; WindT = 0f;   // ★ 2026-12-27 コードで描く村長：構えは体の動きで見せる（光の輪・白い点滅は出さない）
        float windup = (iai ? iaiWindup : lungeWindup) * (chained ? 0.7f : 1f);   // 続けての 2 回目は少し短く
        windup += ExtraWindup;
        if (bell != null) { Tolls = chained ? 0 : stage3 ? 2 : 1; if (Tolls == 2) windup += TollGap; WindLen = windup; }
        float speedMul = iai ? iaiSpeedMul : lungeSpeedMul;
        float reach = swords ? Mathf.Max(0.8f, melee.attackRange * 0.9f) : lungeReach;

        // 予兆：光ってためる（何をしてくるか分かるように）。居合は白く長く、ふつうの踏み込みは赤く短く
        if (bell == null) Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.1f);
        Color glow = iai ? new Color(0.85f, 0.95f, 1f, 0.7f) : new Color(1f, 0.3f, 0.2f, 0.55f);
        if (bell == null && chief == null) SkillFx.Burst(transform.position + Vector3.up * 0.3f, iai ? 1.6f : 1.1f, 0.4f, glow, windup, SkillFx.Glow);
        if (visual != null && bell == null && chief == null) visual.Flash(windup * 0.5f);
        // ★ 2026-12-20 共通の予告：縁が赤く光り、相手への線が満ちる（居合は白い線・長め。docs/BOSS_READABILITY_PLAN.md 案 E）
        Transform warnTo = EnemyTargets.For(transform.position, null); if (warnTo == null) warnTo = PlayerTransform;
        Color tellCol = iai && chief == null ? TellWhite : BossWarnMark.Red;
        TellStart(windup, tellCol);
        BossWarnMark warnLine = BossWarnMark.Line(transform, warnTo, iai ? 0.7f : 0.9f, windup, reach + 0.3f, 12f, tellCol);
        void Broken()   // 構え・走っている間に止められた：やめて下がる
        {
            InWindup = Rushing = lunging = false; chained = false; LungeK = 0f;
            if (warnLine != null) warnLine.Close(); TellEnd();
            Iai = false;
            if (bell != null) { StoppedAt = Time.time; BellToll.Choke(bell); } else if (chief != null) { StoppedAt = Time.time; ChiefFx.Choke(chief); } else SkillBreakFx.Shatter(transform.position + Vector3.up * 0.3f, glow);
            lungeTimer = lungeInterval * (phase2 ? phase2IntervalRate : 1f);
            state = State.Retreat; busy = false;
        }
        float t = 0f;
        InWindup = true;
        while (t < windup)
        {
            if (Dead) { if (warnLine != null) warnLine.Close(); TellEnd(); InWindup = false; busy = false; yield break; }
            // ★ 2026-12-18 構えの最中に崩された（すくんだ）：踏み込まずに下がる
            if (stopAsked || (enemy.Status != null && enemy.Status.Stunned)) { Broken(); yield break; }
            t += Time.deltaTime;
            LungeK = Mathf.Clamp(t / windup, 0.01f, 1f); WindT = t;
            if (bell != null && tolled < Tolls && t >= TollAt + tolled * TollGap) { tolled++; BellToll.Ring(bell, 0f); }
            if (bell != null && Tolls == 0 && t < 0.3f && warnTo != null) { Vector3 back = transform.position - warnTo.position; back.z = 0f; transform.position = ClampToView(transform.position + back.normalized * (1.1f / 0.3f) * Mathf.Lerp(1.6f, 0.4f, t / 0.3f) * Time.deltaTime); }   // 続けての 2 回目：抜いた勢いで下がって、もう一度来る
            yield return null;
        }
        InWindup = false; LungeK = 2f; float straw = 0f, glide = 0f;
        if (warnLine != null) warnLine.Close(); TellEnd();   // 放つ所で予告は消える
        if (chief != null) ChiefFx.Dash(chief, iai);
        else if (iai) SkillFx.Burst(transform.position + Vector3.up * 0.3f, 0.3f, 2.0f, new Color(0.9f, 0.97f, 1f, 0.6f), 0.25f, SkillFx.Ring);

        // 近づく：相手（分身・呼び出した動物がいればそちら）を追いかけて、届く所まで速く寄る
        Transform standIn = EnemyTargets.For(transform.position, null);
        Transform victim = standIn != null ? standIn : PlayerTransform;
        t = 0f; Rushing = true;
        float dist = float.MaxValue;
        while (t < lungeMaxSeconds && victim != null)
        {
            if (Dead) { Rushing = lunging = false; busy = false; yield break; }
            if (stopAsked) { Broken(); yield break; }
            if (enemy.Status != null && enemy.Status.Stunned) { yield return null; continue; }
            Vector3 to = victim.position - transform.position; to.z = 0f;
            dist = to.magnitude;
            if (dist <= reach) break;
            float pace = enemy.MoveSpeedNow * speedMul;
            if (bell != null) pace = Mathf.Max(pace, (glide = Mathf.Max(glide, dist - reach)) / GlideSeconds * Mathf.Lerp(0.5f, 1.25f, t / GlideSeconds));   // 間合いの外から始まっても、必ず届く（動き出しはゆっくり）
            transform.position += to.normalized * pace * Time.deltaTime;
            t += Time.deltaTime;
            if (chief != null && t >= straw) { straw = t + 0.04f; ChiefFx.Drag(chief, iai); }
            if (bell != null && t >= straw) { straw = t + 0.05f; BellToll.Glide(bell); }
            yield return null;
        }

        if (stopAsked) { Broken(); yield break; }
        Rushing = lunging = false;
        LungeK = 0f; ThrustAt = Time.time;
        // 斬る（Swordsman）：近接の武器を振る。居合は倍率を掛ける。振った後、少し間を置いてから退避
        if (swords && victim != null && !Dead)
        {
            if (dist <= reach + 0.4f) melee.StrikeNow(iai ? iaiDamageRate : lungeDamageRate);
            if (enemy.breaker != null) enemy.breaker.MarkRecovery();   // ★ 2026-12-18 振った後の戻り
            yield return new WaitForSeconds(iai ? 0.35f : 0.5f);
            Iai = false;
            if (ChainNext()) yield break;
            lungeTimer = lungeInterval * (phase2 ? phase2IntervalRate : 1f) - (chief != null ? (iai ? 0.3f : 0.25f) : 0f);   // 構えが延びた分は、次までの間隔から引く
            state = State.Retreat;
            busy = false;
            yield break;
        }

        // 突く（GateGuard）：届いていればダメージ
        if (victim != null && !Dead)
        {
            Vector3 to = victim.position - transform.position; to.z = 0f;
            dist = to.magnitude;
            Vector3 hitPos = Vector3.Lerp(transform.position, victim.position, 0.6f);
            MeleeImpactEffect.PlaySlash(hitPos + Vector3.up * 0.1f, to, WeaponElement.Physical, false);
            bool inReach = dist <= lungeReach + 0.4f;
            if (inReach && EnemyTargets.Alive(victim))
            {
                float damage = enemy.BasePower * lungeDamageRate;
                if (standIn != null) EnemyTargets.HitStandIn(victim, damage);
                else if (!SkillStatus.PlayerHidden)
                {
                    PlayerController pc = victim.GetComponent<PlayerController>();
                    if (pc != null) pc.TakeDamage(damage);
                }
            }
        }
        if (enemy.breaker != null) enemy.breaker.MarkRecovery();   // ★ 2026-12-18 突いた後の戻り
        if (bell != null) { yield return new WaitForSeconds(0.1f); if (!Dead) BellToll.Stab(bell.Muzzle); yield return new WaitForSeconds(StuckSeconds - 0.1f); }   // 槍が地面に刺さり、抜くまでが隙
        else yield return new WaitForSeconds(0.25f);
        if (ChainNext()) yield break;

        lungeTimer = lungeInterval * (phase2 ? phase2IntervalRate : 1f) - (bell != null ? TollExtra + (stage3 ? TollGap : 0f) : 0f);
        state = State.Retreat;
        busy = false;
    }

    // ★ 2026-12-18 3 段目：踏み込みを 2 回続ける（2 回目は構えが短い）。続けた後は戻る
    bool ChainNext()
    {
        if (!stage3 || chained || Dead) { chained = false; return false; }
        chained = true;
        StartCoroutine(Lunge());
        return true;
    }

    // 構えを変える（文字は出さない）：
    //   一瞬止まって身構える（スロー＋白く光る＋衝撃の輪が2重に広がる＋画面が少し揺れる）→ その後は赤い光をまとい続ける
    void EnterPhase2()
    {
        phase2 = true;
        if (weapons != null)
            foreach (EnemyWeapon w in weapons)
                if (w != null) w.cooldownScale = phase2FireRate;
        if (phase2SkillCdRate != 1f)
        {
            EnemySkillController sc = GetComponent<EnemySkillController>();
            if (sc != null)
                foreach (EnemySkillSlot slot in sc.skillSlots)
                    if (slot != null && slot.triggerType == SkillTriggerType.Cooldown) slot.cooldownOverride = slot.GetCooldown() * phase2SkillCdRate;
        }
        if (phase2SwayWidth > 0f) swayWidth = phase2SwayWidth;
        StartCoroutine(Phase2Act());
    }

    // ★ 2026-12-19 3 段目：スキルのクールタイムを縮め、すぐもう一度使えるようにする（樹の巫女の楔の結界）
    void EnterStage3Skills()
    {
        if (stage3SkillCdRate == 1f) return;
        EnemySkillController sc = GetComponent<EnemySkillController>();
        if (sc == null) return;
        foreach (EnemySkillSlot slot in sc.skillSlots)
            if (slot != null && slot.triggerType == SkillTriggerType.Cooldown)
            {
                slot.cooldownOverride = slot.GetCooldown() * stage3SkillCdRate;
                slot.cooldownTimer = slot.GetCooldown();
            }
    }

    SpriteRenderer aura;

    // ★ 2026-12-18 strong＝3 段目：大きくのけぞって後ろへ押され（ひるみ）、長めに止まり、光の輪が 3 重。まとう光が大きく濃くなる
    IEnumerator Phase2Act(bool strong = false)
    {
        busy = true;
        CodeFigureView figure = pattern == Pattern.Skirmisher ? CodeFigureView.For(enemy) : null;
        if (figure != null) { yield return Regrip(figure); yield break; }
        if (pattern == Pattern.GateGuard && CodeFigureView.For(enemy) != null) { yield return GateWound(CodeFigureView.For(enemy), strong ? 2 : 1); yield break; }
        if (pattern == Pattern.Swordsman && CodeFigureView.For(enemy) != null) { yield return ChiefWound(CodeFigureView.For(enemy), strong ? 2 : 1); yield break; }
        if (pattern == Pattern.Tamer && CodeFigureView.IsTamer(enemy)) { yield return TamerWound(CodeFigureView.For(enemy)); yield break; }
        Sound.Play(Sound.EnemySkill, 0.9f);
        if (strong) Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 1f, null, 0f);
        if (visual != null) visual.Flash(strong ? 0.5f : 0.35f);
        Vector3 c = transform.position + Vector3.up * 0.3f;
        Color ringCol = phase2Aura.a > 0.01f ? new Color(phase2Aura.r, phase2Aura.g, phase2Aura.b, 0.65f) : new Color(1f, 0.35f, 0.2f, 0.6f);
        SkillFx.Burst(c, 0.5f, strong ? 3.6f : 2.6f, ringCol, 0.5f, SkillFx.Ring);
        SkillFx.Burst(c, 0.3f, strong ? 2.0f : 1.4f, new Color(1f, 0.9f, 0.7f, 0.7f), 0.3f, SkillFx.Glow);
        if (strong)
        {
            SkillFx.Burst(c, 0.5f, 5f, new Color(1f, 1f, 1f, 0.5f), 0.4f, SkillFx.SoftRing);
            SkillParticles.Burst(c, ringCol, 16, 4f, 0.5f, 0.08f);
        }
        CameraShake.Shake(strong ? 0.2f : 0.12f, strong ? 0.35f : 0.25f);
        SlowMotion.Request(this, strong ? 0.25f : 0.35f);
        CodeFigureView gate = pattern == Pattern.GateGuard || pattern == Pattern.Swordsman || pattern == Pattern.Tamer ? CodeFigureView.For(enemy) : null;   // ★ 2026-12-26 門番：うなだれて光が消える → 伸び上がり、鐘のひびが開く（その後は少し開いたまま）
        Transform pl = PlayerTransform;
        Vector3 away = pl != null ? transform.position - pl.position : Vector3.up; away.z = 0f;
        away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.up;
        float t = 0f, dur = strong ? 0.7f : 0.45f;
        while (t < dur)
        {
            if (Dead) { SlowMotion.Release(this); busy = false; yield break; }
            float dt = Time.unscaledDeltaTime;
            if (gate != null) { gate.grip = t < dur * 0.5f ? 0f : 1f; if (t >= dur * 0.5f) gate.awake = true; }
            if (strong && t < 0.25f) transform.position = ClampToView(transform.position + away * (0.7f / 0.25f) * dt);   // のけぞって押される
            t += dt;
            yield return null;
        }
        SlowMotion.Release(this);
        if (gate != null) gate.grip = -1f;
        SkillFx.Burst(transform.position + Vector3.up * 0.3f, 0.8f, strong ? 2.8f : 2.0f, ringCol, 0.35f, SkillFx.Ring);
        if (strong && aura != null)
        {
            aura.transform.localScale *= 1.35f;
            phase2Aura.a = Mathf.Min(0.75f, phase2Aura.a * 1.4f);
        }
        else if (aura == null && phase2Aura.a > 0.01f && SkillFx.Glow != null)
        {
            // 体の後ろに出す（体と同じ描画の層で、順番を1つ手前に）
            SpriteRenderer body = visual != null ? visual.MainBody : null;
            string layer = body != null ? RenderLayers.GetName(body) : "Effect";
            int order = body != null ? body.sortingOrder - 1 : 0;
            aura = SkillFx.Make("BossAura", SkillFx.Glow, transform.position + Vector3.up * 0.2f, 1.6f, phase2Aura, layer, order, transform);
            aura.transform.localPosition = new Vector3(0f, 0.2f / Mathf.Max(0.0001f, transform.lossyScale.y), 0f);
        }
        busy = false;
    }

    // ★ 2026-12-26 鐘を被った門番の傷み（docs/CHAPTER1_REWORK.md §35）：自分の鐘を打つ（2/3 は 1 回、1/3 は 2 回）→ 最後の一打ちで、ひびが広がる・ふちが欠ける。光の輪・まとう光は出さない
    IEnumerator GateWound(CodeFigureView g, int tolls)
    {
        const float First = (float)GatekeeperFigure.WoundAt; float last = First + (tolls - 1) * TollGap, end = last + 0.7f; int rung = 0;
        for (float t = 0f; t < end && !Dead; t += Time.deltaTime)
        {
            g.grip = t; g.tolls = tolls;
            if (rung < tolls && t >= First + rung * TollGap)
            {
                rung++; BellToll.Ring(g, rung == tolls ? 1f : 0.5f);
                if (rung == tolls) { g.wear = tolls; g.awake = true; BellToll.Crack(g, tolls == 2); SlowMotion.Request(this, 0.4f); }
            }
            if (rung == tolls && t > last + 0.12f) SlowMotion.Release(this);
            yield return null;
        }
        SlowMotion.Release(this);
        g.grip = -1f; busy = false;
    }

    // ★ 2026-12-27 村長の傷み（docs/CHAPTER1_REWORK.md §36-3）：2/3 は上着が 1 枚ずり落ちて両手の構えに、1/3 は膝が落ち、剣を杖にして立ち上がる。光の輪・点滅・まとう光は出さない
    // ★ 2026-12-27 獣使いの HP 2/3：のけぞる → 前へ出ようとする獣を片手で止める → 自分が一歩前へ出る（白い点滅・紫の光は出さない）
    IEnumerator TamerWound(CodeFigureView v)
    {
        float end = enemy.HPRatio <= stage3SkillHpAt ? (float)TamerFigure.WoundStop : (float)TamerFigure.WoundEnd;   // もう 1/3 を切っていたら、すぐ目覚めへ
        System.Collections.Generic.List<EnemyController> pack = Beasts.EnemyBeastsIn(transform.position, 6f); EnemyController eager = null; float near = 99f;
        foreach (EnemyController b in pack) { if (b == null || b.IsDeadNow) continue; b.PauseMovement(end); SkillStatus.Of(b).HoldAttacks(end); float d = Vector2.Distance(b.transform.position, transform.position); if (d < near) { near = d; eager = b; } }
        v.wear = 1; v.tolls = eager != null ? 1 : 0; SkillStatus.Of(enemy).HoldAttacks(end + 0.2f); TamerFx.Hurt(v); SlowMotion.Request(this, 0.4f); bool halt = false, step = false;
        for (float t = 0f; t < end && !Dead; t += Time.deltaTime)
        {
            v.grip = t; if (t > 0.1f) SlowMotion.Release(this); Transform pl = PlayerTransform;
            Vector3 Toward(Vector3 from) { Vector3 d = pl != null ? pl.position - from : Vector3.down; d.z = 0f; return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.zero; }
            if (eager != null && !eager.IsDeadNow && t > 0.3f && t < 0.62f) eager.transform.position += Toward(eager.transform.position) * 1.3f * Time.deltaTime;   // 前へ出ようとする
            if (!halt && t >= (float)TamerFigure.WoundStop) { halt = true; TamerFx.Halt(v); }
            if (!step && t >= (float)TamerFigure.WoundStep) { step = true; v.awake = true; TamerFx.Step(v); }
            float s = (t - (float)TamerFigure.WoundStep) / 0.4f; if (s > 0f && s < 1f) transform.position = ClampToView(transform.position + Toward(transform.position) * 0.45f / 0.4f * Mathf.PI * 0.5f * Mathf.Sin(s * Mathf.PI) * Time.deltaTime);
            yield return null;
        }
        SlowMotion.Release(this); v.awake = true; v.grip = -1f; busy = false;
    }

    IEnumerator ChiefWound(CodeFigureView v, int n)
    {
        v.wear = n; v.tolls = n; SkillStatus.Of(enemy).HoldAttacks((float)(n == 2 ? ChiefFigure.WoundEnd2 : ChiefFigure.WoundEnd));
        ChiefFx.Hurt(v, n == 2); SlowMotion.Request(this, 0.4f); bool knelt = false, up = false;
        for (float t = 0f; t < (n == 2 ? ChiefFigure.WoundEnd2 : enemy.HPRatio <= stage3Hp ? 0.85f : ChiefFigure.WoundEnd) && !Dead; t += Time.deltaTime)   // もう 1/3 を切っていたら、続けて次の傷みへ
        {
            v.grip = t; if (t > 0.1f) SlowMotion.Release(this);
            if (n == 2 && !knelt && t >= 0.55f) { knelt = true; ChiefFx.Plant(v); }
            if (!up && t >= (n == 2 ? 2.08f : 1.22f)) { up = true; v.awake = true; ChiefFx.Rise(v, n == 2); }
            yield return null;
        }
        SlowMotion.Release(this); v.awake = true; v.grip = -1f; busy = false;
    }

    void LateUpdate()
    {
        if (aura == null) return;
        if (Dead) { Destroy(aura.gameObject); aura = null; return; }
        float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 6f);
        Color col = phase2Aura; col.a *= pulse;
        aura.color = col;
    }

    void OnDestroy() { SlowMotion.Release(this); }

    bool Dead => enemy == null || enemy.IsDeadNow;

    static Transform PlayerTransform
    {
        get
        {
            if (PlayerController.Current != null) return PlayerController.Current.transform;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            return p != null ? p.transform : null;
        }
    }

    // 画面の内側に収める（端から margin だけ内側）
    [HideInInspector] public float sideMargin = 0f;   // 左右だけ、さらに内側へ（足元の陣が画面の端で切れないように）
    Vector3 ClampToView(Vector3 pos, float margin = 0.7f)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return pos;
        Vector3 c = cam.transform.position;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        float mx = Mathf.Min(margin + sideMargin, halfW * 0.8f);
        pos.x = Mathf.Clamp(pos.x, c.x - halfW + mx, c.x + halfW - mx);
        pos.y = Mathf.Clamp(pos.y, c.y - halfH + margin, c.y + halfH - margin);
        return pos;
    }
}
