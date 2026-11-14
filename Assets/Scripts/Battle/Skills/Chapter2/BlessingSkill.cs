using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：強化・回復・守りのスキル（2026-10-28。値はスキルの Prefab と Chapter2SkillsMenu で決める）
//   1つの仕組みで、次の組み合わせを受け持つ：
//     強化：攻撃（power）・速さ（speed）・受けるダメージ（damageTaken）・はじかれない
//     回復：すぐ回復（instantHealRatio ＋ レベルの回復量）・少しずつ回復（regen）
//     守り：攻撃を1回防ぐ「よけ」（guardCharges）
//           ★ 2026-10-29 シールド（shieldRatio：最大HPの割合だけダメージを吸う。泡の守り）
//           ★ 2026-10-29 不倒（lastStandSeconds：倒れるダメージでHPが1残り、その秒数ダメージを受けない。1回だけ。不倒の角）
//   かける相手：自分／周りの味方（敵が使うと周りの敵）／いちばん傷ついた味方
//   使う物：鷹の目・風の加護・樹皮の構え・小さな灯・さえずり・森駆け・癒しの雫・頬袋・若葉の祝福・
//           葉の守り・泡の守り・角の結界・樹の帳
//   Lv3：時間+30%　Lv5：効き目がもう一段強い（倍率の分を1.3倍）
//   ★ 2026-10-28 使い方（mode）：選んで使う／自動（条件を満たすと自分で使う）／常時（戦いの間ずっと効く。値は弱め）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BlessingSkill : SkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    public override SkillChannel Channels => (instantHealRatio > 0f || regen > 0f ? SkillChannel.Heal : SkillChannel.None) | (shieldRatio > 0f || guardCharges > 0 || power != 1f || speed != 1f || damageTaken != 1f || lastStandSeconds > 0f || powerAtZeroHP != 1f || critBonus > 0f || reflectRatio > 0f ? SkillChannel.Buff : SkillChannel.None) | (repelRadius > 0f || guardPushRadius > 0f ? SkillChannel.Status : SkillChannel.None);   // ★ 2026-11-13 紋の経路

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // 武器を強める（焼き入れ・攻撃や速さの強化）なら自分の武器、そうでなければ自分（回復・守り）
        if (pierceDefense || power != 1f || speed != 1f || critBonus > 0f) AddPlayerWeapons(into);
        else base.CollectHighlights(into);
    }

    public enum Target { Self, Allies, WoundedAlly }
    public enum Mode { Manual, Auto, Passive }

    [Header("=== 使い方（2026-10-28）===")]
    public Mode mode = Mode.Manual;
    [Tooltip("自動：自分のHPがこの割合以下で使う（0で見ない）")]
    public float autoHpBelow;
    [Tooltip("自動：相手がこの距離にいる時に使う（0で見ない）")]
    public float autoNear;

    public override bool IsAuto => mode == Mode.Auto;
    // ★ 強化の画面：範囲は押し返す結界だけ、持続は時間で切れる強化・持続回復だけ（常時・すぐ回復・守りは出さない）
    public override bool PlayerUsesRange => repelRadius > 0f;
    public override bool PlayerUsesDuration => mode != Mode.Passive &&
        (shieldRatio > 0f || reflectRatio > 0f || pierceDefense || power != 1f || speed != 1f || damageTaken != 1f || knockbackImmune || regen > 0f || critBonus > 0f || magicTaken != 1f || repelRadius > 0f);
    // 効き目の強さ：常時はLvごとに1割ずつ（Lv5で1.4倍）、ほかはLv5で1.3倍
    float Boost(int level) => mode == Mode.Passive ? 1f + 0.1f * (level - 1) : level >= 5 ? 1.3f : 1f;

    // ★ ための演出：回復＝光の柱、守り＝殻、速さ＝風、会心＝星、攻撃＝縮む魔法陣
    protected override SkillCastFx.Motif CastMotif =>
        instantHealRatio > 0f || regen > 0f || mpRestoreRatio > 0f ? SkillCastFx.Motif.Holy
        : powerAtZeroHP > 1f ? SkillCastFx.Motif.Rage
        : pierceDefense ? SkillCastFx.Motif.Rage
        : guardCharges > 0 || reflectRatio > 0f || shieldRatio > 0f || lastStandSeconds > 0f || repelRadius > 0f || damageTaken < 1f || magicTaken < 1f || knockbackImmune ? SkillCastFx.Motif.Guard
        : speed > 1f ? SkillCastFx.Motif.Wind
        : critBonus > 0f ? SkillCastFx.Motif.Star
        : power > 1f ? SkillCastFx.Motif.Rally : SkillCastFx.Motif.Arcane;
    public override bool IsPassive => mode == Mode.Passive;

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => circle;
    protected override Color SkillColor => color;

    [Header("=== かける相手 ===")]
    public Target target = Target.Self;
    [Tooltip("周りの味方にかける時の半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 3f;
    [Tooltip("敵が使う時、傷ついた仲間を探す距離")]
    public float allySearchRadius = 6f;

    [Header("=== 強化 ===")]
    [Tooltip("続く時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 8f;
    public float power = 1f;
    public float speed = 1f;
    public float damageTaken = 1f;
    public bool knockbackImmune;

    [Header("=== 回復 ===")]
    [Tooltip("すぐ回復する量（最大HPの割合）。レベルの回復量（baseHeal）も足す")]
    public float instantHealRatio;
    [Tooltip("毎秒、最大HPのこの割合を回復する")]
    public float regen;
    [Tooltip("少しずつ回復する合計の上限（最大HPの割合。0で上限なし）")]
    public float regenCap;

    [Header("=== 守り ===")]
    [Tooltip("攻撃を1回防ぐ「よけ」を、この数まで持たせる（0で無し）")]
    public int guardCharges;

    [Header("=== 2026-10-29 シールド・不倒 ===")]
    [Tooltip("シールド：最大HPのこの割合だけ、受けるダメージを先に吸う（続く時間は duration。0で無し）")]
    public float shieldRatio;
    [Tooltip("不倒（常時）：倒れるダメージを受けた時にHPが1残り、この秒数ダメージを受けない。戦いで1回だけ（0で無し）")]
    public float lastStandSeconds;
    [Tooltip("怒り（常時）：HPが減るほど攻撃が上がる。HPが0に近い時の攻撃の倍率（1で無し。大樹の怒り）")]
    public float powerAtZeroHP = 1f;

    [Header("=== 2026-10-28 足した効き目 ===")]
    [Tooltip("会心率に足す（0.25＝+25%）")]
    public float critBonus;
    [Tooltip("魔法の攻撃で受けるダメージの倍率（0.3＝−70%）")]
    public float magicTaken = 1f;
    [Tooltip("すぐ回復するMP（最大MPの割合。プレイヤーだけ）")]
    public float mpRestoreRatio;
    [Tooltip("続く間、この半径に入った相手を押し返し続ける（0で無し）")]
    public float repelRadius;
    [Tooltip("守りで攻撃を防いだ時、この半径の相手を押し返す（0で無し）")]
    public float guardPushRadius;
    [Tooltip("守りを防いだ・シールドが割れた時に、押し返した相手をすくませる秒（0 で無し。Lv5 は 1.5 倍）。泡の守り")]
    public float guardPushStun;   // ★ 2026-11-14
    [Tooltip("受ける回復の倍率（1.25＝+25%。常時のスキルだけ）")]
    public float healBoost = 1f;

    [Header("=== 2026-10-30 3章 ===")]
    [Tooltip("続く間、受けたダメージのこの割合を相手に返す（0.3＝30%。鉄壁・山の守り）")]
    public float reflectRatio;
    [Tooltip("焼き入れ：プレイヤーが使うと、続く間プレイヤーの攻撃が敵の防御を無視する。敵が使うと、周りの仲間の攻撃が上がる（プレイヤーに防御は無いため）")]
    public bool pierceDefense;
    [Tooltip("焼き入れを敵が使った時の、仲間の攻撃の倍率")]
    public float pierceEnemyPower = 1.3f;

    [Header("=== 見た目 ===")]
    public MagicCircleTextures.Style circle = MagicCircleTextures.Style.Rune;
    public Color color = new Color(0.55f, 0.95f, 0.5f, 0.85f);

    public override float PreviewRadius => target == Target.Allies ? LeveledRadius(radius) : 0f;

    // ★ 自動の条件（プレイヤーが使う時。敵は AIWantsToCast で決める）
    protected override bool CheckCondition()
    {
        if (IsEnemyCast) return true;
        Component self = Self;
        if (autoHpBelow > 0f && (self == null || HPRatio(self) > AutoHp(autoHpBelow))) return false;   // ★ 2026-11-13 紋「気配」
        if (autoNear > 0f && NearestOpponent(AutoNear(autoNear)) == null) return false;
        if (guardCharges > 0 && self != null)
        {
            SkillStatus st = SkillStatus.Find(self);
            if (st != null && st.DodgeCharges > 0) return false;   // まだ守りが残っている
        }
        if (shieldRatio > 0f && self != null)
        {
            SkillStatus st = SkillStatus.Find(self);
            if (st != null && st.Shield > 0f) return false;        // まだシールドが残っている
        }
        return true;
    }

    // ★ 常時：効き目を保ち続ける（0.5秒ごとに、続く時間を延ばす。重ならない）
    float passiveTimer, repelTimer;
    bool lastStandArmed;
    protected override void Update()
    {
        base.Update();
        if (mode != Mode.Passive || !CasterAlive) return;
        if (caster is EnemySkillCaster ec && ec.Enemy != null && ec.Enemy.IsCharmed) return;
        // ★ 2026-10-29 不倒：戦いの始めに1回分だけ用意する
        if (lastStandSeconds > 0f && !lastStandArmed && Self != null)
        {
            lastStandArmed = true;
            SkillStatus st = SkillStatus.Of(Self);
            st.ArmLastStand(lastStandSeconds * Boost(currentLevel));
            Component owner = Self;
            System.Action handler = null;
            handler = () =>
            {
                st.OnLastStand -= handler;
                if (owner == null) return;
                Vector3 p = owner.transform.position;
                MagicCircleFx.Spawn(p, 1.8f, SkillFx.A(color, 0.8f), circle, 0.9f, unfold: 0.2f);
                SkillFx.Burst(p, 0.4f, 3f, color, 0.5f);
                SkillParticles.Burst(p + Vector3.up * 0.3f, color, 30, 4f, 0.7f, 0.14f);
            };
            st.OnLastStand += handler;
        }
        if ((passiveTimer -= Time.deltaTime) <= 0f)
        {
            passiveTimer = 0.5f;
            float boost = Boost(currentLevel);
            float Up(float m) => m == 1f ? 1f : 1f + (m - 1f) * boost;
            // ★ 2026-10-29 怒り：HPが減った分だけ攻撃が上がる
            float wrath = powerAtZeroHP == 1f || Self == null ? 1f : Mathf.Lerp(1f, Up(powerAtZeroHP), 1f - HPRatio(Self));
            foreach (Component c in Targets())
                SkillStatus.Of(c).Keep(this, 0.8f, Up(speed), Up(power) * wrath,
                    damageTaken == 1f ? 1f : Mathf.Max(0.2f, 1f - (1f - damageTaken) * boost), knockbackImmune,
                    regen * boost, critBonus * boost, magicTaken == 1f ? 1f : Mathf.Max(0.1f, 1f - (1f - magicTaken) * boost), Up(healBoost));
        }
        if (repelRadius > 0f && (repelTimer -= Time.deltaTime) <= 0f)
        {
            repelTimer = 0.3f;
            Vector3 p = CasterPosition;
            foreach (Component t in SkillEffects.OpponentsIn(caster, p, LeveledRadius(repelRadius)))
                SkillEffects.Push(t, SkillEffects.PosOf(t) - p, 0.8f);
        }
    }

    // 敵が使う時：回復は、傷ついた仲間がいる時だけ
    protected override bool AIWantsToCast()
    {
        if (instantHealRatio <= 0f && regen <= 0f) return true;
        foreach (Component c in Targets()) if (HPRatio(c) < 0.85f) return true;
        return false;
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float d = duration * (lv != null ? lv.durationMultiplier : 1f) * (currentLevel >= 3 ? 1.3f : 1f);
        float boost = Boost(currentLevel);
        float Up(float m) => m == 1f ? 1f : 1f + (m - 1f) * boost;
        float flatHeal = lv != null ? CalculateHeal(lv) : 0f;

        Vector3 from = CasterPosition;
        MagicCircleFx.Spawn(from, 1.6f, SkillFx.A(color, 0.7f), circle, 0.8f, unfold: 0.25f);
        SkillParticles.Burst(from + Vector3.up * 0.3f, color, 24, 3f, 0.6f, 0.14f);

        foreach (Component c in Targets())
        {
            Vector3 p = SkillEffects.PosOf(c);
            SkillStatus s = SkillStatus.Of(c);
            bool hasBuff = power != 1f || speed != 1f || damageTaken != 1f || knockbackImmune || regen > 0f;
            if (hasBuff)
                s.Add(d, speed: Up(speed), power: Up(power), damageTaken: damageTaken == 1f ? 1f : Mathf.Max(0.2f, 1f - (1f - damageTaken) * boost),
                      knockbackImmune: knockbackImmune, regen: regen * boost, regenCap: regenCap);
            if (reflectRatio > 0f) s.AddReflect(d, Mathf.Min(0.9f, reflectRatio * boost));
            if (pierceDefense)
            {
                if (c is PlayerController) SkillStatus.PlayerPierce(d);
                else s.Add(d, power: pierceEnemyPower);
            }
            if (critBonus > 0f || magicTaken != 1f)
                s.AddSpecial(d, critBonus * boost, magicTaken == 1f ? 1f : Mathf.Max(0.1f, 1f - (1f - magicTaken) * boost));
            if (mpRestoreRatio > 0f && c is PlayerController pcMp) pcMp.RecoverMPInstant(pcMp.MaxMP * mpRestoreRatio * boost);
            if (guardPushRadius > 0f && guardCharges > 0) PushOnGuard(s, c);
            if (shieldRatio > 0f)
            {
                s.AddShield(MaxHP(c) * shieldRatio * boost * Engrave.ShieldMul, d);   // ★ 2026-11-13 紋「厚み」
                if (guardPushRadius > 0f) PushOnShieldBreak(s, c);
            }
            float heal = instantHealRatio * MaxHP(c) + (instantHealRatio > 0f || regen > 0f ? flatHeal : 0f);
            if (heal > 0f) SkillEffects.Heal(caster, c, heal);
            for (int i = 0; i < guardCharges; i++) s.AddDodge(guardCharges);

            if (Vector2.Distance(p, from) > 0.3f) SkillFx.Beam(from + Vector3.up * 0.4f, p + Vector3.up * 0.3f, color, 0.3f, 0.25f);
            SkillFx.Burst(p, 0.3f, 1.6f, SkillFx.A(color, 0.7f), 0.45f);
            SkillParticles.Burst(p + Vector3.up * 0.3f, color, 12, 2f, 0.5f, 0.12f);
        }
        if (repelRadius > 0f) StartCoroutine(Repel(LeveledRadius(repelRadius), d));
    }

    // 守りで防いだ時、周りの相手を押し返す（1回だけ）
    void PushOnGuard(SkillStatus s, Component owner)
    {
        System.Action handler = null;
        handler = () =>
        {
            s.OnDodged -= handler;
            if (owner == null) return;
            Vector3 p = owner.transform.position;
            SkillFx.Burst(p, 0.35f, guardPushRadius * 2f, color, 0.4f);
            foreach (Component t in SkillEffects.OpponentsIn(caster, p, guardPushRadius))
                SkillEffects.Push(t, SkillEffects.PosOf(t) - p, 3f);
        };
        s.OnDodged += handler;
    }

    // シールドが割れた時、周りの相手を押し返す（1回だけ）
    void PushOnShieldBreak(SkillStatus s, Component owner)
    {
        System.Action handler = null;
        handler = () =>
        {
            s.OnShieldBroken -= handler;
            if (owner == null) return;
            Vector3 p = owner.transform.position;
            SkillFx.Burst(p, 0.35f, guardPushRadius * 2f, color, 0.4f);
            float stun = guardPushStun * (currentLevel >= 5 ? 1.5f : 1f);
            foreach (Component t in SkillEffects.OpponentsIn(caster, p, guardPushRadius))
            {
                SkillEffects.Push(t, SkillEffects.PosOf(t) - p, 3f);
                if (stun > 0f) SkillEffects.Stun(caster, t, stun);   // ★ 2026-11-14 泡が割れると周りがすくむ
            }
        };
        s.OnShieldBroken += handler;
    }

    // 続く間、近づく相手を押し返し続ける結界
    System.Collections.IEnumerator Repel(float r, float d)
    {
        float end = Time.time + d;
        while (Time.time < end && CasterAlive)
        {
            Vector3 p = CasterPosition;
            foreach (Component t in SkillEffects.OpponentsIn(caster, p, r))
                SkillEffects.Push(t, SkillEffects.PosOf(t) - p, 1.2f);
            SkillFx.Burst(p, 0.3f, r * 2f, SkillFx.A(color, 0.35f), 0.3f);
            yield return new WaitForSeconds(0.3f);
        }
    }

    // かける相手
    List<Component> Targets()
    {
        List<Component> list = new List<Component>();
        Component self = Self;
        switch (target)
        {
            case Target.Self:
                if (self != null) list.Add(self);
                break;
            case Target.Allies:
                list.AddRange(SkillEffects.AlliesIn(caster, CasterPosition, LeveledRadius(radius)));
                if (self != null && !list.Contains(self)) list.Add(self);
                break;
            case Target.WoundedAlly:
                Component best = self;
                if (IsEnemyCast)
                {
                    float bestRatio = self != null ? HPRatio(self) : 1f;
                    foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, allySearchRadius))
                    {
                        float r = HPRatio(c);
                        if (r < bestRatio - 0.001f || best == self) { bestRatio = r; best = c; }
                    }
                }
                if (best != null) list.Add(best);
                break;
        }
        return list;
    }

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy
                    : caster is PlayerSkillCaster pc ? pc.Player : null;

    static float HPRatio(Component c) =>
        c is EnemyController e ? e.HPRatio : c is PlayerController p ? p.HPRatio : 1f;

    static float MaxHP(Component c) =>
        c is EnemyController e ? e.maxHP : c is PlayerController p ? p.MaxHP : 100f;

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        float boost = Boost(level);
        float Up(float m) => m == 1f ? 1f : 1f + (m - 1f) * boost;
        if (mode == Mode.Passive) o.Add(("発動", "常に（戦いの間ずっと）"));
        else if (mode == Mode.Auto)
            o.Add(("発動", "自動：" + (autoHpBelow > 0f ? $"HPが{Pct(autoHpBelow)}以下の時" : guardCharges > 0 || shieldRatio > 0f ? "守りが無くなった時" : autoNear > 0f ? $"相手が{autoNear:0.#}以内に来た時" : "使えるようになったら")));
        o.Add(("かける相手", target == Target.Self ? "自分" : "自分（敵が使うと周りの仲間にも）"));
        if (power != 1f) o.Add(("攻撃", Mul(Up(power))));
        if (speed != 1f) o.Add(("速さ", Mul(Up(speed))));
        if (damageTaken != 1f) o.Add(("受けるダメージ", "-" + Pct(Mathf.Min(0.8f, (1f - damageTaken) * boost))));
        if (knockbackImmune) o.Add(("ほか", "はじかれない"));
        if (instantHealRatio > 0f) o.Add(("すぐ回復", "最大HPの" + Pct(instantHealRatio)));
        if (regen > 0f) o.Add(("持続回復", $"毎秒{Pct(regen * boost)}" + (regenCap > 0f ? $"（合計{Pct(regenCap)}まで）" : "")));
        if (regen > 0f && mode != Mode.Passive)
        {
            float d = duration * Dur(lv) * (level >= 3 ? 1.3f : 1f);
            float total = regen * boost * d; if (regenCap > 0f) total = Mathf.Min(total, regenCap);
            o.Add(("持続回復の合計", "最大HPの" + Pct(total)));
        }
        if (healBoost != 1f) o.Add(("受ける回復", "+" + Pct((healBoost - 1f) * boost)));
        if (critBonus > 0f) o.Add(("会心率", "+" + Pct(critBonus * boost)));
        if (magicTaken != 1f) o.Add(("魔法の受けるダメージ", "-" + Pct(Mathf.Min(0.9f, (1f - magicTaken) * boost))));
        if (mpRestoreRatio > 0f) o.Add(("MP回復", "最大MPの" + Pct(mpRestoreRatio * boost)));
        if (repelRadius > 0f) o.Add(("結界", $"半径{repelRadius * Rng(lv):0.#}に近づく相手を押し返し続ける"));
        if (guardPushRadius > 0f && guardCharges > 0) o.Add(("防いだ時", $"半径{guardPushRadius:0.#}の相手を押し返す"));
        if (guardCharges > 0) o.Add(("守り", $"攻撃を{guardCharges}回防ぐ"));
        if (shieldRatio > 0f) o.Add(("シールド", $"最大HPの{Pct(shieldRatio * boost)}のダメージを吸う（{Sec(duration * Dur(lv) * (level >= 3 ? 1.3f : 1f))}）"));
        if (shieldRatio > 0f && guardPushRadius > 0f) o.Add(("割れた時", $"半径{guardPushRadius:0.#}の相手を押し返す" + (guardPushStun > 0f ? $"・{Sec(guardPushStun * (level >= 5 ? 1.5f : 1f))}すくむ" : "")));
        if (reflectRatio > 0f) o.Add(("返す", $"受けたダメージの{Pct(Mathf.Min(0.9f, reflectRatio * boost))}を相手に返す"));
        if (pierceDefense) o.Add(("焼き入れ", "武器もスキルも、敵の防御を無視する"));
        if (powerAtZeroHP != 1f) o.Add(("怒り", $"HPが減るほど攻撃が上がる（HPが0に近いと{Mul(Up(powerAtZeroHP))}）"));
        if (lastStandSeconds > 0f) o.Add(("不倒", $"倒れるダメージを受けるとHPが1残り、{lastStandSeconds * boost:0.#}秒ダメージを受けない（戦いで1回）"));
        if (mode != Mode.Passive && (reflectRatio > 0f || pierceDefense || power != 1f || speed != 1f || damageTaken != 1f || regen > 0f || critBonus > 0f || magicTaken != 1f || repelRadius > 0f)) o.Add(("時間", Sec(duration * Dur(lv) * (level >= 3 ? 1.3f : 1f))));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        float boost = Boost(level);
        float Up(float m) => m == 1f ? 1f : 1f + (m - 1f) * boost;
        float d = duration * Dur(lv) * (level >= 3 ? 1.3f : 1f);
        o.power = Up(power); o.speed = Up(speed);
        o.taken = damageTaken == 1f ? 1f : Mathf.Max(0.2f, 1f - (1f - damageTaken) * boost);
        o.duration = mode == Mode.Passive ? 0f : d;
        o.guard = guardCharges;
        o.crit = critBonus * boost;
        o.magicTaken = magicTaken == 1f ? 1f : Mathf.Max(0.1f, 1f - (1f - magicTaken) * boost);
        o.mp = mpRestoreRatio * boost;
        float flat = lv != null ? lv.baseHeal + maxHP * lv.hpReferenceRate : 0f;
        float instant = instantHealRatio * maxHP + (instantHealRatio > 0f || regen > 0f ? flat : 0f);
        float over = mode == Mode.Passive ? 0f : regen * boost * d;   // 常時は合計を出さない（毎秒の量を効き目に出す）
        if (regenCap > 0f) over = Mathf.Min(over, regenCap);
        o.heal = instant + over * maxHP;
        return true;
    }
}
