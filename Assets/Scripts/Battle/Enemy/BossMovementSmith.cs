using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-23 3 章：鍛冶の名工の動き Smith（BossMovement の続き。値は BossMoves が名前で入れる。docs/BOSS_ACTS_PLAN.md 3 章）
//   ・弟子（apprenticeName）と自機を結ぶ線の後ろ（弟子から behindDist 奥。自機から holdRange 以上）に立ち、弟子が動けば回り込む。
//     弟子が全員倒れると前へ出て、aloneRange で戦う（ふつうの鉄輪刃の一撃も届く）
//   ・弟子が倒れると、そちらを一瞬見る（頭だけ）
//   ・reforgeInterval ごとに「打ち直し」：輪刃を体の前に立てて回し始める（reforgeRaise 秒。ここが崩しの開き）
//     → 回し続ける（reforgeSpin 秒。自機の弾を受け止める。受けた数だけ火花が溜まる）
//     → 一歩踏み込んで頭の上から叩きつけ、前へ火花の扇（受けた数だけ遠く・広く。予告の扇がいちばん大きい時の形）
//     → 輪刃が熱すぎて reforgeCool 秒振れない（湯気。戻りの隙）
//   ・HP 2/3：もう一度水に入れる短い芝居（ジュッ）→ すぐ焼き入れを使う。打ち直しの間隔 ×phase2SlamRate
//   ・HP 1/3：叩きつけの後「投げ輪」：赤い通り道の線 → 輪刃が床を転がって行き、戻ってくる（往復で 2 回当たる所）。
//     投げている間は素手で無防備（崩しの開き）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class BossMovement
{
    [Header("=== 鍛冶の名工（Smith）===")]
    [Tooltip("弟子の名前（Prefab の名前）")]
    public string apprenticeName = "ドワーフの鍛冶屋";
    [Tooltip("弟子の後ろに立つ距離（弟子から奥へ）")]
    public float behindDist = 1.2f;
    [Tooltip("弟子が全員倒れた後の間合い")]
    public float aloneRange = 2.5f;
    [Tooltip("打ち直しの間隔（秒）・回し始め（崩しの開き）・回し続ける時間・叩きつけた後に振れない時間")]
    public float reforgeInterval = 8f;
    public float reforgeRaise = 0.5f;
    public float reforgeSpin = 2f;
    public float reforgeCool = 1f;
    [Tooltip("火花の扇：はじめの半径・開き（度）、弾 1 つで伸びる半径・開き、いちばん大きい半径・開き（予告の扇はこの形）")]
    public float fanRadius = 3.0f;
    public float fanAngle = 40f;
    public float fanRadiusPerHit = 0.15f;
    public float fanAnglePerHit = 5f;
    public float fanRadiusMax = 4.4f;
    public float fanAngleMax = 75f;
    [Tooltip("弾を受け止める半径（輪の真ん中から）")]
    public float reforgeGuard = 1.2f;
    [Tooltip("投げ輪：予告の長さ（秒）・行きと帰りの秒数・当たる半径・一撃の倍率（BasePower に掛ける）")]
    public float throwWarn = 0.8f;
    public float throwLeg = 0.5f;
    public float throwHit = 0.45f;
    public float throwDamageRate = 0.7f;

    float reforgeTimer;
    bool smithReady, requenched;
    readonly Dictionary<EnemyController, Vector3> apprentices = new Dictionary<EnemyController, Vector3>();
    readonly List<EnemyController> apprenticeGone = new List<EnemyController>();
    float glanceTime, glanceDir;
    static readonly Color SmithSteam = new Color(0.92f, 0.95f, 1f, 0.6f);
    static readonly Color SmithWater = new Color(0.45f, 0.7f, 1f, 0.8f);
    static readonly Color SmithHeat = new Color(1f, 0.45f, 0.2f, 0.6f);

    bool SmithTick(Vector3 target, Vector3 to, float dist, float dt)
    {
        if (!smithReady) { smithReady = true; reforgeTimer = reforgeInterval * 0.5f; }
        int alive = UpdateApprentices();
        if (phase2 && !requenched) { requenched = true; StartCoroutine(Requench()); return true; }
        reforgeTimer -= dt;
        float range = alive > 0 ? holdRange : aloneRange;
        if (reforgeTimer <= 0f && dist <= range + 1.2f) { StartCoroutine(Reforge()); return true; }

        Vector3 pos = transform.position;
        Vector3 spot;
        if (alive > 0)
        {
            Vector3 mid = Vector3.zero;
            foreach (var kv in apprentices) mid += kv.Value;
            mid /= apprentices.Count; mid.z = 0f;
            Vector3 away = mid - target; away.z = 0f;
            if (away.sqrMagnitude < 0.0001f) away = pos - target;
            spot = mid + away.normalized * behindDist;
            Vector3 fromP = spot - target; fromP.z = 0f;
            if (fromP.magnitude < holdRange) spot = target + (fromP.sqrMagnitude > 0.0001f ? fromP.normalized : Vector3.up) * holdRange;
        }
        else
        {
            Vector3 fromP = pos - target; fromP.z = 0f;
            spot = target + (fromP.sqrMagnitude > 0.0001f ? fromP.normalized : Vector3.up) * aloneRange;
        }
        Vector3 d = spot - pos; d.z = 0f;
        if (d.magnitude > 0.25f) StepToward(spot, enemy.MoveSpeedNow * (alive > 0 ? 1.3f : 1f) * dt);
        transform.position = ClampToView(transform.position);
        GlanceUpdate(dt);
        return true;
    }

    // 弟子の名簿を新しくし、生きている数を返す。倒れた弟子がいれば、そちらを一瞬見る
    int UpdateApprentices()
    {
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e == enemy || e.IsDeadNow || apprentices.ContainsKey(e)) continue;
            if (e.gameObject.name.Replace("(Clone)", "").Trim() != apprenticeName) continue;
            apprentices[e] = e.transform.position;
        }
        apprenticeGone.Clear();
        foreach (var kv in apprentices) if (kv.Key == null || kv.Key.IsDeadNow) apprenticeGone.Add(kv.Key);
        foreach (EnemyController g in apprenticeGone)
        {
            Vector3 at = apprentices[g];
            apprentices.Remove(g);
            glanceTime = 0.7f; glanceDir = at.x < transform.position.x ? -1f : 1f;
        }
        List<EnemyController> keys = new List<EnemyController>(apprentices.Keys);
        foreach (EnemyController e in keys) apprentices[e] = e.transform.position;
        return apprentices.Count;
    }

    void GlanceUpdate(float dt)
    {
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        if (parts == null || !parts.enabled) return;
        if (glanceTime > 0f)
        {
            glanceTime -= dt;
            float k = Mathf.Sin(Mathf.Clamp01(1f - glanceTime / 0.7f) * Mathf.PI);
            parts.moveActive = true;
            parts.moveHeadAngle = glanceDir * 14f * k;
            if (glanceTime <= 0f) { parts.moveHeadAngle = 0f; parts.moveActive = false; }
        }
    }

    float FaceToPlayer() => PlayerTransform != null && PlayerTransform.position.x < transform.position.x ? -1f : 1f;

    void EndSmithPose(EnemyPartsVisual parts)
    {
        if (parts == null) return;
        parts.pinWeapon = false;
        parts.moveActive = false; parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; parts.moveTilt = 0f; parts.moveHeadAngle = 0f;
    }

    // ━━━ 打ち直し ━━━
    IEnumerator Reforge()
    {
        busy = true;
        float next = reforgeInterval * (phase2 ? phase2SlamRate : 1f);
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        SpriteRenderer ring = visual != null ? visual.GetHeldWeaponRenderer(0) : null;
        bool posed = parts != null && parts.enabled && ring != null;
        float upright = ring != null ? EnemyPartsVisual.WeaponAngleFor(ring, 90f) : 0f;
        Transform pl = PlayerTransform;
        float total = reforgeRaise + reforgeSpin;
        Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.1f);
        TellStart(total);
        BossWarnMark fan = BossWarnMark.Fan(transform, pl, fanRadiusMax, fanAngleMax, total);
        int absorbed = 0;
        float t = 0f, spin = 0f;
        Vector3 aim = pl != null ? (pl.position - transform.position) : Vector3.down; aim.z = 0f;
        bool locked = false;
        InWindup = true;   // 回し始めは崩しの開き
        void Cancel() { if (fan != null) fan.Close(); TellEnd(); EndSmithPose(parts); InWindup = false; }
        Vector3 RingFront(float face)
        {
            Vector3 c = posed ? parts.BodyBounds.center : transform.position;
            return c + new Vector3(face * 0.35f, 0.05f, 0f);
        }
        while (t < total)
        {
            if (Dead) { Cancel(); busy = false; yield break; }
            if (StunnedNow)
            {
                Cancel();
                SkillBreakFx.Shatter(transform.position + Vector3.up * 0.3f, SmithHeat);
                reforgeTimer = next * 0.5f; busy = false; yield break;
            }
            if (t >= reforgeRaise && InWindup) InWindup = false;
            float face = FaceToPlayer();
            Vector3 rp = RingFront(face);
            float sk = Mathf.Clamp01((t - reforgeRaise) / reforgeSpin);
            spin += (t < reforgeRaise ? 540f * (t / reforgeRaise) : 540f + 900f * sk) * Time.deltaTime;
            if (posed)
            {
                parts.pinWeapon = true;
                parts.pinWeaponPos = Vector3.Lerp(ring.transform.position, rp, 1f - Mathf.Exp(-14f * Time.deltaTime)) + new Vector3(0f, Mathf.Sin(t * 40f) * 0.006f, 0f);
                parts.pinWeaponAngle = upright + spin * face;
                float k = Mathf.SmoothStep(0f, 1f, t / reforgeRaise);
                parts.moveActive = true;   // 腰を落として輪を支える
                parts.moveOffset = new Vector3(0f, -0.03f * k, 0f);
                parts.moveScale = new Vector3(1f + 0.03f * k, 1f - 0.04f * k, 1f);
                parts.moveTilt = -face * 3f * k;
            }
            // 輪の周りに火花（回るほど・受けた弾が多いほど）
            Vector3 rc = ring != null ? ring.bounds.center : rp;
            if (Random.value < 0.15f + 0.5f * sk + 0.05f * absorbed) SkillParticles.Burst(rc + (Vector3)(Random.insideUnitCircle * 0.25f), MeleeMotionRunner.Spark, 1, 2f, 0.25f, 0.05f, 3f);
            // 自機の弾を受け止める（消せる属性の弾だけ。魔法の弾は抜ける）
            if (t >= reforgeRaise * 0.6f && melee != null)
            {
                for (int i = WeaponProjectile.Active.Count - 1; i >= 0; i--)
                {
                    WeaponProjectile p = WeaponProjectile.Active[i];
                    if (p == null || p.isEnemyProjectile || !p.enabled) continue;
                    if (Vector2.Distance(p.transform.position, rc) > reforgeGuard) continue;
                    if (!melee.CanCancel(p)) continue;
                    HitEffectManager.PlayClashEffect(p.transform.position);
                    ProjectileFall.Drop(p, rc);
                    absorbed++;
                    SkillParticles.Burst(rc, MeleeMotionRunner.Spark, 4 + Mathf.Min(absorbed, 8), 2.6f, 0.3f, 0.06f, 3f);
                }
            }
            if (!locked && t >= total - 0.3f && fan != null) { locked = true; if (pl != null) { aim = pl.position - transform.position; aim.z = 0f; } fan.Lock(); }
            t += Time.deltaTime;
            yield return null;
        }
        InWindup = false;
        TellEnd();
        if (!locked && pl != null) { aim = pl.position - transform.position; aim.z = 0f; }
        Vector3 dir = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector3.down;

        // 一歩踏み込みながら、頭の上へ振り上げて → 叩きつける
        float faceS = dir.x < 0f ? -1f : 1f;
        Vector3 start = transform.position;
        float up = 0.2f, down = 0.1f;
        for (t = 0f; t < up + down; t += Time.deltaTime)
        {
            if (Dead) { if (fan != null) fan.Close(); EndSmithPose(parts); busy = false; yield break; }
            float k = t / (up + down);
            transform.position = ClampToView(Vector3.Lerp(start, start + dir * 0.4f, Mathf.SmoothStep(0f, 1f, k)));
            if (posed)
            {
                Bounds b = parts.BodyBounds;
                Vector3 over = new Vector3(b.center.x - faceS * 0.05f, b.center.y + b.extents.y * 1.0f, 0f);
                Vector3 ground = new Vector3(b.center.x + dir.x * 0.5f, b.min.y + 0.1f + Mathf.Max(0f, dir.y) * 0.3f, 0f);
                if (t < up) { float u = Mathf.SmoothStep(0f, 1f, t / up); parts.pinWeaponPos = Vector3.Lerp(RingFront(faceS), over, u); parts.pinWeaponAngle = upright + spin * faceS + 90f * u * faceS; }
                else { float u = (t - up) / down; u *= u; parts.pinWeaponPos = Vector3.Lerp(over, ground, u); parts.pinWeaponAngle = upright + spin * faceS + 90f * faceS; }
                parts.moveOffset = new Vector3(0f, t < up ? 0.03f : -0.05f, 0f);
                parts.moveScale = t < up ? new Vector3(0.97f, 1.04f, 1f) : new Vector3(1.06f, 0.94f, 1f);
                parts.moveTilt = faceS * (t < up ? -4f : 6f);
            }
            yield return null;
        }
        if (fan != null) fan.Close();
        SparkFan(dir, absorbed);

        if (stage3 && !Dead) { yield return StartCoroutine(ThrowRing(parts, ring, posed, upright)); }
        else
        {
            // 輪刃が熱すぎて振れない（湯気。戻りの隙）
            if (enemy.breaker != null) enemy.breaker.MarkRecovery();
            Vector3 rest = ring != null ? ring.transform.position : transform.position;
            float restA = ring != null ? ring.transform.eulerAngles.z : 0f;
            for (t = 0f; t < reforgeCool; t += Time.deltaTime)
            {
                if (Dead) { EndSmithPose(parts); busy = false; yield break; }
                if (posed)
                {
                    parts.pinWeapon = true;
                    parts.pinWeaponPos = rest;
                    parts.pinWeaponAngle = restA;
                    float k = Mathf.Clamp01(t / 0.2f) * (1f - Mathf.Clamp01((t - reforgeCool + 0.25f) / 0.25f));
                    parts.moveOffset = new Vector3(0f, -0.04f * k, 0f);
                    parts.moveScale = new Vector3(1.03f, 0.97f, 1f);
                    parts.moveTilt = faceS * 5f * k;
                    parts.moveHeadAngle = -faceS * 6f * k;   // 熱い輪から顔をそむける
                }
                if (Random.value < 0.35f) SkillParticles.Burst(rest + (Vector3)(Random.insideUnitCircle * 0.2f), SmithSteam, 1, 0.3f, 0.8f, 0.18f, -1.2f);
                yield return null;
            }
        }
        EndSmithPose(parts);
        reforgeTimer = next;
        busy = false;
    }

    // 前へ火花の扇（受けた弾の数だけ遠く・広く）。扇の内側にいればダメージ
    void SparkFan(Vector3 dir, int absorbed)
    {
        float radius = Mathf.Min(fanRadiusMax, fanRadius + fanRadiusPerHit * absorbed);
        float angle = Mathf.Min(fanAngleMax, fanAngle + fanAnglePerHit * absorbed);
        Vector3 o = transform.position;
        float baseDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        StartCoroutine(SparkSpray(o + dir * 0.3f, baseDeg, angle, radius, 18 + 2 * Mathf.Min(absorbed, 10)));
        SkillFx.Burst(o + dir * 0.5f, 0.4f, 1.6f, SmithHeat, 0.3f, SkillFx.Glow);
        CameraShake.Shake(0.12f + 0.01f * Mathf.Min(absorbed, 8), 0.22f);
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.8f, null, 0.05f);
        Transform pl = PlayerTransform;
        if (pl == null || SkillStatus.PlayerHidden || PlayerController.Current == null) return;
        Vector3 to = pl.position - o; to.z = 0f;
        if (to.magnitude <= radius && Vector3.Angle(dir, to) <= angle * 0.5f + 4f)
            SkillEffects.Damage(PlayerController.Current, enemy.BasePower * slamDamageRate);
    }

    // 火花が扇の形に飛び散る（扇の端まで 0.35 秒で届き、薄れて消える）
    IEnumerator SparkSpray(Vector3 o, float baseDeg, float angle, float radius, int n)
    {
        var sparks = new List<(SpriteRenderer sr, Vector3 vel, float life)>();
        for (int i = 0; i < n; i++)
        {
            float a = (baseDeg + Random.Range(-angle * 0.5f, angle * 0.5f)) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float speed = radius / 0.35f * Random.Range(0.75f, 1.05f);
            Color c = i % 3 == 0 ? new Color(1f, 0.45f, 0.2f, 1f) : new Color(1f, 0.85f, 0.45f, 1f);
            SpriteRenderer sr = SkillFx.Make("ReforgeSpark", SkillFx.Square, o, Random.Range(0.07f, 0.12f), c, "Effect", 20);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(sr.transform.localScale.x * 2.2f, sr.transform.localScale.y, 1f);   // 飛ぶ向きに細長く
            sparks.Add((sr, d * speed, Random.Range(0.38f, 0.5f)));
        }
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            foreach (var s in sparks)
            {
                if (s.sr == null) continue;
                s.sr.transform.position += s.vel * Time.deltaTime * Mathf.Max(0.15f, 1f - t / s.life);
                Color c = s.sr.color; c.a = Mathf.Clamp01(1f - t / s.life); s.sr.color = c;
            }
            yield return null;
        }
        foreach (var s in sparks) if (s.sr != null) Destroy(s.sr.gameObject);
    }

    // ━━━ HP 1/3 から：投げ輪 ━━━
    IEnumerator ThrowRing(EnemyPartsVisual parts, SpriteRenderer ring, bool posed, float upright)
    {
        Transform pl = PlayerTransform;
        if (pl == null || ring == null) yield break;
        Vector3 origin = ring.bounds.center;
        Vector3 toP = pl.position - origin; toP.z = 0f;
        if (toP.sqrMagnitude < 0.01f) toP = Vector3.down;
        Vector3 end = origin + toP + toP.normalized * 1.5f;
        GameObject a = new GameObject("ThrowFrom"), b = new GameObject("ThrowTo");
        a.transform.position = origin; b.transform.position = end;
        BossWarnMark line = BossWarnMark.Line(a.transform, b.transform, 0.75f, throwWarn, 0f, 14f);
        TellStart(throwWarn);
        InWindup = true;   // 投げている間は素手で無防備
        float faceS = toP.x < 0f ? -1f : 1f;
        for (float t = 0f; t < throwWarn; t += Time.deltaTime)
        {
            if (Dead) break;
            if (posed)   // 輪を後ろへ引いて構える
            {
                Bounds bb = parts.BodyBounds;
                float k = Mathf.SmoothStep(0f, 1f, t / throwWarn);
                parts.pinWeapon = true;
                parts.pinWeaponPos = Vector3.Lerp(origin, new Vector3(bb.center.x - faceS * 0.3f, bb.center.y, 0f), k);
                parts.pinWeaponAngle = upright + 720f * k * faceS;
                parts.moveActive = true; parts.moveTilt = -faceS * 8f * k; parts.moveOffset = new Vector3(-faceS * 0.04f * k, -0.02f * k, 0f);
            }
            yield return null;
        }
        if (line != null) line.Close();
        TellEnd();
        if (!Dead)
        {
            // 輪刃の写しを転がす（本物は手から消す）
            Vector3 from = ring.bounds.center;
            GameObject g = new GameObject("ThrownRing");
            SpriteRenderer copy = g.AddComponent<SpriteRenderer>();
            copy.sprite = ring.sprite;
            RenderLayers.Set(copy, RenderLayers.GetName(ring));
            copy.sortingOrder = ring.sortingOrder + 5;
            g.transform.position = from;
            g.transform.localScale = ring.transform.lossyScale;
            ring.enabled = false;
            Sound.Play(Sound.MeleeSwing, 0.7f, null, 0.05f);
            bool hit = false;
            for (int leg = 0; leg < 2; leg++)
            {
                hit = false;
                Vector3 p0 = leg == 0 ? from : end, p1 = leg == 0 ? end : from;
                for (float t = 0f; t < throwLeg; t += Time.deltaTime)
                {
                    if (g == null) break;
                    float k = t / throwLeg;
                    float u = leg == 0 ? 1f - (1f - k) * (1f - k) : k * k;
                    if (leg == 1) p1 = ring != null ? ring.transform.position : from;
                    g.transform.position = Vector3.Lerp(p0, p1, u);
                    g.transform.Rotate(0f, 0f, -faceS * 1400f * Time.deltaTime);
                    if (Random.value < 0.6f) SkillParticles.Burst(g.transform.position + Vector3.down * 0.15f, MeleeMotionRunner.Spark, 1, 1.5f, 0.25f, 0.05f, 3f);
                    if (!hit && PlayerTransform != null && !SkillStatus.PlayerHidden && PlayerController.Current != null
                        && Vector2.Distance(PlayerTransform.position, g.transform.position) <= throwHit)
                    {
                        hit = true;
                        SkillEffects.Damage(PlayerController.Current, enemy.BasePower * throwDamageRate);
                        HitEffectManager.PlayClashEffect(g.transform.position);
                    }
                    if (posed)   // 素手：手を前へ伸ばしたまま
                    {
                        Bounds bb = parts.BodyBounds;
                        parts.pinWeapon = true;
                        parts.pinWeaponPos = new Vector3(bb.center.x + faceS * 0.3f, bb.center.y - 0.05f, 0f);
                        parts.moveTilt = faceS * 4f; parts.moveOffset = Vector3.zero;
                    }
                    if (Dead) break;
                    yield return null;
                }
                if (leg == 0 && g != null) Sound.Play(Sound.MeleeSwing, 0.5f, null, 0.05f);
                if (Dead) break;
            }
            if (g != null) Destroy(g);
            if (ring != null)
            {
                ring.enabled = true;
                SkillParticles.Burst(ring.bounds.center, MeleeMotionRunner.Spark, 8, 2.2f, 0.3f, 0.06f, 3f);
                Sound.Play(Sound.MeleeSwing, 0.4f, null, 0.05f);
            }
        }
        InWindup = false;
        Destroy(a); Destroy(b);
        if (enemy.breaker != null) enemy.breaker.MarkRecovery();
        for (float t = 0f; t < 0.4f && !Dead; t += Time.deltaTime) yield return null;
    }

    // ━━━ HP 2/3：もう一度水に入れる（ジュッ）→ すぐ焼き入れ ━━━
    IEnumerator Requench()
    {
        busy = true;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        SpriteRenderer ring = visual != null ? visual.GetHeldWeaponRenderer(0) : null;
        bool posed = parts != null && parts.enabled && ring != null;
        float upright = ring != null ? EnemyPartsVisual.WeaponAngleFor(ring, 90f) : 0f;
        float face = FaceToPlayer();
        Vector3 start = ring != null ? ring.transform.position : transform.position;
        bool hissed = false;
        for (float t = 0f; t < 0.95f; t += Time.deltaTime)
        {
            if (Dead) break;
            Bounds b = posed ? parts.BodyBounds : new Bounds(transform.position, Vector3.one);
            Vector3 water = new Vector3(b.center.x + face * 0.45f, b.min.y + 0.02f, 0f);
            Vector3 dip = water + Vector3.up * 0.15f;
            if (posed)
            {
                parts.pinWeapon = true;
                float k = t < 0.25f ? Mathf.SmoothStep(0f, 1f, t / 0.25f) : t < 0.7f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.25f);
                parts.pinWeaponPos = Vector3.Lerp(start, dip, k);
                parts.pinWeaponAngle = upright;
                parts.moveActive = true;
                parts.moveOffset = new Vector3(face * 0.02f * k, -0.05f * k, 0f);
                parts.moveScale = new Vector3(1f + 0.04f * k, 1f - 0.05f * k, 1f);
                parts.moveTilt = face * 6f * k;
            }
            if (!hissed && t >= 0.25f)
            {
                hissed = true;
                Sound.PlayFirst("quench_hiss", Sound.EnemySkill, 0.9f, null, 0.05f);
                SkillParticles.Burst(water + Vector3.up * 0.1f, SmithSteam, 8, 1.2f, 0.8f, 0.14f, -1.4f);
                SkillParticles.Burst(water, SmithWater, 10, 2f, 0.4f, 0.05f, 6f);
                SkillFx.Burst(water, 0.3f, 1.4f, SmithWater, 0.4f, SkillFx.Ring, "Shadow", 4);
                CameraShake.Shake(0.08f, 0.15f);
            }
            if (hissed && Random.value < 0.4f) SkillParticles.Burst(water + new Vector3(Random.Range(-0.25f, 0.25f), 0.1f, 0f), SmithSteam, 1, 0.4f, 0.8f, 0.13f, -1.3f);
            yield return null;
        }
        EndSmithPose(parts);
        // すぐ焼き入れを使う
        EnemySkillController sc = GetComponent<EnemySkillController>();
        if (sc != null)
            foreach (EnemySkillSlot slot in sc.skillSlots)
                if (slot != null && slot.triggerType == SkillTriggerType.Cooldown) { slot.cooldownTimer = slot.GetCooldown(); slot.readyToCast = true; slot.waitTimer = 0f; }
        reforgeTimer = Mathf.Min(reforgeTimer, 2.5f);
        busy = false;
    }
}
