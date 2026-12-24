using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-23 3 章：からくりの番兵の動き Sentinel（BossMovement の続き。値は BossMoves が名前で入れる。docs/BOSS_ACTS_PLAN.md 3 章）
//   ・動力炉（壊す置物 ObjectiveTarget）と自機の間に入るように、ゆっくり歩く（一歩ごとに小さな蒸気）。動力炉が無ければ自機へ寄る
//   ・chargeInterval ごとに「突進」：胸の炉が赤くふくらみ、蒸気が漏れる（chargeWindup 秒。予告の線。ここが崩しの開き）
//     → 一直線に突っ込む（当たると chargeDamageRate 倍）→ 止まれずに滑り、蒸気を吹いて冷やす（chargeCool 秒。戻りの隙）
//   ・HP 2/3：赤橙の光をまとい、突進して止まった所で蒸気の噴き出し（予告の輪 → 熱い蒸気）
//   ・HP 1/3：跳ね返る突進（画面の端に当たると、次の向きの予告の線 → もう一度突っ込む）
//   ・動力炉が壊れると、番兵も動力を失って止まる（倒した扱い。倒れる芝居・落とし物も出る）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class BossMovement
{
    [Header("=== からくりの番兵（Sentinel）===")]
    [Tooltip("動力炉から自機の方へ、この距離に立つ")]
    public float coreGuard = 1.4f;
    [Tooltip("突進の間隔（秒）・ため（秒）・速さ（1 秒に進む距離）・いちばん長い時間（秒）・冷やす時間（秒）・一撃の倍率・当たる半径")]
    public float chargeInterval = 8f;
    public float chargeWindup = 1.0f;
    public float chargeSpeed = 7f;
    public float chargeMaxTime = 0.9f;
    public float chargeCool = 1.2f;
    public float chargeDamageRate = 1.5f;
    public float chargeHit = 0.6f;
    [Tooltip("HP 2/3 からの蒸気の噴き出し：半径・予告の秒数・一撃の倍率")]
    public float ventRadius = 1.3f;
    public float ventWarn = 0.7f;
    public float ventDamageRate = 0.8f;

    float chargeTimer, sentinelStep;
    bool sentinelReady, coreSeen, poweredDown;
    static readonly Color SentinelSteam = new Color(0.92f, 0.95f, 1f, 0.55f);
    static readonly Color SentinelFurnace = new Color(1f, 0.4f, 0.15f, 0.75f);

    // 動力炉が壊れた：番兵も止まる（Tick の最初に見る。踏み込みの最中でも止まる）
    bool SentinelPowerCheck()
    {
        if (poweredDown || pattern != Pattern.Sentinel) return poweredDown;
        if (ObjectiveTarget.Active.Count > 0) { coreSeen = true; return false; }
        if (!coreSeen) return false;
        PowerDownNow();
        return true;
    }

    // 壊れた知らせ（OnBroken）を直接受ける：波の後片付け（残った敵を消す）より先に、倒した扱いにする
    void OnCoreBroken(ObjectiveTarget t)
    {
        if (pattern != Pattern.Sentinel || poweredDown || Dead) return;
        foreach (ObjectiveTarget o in ObjectiveTarget.Active) if (o != null && o != t) return;   // まだ残っている
        PowerDownNow();
    }

    void PowerDownNow()
    {
        poweredDown = true;
        StopAllCoroutines();
        busy = false; InWindup = false;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        if (parts != null) { parts.moveActive = false; parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; parts.moveTilt = 0f; }
        TellEnd();
        enemy.PowerDown();
    }

    bool SentinelTick(Vector3 target, Vector3 to, float dist, float dt)
    {
        if (!sentinelReady) { sentinelReady = true; chargeTimer = chargeInterval * 0.5f; }
        chargeTimer -= dt;
        if (chargeTimer <= 0f && dist <= 7f) { StartCoroutine(Charge()); return true; }
        Vector3 spot;
        ObjectiveTarget core = ObjectiveTarget.Active.Count > 0 ? ObjectiveTarget.Active[0] : null;
        if (core != null)
        {
            Vector3 c = core.Home;
            Vector3 d = target - c; d.z = 0f;
            spot = c + (d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.down) * coreGuard;
        }
        else
        {
            Vector3 fromP = transform.position - target; fromP.z = 0f;
            spot = target + (fromP.sqrMagnitude > 0.0001f ? fromP.normalized : Vector3.up) * 2f;
        }
        Vector3 gap = spot - transform.position; gap.z = 0f;
        if (gap.magnitude > 0.2f)
        {
            StepToward(spot, enemy.MoveSpeedNow * 2.2f * (phase2 ? 1.2f : 1f) * dt);
            sentinelStep -= dt;
            if (sentinelStep <= 0f)   // がしゃん：足元に小さな蒸気
            {
                sentinelStep = 0.5f;
                SkillParticles.Burst(Feet() + new Vector3(Random.Range(-0.15f, 0.15f), 0f, 0f), SentinelSteam, 2, 0.4f, 0.5f, 0.1f, -0.6f);
            }
        }
        transform.position = ClampToView(transform.position);
        return true;
    }

    Vector3 Feet()
    {
        EnemyPartsVisual p = GetComponent<EnemyPartsVisual>();
        if (p != null && p.enabled) { Bounds b = p.BodyBounds; return new Vector3(b.center.x, b.min.y + 0.03f, 0f); }
        return transform.position + Vector3.down * 0.3f;
    }

    Vector3 Chest()
    {
        EnemyPartsVisual p = GetComponent<EnemyPartsVisual>();
        if (p != null && p.enabled) { Bounds b = p.BodyBounds; return new Vector3(b.center.x, b.center.y - b.extents.y * 0.05f, 0f); }
        return transform.position + Vector3.up * 0.2f;
    }

    // ━━━ 突進 ━━━
    IEnumerator Charge()
    {
        busy = true;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        bool posed = parts != null && parts.enabled;
        Transform pl = PlayerTransform;
        SpriteRenderer furnace = SkillFx.Make("SentinelFurnace", SkillFx.Glow, Chest(), 0.4f, SkillFx.A(SentinelFurnace, 0f), "Effect", 30);
        void EndPose()
        {
            if (furnace != null) Destroy(furnace.gameObject);
            if (parts == null) return;
            parts.moveActive = false; parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; parts.moveTilt = 0f;
        }
        Sound.Play(Sound.EnemyWindup, 0.75f, null, 0.1f);
        TellStart(chargeWindup);
        BossWarnMark line = BossWarnMark.Line(transform, pl, 1.0f, chargeWindup, 1.5f, 12f);
        Vector3 dir = pl != null ? pl.position - transform.position : Vector3.down; dir.z = 0f;
        bool locked = false;
        InWindup = true;
        for (float t = 0f; t < chargeWindup; t += Time.deltaTime)
        {
            if (Dead) { if (line != null) line.Close(); TellEnd(); EndPose(); InWindup = false; busy = false; yield break; }
            if (StunnedNow)
            {
                if (line != null) line.Close(); TellEnd(); EndPose(); InWindup = false;
                SkillBreakFx.Shatter(Chest(), SentinelFurnace);
                chargeTimer = chargeInterval * 0.5f; busy = false; yield break;
            }
            float k = t / chargeWindup;
            if (furnace != null)   // 胸の炉が赤くふくらむ
            {
                furnace.transform.position = Chest();
                SkillFx.SetDiameter(furnace, (0.35f + 0.45f * k) * (0.9f + 0.1f * Mathf.Sin(t * 40f)));
                furnace.color = SkillFx.A(SentinelFurnace, 0.3f + 0.6f * k);
            }
            if (Random.value < 0.2f + 0.5f * k)   // 蒸気がしゅうしゅう漏れる
                SkillParticles.Burst(Chest() + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.3f), 0f), SentinelSteam, 1, 0.8f, 0.5f, 0.1f, -1.2f);
            if (posed)   // 身を低くして、前へ傾く・がたがた震える
            {
                float face = pl != null && pl.position.x < transform.position.x ? -1f : 1f;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 2.5f));
                parts.moveActive = true;
                parts.moveOffset = new Vector3(Mathf.Sin(t * 70f) * 0.012f * k, -0.05f * e, 0f);
                parts.moveScale = new Vector3(1f + 0.05f * e, 1f - 0.06f * e, 1f);
                parts.moveTilt = -face * 6f * e;
            }
            if (!locked && t >= chargeWindup - 0.25f) { locked = true; if (pl != null) { dir = pl.position - transform.position; dir.z = 0f; } if (line != null) line.Lock(); }
            yield return null;
        }
        if (line != null) line.Close();
        TellEnd();
        InWindup = false;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.down;
        dir.Normalize();

        int bounces = stage3 ? 1 : 0;
        while (true)
        {
            // 一直線に突っ込む
            Sound.Play(Sound.MeleeSwing, 0.8f, null, 0.05f);
            SpriteRenderer body = visual != null ? visual.MainBody : null;
            float ghost = 0f;
            bool hit = false, wall = false;
            for (float t = 0f; t < chargeMaxTime; t += Time.deltaTime)
            {
                if (Dead) { EndPose(); busy = false; yield break; }
                if (StunnedNow) break;
                Vector3 want = transform.position + dir * chargeSpeed * Time.deltaTime;
                Vector3 got = ClampToView(want);
                transform.position = got;
                if ((got - want).sqrMagnitude > 0.0001f) { wall = true; break; }
                if (furnace != null) furnace.transform.position = Chest();
                ghost -= Time.deltaTime;
                if (ghost <= 0f && body != null) { ghost = 0.04f; SkillFx.Afterimage(body, 0.45f, 0.2f, SentinelFurnace); }
                if (Random.value < 0.5f) SkillParticles.Burst(Feet(), new Color(1f, 0.78f, 0.35f, 0.95f), 1, 1.5f, 0.25f, 0.05f, 3f);
                if (posed) { float face = dir.x < 0f ? -1f : 1f; parts.moveActive = true; parts.moveOffset = Vector3.zero; parts.moveScale = new Vector3(0.96f, 1.03f, 1f); parts.moveTilt = -face * 10f; }
                if (!hit && PlayerTransform != null && !SkillStatus.PlayerHidden && PlayerController.Current != null
                    && Vector2.Distance(PlayerTransform.position, transform.position) <= chargeHit)
                {
                    hit = true;
                    PlayerController.Current.TakeDamage(enemy.BasePower * chargeDamageRate);
                    CameraShake.Shake(0.12f, 0.2f);
                    HitEffectManager.PlayClashEffect(Vector3.Lerp(transform.position, PlayerTransform.position, 0.5f));
                }
                yield return null;
            }
            if (wall)
            {
                CameraShake.Shake(0.1f, 0.18f);
                Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.6f, null, 0.05f);
                SkillParticles.Burst(transform.position + dir * 0.3f, new Color(1f, 0.78f, 0.35f, 0.95f), 10, 2.5f, 0.3f, 0.06f, 3f);
            }
            // HP 1/3：跳ね返る（次の向きの予告の線 → もう一度）
            if (wall && bounces > 0 && !Dead && !StunnedNow && PlayerTransform != null)
            {
                bounces--;
                Transform p2 = PlayerTransform;
                BossWarnMark l2 = BossWarnMark.Line(transform, p2, 1.0f, 0.45f, 1.5f, 12f);
                TellStart(0.45f);
                InWindup = true;
                for (float t = 0f; t < 0.45f; t += Time.deltaTime)
                {
                    if (Dead) { if (l2 != null) l2.Close(); TellEnd(); EndPose(); InWindup = false; busy = false; yield break; }
                    if (t >= 0.25f && l2 != null) { l2.Lock(); }
                    if (t < 0.25f && p2 != null) { dir = p2.position - transform.position; dir.z = 0f; }
                    yield return null;
                }
                if (l2 != null) l2.Close();
                TellEnd();
                InWindup = false;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector3.down;
                dir.Normalize();
                continue;
            }
            break;
        }
        // 止まれずに滑る
        for (float t = 0f; t < 0.25f && !Dead; t += Time.deltaTime)
        {
            transform.position = ClampToView(transform.position + dir * chargeSpeed * 0.35f * (1f - t / 0.25f) * Time.deltaTime);
            if (Random.value < 0.6f) SkillParticles.Burst(Feet(), new Color(1f, 0.78f, 0.35f, 0.95f), 1, 1.8f, 0.25f, 0.05f, 3f);
            yield return null;
        }
        if (enemy.breaker != null) enemy.breaker.MarkRecovery();
        // HP 2/3 から：止まった所で蒸気の噴き出し
        if (phase2 && !Dead) StartCoroutine(SteamVent(transform.position));
        // 蒸気を吹いて冷やす（ゼンマイがゆるむ。戻りの隙）
        for (float t = 0f; t < chargeCool; t += Time.deltaTime)
        {
            if (Dead) { EndPose(); busy = false; yield break; }
            float k = Mathf.Clamp01(t / 0.2f) * (1f - Mathf.Clamp01((t - chargeCool + 0.3f) / 0.3f));
            if (furnace != null) { furnace.transform.position = Chest(); furnace.color = SkillFx.A(SentinelFurnace, 0.8f * (1f - t / chargeCool)); }
            if (posed)
            {
                parts.moveActive = true;
                parts.moveOffset = new Vector3(0f, -0.05f * k, 0f);
                parts.moveScale = new Vector3(1.03f, 0.96f, 1f);
                parts.moveTilt = Mathf.Sin(t * 5f) * 3f * k;
            }
            if (Random.value < 0.45f)   // 背中から蒸気が昇る
                SkillParticles.Burst(Chest() + new Vector3(Random.Range(-0.25f, 0.25f), 0.35f, 0f), SentinelSteam, 1, 0.6f, 0.8f, 0.14f, -1.4f);
            yield return null;
        }
        EndPose();
        chargeTimer = chargeInterval * (phase2 ? phase2SlamRate : 1f);
        busy = false;
    }

    // HP 2/3 から：周りに予告の輪 → 熱い蒸気（輪の内側にいれば小ダメージ）
    IEnumerator SteamVent(Vector3 at)
    {
        SkillRangeMark mark = SkillRangeMark.SpawnWarn(at, ventRadius, BossWarnMark.Red, ventWarn, null);
        Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 0.4f, null, 0.05f);
        for (float t = 0f; t < ventWarn; t += Time.deltaTime)
        {
            if (Random.value < 0.3f) SkillParticles.Burst(at + (Vector3)(Random.insideUnitCircle * ventRadius * 0.5f), SentinelSteam, 1, 0.3f, 0.5f, 0.08f, -0.8f);
            yield return null;
        }
        if (mark != null) mark.Close();
        Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 0.9f, null, 0.05f);
        SkillParticles.Burst(at, SentinelSteam, 22, ventRadius * 2.2f, 0.6f, 0.16f, -0.5f);
        SkillFx.Burst(at, 0.3f, ventRadius * 2f, SkillFx.A(SentinelSteam, 0.6f), 0.4f, SkillFx.Ring);
        if (!Dead && PlayerTransform != null && !SkillStatus.PlayerHidden && PlayerController.Current != null
            && Vector2.Distance(PlayerTransform.position, at) <= ventRadius)
            PlayerController.Current.TakeDamage(enemy.BasePower * ventDamageRate);
    }
}
