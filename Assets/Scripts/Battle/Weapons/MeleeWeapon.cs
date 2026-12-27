using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class MeleeWeapon : WeaponBase
{
    [Header("=== 近接武器設定 ===")]
    [Tooltip("攻撃準備時の武器の移動速度")]
    public float dashSpeed = 15f;

    [Tooltip("斬撃の回数（2〜3）")]
    public int slashCount = 2;
    float holyCharge;   // ★ 2026-11-09 聖樹の木剣：払った弾のHP（次の一振りに乗せる）

    // ★ 1回の攻撃で振る回数：武器のデータの slashCount ＋ そのレベルの「斬撃回数+」（ExtraSlash）。
    //   武器ごとに違う（木の枝は1回、木剣は2回、鎌は3回など）。敵の近接攻撃も同じ数え方（EnemyVisualController）
    public const int BaseSlashCount = 2;
    public static int SlashCountFor(WeaponData data, int level, int baseCount = -1)
    {
        WeaponLevelData lv = data != null ? data.GetLevelData(level) : null;
        return SlashCountFor(data, lv != null ? lv.uniqueEffects : null, baseCount);
    }

    // ★ 2026-11-01 刻印の一覧から数える（持ち物の1本ずつの刻印。Engravings.Effective）
    public static int SlashCountFor(WeaponData data, List<UniqueEffect> effects, int baseCount = -1)
    {
        int count = baseCount > 0 ? baseCount : (data != null ? data.slashCount : BaseSlashCount);
        if (effects != null)
            foreach (UniqueEffect effect in effects)
                if (effect != null && effect.effectType == UniqueEffectType.ExtraSlash) count += (int)effect.effectValue;
        return Mathf.Max(1, count);
    }

    [Tooltip("斬撃の間隔（秒）")]
    public float slashInterval = 0.15f;

    [Tooltip("斬撃エフェクトのPrefab")]
    public GameObject slashEffectPrefab;

    [Tooltip("攻撃が当たった位置に出るエフェクト\n" +
             "HitSlashEffect Prefabをドラッグしてください")]
    public GameObject hitSlashEffectPrefab;

    [Tooltip("斬撃の範囲（半径）")]
    public float slashRadius = 0.8f;

    [Tooltip("ONなら新しい当たりの演出（斬った時は火花、防いだ時は弾く光）を使う（MeleeImpactEffect）\n" +
             "OFFなら以前の斬撃エフェクトのPrefab")]
    public bool useImpactEffects = true;

    [Tooltip("軌道に戻る速さ")]
    public float returnSpeed = 5f;

    [Tooltip("長押し時の最小半径")]
    public float minRadius = 0.5f;

    // 近接武器は長押しで半径が小さくなる
    protected override bool InvertHoldRadius => true;
    protected override float MinRadius => minRadius;

    // ★ バグ修正：WeaponBaseのmaxRadius/orbitSpeedAtMaxRadiusは
    //   近接武器では使われず、代わりにminRadius/orbitSpeedAtMinRadiusが
    //   使われるため、ここでWeaponDataの値を明示的に反映する
    // ━━━ ★ 2026-11-12 刻印の作り直し（docs/ENGRAVING_PLAN.md）━━━
    //   余力斬り／余力払い・連鎖・斬撃波・斬撃+1（7割）・空振り返し／払い直し・盾割り・一点集中・先回り・続け払い はここで数える
    bool anyHitThisAttack;      // この攻撃で1回でも当たった（空振り返し）
    int missRecoverLeft;        // 払い直し・空振り返しの残り回数
    float overkillPool;         // 余力斬り：倒して余った攻撃力
    protected override void OnEngravingsApplied(List<UniqueEffect> list)
    {
        float v = EngraveRuntime.Value(list, UniqueEffectType.Intercept, 1f);
        if (v != 1f) dashSpeed *= v;   // 先回り：弾を迎えに行く速さ
    }

    public override void ApplyWeaponData(WeaponData data, int level)
    {
        base.ApplyWeaponData(data, level);
        if (data == null) return;
        ApplySwingTrailLevel();   // ★ 2026-11-22 強化の見た目

        minRadius = data.altRadius;
        orbitSpeedAtMinRadius = data.orbitSpeedAtMax;
        slashCount = Mathf.Max(1, data.slashCount);   // ★ 振る回数は武器ごと（以前は Prefab の2回に固定）
        if (data.slashRadius > 0f) slashRadius = data.slashRadius;   // ★ 当たる広さも武器ごと（村長の木剣は広い）
        // ★ 2026-11-02 4章の守り：蒸気の噴出口（弾がたまった時だけ噴く）・魔導の避雷針（魔法の弾を吸う）
        if (holdSource == null)
        {
            SteamVentGuard.Attach(this, data);
            LightningRodGuard.Attach(this, data);
            ChainWallGuard.Attach(this, data);   // ★ 2026-11-09 裁きの鎖
        }
    }

    // ★ 2026-11-02 蒸気の噴出口：ふつうの狙い・攻撃はしない（SteamVentGuard が噴く）
    protected override bool SuppressTargeting => weaponData != null && weaponData.ventMinBullets > 0 && holdSource == null;

    // ━━━ 2026-11-02 4章：鎖鋸の重ね（当て続けるほど速く強い）━━━
    int rampStacks, gatherFrame = -1;
    float lastRampHit = -99f;
    const int RampMax = 6;
    float RampDamage => weaponData != null && weaponData.rampPerHit > 0f ? 1f + weaponData.rampPerHit * rampStacks : 1f;

    // 敵に当たった時の4章の仕組み（杭打ち機の後ろ抜き・鎖鋸の重ね・双剣の薬）
    void ApplyChapter4Hit(EnemyController enemy, float dealt, Vector3 center, int index)
    {
        if (weaponData == null || enemy == null || holdSource != null) return;
        if (weaponData.pierceBehind > 0f)
            Chapter4Hits.PierceBehind(enemy, player != null ? player.position : center, dealt, weaponData.pierceBehind, strikeCritical, element);
        if (weaponData.rampPerHit > 0f)
        {
            if (rampStacks < RampMax) rampStacks++;
            lastRampHit = Time.time;
            if (rampStacks >= 3) SkillParticles.Burst(enemy.transform.position, new Color(1f, 0.7f, 0.3f, 1f), rampStacks, 2.5f, 0.2f, 0.06f);
        }
        if (weaponData.alchemyBurstRadius > 0f)
            Chapter4Hits.Alchemy(enemy, index % 2 == 0, dealt, weaponData.alchemyBurstRadius, weaponData.alchemyBurstRate, element);
        // ★ 2026-11-08 鍬：当てた敵を土ごと自分の方へかき寄せる（近接でも pullDistance を使う）
        if (weaponData.pullDistance > 0f && !enemy.isObjective)
            Chapter4Hits.Pull(enemy, weaponData.pullDistance);
        // ★ 2026-12-27 鍬：打った場所へ、周りの敵を土ごとかき集める（1 振りに 1 回）
        if (weaponData.gatherRadius > 0f && gatherFrame != Time.frameCount)
        {
            gatherFrame = Time.frameCount;
            GatherSoil.Rake(enemy.transform.position, weaponData.gatherRadius, player != null ? player.position : center);
        }
        // ★ 2026-11-08 回転ドリル：当てた敵に食い込み、削り続ける。食い込んでいる間はその敵の守りを無視
        if (weaponData.grindSeconds > 0f && !enemy.isObjective)
            GearGrind.Attach(enemy, weaponData.grindSeconds, dealt * weaponData.grindDamageRate, element, GetComponent<SpriteRenderer>(), 1f);
        // ★ 2026-11-08 共鳴剣：最近斬った敵に印、斬るたびに印の敵へ共鳴
        if (weaponData.resonanceRate > 0f)
            ResonanceMark.OnHit(this, weaponData, enemy, dealt, element);
    }

    // 目標の位置を記録
    private Vector3 targetPosition;

    // 攻撃中フラグ（斬撃コルーチン中）
    private bool isAttacking = false;
    bool blockingBullet;   // 盾が弾に触れた：振りかぶらずに弾く

    // Firing状態に入った瞬間
    protected override void OnFiringEnter()
    {
        missRecoverLeft = Mathf.RoundToInt(EngraveValue(UniqueEffectType.MissRecover, 0f));   // ★ 2026-11-12 払い直し（守り）は弾を迎えに行く間に使う
        if (currentTarget != null)
        {
            targetPosition = currentTarget.transform.position;
            lastTargetPosition = targetPosition;
        }
    }

    // 攻撃処理
    protected override void OnAttack(
        GameObject target,
        float damage,
        float defenseBreakRate,
        bool isCritical = false)
    {
        if (!isAttacking)
        StartCoroutine(PerformSlashes(
            damage, defenseBreakRate, isCritical));
    }

    // ━━━ 1回の攻撃（斬撃を slashCount 回）━━━
    // この攻撃の間だけ使う値（斬撃ごとの処理 Strike で使う）
    float strikeDamage, strikeBreakRate;
    bool strikeCritical;
    int strikeMaxTargets, strikeMaxBullets;
    float strikeMaxDamagePercent;
    Vector3 lastTargetPosition;

    IEnumerator PerformSlashes(
        float damage, float defenseBreakRate,
        bool isCritical = false)
    {
        isAttacking = true;
        float motionStart = Time.time;   // ★ 2026-12-08（2）振りを長くした分を、次の待ちから引く
        if (Time.time - lastRampHit > 1.2f) rampStacks = 0;   // ★ 2026-11-02 鎖鋸：しばらく当てないと元に戻る

        // WeaponDataから斬撃回数の追加・多段制限値を取得
        int totalSlashCount = slashCount;
        strikeMaxTargets = 0;
        strikeMaxBullets = 0;
        strikeMaxDamagePercent = 100f;
        strikeDamage = damage;
        strikeBreakRate = defenseBreakRate;
        strikeCritical = isCritical;
        anyHitThisAttack = false;
        overkillPool = 0f;
        missRecoverLeft = Mathf.RoundToInt(EngraveValue(UniqueEffectType.MissRecover, 0f));

        if (weaponData != null)
        {
            WeaponLevelData lvData =
                weaponData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                strikeMaxTargets = lvData.maxTargetCount;
                strikeMaxBullets = lvData.maxBulletIntercept;
                strikeMaxDamagePercent = lvData.maxDamagePercent;
                // ★ 2026-11-12 一点集中：当たる敵を1体に絞り、威力 1.3倍
                if (EngraveOn(UniqueEffectType.Focus)) { strikeMaxTargets = 1; strikeDamage *= EngraveValue(UniqueEffectType.Focus, 1.3f); }

                foreach (UniqueEffect effect in Engravings)   // ★ 2026-11-01 この1本の刻印
                {
                    if (effect.effectType ==
                        UniqueEffectType.ExtraSlash)
                    {
                        totalSlashCount += (int)effect.effectValue;
                        GameLog.Verbose($"⚔️ 斬撃回数+{(int)effect.effectValue}！" +
                                  $" 合計:{totalSlashCount}回");
                    }
                }
            }
        }

        // ★ 2026-11-09 嵐羽の爪：狙っている敵の残りHPの割合で振る回数が変わる（満タンで hpRatioHits 回、瀕死で1回。刻印の「斬撃回数+」は上乗せ）
        if (weaponData != null && weaponData.hpRatioHits > 0 && holdSource == null && currentTarget != null)
        {
            EnemyController t = currentTarget.GetComponent<EnemyController>();
            if (t != null) totalSlashCount = Mathf.Clamp(Mathf.CeilToInt(t.HPRatio * weaponData.hpRatioHits - 0.001f), 1, weaponData.hpRatioHits) + Mathf.Max(0, totalSlashCount - slashCount);
        }

        // ★ 2026-10-30 3章：その場で3回転（不壊の盾）・回転斬り（両刃の大斧・王の両刃）
        if (spinGuardPending && weaponData != null && weaponData.spinGuardSeconds > 0f)
        {
            spinGuardPending = false;
            blockingBullet = false;
            yield return StartCoroutine(SpinGuard(weaponData.spinGuardSeconds * EngraveValue(UniqueEffectType.Persist, 1f)));   // ★ 2026-11-12 刻印「持続」
            FinishAttack(true);
            yield break;
        }
        if (UsesMeleeMotion && weaponData.spinRounds > 0 && holdSource == null && !blockingBullet)
        {
            yield return StartCoroutine(SpinAttack(weaponData.spinRounds + Mathf.Max(0, totalSlashCount - slashCount)));
            FinishAttack(false);
            yield break;
        }

        // ★ 弾を弾く時：触れた瞬間に1回当てて弾を消し（間に合わせるため）、
        //   そのまま武器の振る動きを本来の回数だけ振る（2026-10-25。以前は動きを省いて1回当てるだけで、村長の木剣も1回しか振らなかった）。
        //   弾いた後は、次まで早く戻る
        bool blocked = blockingBullet;
        if (blockingBullet)
        {
            blockingBullet = false;
            Strike(0, totalSlashCount);
        }

        // ★ 2026-10-29 対の剣：もう1本の刃を出して、並んで振る（対の近衛剣）
        bool twin = UsesMeleeMotion && weaponData != null && weaponData.twinStrike && holdSource == null;
        if (twin) CreateTwin();
        if (UsesMeleeMotion) EchoMirror(totalSlashCount);   // ★ 2026-12-19 白枝の近衛剣：反対側の分身の剣も鏡写しに振る

        for (int i = 0; i < totalSlashCount; i++)
        {
            if (UsesMeleeMotion)
            {
                if (!KeepTarget(i)) break;
                // ★ 型ごとの動き（溜め → 速い一撃 → 余韻）。一撃の瞬間に Strike を呼ぶ
                if (twin && twinBlade != null)
                {
                    bool twinDone = false;
                    StartCoroutine(PlayTwinMotion(i, totalSlashCount, () => twinDone = true));
                    yield return StartCoroutine(PlayMotion(i));
                    while (!twinDone) yield return null;
                    yield return new WaitForSeconds(0.02f);
                    continue;
                }
                yield return StartCoroutine(PlayMotion(i));
                yield return new WaitForSeconds(0.02f);
                continue;
            }

            // ─── 以前の動き（その場で拡大・縮小）───
            // ★ 2回目以降の斬撃でも、一撃ごとに弾けるような演出を入れる
            //   （1回目はExecuteAttackで既に再生されている）
            if (i > 0) PlayFireRelease();

            Strike(i, totalSlashCount);
            yield return new WaitForSeconds(slashInterval);
        }

        // ★ 2026-11-12 空振り返し：この攻撃で何も当たらなければ、待ちなしでもう一度振る（1回）
        if (!anyHitThisAttack && weaponType == WeaponType.Attack && missRecoverLeft > 0 && holdSource == null && !blocked)
        {
            missRecoverLeft--;
            SkillFx.Burst(transform.position, 0.2f, 0.9f, new Color(1f, 0.95f, 0.7f, 0.6f), 0.2f, SkillFx.Glow);
            if (UsesMeleeMotion) yield return StartCoroutine(PlayMotion(totalSlashCount));
            else Strike(totalSlashCount, totalSlashCount + 1);
        }

        transform.localScale = BaseLocalScale;
        if (swingTrail != null) swingTrail.emitting = false;
        if (twinBlade != null) StartCoroutine(FadeTwin(twinBlade));
        twinBlade = null;
        isAttacking = false;
        if (blocked) extraChargingTime = -chargingDuration * 0.6f;
        else if (rampStacks > 0) extraChargingTime = -chargingDuration * Mathf.Min(0.6f, 0.1f * rampStacks);   // ★ 鎖鋸：重ねるほど次が早い
        // ★ 2026-12-08（2）振りかぶり・予告を少し長くした分（振りのおよそ 1/3）、次の攻撃までの待ちを縮める（攻撃の間隔は前とほぼ同じ）
        if (UsesMeleeMotion) extraChargingTime -= Mathf.Min(chargingDuration * 0.5f, (Time.time - motionStart) * 0.33f);
        ChangeState(WeaponState.PostFire);
    }

    void FinishAttack(bool blocked)
    {
        transform.localScale = BaseLocalScale;
        if (swingTrail != null) swingTrail.emitting = false;
        isAttacking = false;
        if (blocked) extraChargingTime = -chargingDuration * 0.6f;
        ChangeState(WeaponState.PostFire);
    }

    float countBoost;   // ★ 2026-11-08 王国騎士の大剣：次の一振りに乗せる倍率

    // ★ 2026-11-09 闘気の手甲：敵の攻撃力（持っている武器の基礎攻撃力の一番大きい物）
    public static float EnemyAttackOf(EnemyController enemy)
    {
        float best = 0f;
        foreach (EnemyWeapon w in enemy.GetComponentsInChildren<EnemyWeapon>())
            if (w.weaponData != null && w.weaponData.levelData != null && w.weaponData.levelData.Length > 0) best = Mathf.Max(best, w.weaponData.levelData[0].attackPower);
        foreach (EnemyMeleeWeapon w in enemy.GetComponentsInChildren<EnemyMeleeWeapon>())
            if (w.weaponData != null && w.weaponData.levelData != null && w.weaponData.levelData.Length > 0) best = Mathf.Max(best, w.weaponData.levelData[0].attackPower);
        return best;
    }

    // ★ 2026-11-08 魔法剣：当てた敵の次の攻撃（弾の発射）を遅らせる
    public static void DelayEnemyAttack(EnemyController enemy, float seconds)
    {
        if (enemy == null) return;
        foreach (EnemyWeapon w in enemy.GetComponentsInChildren<EnemyWeapon>()) w.DelayAttack(seconds);
        foreach (EnemyMeleeWeapon w in enemy.GetComponentsInChildren<EnemyMeleeWeapon>()) w.DelayAttack(seconds);
        SkillParticles.Burst(enemy.transform.position + Vector3.up * 0.5f, new Color(0.6f, 0.7f, 1f, 1f), 4, 1.5f, 0.3f, 0.07f);
    }

    // ━━━ 2026-10-30 3章の仕組み ━━━
    int blockStacks;            // 鉄の大盾：防いだ弾の数（次の体当たりが強くなる）
    bool spinGuardPending;      // 不壊の盾：弾の所へ着いたので、そこで回る

    // 回転斬り：狙った所に柄を置き、そこを軸にコンパスのように刃を rounds 周回す。1周ごとに1回当たり、回っている間は近くの敵の弾を弾く
    IEnumerator SpinAttack(int rounds)
    {
        Vector3 center = TargetPos();
        // 武器の中心は、柄（軸）から武器の長さの半分だけ外側
        float r = 0.5f;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            Vector2 size = sr.sprite.bounds.size;
            r = Mathf.Clamp(Mathf.Max(size.x * Mathf.Abs(transform.lossyScale.x), size.y * Mathf.Abs(transform.lossyScale.y)) * 0.45f, 0.3f, 1.2f);
        }
        if (weaponData.spinPull > 0f)
        {
            // 王の両刃：回る前に、周りの敵を中心へ引き寄せる
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
                Vector2 to = center - e.transform.position;
                if (to.magnitude > weaponData.spinPull || to.magnitude < 0.3f) continue;
                e.OnMeleeHit(to, false, 3f);
                SkillFx.Beam(e.transform.position, center, new Color(1f, 0.85f, 0.5f, 0.6f), 0.2f, 0.12f);
            }
            SkillFx.Burst(center, weaponData.spinPull * 2f, 0.4f, new Color(1f, 0.85f, 0.5f, 0.5f), 0.25f);
        }
        Vector2 d0 = transform.position - center;
        if (d0.sqrMagnitude < 0.01f) d0 = Vector2.right;
        float a0 = Mathf.Atan2(d0.y, d0.x) * Mathf.Rad2Deg;
        const float per = 0.3f;
        float total = per * rounds, t = 0f;
        int struck = 0;
        if (swingTrail != null) { swingTrail.Clear(); swingTrail.emitting = true; }
        while (t < total)
        {
            t += Time.deltaTime;
            float ang = (a0 + 360f * Mathf.Min(t, total) / per) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            transform.position = center + (Vector3)(dir * r);
            SetMotionRotation(MotionAngle(dir));   // 刃先は外向き、柄は軸の方
            DeflectNear(center, r * 2f + 0.4f);
            int should = Mathf.Min(rounds, Mathf.FloorToInt(t / per + 0.5f));
            while (struck < should)
            {
                if (Strike(struck, rounds, center)) CameraShake.Shake(0.03f, 0.06f);
                struck++;
            }
            yield return null;
        }
        while (struck < rounds) { Strike(struck, rounds, center); struck++; }
        if (swingTrail != null) swingTrail.emitting = false;
    }

    // 回っている武器の近くの敵の弾を、はじいて落とす
    void DeflectNear(Vector3 center, float radius)
    {
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || !p.isEnemyProjectile) continue;
            if (Vector2.Distance(p.transform.position, center) > radius) continue;
            MeleeImpactEffect.PlayParry(p.transform.position, p.transform.position - center);
            BattleEvents.RaisePlayerBlocked(p.transform.position);
            ProjectileFall.Drop(p, center);
        }
    }

    // 不壊の盾：弾の所へ飛んで着いた場所で止まり、3回転。回っている間ずっと弾を消し、1回転ごとに周りの敵に当たる
    IEnumerator SpinGuard(float duration)
    {
        float start = facingAngle, t = 0f;
        int hits = 0;
        Vector3 s = BaseLocalScale;
        Sound.Play(Sound.MeleeSwing, 0.8f);
        // ★ 2026-11-09 鉄輪刃：環は全体で防ぐ力（一撃×倍率）を持ち、触れた弾のHP分だけ減る。尽きるか時間切れで叩きつけ
        bool pooled = weaponData != null && weaponData.spinGuardPooled;
        float pool = strikeDamage * BlockMultiplier;
        float reach = pooled ? Mathf.Max(slashRadius, attackRange * 0.8f) : slashRadius;
        bool forge = weaponData != null && weaponData.motionStyle == WeaponMotionStyle.RingSpin;   // ★ 2026-12-23 鉄輪刃：赤熱の光の輪で回し始め、回るほど火花
        if (forge) SkillFx.Burst(transform.position, 0.5f, 1.4f, SkillFx.A(MeleeMotionRunner.Heat, 0.7f), 0.3f, SkillFx.Glow, "Effect", 9);
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            SetMotionRotation(start + 1080f * k);
            transform.localScale = s * (pooled ? 1f : (1f + 0.18f * Mathf.Sin(k * Mathf.PI)));
            bool exhausted = false;
            for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
            {
                WeaponProjectile p = WeaponProjectile.Active[i];
                if (p == null || !p.isEnemyProjectile) continue;
                if (Vector2.Distance(p.transform.position, transform.position) > reach) continue;
                if (!pooled) { HandleBulletIntercept(p, strikeDamage); continue; }
                if (WeaponAttributeSystem.GetResult(p.element, element, WeaponType.Defense) != CollisionResult.Cancel) continue;
                HitEffectManager.PlayClashEffect(p.transform.position);
                BattleEvents.RaisePlayerBlocked(p.transform.position);
                if (pool < p.projectileHP) { p.projectileHP -= pool; pool = 0f; exhausted = true; break; }
                pool -= p.projectileHP;
                ProjectileFall.Drop(p, transform.position);
                if (pool <= 0f) { exhausted = true; break; }
            }
            if (exhausted) { while (hits < 3) { Strike(hits, 3); hits++; } break; }
            int should = Mathf.Min(3, Mathf.FloorToInt(k * 3f + 0.34f));
            while (hits < should) { Strike(hits, 3); hits++; }
            if (forge) { if (Random.value < 0.25f + 0.65f * k) SkillParticles.Burst(transform.position + (Vector3)Random.insideUnitCircle * reach * 0.6f, MeleeMotionRunner.Spark, 1, 2.6f, 0.25f, 0.05f, 2f); }
            else if (Random.value < 0.4f)
                SkillParticles.Burst(transform.position, new Color(0.9f, 0.9f, 1f, 0.6f), 1, 1.5f, 0.2f, 0.07f);
            yield return null;
        }
        if (forge)   // 叩きつけ：火花が大きく散る
        {
            SkillParticles.Burst(transform.position, MeleeMotionRunner.Spark, 16, 4f, 0.3f, 0.05f, 3f);
            SkillFx.Burst(transform.position, 0.2f, 1.3f, SkillFx.A(MeleeMotionRunner.Spark, 0.75f), 0.18f, SkillFx.Glow, "Effect", 9);
            CameraShake.Shake(0.04f, 0.1f);
        }
        transform.localScale = s;
    }

    // 敵に当たった時の3章の仕組み（つるはしの砕き・戦鎚の気絶）
    void ApplyChapter3Hit(EnemyController enemy)
    {
        if (weaponData == null || enemy == null || holdSource != null) return;
        if (weaponData.armorShred > 0f)
            enemy.ShredArmor(weaponData.armorShred * (1f + 0.1f * (currentLevel - 1)), weaponData.shatterBonus);
        if (weaponData.stunOnHit > 0f && !enemy.isObjective)
            SkillEffects.Stun(enemy, weaponData.stunOnHit);
    }

    // 戦鎚：満タンで離した一撃が最初の敵に当たった時、地面を叩いて周りに衝撃波
    protected override void OnReleaseHit(EnemyController enemy, float damage, bool first, bool full)
    {
        if (weaponData == null || holdSource != null || enemy == null) return;
        ApplyChapter3Hit(enemy);
        if (!first || !full || weaponData.releaseShockwave <= 0f) return;
        Vector3 p = enemy.transform.position;
        float r = weaponData.releaseShockwave;
        CameraShake.Shake(0.16f, 0.25f);
        SkillFx.Burst(p, 0.4f, r * 2f, new Color(1f, 0.85f, 0.6f, 0.75f), 0.35f);
        SkillFx.Burst(p, 0.3f, r * 2.3f, new Color(0.8f, 0.65f, 0.5f, 0.5f), 0.45f);
        SkillParticles.Burst(p, new Color(0.7f, 0.58f, 0.45f, 0.9f), 24, 4f, 0.55f, 0.14f, 5f);
        foreach (EnemyController e in new System.Collections.Generic.List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e == enemy || e.IsDeadNow || e.IsCharmed) continue;
            Vector2 away = e.transform.position - p;
            if (away.magnitude > r) continue;
            e.TakeDamage(damage * 0.6f, defenseBreakRate, false, element);
            e.OnMeleeHit(away, false, 2f);
            ApplyChapter3Hit(e);
        }
    }

    // 斬撃1回分の当たり判定・ダメージ・当たりの演出。敵に当たったら true
    bool Strike(int index, int total) => Strike(index, total, transform.position);

    bool Strike(int index, int total, Vector3 center)
    {
        // ★ 近接攻撃音を再生する
        if (holdSource == null)
            Sound.Play(Sound.MeleeSwing, 0.8f, AudioManager.Instance != null ? AudioManager.Instance.meleeAttackSE : null);

        // ★ 2026-11-08 千年樹の大剣：自分の周り全方位（半径＝射程）に当たる。若葉の環を広げる
        float strikeRadius = slashRadius;
        if (weaponData != null && weaponData.allAroundStrike && player != null)
        {
            center = player.position;
            strikeRadius = attackRange + 0.3f;   // ★ 2026-12-17 振りかぶる間に少し動いた敵も入るように
            // ★ 2026-12-18 草の輪（若葉の環の絵）→ 風の衝撃波の輪（開発者「草が生えるエフェクトは何？」。範囲の印に見えなかった）。
            //   やわらかい波が内から外へ広がり、当たりの端に細い輪が一瞬残る
            if (holdSource == null)
            {
                float d = strikeRadius * 2f;
                SkillFx.Burst(center, d * 0.45f, d * 1.02f, new Color(0.92f, 1f, 0.88f, 0.5f), 0.26f, SkillFx.SoftRing);
                SkillFx.Burst(center, d * 0.94f, d * 1.06f, new Color(0.85f, 1f, 0.75f, 0.55f), 0.22f, SkillFx.Ring);
            }
        }
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            center, strikeRadius);

        // ★ 敵キャラと敵弾を別々にリストアップ
        System.Collections.Generic.List<EnemyController>
            enemyTargets =
            new System.Collections.Generic.List
                <EnemyController>();

        System.Collections.Generic.List<WeaponProjectile>
            bulletTargets =
            new System.Collections.Generic.List
                <WeaponProjectile>();

        bool hitPet = false;
        foreach (Collider2D hit in hits)
        {
            // ★ 敵が呼んだペット（狼など）も斬る
            if (hit.CompareTag(EnemyPetTag) && !(blockOnly && weaponType == WeaponType.Defense))
            {
                PetBase pet = hit.GetComponent<PetBase>();
                if (pet != null && pet.isEnemyPet)
                {
                    pet.TakeDamage(strikeDamage);
                    hitPet = true;
                    if (useImpactEffects)
                        MeleeImpactEffect.PlaySlash(pet.transform.position, pet.transform.position - transform.position,
                            element, strikeCritical);
                }
                continue;
            }

            if (hit.CompareTag(enemyTag))
            {
                EnemyController enemy =
                    hit.GetComponent<EnemyController>();
                if (enemy != null)
                    enemyTargets.Add(enemy);
                // ★ 2026-11-14 狐の写し（化かし）：近接でも 1 撃で消える
                SkillDecoy decoy = hit.GetComponent<SkillDecoy>();
                if (decoy != null && decoy.EnemySide && !(blockOnly && weaponType == WeaponType.Defense)) decoy.Hit();
            }

            if (weaponType != WeaponType.Defense) continue;

            WeaponProjectile proj =
                hit.GetComponent<WeaponProjectile>();

            if (proj != null && proj.isEnemyProjectile)
                bulletTargets.Add(proj);
        }

        // ★ 2026-10-26：防ぐだけの武器は、弾を消すだけで敵には当てない
        if (blockOnly && weaponType == WeaponType.Defense) enemyTargets.Clear();

        // ★ 敵キャラへの攻撃数を制限
        enemyTargets = DamageDistributionHelper
            .LimitTargets(enemyTargets, strikeMaxTargets);

        // ★ ダメージを分配して攻撃
        float perEnemyDamage =
            DamageDistributionHelper.CalculatePerTargetDamage(
                strikeDamage, enemyTargets.Count, strikeMaxDamagePercent);

        // ★ 2026-10-30 鉄の大盾：防いだ弾の数だけ、この一撃が強い
        bool stacked = weaponData != null && weaponData.blockStackBonus > 0f && blockStacks > 0 && enemyTargets.Count > 0;
        if (stacked)
        {
            perEnemyDamage *= 1f + weaponData.blockStackBonus * blockStacks;
            SkillFx.Burst(center, 0.3f, 1.6f + 0.2f * blockStacks, new Color(1f, 0.9f, 0.6f, 0.8f), 0.3f);
            SkillParticles.Burst(center, new Color(1f, 0.85f, 0.5f, 0.9f), 6 + 3 * blockStacks, 3f, 0.4f, 0.1f);
            blockStacks = 0;
        }

        perEnemyDamage *= RampDamage;   // ★ 2026-11-02 鎖鋸の重ね
        // ★ 2026-11-12 斬撃+1／二枚払い：刻印で増えた一振り（元の回数より後の振り）は 7割
        bool extraSwing = holdSource == null && index >= slashCount && EngraveOn(UniqueEffectType.ExtraSlash);
        if (extraSwing) perEnemyDamage *= 0.7f;
        // ★ 2026-11-09 聖樹の木剣：払った弾のHPの分だけ、この一振りが重い
        if (weaponData != null && weaponData.blockToPower && holyCharge > 0f && enemyTargets.Count > 0 && holdSource == null)
        {
            perEnemyDamage += holyCharge;
            SkillFx.Burst(center, 0.3f, 1.4f, new Color(1f, 0.85f, 0.5f, 0.8f), 0.3f, SkillFx.Glow);
            holyCharge = 0f;
        }
        // ★ 2026-11-08 王国騎士の大剣：前の一振りで当てた数だけ、この一振りが強い
        if (weaponData != null && weaponData.countPowerPerHit > 0f && holdSource == null)
        {
            perEnemyDamage *= 1f + countBoost;
            countBoost = Mathf.Min(weaponData.countPowerMax, weaponData.countPowerPerHit * enemyTargets.Count);
        }
        foreach (EnemyController enemy in enemyTargets)
        {
            Vector3 enemyPos = enemy.transform.position;
            Vector2 dir = enemyPos - center;
            if (dir.sqrMagnitude < 0.01f && player != null) dir = enemyPos - player.position;

            // ★ 2026-11-08 草刈り鎌：小さい敵（最大HPが低い）には威力が上がる
            float strikeToThis = perEnemyDamage;
            if (weaponData != null && weaponData.smallTargetBonus > 1f && holdSource == null && enemy.maxHP <= weaponData.smallTargetHpMax)
                strikeToThis *= weaponData.smallTargetBonus;
            // ★ 2026-11-09 8章：拳闘帯（最後の1発が重い）・闘気の手甲（敵の攻撃力が高いほど痛い）
            if (weaponData != null && holdSource == null)
            {
                if (weaponData.finisherPower > 1f && index == total - 1 && total > 1) strikeToThis *= weaponData.finisherPower;
                if (weaponData.enemyAttackPowerRate > 0f) strikeToThis *= 1f + weaponData.enemyAttackPowerRate * EnemyAttackOf(enemy);
            }
            // ★ 2026-11-09 傭兵刀：周りに他の敵がいない1体に強い（一騎打ち）
            if (weaponData != null && weaponData.loneTargetBonus > 1f && holdSource == null)
            {
                bool alone = true;
                foreach (EnemyController o in EnemyController.Active)
                    if (o != null && o != enemy && !o.IsDeadNow && Vector2.Distance(o.transform.position, enemyPos) <= weaponData.loneRadius) { alone = false; break; }
                if (alone) strikeToThis *= weaponData.loneTargetBonus;
            }
            // ★ 2026-11-08 5章：止まった敵に特効（冒険者の長剣）・連携（騎士の長剣）
            if (weaponData != null && holdSource == null)
            {
                if (weaponData.stoppedTargetBonus > 1f && SkillStatus.Of(enemy).Stunned) strikeToThis *= weaponData.stoppedTargetBonus;
                if (weaponData.comboBonus > 0f && MeleeCombo.WasHitByOther(enemy, this, 1f))
                {
                    strikeToThis *= 1f + weaponData.comboBonus;
                    SkillParticles.Burst(enemyPos, new Color(0.8f, 0.9f, 1f, 1f), 4, 2f, 0.2f, 0.06f);
                }
            }
            // ★ 2026-11-08 木葉の短剣：敵の背後側（画面の上側）から当てると威力が上がる
            if (weaponData != null && weaponData.backstabBonus > 1f && holdSource == null && transform.position.y > enemyPos.y + 0.15f)
            {
                strikeToThis *= weaponData.backstabBonus;
                SkillParticles.Burst(enemyPos, new Color(0.7f, 1f, 0.6f, 1f), 4, 2f, 0.2f, 0.06f);
            }
            // ★ 2026-11-12 刻印：初撃・止め・対弾はこの敵にだけ。盾割り：相手の盾に対して2倍で削り、抜けた分は半分
            if (holdSource == null) strikeToThis *= EngraveRuntime.HitMul(Engravings, enemy);
            float shieldBreak = holdSource == null ? EngraveValue(UniqueEffectType.ShieldBreak, 1f) : 1f;
            float hpBefore = enemy.GetCurrentHP();
            // ★ 相手の盾が受け止める（2026-10-23。MeleeParry）。全部消されたら当たらない
            float dealt = weaponType == WeaponType.Attack
                ? (shieldBreak > 1f ? MeleeParry.DefendEnemy(enemy, center, strikeToThis * shieldBreak) / shieldBreak : MeleeParry.DefendEnemy(enemy, center, strikeToThis))
                : strikeToThis;
            if (dealt <= 0f) continue;
            HitContext.Saved hc = HitContext.Push(HitContext.Kind.Melee, OwnerPlayer, holdSource == null ? this : null);   // ★ 2026-11-16 3章 §0
            enemy.TakeDamage(
                dealt, strikeBreakRate, strikeCritical, element);
            HitContext.Pop(hc);
            anyHitThisAttack = true;
            if (holdSource == null)
            {
                EngraveRuntime.OnHit(Engravings, weaponData, this, enemy, dealt, enemyPos);   // ★ 魔力の吸収・金運・血の昂り・血の回収
                if (enemy.IsDeadNow && EngraveOn(UniqueEffectType.Overkill)) overkillPool += Mathf.Max(0f, dealt - hpBefore);   // ★ 余力斬り
            }
            // ★ 2026-11-09 魂縛の鎖：斬った2体を繋ぐ。救世の血剣：残りHPが自分より少なければ倒す
            if (weaponData != null && holdSource == null && !enemy.isObjective)
            {
                if (weaponData.soulLinkSeconds > 0f) SoulLink.OnHit(enemy, weaponData, element);
                if (weaponData.executeByOwnHp && !enemy.IsDeadNow) Chapter11Hits.Execute(enemy, player != null ? player.GetComponent<PlayerController>() : null, element);
            }
            // ★ 2026-11-09 月蝕の短剣：当てた敵の最大HPの割合も削る（大きい敵は1/3）
            if (weaponData != null && weaponData.percentMaxHpDamage > 0f && holdSource == null && !enemy.isObjective && !enemy.IsDeadNow)
            {
                float rate = Chapter9Hits.IsBig(enemy) ? weaponData.percentMaxHpDamage / 3f : weaponData.percentMaxHpDamage;
                enemy.TakeDamage(enemy.maxHP * rate, 1f, false, element);
                SkillParticles.Burst(enemyPos, new Color(0.5f, 0.1f, 0.4f, 0.9f), 4, 2f, 0.25f, 0.06f);
            }
            ApplyMeleeEngravings(enemy, dealt);   // ★ 2026-10-26 刻印（鈍足・防御ダウン・吸血）
            if (holdSource == null) { MeleeCombo.Record(enemy, this); BattleEvents.RaiseEnemyHitByPlayer(weaponData, enemy); HitEffectManager.PlayLevelHit(enemyPos, GetElementBaseColor(), currentLevel); }   // ★ 2026-11-08 連携・結晶の杖
            if (weaponData != null && weaponData.attackDelaySeconds > 0f && holdSource == null) DelayEnemyAttack(enemy, weaponData.attackDelaySeconds);   // ★ 魔法剣
            if (weaponData != null && weaponData.orbitBoostPerHit > 0f && holdSource == null) WeaponBase.AddOrbitBoost(weaponData.orbitBoostPerHit, weaponData.orbitBoostMax);   // ★ 魔導手甲
            if (weaponData != null && holdSource == null && !enemy.isObjective)
            {
                if (weaponData.bleedPerHit > 0f) Chapter7Hits.AddPoison(enemy, Mathf.Max(1f, dealt * weaponData.bleedPerHit), 3, 4f);   // ★ 黒曜の山刀：出血
                if (weaponData.curseMoveRate > 0f) CurseThorns.Apply(enemy, weaponData, dealt, element);                          // ★ 呪棘の腕輪
            }
            ApplyChapter3Hit(enemy);              // ★ 2026-10-30 つるはしの砕き・戦鎚の気絶
            ApplyChapter4Hit(enemy, dealt, center, index);   // ★ 2026-11-02 杭打ち機の後ろ抜き・鎖鋸・双剣の薬
            if (holdSource == null) Chapter5Hits.OnHitEnemy(weaponData, enemy, dealt, player != null ? player.GetComponent<PlayerController>() : null, center, element);   // ★ 5章
            if (holdSource == null) Chapter6Hits.OnHitEnemy(weaponData, enemy);   // ★ 6章
            if (holdSource == null) Chapter7Hits.OnHitEnemy(weaponData, enemy, dealt, player != null ? player.GetComponent<PlayerController>() : null);   // ★ 7章
            if (holdSource == null) Chapter8Field.OnHitEnemy(enemy, dealt, player != null ? player.GetComponent<PlayerController>() : null, element);   // ★ 8章
            if (holdSource == null) Chapter9Hits.OnHitEnemy(weaponData, enemy, dealt, element);   // ★ 9章
            if (holdSource == null && weaponData != null && weaponData.soulDrain) Chapter11Field.SoulDrainHit(enemy, dealt, element);   // ★ 11章

            // ★ 手応え：敵が一瞬止まり、白く光って少し押される
            if (UsesMeleeMotion) enemy.OnMeleeHit(dir, strikeCritical, ChargeHit.Active && enemy.breaker != null ? 0f : weaponData != null ? weaponData.hitKnockback : 1f);   // ★ 2026-12-27 ふつうの攻撃は、ボスを押さない（1 章）

            if (useImpactEffects)
            {
                // ★ 斬った時：斬った向きへ散る、ドットのかけら
                MeleeImpactEffect.PlaySlash(enemyPos + new Vector3(0f, 0.15f, 0f), dir, element, strikeCritical);
                if (strikeCritical)
                {
                    HitEffectManager.PlayCriticalHit(enemyPos);
                    CameraShake.Shake(0.06f, 0.14f);   // 会心の時だけ、画面を少し揺らす
                }
                continue;
            }

            if (strikeCritical)
                HitEffectManager.PlayCriticalHit(
                    enemy.transform.position);
            else
                HitEffectManager.PlayNormalHit(
                    enemy.transform.position);

        }

        // ★ 2026-11-12 刻印：余力斬り（余った分を届く範囲の次の敵へ）・連鎖（近くの敵1体へ5割の斬撃）・斬撃波（前方へ3割）
        if (holdSource == null && weaponType == WeaponType.Attack && enemyTargets.Count > 0)
        {
            if (overkillPool > 1f)
            {
                EnemyController next = NearestEnemyExcept(center, strikeRadius * 1.6f, enemyTargets);
                if (next != null)
                {
                    next.TakeDamage(overkillPool, strikeBreakRate, false, element);
                    anyHitThisAttack = true;
                    MeleeImpactEffect.PlaySlash(next.transform.position + new Vector3(0f, 0.15f, 0f), next.transform.position - center, element, false);
                }
                overkillPool = 0f;
            }
            UniqueEffect ch = EngraveRuntime.Get(Engravings, UniqueEffectType.Chain);
            if (ch != null)
            {
                EnemyController next = NearestEnemyExcept(enemyTargets[0].transform.position, 3f, enemyTargets);
                if (next != null)
                {
                    next.TakeDamage(perEnemyDamage * Mathf.Clamp01(ch.duration), strikeBreakRate, false, element);
                    SkillFx.Burst(next.transform.position, 0.2f, 1f, new Color(0.9f, 1f, 0.8f, 0.7f), 0.2f, SkillFx.Glow);
                    MeleeImpactEffect.PlaySlash(next.transform.position + new Vector3(0f, 0.15f, 0f), next.transform.position - enemyTargets[0].transform.position, element, false);
                }
            }
        }
        if (holdSource == null && weaponType == WeaponType.Attack)
        {
            float wave = EngraveValue(UniqueEffectType.SlashWave, 0f);
            if (wave > 0f && player != null)
            {
                Vector2 fwd = ((Vector2)(center - player.position)).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector2.up;
                int n = 0;
                foreach (EnemyController e in new System.Collections.Generic.List<EnemyController>(EnemyController.Active))
                {
                    if (e == null || e.IsDeadNow || e.IsCharmed || enemyTargets.Contains(e)) continue;
                    Vector2 d = e.transform.position - center;
                    float along = Vector2.Dot(d, fwd), across = Mathf.Abs(Vector2.Dot(d, new Vector2(-fwd.y, fwd.x)));
                    if (along < 0f || along > 3.5f || across > 0.8f) continue;
                    e.TakeDamage(strikeDamage * wave, strikeBreakRate, false, element);
                    anyHitThisAttack = true;
                    n++;
                }
                SkillFx.Burst(center + (Vector3)(fwd * 1.5f), 0.25f, 1.6f, new Color(1f, 1f, 0.9f, 0.5f), 0.2f, SkillFx.Glow);
                if (n > 0) GameLog.Verbose($"斬撃波 {n}体");
            }
        }

        // ★ 2026-10-30 大地砕き：叩いた所に地割れ。王家の戦旗：1回目の突きで旗を立てる
        if (weaponData != null && holdSource == null && weaponType == WeaponType.Attack)
        {
            // ★ 2026-11-02 5章 疾風の剣：狙った敵の向こうまで直線上の敵をまとめて斬る
            if (weaponData.lineSweep > 0f && enemyTargets.Count > 0 && player != null)
                Chapter5Hits.LineSweep(player.position, enemyTargets[0].transform.position, weaponData.lineSweep, strikeDamage, strikeCritical, element, enemyTargets);
            // ★ 2026-11-02 大杭打ち機：打ち込んだ所から蒸気が噴き出し、周りを押し返す
            if (weaponData.steamBurstRadius > 0f && enemyTargets.Count > 0)
                Chapter4Hits.SteamBurst(enemyTargets[0].transform.position, weaponData.steamBurstRadius, strikeDamage * 0.3f, element);
            if (weaponData.fissureSeconds > 0f)
                Fissure.Spawn(center, weaponData.fissureRadius, weaponData.fissureSeconds,
                    strikeDamage * weaponData.fissureDamageRate, false, weaponData.fissureSprite);
            // ★ 2026-11-09 星剣：刃の残像がその場に残り、触れた敵にもう一度当たる
            if (weaponData.afterimageSeconds > 0f)
                StarAfterimage.Spawn(this, center, strikeRadius, strikeDamage, strikeBreakRate, element, enemyTargets, weaponData.afterimageSeconds);
            if (weaponData.bannerSeconds > 0f && index == 0)
                WarBanner.Plant(this, center, weaponData.bannerSeconds, weaponData.bannerRadius, weaponData.bannerPower,
                    weaponData.bannerSprite != null ? weaponData.bannerSprite : GetComponent<SpriteRenderer>()?.sprite,
                    transform.lossyScale * 1.3f, true);
        }

        // ★ 敵弾への迎撃数を制限（★ 2026-11-12 余力払い・続け払いのため、数の上限で外した弾を覚えておく）
        System.Collections.Generic.List<WeaponProjectile> allBullets = bulletTargets;
        bulletTargets = DamageDistributionHelper
            .LimitTargets(bulletTargets, strikeMaxBullets);
        System.Collections.Generic.List<WeaponProjectile> spareBullets = new System.Collections.Generic.List<WeaponProjectile>();
        foreach (WeaponProjectile b in allBullets) if (!bulletTargets.Contains(b)) spareBullets.Add(b);

        // ★ ダメージを分配して迎撃
        float perBulletDamage =
            DamageDistributionHelper.CalculatePerTargetDamage(
                strikeDamage, bulletTargets.Count, strikeMaxDamagePercent);
        if (extraSwing) perBulletDamage *= 0.7f;   // ★ 二枚払い

        float leftover = 0f;
        foreach (WeaponProjectile proj in bulletTargets)
        {
            leftover += HandleBulletIntercept(proj, perBulletDamage);
        }
        if (bulletTargets.Count > 0) anyHitThisAttack = true;
        // ★ 2026-11-12 余力払い：余った防ぐ力で、数の上限で外した弾も消す。続け払い：余った力で近くの別の弾へもう一振り（1つ）
        if (leftover > 0.5f && holdSource == null && weaponType == WeaponType.Defense && (EngraveOn(UniqueEffectType.Overkill) || EngraveOn(UniqueEffectType.ChainBlock)))
        {
            bool one = !EngraveOn(UniqueEffectType.Overkill);
            if (spareBullets.Count == 0 && one)
            {
                foreach (WeaponProjectile b in WeaponProjectile.Active)
                    if (b != null && b.isEnemyProjectile && !bulletTargets.Contains(b) && Vector2.Distance(b.transform.position, center) <= strikeRadius * 2.2f) { spareBullets.Add(b); break; }
            }
            foreach (WeaponProjectile b in spareBullets)
            {
                if (b == null || leftover <= 0.5f) break;
                float use = leftover;
                leftover = HandleBulletIntercept(b, use);
                SkillFx.Burst(b.transform.position, 0.2f, 0.9f, new Color(0.9f, 1f, 0.8f, 0.6f), 0.2f, SkillFx.Glow);
                if (one) break;
            }
        }

        GameLog.Verbose($"⚔️ 斬撃 {index + 1}/{total}！ " +
            $"敵{enemyTargets.Count}体・弾{bulletTargets.Count}個");
        return enemyTargets.Count > 0 || hitPet;
    }

    // ━━━ 型ごとの動き（MeleeMotionRunner。敵の近接武器と共通）━━━

    // ★ 2026-12-17 自分の周りに当たる武器は、自分から届く敵だけを狙う（前は武器から 2.6 で選び、自分から 3〜4 の敵を狙って半分が空振りしていた）
    protected override Vector3 TargetSearchOrigin =>
        weaponData != null && weaponData.allAroundStrike && player != null ? player.position : transform.position;

    // ★ 2026-12-17 連続で振る途中で狙った敵が倒れたら、近くの別の敵へ振り直す。いなければ残りは振らない
    //   （前は倒れた敵の所で残りを空振りしていた。近接の空振りの多くがこれだった）
    bool KeepTarget(int i)
    {
        if (holdSource != null || weaponType != WeaponType.Attack) return true;
        if (currentTarget != null && currentTarget.activeInHierarchy)
        {
            EnemyController ec = currentTarget.GetComponent<EnemyController>();
            if (ec == null || !ec.IsDeadNow) return true;
        }
        GameObject next = FindNearestEnemy();
        if (next == null) return false;
        currentTarget = next;
        lastTargetPosition = next.transform.position;
        return true;
    }

    // 目標の今の位置（倒れて消えたら最後の位置）
    Vector3 TargetPos()
    {
        DropReflectedTarget();
        if (currentTarget != null) lastTargetPosition = currentTarget.transform.position;
        return lastTargetPosition;
    }

    // ★ 2026-10-28：狙っていた敵の弾が反射されて（自分の弾になって）飛んでいったら、もう追わない。
    //   以前は、盾・村長の木剣が反射した弾を追いかけ、2回目以降の斬撃が弾の飛ぶ先（射程の外の敵）まで届いていた
    bool DropReflectedTarget()
    {
        if (currentTarget == null) return false;
        WeaponProjectile p = currentTarget.GetComponent<WeaponProjectile>();
        if (p == null || p.isEnemyProjectile) return false;
        currentTarget = null;   // 斬る位置は、反射した時の位置（lastTargetPosition）のまま
        return true;
    }

    IEnumerator PlayMotion(int index)
    {
        Vector3 target = TargetPos();
        // ★ 2026-11-13 振る向きは「自分（プレイヤー）→敵」。武器→敵にしていると、武器が軌道の向こう側にいる時に
        //   向きが自分の体を通り、弧が自分側へ回って「自分に向かって振る」ように見えていた
        Vector2 dir = player != null ? (Vector2)(target - player.position) : (Vector2)(target - transform.position);
        if (dir.sqrMagnitude < 0.01f) dir = target - transform.position;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;

        MeleeMotionContext c = new MeleeMotionContext
        {
            transform = transform,
            motion = weaponData.meleeMotion,
            targetPos = TargetPos,
            dir = dir.normalized,
            index = index,
            angleOf = MotionAngle,
            setRotation = SetMotionRotation,
            startAngle = facingAngle,
            baseScale = BaseLocalScale,
            strike = () => Strike(index, slashCount),
            trail = swingTrail,
            origin = player != null ? () => player.position : (System.Func<Vector3>)null,
            renderer = GetComponent<SpriteRenderer>(),
            bladeOnLeft = weaponData.bladeOnLeft,
            style = weaponData.motionStyle,   // ★ 2026-12-08 武器ごとの個性
        };
        yield return StartCoroutine(MeleeMotionRunner.Run(c));
    }

    // ━━━ ★ 2026-12-19 白枝の近衛剣（mirrorTwin・MirrorParry）：本体が振ると、反対側の分身の剣も鏡写しに同じ回数振る ━━━
    //   見た目だけ（分身の剣の写しを動かす。当たりは分身の剣が自分で出す）。動かす間、分身の剣そのものは隠す
    float mirrorHideUntil;
    void LateUpdate()
    {
        if (mirrorHideUntil <= 0f) return;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        bool hide = Time.time < mirrorHideUntil;
        if (sr != null && sr.enabled == hide) sr.enabled = !hide;
        if (!hide) mirrorHideUntil = 0f;
    }

    void EchoMirror(int count)
    {
        if (weaponData == null || weaponData.motionStyle != WeaponMotionStyle.MirrorParry || !weaponData.mirrorTwin || isPhantom || player == null || transform.parent == null) return;
        foreach (MeleeWeapon m in transform.parent.GetComponentsInChildren<MeleeWeapon>())
            if (m != this && m.isPhantom && m.weaponData == weaponData && !m.isAttacking && m.gameObject.activeInHierarchy)
                StartCoroutine(EchoMotion(m, count));
    }

    IEnumerator EchoMotion(MeleeWeapon m, int count)
    {
        SpriteRenderer msr = m.GetComponent<SpriteRenderer>();
        if (msr == null || msr.sprite == null) yield break;
        GameObject g = new GameObject("MirrorEcho");
        SpriteRenderer t = g.AddComponent<SpriteRenderer>();
        t.sprite = msr.sprite; t.color = msr.color; t.sharedMaterial = msr.sharedMaterial;
        RenderLayers.Set(t, RenderLayers.GetName(msr)); t.sortingOrder = msr.sortingOrder;
        g.transform.position = m.transform.position; g.transform.rotation = m.transform.rotation;
        g.transform.localScale = m.transform.lossyScale;
        Destroy(g, 4f);   // 念のため
        StartCoroutine(HideWhile(m, g));
        Vector3 Mirror() { Vector3 c0 = player != null ? player.position : g.transform.position; return c0 - (TargetPos() - c0); }
        Vector3 baseScale = g.transform.localScale;
        for (int i = 0; i < count && g != null; i++)
        {
            Vector2 dir = Mirror() - (player != null ? player.position : g.transform.position);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            MeleeMotionContext c = new MeleeMotionContext
            {
                transform = g.transform, motion = weaponData.meleeMotion, targetPos = Mirror, dir = dir.normalized,
                index = i + 1,   // 鏡写し＝振る向きが逆
                angleOf = MotionAngle, setRotation = a => { if (g != null) g.transform.rotation = Quaternion.Euler(0f, 0f, a); },
                startAngle = g.transform.eulerAngles.z, baseScale = baseScale, strike = () => false, trail = null, shake = false,
                origin = player != null ? () => player.position : (System.Func<Vector3>)null, renderer = t, style = weaponData.motionStyle,
            };
            yield return StartCoroutine(MeleeMotionRunner.Run(c));
        }
        // 分身の剣の今の位置へすっと戻ってから消える
        for (float k = 0f; k < 1f && g != null && m != null; k += Time.deltaTime / 0.1f)
        {
            g.transform.position = Vector3.Lerp(g.transform.position, m.transform.position, k);
            g.transform.rotation = Quaternion.Slerp(g.transform.rotation, m.transform.rotation, k);
            yield return null;
        }
        if (g != null) Destroy(g);
    }

    IEnumerator HideWhile(MeleeWeapon m, GameObject g)
    {
        while (g != null && m != null) { m.mirrorHideUntil = Time.time + 0.1f; yield return null; }
    }

    // ━━━ 2026-10-29 対の剣（twinStrike）━━━
    //   もう1本の刃（光る写し）が、射程の中の別の敵を同時に斬る。1体しかいなければ、同じ敵を反対側から斬る
    Transform twinBlade;
    GameObject twinTarget;
    Vector3 twinLastPos;

    void CreateTwin()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        GameObject g = new GameObject("TwinBlade");
        SpriteRenderer t = g.AddComponent<SpriteRenderer>();
        t.sprite = sr.sprite;
        t.color = new Color(1f, 0.97f, 0.85f, 0.85f);
        t.sharedMaterial = sr.sharedMaterial;
        RenderLayers.Set(t, RenderLayers.GetName(sr));
        t.sortingOrder = sr.sortingOrder - 1;
        g.transform.localScale = transform.lossyScale;
        Vector2 side = player != null ? (Vector2)(transform.position - player.position) : Vector2.right;
        side = side.sqrMagnitude > 0.0001f ? new Vector2(-side.y, side.x).normalized : Vector2.right;
        g.transform.position = transform.position + (Vector3)(side * 0.45f);
        g.transform.rotation = transform.rotation;
        twinBlade = g.transform;
        twinTarget = null;   // 攻撃ごとに選び直す
        MeleeImpactEffect.PlayParry(g.transform.position, side);   // 現れる時に小さく光る
    }

    // もう1本が狙う相手：射程の中で、今の目標とは別の、目標にいちばん近い敵。いなければ同じ目標
    GameObject PickTwinTarget()
    {
        Vector3 from = player != null ? player.position : transform.position;
        Vector3 near = TargetPos();
        EnemyController best = null;
        float bestD = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.gameObject == currentTarget) continue;
            if (Vector2.Distance(e.transform.position, from) > attackRange) continue;
            float d = Vector2.Distance(e.transform.position, near);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best != null ? best.gameObject : currentTarget;
    }

    Vector3 TwinTargetPos()
    {
        if (twinTarget != null) twinLastPos = twinTarget.transform.position;
        return twinLastPos;
    }

    IEnumerator PlayTwinMotion(int index, int total, System.Action done)
    {
        Transform t = twinBlade;
        if (t == null) { done(); yield break; }
        if (twinTarget == null || twinTarget == currentTarget || !twinTarget.activeInHierarchy) twinTarget = PickTwinTarget();
        twinLastPos = twinTarget != null ? twinTarget.transform.position : TargetPos();
        Vector2 dir = TwinTargetPos() - t.position;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        Vector3 baseScale = t.localScale;
        MeleeMotionContext c = new MeleeMotionContext
        {
            transform = t,
            motion = weaponData.meleeMotion,
            targetPos = TwinTargetPos,
            dir = dir.normalized,
            index = index + 1,   // 反対側から
            angleOf = MotionAngle,
            setRotation = a => { if (t != null) t.rotation = Quaternion.Euler(0f, 0f, a); },
            startAngle = t.eulerAngles.z,
            baseScale = baseScale,
            strike = () => t != null && Strike(index, total, t.position),
            trail = null,
            shake = false,
            origin = player != null ? () => player.position : (System.Func<Vector3>)null,
            renderer = t.GetComponent<SpriteRenderer>(),
            bladeOnLeft = weaponData.bladeOnLeft,
            style = weaponData.motionStyle,   // ★ 2026-12-08 武器ごとの個性
        };
        yield return StartCoroutine(MeleeMotionRunner.Run(c));
        done();
    }

    IEnumerator FadeTwin(Transform t)
    {
        SpriteRenderer sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
        Color c0 = sr != null ? sr.color : Color.white;
        for (float k = 0f; k < 1f && t != null; k += Time.deltaTime / 0.2f)
        {
            if (sr != null) sr.color = new Color(c0.r, c0.g, c0.b, c0.a * (1f - k));
            t.position = Vector3.Lerp(t.position, transform.position, 0.2f);
            yield return null;
        }
        if (t != null) Destroy(t.gameObject);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (twinBlade != null) Destroy(twinBlade.gameObject);
        twinBlade = null;
    }

    // ━━━ 振った軌跡（一撃の間だけ出す細い残像の弧）━━━
    TrailRenderer swingTrail;
    public bool Striking => swingTrail != null && swingTrail.emitting;   // ★ 2026-12-27 一撃の間（SwingSlashFx が、斬撃の光を出す）

    protected override void Start()
    {
        base.Start();
        GetBelowWeaponSorting(1, out string layer, out int order);
        swingTrail = MeleeMotionRunner.CreateTrail(transform, GetComponent<SpriteRenderer>(),
            Color.Lerp(Color.white, GetElementBaseColor(), 0.3f), 0.12f, layer, order);
        if (SwingSlashFx.Attach(this, Color.Lerp(SwingSlashFx.Light, GetElementBaseColor(), weaponData != null && weaponData.element != WeaponElement.Physical ? 0.45f : 0f), order)) swingTrail.forceRenderingOff = true;   // 細い線の代わりに、斬撃の光
        ApplySwingTrailLevel();
    }

    // ★ 2026-11-22 強化した武器は、振った軌跡が太く・長く・濃く・属性の色に寄る（Lv1 は今まで通り。見た目だけ）
    void ApplySwingTrailLevel()
    {
        if (swingTrail == null) return;
        float k = HitEffectManager.LevelGlow(currentLevel);
        float width = 0.12f * (1f + 0.9f * k);
        swingTrail.time = 0.09f * (1f + 0.8f * k);
        swingTrail.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f));
        Color tint = Color.Lerp(Color.white, GetElementBaseColor(), 0.3f + 0.45f * k);
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.Lerp(Color.white, tint, 0.5f * k), 0f), new GradientColorKey(tint, 1f) },
            new[] { new GradientAlphaKey(0.65f + 0.3f * k, 0f), new GradientAlphaKey(0f, 1f) });
        swingTrail.colorGradient = g;
    }

    // 1個の弾を迎撃する処理（分配後のダメージを使う）。★ 2026-11-12 消して余った防ぐ力（一撃の単位）を返す
    float HandleBulletIntercept(
        WeaponProjectile proj, float myDamage)
    {
        if (proj == null) return 0f;
        CollisionResult result =
            WeaponAttributeSystem.GetResult(
                proj.element, element, weaponType);

        if (result != CollisionResult.Cancel) return 0f;

        float myEffectiveHP = myDamage * BlockMultiplier;   // 2026-10-26 武器ごとの倍率
        float projHP = proj.projectileHP;

        GameLog.Verbose($"⚔️ 斬撃相殺！ " +
             $"斬撃HP:{myEffectiveHP} vs 弾HP:{projHP}");

        bool hasReflect = CheckHasReflect();

        BattleEvents.RaisePlayerBlocked(proj.transform.position);

        // ★ 防いだ時：弾を弾くような光と火花
        if (useImpactEffects)
            MeleeImpactEffect.PlayParry(proj.transform.position, proj.transform.position - transform.position);

        // ★ 2026-11-09 月影の魔盾：弾を影に沈めて削る（ここで預かる）
        if (weaponData != null && weaponData.shadowSinkSeconds > 0f && holdSource == null)
        {
            if (ShadowPool.Sink(this, weaponData, proj, myEffectiveHP, element)) return 0f;
        }
        // ★ 2026-11-09 不滅の血盾：足りない分をHPで払って必ず消す（弾HP100につき最大HPの1%）
        if (weaponData != null && weaponData.payShortfall && holdSource == null && myEffectiveHP < projHP && player != null)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc != null)
            {
                float shortfall = projHP - myEffectiveHP;
                pc.PayHP(pc.MaxHP * 0.01f * shortfall / 100f);
                SkillFx.Burst(transform.position, 0.3f, 1.6f + Mathf.Min(1.5f, shortfall / 200f), new Color(0.8f, 0.1f, 0.2f, 0.8f), 0.3f, SkillFx.Glow);
                myEffectiveHP = projHP;
            }
        }
        float leftover = 0f;
        if (myEffectiveHP >= projHP)
        {
            leftover = (myEffectiveHP - projHP) / BlockMultiplier;
            if (holdSource == null) EngraveRuntime.OnBlockWin(Engravings, weaponData, proj, projHP, proj.transform.position);   // ★ 2026-11-12 守りの刻印
            // ★ 2026-11-09 聖樹の木剣：払った弾のHPを次の一振りに乗せる。消すたび bloodCost
            if (weaponData != null && weaponData.blockToPower && holdSource == null)
            {
                holyCharge = Mathf.Min(holyCharge + projHP, myDamage * 4f);
                if (weaponData.bloodCost > 0f && player != null) { PlayerController pc = player.GetComponent<PlayerController>(); if (pc != null) pc.PayHP(pc.MaxHP * weaponData.bloodCost); }
            }
            // ★ 2026-11-09 血誓の腕輪：消した弾のHP分のシールドがたまる（上限＝一撃×倍率）
            if (weaponData != null && weaponData.oathShieldMax > 0f && holdSource == null && player != null)
            {
                PlayerController pc = player.GetComponent<PlayerController>();
                if (pc != null)
                {
                    SkillStatus st = SkillStatus.Of(pc);
                    float cap = myDamage * weaponData.oathShieldMax;
                    float add = Mathf.Max(0f, Mathf.Min(projHP, cap - st.Shield));
                    if (add > 0f) { st.AddShield(add, 10f); SkillFx.Burst(player.position, 0.25f, 1.2f, new Color(0.9f, 0.2f, 0.3f, 0.6f), 0.25f, SkillFx.Glow); }
                }
            }
            // ★ 2026-10-30 鉄の大盾：防いだ数を数える（最大5）。数だけ武器が光る
            if (weaponData != null && weaponData.blockStackBonus > 0f && blockStacks < 5)
            {
                blockStacks++;
                SkillParticles.Burst(transform.position, new Color(1f, 0.85f, 0.5f, 0.9f), 2 + blockStacks, 1.5f, 0.3f, 0.08f);
            }
            if (hasReflect)
            {
                proj.isEnemyProjectile = false;
                proj.ReflectDirection();
                GameLog.Verbose("🪞 反射！敵の弾を跳ね返した！");
            }
            else
            {
                if (!useImpactEffects)
                    HitEffectManager.PlayNormalHit(
                        proj.transform.position);
                ProjectileFall.Drop(proj, transform.position);   // ★ 2026-10-26 はじかれて回って落ちる
                GameLog.Verbose("⚔️ 敵の弾を斬撃で相殺！");
            }
        }
        else
        {
            proj.projectileHP -= myEffectiveHP / BlockMultiplier;
            GameLog.Verbose($"⚔️ 弾HP残り：{proj.projectileHP}");
        }
        return leftover;
    }

    // ★ 2026-11-12 近くの敵（除く物以外）
    static EnemyController NearestEnemyExcept(Vector3 from, float range, System.Collections.Generic.List<EnemyController> except)
    {
        EnemyController best = null; float bestD = range;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || (except != null && except.Contains(e))) continue;
            float d = Vector2.Distance(from, e.transform.position);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    // ★ 2026-10-26：近接の刻印を、当たった敵に（鈍足・防御ダウン）、自分に（吸血）
    void ApplyMeleeEngravings(EnemyController enemy, float dealt)
    {
        if (weaponData == null || enemy == null || holdSource != null) return;
        foreach (UniqueEffect e in Engravings)   // ★ 2026-11-01 この1本の刻印
        {
            if (e == null) continue;
            switch (e.effectType)
            {
                case UniqueEffectType.SlowEnemy: enemy.ApplySlow(e.effectValue, e.duration); break;
                case UniqueEffectType.DefenseDown: enemy.ApplyDefenseDown(e.effectValue, e.duration); break;
                case UniqueEffectType.Lifesteal:
                    PlayerController pc = player != null ? player.GetComponent<PlayerController>() : null;
                    if (pc != null) pc.Heal(dealt * e.effectValue);
                    break;
            }
        }
    }

    // 反射効果を持っているか確認する
    bool CheckHasReflect()
    {
        if (weaponData == null) return false;
        foreach (UniqueEffect e in Engravings)   // ★ 2026-11-01 この1本の刻印
            if (e != null && e.effectType == UniqueEffectType.Reflect) return true;
        return false;
    }

    // ── Preparing：目標に向かって飛ぶ ──
    public override void OnPreparingUpdate()
    {
        DropReflectedTarget();   // ★ ほかの武器が反射した弾は追わない
        if (currentTarget == null)
        {
            // ★ 2026-11-12 払い直し：取り逃がしたら、1回だけ次の弾へ向き直る
            if (weaponType == WeaponType.Defense && missRecoverLeft > 0 && holdSource == null)
            {
                missRecoverLeft--;
                currentTarget = FindIncomingBullet();
                if (currentTarget != null) { SkillFx.Burst(transform.position, 0.2f, 0.8f, new Color(1f, 0.95f, 0.7f, 0.6f), 0.2f, SkillFx.Glow); return; }
            }
            // 目標を見失ったら帰還
            ForceReturnToOrbit();
            return;
        }

        // ★ 弾を迎えに行く盾：弾の来る先へ先回りし、触れる距離に入ったら振りかぶらずにすぐ弾く（2026-10-25）
        WeaponProjectile bullet = weaponType == WeaponType.Defense ? currentTarget.GetComponent<WeaponProjectile>() : null;
        // ★ 2026-10-30 不壊の盾：弾の来る先へ飛んでいき、着いた所で止まって3回転する（以前はその場で回っていた）
        bool spinGuard = bullet != null && weaponData != null && weaponData.spinGuardSeconds > 0f && holdSource == null;
        if (bullet != null)
        {
            Vector3 bp = bullet.transform.position;
            float gap = Vector3.Distance(transform.position, bp);
            if (gap <= slashRadius)
            {
                if (spinGuard) spinGuardPending = true;
                else blockingBullet = true;
                NotifyReachedTarget();
                return;
            }
            float lead = gap / Mathf.Max(1f, dashSpeed);
            targetPosition = bp + (Vector3)(bullet.MoveDirection * bullet.Speed * lead);
            Vector3 toward = (targetPosition - transform.position).normalized;
            transform.position += toward * dashSpeed * Time.deltaTime;
            FaceDirection(toward);
            return;
        }

        // 目標位置を更新
        targetPosition = currentTarget.transform.position;

        // 目標に向かって移動
        // ★ 2026-12-08（2）軌道から滑らかに飛び出す：はじめはゆっくり、0.16 秒で全速。向きも一瞬では変えずに回す
        Vector3 dir = (targetPosition - transform.position).normalized;
        float ramp = Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, StateTime / 0.16f));
        transform.position += dir * dashSpeed * ramp * Time.deltaTime;

        // ★ 目標の方向を向く
        TurnToward(dir, 1500f);

        // 目標に十分近づいたら攻撃開始
        float dist = Vector3.Distance(
            transform.position, targetPosition);

        float stopDistance = UsesMeleeMotion ? 0.6f : 0.3f;
        if (dist < stopDistance)
        {
            GameLog.Verbose($"⚔️ {gameObject.name} 目標に到達！");
            NotifyReachedTarget();
        }
    }

    // ── PostFire：軌道にゆっくり戻る ──
    public override void OnPostAttackUpdate()
    {
        // 現在の軌道上の位置を計算
        Vector3 orbitPos = GetCurrentOrbitPosition();
        float dist = Vector3.Distance(
            transform.position, orbitPos);

        // ★ 戻る方向を向く（移動前に計算）
        Vector3 returnDir = (orbitPos - transform.position).normalized;
        if (returnDir != Vector3.zero)
            FaceDirection(returnDir);

        // ゆっくり軌道に向かって移動
        transform.position = Vector3.MoveTowards(
            transform.position,
            orbitPos,
            returnSpeed * Time.deltaTime);

        // 軌道に十分近づいたら完了
        // ★ 2026-12-15 動かした後の距離で見る。動かす前の距離だと、公転の速い武器（草刈り鎌 150°/秒）は
        //   倍速（×4）や重い端末で 1 フレームに軌道の位置が 0.1 より先へ進み、いつまでも戻れず攻撃しなくなっていた
        //   （×4 で草刈り鎌・古木の木剣の火力が ×1 の 1/10 ほど）
        dist = Vector3.Distance(transform.position, orbitPos);
        if (dist < 0.1f)
        {
            GameLog.Verbose($"⚔️ {gameObject.name} 軌道に戻った！");
            NotifyReturnedToOrbit();
        }
    }

    // Sceneビューで斬撃範囲を表示
    protected override void DrawAdditionalGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, slashRadius);
    }
}