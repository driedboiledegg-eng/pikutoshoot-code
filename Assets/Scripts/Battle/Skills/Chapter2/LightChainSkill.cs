using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：光の鎖（2026-12-11 新しい。エルフの魔術師。開発者 案 a「光の鎖」・自動）
//   光矢の雨は矢雨の上位互換に見えるので魔術師から外し（ボス用に残す）、代わりに「敵から敵へ跳ねる」光の筋。
//   自分：敵が triggerCount 体以上まとまって近づくと、結晶から光の筋が一番近い敵へ走り、近くの敵へ次々に跳ねる。
//         跳ねるたびに 15% 弱く、当たった敵は一瞬ひるむ。跳ねる数 4/4/5/5/6
//   敵（魔術師）：足元の小さな攻撃系の魔法陣がつぶれた瞬間、光の筋がプレイヤーの回る武器を順に跳ねて縛り（止める）、最後に結晶に落ちる。
//         ため（詠唱）の間に倒す・ひるませれば止められる（敵のスキルは防げない決まり）
//   演出：魔法陣は攻撃系（AttackCircleFx。縮みながら回りを速め、一点につぶれて放つ）。模様は文字の輪（エルフの古い文字）。
//         光の筋はドットの折れ線（白い芯＋淡い緑の光）。跳ねた所に小さな光の輪と火花、少しの間 細い残光が残る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LightChainSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status | SkillChannel.Auto;
    protected override bool StunCancelsWindup => true;
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.5f;   // ×1.3 ≒ 0.65 秒
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.8f;   // ×1.7 ≒ 1.4 秒（詠唱）
    protected override MagicCircleTextures.Style? CastCircle => null;   // 自前の攻撃系の魔法陣
    protected override Color SkillColor => color;

    [Header("=== 光の鎖 ===")]
    [Tooltip("自分：この距離にいる敵が triggerCount 体以上で使う")]
    public float triggerRange = 3.2f;
    public int triggerCount = 3;
    [Tooltip("最初に走る距離・次へ跳ねる距離")]
    public float firstRange = 3.6f;
    public float jumpRange = 2.0f;
    [Tooltip("跳ねるたびの弱まり（掛ける）")]
    public float falloff = 0.85f;
    [Tooltip("敵（魔術師）：武器を止める秒・結晶に落ちるダメージの倍率・使う距離")]
    public float enemyWeaponStop = 1.0f;
    public float enemyDamageScale = 1f;
    public float enemyRange = 6.5f;
    public Color color = new Color(0.72f, 1f, 0.78f, 0.95f);

    static readonly int[] Jumps = { 4, 4, 5, 5, 6 };
    static readonly float[] Flinch = { 0.2f, 0.2f, 0.25f, 0.25f, 0.4f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    const float HopGap = 0.07f;

    AttackCircleFx circle;

    protected override bool CheckCondition()
    {
        if (IsEnemyCast) return AIWantsToCast();
        return SkillEffects.OpponentsIn(caster, CasterPosition, AutoNear(triggerRange)).Count >= triggerCount;
    }
    protected override bool AIWantsToCast() => CasterAlive && NearestOpponent(enemyRange) != null;

    // ─── ため：足元に小さな攻撃系の魔法陣（大きく薄く出て、回りを速めながら縮む）。結晶・杖の先に光が集まる ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = IsEnemyCast ? base.BeginChargeFx(duration) : null;
        if (circle != null) Destroy(circle.gameObject);
        Color cc = IsEnemyCast ? SkillFx.WarnColor(color) : color;
        circle = AttackCircleFx.Spawn(CasterPosition + Vector3.down * 0.05f, 2.4f, 1.3f, SkillFx.A(cc, 0.9f), MagicCircleTextures.Style.Rune, duration);
        StartCoroutine(Follow(circle.transform));
        SkillParticles.Gather(Tip(), color, 0.7f, duration, CasterTransform);
        StartCoroutine(Crackle(duration));
        return c;
    }
    protected override void OnChargeCancelled()
    {
        if (circle != null) { SkillBreakFx.Shatter(circle.transform.position, color, 1.4f); Destroy(circle.gameObject); circle = null; }
    }
    IEnumerator Follow(Transform t) { while (t != null && CasterAlive) { t.position = CasterPosition + Vector3.down * 0.05f; yield return null; } }

    Vector3 Tip() => CasterPosition + Vector3.up * (IsEnemyCast ? 0.75f : 0.55f);   // 光が出る所（杖の先・結晶の上）

    // ためている間、先にぱちぱちと小さな光の筋が走る（だんだん多く）
    IEnumerator Crackle(float d)
    {
        for (float t = 0f; t < d && circle != null; )
        {
            float k = t / d;
            Vector3 a = Tip();
            Vector3 b = a + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.15f, 0.35f));
            StartCoroutine(Bolt(a, b, 0.06f, 0.5f, false));
            float w = Mathf.Lerp(0.16f, 0.05f, k);
            yield return new WaitForSeconds(w);
            t += w;
        }
    }

    protected override void OnActivate()
    {
        if (circle != null) { AttackCircleFx c = circle; circle = null; c.Collapse(0.08f, null, true); }
        if (IsEnemyCast) { StartCoroutine(EnemyChain()); return; }
        SkillLevelData lv = LevelData;
        float dmg = lv != null ? CalculateDamage(lv) : 15f;
        StartCoroutine(PlayerChain(dmg, Jumps[I(currentLevel)], Flinch[I(currentLevel)]));
    }

    // ─── 自分：一番近い敵へ走り、近くのまだ当たっていない敵へ次々に跳ねる ───
    IEnumerator PlayerChain(float dmg, int jumps, float flinch)
    {
        yield return new WaitForSeconds(0.08f);   // 魔法陣がつぶれる
        HashSet<Component> hit = new HashSet<Component>();
        Vector3 from = Tip();
        Component cur = Nearest(from, firstRange, hit);
        float d = dmg;
        for (int i = 0; i < jumps && cur != null; i++)
        {
            Vector3 to = cur.transform.position + Vector3.up * 0.35f;
            bool lastHop = i == jumps - 1;
            yield return Bolt(from, to, 0.14f, i == 0 ? 1.2f : 1f, true);
            if (!Gone(cur))
            {
                SkillEffects.Damage(caster, cur, d);
                SkillEffects.Stun(caster, cur, flinch);
                Spark(to, i == 0 || lastHop);
            }
            hit.Add(cur);
            from = to;
            d *= falloff;
            cur = Nearest(from, jumpRange, hit);
            yield return new WaitForSeconds(HopGap);
        }
    }

    Component Nearest(Vector3 p, float r, HashSet<Component> skip)
    {
        Component best = null; float bd = float.MaxValue;
        foreach (Component c in SkillEffects.OpponentsIn(caster, p, r))
        {
            if (skip.Contains(c) || Gone(c)) continue;
            float d = Vector2.Distance(p, c.transform.position);
            if (d < bd) { bd = d; best = c; }
        }
        return best;
    }
    static bool Gone(Component c) => c == null || (c is EnemyController e && e.IsDeadNow);

    // ─── 敵（魔術師）：プレイヤーの回る武器を順に跳ねて縛り、最後に結晶に落ちる ───
    IEnumerator EnemyChain()
    {
        yield return new WaitForSeconds(0.08f);
        Transform t = NearestOpponent();
        if (t == null) yield break;
        List<WeaponBase> ws = new List<WeaponBase>();
        if (WeaponSlotManager.Instance != null)
            foreach (WeaponBase w in WeaponSlotManager.Instance.ActiveWeapons)
                if (w != null && w.gameObject.activeInHierarchy) ws.Add(w);
        // 魔術師に近い武器から、次は今の所に近い武器へ（一筆書き）
        Vector3 from = Tip();
        int hops = Mathf.Min(ws.Count, Jumps[I(currentLevel)] - 1);
        for (int i = 0; i < hops; i++)
        {
            WeaponBase best = null; float bd = float.MaxValue;
            foreach (WeaponBase w in ws) { if (w == null) continue; float d = Vector2.Distance(from, w.transform.position); if (d < bd) { bd = d; best = w; } }
            if (best == null) break;
            ws.Remove(best);
            Vector3 to = best.transform.position;
            yield return Bolt(from, to, 0.13f, 1f, true);
            if (best != null) { best.Hinder(0.1f, enemyWeaponStop); StartCoroutine(Bound(best.transform, enemyWeaponStop)); Spark(to, false); }
            from = to;
            yield return new WaitForSeconds(HopGap);
        }
        // 最後に結晶へ落ちる
        if (t == null) yield break;
        Vector3 hitAt = t.position + Vector3.up * 0.3f;
        yield return Bolt(from, hitAt, 0.15f, 1.2f, true);
        Spark(hitAt, true);
        PlayerController pc = t.GetComponent<PlayerController>();
        float dmg = (LevelData != null ? CalculateDamage(LevelData) : 10f) * enemyDamageScale;
        if (pc != null) SkillEffects.Damage(caster, pc, dmg);
    }

    // 縛られた武器：小さな光の輪がまとわりつき、ぱちぱちと光る（止まっている間）
    IEnumerator Bound(Transform w, float sec)
    {
        SpriteRenderer ring = SkillFx.Make("ChainBind", SkillFx.TargetRing, w.position, 0.55f, SkillFx.A(SkillFx.WarnColor(color), 0.9f), "Effect", 30);
        for (float k = 0f; k < sec && w != null; k += Time.deltaTime)
        {
            ring.transform.position = w.position;
            ring.transform.rotation = Quaternion.Euler(0f, 0f, k * 360f);
            ring.color = SkillFx.A(ring.color, 0.9f * Mathf.Clamp01((sec - k) / 0.2f));
            if (Random.value < 0.12f) StartCoroutine(Bolt(w.position, w.position + (Vector3)(Random.insideUnitCircle.normalized * 0.3f), 0.05f, 0.5f, false));
            yield return null;
        }
        Destroy(ring.gameObject);
    }

    // 当たった所：白い光の輪と火花（大きい時は少し揺れる）
    void Spark(Vector3 p, bool big)
    {
        SkillFx.Burst(p, 0.15f, big ? 1.1f : 0.75f, SkillFx.A(Color.white, 0.95f), 0.14f, null, "Effect", 26);
        SkillFx.Burst(p, 0.2f, big ? 0.9f : 0.6f, SkillFx.A(color, 0.8f), 0.2f, SkillFx.Glow, "Effect", 25);
        SkillParticles.Burst(p, color, big ? 10 : 6, 2.6f, 0.25f, 0.06f);
        if (big) CameraShake.Shake(0.05f, 0.1f);
    }

    // ─── 光の筋（ドットの折れ線）：a → b へ一瞬で走り（grow 秒）、白く光ってから細い残光になって消える ───
    //   width：太さの倍率　linger：残光を残すか
    IEnumerator Bolt(Vector3 a, Vector3 b, float grow, float width, bool linger)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        if (len < 0.01f) yield break;
        int n = Mathf.Clamp(Mathf.RoundToInt(len / 0.28f), 2, 14);
        Vector3 side = new Vector3(-d.y, d.x, 0f) / len;
        Vector3[] pts = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n;
            float off = (i == 0 || i == n) ? 0f : Random.Range(-0.16f, 0.16f) * Mathf.Min(1f, len / 1.2f);
            pts[i] = Snap(a + d * u + side * off);
        }
        List<SpriteRenderer> core = new List<SpriteRenderer>(), glow = new List<SpriteRenderer>();
        for (int i = 0; i < n; i++)
        {
            core.Add(SkillFx.Make("ChainCore", SkillFx.Square, pts[i], 0.01f, SkillFx.A(Color.white, 0f), "Effect", 24));
            glow.Add(SkillFx.Make("ChainGlow", SkillFx.Square, pts[i], 0.01f, SkillFx.A(color, 0f), "Effect", 23));
        }
        float total = grow + (linger ? 0.28f : 0.08f);
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            float reach = Mathf.Clamp01(t / grow) * n;   // 何本目まで走ったか
            float after = Mathf.Max(0f, t - grow);
            float fade = linger ? Mathf.Clamp01(1f - after / 0.28f) : Mathf.Clamp01(1f - after / 0.08f);
            float flick = 0.75f + 0.25f * Mathf.Sin(t * 90f);
            for (int i = 0; i < n; i++)
            {
                float seg = Mathf.Clamp01(reach - i);
                Vector3 p0 = pts[i], p1 = Vector3.Lerp(pts[i], pts[i + 1], seg);
                Place(core[i], p0, p1, (2f / 32f) * width * (after > 0f ? Mathf.Lerp(1f, 0.5f, 1f - fade) : 1f));
                Place(glow[i], p0, p1, (5f / 32f) * width * (after > 0f ? fade : 1f));
                float on = seg > 0f ? 1f : 0f;
                core[i].color = SkillFx.A(Color.Lerp(color, Color.white, fade), on * fade * flick);
                glow[i].color = SkillFx.A(color, on * 0.55f * fade * flick);
            }
            yield return null;
        }
        foreach (SpriteRenderer s in core) if (s != null) Destroy(s.gameObject);
        foreach (SpriteRenderer s in glow) if (s != null) Destroy(s.gameObject);
    }
    static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);
    static void Place(SpriteRenderer s, Vector3 a, Vector3 b, float w)
    {
        Vector3 d = b - a;
        s.transform.position = (a + b) * 0.5f;
        s.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        s.transform.localScale = new Vector3(Mathf.Max(0.001f, d.magnitude + 1f / 32f), Mathf.Max(1f / 32f, w), 1f);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (circle != null) Destroy(circle.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("使う時", $"近くに敵が{triggerCount}体以上"));
        o.Add(("跳ねる", $"{Jumps[I(level)]}体（跳ねるたびに{Mathf.RoundToInt((1f - falloff) * 100f)}%弱く）"));
        o.Add(("ひるみ", Sec(Flinch[I(level)])));
    }
}
