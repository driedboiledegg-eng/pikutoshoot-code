using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ スキルの土台（2026-10-21：プレイヤーと敵で一つの仕組みにまとめた）
//   ・同じスキルの Prefab を、プレイヤーも敵も使う。違いは「使い手」（ISkillCaster）だけ
//   ・プレイヤー：ボタン（SkillButtonUI）や自動発動（AutoSkillBase）で使う。MPを使う
//   ・敵：EnemySkillController が Prefab を作り、使い手を敵にして CastByAI() で使わせる。MPは使わない
public abstract class SkillBase : MonoBehaviour
{
    [Header("=== スキル基本設定 ===")]
    [Tooltip("スキルの名前")]
    public string skillName = "スキル";

    [Tooltip("クールタイム（秒）")]
    public float cooldown = 5f;

    [Tooltip("MP消費量（0なら消費なし）")]
    public int mpCost = 0;

    [Tooltip("★ HP消費（最大HPに対する割合。0.15なら15%）。HPは1より下げない")]
    [Range(0f, 0.9f)] public float hpCostRatio = 0f;

    [Header("=== 準備・余韻時間（秒）===")]
    [Tooltip("発動するまで力をためる時間。0なら従来通り即座に発動する\n" +
             "この間、予兆の演出をOnPrepareStart()で再生できる")]
    public float prepareDuration = 0f;

    [Tooltip("発動後、クールタイムが始まるまでの余韻時間。\n" +
             "0なら従来通り発動直後にクールタイムが始まる")]
    public float postActivateDuration = 0f;

    [Header("=== 敵が使う時の「ため」（2026-10-22）===")]
    [Tooltip("敵が使う前に、足を止めてモーション・スキル名・集まる光を見せる時間（秒）。\n" +
             "マイナスならスキルごとの決まった値")]
    public float enemyWindup = -1f;

    // スキルごとの「ため」の長さ（子クラスで上書きする）
    protected virtual float DefaultEnemyWindup => 0.6f;
    // ★ 2026-11-14 敵の「ため」を全部まとめて長くする倍率（すくませて取りやめさせる・ために叩く戦い方が生まれたので、見てから動ける長さに）
    //   自分で予告するスキル（幻猪の突進の身がまえ）も、この倍率を掛ける
    public const float EnemyWindupMul = 1.7f;   // 2026-12-10 1.4 → 1.7（開発者「ためは敵味方ともにもう少し長く」）
    float EnemyWindup => (enemyWindup >= 0f ? enemyWindup : DefaultEnemyWindup) * EnemyWindupMul;

    // 敵が「ため」の間にするモーション（子クラスで上書きする）
    protected virtual EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.None;

    // ★ 使う時に足元に出す魔法陣の形（null なら出さない）
    //   （前からあるスキルは自分の演出があるので出さない。1章のスキルが上書きする）
    protected virtual MagicCircleTextures.Style? CastCircle => null;

    // ★ 2026-11-14 敵が使う時に魔法陣を出すか（§1-4：動物のスキルは出さない。人間・ボスは出してよい）
    protected virtual bool EnemyUsesCircle => true;

    // スキルの色（魔法陣・光の粒）
    protected virtual Color SkillColor => EnemySkillEffect.ColorFor(skillData);

    // ━━━ ★ 2026-10-28：使う前の「ため」と、放つ瞬間の演出（SkillCastFx）━━━
    //   CastMotif：ための種類（子クラスで上書きする）　PlayerChargeTime：プレイヤーがためる秒数（自動は短め）
    //   BeginChargeFx を上書きすると、専用の「ため」を足せる（幻の猪が魔法陣からせり上がる など）
    protected virtual SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Arcane;
    protected virtual float PlayerChargeTime => IsAuto ? 0.3f : 0.5f;
    protected virtual Vector2 CastAim
    {
        get { Transform t = NearestOpponent(); return t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up; }
    }
    // ★ 2026-12-26 敵が使う時、光の輪・集まる粒を出さず、体の動きとドットのかけらだけで見せるか（コードで描く 1 章の動物）
    protected virtual bool BodyOnly => false;
    protected CodeFigureView DrawnCaster => caster is EnemySkillCaster dc && dc.Enemy != null ? CodeFigureView.For(dc.Enemy) : null;
    protected SkillCastFx.Look CastLook() => new SkillCastFx.Look
    {
        motif = CastMotif, color = SkillColor, circle = CastCircle ?? MagicCircleTextures.Style.Rune,
        icon = skillData != null ? skillData.iconSprite : null, plain = BodyOnly, enemy = IsEnemyCast, auto = IsAuto, aim = CastAim,
    };
    protected virtual SkillCastFx.Charge BeginChargeFx(float duration) =>
        SkillCastFx.Begin(CastLook(), CasterTransform, CasterPosition, duration);

    // ━━━ ★ 狙いの補助（2026-10-23）：スキルを選んでいる間だけ出す ━━━
    //   範囲のスキルは PreviewRadius（効く半径）を返すと、使い手の周りに円が出る。
    //   向きを選ぶスキル（猪・狐）は ShowAimPreview / UpdateAimPreview を上書きして帯を出す
    public virtual float PreviewRadius => 0f;
    SkillAimPreview aimPreview;
    protected SkillAimPreview AimPreview
    {
        get
        {
            if (aimPreview == null) aimPreview = SkillAimPreview.Create(transform, SkillColor);
            return aimPreview;
        }
    }
    public virtual void ShowAimPreview(bool on)
    {
        if (!on) { if (aimPreview != null) aimPreview.Hide(); return; }
        float r = PreviewRadius;
        if (r > 0f && CasterAlive) AimPreview.ShowCircle(CasterTransform, r);
    }
    // 指でなぞった向き（画面上の向き）
    public virtual void UpdateAimPreview(Vector2 screenDirection) { }

    // ━━━ ★ 2026-10-31 選んでいる間に白く点滅させる相手（効き目が届く物。SkillTargetHighlight）━━━
    //   既定は自分（回復・守り・強化）。攻撃のスキル・武器を強めるスキルは、それぞれ上書きする
    public virtual void CollectHighlights(List<Component> into)
    {
        PlayerController p = HighlightPlayer;
        if (p != null) into.Add(p);
    }
    protected PlayerController HighlightPlayer => caster is PlayerSkillCaster pc ? pc.Player : null;
    // 自分の武器（回っている物すべて）
    protected static void AddPlayerWeapons(List<Component> into)
    {
        if (WeaponSlotManager.Instance == null) return;
        foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
            if (w != null && w.gameObject.activeInHierarchy) into.Add(w);
    }
    // 狙いの帯が出ていれば、その向き（ワールド）
    protected bool AimPreviewDirection(out Vector2 d)
    {
        d = Vector2.zero;
        if (aimPreview == null || !aimPreview.Visible) return false;
        d = aimPreview.Direction;
        return d.sqrMagnitude > 0.0001f;
    }
    // 近い相手から順に count 体
    protected List<Component> NearestOpponents(float range, int count)
    {
        List<Component> list = SkillEffects.OpponentsIn(caster, CasterPosition, range);
        Vector3 from = CasterPosition;
        list.Sort((a, b) => Vector2.Distance(from, a.transform.position).CompareTo(Vector2.Distance(from, b.transform.position)));
        if (list.Count > count) list.RemoveRange(count, list.Count - count);
        return list;
    }
    // 効く半径に、レベルの範囲の倍率を掛ける
    // ★ 2026-10-28：詳細に出す「効き目」（名前と値）。lv はそのレベルのデータ、level は Lv の数字。
    //   スキルの設定（Prefab の値）とレベルから計算する。強化の画面（Prefab のまま）でも戦闘中でも同じ物を出す
    public virtual void Describe(List<(string label, string value)> o, SkillLevelData lv, int level) { }
    // ★ 2026-10-28：強化の画面で「範囲」「持続」を出すか（プレイヤーが使う時に、その値で何かが変わるスキルだけ true）
    //   号令の範囲（味方にかける広さ）などは、プレイヤーには味方がいないので出さない
    public virtual bool PlayerUsesRange => false;
    public virtual bool PlayerUsesDuration => false;
    // ★ 2026-10-28：使った結果（自分にかかる強化・守り・回復の合計）。詳細の画面で「今 → 使うと」を出すのに使う。
    //   power・speed・taken は掛ける倍率（重ねがけは掛け算）。heal は回復の合計（すぐ＋持続）。maxHP は使い手の最大HP
    public struct Outcome { public float power, speed, taken, heal, duration, crit, magicTaken, mp; public int guard; }
    protected static Outcome Neutral => new Outcome { power = 1f, speed = 1f, taken = 1f, magicTaken = 1f };
    public virtual bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o) { o = Neutral; return false; }

    protected static float Rng(SkillLevelData lv) => lv != null ? lv.rangeMultiplier : 1f;
    protected static float Dur(SkillLevelData lv) => lv != null ? lv.durationMultiplier : 1f;
    protected static string Sec(float s) => $"{s:0.#}秒";
    protected static string Mul(float m) => $"×{m:0.##}";
    protected static string Pct(float r) => $"{r * 100f:0}%";

    protected float LeveledRadius(float r) => r * (LevelData != null ? LevelData.rangeMultiplier : 1f);
    // 真似る敵のモーション（SkillMimicGhost）
    public EnemyPartsVisual.SkillPose MimicPose => EnemyPose;

    protected virtual void OnDestroy()
    {
        if (aimPreview != null) Destroy(aimPreview.gameObject);
        PlayerSkills.Remove(this);
    }

    // 現在のスキルレベル
    [HideInInspector]
    public int currentLevel = 1;

    // ★ 2026-11-13 スキルの紋（docs/SKILL_ENGRAVING_PLAN.md）
    //   Channels：このスキルが通る経路（紋の候補を決める）。基底の既定は「発動」だけ。DragSkillBase はダメージ。
    //   数値で中身が決まる共通クラス（BlessingSkill・VolleySkill）は数値から出す。専用クラスは 1 行の上書き
    public virtual SkillChannel Channels => SkillChannel.Cast;
    public SkillEngraveRuntime Engrave => caster != null && caster.Engrave != null ? caster.Engrave : SkillEngraveRuntime.None;
    // 補の紋（威力・範囲・持続・回復）は、段のデータの写しに掛けて LevelData として返す（スキル側のコードは触らない）
    SkillLevelData engravedLevel; int engravedFor = -1;
    SkillLevelData Engraved(SkillLevelData raw)
    {
        if (raw == null) return null;
        SkillEngraveRuntime e = Engrave;
        if (!e.Any) return raw;
        if (engravedLevel != null && engravedFor == currentLevel) return engravedLevel;
        SkillLevelData c = new SkillLevelData
        {
            upgradeCost = raw.upgradeCost, mpCost = raw.mpCost, cooldown = raw.cooldown,
            baseDamage = raw.baseDamage * e.PowerMul, attackReferenceRate = raw.attackReferenceRate * e.PowerMul,
            baseHeal = raw.baseHeal * e.HealMul, hpReferenceRate = raw.hpReferenceRate * e.HealMul,
            rangeMultiplier = raw.rangeMultiplier * e.RangeMul, durationMultiplier = raw.durationMultiplier * e.DurationMul,
            unlockedEffects = raw.unlockedEffects, levelDescription = raw.levelDescription,
        };
        engravedLevel = c; engravedFor = currentLevel;
        return c;
    }
    // ★ 2026-12-10 プレイヤーのためを全部まとめて長くする倍率（開発者「ためは敵味方ともにもう少し長く」。ため・開始・終わりが見て分かるように）
    public const float PlayerChargeMul = 1.3f;
    protected float ChargeTime => PlayerChargeTime * PlayerChargeMul * Engrave.ChargeMul;   // 便利「即応」
    // 自動の条件（気配）：HP の境目と近さに掛ける
    protected float AutoHp(float ratio) => ratio > 0f ? Mathf.Min(0.99f, ratio + Engrave.AutoHpBonus) : ratio;
    protected float AutoNear(float range) => range * Engrave.AutoNearMul;
    // ★ 2026-11-18 自動のスキルの条件に入れる：プレイヤーの MP が足りるか（足りない時に音だけ鳴って出ない、を防ぐ。敵はいつも true）
    protected bool PlayerHasMP => IsEnemyCast || mpCost <= 0 || !(caster is PlayerSkillCaster pc) || pc.Player == null
        || pc.Player.CurrentMP >= PlayerSkillCaster.CostNow(mpCost);

    // スキルデータへの参照
    [HideInInspector]
    public SkillData skillData;

    // ★ 敵が使う時：回復・守りなどを誰に使うか（プレイヤーは自分だけ）
    [HideInInspector]
    public SkillTargetType supportTarget = SkillTargetType.Self;

    // ★ 敵が使う時：弾の速さの倍率（プレイヤーより遅くして避けられるようにする）
    [HideInInspector]
    public float projectileSpeedScale = 1f;

    // 内部変数
    // ━━━ ★ 2026-11-14 ストック（ため回数）━━━
    //   MaxStocks 個まで貯まり、貯まっている分はクールタイムを待たずに続けて使える。各ストックのクールタイムは独立して減る。
    //   同じスキルを 2 つ装備すると札は 1 枚にまとまり（SkillSlotManager が AddSibling）、ストックは合わせた数になる
    //   （2 つ貯まるスキルを 2 つなら 4）。札の本体のストックが無い時は、重ねた方が自分の性能（レベル・枠）で使う
    protected virtual int MaxStocks => 1;
    float[] stockTimers;                                   // 各ストックの残りクールタイム（0 以下＝貯まっている）
    readonly List<SkillBase> siblings = new List<SkillBase>();   // 札を持つ本体だけが持つ：重ねた分
    public void AddSibling(SkillBase s) { if (s != null && s != this && !siblings.Contains(s)) siblings.Add(s); }
    void EnsureStocks()
    {
        int n = Mathf.Max(1, MaxStocks);
        if (stockTimers == null) stockTimers = new float[n];
        else if (stockTimers.Length != n)
        {
            float[] a = new float[n];
            for (int i = 0; i < Mathf.Min(n, stockTimers.Length); i++) a[i] = stockTimers[i];
            stockTimers = a;
        }
    }
    public int Stocks { get { EnsureStocks(); int c = 0; foreach (float t in stockTimers) if (t <= 0f) c++; return c; } }
    public int MaxStockCount { get { EnsureStocks(); return stockTimers.Length; } }
    public int TotalStocks { get { int c = Stocks; foreach (SkillBase s in siblings) if (s != null) c += s.Stocks; return c; } }
    public int TotalMaxStocks { get { int c = MaxStockCount; foreach (SkillBase s in siblings) if (s != null) c += s.MaxStockCount; return c; } }
    bool isOnCooldown => Stocks == 0;                      // 自分のストックが 1 つも無い
    // 次に貯まるまでの残り（貯まっている物があれば 0）
    float NextStockTimer { get { EnsureStocks(); float m = float.MaxValue; foreach (float t in stockTimers) { if (t <= 0f) return 0f; m = Mathf.Min(m, t); } return m; } }
    // ストックを 1 つ使う（貯まっている物が無ければ、いちばん早く戻る物を入れ直す＝今まで通り）
    void UseStock()
    {
        EnsureStocks();
        int pick = -1;
        for (int i = 0; i < stockTimers.Length; i++) if (stockTimers[i] <= 0f) { pick = i; break; }
        if (pick < 0) { pick = 0; for (int i = 1; i < stockTimers.Length; i++) if (stockTimers[i] < stockTimers[pick]) pick = i; }
        stockTimers[pick] = cooldown;
    }
    // ★ 2026-11-14 重ねた分へ渡す時に狙いを写す（DragSkillBase が向きを写す）
    protected virtual void CopyAimFrom(SkillBase other) { }

    // ━━━ ★ 2026-11-14 効き目が終わってからクールタイムを数える（§1-8。化かし・星降り・荒熊・祈りの灯・号令・獣使いの笛・羽隠れ）━━━
    //   OnActivate の中で HoldCooldown(効き目の秒数) を呼ぶと、その間はストックを使わず（札は「効き目の残り」を出す）、終わってから数え始める。
    //   ExtendEffect で延ばせる（号令 Lv5 の勢い）
    float effectUntil = -1f, effectStart = -1f;
    Coroutine effectRoutine;
    // ★ 2026-11-14 効き目の間にもう一度使えるか（既定：使えない。2026-11-18：祈りの灯が自動になり、今は true のスキルは無い）
    protected virtual bool CanRecastDuringEffect => false;
    protected void HoldCooldown(float seconds)
    {
        if (seconds <= 0f) return;
        if (effectUntil <= Time.time) effectStart = Time.time;
        effectUntil = Mathf.Max(effectUntil, Time.time + seconds);
    }
    // 効き目の進み（0 → 1。札の時計）
    public float EffectProgress
    {
        get
        {
            if (effectUntil <= Time.time) return 0f;
            float total = effectUntil - effectStart;
            return total > 0f ? Mathf.Clamp01((Time.time - effectStart) / total) : 0f;
        }
    }
    bool EffectBlocks => !IsEnemyCast && !CanRecastDuringEffect && EffectLeft > 0f;
    public bool CanRecastNow => CanRecastDuringEffect;
    // ★ 2026-11-16 3章 §10 王の玉座：効き目の間にもう一度押すと、早めに切り上げる（立ち上がる）。押せる時だけ true を返し、OnPressedAgain で切り上げる
    protected virtual bool CanPressAgain => false;
    protected virtual void OnPressedAgain() { }
    public bool PressAgainNow => !IsEnemyCast && effectUntil > Time.time && CanPressAgain;
    protected void ExtendEffect(float seconds) { if (effectUntil > Time.time) effectUntil += Mathf.Max(0f, seconds); }
    // ★ 2026-11-16 3章：効き目を今終わらせる（終わる時が決まっていない物：鍛え直しの熱を早く使い切った など。ここから CT を数える）
    protected void EndEffectNow() { if (effectUntil > Time.time) effectUntil = Time.time; }
    public float EffectLeft
    {
        get
        {
            float m = effectUntil > Time.time ? effectUntil - Time.time : 0f;
            foreach (SkillBase s in siblings) if (s != null && s.effectUntil > Time.time) m = Mathf.Max(m, s.effectUntil - Time.time);
            return m;
        }
    }
    IEnumerator UseStockAfterEffect()
    {
        while (Time.time < effectUntil) yield return null;
        effectRoutine = null;
        UseStock();
        if (!IsEnemyCast && !IsPassive) PlayerSkillUsed?.Invoke(this);
    }

    // ━━━ ★ 2026-11-14 予告（ため）の共通の入口（黒羽の群れの妨害。docs/SKILL_ENGRAVING_PLAN.md §5）━━━
    //   共通のため（ActivateWithTiming）は BeginWindup → WindupRunning で待つ。自分で予告するスキル（幻猪の突進など）も
    //   同じ 2 つを使えば、外から DelayWindup で延ばせる。延ばした時の見た目は OnWindupExtended（既定：魔法陣とアイコンがぶれる）
    bool windingUp;
    float windupLeft;
    MagicCircleFx windupCircle;              // 共通のための魔法陣（敵）
    protected EnemyPartsVisual windupParts;  // 構えを取っている部品（延ばす時に構えも延ばす）
    public bool IsWindingUp => windingUp;
    public float WindupLeft => windingUp ? windupLeft : 0f;
    public float WindupTotal { get; private set; }   // ★ 2026-11-14 ボスのバーの上の印が「ための進み」を出すため（延ばした分も足す）
    protected void BeginWindup(float seconds) { windingUp = seconds > 0f; windupLeft = Mathf.Max(0f, seconds); WindupTotal = windupLeft; }
    protected bool WindupRunning
    {
        get
        {
            if (!windingUp) return false;
            windupLeft -= Time.deltaTime;
            if (windupLeft > 0f) return true;
            windingUp = false; windupLeft = 0f;
            return false;
        }
    }
    protected void EndWindup() { windingUp = false; windupLeft = 0f; }
    // 予告の残りを延ばす（予告中でなければ false）
    public bool DelayWindup(float seconds)
    {
        if (!windingUp || seconds <= 0f) return false;
        windupLeft += seconds; WindupTotal += seconds;
        if (pendingCharge != null) pendingCharge.Extend(seconds);
        if (windupCircle != null) windupCircle.Extend(seconds);
        if (windupParts != null) windupParts.ExtendPose(seconds);
        if (caster is EnemySkillCaster ec && ec.Enemy != null) ec.Enemy.PauseMovement(windupLeft + 0.15f);
        else if (!IsEnemyCast) SkillMimicGhost.ExtendHold(seconds);   // ★ 2026-11-14 頭上の魂も構えを続ける
        OnWindupExtended(seconds);
        return true;
    }
    protected virtual void OnWindupExtended(float seconds)
    {
        if (pendingCharge != null) pendingCharge.Wobble();
        if (windupCircle != null) windupCircle.Wobble();
    }
    // ★ 2026-11-14 敵の共通のため（予告）の間にすくんだら取りやめる（黒羽の群れなど。スキルごとに選ぶ）
    protected virtual bool StunCancelsWindup => false;
    // ★ 2026-12-18 ボスの崩し：共通のため（予告）の最中なら、すくみで取りやめない技も砕いてやめる
    bool breakRequested;
    public void BreakWindup() { if (windingUp && IsEnemyCast) breakRequested = true; }
    bool EnemyStunnedNow => caster is EnemySkillCaster ec && ec.Enemy != null && ec.Enemy.Status != null && ec.Enemy.Status.Stunned;
    // プレイヤーのスキル本体の一覧（ため中かを外から知るため。SetCaster で入り、消える時に抜ける）
    public static readonly List<SkillBase> PlayerSkills = new List<SkillBase>();

    // ★ 準備中〜余韻中はtrue。この間は多重発動させない
    private bool isBusy = false;

    // 使い手（プレイヤーか敵）
    protected ISkillCaster caster;

    // プレイヤーへの参照（使い手がプレイヤーの時だけ入る。敵が使う時は null）
    protected PlayerController player;

    // ★ AIが使う（敵）。自動発動スキルも自分では発動せず、EnemySkillController に任せる
    protected bool aiControlled = false;

    // 外から読めるプロパティ
    // 札の見た目用：重ねた分も含めて、どれかが貯まっていれば 0
    public float CooldownRatio
    {
        get
        {
            if (TotalStocks > 0 || cooldown <= 0f) return 0f;
            float m = NextStockTimer;
            foreach (SkillBase s in siblings) if (s != null) m = Mathf.Min(m, s.NextStockTimer);
            return Mathf.Clamp01(m / cooldown);
        }
    }
    public bool IsReady => TotalStocks > 0 && !isBusy && !EffectBlocks;
    public ISkillCaster Caster => caster;
    public bool IsEnemyCast => caster != null && caster.IsEnemySide;

    // ★ 自動発動のスキルか（AutoSkillBase が true にする。ボタンを作らない）
    public virtual bool IsAuto => false;

    // ★ 2026-10-28：常に効いているスキルか（ボタンを作らない・MPもクールタイムも使わない。効き目はスキル自身が毎フレーム保つ）
    public virtual bool IsPassive => false;

    // ★ 自動発動を止めているか（プレイヤーが印をタップして選ぶ。スキル名ごとに覚える。2026-10-23）
    public bool AutoOff
    {
        get => PlayerPrefs.GetInt(AutoOffKey, 0) == 1;
        set { PlayerPrefs.SetInt(AutoOffKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }
    string AutoOffKey => "AutoSkillOff_" + (skillData != null ? skillData.name : skillName);

    // ★ クールタイムを後から外部で開始するか（ペット召喚など用）
    // trueにするとOnActivate後に自動でクールタイムが始まらない
    protected bool manualCooldown = false;

    // ─── 使い手 ───
    protected bool CasterAlive => caster != null && caster.IsAlive;
    protected Vector3 CasterPosition => CasterAlive ? caster.Position : transform.position;
    protected Transform CasterTransform => CasterAlive ? caster.Transform : transform;

    // ★ 使い手を決める（敵が使う時は、Prefab を作った直後に EnemySkillController が呼ぶ）
    public void SetCaster(ISkillCaster newCaster, bool byAI)
    {
        caster = newCaster;
        aiControlled = byAI;
        player = newCaster is PlayerSkillCaster pc ? pc.Player : null;
        if (newCaster is PlayerSkillCaster own) own.Skill = this;   // ★ 2026-11-21 効き目の見分け：どのスキルの当たりか
        if (player != null && !PlayerSkills.Contains(this)) PlayerSkills.Add(this);   // ★ 2026-11-14
    }

    protected virtual void Start()
    {
        FindPlayer();
    }

    void FindPlayer()
    {
        if (caster != null) return;

        PlayerController p = null;
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) p = playerObj.GetComponent<PlayerController>();
        if (p == null) p = FindObjectOfType<PlayerController>();
        if (p != null) SetCaster(new PlayerSkillCaster(p), false);
    }

    protected virtual void Update()
    {
        if (caster == null) FindPlayer();

        // ★ 2026-11-14 ストックごとに独立して戻る
        EnsureStocks();
        for (int i = 0; i < stockTimers.Length; i++)
            if (stockTimers[i] > 0f) stockTimers[i] = Mathf.Max(0f, stockTimers[i] - Time.deltaTime * EngraveRuntime.CastSpeed);   // ★ 2026-11-12 刻印「詠唱の加速」
        if (isOnCooldown) return;

        // ★ 自動発動：条件を満たしたら自分で使う（敵が使う時は EnemySkillController が決める）
        //   2026-10-25：プレイヤーの自動スキルは、同時に発動しない（同じスキルを2つ付けていても、攻撃のスキルでも、前の発動が終わってから）
        if (IsAuto && !aiControlled && !isBusy && CasterAlive && !AutoOff
            && Time.time >= playerAutoNextTime && CheckCondition())
        {
            playerAutoNextTime = Time.time + Mathf.Max(AutoGap, prepareDuration + postActivateDuration + 0.3f);
            Sound.Play(Sound.SkillAuto, 0.8f);   // 自動のスキルは、skill_auto を置いた時だけ鳴る（元は音なし）
            Activate(playSound: false);
            BattleEvents.RaisePlayerAutoSkillFired(this);   // ★ 2026-11-15 初めての時の知らせ「〜：自動発動」
        }
    }

    // プレイヤーの自動スキルの、次に発動してよい時刻（全部の自動スキルで共有）
    static float playerAutoNextTime;
    const float AutoGap = 1.2f;

    // 自動発動の条件（AutoSkillBase の子クラスで上書きする）
    protected virtual bool CheckCondition() => true;

    // ボタンから使う
    public void TryActivate()
    {
        if (!IsEnemyCast)
            Sound.Play(Sound.SkillCast, 1f, AudioManager.Instance != null ? AudioManager.Instance.skillSE : null);
        Activate(playSound: true);
    }

    // ★ 敵（AI）が使う。クールタイム・使う確率は EnemySkillController が管理する
    //   自動発動のスキルは条件（HPが減った・相手が近い など）を満たした時だけ使う。使えたら true
    public bool CastByAI()
    {
        if (isBusy || !CasterAlive || IsPassive) return false;
        if (IsAuto && !CheckCondition()) return false;
        if (!AIWantsToCast()) return false;
        AimForAI();
        Activate(playSound: false, ignoreCooldown: true);
        return true;
    }

    // ★ 2026-10-26：プレイヤーのスキル自動モード（AutoBattle）が使う。敵の AI と同じ狙い方（いちばん近い相手）で、
    //   クールタイム・MP はふつうに使う。発動できたら true
    public bool CastAuto()
    {
        if (IsAuto || IsPassive || IsEnemyCast || !IsReady || !CasterAlive) return false;
        if (!AIWantsToCast()) return false;
        AimForAI();
        bool cast = Activate(playSound: true);
        if (cast) Sound.Play(Sound.SkillCast, 1f, AudioManager.Instance != null ? AudioManager.Instance.skillSE : null);
        return cast;
    }

    // 相手が r の中にいるか（自動モードで、攻撃のスキルを空振りしないように）
    public bool HasOpponentWithin(float r) => NearestOpponent(r) != null;

    // ★ AIが今使うべきか（遠吠え：プレイヤーが近い時だけ など）。false なら次のフレームでまた試す
    protected virtual bool AIWantsToCast() => true;

    // ★ AIが使う前に狙いを決める（ドラッグで狙うスキルは DragSkillBase が上書きする）
    protected virtual void AimForAI() { }

    // 返り値：発動した（ため・準備に入った）か
    bool Activate(bool playSound, bool ignoreCooldown = false)
    {
        if (caster == null) FindPlayer();

        // ★ 2026-11-16 効き目の間にもう一度押した（王の玉座：立ち上がる）。MP もストックも使わない
        if (!ignoreCooldown && PressAgainNow) { OnPressedAgain(); return false; }

        // ① ストックが無ければ発動しない。重ねた方に貯まっていれば、そちらが（自分の性能で）使う
        if (isOnCooldown && !ignoreCooldown)
        {
            foreach (SkillBase s in siblings)
                if (s != null && s.Stocks > 0 && !s.isBusy) { s.CopyAimFrom(this); return s.Activate(playSound, false); }
            return false;
        }
        // ★ 2026-11-14 効き目が続いている間は使えない（化かし・星降りなどを押し放題にしない。重ねてよい物＝祈りの灯だけ別）
        if (EffectBlocks && !ignoreCooldown) return false;
        // ★ 2026-11-02 5章 沈黙：使えない
        if (!IsPassive && caster != null && Chapter5Field.IsSilenced(caster.Transform))
        {
            if (playSound) SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, new Color(0.6f, 0.4f, 0.8f, 0.9f), 6, 1.5f, 0.3f, 0.08f);
            return false;
        }

        // ★ 準備中・余韻中（多重発動防止）
        if (isBusy) return false;

        // ② MPが足りるかチェック（敵はMPを使わない）
        if (mpCost > 0 && caster != null && !caster.ConsumeMP(mpCost))
        {
            if (playSound) GameLog.Verbose(skillName + " MPが足りない！ 必要:" + mpCost);
            return false;
        }

        // ★ HPを払う（荒熊の怒りなど）
        if (hpCostRatio > 0f && caster != null)
            caster.PayHP(caster.MaxHP * hpCostRatio);

        // ★ 準備時間・余韻時間が設定されていなければ、従来通り即座に発動する
        bool playerCharge = !IsEnemyCast && prepareDuration <= 0f && ChargeTime > 0f;   // ★ 2026-10-28 プレイヤーもためる
        if (prepareDuration > 0f || postActivateDuration > 0f || (IsEnemyCast && EnemyWindup > 0f) || playerCharge)
        {
            timingRoutine = StartCoroutine(ActivateWithTiming());
        }
        else
        {
            NotifyActivation();
            if (!BodyOnly) PlayCastBurst();
            if (IsEnemyCast && CasterAlive && !BodyOnly) SkillCastFx.ReleaseOnly(CastLook(), CasterPosition);   // ★ ためない敵のスキルも、放つ瞬間ははじける
            PlayEnemyRelease();
            InvokeActivate();
            BeginCooldown();
        }
        return true;
    }

    // ★ 発動を知らせる（SkillAnnounce。前は頭の上にスキル名の文字 → 2026-12-09 カードと帯 → 2026-12-10 ふだん見ている所で自然に）
    //   自分：下の枠が光って光の筋が自機へ／敵：構えの間、縁がスキルの色に光り頭の上に紋章（放つと弾ける）／ボスは初めての大技だけ寄って名前
    protected virtual void NotifyActivation()
    {
        if (IsEnemyCast)
        {
            Sound.Play(Sound.EnemySkill);
            Color ec = SkillColor;
            Announce(ec);
            if (!BodyOnly) EnemySkillEffect.Burst(CasterPosition, ec);
            return;
        }
        NotifyPlayerUse();
    }

    // ★ プレイヤーが使った時（2026-10-23）：そのスキルを持つ敵の魂が結晶の頭の上に現れ、同じ構えで真似る（SkillMimicGhost）
    //   2026-12-10 どのスキルかは、下の枠が光って自機へ光が飛ぶ形で見せる（SkillAnnounce）
    protected void NotifyPlayerUse()
    {
        Color c = SkillColor;
        if (c.a < 0.5f) c.a = 1f;
        Announce(c);
        float d = prepareDuration > 0f ? prepareDuration : ChargeTime;
        if (ShowMimicGhost) SkillMimicGhost.Play(skillData, CasterTransform, EnemyPose, d, IsAuto, c);
    }

    // ★ 2026-12-09 頭上の魂を出すか（持ち主の姿をスキル自身が呼び出すもの＝急降下の光の鷹などは、姿がかぶるので出さない）
    protected virtual bool ShowMimicGhost => true;

    // 敵の紋章（放つ時に弾け、取りやめたら落ちる）と、敵の構えの秒
    SkillAnnounce.Handle announce;
    float announceWindup;
    void Announce(Color c)
    {
        c.a = 1f;
        float w = announceWindup; announceWindup = 0f;
        if (announce != null) announce.Cancel();
        announce = SkillAnnounce.Play(new SkillAnnounce.Info
        {
            enemy = IsEnemyCast,
            icon = skillData != null ? skillData.iconSprite : null, name = skillName, color = c,
            caster = CasterAlive ? CasterTransform : null,
            boss = caster is EnemySkillCaster bc ? bc.Enemy : null,
            skill = this, windup = w,
        });
    }
    void CancelAnnounce() { if (announce != null) { announce.Cancel(); announce = null; } }

    // ★ 準備時間→発動→余韻時間→クールタイム開始、の流れを行うコルーチン
    // ★ 2026-10-30 敵の使い手が倒れた時：ため中ならその場でやめて消える。
    //   放った後の効き目（落石の影・岩など、スキル本体が後で片付ける物）は、終わるまで待ってから本体を消す
    //   （以前は敵と一緒に本体がすぐ消え、片付けられなかった影や岩が残っていた）
    Coroutine timingRoutine;
    SkillCastFx.Charge pendingCharge;
    bool charging;
    public void ReleaseFromDeadCaster(float linger = 10f)
    {
        if (IsPassive) { Destroy(gameObject); return; }
        if (charging)
        {
            if (timingRoutine != null) StopCoroutine(timingRoutine);
            if (pendingCharge != null) pendingCharge.Cancel();
            CancelAnnounce(); OnChargeCancelled();
            charging = false; isBusy = false; EndWindup();
            Destroy(gameObject);
            return;
        }
        Destroy(gameObject, linger);
    }

    IEnumerator ActivateWithTiming()
    {
        isBusy = true;
        charging = true;
        breakRequested = false;

        float prepare = prepareDuration;
        bool notified = false;
        SkillCastFx.Charge charge = null;

        // ★ 敵：足を止めて、スキル名・モーション・集まる光を見せてから使う
        if (IsEnemyCast && EnemyWindup > 0f)
        {
            prepare = Mathf.Max(prepare, EnemyWindup);
            announceWindup = prepare;
            NotifyActivation();
            notified = true;
            PlayEnemyWindup(prepare);
            charge = BeginChargeFx(prepare);
        }
        // ★ 2026-10-28 プレイヤー：名前を出し、ためてから放つ
        else if (!IsEnemyCast && prepareDuration <= 0f && ChargeTime > 0f && CasterAlive)
        {
            prepare = ChargeTime;
            NotifyActivation();
            notified = true;
            charge = BeginChargeFx(prepare);
        }

        if (prepareDuration > 0f)
        {
            // 子クラスでオーバーライドして予兆演出を再生する
            OnPrepareStart();
        }
        pendingCharge = charge;
        if (prepare > 0f)
        {
            // ★ 2026-11-14 外から延ばせる待ち（DelayWindup）。すくみで取りやめるスキルは、ここでやめる
            BeginWindup(prepare);
            while (WindupRunning)
            {
                if (IsEnemyCast && (breakRequested || (StunCancelsWindup && EnemyStunnedNow)))
                {
                    breakRequested = false;
                    EndWindup();
                    if (charge != null) charge.Cancel();
                    if (windupCircle != null) { windupCircle.Close(); SkillBreakFx.Shatter(CasterPosition, SkillColor); }   // ★ 2026-11-16 3章 §0-6：魔法陣が割れる
                    else SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, new Color(1f, 1f, 1f, 0.9f), 8, 2.6f, 0.3f, 0.08f);
                    CancelAnnounce(); OnChargeCancelled();
                    charging = false; pendingCharge = null; windupCircle = null; windupParts = null; isBusy = false;
                    yield break;
                }
                yield return null;
            }
        }
        charging = false;
        pendingCharge = null;
        windupCircle = null; windupParts = null;

        // ★ ためている間に使い手が倒れたら、やめる
        if (!CasterAlive)
        {
            if (charge != null) charge.Cancel();
            CancelAnnounce(); OnChargeCancelled();
            isBusy = false;
            yield break;
        }

        // スキル発動！
        if (!notified) NotifyActivation();
        if (charge != null) charge.Release(); else if (!BodyOnly) PlayCastBurst();
        PlayEnemyRelease();
        InvokeActivate();

        if (postActivateDuration > 0f)
            yield return new WaitForSeconds(postActivateDuration);

        isBusy = false;
        BeginCooldown();
    }

    // ★ 敵の「ため」：足を止める・モーション・使い手へ集まる光
    protected void PlayEnemyWindup(float duration, EnemyPartsVisual.SkillPose? poseOverride = null)
    {
        if (!(caster is EnemySkillCaster ec) || ec.Enemy == null) return;
        EnemyController enemy = ec.Enemy;
        enemy.PauseMovement(duration + 0.15f);

        Transform target = NearestOpponent();
        EnemyPartsVisual parts = enemy.GetComponent<EnemyPartsVisual>();
        EnemyPartsVisual.SkillPose p = poseOverride ?? EnemyPose;
        if (p == EnemyPartsVisual.SkillPose.None) p = EnemyPartsVisual.SkillPose.Brace;   // ★ 2026-12-09 構えの型：決まったポーズの無いスキルは、縮んで反る
        if (parts != null && p != EnemyPartsVisual.SkillPose.None)
        {
            parts.PlaySkillPose(p, duration + 0.3f, target != null ? target.position : enemy.transform.position + Vector3.down);
            windupParts = parts;
        }

        if (BodyOnly) return;
        // ★ 足元に魔法陣が展開し、周りから魔力（光の粒）が集まる
        Color c = SkillColor;
        Vector3 pos = enemy.transform.position;
        bool beast = parts != null && parts.IsBeast;   // ★ 2026-11-14 動物（四つ足・鳥・うさぎ）はどの章でも魔法陣を出さない（1章 §1-4・2章 §0-2）
        if (CastCircle.HasValue && EnemyUsesCircle && !beast)
            windupCircle = MagicCircleFx.Spawn(pos, 2.2f, SkillFx.A(c, 0.85f), CastCircle.Value, duration + 0.3f, enemy.transform,
                unfold: Mathf.Max(0.3f, duration * 0.85f), shrinkFrom: 2.2f);   // ★ 2026-11-14 大きく現れて縮む。★ 2026-12-14 構えの間じゅうかけて描き、放つ直前に描き上がる
        SkillParticles.Gather(pos + Vector3.up * 0.3f, c, 1.4f, duration, enemy.transform);
        SkillFx.Burst(pos + Vector3.up * 0.3f, 1.6f, 0.4f, SkillFx.A(c, 0.6f), duration, SkillFx.Glow);
    }

    // ★ 2026-12-09 敵のスキルの型「構え → 振り → 戻り」の振りと戻り：放つ瞬間に相手へ乗り出して伸び、揺れて戻る（EnemyPartsVisual.PlayRelease）
    protected void PlayEnemyRelease()
    {
        if (announce != null) { announce.Release(); announce = null; }   // ★ 2026-12-10 頭の上の紋章が弾ける
        if (!IsEnemyCast || !(caster is EnemySkillCaster ec) || ec.Enemy == null) return;
        EnemyPartsVisual parts = ec.Enemy.GetComponent<EnemyPartsVisual>();
        if (parts == null) return;
        Transform target = NearestOpponent();
        parts.PlayRelease(target != null ? target.position : ec.Enemy.transform.position + Vector3.down);
    }

    // ★ 使った瞬間：使い手からはじける光（プレイヤーは足元に魔法陣もぱっと出す）
    protected void PlayCastBurst()
    {
        if (!CasterAlive || !CastCircle.HasValue) return;
        Color c = SkillColor;
        Vector3 pos = CasterPosition;
        SkillParticles.Burst(pos + Vector3.up * 0.3f, c, 24, 3f, 0.5f, 0.14f);
        if (!IsEnemyCast && CastCircle.HasValue)
            MagicCircleFx.Spawn(pos, 2.4f, SkillFx.A(c, 0.85f), CastCircle.Value, 1.6f, CasterTransform, unfold: 0.3f, shrinkFrom: 2.2f);   // ★ 2026-12-14 少し長く出して、ゆっくり描く
    }

    void BeginCooldown()
    {
        // ★ 2026-10-25：プレイヤーの自動スキルが、ステージの始まってすぐに発動した時（脱兎の最初の「よけ」など）は、
        //   クールタイムに入らない（最初の1回は準備済み。以前はステージの始めからクールタイム中に見えた）
        if (IsAuto && !IsEnemyCast && Time.timeSinceLevelLoad < 2f) return;

        // ★ manualCooldown=true の場合はここでは開始しない
        //    （PetSummonSkillなど「最後の処理が終わってから」開始したいスキル用）
        if (manualCooldown) return;
        // ★ 2026-11-14 効き目が終わってから数える（HoldCooldown）。敵は今まで通りすぐ（EnemySkillController が数える）
        if (!IsEnemyCast && effectUntil > Time.time)
        {
            if (effectRoutine == null) effectRoutine = StartCoroutine(UseStockAfterEffect());
            return;
        }
        UseStock();   // ★ 2026-11-14 ストックを 1 つ使う
        if (!IsEnemyCast && !IsPassive) PlayerSkillUsed?.Invoke(this);   // ★ 2026-11-02 5章 詠唱連鎖
    }

    // ★ 準備時間の開始時に呼ばれる（子クラスでオーバーライドして
    //   「力をためている」予兆演出を再生する）
    protected virtual void OnPrepareStart() { }

    // ★ ためている間に使い手が倒れて、やめた時（せり上がった絵を消す など）
    protected virtual void OnChargeCancelled() { }

    // ★ 外部からクールタイムを開始するメソッド
    // コルーチンの最後などから呼ぶ
    public void StartCooldown() => UseStock();

    // ─── 計算（使い手の攻撃力・最大HPを使う）───

    // ダメージ計算（基礎ダメージ + 攻撃力 × 参照率）
    // ★ 2026-11-09 装備の枠のレベルによる倍率（SkillSlotManager が入れる。敵は1）
    [System.NonSerialized] public float slotMul = 1f;

    protected float CalculateDamage(SkillLevelData lvData)
    {
        if (lvData == null) return 0f;
        float attack = caster != null ? caster.AttackPower : 0f;
        return (lvData.baseDamage + attack * lvData.attackReferenceRate) * slotMul * PlayerStageScale;
    }

    // ★ 2026-11-13 プレイヤーのスキルのダメージに、そのステージの敵HP倍率（StageData.enemyHpScale）を掛ける。
    //   敵のHPは面ごと・章ごとに膨らむ（1章 ×1.4〜5、12章 ×19.5）のに、スキルの数字は固定だったので、
    //   先の面ほどスキルが無意味になっていた。同じ倍率を掛けることで「雑魚のHPの何割を削るか」が
    //   どの面・どの章でも同じになる。敵が使うスキルには掛けない（敵の攻撃力は enemyPowerScale で膨らむ）
    protected float PlayerStageScale
    {
        get
        {
            if (IsEnemyCast) return 1f;
            StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
            return stage != null ? Mathf.Max(1f, stage.enemyHpScale) : 1f;
        }
    }

    // 回復量計算（基礎回復量 + 最大HP × 参照率）
    protected float CalculateHeal(SkillLevelData lvData)
    {
        if (lvData == null) return 0f;
        float maxHP = caster != null ? caster.MaxHP : 100f;
        return (lvData.baseHeal + maxHP * lvData.hpReferenceRate) * slotMul;
    }

    // ★ 2026-10-26：スキルの詳細（選んでいる時の下の帯）に出す、今の攻撃力・最大HPでの値
    public float PreviewDamage => CalculateDamage(LevelData);
    public float PreviewHeal => CalculateHeal(LevelData);

    // 今のレベルのデータ（無ければ null）
    protected SkillLevelData LevelData =>
        Engraved(skillData != null ? skillData.GetLevelData(currentLevel) : null);

    // ─── 相手・味方 ───
    protected bool IsOpponent(Collider2D hit) => SkillTargeting.IsOpponent(caster, hit);
    protected bool DamageOpponent(Collider2D hit, float damage) =>
        SkillTargeting.DamageOpponent(caster, hit, damage);
    protected bool IsOpponentProjectile(Collider2D hit) =>
        SkillTargeting.IsOpponentProjectile(caster, hit);
    protected Transform NearestOpponent(float maxRange = float.MaxValue) =>
        SkillTargeting.NearestOpponent(caster, CasterPosition, maxRange);
    protected System.Collections.Generic.List<ISkillCaster> SupportedAllies(float radius) =>
        SkillTargeting.Supported(caster, supportTarget, radius);

    // ★ 2026-11-02 5章 連唱：次のスキルが2回続けて出る
    // ★ 2026-12-01 敵がスキルを本当に出した（ための後。戦いの記録＝ユニークの実績「大落盤を落とさせずに」など）
    public static event System.Action<SkillBase> EnemySkillActivated;

    void InvokeActivate()
    {
        if (IsEnemyCast) EnemySkillActivated?.Invoke(this);
        if (!IsEnemyCast && !IsPassive && Engrave.Any) Engrave.OnCast(caster);   // ★ 2026-11-13 型「威圧・備え」、便利「弾み」
        OnActivate();
        if (IsPassive || caster == null || !Chapter5Field.ConsumeDoubleChant(caster.IsEnemySide)) return;
        StartCoroutine(ActivateAgain());
    }

    System.Collections.IEnumerator ActivateAgain()
    {
        yield return new WaitForSeconds(0.35f);
        if (!CasterAlive) yield break;
        SkillFx.Burst(CasterPosition, 0.3f, 1.6f, new Color(0.7f, 0.85f, 1f, 0.8f), 0.3f, SkillFx.Glow);
        OnActivate();
    }

    // ★ 2026-11-02 5章 詠唱連鎖：プレイヤーがスキルを使った（常時のスキルは除く）。クールタイムを縮める
    public static event System.Action<SkillBase> PlayerSkillUsed;
    public void ReduceCooldown(float seconds)
    {
        EnsureStocks();
        for (int i = 0; i < stockTimers.Length; i++) if (stockTimers[i] > 0f) stockTimers[i] = Mathf.Max(0f, stockTimers[i] - seconds);
    }

    // 子クラスで必ず実装するメソッド
    protected abstract void OnActivate();
}
