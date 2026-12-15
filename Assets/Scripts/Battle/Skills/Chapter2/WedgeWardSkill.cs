using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-15 楔の結界（樹の巫女。2 章 8 面。開発者「巫女は結界的な能力」「ほとんど無敵なのは巫女のスキル」）発動
//   若木の楔が 3 本、1 本ずつ地面に刺さり、楔から楔へ光の線が引かれ、葉の魔法陣が組み上がって結界になる。
//   自分：結晶の周り（半径 1.6）に結界。中に入った敵の弾がほぼ止まるほど遅くなる（0.15→0.08 倍）。4→6 秒。弾は消さない（敵のスキルは防がない決まり）
//   敵（樹の巫女）：ひざをついて祈る（1.2 秒）→ 巫女と守り人を囲む結界（4 秒）。中の敵が外から受けるダメージは 1 割（ほぼ無敵）。
//     崩し方：楔（壊せる。1 本でも壊れると結界は消える）／回る武器が結界の中まで届いていれば、その武器のダメージは減らない／守り人が踏み込んで外へ出た時
public class WedgeWardSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Duration | SkillChannel.Range;
    protected override bool StunCancelsWindup => true;
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.5f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Kneel;
    protected override float DefaultEnemyWindup => 1.2f;
    protected override MagicCircleTextures.Style? CastCircle => null;   // 自前（楔 → 線 → 葉の魔法陣）
    protected override Color SkillColor => color;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;

    [Header("=== 楔の結界 ===")]
    public float radius = 1.6f;
    [Tooltip("敵（巫女）：結界の秒・中の敵が外から受けるダメージの倍率・楔 1 本の HP（巫女の最大 HP に対して）")]
    public float enemyDuration = 4f;
    public float enemyTaken = 0.1f;
    public float pegHpRate = 0.07f;
    public Color color = new Color(0.62f, 1f, 0.6f, 0.95f);

    static readonly float[] BulletMul = { 0.15f, 0.13f, 0.12f, 0.1f, 0.08f };
    static readonly float[] Dur = { 4f, 4.5f, 5f, 5.5f, 6f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    bool active;
    public override void CollectHighlights(List<Component> into) { }
    protected override bool AIWantsToCast() => CasterAlive && !active && NearestOpponent(8f) != null;

    // ━━━ 絵（コードで描くドット）━━━
    static Sprite pegSprite, pixel;
    public static Sprite PegSprite
    {
        get
        {
            if (pegSprite != null) return pegSprite;
            string[] rows = {
                "...g...", "..gGg..", ".gGGGg.", "..gGg..", "..wWw..", ".wWWWw.", ".wWrWw.", ".wrRrw.", ".wWrWw.",
                ".wWWWw.", ".wWrWw.", ".wrRrw.", ".wWrWw.", ".wWWWw.", "..wWw..", "..wWw..", "...w...", "...w...",
            };
            Color32 g = new Color32(40, 110, 55, 255), G = new Color32(120, 215, 110, 255), w = new Color32(92, 62, 38, 255),
                    W = new Color32(196, 160, 110, 255), r = new Color32(90, 220, 150, 255), R = new Color32(225, 255, 225, 255);
            return pegSprite = Draw(rows, c => c == 'g' ? g : c == 'G' ? G : c == 'w' ? w : c == 'W' ? W : c == 'r' ? r : c == 'R' ? R : new Color32(0, 0, 0, 0), new Vector2(0.5f, 0f));
        }
    }
    static Sprite Draw(string[] rows, System.Func<char, Color32> pal, Vector2 pivot)
    {
        int H = rows.Length, W = rows[0].Length;
        Color32[] px = new Color32[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = pal(rows[H - 1 - y][x]);
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, W, H), pivot, 32f);
    }
    // 楔の文字の光（脈打つ）
    public static SpriteRenderer MakeRune(Transform parent, Color c)
    {
        SpriteRenderer s = SkillFx.Make("PegRune", SkillFx.Square, parent.position, 2f / 32f, SkillFx.A(c, 0.8f), "Effect", 12, parent);
        s.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        return s;
    }

    // ━━━ ため ━━━
    MagicCircleFx castCircle;
    SkillRangeMark rangeMark;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = IsEnemyCast ? base.BeginChargeFx(duration) : null;
        if (castCircle != null) castCircle.Close();
        castCircle = MagicCircleFx.Spawn(CasterPosition, 1.1f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Leaf, duration + 0.4f, CasterTransform, "Shadow", 9, buildTime: duration * 0.9f);
        if (IsEnemyCast)
        {
            Area(out Vector3 ctr, out float r);
            rangeMark = SkillFx.GroundRing(ctr, r, SkillFx.A(color, 0.5f), duration);
        }
        return c;
    }
    protected override void OnChargeCancelled()
    {
        if (castCircle != null) { SkillBreakFx.Shatter(castCircle.transform.position, color); castCircle.Close(); castCircle = null; }
        if (rangeMark != null) { rangeMark.Close(); rangeMark = null; }
    }

    // 敵（巫女）：守り人が近くにいれば 2 人を囲む。いなければ巫女だけ
    EnemyController Self => caster is EnemySkillCaster ec ? ec.Enemy : null;
    EnemyController Knight()
    {
        EnemyController self = Self;
        if (self == null) return null;
        BossMovement bm = self.GetComponent<BossMovement>();
        EnemyController k = bm != null ? bm.PartnerNow : null;
        if (k != null && !k.IsDeadNow && Vector2.Distance(k.transform.position, self.transform.position) <= 4f) return k;
        return null;
    }
    void Area(out Vector3 center, out float r)
    {
        center = CasterPosition; r = radius * Engrave.RangeMul;
        if (!IsEnemyCast) return;
        r = 1.4f;
        EnemyController k = Knight();
        if (k == null) return;
        Vector3 a = CasterPosition, b = k.transform.position;
        center = (a + b) * 0.5f; center.z = 0f;
        r = Mathf.Clamp(Vector2.Distance(a, b) * 0.5f + 0.95f, 1.4f, 2.6f);
    }

    protected override void OnActivate()
    {
        if (rangeMark != null) { rangeMark.Close(); rangeMark = null; }
        Area(out Vector3 center, out float r);
        float d = IsEnemyCast ? enemyDuration : Dur[I(currentLevel)] * Engrave.DurationMul;
        if (!IsEnemyCast) HoldCooldown(d + 1f);
        StartCoroutine(Ward(center, r, d));
    }

    // ━━━ 結界：楔が 1 本ずつ刺さる → 楔から楔へ光の線 → 葉の魔法陣 → 続く → 崩れる ━━━
    IEnumerator Ward(Vector3 center, float r, float d)
    {
        active = true;
        MagicCircleFx under = castCircle; castCircle = null;
        bool enemy = IsEnemyCast;
        EnemyController self = Self;
        float pegHp = self != null ? self.maxHP * pegHpRate : 50f;
        Vector3[] at = new Vector3[3];
        for (int k = 0; k < 3; k++)
        {
            float a = (90f + k * 120f) * Mathf.Deg2Rad;
            at[k] = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.85f, 0f) * r;
        }
        WedgePeg[] pegs = new WedgePeg[3];
        SpriteRenderer[] fakes = new SpriteRenderer[3];
        // 楔が上から刺さる（0.14 秒ずつ）
        for (int k = 0; k < 3; k++)
        {
            if (enemy && (self == null || self.IsDeadNow)) { Cleanup(pegs, fakes, null, under); active = false; yield break; }
            SpriteRenderer fall = SkillFx.Make("PegFall", PegSprite, at[k] + Vector3.up * 1.4f, 1f, Color.white, "Effect", 12);
            SkillFx.SetLongestSide(fall, 18f / 32f * 1.25f);
            for (float t = 0f; t < 1f && fall != null; t += Time.deltaTime / 0.12f)
            {
                fall.transform.position = at[k] + Vector3.up * 1.4f * (1f - t * t);
                yield return null;
            }
            Destroy(fall.gameObject);
            if (enemy) pegs[k] = WedgePeg.Spawn(at[k], pegHp, color);
            else
            {
                fakes[k] = SkillFx.Make("Peg", PegSprite, at[k], 1f, Color.white, "Enemy", 0);
                SkillFx.SetLongestSide(fakes[k], 18f / 32f * 1.25f);
                MakeRune(fakes[k].transform, color).transform.localPosition = new Vector3(0f, 0.42f / 1.25f * 1.25f, 0f);
            }
            SkillFx.Burst(at[k] + Vector3.up * 0.05f, 0.2f, 0.9f, SkillFx.A(Color.white, 0.9f), 0.18f, null, "Shadow", 10);
            SkillParticles.Burst(at[k], new Color(0.7f, 0.56f, 0.38f, 0.9f), 8, 1.8f, 0.35f, 0.08f, 1.5f);
            SkillParticles.Burst(at[k] + Vector3.up * 0.5f, Color.Lerp(color, Color.white, 0.4f), 4, 1.2f, 0.4f, 0.06f, -0.5f);
            CameraShake.Shake(0.03f, 0.07f);
            Sound.Play(Sound.SkillAuto, 0.7f);
            yield return new WaitForSeconds(0.04f);
        }
        // 楔から楔へ光の線（地面）と、腰の高さの線（壁）
        Line[] lines = new Line[3];
        for (int k = 0; k < 3; k++) lines[k] = new Line(at[k], at[(k + 1) % 3], color);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
        {
            for (int k = 0; k < 3; k++) lines[k].Set(UiFx.OutCubic(t), 1f);
            yield return null;
        }
        for (int k = 0; k < 3; k++) lines[k].Set(1f, 1f);
        if (under != null) under.Close();
        MagicCircleFx circle = MagicCircleFx.Spawn(center, r * 2f, SkillFx.A(color, 0.7f), MagicCircleTextures.Style.Leaf, d + 0.5f, null, "Shadow", 8, buildTime: 0.35f);
        SkillFx.Burst(center, r * 1.6f, r * 2.2f, SkillFx.A(Color.white, 0.6f), 0.25f, null, "Shadow", 9);

        // 効き目
        List<(SkillStatus st, SkillStatus.IncomingFilter f)> filters = new List<(SkillStatus, SkillStatus.IncomingFilter)>();
        if (enemy)
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || e.isObjective) continue;
                if (Vector2.Distance(e.transform.position, center) > r + 3f) continue;
                EnemyController who = e;
                float lastFx = 0f;
                SkillStatus.IncomingFilter f = (dmg, pierce) =>
                {
                    if (who == null || !Inside(who.transform.position, center, r)) return dmg;
                    WeaponBase w = HitContext.IsWeaponHit ? HitContext.weapon : null;
                    if (w != null && Inside(w.transform.position, center, r)) return dmg;   // 中まで届いた武器はそのまま
                    if (Time.time - lastFx > 0.15f) { lastFx = Time.time; Blocked(who.transform.position); }
                    return dmg * enemyTaken;
                };
                SkillStatus st = SkillStatus.Of(e);
                st.AddFilter(f);
                filters.Add((st, f));
            }
        HashSet<WeaponProjectile> slowed = new HashSet<WeaponProjectile>();
        float mul = BulletMul[I(currentLevel)];
        bool broke = false;
        for (float t = 0f; t < d; t += Time.deltaTime)
        {
            if (enemy)
            {
                if (self == null || self.IsDeadNow) { broke = true; break; }
                foreach (WedgePeg p in pegs) if (p == null || p.Broken) { broke = true; break; }
                if (broke) break;
            }
            else
            {
                foreach (WeaponProjectile p in WeaponProjectile.Active)
                {
                    if (p == null || !p.isEnemyProjectile || !Inside(p.transform.position, center, r)) continue;
                    p.Slow(mul, 0.15f);
                    if (slowed.Add(p))
                    {
                        SkillFx.Burst(p.transform.position, 0.15f, 0.55f, SkillFx.A(color, 0.9f), 0.2f, null, "Effect", 14);
                        SkillParticles.Burst(p.transform.position, Color.Lerp(color, Color.white, 0.4f), 3, 0.8f, 0.3f, 0.05f, 0f);
                    }
                }
            }
            float left = d - t;
            float blink = left < 1f ? (Mathf.Sin(t * 26f) > 0f ? 1f : 0.35f) : 1f;
            for (int k = 0; k < 3; k++) lines[k].Set(1f, blink * (0.85f + 0.15f * Mathf.Sin(t * 5f + k)));
            yield return null;
        }

        foreach (var x in filters) if (x.st != null) x.st.RemoveFilter(x.f);
        // 崩れる：壊れた時は線が砕けて散る。時間切れは静かにほどける
        for (int k = 0; k < 3; k++) lines[k].Shatter(broke);
        if (circle != null) circle.Close();
        if (broke) { CameraShake.Shake(0.05f, 0.1f); SkillFx.Burst(center, r * 2f, r * 2.4f, SkillFx.A(Color.white, 0.7f), 0.2f, null, "Shadow", 9); }
        Cleanup(pegs, fakes, lines, null);
        active = false;
    }

    static bool Inside(Vector3 p, Vector3 c, float r) => Vector2.Distance(p, c) <= r;

    // 外からの攻撃を結界が受け止めた：葉の形の光が一瞬
    void Blocked(Vector3 pos)
    {
        Vector3 p = pos + Vector3.up * 0.35f;
        SkillFx.Burst(p, 0.4f, 0.85f, SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 0.9f), 0.18f, null, "Effect", 14);
        SkillParticles.Burst(p, color, 2, 0.8f, 0.3f, 0.05f, 0f);
    }

    void Cleanup(WedgePeg[] pegs, SpriteRenderer[] fakes, Line[] lines, MagicCircleFx under)
    {
        foreach (WedgePeg p in pegs) if (p != null && !p.Broken) p.Remove();
        foreach (SpriteRenderer f in fakes) if (f != null) StartCoroutine(Sink(f));
        if (under != null) under.Close();
    }
    IEnumerator Sink(SpriteRenderer f)
    {
        Vector3 from = f.transform.position;
        SkillParticles.Burst(from + Vector3.up * 0.1f, new Color(0.7f, 0.55f, 0.35f, 0.85f), 5, 1f, 0.3f, 0.06f, 1f);
        for (float t = 0f; t < 1f && f != null; t += Time.deltaTime / 0.3f)
        {
            f.transform.position = from + Vector3.down * 0.3f * t;
            f.color = SkillFx.A(Color.white, 1f - t);
            yield return null;
        }
        if (f != null) Destroy(f.gameObject);
    }

    // 楔から楔への光の線：地面の線（体の後ろ）＋ 腰の高さの細い線（壁の上の縁）
    class Line
    {
        readonly SpriteRenderer ground, top;
        readonly Vector3 a, b; readonly Color c;
        public Line(Vector3 a, Vector3 b, Color c)
        {
            this.a = a; this.b = b; this.c = c;
            ground = SkillFx.Make("WardLine", SkillFx.Square, a, 1f, SkillFx.A(c, 0f), "Shadow", 10);
            top = SkillFx.Make("WardTop", SkillFx.Square, a, 1f, SkillFx.A(Color.white, 0f), "Effect", 3);
        }
        public void Set(float grow, float alpha)
        {
            Place(ground, a, Vector3.Lerp(a, b, grow), 3f / 32f, SkillFx.A(Color.Lerp(c, Color.white, 0.3f), 0.9f * alpha));
            Place(top, a + Vector3.up * 0.45f, Vector3.Lerp(a, b, grow) + Vector3.up * 0.45f, 1f / 32f, SkillFx.A(Color.Lerp(c, Color.white, 0.6f), 0.55f * alpha * grow));
        }
        static void Place(SpriteRenderer s, Vector3 p, Vector3 q, float w, Color col)
        {
            if (s == null) return;
            Vector3 d = q - p;
            s.transform.position = (p + q) * 0.5f;
            s.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            Vector2 n = s.sprite.bounds.size;
            s.transform.localScale = new Vector3(Mathf.Max(0.001f, d.magnitude) / n.x, w / n.y, 1f);
            s.color = col;
        }
        public void Shatter(bool broke)
        {
            if (broke)
                for (int i = 0; i <= 6; i++)
                    SkillParticles.Burst(Vector3.Lerp(a, b, i / 6f) + Vector3.up * 0.2f, Color.Lerp(c, Color.white, 0.4f), 2, 1.4f, 0.35f, 0.06f, 1f);
            if (ground != null) Object.Destroy(ground.gameObject);
            if (top != null) Object.Destroy(top.gameObject);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (castCircle != null) castCircle.Close();
        if (rangeMark != null) rangeMark.Close();
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("結界", $"半径{radius:0.#}・{Sec(Dur[i])}"));
        o.Add(("中の敵の弾", "速さ" + Mul(BulletMul[i])));
    }
}
