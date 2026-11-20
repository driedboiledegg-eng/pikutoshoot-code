using UnityEngine;
using UnityEngine.Events;

public class PlayerController : MonoBehaviour
{
    // ★ 2026-10-26：いまのプレイヤー（タグで毎回探さないように）
    public static PlayerController Current { get; private set; }
    void OnEnable() => Current = this;
    void OnDisable() { if (Current == this) Current = null; }

    [Header("=== HPの設定 ===")]
    public float maxHP = 100f;

    [Header("=== 基礎攻撃力 ===")]
    [Tooltip("プレイヤーの基礎攻撃力\n" +
             "アクセサリボーナスと合わせて武器の参照率に使われる")]
    public float basePower = 10f;

    // アクセサリボーナスを加えた合計攻撃力（外部から読む用）
    [HideInInspector]
    public float attackBonus = 0f;

    // ★ 攻撃力（2026-10-25）＝ 本体の基礎攻撃力 ＋ アクセサリ ＋ 装備している武器の基礎攻撃力の合計
    //   武器1本のダメージは、この攻撃力 × その武器の攻撃参照率（武器の基礎攻撃力は、全部の武器の攻撃力を底上げする）
    //   ★ 2026-10-31：章をクリアするごとの強化（ChapterClearBonus）の割合を掛ける
    public float TotalAttackPower => (basePower + attackBonus + WeaponPowerSum) * chapterAttackRate;
    float chapterAttackRate = 1f;

    // 戦闘の外（装備・強化の画面）で攻撃力を計算する時の本体の基礎攻撃力（戦闘に出た時の値を覚える。main の Player と同じ 12）
    public static float LastBasePower = 12f;
    // ★ 2026-10-28：戦闘の外（スキルの詳細）で回復の合計を出す時の最大HP（最後に戦った時の値。アクセサリ込み）
    public static float LastMaxHP = 400f;

    static readonly System.Collections.Generic.List<WeaponBase> weaponBuffer = new System.Collections.Generic.List<WeaponBase>();
    int weaponPowerFrame = -1;
    float weaponPowerSum;
    public float WeaponPowerSum
    {
        get
        {
            if (Time.frameCount != weaponPowerFrame)
            {
                weaponPowerFrame = Time.frameCount;
                weaponPowerSum = 0f;
                GetComponentsInChildren(weaponBuffer);   // ★ 毎フレーム配列を作らない
                foreach (WeaponBase w in weaponBuffer)
                    if (w != null && w.enabled && !w.isPhantom) weaponPowerSum += w.attackPower;   // ★ 2026-10-29 分身の幻影は数えない
            }
            return weaponPowerSum;
        }
    }

    [Header("=== MPの設定 ===")]
    public float maxMP = 100f;

    [Tooltip("毎秒どれだけMP回復するか")]
    public float mpRecoveryPerSecond = 5f;

    [Header("=== 無敵時間（秒）===")]
    [Tooltip("ダメージを受けた後の無敵時間")]
    public float invincibleDuration = 1f;

    [Header("=== イベント ===")]
    public UnityEvent onDeath;
    public UnityEvent<float> onHPChanged;  // 引数：現在HP割合(0〜1)
    public UnityEvent<float> onMPChanged;  // 引数：現在MP割合(0〜1)

    // ★ 実際にダメージを受けた時（無敵・バリア・無効化で防いだ時は呼ばれない）
    public event System.Action OnDamaged;

    // 内部変数
    private float currentHP;
    private float currentMP;
    private bool isInvincible = false;
    private float invincibleTimer = 0f;
    private bool isBarrierActive = false;

    // アクセサリ効果で加算される防御力
    [HideInInspector]
    public float defenseBonus = 0f;

    // アクセサリ効果：確率でダメージ無効（0〜1）
    [HideInInspector]
    public float damageNullifyChance = 0f;
    [Tooltip("受ける回復の追加（アクセサリ。0.15＝+15%）")]
    public float healBoostBonus = 0f;   // ★ 2026-10-29

    // 外からHPを読めるようにする
    public float CurrentHP => currentHP;
    public float MaxHP => maxHP;
    public float HPRatio => currentHP / maxHP;

    // 外からMPを読めるようにする
    public float CurrentMP => currentMP;
    public float MaxMP => maxMP;
    public float MPRatio => currentMP / maxMP;

    void Awake()
    {
        // ★ 2026-10-28：死神ショップで買った基礎の値を足す（買った回数 × 効果の量）
        basePower += DeathShopManager.SumEffect(DeathShopItemData.EffectType.BaseAttackUp);
        maxHP += DeathShopManager.SumEffect(DeathShopItemData.EffectType.BaseHpUp);
        maxMP += DeathShopManager.SumEffect(DeathShopItemData.EffectType.BaseMpUp);
        // ★ 2026-10-31：章をクリアするごとの強化（死神ショップとは別）
        maxHP += ChapterClearBonus.Hp;
        maxMP += ChapterClearBonus.Mp;
        chapterAttackRate = ChapterClearBonus.AttackMultiplier;
        LastBasePower = basePower;
        // ★ 見た目はスライム（PlayerSlimeVisual）。シーンに置いた1枚絵は隠す
        if (GetComponent<PlayerSlimeVisual>() == null) gameObject.AddComponent<PlayerSlimeVisual>();
    }

    // ★ 2026-10-28：倒れた（ゲームオーバーの演出が始まった）。この後は敵にダメージが入らず、ステージクリアにもならない
    public static bool Downed { get; private set; }

    void Start()
    {
        Downed = false;
        currentHP = maxHP;
        currentMP = maxMP; // MPは最初は満タン
    }

    void Update()
    {
        LastMaxHP = maxHP;
        // バリア中は無敵タイマーに関係なく無敵を維持
        if (!isBarrierActive)
        {
            if (isInvincible)
            {
                invincibleTimer -= Time.deltaTime;
                if (invincibleTimer <= 0f)
                    isInvincible = false;
            }
        }

        // MPの自動回復
        RecoverMP();
    }

    // MPを毎フレーム少しずつ回復する
    void RecoverMP()
    {
        if (currentMP >= maxMP) return;

        currentMP += mpRecoveryPerSecond * Time.deltaTime;
        currentMP = Mathf.Min(currentMP, maxMP); // 最大値を超えない

        onMPChanged?.Invoke(MPRatio);
    }

    // 敵と接触した時
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            TakeDamage(10f);
        }
    }

    // ダメージを受ける
    public void TakeDamage(float damage) => TakeDamage(damage, null, 0f);
    public void TakeDamage(float damage, WeaponElement? element) => TakeDamage(damage, element, 0f);

    // ★ 2026-11-04 防御力（アクセサリの合計。武器の分は今は0）：受けるダメージ ＝ 攻撃 × 100 ÷（100＋防御）
    //   防御30で −23%、100で半分。0にはならない。敵の「防御貫通」は防御の割合を無視する
    public static float DefenseCut(float defense) => defense <= 0f ? 0f : defense / (100f + defense);
    public static float DefenseMultiplier(float defense, float pierce = 0f) => 100f / (100f + Mathf.Max(0f, defense) * Mathf.Clamp01(1f - pierce));

    // ★ 2026-10-28：攻撃の属性つき（魔法の攻撃は、樹の帳などで減らせる）。defenseBreakRate：敵の攻撃の防御貫通（0〜1）
    public static event System.Action<EnemyController> HitByEnemy;
    public void TakeDamage(float damage, WeaponElement? element, float defenseBreakRate)
    {
        if (element == WeaponElement.Magic) damage *= SkillStatus.MagicTaken(this);
        damage *= DefenseMultiplier(defenseBonus, defenseBreakRate);   // ★ 2026-11-04 防御力
        if (dying) return;   // 倒れる演出の間は受けない
        if (isInvincible || isBarrierActive) return;

        // ★ スキルの効果：よけ（脱兎）・受けるダメージの倍率（祈りの灯Lv3・遠吠えLv5 など）
        SkillStatus st = GetComponent<SkillStatus>();
        if (SkillStatus.PlayerHidden) return;   // ★ 羽隠れ：姿を隠している間は当たらない
        if (st != null)
        {
            if (st.Invincible) return;            // ★ 2026-10-29 不倒の角の無敵
            damage = st.TryDodge(damage, maxHP);   // ★ 2026-11-14 脱兎：まるごとよける／消せる量だけ減らす
            if (damage <= 0f) return;
            // ★ 2026-11-16 3章 §0：守りを通す攻撃（焼き入れの敵版）は、軽減・シールド・鉄壁の構えを無視する
            bool pierce = HitContext.PiercesGuards;
            damage *= pierce ? Mathf.Max(1f, st.DamageTakenMul) : st.DamageTakenMul;
            damage = st.FilterIncoming(damage, pierce);   // ★ 鉄壁・岩の鱗
            if (damage <= 0f) return;
            if (st.TryRedirect(damage)) return; // ★ 身代わりの群れ：仲間・分身が代わりに受ける
            if (!pierce) damage = st.AbsorbShield(damage);   // ★ 2026-10-29 泡の守りのシールド
            if (damage <= 0f) return;
        }

        // 確率でダメージ無効
        if (damageNullifyChance > 0f &&
            Random.value < damageNullifyChance)
        {
            GameLog.Verbose("🛡️ ダメージ無効！");
            return;
        }

        // ★ 2026-10-31 一度に溶けないように（プレイヤーは動けないので、気づく前に倒れていた）
        //   ③ 当たった直後に重なった攻撃は半分。② 節目の守りの間は半分。② 1回の攻撃ではHPの節目（50%・25%）を越えない
        if (Time.time - lastHitTime < StackWindow) damage *= StackRate;
        if (Time.time < thresholdGuardUntil) damage *= ThresholdGuardRate;
        damage = ClampToThreshold(damage);
        lastHitTime = Time.time;
        Chapter8Field.Record(this, damage);   // ★ 2026-11-02 8章 武神の拳
        // ★ 2026-11-18 群猟（敵の狼）：敵の武器・体の攻撃がプレイヤーに当たった（よけ・守りで 0 になった時は呼ばない）
        if (HitContext.IsWeaponHit && HitContext.attacker is EnemyController hitBy) HitByEnemy?.Invoke(hitBy);

        // ★ 2026-11-16 3章 §0：ダメージを後に回す（不屈の酒）。HP から引かずに溜める（見た目・音は使うスキルが出す）
        if (st != null && st.Deferring)
        {
            st.Defer(damage);
            OnDamaged?.Invoke();
            isInvincible = true;
            invincibleTimer = invincibleDuration;
            return;
        }

        currentHP -= damage;
        currentHP = Mathf.Max(currentHP, 0f);
        if (currentHP <= 0f && st != null && st.TryLastStand()) currentHP = 1f;   // ★ 2026-10-29 不倒の角：HPを1残して無敵
        if (currentHP <= 0f && Unyielding.TryRevive(this)) currentHP = maxHP * 0.3f;   // ★ 2026-11-09 霊槍：1ステージに1回、HP3割で立ち上がる
        // ★ 2026-10-28：0章（チュートリアル）では倒れない。HPは必ず1残る
        if (Chapter0.Contains(GameManager.Instance != null ? GameManager.Instance.currentStageData : null))
            currentHP = Mathf.Max(currentHP, 1f);

        GameLog.Verbose($"Player HP: {currentHP}/{maxHP}");

        onHPChanged?.Invoke(HPRatio);

        // ★ 被弾を通知する（周回中の武器がブレる演出などに使う）
        OnDamaged?.Invoke();
        Sound.Play(Sound.PlayerHurt, 1f, null, 0.15f);   // ★ 2026-10-26

        isInvincible = true;
        invincibleTimer = invincibleDuration;

        if (currentHP <= 0f)
            Die();
    }

    // ━━━ HPの節目（2026-10-31）━━━
    //   1回の攻撃では、HPの50%・25%の節目を越えて減らない。節目で止まったら、画面の縁が赤く光り、少しの間受けるダメージが半分になる
    //   回復して節目より上に戻れば、また効く
    //   ★ 2026-11-01 ただし一度効いた節目は、しばらく（ThresholdCooldown 秒）効かない
    //     （持続回復で節目のすぐ上に戻るたびに止まり続け、50%から削れなかった）
    static readonly float[] Thresholds = { 0.5f, 0.25f };
    const float ThresholdCooldown = 10f;
    readonly float[] thresholdReadyAt = new float[2];
    const float ThresholdGuardSeconds = 1.5f;
    const float ThresholdGuardRate = 0.5f;
    const float StackWindow = 0.3f;   // 当たってからこの秒数の間に重なった攻撃は
    const float StackRate = 0.5f;     // この倍率（4人のボス・一斉射撃でまとめて削られないように）
    float lastHitTime = -10f, thresholdGuardUntil;

    float ClampToThreshold(float damage)
    {
        for (int i = 0; i < Thresholds.Length; i++)
        {
            float line = maxHP * Thresholds[i];
            if (currentHP > line && currentHP - damage < line)
            {
                if (Time.time < thresholdReadyAt[i]) continue;   // しばらく前に効いたばかり
                thresholdReadyAt[i] = Time.time + ThresholdCooldown;
                thresholdGuardUntil = Time.time + ThresholdGuardSeconds;
                LowHPWarning.Threshold();
                return currentHP - line;
            }
        }
        return damage;
    }

    // ★ 2026-11-16 3章 §5 不屈の酒：後に回したダメージを払う。軽減・シールド・無敵・節目に関係なく HP から引く（倒れることもある。被弾の音と演出は出さない）
    public void PayDeferred(float amount)
    {
        if (dying || amount <= 0f) return;
        currentHP = Mathf.Max(0f, currentHP - amount);
        SkillStatus st = SkillStatus.Find(this);
        if (currentHP <= 0f && st != null && st.TryLastStand()) currentHP = 1f;
        if (currentHP <= 0f && Unyielding.TryRevive(this)) currentHP = maxHP * 0.3f;
        if (Chapter0.Contains(GameManager.Instance != null ? GameManager.Instance.currentStageData : null))
            currentHP = Mathf.Max(currentHP, 1f);
        onHPChanged?.Invoke(HPRatio);
        if (currentHP <= 0f) Die();
    }

    // ★ 2026-10-28：チュートリアル用。無敵やよけに関係なく、必ずダメージを受ける（HPは1より下げない）
    public void ForceDamage(float damage)
    {
        if (dying) return;
        currentHP = Mathf.Max(1f, currentHP - Mathf.Max(0f, damage));
        onHPChanged?.Invoke(HPRatio);
        OnDamaged?.Invoke();
        Sound.Play(Sound.PlayerHurt, 1f, null, 0.15f);
    }

    // ★ 2026-11-16：チュートリアル用。音も被弾の演出も出さずに、HP を決まった割合にする（0 章②を HP 半分で始める）
    public void SetHPRatioQuiet(float ratio)
    {
        if (dying) return;
        currentHP = Mathf.Max(1f, maxHP * Mathf.Clamp01(ratio));
        onHPChanged?.Invoke(HPRatio);
    }

    // ★ HPを払う（荒熊の怒りなど、HPを使うスキル）。攻撃を受けた扱いにはせず、HPは1より下げない
    public void PayHP(float amount)
    {
        currentHP = Mathf.Max(1f, currentHP - Mathf.Max(0f, amount));
        onHPChanged?.Invoke(HPRatio);
        Chapter10Field.OnPaid(this, Mathf.Max(0f, amount));   // ★ 2026-11-02 10章 血を魔力に
    }

    // MPを消費する（スキルから呼ばれる）
    // 消費できた場合はtrueを返す、MPが足りない場合はfalseを返す
    public bool ConsumeMP(int amount)
    {
        if (currentMP < amount)
        {
            GameLog.Verbose($"MPが足りない！ 現在:{currentMP:F0} 必要:{amount}");
            return false;
        }

        currentMP -= amount;
        currentMP = Mathf.Max(currentMP, 0f);

        GameLog.Verbose($"MP消費: -{amount} 残り:{currentMP:F0}/{maxMP}");

        onMPChanged?.Invoke(MPRatio);
        return true;
    }

    // MPを直接回復する（アイテムなどから呼ぶ用）
    public void RecoverMPInstant(float amount)
    {
        currentMP += amount;
        currentMP = Mathf.Min(currentMP, maxMP);

        onMPChanged?.Invoke(MPRatio);
    }

    // HPを回復する（スキルで使う）
    public void Heal(float amount)
    {
        if (Chapter5Hits.IsBurning(this)) amount *= 0.5f;   // ★ 2026-11-02 5章：燃えている間は回復が半分
        if (Chapter8Field.HealBlocked(this)) return;         // ★ 8章 武神の試練：領域の中では回復しない
        amount *= SkillStatus.HealBoost(this) * (1f + healBoostBonus);   // ★ 受ける回復が増える（2026-10-29 世界樹の若葉。アクセサリ）
        // ★ 2026-10-26 回復の音（少しずつ回復する時に鳴り続けないよう、最大HPの3%以上の時だけ・間を空ける）
        if (amount >= maxHP * 0.03f && currentHP < maxHP) Sound.Play(Sound.PlayerHeal, 0.8f, null, 0.6f);
        currentHP += amount;
        currentHP = Mathf.Min(currentHP, maxHP);

        GameLog.Verbose($"回復！ Player HP: {currentHP}/{maxHP}");

        onHPChanged?.Invoke(HPRatio);
    }

    // 外からの無敵設定（バリアスキルから呼ばれる）
    public void SetInvincible(bool value)
    {
        isBarrierActive = value;
    }

    // 死亡処理
    // ★ 倒れる時は、すぐゲームオーバーにせず、スローでコアが砕ける演出を見せてから（PlayerDeathFx、2026-10-25）
    bool dying;
    public bool IsDying => dying;
    public void ForceDown() => Die();   // ★ 2026-11-02 時間内に倒す（10章の土星の自爆）で負け
    void Die()
    {
        if (dying) return;
        dying = true;
        Downed = true;
        GameLog.Verbose("=== ゲームオーバー ===");
        GameOverAdvice.Capture();   // 倒れた瞬間の敵を見て、次に勝つための助言を決める
        DefeatRecord.Capture();     // ★ 2026-11-19 やられた敵と残りHP（負けた画面の主役）
        PlayerDeathFx.Play(this, () => onDeath?.Invoke());
    }
}