using UnityEngine;
using System.Collections.Generic;

// ★ スキルでかかる一時的な効果（2026-10-22）。プレイヤーにも敵にも付く（必要になった時に自動で付ける）
//   ・速さ（敵：移動の速さ、プレイヤー：武器の攻撃の速さ）
//   ・攻撃力の倍率　・受けるダメージの倍率　・ノックバックされない
//   ・すくみ（敵：足が止まる、プレイヤー：武器の攻撃がとても遅くなる）
//   ・よけ（次に受ける攻撃を1回よける）
public class SkillStatus : MonoBehaviour
{
    class Mod
    {
        public float until;
        public float speed = 1f, power = 1f, damageTaken = 1f;
        public bool knockbackImmune;
        public float regen;   // 毎秒、最大HPのこの割合を回復する
        public float regenLeft = float.MaxValue;   // ★ 2026-10-26 回復できる残り（最大HPの割合）。使い切ったら回復だけ止まる
        public float crit;                 // ★ 2026-10-28 会心率に足す（鷹の目）
        public float magicTaken = 1f;      // ★ 2026-10-28 魔法の攻撃で受けるダメージの倍率（樹の帳）
        public float healMul = 1f;         // ★ 2026-10-28 受ける回復の倍率（若葉の祝福）
        public object key;                 // ★ 2026-10-28 常時のスキル（Keep）で、同じ効果を重ねずに続けるため
        public Color? color;               // ★ 2026-11-14 その強化の色（武器の縁取り・火の尾・魂の火に使う。§1-10）
        public bool stunImmune;            // ★ 2026-11-14 すくみ・遅さが効かない（荒熊の怒り）
    }

    readonly List<Mod> mods = new List<Mod>();
    float stunUntil, charmUntil, redirectUntil;
    int dodgeCharges;
    System.Func<float, bool> redirect;
    float regenTimer;

    // ★ プレイヤーが姿を隠している（羽隠れ）間：敵は見失い、攻撃が当たらない
    static float playerHiddenUntil;
    public static bool PlayerHidden => Time.time < playerHiddenUntil;

    // ★ 2026-10-30 焼き入れ：プレイヤーの攻撃が、敵の防御を無視する間
    static float playerPierceUntil;
    public static bool PlayerPiercing => Time.time < playerPierceUntil;
    public static float PlayerPierceLeft => Mathf.Max(0f, playerPierceUntil - Time.time);
    // ★ 2026-11-16 3章 §9：skills＝スキルのダメージも防御を無視するか（Lv3 から）。false なら武器の当たりだけ
    static bool playerPierceSkills;
    public static bool PlayerPiercesNow => PlayerPiercing && (playerPierceSkills || HitContext.IsWeaponHit);
    public static void PlayerPierce(float duration, bool skills = true)
    {
        if (!PlayerPiercing) playerPierceSkills = false;
        playerPierceUntil = Mathf.Max(playerPierceUntil, Time.time + duration);
        playerPierceSkills |= skills;
    }

    // ★ 2026-10-30 鉄壁・山の守り：受けたダメージの一部を返す
    public static void HidePlayer(float duration) => playerHiddenUntil = Mathf.Max(playerHiddenUntil, Time.time + duration);

    // ━━━ ★ 2026-11-16 3章 §0-7 の共通の仕組み ━━━
    // 守りを通す（焼き入れの敵版）：この間、この者の武器の攻撃は、相手の軽減・シールド・鉄壁の構えを無視する
    float guardPierceUntil;
    public bool GuardPierce => Time.time < guardPierceUntil;
    public float GuardPierceLeft => Mathf.Max(0f, guardPierceUntil - Time.time);
    public void AddGuardPierce(float duration) => guardPierceUntil = Mathf.Max(guardPierceUntil, Time.time + duration);
    public static bool GuardPiercing(Component c) { SkillStatus s = Find(c); return s != null && s.GuardPierce; }

    // 状態を受けない（王の玉座）：この間、すくみ・遅さ・縛る・魅了・弱体（攻撃ダウン・受けるダメージ増）を付けない。付いていた物も消える
    float statusImmuneUntil;
    public bool StatusImmune => Time.time < statusImmuneUntil;
    public void AddStatusImmune(float duration)
    {
        statusImmuneUntil = Mathf.Max(statusImmuneUntil, Time.time + duration);
        ClearDebuffs(); charmUntil = 0f;
    }
    public void EndStatusImmune() => statusImmuneUntil = 0f;
    // ★ 2026-11-16 3章 §10 王の玉座（敵の王）：座っている間は自分の武器で攻撃しない（EnemyWeapon・EnemyMeleeWeapon・EnemyNaturalAttack が見る）
    float attacksHeldUntil;
    public void HoldAttacks(float duration) => attacksHeldUntil = Mathf.Max(attacksHeldUntil, Time.time + duration);
    public void ReleaseAttacks() => attacksHeldUntil = 0f;
    public static bool AttacksHeld(Component c) { SkillStatus st = Find(c); return st != null && Time.time < st.attacksHeldUntil; }
    static bool IsDebuff(float speed, float power, float damageTaken) => speed < 1f || power < 1f || damageTaken > 1f;

    // 受けるダメージの関所（鉄壁・岩の鱗）：ダメージの倍率などの後、シールドの前に通す。誰の・どの武器の一撃かは HitContext で見る。
    //   pierce が true（守りを通す攻撃）の時は、守りの関所は何もせずそのまま返すこと
    public delegate float IncomingFilter(float damage, bool pierce);
    readonly List<IncomingFilter> filters = new List<IncomingFilter>();
    public void AddFilter(IncomingFilter f) { if (f != null && !filters.Contains(f)) filters.Add(f); }
    public void RemoveFilter(IncomingFilter f) => filters.Remove(f);
    public float FilterIncoming(float damage, bool pierce)
    {
        for (int i = 0; i < filters.Count && damage > 0f; i++) damage = filters[i](damage, pierce);
        return damage;
    }

    // ダメージを後に回す（不屈の酒）：この間、受けたダメージを HP から引かずに溜める。払い方（いつ・どう払うか）は使うスキルが決める
    public bool Deferring { get; private set; }
    public float Deferred { get; private set; }
    public event System.Action<float> OnDeferred;   // 溜めた時（その 1 回の量）
    public void BeginDefer() { Deferring = true; Deferred = 0f; }
    public void Defer(float damage) { if (damage <= 0f) return; Deferred += damage; OnDeferred?.Invoke(damage); }
    // 溜めた分を減らす（倒すたびに減る）。減らした量を返す
    public float ForgiveDeferred(float amount) { float a = Mathf.Clamp(amount, 0f, Deferred); Deferred -= a; return a; }
    // 溜めるのをやめ、溜まっていた量を返す
    public float EndDefer() { float d = Deferred; Deferring = false; Deferred = 0f; return d; }

    public float SpeedMul { get; private set; } = 1f;
    public float PowerMul { get; private set; } = 1f;
    // ★ 2026-11-14 今かかっている強化（攻撃・速さ）の色（いちばん後に掛けた物。無ければ null）／守りの色
    public Color? BuffColor { get; private set; }
    public Color? GuardColor { get; private set; }
    // ★ 2026-11-14 すくみ・遅さが効かない（荒熊の怒り）
    public bool StunImmune { get; private set; }
    // 強化の残り時間（いちばん長い物）
    public float BuffLeft { get; private set; }
    public float DamageTakenMul { get; private set; } = 1f;
    public bool KnockbackImmune { get; private set; }
    public bool Stunned => Time.time < stunUntil;
    // ★ 2026-11-14 縛る（2章 §0-4）：その場から動けない。すくみと違い、手の届く相手には攻撃できる。プレイヤーには「武器の公転が遅くなる」として効く
    float bindUntil;
    public bool Bound => Time.time < bindUntil;
    public float BindLeft => Mathf.Max(0f, bindUntil - Time.time);
    public void Bind(float duration) { if (!StunImmune && !StatusImmune) bindUntil = Mathf.Max(bindUntil, Time.time + duration); }
    public const float BoundOrbitMul = 0.5f;
    public static float OrbitMul(Component c) { SkillStatus s = Find(c); return s != null && s.Bound ? BoundOrbitMul : 1f; }
    public static bool IsBound(Component c) { SkillStatus s = Find(c); return s != null && s.Bound; }
    public bool Charmed => Time.time < charmUntil;              // ★ 獣語り：プレイヤーの味方になっている
    public float Regen { get; private set; }
    public int DodgeCharges => dodgeCharges;
    public float CritBonus { get; private set; }
    public float MagicTakenMul { get; private set; } = 1f;
    public float HealMul { get; private set; } = 1f;
    public static float HealBoost(Component c) { SkillStatus s = Find(c); return s != null ? s.HealMul : 1f; }
    public static float Crit(Component c) { SkillStatus s = Find(c); return s != null ? s.CritBonus : 0f; }
    public static float MagicTaken(Component c) { SkillStatus s = Find(c); return s != null ? s.MagicTakenMul : 1f; }

    // ★ 2026-10-28：会心率・魔法の受けるダメージ（鷹の目・樹の帳）
    public void AddSpecial(float duration, float crit = 0f, float magicTaken = 1f)
    {
        mods.Add(new Mod { until = Time.time + duration, crit = crit, magicTaken = magicTaken });
        Recalc();
    }

    // ★ 2026-10-28：常時のスキル。key ごとに1つだけ持ち、呼ぶたびに続く時間を延ばす（重ならない）
    public void Keep(object key, float duration, float speed = 1f, float power = 1f, float damageTaken = 1f,
                     bool knockbackImmune = false, float regen = 0f, float crit = 0f, float magicTaken = 1f, float healMul = 1f,
                     Color? color = null, bool stunImmune = false)
    {
        if (StatusImmune && IsDebuff(speed, power, damageTaken)) { Drop(key); return; }   // ★ 2026-11-16 状態を受けない
        Mod m = mods.Find(x => x.key == key);
        if (m == null) { m = new Mod { key = key }; mods.Add(m); }
        m.until = Time.time + duration;
        m.speed = speed; m.power = power; m.damageTaken = damageTaken; m.knockbackImmune = knockbackImmune;
        m.regen = regen; m.regenLeft = float.MaxValue; m.crit = crit; m.magicTaken = magicTaken; m.healMul = healMul;
        m.color = color; m.stunImmune = stunImmune;   // ★ 2026-11-14
        Recalc();
    }
    // ★ 2026-11-16 3章 §1：次の 1 回の攻撃だけ強くなる（鍛え直しの敵版：焼けた武器）。攻撃した側（敵の武器）が UsedAttack を呼ぶと、すぐ後に消える
    static readonly object NextAttackKey = new object();
    public void AddNextAttack(float mul, float seconds, Color? color = null) => Keep(NextAttackKey, seconds, power: mul, color: color);
    public bool HasNextAttack => mods.Exists(x => x.key == NextAttackKey);
    public void UseNextAttack()
    {
        Mod m = mods.Find(x => x.key == NextAttackKey);
        if (m != null) m.until = Mathf.Min(m.until, Time.time + 0.1f);   // 同じ攻撃の弾（連射・3 方向）には全部乗る
    }
    public static void UsedAttack(Component c) { SkillStatus s = Find(c); if (s != null) s.UseNextAttack(); }
    // ★ 2026-11-14 key の効き目を終わらせる
    public void Drop(object key) { if (mods.RemoveAll(x => x.key == key) > 0) Recalc(); }
    // ★ 2026-11-14 すくみを消す（荒熊の怒り：怒った瞬間にすくみが解ける）
    public void ClearStun() { stunUntil = 0f; bindUntil = 0f; mods.RemoveAll(m => m.speed < 1f); Recalc(); }

    // ★ よけた時（演出用）
    public event System.Action OnDodged;

    // ★ 2026-10-29 シールド（泡の守り）：受けるダメージを、残りの量まで先に吸う。時間か、吸いきると消える
    float shield, shieldUntil;
    public float Shield => Time.time < shieldUntil ? shield : 0f;
    // ★ 2026-11-02 9章 脱皮：弱体（遅い・受けるダメージ増）を消す。強化は残す
    public void ClearDebuffs()
    {
        mods.RemoveAll(m => m.speed < 1f || m.damageTaken > 1f);
        stunUntil = 0f; bindUntil = 0f;
        Recalc();
    }
    // ★ 2026-12-15 朝露の祈り（清めの雫）：悪い効果を全部消す（遅い・受けるダメージ増・攻撃ダウン・すくみ・縛り）。強化は残す
    public void Cleanse()
    {
        mods.RemoveAll(m => m.speed < 1f || m.damageTaken > 1f || m.power < 1f);
        stunUntil = 0f; bindUntil = 0f;
        Recalc();
    }
    // ★ 2026-11-02 5章 消散：強化（攻撃・速さ・受けるダメージ減）とシールドを消す。弱体（遅い・受けるダメージ増）は残す
    public void Dispel()
    {
        mods.RemoveAll(m => m.power > 1f || m.speed > 1f || m.damageTaken < 1f || m.knockbackImmune || m.crit > 0f || m.regen > 0f);
        shield = 0f; shieldUntil = 0f;
        Recalc();
    }
    public event System.Action OnShieldBroken;
    public void AddShield(float amount, float duration)
    {
        shield = Mathf.Max(Shield, amount);
        shieldUntil = Time.time + duration;
    }
    public float ShieldMax { get; private set; }
    // ★ 2026-11-14 泡の守り：張った時の大きさを覚える（残りを大きさで見せる）／時間が来て自分から弾ける（OnShieldBroken は呼ばない）
    public void SetShield(float amount, float duration) { shield = amount; ShieldMax = amount; shieldUntil = Time.time + duration; }
    public void ClearShield() { shield = 0f; shieldUntil = 0f; }
    // 吸ったあとに残るダメージを返す
    public float AbsorbShield(float damage)
    {
        float left = Shield;
        if (left <= 0f || damage <= 0f) return damage;
        float used = Mathf.Min(left, damage);
        shield = left - used;
        if (shield <= 0.001f) { shield = 0f; shieldUntil = 0f; OnShieldBroken?.Invoke(); }
        return damage - used;
    }

    // ★ 2026-10-29 不倒（不倒の角）：倒れるダメージを受けた時、HPを1残して、少しの間ダメージを受けない（1回だけ）
    float lastStandDuration, invincibleUntil;
    public bool Invincible => Time.time < invincibleUntil;
    public bool LastStandReady => lastStandDuration > 0f;
    public float InvincibleLeft => Mathf.Max(0f, invincibleUntil - Time.time);
    public event System.Action OnLastStand;
    // ★ 2026-11-18 脱兎（常時）：よけた後の少しの間、ダメージを受けない
    public void AddInvincible(float seconds) { if (seconds > 0f) invincibleUntil = Mathf.Max(invincibleUntil, Time.time + seconds); }
    public void ArmLastStand(float duration) => lastStandDuration = Mathf.Max(lastStandDuration, duration);
    public bool TryLastStand()
    {
        if (lastStandDuration <= 0f) return false;
        invincibleUntil = Time.time + lastStandDuration;
        lastStandDuration = 0f;
        OnLastStand?.Invoke();
        return true;
    }

    public static SkillStatus Of(Component c)
    {
        if (c == null) return null;
        SkillStatus s = c.GetComponent<SkillStatus>();
        if (s != null) return s;
        s = c.gameObject.AddComponent<SkillStatus>();
        c.gameObject.AddComponent<SkillStatusVisual>(); // ★ 効果の見た目（オーラ・星など）
        return s;
    }

    // 付いていれば返す（付いていない＝効果なし）
    public static SkillStatus Find(Component c) =>
        c != null ? c.GetComponentInParent<SkillStatus>() : null;

    public static bool IsCharmed(Component c) { SkillStatus s = Find(c); return s != null && s.Charmed; }
    public static float Power(Component c) { SkillStatus s = Find(c); return s != null ? s.PowerMul : 1f; }
    public static float Speed(Component c) { SkillStatus s = Find(c); return s != null ? s.SpeedMul : 1f; }

    // regenCap：持続回復で回復する合計（最大HPの割合）。0以下なら上限なし
    public void Add(float duration, float speed = 1f, float power = 1f, float damageTaken = 1f, bool knockbackImmune = false,
                    float regen = 0f, float regenCap = 0f, Color? color = null, bool stunImmune = false)
    {
        if (StunImmune && speed < 1f) return;   // ★ 2026-11-14 荒熊の怒り：遅さが効かない
        if (StatusImmune && IsDebuff(speed, power, damageTaken)) return;   // ★ 2026-11-16 状態を受けない（王の玉座）
        mods.Add(new Mod
        {
            until = Time.time + duration,
            speed = speed, power = power, damageTaken = damageTaken,
            knockbackImmune = knockbackImmune, regen = regen,
            regenLeft = regenCap > 0f ? regenCap : float.MaxValue,
            color = color, stunImmune = stunImmune,
        });
        Recalc();
    }
    // ★ 2026-11-14 効き目を早く終わらせる（色で見分ける。同じ色の強化を全部）
    public void RemoveByColor(Color color)
    {
        if (mods.RemoveAll(m => m.color.HasValue && m.color.Value == color) > 0) Recalc();
    }

    public void Stun(float duration) { if (!StunImmune && !StatusImmune) stunUntil = Mathf.Max(stunUntil, Time.time + duration); }
    public void ForceStun(float duration) => stunUntil = Mathf.Max(stunUntil, Time.time + duration);   // ★ 2026-12-18 ボスの崩し（効かない状態でもすくむ）
    public void Charm(float duration) { if (!StatusImmune) charmUntil = Mathf.Max(charmUntil, Time.time + duration); }

    // ★ 身代わり：受けるダメージを、ほかの誰かに渡す。f が true を返したら、自分は受けない
    public void SetRedirect(System.Func<float, bool> f, float duration)
    {
        redirect = f;
        redirectUntil = Time.time + duration;
    }
    public bool Redirecting => redirect != null && Time.time < redirectUntil;
    public bool TryRedirect(float damage) => Redirecting && redirect(damage);

    // ★ 2026-11-14 脱兎（§4-5）：よけは「最大 HP の threshold 以上の攻撃」に反応し、最大 HP の capRatio までのダメージを消す。
    //   それより小さい攻撃はまるごとよけ、大きい攻撃は消せる量だけ減らして残りを受ける。capRatio 1・threshold 0 なら今まで通り（2章の命の種・祝福）
    float dodgeCapRatio = 1f, dodgeThreshold = 0f;
    public float DodgeCapRatio => dodgeCapRatio;
    public bool LastDodgeFull { get; private set; } = true;
    public float LastDodgeAbsorbed { get; private set; }
    public void AddDodge(int max = 1, float capRatio = 1f, float threshold = 0f)
    {
        dodgeCharges = Mathf.Min(max, dodgeCharges + 1);
        dodgeCapRatio = capRatio; dodgeThreshold = threshold;
    }

    // 攻撃を受けた時に呼ぶ。よけたら true（残りのダメージ 0）
    // 何回目のよけか（脱兎を何個も付けた時、どの脱兎がこのよけを使ったかを1つに決めるため）
    public int DodgeSerial { get; private set; }

    public bool TryDodge() => TryDodge(float.MaxValue, 1f) <= 0f;

    // ★ 2026-11-18 脱兎（常時・プレイヤー）：受けた攻撃を確率でまるごとよける。スキルが毎フレーム KeepDodgeChance で保つ。
    //   何個付けても確率は足さない（いちばん大きい物だけ）。ためた「よけ」より先に試し、当たったら「よけ」は減らさない
    float dodgeChance, dodgeChanceUntil;
    public event System.Action OnChanceDodged;
    public void KeepDodgeChance(float chance, float seconds)
    {
        dodgeChance = Time.time < dodgeChanceUntil ? Mathf.Max(dodgeChance, chance) : chance;
        dodgeChanceUntil = Mathf.Max(dodgeChanceUntil, Time.time + seconds);
    }

    // 残りのダメージを返す（よけなかった時は damage のまま）
    public float TryDodge(float damage, float maxHP)
    {
        if (damage > 0f && Time.time < dodgeChanceUntil && Random.value < dodgeChance)
        {
            OnChanceDodged?.Invoke();
            return 0f;
        }
        if (dodgeCharges <= 0 || damage <= 0f) return damage;
        if (damage < maxHP * dodgeThreshold) return damage;   // 小さすぎる攻撃には反応しない
        dodgeCharges--;
        DodgeSerial++;
        float cap = maxHP * dodgeCapRatio;
        float left = damage <= cap ? 0f : damage - cap;
        LastDodgeFull = left <= 0f;
        LastDodgeAbsorbed = damage - left;
        OnDodged?.Invoke();
        return left;
    }

    void Update()
    {
        if (mods.RemoveAll(m => Time.time >= m.until) > 0) Recalc();

        // 回復し続ける（半魔の目覚め）。効果ごとに回復できる残りがあり、使い切ったらその効果の回復は止まる
        if (Regen > 0f && (regenTimer += Time.deltaTime) >= 0.5f)
        {
            float k = 0f;
            foreach (Mod m in mods)
            {
                if (m.regen <= 0f || m.regenLeft <= 0f) continue;
                float h = Mathf.Min(m.regen * regenTimer, m.regenLeft);
                m.regenLeft -= h;
                k += h;
            }
            regenTimer = 0f;
            if (k > 0f)
            {
                EnemyController e = GetComponent<EnemyController>();
                if (e != null) e.HealHP(e.maxHP * k);
                PlayerController p = GetComponent<PlayerController>();
                if (p != null) p.Heal(p.MaxHP * k);
            }
            else Recalc();   // 全部使い切った：回復の表示（Regen）を消す
        }
    }

    void Recalc()
    {
        float sp = 1f, pw = 1f, dt = 1f, rg = 0f, cr = 0f, mt = 1f, hm = 1f, bl = 0f; bool kb = false, si = false;
        Color? bc = null, gc = null;
        foreach (Mod m in mods)
        {
            sp *= m.speed; pw *= m.power; dt *= m.damageTaken; kb |= m.knockbackImmune; if (m.regenLeft > 0f) rg += m.regen; cr += m.crit; mt *= m.magicTaken; hm *= m.healMul;
            si |= m.stunImmune;
            if (m.color.HasValue)
            {
                if (m.power > 1f || m.speed > 1f) { bc = m.color; bl = Mathf.Max(bl, m.until - Time.time); }
                else if (m.damageTaken < 1f) gc = m.color;
            }
        }
        SpeedMul = sp; PowerMul = pw; DamageTakenMul = dt; KnockbackImmune = kb; Regen = rg; CritBonus = cr; MagicTakenMul = mt; HealMul = hm;
        BuffColor = bc; GuardColor = gc; StunImmune = si; BuffLeft = bl;
    }
}
