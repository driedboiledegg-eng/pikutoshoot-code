using UnityEngine;
using System.Collections;

// ★ 2026-12-18 ボスの崩し（開発者「ボス戦の楽しさが少ない」→ 案 a。まず 1 章のボス 3 人で試す）
//   ・ボスが「ため」（スキルの予告・踏み込みの構え）の間に当てると、崩しのゲージが大きく溜まる。
//     放った直後（戻り）は少し、それ以外はほんの少し。しばらく当てないと少しずつ減る
//   ・満タン：崩れる。ため中の技は砕けて取りやめ、3 秒すくんで動けず・攻撃もスキルも使わず、受けるダメージ ×1.5
//   ・崩れが終わるとゲージは 0 から。すぐには溜まらない（1.5 秒）
//   決まり「敵のスキルは防げない。ため中に止めるか、戻りを叩く」（memory: enemy-skills-not-blockable）に合わせた
//   ゲージはボスの板（BossHealthHUD）の HP の下に出す
public class BossBreak : MonoBehaviour
{
    public const float BreakSeconds = 3f;
    public const float BrokenDamageMul = 1.5f;
    const float RecoverySeconds = 1.5f;   // 技を放った後、ここまでは「戻り」
    const float LockAfterBreak = 1.5f;
    const float DecayDelay = 8f, DecayPerSec = 0.03f;
    const float OpenMul = 1f, RecoverMul = 0.6f, IdleMul = 0.06f;

    static readonly System.Collections.Generic.HashSet<string> Names = new System.Collections.Generic.HashSet<string>
    {
        "村の門番", "村長", "魔族の動物使い",
        "浅瀬の弓長", "守り人", "樹の巫女", "エルフの王子の分身",   // ★ 2026-12-19 2 章（開発者「a」。開きはそれぞれの隙：BossMovementElf.cs）
        "鉱山の親方",   // ★ 2026-12-23 3 章（地割りのため・刺さった隙・大落盤のため）
        "鍛冶の名工",   // ★ 2026-12-23 3 章（打ち直しの回し始め・熱くて振れない隙・投げ輪の間・焼き入れのため）
        "からくりの番兵",   // ★ 2026-12-23 3 章（突進のため・冷やしている間）
        "ドワーフの王",   // ★ 2026-12-23 3 章（一投のため・受け止めの隙・腕輪・大旋風・号令のため）
    };

    EnemyController enemy;
    EnemySkillController skills;
    bool breaking;   // 崩れの芝居の最中（終わってゲージを 0 に戻すまで）
    float gauge, brokenUntil, lockedUntil, lastFill = -99f, recoverUntil, sparkAt;

    public float Gauge => gauge;
    public bool Broken => breaking || Time.time < brokenUntil;
    public float BrokenLeft01 => Broken ? Mathf.Clamp01((brokenUntil - Time.time) / BreakSeconds) : 0f;
    public bool Locked => !Broken && Time.time < lockedUntil;
    public float LastFillTime => lastFill;
    public float OpenFilled { get; private set; }    // ため中に溜めた分の合計（調整の確かめ用）
    public int Breaks { get; private set; }
    // ★ 2026-12-27 チャージの決まり（ChargeHit。まず 1 章）
    public int OpenCharges { get; private set; }          // 構えにチャージを当てた数
    [System.NonSerialized] public float LessonFill;       // 案内の間だけ：構えに当てた時の最低の溜まり方（どの武器でも 2 回で崩れる）
    public float LastChargeTime { get; private set; } = -99f;
    float lastChargeFill;
    void OnHitByRule()
    {
        bool open = ChargeHit.Winding(enemy);
        float amount = open ? ChargeHit.NormalOpen : ChargeHit.NormalIdle;
        if (ChargeHit.Hit(enemy))
        {
            bool melee = enemy.goldSweepHit;
            float full = open ? Mathf.Max(LessonFill, melee ? ChargeHit.MeleeOpen : ChargeHit.RangedOpen) : melee ? ChargeHit.MeleeIdle : ChargeHit.RangedIdle;
            bool same = Time.time - LastChargeTime < ChargeHit.SameRelease;
            amount = same ? Mathf.Max(ChargeHit.ExtraFill, full - lastChargeFill) : full;
            lastChargeFill = same ? Mathf.Max(lastChargeFill, full) : full;
            if (!same) { LastChargeTime = Time.time; if (open) OpenCharges++; }
            if (open)
            {
                SkillParticles.Burst(transform.position + Vector3.up * 0.35f, new Color(1f, 0.85f, 0.3f, 1f), 14, 3.6f, 0.45f, 0.08f);
                if (enemy.chargeKnockHeavy) CameraShake.Shake(0.08f, 0.14f);
            }
        }
        gauge = Mathf.Min(1f, gauge + amount);
        if (open) OpenFilled += amount;
        lastFill = Time.time;
        if (gauge >= 1f && !breaking) StartCoroutine(BreakAct());
    }

    // EnemyController.Start から呼ぶ。名前で決める（Prefab は触らない）
    public static void Attach(EnemyController e)
    {
        if (e == null || e.isObjective || e.isSummoned) return;
        string n = e.gameObject.name.Replace("(Clone)", "").Trim();
        if (!Names.Contains(n)) return;
        e.breaker = e.GetComponent<BossBreak>() ?? e.gameObject.AddComponent<BossBreak>();
        // ★ 2026-12-19 2 章のボスは隙（着地・現れた直後・薙ぎのため）が短いので、開きに当てた時の溜まり方を大きく
        e.breaker.openBoost = n == "浅瀬の弓長" || n == "守り人" || n == "樹の巫女" || n == "エルフの王子の分身" ? 1.6f : n == "鉱山の親方" || n == "鍛冶の名工" || n == "からくりの番兵" || n == "ドワーフの王" ? 1.3f : 1f;
    }
    float openBoost = 1f;

    void Awake()
    {
        enemy = GetComponent<EnemyController>();
        skills = GetComponent<EnemySkillController>();
    }

    void OnEnable() { EnemySkillController.OnCast += OnSkillCast; }
    void OnDisable() { EnemySkillController.OnCast -= OnSkillCast; }
    void OnSkillCast(EnemyController who, SkillData s) { if (who == enemy) MarkRecovery(); }
    public void MarkRecovery() => recoverUntil = Time.time + RecoverySeconds;

    // ため（予告・構え）の最中か。HP で一度だけ使う技（半魔の目覚めなど）は芝居なので数えない
    public bool Opening
    {
        get
        {
            if (enemy == null) return false;
            if (enemy.bossMove != null && enemy.bossMove.InWindup) return true;
            if (skills != null)
                foreach (EnemySkillSlot slot in skills.skillSlots)
                    if (slot != null && slot.skill != null && slot.triggerType == SkillTriggerType.Cooldown && slot.skill.IsWindingUp) return true;
            return false;
        }
    }

    // EnemyController.TakeDamage から（HP を引いた後のダメージ）
    public void OnHit(float finalDamage)
    {
        if (enemy == null || enemy.IsDeadNow || Broken || Locked || enemy.maxHP <= 0f) return;
        if (ChargeHit.Active) { OnHitByRule(); return; }
        bool open = Opening;
        float mul = open ? OpenMul * openBoost : Time.time < recoverUntil ? RecoverMul * openBoost : IdleMul;
        float amount = Mathf.Min(0.25f, 0.08f + finalDamage / enemy.maxHP * 3f) * mul;
        gauge = Mathf.Min(1f, gauge + amount);
        if (open) OpenFilled += amount;
        lastFill = Time.time;
        // ため中に当てた手応え：金の火花（多すぎないよう 0.08 秒に 1 回）
        if (open && Time.time >= sparkAt)
        {
            sparkAt = Time.time + 0.08f;
            SkillParticles.Burst(transform.position + Vector3.up * 0.35f, new Color(1f, 0.85f, 0.3f, 0.95f), 4, 2.4f, 0.3f, 0.06f);
        }
        if (gauge >= 1f && !breaking) StartCoroutine(BreakAct());
    }

    void Update()
    {
        if (Broken || gauge <= 0f || ChargeHit.Active) return;   // ★ 2026-12-27 チャージの決まりでは減らない（2・3 回で満タン、を崩さない）
        if (Time.time - lastFill > DecayDelay) gauge = Mathf.Max(0f, gauge - DecayPerSec * Time.deltaTime);
    }

    IEnumerator BreakAct()
    {
        breaking = true;
        gauge = 1f;
        Breaks++;
        brokenUntil = Time.time + BreakSeconds;
        Vector3 pos = transform.position + Vector3.up * 0.3f;

        // HP で一度だけの技をため中に崩したら、崩れの後にもう一度使えるようにする（2 段階目が消えないように）
        if (skills != null)
            foreach (EnemySkillSlot slot in skills.skillSlots)
                if (slot != null && slot.skill != null && slot.triggerType == SkillTriggerType.HPThreshold && slot.skill.IsWindingUp)
                    slot.hpThresholdTriggered = false;
        // ため中の技を砕く（すくみで取りやめない技も）。すくみ・攻撃止め
        if (enemy.bossMove != null) enemy.bossMove.StopLunge();   // ★ 2026-12-27 踏み込んで走って来る間も
        if (skills != null)
            foreach (EnemySkillSlot slot in skills.skillSlots)
                if (slot != null && slot.skill != null) slot.skill.BreakWindup();
        SkillStatus st = SkillStatus.Of(enemy);
        if (st != null) { st.ForceStun(BreakSeconds); st.HoldAttacks(BreakSeconds); }

        // 崩れの瞬間：止まる → 白く光る・金の輪が 2 重に広がる・割れる・画面が揺れる
        EnemyVisualController visual = GetComponent<EnemyVisualController>();
        if (visual != null) visual.Flash(0.25f);
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 1f, null, 0f);
        SkillBreakFx.Shatter(pos, new Color(1f, 0.85f, 0.35f, 1f), 3f);
        SkillFx.Burst(pos, 0.4f, 4.2f, new Color(1f, 1f, 0.9f, 0.85f), 0.35f, SkillFx.SoftRing);
        SkillFx.Burst(pos, 0.4f, 3.0f, new Color(1f, 0.8f, 0.3f, 0.9f), 0.45f, SkillFx.Ring);
        SkillParticles.Burst(pos, new Color(1f, 0.9f, 0.45f, 1f), 18, 4.5f, 0.55f, 0.09f);
        CameraShake.Shake(0.14f, 0.3f);
        SlowMotion.Request(this, 0.05f);
        yield return new WaitForSecondsRealtime(0.14f);
        SlowMotion.Release(this);

        // 崩れている間：時々金の粒がこぼれる（すくみの星は SkillStatusVisual が出す）
        while (Time.time < brokenUntil && enemy != null && !enemy.IsDeadNow)
        {
            SkillParticles.Burst(transform.position + Vector3.up * 0.6f, new Color(1f, 0.85f, 0.35f, 0.8f), 2, 0.8f, 0.5f, 0.05f);
            yield return new WaitForSeconds(0.25f);
        }
        gauge = 0f;
        lockedUntil = Time.time + LockAfterBreak;
        breaking = false;
    }

    void OnDestroy() { SlowMotion.Release(this); }
}
