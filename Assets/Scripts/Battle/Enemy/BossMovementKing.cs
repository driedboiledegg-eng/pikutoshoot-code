using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-23 3 章：ドワーフの王の動き King（BossMovement の続き。値は BossMoves が名前で入れる。docs/BOSS_ACTS_PLAN.md 3 章）
//   ・王の歩み：自機へまっすぐ、ゆっくり近づく（下がらない。一歩ごとに小さな土ぼこり）
//   ・王の一投（throwInterval ごと）：斧を頭の上で回す（予告の線）→ 線の端まで投げ、そこで回り続ける（自機の物理の弾を落とす）
//     → 戻る道に予告の線 → 斧が手へ戻る（当たる）→ 両手で受け止めて、重さで後ろへずれる（隙）
//     斧が無い間は、近づいた自機へ重い腕輪の叩きつけ（短い予告の輪 → 拳で床を叩く）
//   ・HP 2/3：金の光 → 角笛を短く吹いて近衛の重装兵を 1 体呼ぶ → すぐ総掛かりの号令
//   ・HP 1/3：王の一投と交互に「王の大旋風」：赤い輪の中へ自機を引き寄せ（1.2 秒）→ 2 周回って斬る → よろける（隙）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class BossMovement
{
    [Header("=== ドワーフの王（King）===")]
    [Tooltip("王の一投：間隔・回すため・投げる距離（自機の先まで）・その場で回る秒数・飛ぶ速さ・戻りの予告・受け止めの隙・一撃の倍率・当たる半径・弾を落とす半径")]
    public float throwInterval = 10f;
    public float kingThrowWindup = 1.0f;
    public float throwPast = 0.9f;
    public float throwSpin = 3f;
    public float throwSpeed = 8f;
    public float returnWarn = 0.5f;
    public float catchRecoil = 0.8f;
    public float kingThrowRate = 1.2f;
    public float kingThrowHit = 0.55f;
    public float axeGuard = 0.75f;
    [Tooltip("腕輪の叩きつけ：届く距離・予告の秒数・半径・一撃の倍率")]
    public float fistRange = 1.5f;
    public float fistWarn = 0.55f;
    public float fistRadius = 1.0f;
    public float fistDamageRate = 0.9f;
    [Tooltip("王の大旋風：予告（引き寄せ）の秒数・半径・引き寄せる速さ・一撃の倍率・よろける秒数")]
    public float whirlWarn = 1.2f;
    public float whirlRadius = 1.9f;
    public float whirlPull = 0.9f;
    public float whirlDamageRate = 1.4f;
    public float whirlDizzy = 0.6f;
    [Tooltip("HP 2/3 で呼ぶ敵の名前（このステージの敵から探す）")]
    public string guardName = "近衛の重装兵";
    [Tooltip("斧を持っている間、この距離で止まる")]
    public float kingHold = 2.4f;

    float throwTimer, kingStep, fistCd, kingLast, kingQuietUntil;
    bool kingReady, rallied, axeOut, nextWhirl, whirlSeen;
    static readonly Color KingGold = new Color(1f, 0.84f, 0.35f, 0.9f);
    static readonly Color AxeRed = new Color(1f, 0.32f, 0.22f, 1f);
    static readonly Color KingDust = new Color(0.75f, 0.66f, 0.55f, 0.85f);

    bool KingTick(Vector3 target, Vector3 to, float dist, float dt)
    {
        if (!kingReady) { kingReady = true; throwTimer = throwInterval * 0.9f; kingLast = Time.time; }   // 最初は号令（6 秒）が先
        // 時計は実際の時間で進める（ふつうの斧の一撃のたびに足が止まり、その間 Tick が来ないため。動きの最中は止める）
        float clock = Mathf.Clamp(Time.time - kingLast, 0f, 2f);
        kingLast = Time.time;
        if (stage3 && !whirlSeen) { whirlSeen = true; nextWhirl = true; throwTimer = Mathf.Min(throwTimer, 1.5f); }   // 1/3 になったら、まず大旋風
        if (phase2 && !rallied) { rallied = true; StartCoroutine(KingRally()); return true; }
        fistCd -= clock;
        bool quiet = Time.time < kingQuietUntil;   // 号令の間は、一投・大旋風・腕輪を始めない（歩くだけ）
        if (axeOut)
        {
            // 素手：近づいて腕輪で叩く
            if (!quiet && dist <= fistRange && fistCd <= 0f) { StartCoroutine(KingFist()); return true; }
        }
        else
        {
            throwTimer -= clock;
            if (!quiet && throwTimer <= 0f && dist <= 7f)
            {
                if (stage3 && nextWhirl) StartCoroutine(KingWhirl()); else StartCoroutine(KingThrow());
                nextWhirl = !nextWhirl;
                return true;
            }
        }
        // 王の歩み：まっすぐ、ゆっくり（斧の間合いで止まる。素手の間は腕輪が届く所まで）
        if (dist > (axeOut ? 1.2f : kingHold))
        {
            StepToward(target, enemy.MoveSpeedNow * (axeOut ? 1.5f : 1f) * dt);
            kingStep -= dt;
            if (kingStep <= 0f) { kingStep = 0.6f; SkillParticles.Burst(KingFeet(), KingDust, 2, 0.5f, 0.35f, 0.08f, 1f); }
        }
        transform.position = ClampToView(transform.position);
        return true;
    }

    Vector3 KingFeet()
    {
        EnemyPartsVisual p = GetComponent<EnemyPartsVisual>();
        if (p != null && p.enabled) { Bounds b = p.BodyBounds; return new Vector3(b.center.x, b.min.y + 0.03f, 0f); }
        return transform.position + Vector3.down * 0.3f;
    }

    void HoldWeapon(float seconds) { SkillStatus st = SkillStatus.Of(enemy); if (st != null) st.HoldAttacks(seconds); }
    void FreeWeapon() { SkillStatus st = SkillStatus.Find(enemy); if (st != null) st.ReleaseAttacks(); }

    void EndKingPose(EnemyPartsVisual parts)
    {
        if (parts == null) return;
        parts.pinWeapon = false;
        parts.moveActive = false; parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; parts.moveTilt = 0f; parts.moveHeadAngle = 0f;
    }

    // 投げた斧の写し・光（王が倒れて動きが止まっても残らないように）
    GameObject thrownAxe; SpriteRenderer thrownHalo, thrownRim, heldAxe;
    void KingCleanup()
    {
        if (thrownAxe != null) Destroy(thrownAxe);
        if (thrownHalo != null) Destroy(thrownHalo.gameObject);
        if (thrownRim != null) Destroy(thrownRim.gameObject);
        if (heldAxe != null) heldAxe.enabled = true;
        axeOut = false;
    }

    // 号令を使った（角笛のため〜勝鬨のおよそ 4.5 秒は、ほかの動きを始めない）
    void KingSkillCast()
    {
        kingQuietUntil = Time.time + 4.5f;
        throwTimer = Mathf.Max(throwTimer, 2f);
    }

    // ━━━ 王の一投 ━━━
    IEnumerator KingThrow()
    {
        busy = true;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        bool posed = parts != null && parts.enabled;
        SpriteRenderer axe = visual != null ? visual.GetHeldWeaponRenderer(0) : null;
        Transform pl = PlayerTransform;
        if (axe == null || pl == null) { throwTimer = throwInterval; busy = false; yield break; }
        HoldWeapon(kingThrowWindup + throwSpin + 4f);
        float flat = EnemyPartsVisual.WeaponAngleFor(axe, 0f);
        Bounds b0 = posed ? parts.BodyBounds : new Bounds(transform.position, Vector3.one * 0.6f);
        Vector3 overhead = new Vector3(b0.center.x, b0.max.y + 0.15f, 0f);
        GameObject a = new GameObject("KingThrowFrom"), e = new GameObject("KingThrowTo");
        a.transform.position = overhead;
        Vector3 Aim() { Vector3 d = pl != null ? pl.position - overhead : Vector3.down; d.z = 0f; if (d.sqrMagnitude < 0.01f) d = Vector3.down; return ClampToView(overhead + d + d.normalized * throwPast, 1.1f); }
        e.transform.position = Aim();
        BossWarnMark line = BossWarnMark.Line(a.transform, e.transform, 0.8f, kingThrowWindup, 0f, 14f);
        TellStart(kingThrowWindup);
        Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.1f);
        InWindup = true;
        bool locked = false;
        float faceS = pl.position.x < transform.position.x ? -1f : 1f;
        for (float t = 0f; t < kingThrowWindup; t += Time.deltaTime)
        {
            if (Dead) break;
            if (StunnedNow)
            {
                if (line != null) line.Close(); TellEnd(); EndKingPose(parts); InWindup = false; FreeWeapon();
                Destroy(a); Destroy(e);
                SkillBreakFx.Shatter(overhead, KingGold);
                throwTimer = throwInterval * 0.5f; busy = false; yield break;
            }
            if (!locked) e.transform.position = Aim();
            if (!locked && t >= kingThrowWindup - 0.25f) { locked = true; if (line != null) line.Lock(); }
            if (posed)   // 頭の上で回す（だんだん速く）
            {
                float k = t / kingThrowWindup;
                parts.pinWeapon = true;
                parts.pinWeaponPos = overhead + new Vector3(Mathf.Sin(t * 20f) * 0.02f, 0f, 0f);
                parts.pinWeaponAngle = flat + 900f * k * k * faceS;
                parts.moveActive = true; parts.moveOffset = new Vector3(0f, 0.03f * Mathf.Min(1f, k * 3f), 0f); parts.moveTilt = 0f;
            }
            yield return null;
        }
        if (line != null) line.Close();
        TellEnd();
        InWindup = false;
        Vector3 end = e.transform.position;
        Destroy(a); Destroy(e);
        if (Dead) { EndKingPose(parts); busy = false; yield break; }

        // 投げる：斧の写しが飛ぶ（本物は手から消す）
        GameObject g = new GameObject("KingAxe");
        SpriteRenderer copy = g.AddComponent<SpriteRenderer>();
        copy.sprite = axe.sprite;
        RenderLayers.Set(copy, "Effect");   // 自機の近くに落ちるので、自機の絵に隠れないよう手前に
        copy.sortingOrder = 25;
        g.transform.position = overhead;
        g.transform.localScale = axe.transform.lossyScale;
        // 暗い斧が暗い床に溶けないよう、赤い光と明るい縁をまとわせる（敵の攻撃は赤系：docs/BOSS_READABILITY_PLAN.md）
        SpriteRenderer halo = SkillFx.Make("KingAxeHalo", SkillFx.Glow, overhead, 1.3f, SkillFx.A(AxeRed, 0.55f), "Effect", 24);
        SpriteRenderer rim = SkillFx.Make("KingAxeRim", SkillFx.Ring, overhead, 1.0f, SkillFx.A(AxeRed, 0.8f), "Effect", 26);
        void Follow(Vector3 at, float t) { if (halo != null) { halo.transform.position = at; SkillFx.SetDiameter(halo, 1.2f + 0.1f * Mathf.Sin(t * 30f)); } if (rim != null) rim.transform.position = at; }
        void Drop() { if (halo != null) Destroy(halo.gameObject); if (rim != null) Destroy(rim.gameObject); }
        thrownAxe = g; thrownHalo = halo; thrownRim = rim; heldAxe = axe;   // 王が消えた時の片付け用（KingCleanup）
        axe.enabled = false;
        axeOut = true;
        Sound.Play(Sound.MeleeSwing, 0.85f, null, 0.05f);
        if (posed) { parts.pinWeapon = false; parts.moveActive = true; parts.moveTilt = -faceS * 8f; parts.moveOffset = new Vector3(faceS * 0.04f, -0.03f, 0f); }
        bool hit = false;
        Vector3 from = overhead;
        float legTime = Mathf.Max(0.2f, Vector3.Distance(from, end) / throwSpeed);
        for (float t = 0f; t < legTime && g != null; t += Time.deltaTime)
        {
            float k = 1f - (1f - t / legTime) * (1f - t / legTime);
            g.transform.position = Vector3.Lerp(from, end, k);
            Follow(g.transform.position, t);
            g.transform.Rotate(0f, 0f, -faceS * 1500f * Time.deltaTime);
            if (!hit) hit = AxeHit(g.transform.position);
            yield return null;
        }
        // 王の手元はもう自由（busy を外す。素手で歩き、近づけば腕輪で叩く）
        if (posed) EndKingPose(parts);
        busy = false;
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.5f, null, 0.05f);
        SkillParticles.Burst(end, MeleeMotionRunner.Spark, 10, 2.4f, 0.3f, 0.06f, 3f);
        // その場で回り続ける：自機の物理の弾を落とす
        float spinTick = 0f;
        for (float t = 0f; t < throwSpin && g != null; t += Time.deltaTime)
        {
            if (Dead) break;
            g.transform.position = end + new Vector3(0f, Mathf.Sin(t * 9f) * 0.02f, 0f);
            Follow(g.transform.position, t);
            g.transform.Rotate(0f, 0f, -faceS * 900f * Time.deltaTime);
            spinTick -= Time.deltaTime;
            if (spinTick <= 0f) { spinTick = 0.12f; SkillParticles.Burst(end + Vector3.down * 0.2f, KingDust, 1, 0.8f, 0.3f, 0.06f, 1f); }
            if (melee != null)
                for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
                {
                    WeaponProjectile p = WeaponProjectile.Active[i];
                    if (p == null || p.isEnemyProjectile || !p.enabled) continue;
                    if (Vector2.Distance(p.transform.position, end) > axeGuard) continue;
                    if (!melee.CanCancel(p)) continue;
                    HitEffectManager.PlayClashEffect(p.transform.position);
                    ProjectileFall.Drop(p, end);
                    SkillParticles.Burst(end, MeleeMotionRunner.Spark, 5, 2.4f, 0.3f, 0.06f, 3f);
                }
            yield return null;
        }
        if (Dead) { if (g != null) Destroy(g); Drop(); axeOut = false; yield break; }
        // 腕輪で叩いている最中なら、終わるまで待つ
        while (busy && !Dead) { if (g != null) { g.transform.Rotate(0f, 0f, -faceS * 900f * Time.deltaTime); Follow(g.transform.position, Time.time); } yield return null; }
        if (Dead) { if (g != null) Destroy(g); Drop(); axeOut = false; yield break; }

        // 戻る：予告の線（斧 → 王）
        busy = true;
        HoldWeapon(returnWarn + catchRecoil + 3f);
        BossWarnMark back = BossWarnMark.Line(g.transform, transform, 0.8f, returnWarn, 0f, 14f);
        TellStart(returnWarn);
        for (float t = 0f; t < returnWarn && !Dead; t += Time.deltaTime)
        {
            if (posed) { parts.moveActive = true; parts.moveOffset = Vector3.zero; parts.moveTilt = 0f; }
            if (g != null) g.transform.Rotate(0f, 0f, -faceS * 1200f * Time.deltaTime);
            yield return null;
        }
        if (back != null) back.Close();
        TellEnd();
        hit = false;
        Sound.Play(Sound.MeleeSwing, 0.7f, null, 0.05f);
        for (float t = 0f; t < 2f && g != null && !Dead; t += Time.deltaTime)
        {
            Vector3 hand = posed ? new Vector3(parts.BodyBounds.center.x, parts.BodyBounds.center.y, 0f) : transform.position;
            Vector3 d = hand - g.transform.position; d.z = 0f;
            float step = throwSpeed * 1.15f * Time.deltaTime;
            if (d.magnitude <= step) { g.transform.position = hand; break; }
            g.transform.position += d.normalized * step;
            Follow(g.transform.position, t);
            g.transform.Rotate(0f, 0f, faceS * 1500f * Time.deltaTime);
            if (!hit) hit = AxeHit(g.transform.position);
            yield return null;
        }
        Vector3 caughtFrom = g != null ? g.transform.position - transform.position : Vector3.up;
        if (g != null) Destroy(g);
        Drop();
        if (axe != null) axe.enabled = true;
        axeOut = false;
        if (Dead) { EndKingPose(parts); busy = false; yield break; }

        // 両手で受け止めて、重さで後ろへずれる（隙）
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.65f, null, 0.05f);
        SkillParticles.Burst(transform.position, MeleeMotionRunner.Spark, 10, 2.4f, 0.3f, 0.06f, 3f);
        CameraShake.Shake(0.08f, 0.15f);
        if (enemy.breaker != null) enemy.breaker.MarkRecovery();
        caughtFrom.z = 0f;
        Vector3 push = caughtFrom.sqrMagnitude > 0.0001f ? -caughtFrom.normalized : Vector3.up;
        for (float t = 0f; t < catchRecoil && !Dead; t += Time.deltaTime)
        {
            float k = t / catchRecoil;
            if (k < 0.3f) transform.position = ClampToView(transform.position + push * 1.4f * (1f - k / 0.3f) * Time.deltaTime);
            if (Random.value < 0.5f && k < 0.4f) SkillParticles.Burst(KingFeet(), KingDust, 1, 1f, 0.3f, 0.07f, 2f);
            if (posed)
            {
                float s = Mathf.Sin(k * Mathf.PI);
                parts.moveActive = true;
                parts.moveOffset = new Vector3(0f, -0.05f * s, 0f);
                parts.moveScale = new Vector3(1f + 0.05f * s, 1f - 0.05f * s, 1f);
                parts.moveTilt = Mathf.Sin(t * 14f) * 3f * (1f - k);
            }
            yield return null;
        }
        EndKingPose(parts);
        FreeWeapon();
        throwTimer = throwInterval * (phase2 ? phase2SlamRate : 1f);
        busy = false; kingLast = Time.time;
    }

    bool AxeHit(Vector3 at)
    {
        if (SparkChance()) SkillParticles.Burst(at, MeleeMotionRunner.Spark, 1, 1.4f, 0.22f, 0.05f, 3f);
        if (PlayerTransform == null || SkillStatus.PlayerHidden || PlayerController.Current == null) return false;
        if (Vector2.Distance(PlayerTransform.position, at) > kingThrowHit) return false;
        SkillEffects.Damage(PlayerController.Current, enemy.BasePower * kingThrowRate);
        HitEffectManager.PlayClashEffect(at);
        CameraShake.Shake(0.1f, 0.18f);
        return true;
    }
    static bool SparkChance() => Random.value < 0.5f;

    // ━━━ 斧が無い間：重い腕輪の叩きつけ ━━━
    IEnumerator KingFist()
    {
        busy = true;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        bool posed = parts != null && parts.enabled;
        Transform pl = PlayerTransform;
        Vector3 at = pl != null ? Vector3.Lerp(transform.position, pl.position, 0.6f) : transform.position + Vector3.down * 0.6f;
        at.z = 0f;
        SkillRangeMark mark = SkillRangeMark.SpawnWarn(at, fistRadius, BossWarnMark.Red, fistWarn, null);
        TellStart(fistWarn);
        Sound.Play(Sound.EnemyWindup, 0.5f, null, 0.1f);
        InWindup = true;
        float faceS = at.x < transform.position.x ? -1f : 1f;
        for (float t = 0f; t < fistWarn; t += Time.deltaTime)
        {
            if (Dead || StunnedNow) break;
            if (posed) { float k = t / fistWarn; parts.moveActive = true; parts.moveOffset = new Vector3(-faceS * 0.03f * k, 0.04f * k, 0f); parts.moveTilt = faceS * 6f * k; }
            yield return null;
        }
        if (mark != null) mark.Close();
        TellEnd();
        InWindup = false;
        if (!Dead && !StunnedNow)
        {
            // 拳で床を叩く
            Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.7f, null, 0.05f);
            SkillParticles.Burst(at, KingDust, 14, 2.6f, 0.45f, 0.1f, 5f);
            SkillFx.Burst(at, 0.3f, fistRadius * 2f, SkillFx.A(KingDust, 0.6f), 0.3f, SkillFx.Ring);
            CameraShake.Shake(0.1f, 0.2f);
            if (PlayerTransform != null && !SkillStatus.PlayerHidden && PlayerController.Current != null
                && Vector2.Distance(PlayerTransform.position, at) <= fistRadius)
                SkillEffects.Damage(PlayerController.Current, enemy.BasePower * fistDamageRate);
            for (float t = 0f; t < 0.45f && !Dead; t += Time.deltaTime)
            {
                if (posed) { float s = 1f - t / 0.45f; parts.moveActive = true; parts.moveOffset = new Vector3(faceS * 0.05f * s, -0.06f * s, 0f); parts.moveTilt = -faceS * 10f * s; }
                yield return null;
            }
            if (enemy.breaker != null) enemy.breaker.MarkRecovery();
        }
        EndKingPose(parts);
        fistCd = 1.6f;
        busy = false; kingLast = Time.time;
    }

    // ━━━ HP 2/3：角笛で近衛を呼ぶ → すぐ総掛かりの号令 ━━━
    IEnumerator KingRally()
    {
        busy = true;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        bool posed = parts != null && parts.enabled;
        for (float t = 0f; t < 0.5f && !Dead; t += Time.deltaTime)   // 胸を張る
        {
            if (posed) { float k = t / 0.5f; parts.moveActive = true; parts.moveOffset = new Vector3(0f, 0.04f * k, 0f); parts.moveScale = new Vector3(1f, 1f + 0.03f * k, 1f); parts.moveHeadAngle = 8f * k; }
            yield return null;
        }
        if (!Dead)
        {
            Sound.PlayFirst("allout_horn_short", Sound.Release, 0.8f);
            Vector3 c = posed ? parts.BodyBounds.center : transform.position;
            SkillFx.Burst(c, 0.4f, 3.5f, SkillFx.A(KingGold, 0.7f), 0.5f, SkillFx.Ring);
            CameraShake.Shake(0.08f, 0.2f);
            CallKingGuard();
        }
        for (float t = 0f; t < 0.6f && !Dead; t += Time.deltaTime) yield return null;
        EndKingPose(parts);
        // すぐ総掛かりの号令（使える状態にする）
        EnemySkillController sc = GetComponent<EnemySkillController>();
        if (sc != null)
            foreach (EnemySkillSlot slot in sc.skillSlots)
                if (slot != null && slot.triggerType == SkillTriggerType.Cooldown) { slot.cooldownTimer = slot.GetCooldown(); slot.readyToCast = true; slot.waitTimer = 0f; }
        throwTimer = Mathf.Max(throwTimer, 3f);
        busy = false; kingLast = Time.time;
    }

    // 近衛の重装兵を 1 体、画面の上から駆け込ませる（このステージの敵の中から探す）
    void CallKingGuard()
    {
        GameObject prefab = null;
        StageData sd = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (sd != null)
            foreach (WaveData w in sd.waves)
            {
                if (w == null) continue;
                foreach (EnemySpawnEntry en in w.enemyEntries) if (en != null && en.enemyPrefab != null && en.enemyPrefab.name == guardName) { prefab = en.enemyPrefab; break; }
                if (prefab == null) foreach (GameObject r in w.reinforcements) if (r != null && r.name == guardName) { prefab = r; break; }
                if (prefab != null) break;
            }
        if (prefab == null) return;
        Camera cam = Camera.main;
        float top = cam != null ? cam.transform.position.y + cam.orthographicSize - 0.6f : transform.position.y + 2f;
        Vector3 p = new Vector3(transform.position.x + (transform.position.x > 0f ? -1.2f : 1.2f), top, 0f);
        p = ClampToView(p, 0.6f);
        GameObject obj = Instantiate(prefab, p, Quaternion.identity);
        EnemyController g = obj.GetComponent<EnemyController>();
        if (g != null) { g.isSummoned = true; g.goldDrop = 0; }
        SkillParticles.Burst(p, KingGold, 12, 2.4f, 0.4f, 0.08f, 2f);
        SummonTether.Bind(obj, enemy);
    }

    // ━━━ HP 1/3：王の大旋風 ━━━
    IEnumerator KingWhirl()
    {
        busy = true;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        bool posed = parts != null && parts.enabled;
        SpriteRenderer axe = visual != null ? visual.GetHeldWeaponRenderer(0) : null;
        float flat = axe != null ? EnemyPartsVisual.WeaponAngleFor(axe, 0f) : 0f;
        HoldWeapon(whirlWarn + 2.5f);
        Vector3 c = transform.position;
        SkillRangeMark mark = SkillRangeMark.SpawnWarn(c, whirlRadius, BossWarnMark.Red, whirlWarn, transform);
        TellStart(whirlWarn);
        Sound.Play(Sound.EnemyWindup, 0.8f, null, 0.1f);
        InWindup = true;
        float dustT = 0f;
        for (float t = 0f; t < whirlWarn; t += Time.deltaTime)
        {
            if (Dead) break;
            if (StunnedNow)
            {
                if (mark != null) mark.Close(); TellEnd(); EndKingPose(parts); InWindup = false; FreeWeapon();
                throwTimer = throwInterval * 0.5f; busy = false; yield break;
            }
            c = transform.position;
            float k = t / whirlWarn;
            // 引き寄せ：輪の少し外までの自機を、王の方へ少しずつ
            Transform pl = PlayerTransform;
            if (pl != null && !SkillStatus.PlayerHidden)
            {
                Vector3 d = c - pl.position; d.z = 0f;
                if (d.magnitude < whirlRadius + 1.5f && d.magnitude > 0.5f) pl.position += d.normalized * whirlPull * Time.deltaTime;
            }
            dustT -= Time.deltaTime;
            if (dustT <= 0f)   // 内向きに流れる土ぼこり（引き寄せの印）
            {
                dustT = 0.05f;
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector3 o = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                SkillParticles.Burst(c + o * whirlRadius * 1.05f, KingDust, 1, 0.1f, 0.5f, 0.07f, 0f);
                SkillFx.Beam(c + o * whirlRadius, c + o * whirlRadius * 0.7f, SkillFx.A(BossWarnMark.Red, 0.6f), 0.25f, 0.04f);
            }
            if (posed)   // 斧を横に構えて、ゆっくり回し始める
            {
                Bounds b = parts.BodyBounds;
                float ang = 90f * k * k;
                parts.pinWeapon = true;
                parts.pinWeaponPos = new Vector3(b.center.x, b.center.y, 0f) + new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad) * 0.4f, 0f) * 0.35f;
                parts.pinWeaponAngle = flat + ang;
                parts.moveActive = true; parts.moveOffset = new Vector3(0f, -0.04f * k, 0f); parts.moveScale = new Vector3(1.04f, 0.96f, 1f);
            }
            yield return null;
        }
        if (mark != null) mark.Close();
        TellEnd();
        InWindup = false;
        if (!Dead)
        {
            // 2 周回って斬る
            bool hit = false;
            SpriteRenderer body = visual != null ? visual.MainBody : null;
            float ghost = 0f;
            for (float t = 0f; t < 0.7f && !Dead; t += Time.deltaTime)
            {
                float ang = 90f + 720f * (t / 0.7f);
                c = transform.position;
                if (posed)
                {
                    Bounds b = parts.BodyBounds;
                    parts.pinWeapon = true;
                    parts.pinWeaponPos = new Vector3(b.center.x, b.center.y, 0f) + new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad) * 0.4f, 0f) * 0.55f;
                    parts.pinWeaponAngle = flat + ang;
                    parts.moveTilt = Mathf.Sin(ang * Mathf.Deg2Rad) * 6f;
                }
                ghost -= Time.deltaTime;
                if (ghost <= 0f && body != null) { ghost = 0.05f; SkillFx.Afterimage(body, 0.4f, 0.2f, KingGold); }
                if (Mathf.Repeat(ang, 360f) < 30f) Sound.Play(Sound.MeleeSwing, 0.6f, null, 0.05f, 0.1f);
                SkillParticles.Burst(c + new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f) * whirlRadius * 0.8f, MeleeMotionRunner.Spark, 1, 1.2f, 0.2f, 0.05f, 2f);
                if (!hit && PlayerTransform != null && !SkillStatus.PlayerHidden && PlayerController.Current != null
                    && Vector2.Distance(PlayerTransform.position, c) <= whirlRadius)
                {
                    hit = true;
                    SkillEffects.Damage(PlayerController.Current, enemy.BasePower * whirlDamageRate);
                    HitEffectManager.PlayClashEffect(PlayerTransform.position);
                    CameraShake.Shake(0.12f, 0.2f);
                }
                yield return null;
            }
            SkillFx.Burst(c, 0.3f, whirlRadius * 2f, SkillFx.A(KingGold, 0.5f), 0.3f, SkillFx.Ring);
            if (enemy.breaker != null) enemy.breaker.MarkRecovery();
            // 目が回ったようによろける（隙）
            for (float t = 0f; t < whirlDizzy && !Dead; t += Time.deltaTime)
            {
                if (posed) { parts.pinWeapon = false; parts.moveActive = true; parts.moveTilt = Mathf.Sin(t * 12f) * 8f * (1f - t / whirlDizzy); parts.moveOffset = new Vector3(Mathf.Sin(t * 12f) * 0.03f, -0.03f, 0f); parts.moveHeadAngle = Mathf.Sin(t * 16f) * 10f; }
                yield return null;
            }
        }
        EndKingPose(parts);
        FreeWeapon();
        throwTimer = throwInterval * 0.6f;
        busy = false; kingLast = Time.time;
    }
}
