using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-25 2章：渡らずの縄（浅瀬の弓長。矢雨から替えた）　狙った所に「通さない線」を張る
//   浅瀬に渡された境の縄。越えようとした物は縄に取られる
//   自分：狙った所に → 足元に境の陣 → 矢が 2 本、線の両端に刺さって杭になり、間に縄が走る
//         縄に触れた敵は縄が巻き付いて動けない＋小ダメージ・結び布が 1 つ。布がそろうか時間が来ると縄が締まって弾ける（布が多いほど強い）
//   敵：プレイヤーは動けないので、武器の輪に横から縄を掛ける。武器が縄を越えるたびに引っかかって鈍り、布が 1 つ。布がそろうと縄が切れる
//       縄がある間に、弓長が狙いすました矢を 1 本。弓長をすくませるか倒すと縄は切れる（構えの間ならやめる）
//   演出：境の陣（BoundaryCircleFx）・縄（RopeLineFx）・両端の小さな魔法陣と光の柱・引っかかるたびに小さな魔法陣と火花
//   数字は全部【仮】
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class NoCrossRopeSkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status | SkillChannel.Range | SkillChannel.Duration;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;
    protected override bool StunCancelsWindup => true;
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.75f;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Volley;
    protected override MagicCircleTextures.Style? CastCircle => null;   // 自前の境の陣
    protected override Color SkillColor => Tone;

    [Header("=== 渡らずの縄 ===")]
    public Color color = new Color(0.53f, 0.95f, 0.9f, 1f);
    public Color enemyColor = new Color(1f, 0.42f, 0.32f, 1f);
    [Tooltip("縄の長さ（一番短い・一番長い）")]
    public float minLength = 2f, maxLength = 4.4f;
    [Tooltip("縄に触れたことになる距離")]
    public float touch = 0.38f;
    [Tooltip("締まった時に届く、縄からの距離")]
    public float burstReach = 0.95f;
    [Tooltip("締まった時の威力（触れた時の何倍か）と、布 1 つごとの上乗せ")]
    public float burstRate = 1.6f, perKnot = 0.15f;
    [Tooltip("敵：縄の半分の長さ・プレイヤーからの高さ・切れるまでの布の数・秒数")]
    public float enemyHalf = 2.3f, enemyUp = 0.62f;
    public int enemyKnots = 6;
    public float enemyHold = 5f;
    [Tooltip("敵：武器が引っかかる秒数と、その間の速さ")]
    public float snagTime = 0.5f, snagRate = 0.1f;

    static readonly int[] KnotsNeeded = { 3, 3, 4, 4, 4 };
    static readonly float[] HoldSec = { 7f, 7f, 7f, 7f, 8.5f };
    static readonly float[] BindSec = { 1.6f, 1.6f, 2.1f, 2.1f, 2.1f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    Color Tone => IsEnemyCast ? enemyColor : color;

    // ─── 狙い ───
    Vector3 lineA, lineB; bool aimed;
    SpriteRenderer aimLine, endA, endB;

    void Line(Vector3 a, Vector3 b, out Vector3 oa, out Vector3 ob)
    {
        a = Clamp(a); b = Clamp(b);
        Vector3 d = b - a; float len = d.magnitude, max = maxLength * Engrave.RangeMul;
        if (len < 0.6f) { oa = a + Vector3.left * minLength * 0.75f; ob = a + Vector3.right * minLength * 0.75f; }
        else
        {
            d /= len;
            if (len > max) { oa = a; ob = a + d * max; }
            else if (len < minLength) { Vector3 m = (a + b) * 0.5f; oa = m - d * minLength * 0.5f; ob = m + d * minLength * 0.5f; }
            else { oa = a; ob = b; }
        }
        if (oa.x > ob.x) { Vector3 t = oa; oa = ob; ob = t; }   // 左 → 右にそろえる
    }
    static Vector3 Clamp(Vector3 w)
    {
        Camera cam = Camera.main; w.z = 0f;
        if (cam == null) return w;
        float h = cam.orthographicSize, wd = h * cam.aspect; Vector3 c = cam.transform.position;
        w.x = Mathf.Clamp(w.x, c.x - wd + 0.3f, c.x + wd - 0.3f); w.y = Mathf.Clamp(w.y, c.y - h + 0.5f, c.y + h - 0.7f);
        return w;
    }
    void ShowLine(bool on)
    {
        if (!on) { if (aimLine != null) { aimLine.gameObject.SetActive(false); endA.gameObject.SetActive(false); endB.gameObject.SetActive(false); } return; }
        if (aimLine == null)
        {
            aimLine = SkillFx.Make("RopeAim", SkillFx.Square, lineA, 0.1f, color, "Effect", 40);
            endA = SkillFx.Make("RopeAimA", BoundaryCircleFx.PegSprite, lineA, 0.1f, color, "Effect", 41);
            endB = SkillFx.Make("RopeAimB", BoundaryCircleFx.PegSprite, lineB, 0.1f, color, "Effect", 41);
            endA.transform.localScale = endB.transform.localScale = Vector3.one * PegScale;
        }
        aimLine.gameObject.SetActive(true); endA.gameObject.SetActive(true); endB.gameObject.SetActive(true);
        Vector3 d = lineB - lineA; float a = 0.7f + 0.2f * Mathf.Sin(Time.unscaledTime * 10f);
        aimLine.transform.position = (lineA + lineB) * 0.5f; aimLine.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        aimLine.transform.localScale = new Vector3(d.magnitude, 0.06f, 1f); aimLine.color = SkillFx.A(color, a);
        endA.transform.position = lineA + Vector3.down * PegDrop; endB.transform.position = lineB + Vector3.down * PegDrop; endA.color = endB.color = SkillFx.A(color, a);
    }
    const float PegScale = 1.8f;
    const float PegDrop = 0.52f;   // 縄を結ぶ所から、杭の先（地面）まで

    // ★ 2026-12-26 スキルは「ボタンからすべらせて狙う」になったので、線は引かず、狙った所を真ん中に横いっぱいへ張る
    void Across(Vector2 s) { Vector3 c = Clamp(ScreenToWorld(s)); float half = maxLength * Engrave.RangeMul * 0.5f; Line(c + Vector3.left * half, c + Vector3.right * half, out lineA, out lineB); ShowLine(true); }
    protected override void OnDragStarted(Vector2 s) => Across(s);
    protected override void OnDragging(Vector2 s) => Across(s);
    protected override void OnDragEnded(Vector2 direction)
    {
        if (aimLine == null || !aimLine.gameObject.activeSelf) Line(dragWorld, dragWorld, out lineA, out lineB);   // タップで使った時
        aimed = true; ShowLine(false);
    }
    protected override void OnDragCancelled() => ShowLine(false);
    public override void ShowAimPreview(bool on) { base.ShowAimPreview(false); if (!on) ShowLine(false); }
    public override void UpdateAimPreview(Vector2 screenDirection) { }
    protected override void CopyAimFrom(SkillBase other)
    {
        base.CopyAimFrom(other);
        if (other is NoCrossRopeSkill r && r.aimed) { lineA = r.lineA; lineB = r.lineB; aimed = true; r.aimed = false; }
    }
    public override void CollectHighlights(List<Component> into)
    {
        if (aimLine == null || !aimLine.gameObject.activeSelf) return;
        foreach (Component t in Near(lineA, lineB, burstReach)) into.Add(t);
    }
    protected override bool AIWantsToCast() => NearestOpponent(8f) != null;

    List<Component> Near(Vector3 a, Vector3 b, float reach)
    {
        List<Component> l = SkillEffects.OpponentsIn(caster, (a + b) * 0.5f, Vector3.Distance(a, b) * 0.5f + reach);
        l.RemoveAll(c => DistTo(a, b, SkillEffects.PosOf(c)) > reach);
        return l;
    }
    static float DistTo(Vector2 a, Vector2 b, Vector2 p)
    {
        Vector2 d = b - a;
        return Vector2.Distance(p, a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(0.0001f, d.sqrMagnitude)));
    }

    // 敵：プレイヤーの輪に横から掛ける
    void EnemyLine(out Vector3 a, out Vector3 b)
    {
        Transform p = NearestOpponent();
        Vector3 c = (p != null ? p.position : CasterPosition + Vector3.down * 3f) + Vector3.up * enemyUp; c.z = 0f;
        a = c + Vector3.left * enemyHalf; b = c + Vector3.right * enemyHalf;
    }

    // ─── ため：境の陣が足元に組み上がる。敵は、縄の張られる所にも予告 ───
    BoundaryCircleFx circle;
    // 陣を寝かせて置く足元（敵は体の絵の下のはし）
    Vector3 Foot()
    {
        EnemyPartsVisual v = IsEnemyCast && CasterTransform != null ? CasterTransform.GetComponent<EnemyPartsVisual>() : null;
        return v != null ? new Vector3(CasterPosition.x, v.BodyBounds.min.y + 0.1f, 0f) : CasterPosition + Vector3.down * 0.2f;
    }
    RopeWarnFx warn;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = null;   // 共通の「ため」の輪は正円で立って見えるので出さない（足元の陣が代わり）
        if (circle != null) circle.Close();
        circle = BoundaryCircleFx.Spawn(Foot(), IsEnemyCast ? 4.2f : 2.7f, SkillFx.A(Tone, 0.95f), duration * 0.92f, CasterTransform);
        if (IsEnemyCast)
        {
            EnemyLine(out lineA, out lineB); aimed = true;
            if (warn != null) warn.Close();
            warn = RopeWarnFx.Spawn(lineA, lineB, SkillFx.WarnColor(Tone), duration + 0.45f);
        }
        return c;
    }
    protected override void OnChargeCancelled()
    {
        if (circle != null) { SkillBreakFx.Shatter(circle.transform.position, Tone); circle.Close(); circle = null; }
        if (warn != null) { warn.Close(); warn = null; }
        aimed = false;
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 14f;
        if (!aimed) { if (IsEnemyCast) EnemyLine(out lineA, out lineB); else { Vector3 m = CasterPosition + Vector3.up * 2.4f; Line(m, m, out lineA, out lineB); } }
        aimed = false;
        BoundaryCircleFx under = circle; circle = null;
        if (under == null) under = BoundaryCircleFx.Spawn(Foot(), IsEnemyCast ? 4.2f : 2.7f, SkillFx.A(Tone, 0.95f), 0.25f, CasterTransform);
        under.Pulse();
        if (IsEnemyCast) StartCoroutine(EnemyRope(lineA, lineB, under));
        else
        {
            float hold = HoldSec[I(currentLevel)] * Engrave.DurationMul;
            HoldCooldown(hold + 1.6f);
            StartCoroutine(PlayerRope(lineA, lineB, damage, hold, under));
        }
    }

    // ━━━ 共通：矢が 2 本飛んで杭になり、縄が走る ━━━
    class Stage { public SpriteRenderer pa, pb; public BoundaryCircleFx ca, cb; public RopeLineFx rope; public BoundaryCircleFx under; }
    readonly List<Stage> live = new List<Stage>();   // 張っている間の物（本体が先に消えたら片付ける）
    IEnumerator Stretch(Stage s, Vector3 a, Vector3 b, float circleTime)
    {
        Color c = Tone;
        Vector3 ga = a + Vector3.down * PegDrop, gb = b + Vector3.down * PegDrop, from = CasterPosition + Vector3.up * 0.4f;
        s.pa = SkillFx.Make("PegA", BoundaryCircleFx.PegSprite, from, 0.1f, Color.white, "Effect", 8);
        s.pb = SkillFx.Make("PegB", BoundaryCircleFx.PegSprite, from, 0.1f, Color.white, "Effect", 8);
        s.pa.transform.localScale = s.pb.transform.localScale = Vector3.one * PegScale;
        s.pa.color = s.pb.color = Color.Lerp(c, Color.white, 0.55f);
        Sound.Play(Sound.RangedShot, 0.8f);
        SkillFx.Burst(from, 0.2f, 1.4f, SkillFx.A(Color.Lerp(c, Color.white, 0.5f), 0.9f), 0.22f);
        Vector3 top = from + Vector3.up * (IsEnemyCast ? 2.2f : 1.3f);
        if (IsEnemyCast)
        {
            // 空へ 1 本で上がり、頂で光って 2 つに割れる
            s.pb.enabled = false;
            for (float t = 0f; t < 0.16f; t += Time.deltaTime) { Fly(s.pa, Vector3.Lerp(from, top, UiFx.OutCubic(t / 0.16f)), Vector3.up, c); yield return null; }
            s.pb.enabled = true;
            SkillFx.Burst(top, 0.2f, 2f, SkillFx.A(Color.white, 0.95f), 0.22f, SkillFx.Glow); SkillFx.Burst(top, 0.2f, 1.5f, SkillFx.A(c, 0.9f), 0.25f);
            SkillParticles.Burst(top, c, 14, 3f, 0.4f, 0.08f);
        }
        else top = from;
        float fly = IsEnemyCast ? 0.32f : 0.28f;
        Vector3 ka = Vector3.Lerp(top, ga, 0.55f) + Vector3.up * 1.3f, kb = Vector3.Lerp(top, gb, 0.55f) + Vector3.up * 1.3f;
        for (float t = 0f; t < fly; t += Time.deltaTime)
        {
            float k = t / fly; k = k * k * (1.6f - 0.6f * k);
            Vector3 Q(Vector3 mid, Vector3 end, float u) => (1 - u) * (1 - u) * top + 2 * (1 - u) * u * mid + u * u * end;
            Fly(s.pa, Q(ka, ga, k), Q(ka, ga, k + 0.02f) - Q(ka, ga, k), c); Fly(s.pb, Q(kb, gb, k), Q(kb, gb, k + 0.02f) - Q(kb, gb, k), c);
            yield return null;
        }
        if (warn != null) { warn.Close(); warn = null; }
        Plant(s.pa, ga, c); Plant(s.pb, gb, c);
        s.ca = BoundaryCircleFx.Small(ga, 1.6f, c, circleTime, 0.25f);
        s.cb = BoundaryCircleFx.Small(gb, 1.6f, c, circleTime, 0.25f);
        CameraShake.Shake(0.07f, 0.12f); Sound.Play(Sound.Block, 0.7f); if (!IsEnemyCast) Haptics.Medium();
        for (float t = 0f; t < 0.08f; t += Time.deltaTime) yield return null;
        s.rope = RopeLineFx.Spawn(a, b, SkillFx.A(c, 1f), 0.24f);
        for (float t = 0f; t < 0.24f; t += Time.deltaTime) yield return null;
        // つながった瞬間
        Vector3 mid = (a + b) * 0.5f;
        s.rope.Flash(); s.rope.Pluck(0.5f, Vector2.up * 5f);
        SkillFx.Burst(mid, 0.3f, 1.8f, SkillFx.A(Color.Lerp(c, Color.white, 0.6f), 0.9f), 0.25f);
        SkillParticles.Burst(mid, c, 12, 3f, 0.4f, 0.08f);
        Sound.Play(Sound.Release, 0.6f);
    }
    static void Fly(SpriteRenderer p, Vector3 pos, Vector3 dir, Color c)
    {
        Vector3 last = p.transform.position;
        p.transform.position = pos;
        if (dir.sqrMagnitude > 0.000001f) p.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);   // 絵は下が先
        SkillFx.Beam(last, pos, SkillFx.A(c, 0.8f), 0.14f, 0.14f);
    }
    void Plant(SpriteRenderer p, Vector3 ground, Color c)
    {
        p.transform.position = ground; p.transform.rotation = Quaternion.identity;
        SkillFx.Burst(ground, 0.4f, 1.6f, SkillFx.A(c, 0.8f), 0.35f, SkillFx.Glow);
        Pillar(ground, c, 2.6f, 0.4f);
        SkillParticles.Burst(ground, c, 12, 2.8f, 0.45f, 0.08f, 1.5f);
    }
    static void Pillar(Vector3 at, Color c, float h, float time)
    {
        LightBarFx.Spawn(at, at + Vector3.up * h, c, time, 0.34f, true);
    }
    // 引っかかった所：小さな魔法陣・火花・結び布
    void Snag(Stage s, float u, Color c, float power)
    {
        Vector3 p = s.rope.At(u);
        s.rope.Knot(u); s.rope.Flash(0.6f * power);
        SkillFx.Burst(p, 0.15f, 1f * power, SkillFx.A(Color.Lerp(c, Color.white, 0.6f), 0.95f), 0.2f, SkillFx.Glow);
        BoundaryCircleFx.Small(p + Vector3.down * PegDrop, 1.3f * power, c, 0.8f, 0.12f);   // 縄の真下の水面に
        SkillParticles.Burst(p, Color.Lerp(c, Color.white, 0.4f), 9, 3f, 0.35f, 0.07f, 1.5f);
    }
    IEnumerator Remove(Stage s, BoundaryCircleFx under)
    {
        if (s.ca != null) s.ca.Close(); if (s.cb != null) s.cb.Close(); if (under != null) under.Close();
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            float a = 1f - t / 0.35f;
            foreach (SpriteRenderer p in new[] { s.pa, s.pb }) if (p != null) { p.color = SkillFx.A(p.color, a); p.transform.position += Vector3.up * Time.deltaTime * 0.8f; }
            yield return null;
        }
        if (s.pa != null) Destroy(s.pa.gameObject); if (s.pb != null) Destroy(s.pb.gameObject);
        live.Remove(s);
    }

    // ━━━ 自分 ━━━
    IEnumerator PlayerRope(Vector3 a, Vector3 b, float damage, float hold, BoundaryCircleFx under)
    {
        int i = I(currentLevel), need = KnotsNeeded[i];
        Stage s = new Stage { under = under }; live.Add(s);
        yield return Stretch(s, a, b, hold + 1.5f);
        under.Settle();
        Dictionary<Component, float> side = new Dictionary<Component, float>(), again = new Dictionary<Component, float>();
        int count = 0; float full = -1f;
        for (float t = 0f; t < hold; t += Time.deltaTime)
        {
            if (full >= 0f && t > full + 0.4f) break;   // そろったら、巻き付くのを見せてから締まる
            foreach (Component e in SkillEffects.OpponentsIn(caster, (a + b) * 0.5f, Vector3.Distance(a, b) * 0.5f + 0.8f))
            {
                float u = s.rope.Project(SkillEffects.PosOf(e), out float dist, out float sd);
                bool crossed = side.TryGetValue(e, out float was) && was * sd < 0f && u > 0f && u < 1f;
                side[e] = sd;
                if (!(crossed || dist < touch) || count >= need || again.TryGetValue(e, out float ok) && Time.time < ok) continue;
                again[e] = Time.time + BindSec[i] + 0.9f;
                count++;
                if (count >= need) full = t;
                u = Mathf.Clamp(u, 0.06f, 0.94f);
                SkillEffects.Damage(caster, e, damage);
                SkillEffects.Bind(caster, e, BindSec[i]);
                s.rope.Hold(e.transform, u, BindSec[i], 0.6f); s.rope.Wrap(e.transform, SkillEffects.IsElite(e) ? 0.5f : 0.34f, BindSec[i]);
                Snag(s, u, color, 1.2f); if (under != null) under.Pulse(0.6f);
                Sound.Play(Sound.EnemyHit, 0.6f, null, 0.05f);
            }
            yield return null;
        }
        // ── 締まる：縄が白く光って細かく震え、光が両端から集まる → 弾ける ──
        for (float t = 0f; t < 0.34f; t += Time.deltaTime)
        {
            s.rope.Tighten(t / 0.34f);
            if (Time.frameCount % 3 == 0) SkillParticles.Gather(s.rope.At(Random.value), color, 0.7f, 0.2f, null);
            yield return null;
        }
        float power = damage * burstRate * (1f + perKnot * Mathf.Max(0, count - 1));
        LightBarFx.Spawn(a, b, color, 0.45f, 0.5f);
        List<Component> hit = Near(a, b, burstReach);
        // 縄に取られた敵には、引っぱられて少し離れていても必ず届く
        foreach (Component e in again.Keys)
            if (e != null && !hit.Contains(e) && !(e is EnemyController d && d.IsDeadNow) && DistTo(a, b, SkillEffects.PosOf(e)) < burstReach + 1.6f) hit.Add(e);
        for (int n = 0; n < 5; n++) { Vector3 p = Vector3.Lerp(a, b, (n + 0.5f) / 5f); SkillFx.Burst(p, 0.2f, 1.7f, SkillFx.A(color, 0.7f), 0.35f); SkillParticles.Burst(p, color, 9, 3.6f, 0.5f, 0.09f, 1f); }
        foreach (Component e in hit)
        {
            if (e == null) continue;
            Vector3 p = SkillEffects.PosOf(e);
            Pillar(p + Vector3.down * 0.3f, color, 3.4f, 0.5f);
            BoundaryCircleFx.Small(p + Vector3.down * 0.3f, 1.9f, color, 0.9f, 0.1f);
            SkillParticles.Burst(p, color, 16, 4f, 0.5f, 0.1f, 1f);
            SkillFx.Burst(p, 0.3f, 2f, SkillFx.A(Color.white, 0.95f), 0.25f);
            Vector3 n = Vector3.Cross(Vector3.forward, (b - a).normalized); if (Vector3.Dot(n, p - CasterPosition) < 0f) n = -n;
            SkillEffects.Damage(caster, e, power); SkillEffects.Push(e, n, 1.2f);
        }
        under.Pulse(1.2f); s.rope.Close();
        CameraShake.Shake(hit.Count > 0 ? 0.16f : 0.07f, 0.2f); Haptics.Medium(); Sound.Play(Sound.EnemyHitCrit, 0.9f);
        EndEffectNow();
        if (hit.Count > 0) StartCoroutine(HitStop(0.07f));
        yield return Remove(s, under);
    }
    static IEnumerator HitStop(float real)
    {
        object key = new object();
        SlowMotion.Request(key, 0.05f);
        yield return new WaitForSecondsRealtime(real);
        SlowMotion.Release(key);
    }

    // ━━━ 敵 ━━━
    IEnumerator EnemyRope(Vector3 a, Vector3 b, BoundaryCircleFx under)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        Stage s = new Stage { under = under }; live.Add(s);
        yield return Stretch(s, a, b, enemyHold + 1.5f);
        if (under != null) under.Settle();
        Dictionary<WeaponBase, float> side = new Dictionary<WeaponBase, float>(), again = new Dictionary<WeaponBase, float>();
        float cutU = 0.5f; int count = 0; bool shot = false;
        for (float t = 0f; t < enemyHold; t += Time.deltaTime)
        {
            if (self == null || self.IsDeadNow || (self.Status != null && self.Status.Stunned)) break;   // 弓長がすくむ・倒れる：縄が切れる
            if (!shot && t > 0.7f) { BossMovement bm = self.GetComponent<BossMovement>(); shot = bm == null || bm.AimedShot(); }
            WeaponSlotManager m = WeaponSlotManager.Instance;
            if (m != null) foreach (WeaponBase w in m.ActiveWeapons)
            {
                if (w == null) continue;
                float u = s.rope.Project(w.transform.position, out _, out float sd);
                bool crossed = side.TryGetValue(w, out float was) && was * sd < 0f && u > 0.03f && u < 0.97f;
                side[w] = sd;
                if (!crossed || again.TryGetValue(w, out float ok) && Time.time < ok) continue;
                again[w] = Time.time + snagTime + 0.35f;
                w.Hinder(snagRate, snagTime);
                s.rope.Hold(w.transform, u, snagTime, 0.6f); s.rope.Pluck(u, new Vector2(0f, Mathf.Sign(sd) * 4f));
                Snag(s, u, enemyColor, 1f); if (under != null) under.Pulse(0.5f);
                Sound.Play(Sound.Block, 0.5f, null, 0.08f);
                cutU = u; count++;
            }
            if (count >= enemyKnots) { for (float w = 0f; w < 0.3f; w += Time.deltaTime) { s.rope.Tighten(w / 0.3f); yield return null; } break; }
            yield return null;
        }
        s.rope.Snap(cutU);
        CameraShake.Shake(0.08f, 0.14f); Sound.Play(Sound.MeleeSwing, 0.8f);
        yield return Remove(s, under);
    }

    void OnDestroy()
    {
        if (circle != null) circle.Close();
        if (warn != null) warn.Close();
        foreach (SpriteRenderer r in new[] { aimLine, endA, endB }) if (r != null) Destroy(r.gameObject);
        foreach (Stage s in live)
        {
            if (s.rope != null) s.rope.Close(); if (s.under != null) s.under.Close(); if (s.ca != null) s.ca.Close(); if (s.cb != null) s.cb.Close();
            if (s.pa != null) Destroy(s.pa.gameObject); if (s.pb != null) Destroy(s.pb.gameObject);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("線", $"指でなぞった線（長さ{minLength:0.#}〜{maxLength:0.#}）に縄"));
        o.Add(("触れた敵", $"{Sec(BindSec[i])}縛る"));
        o.Add(("締まる", $"{KnotsNeeded[i]}回触れるか{Sec(HoldSec[i])}で、威力{burstRate:0.#}倍（触れた回数ごとに+{perKnot * 100f:0}%）"));
        o.Add(("CT", "縄が締まってから"));
    }
}
