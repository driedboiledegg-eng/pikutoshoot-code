using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章のボスの動き（2026-11-15。BossMovement の続き。値は BossMoves が名前で入れる）
//
//   Skirmisher（浅瀬の弓長）：
//     ・遠めの間合いを保って横に歩きながら撃つ（Hold は BossMovement と同じ）
//     ・近づかれた／HP を leapHpStep ぶん削られた → 大きく横へ跳んで位置を変え、着地してすぐ重い矢を 1 本。
//       着地の後 leapRecover 秒は動かない（ここが叩く隙）。HP 半分で跳ぶ間隔が短くなる
//   Shelter（樹の巫女）★ 2026-11-16 作り直し（前は守り人の後ろに隠れて、魔導書の射程の外に居た）：
//     ・魔導書の射程の内側（holdRange）まで出て来て、そこでゆっくり左右にゆらゆら動きながら撃つ
//       （swayWidth の幅を swayPeriod 秒で 1 往復）。守り人が倒れても同じ
//   Bulwark（守り人）★ 2026-11-16 作り直し（近接と中距離を繰り返す）：
//     ・ふだんは巫女の前あたり（巫女からプレイヤーの方へ guardFront）に居る＝中距離。
//       巫女にぴったり付いては動かない：自分の立ち位置を決めて立ち、巫女の前から guardLoose より外れた時か、
//       guardRepick 秒ごとに、少しずれた所へ歩いて立ち直す（前に居ることを意識しているくらい）
//     ・slamInterval ごとに、ためて → ぐっと踏み込んで（slamDashSpeed）薙ぎ払う → slamStagger 秒ふらつく（叩く隙）
//       → すっと巫女の前へ戻る（slamReturnSpeed）。ための間にすくませると取りやめる
//     ・巫女が倒れると怒る（歩きと踏み込みが速くなり、赤い光をまとう）
//   Phantom（エルフの王子の分身）：
//     ・遠めの間合いを保って横に歩き、blinkInterval ごとに光になって消え、別の場所に現れてすぐ撃つ。
//       現れる所には先に光の柱が立つ。消えている間（blinkGone 秒）は攻撃が当たらない
//     ・HP が blinkFastHp を切ると、消える間隔が短くなる
//   Foreman（鉱山の親方）★ 2026-12-23（docs/BOSS_ACTS_PLAN.md 3 章）：
//     ・横歩きはせず、どっしり歩いて holdRange まで詰める（一歩ごとに土ぼこり）
//     ・slamInterval ごとに「地割り」：破城棍を背中へ担いで沈む（赤熱・小石が浮く。ここが崩しの開き）→ 一歩踏み込んで叩きつける
//       → 棍が刺さって slamStagger 秒抜けない（揺すって引き抜く。ここが戻りの隙）。守り人の Slam を使う
//     ・HP 1/3 から「崩れる天井」：叩きつけるたび、プレイヤーの近くに赤い印 → 天井から岩が 1 つ落ちる（気絶なしの小ダメージ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public partial class BossMovement
{
    [Header("=== 跳んで位置を変える（Skirmisher）===")]
    [Tooltip("プレイヤーがこの距離より近いと跳ぶ")]
    public float leapNear = 2.6f;
    [Tooltip("前に跳んでから、HP をこの割合だけ削られると跳ぶ")]
    public float leapHpStep = 0.06f;
    [Tooltip("跳んでから次に跳べるまで（秒）")]
    public float leapCooldown = 4f;
    [Tooltip("横へ跳ぶ距離")]
    public float leapSide = 3f;
    [Tooltip("★ 2026-12-15 跳んだ先の、自機からのいちばん遠い距離")]
    public float leapMaxDist = 4.4f;
    [Tooltip("跳んでいる時間（秒）")]
    public float leapSeconds = 0.4f;
    [Tooltip("着地の後、動かない時間（秒）")]
    public float leapRecover = 0.7f;

    [Header("=== 消えて現れる（Phantom）===")]
    public float blinkInterval = 6f;
    [Tooltip("現れる所に光の柱を出してから消えるまで（秒）")]
    public float blinkWarn = 0.7f;
    [Tooltip("消えている時間（秒。攻撃が当たらない）")]
    public float blinkGone = 0.5f;
    [Tooltip("現れる所の、プレイヤーからの距離")]
    public float blinkRadius = 3.6f;
    [Tooltip("この HP 割合を切ると、消える間隔が短くなる")]
    public float blinkFastHp = 0.75f;
    public float blinkFastRate = 0.6f;

    [Header("=== 2 人組（Shelter・Bulwark）===")]
    [Tooltip("相棒の名前（Prefab の名前）")]
    public string partnerName = "";
    [Tooltip("相棒の後ろに、この距離だけ離れて隠れる（Shelter）")]
    public float shelterBehind = 1.6f;
    [Tooltip("左右にゆらゆら動く幅（片側）と、1 往復の秒数（Shelter）")]
    public float swayWidth = 1.1f;
    public float swayPeriod = 6f;
    [Tooltip("相棒の前に立つ距離（相棒からプレイヤーの方へ。Bulwark）")]
    public float guardFront = 1.3f;
    [Tooltip("踏み込む速さ・戻る速さ（1 秒に進む距離。Bulwark）")]
    public float slamDashSpeed = 8f;
    public float slamReturnSpeed = 5.5f;
    [Tooltip("巫女の前からこの距離まで外れても動かない／立ち位置を決め直す間隔（秒）／立ち位置のずれ（横・前後）")]
    public float guardLoose = 1.3f;
    public Vector2 guardRepick = new Vector2(2.2f, 3.8f);
    public Vector2 guardJitter = new Vector2(0.7f, 0.35f);
    [Tooltip("踏み込んで薙ぎ払う間隔（秒。Bulwark）")]
    public float slamInterval = 6f;
    public float slamWindup = 0.9f;
    public float slamSpeedMul = 3f;
    public float slamDamageRate = 1.6f;
    [Tooltip("薙ぎ払った後、ふらついて動かない時間（秒）")]
    public float slamStagger = 1.2f;
    [Tooltip("相棒が倒れた後の、歩く速さの倍率と踏み込みの間隔の倍率")]
    public float enrageSpeed = 1.35f;
    public float enrageIntervalRate = 0.6f;

    bool elfReady;
    float leapTimer, leapHp, blinkTimer, slamTimer;
    EnemyController partner;
    bool partnerSeen, enraged, alone;
    float swayTime;
    Vector3 guardPost; bool guardPostSet; float guardTimer;

    // true を返したら、このフレームの動きはここで済んだ。false なら BossMovement の Hold が続きを動かす
    bool ElfTick(Vector3 target)
    {
        if (pattern != Pattern.Skirmisher && pattern != Pattern.Shelter && pattern != Pattern.Bulwark && pattern != Pattern.Phantom && pattern != Pattern.Foreman && pattern != Pattern.Smith && pattern != Pattern.Sentinel && pattern != Pattern.King) return false;
        if (!elfReady)
        {
            elfReady = true;
            leapTimer = leapCooldown * 0.5f;
            leapHp = enemy.HPRatio;
            blinkTimer = blinkInterval * 0.7f;
            slamTimer = slamInterval * 0.6f;
        }
        float dt = Time.deltaTime;
        Vector3 to = target - transform.position; to.z = 0f;
        float dist = to.magnitude;

        switch (pattern)
        {
            case Pattern.Skirmisher:
                leapTimer -= dt;
                if (leapTimer <= 0f && (dist < leapNear || leapHp - enemy.HPRatio >= leapHpStep)) { StartCoroutine(Leap()); return true; }
                return false;

            case Pattern.Foreman:   // ★ 2026-12-23 鉱山の親方：どっしり詰め寄り、時々地割り
            {
                slamTimer -= dt;
                if (slamTimer <= 0f && dist <= holdRange + 2.5f) { StartCoroutine(Slam()); return true; }
                Vector3 dir = dist > 0.001f ? to / dist : Vector3.down;
                float speed = enemy.MoveSpeedNow * (phase2 ? 1.2f : 1f);
                Vector3 pos = transform.position;
                bool walking = false;
                if (dist > holdRange + holdSlack) { pos += dir * speed * dt; walking = true; }
                else if (dist < holdRange - holdSlack - 0.6f) { pos -= dir * speed * 0.5f * dt; walking = true; }
                transform.position = ClampToView(pos);
                if (walking) { stepTimer -= dt; if (stepTimer <= 0f) { stepTimer = 0.42f; ForemanStep(); } }
                return true;
            }

            case Pattern.Smith: return SmithTick(target, to, dist, dt);   // ★ 2026-12-23 鍛冶の名工（BossMovementSmith.cs）
            case Pattern.Sentinel: return SentinelTick(target, to, dist, dt);   // ★ 2026-12-23 からくりの番兵（BossMovementSentinel.cs）
            case Pattern.King: return KingTick(target, to, dist, dt);   // ★ 2026-12-23 ドワーフの王（BossMovementKing.cs）

            case Pattern.Phantom:
                blinkTimer -= dt;
                if (blinkTimer <= 0f) { StartCoroutine(Blink()); return true; }
                return false;

            case Pattern.Shelter:
            {
                EnemyController p = Partner();
                if (p == null && partnerSeen && !alone) { alone = true; if (visual != null) visual.Flash(0.2f); }
                // 射程の内側（holdRange。Start で武器の射程に収めてある）まで出て、そこで左右にゆらゆら動く
                Vector3 dir = dist > 0.001f ? to / dist : Vector3.down;
                Vector3 pos = transform.position;
                float speed = enemy.MoveSpeedNow;
                if (dist > holdRange + holdSlack) pos += dir * speed * 2.2f * dt;          // 射程の外に居る間は早足で入る
                else if (dist < holdRange - holdSlack) pos -= dir * speed * 0.8f * dt;
                if (dist <= holdRange + holdSlack + 0.6f && swayPeriod > 0.1f)
                {
                    swayTime += dt;
                    float w = Mathf.PI * 2f / swayPeriod;
                    Vector3 side = new Vector3(-dir.y, dir.x, 0f);
                    pos += side * (swayWidth * w * Mathf.Cos(swayTime * w)) * dt;   // 位置が sin で揺れる速さ
                }
                Vector3 clamped = ClampToView(pos);
                if ((clamped - pos).sqrMagnitude > 0.0001f) swayTime += swayPeriod * 0.5f * dt * 4f;   // 端に当たったら、早めに折り返す
                transform.position = clamped;
                return true;
            }

            case Pattern.Bulwark:
            {
                EnemyController p = Partner();
                if (p == null && partnerSeen && !enraged)
                {
                    // 巫女が倒れた：怒る
                    enraged = true;
                    enemy.moveSpeed *= enrageSpeed;
                    if (enrageAura.a > 0.01f) phase2Aura = enrageAura;   // ★ 2026-12-19 2/3 の構え直しで光をまとっていても、怒ると赤に変わる
                    slamTimer = Mathf.Min(slamTimer, 1.5f);
                    phase2 = true;
                    StartCoroutine(Phase2Act());
                    return true;
                }
                slamTimer -= dt;
                if (slamTimer <= 0f && dist <= holdRange + 3f) { StartCoroutine(Slam()); return true; }
                if (p != null)
                {
                    // 巫女の前あたりに居る。ぴったり付いては動かず、外れすぎた時と時々だけ立ち直す
                    Vector3 spot = GuardSpot(p, target);
                    guardTimer -= dt;
                    if (!guardPostSet || guardTimer <= 0f || (guardPost - spot).magnitude > guardLoose) PickGuardPost(p, target);
                    StepToward(guardPost, Mathf.Max(enemy.MoveSpeedNow * 1.8f, 1.0f) * dt);
                    return true;
                }
                // 巫女が居ない：プレイヤーへ詰める
                Vector3 line = -to;
                if (line.sqrMagnitude < 0.0001f) line = Vector3.up;
                float want = Mathf.Max(holdRange, dist - enemy.MoveSpeedNow * dt);
                StepToward(ClampToView(target + line.normalized * want), enemy.MoveSpeedNow * 1.25f * dt);
                return true;
            }
        }
        return false;
    }

    // 守り人が立つ所：巫女からプレイヤーの方へ guardFront（プレイヤーに近すぎる時は 1.5 まで）
    Vector3 GuardSpot(EnemyController maiden, Vector3 target)
    {
        Vector3 m = maiden.transform.position;
        Vector3 d = target - m; d.z = 0f;
        float len = d.magnitude;
        if (len < 0.001f) return m;
        return ClampToView(m + d / len * Mathf.Min(guardFront, Mathf.Max(0f, len - 1.5f)));
    }

    // 守り人の立ち位置を決め直す：巫女の前から、横・前後に少しずれた所
    void PickGuardPost(EnemyController maiden, Vector3 target)
    {
        Vector3 spot = GuardSpot(maiden, target);
        Vector3 d = target - maiden.transform.position; d.z = 0f;
        Vector3 fwd = d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.down;
        Vector3 side = new Vector3(-fwd.y, fwd.x, 0f);
        Vector3 post = spot + side * Random.Range(-guardJitter.x, guardJitter.x) + fwd * Random.Range(-guardJitter.y, guardJitter.y);
        if ((post - target).magnitude < 1.5f) post = spot;   // プレイヤーに近すぎる所には立たない
        guardPost = ClampToView(post);
        guardPostSet = true;
        guardTimer = Random.Range(guardRepick.x, guardRepick.y);
    }

    void StepToward(Vector3 dest, float maxStep)
    {
        Vector3 d = dest - transform.position; d.z = 0f;
        float m = d.magnitude;
        if (m < 0.02f) return;
        transform.position += d / m * Mathf.Min(m, maxStep);
    }

    // 相棒（生きている間だけ返す）。一度見つけた後に居なくなったら、もう探さない
    // ★ 2026-12-15 楔の結界・払いの護衛が見る：相方（巫女⇔守り人）と、踏み込み・ふらつきの最中か
    public EnemyController PartnerNow => Partner();
    public bool Busy => busy;

    EnemyController Partner()
    {
        if (partner != null) return partner.IsDeadNow ? null : partner;
        if (partnerSeen || string.IsNullOrEmpty(partnerName)) return null;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e == enemy || e.IsDeadNow) continue;
            if (e.gameObject.name.Replace("(Clone)", "").Trim() != partnerName) continue;
            partner = e; partnerSeen = true;
            return partner;
        }
        return null;
    }

    bool StunnedNow => enemy.Status != null && enemy.Status.Stunned;

    void FireNow()
    {
        if (weapons == null) return;
        foreach (EnemyWeapon w in weapons)
            if (w != null && w.AllOutFire()) return;
    }

    // ★ 2026-12-25 渡らずの縄が張られている間の、狙いすました重い矢 1 本（立ったまま引き絞って放つ。予告の線・すくませると撃たない）
    public bool AimedShot(float aim = 0.7f)
    {
        if (busy || Dead || StunnedNow || PlayerTransform == null) return false;
        StartCoroutine(AimedShotRoutine(aim));
        return true;
    }
    IEnumerator AimedShotRoutine(float aim)
    {
        busy = true; InWindup = true;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        BossWarnMark line = BossWarnMark.Line(transform, PlayerTransform, 0.5f, aim, 0.6f, 12f);
        TellStart(aim); Sound.Play(Sound.EnemyWindup, 0.5f, null, 0.1f);
        bool stopped = false;
        for (float t = 0f; t < aim && !stopped; t += Time.deltaTime)
        {
            stopped = Dead || StunnedNow;
            if (parts != null) parts.moveBowPull = Mathf.Clamp01(t / (aim * 0.75f));
            if (!stopped) yield return null;
        }
        if (line != null) line.Close();
        TellEnd();
        if (!stopped) { FireNow(); CameraShake.Shake(0.05f, 0.1f); }
        if (parts != null) parts.moveBowPull = -1f;
        InWindup = false; busy = false;
    }

    // ━━━ 浅瀬の弓長：横へ跳ぶ ━━━
    // ★ 2026-12-15 体の動き（docs/BOSS_ACTS_PLAN.md）：身を沈める → 体をひねって大きく横へ跳ぶ（空中で矢をつがえて引き始める）
    //   → 片膝をついて着地し少し滑る（水しぶき・土煙）→ その姿勢で重い矢を放つ → 片膝のまま弓を下ろし、肩で息をする（ここが叩く隙）→ 立ち上がる
    IEnumerator Leap()
    {
        busy = true;
        Color water = new Color(0.55f, 0.9f, 1f, 0.6f);
        Transform pl = PlayerTransform;
        Vector3 from = transform.position;
        Vector3 dir = pl != null ? pl.position - from : Vector3.down; dir.z = 0f;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.down;
        Vector3 side = new Vector3(-dir.y, dir.x, 0f);
        // 広く空いている方へ（同じくらいなら、どちらか）
        Vector3 a = ClampToView(from + side * leapSide - dir * 0.3f);   // ★ 2026-12-15 後ろへ下がるのを 0.8 → 0.3
        Vector3 b = ClampToView(from - side * leapSide - dir * 0.3f);
        float da = (a - from).sqrMagnitude, db = (b - from).sqrMagnitude;
        Vector3 dest = Mathf.Abs(da - db) < 0.5f ? (Random.value < 0.5f ? a : b) : (da > db ? a : b);
        // ★ 2026-12-15 跳んだ先が遠すぎて幻猪の突進などが届かなかった（実機）：自機から leapMaxDist より外へは跳ばない
        if (pl != null)
        {
            Vector3 off = dest - pl.position; off.z = 0f;
            if (off.magnitude > leapMaxDist) dest = ClampToView(pl.position + off.normalized * leapMaxDist);
        }
        float travel = Mathf.Sign((dest - from).x + 0.0001f);
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.moveActive = true;
        void Pose(float y, float sx, float sy, float tilt)
        {
            if (parts == null) return;
            parts.moveOffset = new Vector3(0f, y, 0f);
            parts.moveScale = new Vector3(sx, sy, 1f);
            parts.moveTilt = tilt;
        }
        void Pull(float q) { if (parts != null) parts.moveBowPull = q; }   // 弓の引き（コードで描く弓長が、片膝で引く）
        void EndPose() { if (parts != null) { parts.moveBowPull = -1f; parts.moveActive = false; parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; parts.moveTilt = 0f; } }

        // 身を沈める（0.1 秒。コードで描く弓長は、沈むのが見えるように 0.24 秒）
        bool drawn = CodeFigureView.For(enemy) != null;
        float sink = drawn ? 0.24f : 0.1f;
        Sound.Play(Sound.EnemyWindup, 0.6f, null, 0.1f);
        float t = 0f;
        while (t < sink)
        {
            if (Dead) { EndPose(); InWindup = false; busy = false; yield break; }
            t += Time.deltaTime;
            float k = Mathf.Min(1f, t / sink);
            Pose(-0.05f * k, 1f + 0.06f * k, 1f - 0.1f * k, 0f);
            yield return null;
        }
        // ★ 2026-12-20 重い矢は跳ぶ前に放たず、着地してから構えを見せて撃つ（前は跳び始めに予告なしで放っていた。案 E）
        if (drawn) { BoundaryCircleFx.Leave(transform); WaterFx.Spawn(WaterFx.Kind.Leap, FeetAt()); Sound.Play(Sound.MeleeSwing, 0.4f, null, 0.05f); }
        else
        {
            SkillFx.Burst(from, 0.4f, 1.6f, water, 0.3f, SkillFx.Ring);
            SkillParticles.Burst(from, water, 8, 2.2f, 0.4f, 0.06f, 1.5f);
        }
        SpriteRenderer body = visual != null && CodeFigureView.For(enemy) == null ? visual.MainBody : null;   // ★ 2026-12-24 コードで描く試しでは、元の絵の残像を出さない
        t = 0f; float ghost = 0f;
        while (t < leapSeconds)
        {
            if (Dead) { EndPose(); InWindup = false; busy = false; yield break; }
            if (StunnedNow) break;   // すくんだら、その場に落ちる
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / leapSeconds);
            transform.position = Vector3.Lerp(from, dest, k * k * (3f - 2f * k));
            float arc = Mathf.Sin(Mathf.PI * k);
            Pose(0.5f * arc, 1f - 0.04f * arc, 1f + 0.08f * arc, -travel * 22f * arc);   // 体をひねって、跳ぶ方へ傾く
            ghost -= Time.deltaTime;
            if (ghost <= 0f && body != null) { ghost = 0.06f; SkillFx.Afterimage(body, 0.4f, 0.22f, water); }
            yield return null;
        }
        // 片膝をついて着地し、少し滑る（水しぶき・土煙）
        Vector3 land = transform.position;
        if (drawn) { WaterFx.Spawn(WaterFx.Kind.Land, FeetAt()); StartCoroutine(FallingFeather(land + new Vector3(-travel * 0.5f, 1.9f, 0f), -travel)); }
        else
        {
            SkillFx.Burst(land, 0.3f, 1.5f, water, 0.3f, SkillFx.Ring);
            SkillParticles.Burst(land, water, 12, 2.6f, 0.45f, 0.07f, 2f);
            SkillParticles.Burst(land + new Vector3(-travel * 0.15f, 0f, 0f), new Color(0.72f, 0.62f, 0.45f, 0.8f), 6, 1.6f, 0.4f, 0.08f, 0.5f);
        }
        CameraShake.Shake(0.05f, 0.1f);
        if (visual != null && !drawn) visual.Flash(0.1f);
        Vector3 slide = ClampToView(land + new Vector3(travel * 0.35f, 0f, 0f));
        t = 0f;
        const float Aim = 0.6f;   // 片膝のまま狙って放つまで。★ 2026-12-20 0.45 → 0.6、構えの間は予告の線と赤い縁（崩しの開き）
        BossWarnMark aimLine = StunnedNow ? null : BossWarnMark.Line(transform, PlayerTransform, 0.5f, Aim, 0.6f, 12f);
        if (aimLine != null) { TellStart(Aim); InWindup = true; Sound.Play(Sound.EnemyWindup, 0.5f, null, 0.1f); }
        while (t < Aim)
        {
            if (Dead) { if (aimLine != null) aimLine.Close(); TellEnd(); EndPose(); InWindup = false; busy = false; yield break; }
            if (StunnedNow && aimLine != null) { aimLine.Close(); aimLine = null; TellEnd(); }   // 構えの間にすくませると撃たない
            t += Time.deltaTime;
            float s2 = Mathf.Clamp01(t / 0.2f);
            transform.position = Vector3.Lerp(land, slide, 1f - (1f - s2) * (1f - s2));
            float squash = Mathf.Exp(-t * 14f);
            Pose(-0.07f, 1.05f + 0.06f * squash, 0.86f - 0.08f * squash, travel * 6f * squash);
            Pull(aimLine != null ? Mathf.Clamp01(t / (Aim * 0.75f)) : 0f);
            if (!drawn && s2 < 1f && Time.frameCount % 3 == 0) SkillParticles.Burst(transform.position, water, 2, 1.2f, 0.3f, 0.05f, 1f);
            yield return null;
        }
        if (aimLine != null) { aimLine.Close(); TellEnd(); if (!StunnedNow && !Dead) { FireNow(); CameraShake.Shake(0.04f, 0.08f); } }
        Pull(0f);
        InWindup = false;
        // ★ 2026-12-19 HP 1/3 から：二の矢。片膝のまま短く構え直して、重い矢をもう 1 本（構えの間も崩しの開き）
        if (stage3 && !StunnedNow)
        {
            InWindup = true;
            SkillFx.Burst(transform.position + Vector3.up * 0.35f, 1.2f, 0.25f, new Color(0.6f, 0.95f, 1f, 0.7f), 0.3f, SkillFx.Glow);
            Sound.Play(Sound.EnemyWindup, 0.5f, null, 0.1f);
            const float Aim2 = 0.4f;   // ★ 2026-12-20 0.32 → 0.4・予告の線
            BossWarnMark aim2 = BossWarnMark.Line(transform, PlayerTransform, 0.5f, Aim2, 0.6f, 12f);
            TellStart(Aim2);
            for (t = 0f; t < Aim2; t += Time.deltaTime)
            {
                if (Dead) { if (aim2 != null) aim2.Close(); TellEnd(); EndPose(); InWindup = false; busy = false; yield break; }
                if (StunnedNow) break;
                Pose(-0.07f, 1.05f, 0.86f + Mathf.Sin(t * 40f) * 0.01f, 0f);
                Pull(Mathf.Clamp01(t / (Aim2 * 0.75f)));
                yield return null;
            }
            if (aim2 != null) aim2.Close(); TellEnd();
            if (!StunnedNow && !Dead) { FireNow(); CameraShake.Shake(0.04f, 0.08f); }
            Pull(0f);
        }
        // 隙：片膝のまま弓を下ろし、肩で息をする（★ 2026-12-19 ここが崩しの開き）
        InWindup = true;
        t = 0f;
        while (t < leapRecover)
        {
            if (Dead) { EndPose(); InWindup = false; busy = false; yield break; }
            t += Time.deltaTime;
            float up = Mathf.Clamp01((t - (leapRecover - 0.15f)) / 0.15f);   // 最後の 0.15 秒で立ち上がる
            float breath = Mathf.Sin(t * 9f) * 0.025f * (1f - up);
            Pose(Mathf.Lerp(-0.07f, 0f, up), Mathf.Lerp(1.05f, 1f, up), Mathf.Lerp(0.86f, 1f, up) + breath, 0f);
            yield return null;
        }
        EndPose();
        InWindup = false;
        leapTimer = leapCooldown * (phase2 ? phase2IntervalRate : 1f);
        leapHp = enemy.HPRatio;
        busy = false;
    }

    // 足元（描いた体の地面の高さ）
    Vector3 FeetAt()
    {
        CodeFigureView v = CodeFigureView.For(enemy);
        return v != null ? v.Feet : transform.position;
    }

    // 跳んだ後に、遅れて落ちてくる羽根 1 枚
    IEnumerator FallingFeather(Vector3 at, float side)
    {
        SpriteRenderer f = SkillFx.Make("LeapFeather", PixelSpark.Feather(Random.Range(0, 3)), at, 1f, new Color(0.95f, 0.88f, 0.78f, 1f), "Effect", 45);
        f.transform.localScale = Vector3.one * 1.4f;
        const float Len = 1.5f;
        for (float t = 0f; t < Len && f != null; t += Time.deltaTime)
        {
            float k = t / Len;
            f.transform.position = at + new Vector3(side * 0.35f * k + Mathf.Sin(t * 5f) * 0.18f, -1.8f * k, 0f);
            f.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Cos(t * 5f) * 50f + side * 40f);
            f.color = new Color(0.95f, 0.88f, 0.78f, Mathf.Clamp01((1f - k) * 4f));
            yield return null;
        }
        if (f != null) Destroy(f.gameObject);
    }

    // ━━━ 浅瀬の弓長（コードで描く姿）：構え直し（HP 2/3・1/3）━━━
    //   ただ 1 人通した人の布（金茶）を握って、うつむく → 顔を上げて弓を張り直す。葉の留め具と弓の節が、倒れるまで光ったままになる
    IEnumerator Regrip(CodeFigureView figure)
    {
        const float Hold = 0.6f, Total = 1.15f;
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        if (parts != null) { parts.moveActive = true; parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; }
        SlowMotion.Request(this, 0.45f);
        Sound.Play(Sound.EnemyWindup, 0.7f);
        bool rose = false;
        for (float t = 0f; t < Total && !Dead; t += Time.unscaledDeltaTime)
        {
            figure.grip = t < Hold ? t : 1f + t - Hold;
            if (t >= Hold && !rose)
            {
                rose = true; figure.awake = true;
                SlowMotion.Release(this);
                WaterFx.Spawn(WaterFx.Kind.Calm, FeetAt());
                Sound.Play(Sound.EnemySkill, 0.9f);
                CameraShake.Shake(0.1f, 0.2f);
            }
            yield return null;
        }
        SlowMotion.Release(this);
        figure.grip = -1f;
        if (parts != null) parts.moveActive = false;
        busy = false;
    }

    // ━━━ エルフの王子の分身：消えて現れる ━━━
    IEnumerator Blink()
    {
        busy = true;
        Color gold = new Color(1f, 0.92f, 0.55f, 0.6f);
        Transform pl = PlayerTransform;
        Vector3 from = transform.position;
        Vector3 center = pl != null ? pl.position : from + Vector3.down * blinkRadius;
        Vector3 cur = from - center; cur.z = 0f;
        float curAngle = Mathf.Atan2(cur.y, cur.x) * Mathf.Rad2Deg;
        Vector3 dest = from;
        for (int i = 0; i < 10; i++)
        {
            float ang = Random.Range(20f, 160f);   // プレイヤーの横〜斜め上
            if (Mathf.Abs(Mathf.DeltaAngle(ang, curAngle)) < 50f && i < 9) continue;
            Vector3 c = ClampToView(center + new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f) * blinkRadius, 0.9f);
            dest = c;
            if ((c - center).magnitude >= 2.2f) break;
        }

        // 予告：現れる所に光の柱
        SpriteRenderer pillar = SkillFx.Make("BlinkPillar", SkillFx.Glow, dest + Vector3.up * 1.3f, 1f, gold);
        Vector3 ps = pillar != null ? pillar.transform.localScale : Vector3.one;
        if (pillar != null) pillar.transform.localScale = new Vector3(ps.x * 0.55f, ps.y * 3.4f, 1f);
        float warn = blinkChained ? blinkWarn * 0.6f : blinkWarn;
        // ★ 2026-12-20 現れる所の予告を赤い輪に（前は小さな金の輪。案 E）。柱の光は金のまま
        warn = Mathf.Max(warn, blinkChained ? 0.55f : 0.9f);
        SkillRangeMark appearRing = SkillRangeMark.SpawnWarn(dest, 0.9f, BossWarnMark.Red, warn, null);
        Sound.Play(Sound.EnemyWindup, 0.6f, null, 0.1f);
        float t = 0f;
        while (t < warn)
        {
            if (Dead) { if (pillar != null) Destroy(pillar.gameObject); if (appearRing != null) appearRing.Close(); InWindup = false; busy = false; yield break; }
            t += Time.deltaTime;
            if (pillar != null) pillar.color = SkillFx.A(gold, 0.35f + 0.3f * Mathf.Abs(Mathf.Sin(t * 14f)));
            yield return null;
        }

        if (appearRing != null) appearRing.Close();
        // 光になって消える（この間は当たらない）
        SkillFx.Burst(from + Vector3.up * 0.3f, 1.2f, 0.2f, gold, 0.25f, SkillFx.Glow);
        // ★ 2026-12-15 体が金色の光の粒になってほどけ、上へ昇って消える → 柱の所に粒が集まって姿になる（開発者「a」）
        EnemyPartsVisual pv = GetComponent<EnemyPartsVisual>();
        Bounds bb = pv != null && pv.enabled ? pv.BodyBounds : new Bounds(from + Vector3.up * 0.3f, new Vector3(0.6f, 1f, 0f));
        Color mote = new Color(1f, 0.9f, 0.55f, 1f);
        for (int i = 0; i < 3; i++)
            SkillParticles.Burst(new Vector3(bb.center.x, Mathf.Lerp(bb.min.y, bb.max.y, (i + 0.5f) / 3f), 0f), mote, 10, 1.1f, 0.9f, 0.07f, -1.6f);
        SkillParticles.Gather(dest + Vector3.up * bb.extents.y, mote, 0.8f, blinkGone);
        List<Renderer> hidden = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            if (r != null && r.enabled) { r.enabled = false; hidden.Add(r); }
        enemy.untouchableUntil = Time.time + blinkGone + 0.05f;
        if (weapons != null)
            foreach (EnemyWeapon w in weapons)
                if (w != null) w.DelayAttack(blinkGone);
        t = 0f;
        while (t < blinkGone) { t += Time.deltaTime; yield return null; }

        transform.position = dest;
        foreach (Renderer r in hidden) if (r != null) r.enabled = true;
        if (pillar != null) Destroy(pillar.gameObject);
        SkillFx.Burst(dest + Vector3.up * 0.3f, 0.3f, 1.8f, gold, 0.3f, SkillFx.Ring);
        if (visual != null) visual.Flash(0.15f);
        // ★ 2026-12-20 現れてすぐは撃たず、0.35 秒構えて予告の線を見せてから撃つ（構えの間も崩しの開き。案 E）
        const float BlinkAim = 0.35f;
        if (!Dead && !StunnedNow)
        {
            InWindup = true;
            BossWarnMark aimLine = BossWarnMark.Line(transform, PlayerTransform, 0.5f, BlinkAim, 0.6f, 12f);
            TellStart(BlinkAim);
            for (t = 0f; t < BlinkAim; t += Time.deltaTime)
            {
                if (Dead || StunnedNow) break;
                yield return null;
            }
            if (aimLine != null) aimLine.Close(); TellEnd();
            if (!Dead && !StunnedNow) FireNow();
        }

        // ★ 2026-12-19 現れた直後 0.6 秒は撃った後の構え（崩しの開き）
        InWindup = true;
        t = 0f;
        while (t < 0.6f)
        {
            if (Dead) { InWindup = false; busy = false; yield break; }
            t += Time.deltaTime;
            yield return null;
        }
        InWindup = false;
        // ★ 2026-12-19 HP 1/3 から：二連の閃き。すぐもう一度消えて、別の所に現れて撃つ（予告は短め）
        if (stage3 && !blinkChained && !Dead && !StunnedNow)
        {
            blinkChained = true;
            StartCoroutine(Blink());
            yield break;
        }
        blinkChained = false;
        blinkTimer = blinkInterval * (phase2 || enemy.HPRatio <= blinkFastHp ? blinkFastRate : 1f);
        strafeDir = Random.value < 0.5f ? -1f : 1f;
        busy = false;
    }

    // ━━━ 守り人：ためて踏み込み、薙ぎ払う ━━━
    bool pulledOut, blinkChained;
    float stepTimer;
    bool Foreman => pattern == Pattern.Foreman;
    static readonly Color ForemanDust = new Color(0.62f, 0.53f, 0.42f, 0.8f);
    static readonly Color ForemanHeat = new Color(1f, 0.42f, 0.18f, 0.9f);
    static readonly Color ForemanRock = new Color(0.45f, 0.36f, 0.28f, 0.95f);

    // ★ 2026-12-23 親方の重い一歩：足元に土ぼこり
    void ForemanStep()
    {
        Vector3 feet = transform.position + Vector3.down * 0.3f;
        EnemyPartsVisual p = GetComponent<EnemyPartsVisual>();
        if (p != null && p.enabled) { Bounds b = p.BodyBounds; feet = new Vector3(b.center.x, b.min.y + 0.03f, 0f); }
        SkillParticles.Burst(feet, ForemanDust, 4, 0.7f, 0.4f, 0.08f, -0.3f);
    }

    // ★ 2026-12-23 HP 1/3 から：崩れる天井。プレイヤーの近くに赤い印 → 小石がこぼれる → 岩が落ちる
    IEnumerator CeilingRock()
    {
        Transform pl = PlayerTransform;
        if (pl == null) yield break;
        const float r = 0.6f, warn = 0.9f, drop = 0.22f;
        Vector3 at = pl.position + (Vector3)(Random.insideUnitCircle * 0.35f); at.z = 0f;
        SkillRangeMark mark = SkillRangeMark.SpawnWarn(at, r, BossWarnMark.Red, warn, null);
        Sound.PlayFirst("rock_crack", Sound.EnemyHit, 0.4f, null, 0.05f);
        for (float t = 0f; t < warn; t += Time.deltaTime)
        {
            if (Random.value < 0.35f) SkillParticles.Burst(at + new Vector3(Random.Range(-r, r) * 0.6f, 1.6f, 0f), ForemanRock, 1, 0.2f, 0.45f, Random.Range(0.04f, 0.07f), 9f);
            yield return null;
        }
        if (mark != null) mark.Close();
        GreatCaveInSkill cave = FindObjectOfType<GreatCaveInSkill>();
        Sprite rs = cave != null ? cave.rockSprite : null;
        SpriteRenderer rock = SkillFx.Make("CeilingRock", rs != null ? rs : SkillFx.Glow, at + Vector3.up * 3f, r * 1.8f, rs != null ? Color.white : ForemanRock, "Effect", 50);
        SkillFx.SetLongestSide(rock, r * 1.8f);
        for (float t = 0f; t < drop && rock != null; t += Time.deltaTime)
        {
            float k = t / drop;
            rock.transform.position = Vector3.Lerp(at + Vector3.up * 3f, at, k * k);
            yield return null;
        }
        if (rock != null) Destroy(rock.gameObject);
        CameraShake.Shake(0.1f, 0.18f);
        Sound.PlayFirst("rockfall", Sound.EnemyHit, 0.8f, null, 0.05f);
        SkillParticles.Burst(at, ForemanRock, 16, 3f, 0.55f, 0.11f, 5f);
        SkillParticles.Burst(at + Vector3.down * 0.1f, ForemanDust, 10, 1.4f, 0.8f, 0.2f, -0.4f);
        if (!Dead && PlayerTransform != null && Vector2.Distance(PlayerTransform.position, at) <= r)
            SkillEffects.Damage(PlayerController.Current, enemy.BasePower * 0.6f);
    }

    IEnumerator Slam()
    {
        busy = true;
        float next = slamInterval * (enraged ? enrageIntervalRate : phase2 ? phase2SlamRate : 1f);   // ★ 2026-12-19 2/3 から間隔が短い
        float dashMul = phase2 ? 1.2f : 1f;
        Color glow = new Color(1f, 0.45f, 0.2f, 0.55f);
        Sound.Play(Sound.EnemyWindup, 0.75f, null, 0.1f);
        SkillFx.Burst(transform.position + Vector3.up * 0.3f, 1.8f, 0.5f, glow, slamWindup, SkillFx.Glow);
        if (visual != null) visual.Flash(slamWindup * 0.5f);
        // ★ 2026-12-15 体の動き：大剣を肩の上の後ろへ担ぎ、足元に葉の魔法陣と根が絡んで踏ん張る（docs/BOSS_ACTS_PLAN.md）
        EnemyPartsVisual parts = GetComponent<EnemyPartsVisual>();
        SpriteRenderer sword = visual != null ? visual.GetHeldWeaponRenderer(0) : null;
        bool posed = parts != null && parts.enabled && sword != null;
        MagicCircleFx rootCircle = null;
        if (posed && Foreman)
        {
            Bounds b0 = parts.BodyBounds;   // ★ 2026-12-23 親方：魔法陣ではなく、足元の小石が浮き、棍に熱が集まる
            SkillParticles.Burst(new Vector3(b0.center.x, b0.min.y + 0.03f, 0f), ForemanRock, 8, 0.8f, 0.6f, 0.06f, -2.5f);
        }
        else if (posed)
        {
            Bounds b0 = parts.BodyBounds;
            rootCircle = MagicCircleFx.Spawn(new Vector3(b0.center.x, b0.min.y + 0.04f, 0f), 1.5f, new Color(0.6f, 0.95f, 0.5f, 0.85f), MagicCircleTextures.Style.Leaf, slamWindup + 0.3f, transform, "Shadow", 3, 0.3f, 0f, slamWindup * 0.6f);
            SkillParticles.Gather(new Vector3(b0.center.x, b0.min.y + 0.1f, 0f), new Color(0.55f, 0.42f, 0.28f, 0.9f), 0.7f, slamWindup * 0.8f, transform);   // 根が足に絡む（土の粒が足元へ）
        }
        void EndPose()
        {
            if (parts == null) return;
            parts.pinWeapon = false;
            parts.moveActive = false; parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; parts.moveTilt = 0f;
        }
        // ★ 2026-12-20 共通の予告：縁が赤く光り、踏み込む道（線）と薙ぐ所（相手の周りの赤い輪）が満ちる（案 E）
        Transform warnTo = EnemyTargets.For(transform.position, null); if (warnTo == null) warnTo = PlayerTransform;
        float warnReach = melee != null ? Mathf.Max(0.8f, melee.attackRange * 0.85f) : 1.3f;
        TellStart(slamWindup);
        BossWarnMark pathLine = BossWarnMark.Line(transform, warnTo, 1.1f, slamWindup, 0f, 12f);
        SkillRangeMark sweepRing = warnTo != null ? SkillRangeMark.SpawnWarn(warnTo.position, warnReach + 0.3f, BossWarnMark.Red, slamWindup, warnTo) : null;
        void CloseWarn() { if (pathLine != null) pathLine.Close(); if (sweepRing != null) sweepRing.Close(); TellEnd(); }
        float t = 0f;
        InWindup = true;   // ★ 2026-12-19 ための間は崩しの開き
        while (t < slamWindup)
        {
            if (Dead) { CloseWarn(); EndPose(); InWindup = false; busy = false; yield break; }
            if (StunnedNow) { CloseWarn(); EndPose(); if (rootCircle != null) rootCircle.Close(); slamTimer = next * 0.5f; InWindup = false; busy = false; yield break; }   // ための間にすくんだら取りやめ
            if (posed)
            {
                Bounds b = parts.BodyBounds;
                float face = PlayerTransform != null && PlayerTransform.position.x < transform.position.x ? -1f : 1f;
                float k = Mathf.SmoothStep(0f, 1f, t / Mathf.Min(0.35f, slamWindup * 0.5f));
                Vector3 shoulder = Foreman ? new Vector3(b.center.x - face * 0.3f, b.center.y + b.extents.y * 0.75f, 0f)   // 親方：棍を背中へ大きく担ぐ
                                           : new Vector3(b.center.x - face * 0.14f, b.center.y + b.extents.y * 0.6f, 0f);
                Vector3 from = sword.transform.position;
                parts.pinWeapon = true;
                parts.pinWeaponPos = Vector3.Lerp(from, shoulder, k) + (t > slamWindup * 0.6f ? new Vector3(Mathf.Sin(t * 70f) * (Foreman ? 0.014f : 0.008f), 0f, 0f) : Vector3.zero);
                parts.pinWeaponAngle = EnemyPartsVisual.WeaponAngleFor(sword, 90f + face * (Foreman ? 78f : 50f));
                if (Foreman && Random.value < 0.25f + 0.5f * (t / slamWindup))   // 棍が赤熱し、火の粉が散る
                    SkillParticles.Burst(sword.bounds.center + (Vector3)(Random.insideUnitCircle * 0.2f), ForemanHeat, 1, 1.2f, 0.3f, 0.05f, -1f);
                parts.moveActive = true;   // 腰を落として踏ん張る
                parts.moveOffset = new Vector3(0f, -0.04f * k, 0f);
                parts.moveScale = new Vector3(1f + 0.05f * k, 1f - 0.07f * k, 1f);
                parts.moveTilt = face * 4f * k;
            }
            t += Time.deltaTime;
            yield return null;
        }
        EndPose();
        InWindup = false;

        Transform standIn = EnemyTargets.For(transform.position, null);
        Transform victim = standIn != null ? standIn : PlayerTransform;
        float reach = melee != null ? Mathf.Max(0.8f, melee.attackRange * 0.85f) : 1.3f;
        float dist = float.MaxValue;
        SpriteRenderer dashBody = visual != null ? visual.MainBody : null;
        float dashGhost = 0f;
        t = 0f;
        while (t < (Foreman ? 0.5f : 1.0f) && victim != null)   // 親方は一歩踏み込むだけ
        {
            if (Dead) { EndPose(); InWindup = false; busy = false; yield break; }
            if (StunnedNow) break;
            Vector3 to = victim.position - transform.position; to.z = 0f;
            dist = to.magnitude;
            if (dist <= reach) break;
            transform.position += to.normalized * Mathf.Min(dist - reach * 0.9f, Mathf.Max(enemy.MoveSpeedNow * slamSpeedMul, slamDashSpeed) * dashMul * Time.deltaTime);
            dashGhost -= Time.deltaTime;
            if (dashGhost <= 0f && dashBody != null) { dashGhost = 0.05f; SkillFx.Afterimage(dashBody, 0.45f, 0.22f, glow); }
            t += Time.deltaTime;
            yield return null;
        }
        if (pathLine != null) pathLine.Close(); TellEnd();   // 踏み込んだら道の線は消える。薙ぐ所の輪は薙いだ所で消える
        bool swung = false;
        bool twice = stage3 && !Foreman;   // ★ 2026-12-19 HP 1/3 から：返し薙ぎ（ふらつかずに、もう一度薙ぐ）。親方は崩れる天井
        if (sweepRing != null) sweepRing.Close();
        if (!StunnedNow && victim != null && melee != null && dist <= reach + 0.4f)
        {
            swung = true;
            if (twice)
            {
                melee.StrikeNow(slamDamageRate);   // 1 回目は食い込ませない
                CameraShake.Shake(0.08f, 0.15f);
                SkillFx.Burst(transform.position, 0.5f, 2.4f, SkillFx.A(glow, 0.45f), 0.3f, SkillFx.Ring);
                for (float w = 0f; w < 1.6f && visual != null && visual.HeldBusy; w += Time.deltaTime)
                {
                    if (Dead) { busy = false; yield break; }
                    yield return null;
                }
                // 返しのため（短い。ここも崩しの開き）
                InWindup = true;
                float rw = slamWindup * 0.6f;
                SkillFx.Burst(transform.position + Vector3.up * 0.3f, 1.5f, 0.4f, glow, rw, SkillFx.Glow);
                Sound.Play(Sound.EnemyWindup, 0.7f, null, 0.1f);
                for (float w = 0f; w < rw; w += Time.deltaTime)
                {
                    if (Dead) { InWindup = false; busy = false; yield break; }
                    if (StunnedNow) break;
                    yield return null;
                }
                InWindup = false;
            }
            if (!StunnedNow && !Dead)
            {
                if (visual != null && posed) visual.stayStuck = true;   // 薙いだ剣は地面に食い込んだまま（下で引き抜く）
                melee.StrikeNow(slamDamageRate);
                CameraShake.Shake(0.1f, 0.2f);
                SkillFx.Burst(transform.position, 0.5f, 2.4f, SkillFx.A(glow, 0.45f), 0.3f, SkillFx.Ring);
                if (Foreman && stage3) StartCoroutine(CeilingRock());   // ★ 2026-12-23 HP 1/3 から：叩きつけるたび天井から岩
            }
        }
        if (swung && enemy.breaker != null) enemy.breaker.MarkRecovery();   // ★ 2026-12-19 ふらつき（引き抜く間）は戻りの隙
        float stagger = twice && swung ? slamStagger * 1.4f : slamStagger;

        // 振り抜いた後は、その場でふらつく
        // ★ 2026-12-15 薙いだ剣が地面に食い込み、のけぞって引き抜こうとする → 最後に土を跳ね上げて引き抜く（ここが叩く隙）
        if (swung && posed)
        {
            for (float w = 0f; w < 1.6f && visual != null && visual.HeldBusy; w += Time.deltaTime)   // 薙ぎ払いの動きが終わるまで
            {
                if (Dead) { EndPose(); InWindup = false; busy = false; yield break; }
                yield return null;
            }
        }
        if (visual != null) visual.stayStuck = false;
        Vector3 stuckPos = sword != null ? sword.transform.position : transform.position;
        float stuckAng = sword != null ? sword.transform.eulerAngles.z : 0f;
        t = 0f;
        while (t < stagger)
        {
            if (Dead) { EndPose(); InWindup = false; busy = false; yield break; }
            if (swung && posed)
            {
                float face = stuckPos.x < transform.position.x ? -1f : 1f;
                float pull = stagger - t;   // 残り
                parts.pinWeapon = true;
                parts.moveActive = true;
                if (pull > 0.25f)   // 引き抜こうと、のけぞって揺する
                {
                    float tug = Mathf.Max(0f, Mathf.Sin(t * 9f));
                    parts.pinWeaponPos = stuckPos + new Vector3(Mathf.Sin(t * 47f) * 0.01f * tug, 0f, 0f);
                    parts.pinWeaponAngle = stuckAng + Mathf.Sin(t * 47f) * 3f * tug;
                    parts.moveOffset = new Vector3(-face * 0.05f * tug, -0.02f, 0f);
                    parts.moveScale = new Vector3(1.02f, 0.97f, 1f);
                    parts.moveTilt = face * 8f * tug;
                }
                else   // 引き抜く：土が跳ね、いつもの構えへ
                {
                    float k = Mathf.SmoothStep(0f, 1f, 1f - pull / 0.25f);
                    if (!pulledOut) { pulledOut = true; SkillParticles.Burst(stuckPos + Vector3.down * 0.1f, new Color(0.55f, 0.42f, 0.28f, 0.95f), 10, 2.6f, 0.35f, 0.07f, 4f); Sound.Play(Sound.MeleeSwing, 0.35f); }
                    Vector3 to = stuckPos; float ta = stuckAng;
                    if (PlayerTransform != null && parts.DefaultWeaponPose(sword, visual.GetHeldWeaponData(0), PlayerTransform.position, out Vector3 dp, out float da)) { to = dp; ta = da; }
                    parts.pinWeaponPos = Vector3.Lerp(stuckPos + Vector3.up * 0.15f * Mathf.Sin(k * Mathf.PI), to, k) ;
                    parts.pinWeaponAngle = Mathf.LerpAngle(stuckAng, ta, k);
                    parts.moveOffset = Vector3.zero; parts.moveScale = Vector3.one; parts.moveTilt = -face * 5f * Mathf.Sin(k * Mathf.PI);
                }
            }
            t += Time.deltaTime;
            yield return null;
        }
        pulledOut = false;
        EndPose();
        // ★ 2026-11-16 すっと巫女の前へ戻る（巫女が居る間だけ。すくんだらそこで止まる）
        EnemyController maiden = Partner();
        if (maiden != null && PlayerTransform != null) PickGuardPost(maiden, PlayerTransform.position);   // 戻る先も、巫女の前あたり
        t = 0f;
        while (maiden != null && !maiden.IsDeadNow && t < 1.2f)
        {
            if (Dead) { InWindup = false; busy = false; yield break; }
            if (StunnedNow) break;
            Transform pl = PlayerTransform;
            if (pl == null) break;
            Vector3 spot = guardPost;
            Vector3 d = spot - transform.position; d.z = 0f;
            if (d.magnitude < 0.08f) break;
            StepToward(spot, slamReturnSpeed * Time.deltaTime);
            dashGhost -= Time.deltaTime;
            if (dashGhost <= 0f && dashBody != null) { dashGhost = 0.07f; SkillFx.Afterimage(dashBody, 0.3f, 0.18f, new Color(0.7f, 1f, 0.75f, 0.5f)); }
            t += Time.deltaTime;
            yield return null;
        }
        slamTimer = next;
        busy = false;
    }
}
