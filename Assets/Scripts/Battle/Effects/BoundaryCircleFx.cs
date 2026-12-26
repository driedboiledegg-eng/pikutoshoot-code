using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-25 境の陣（渡らずの縄。使い手の足元の大きな魔法陣）
//   組み上がり方：綯った縄の輪を光のペンがなぞる → 杭が 5 本、1 本ずつカチッと立つ → 杭から杭へ縄が渡る → 全部つながると真ん中の葉が灯って白く光る
//   続く間：薄くなってゆっくり回る　Pulse：引っかかるたびに光る　Close：縄がほどけ、杭が抜けて消える
//   地面に描く（"Shadow"）。使い手に付いていく
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BoundaryCircleFx : MonoBehaviour
{
    const int P = 5;
    SpriteRenderer ring, core, glow, pen;
    readonly SpriteRenderer[] pegs = new SpriteRenderer[P], ropes = new SpriteRenderer[P], shine = new SpriteRenderer[P];
    readonly bool[] stood = new bool[P];
    Color color; float dia, draw, t, flash, idle, spin, closeAt = -1f; bool done; Transform follow; Vector3 offset;
    static Material drawMat; static MaterialPropertyBlock mpb;

    public static BoundaryCircleFx Spawn(Vector3 pos, float diameter, Color color, float drawTime, Transform follow)
    {
        GameObject g = new GameObject("BoundaryCircle_Auto");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        BoundaryCircleFx f = g.AddComponent<BoundaryCircleFx>();
        f.color = color; f.dia = diameter; f.draw = Mathf.Max(0.2f, drawTime); f.follow = follow;
        if (follow != null) f.offset = g.transform.position - follow.position;
        const string L = "Shadow"; Color c0 = SkillFx.A(color, 0f); Vector3 p = g.transform.position; Transform tr = g.transform;
        f.glow = SkillFx.Make("Glow", SkillFx.Glow, p, diameter * 1.15f, c0, L, 1, tr);
        f.ring = SkillFx.Make("Ring", MagicCircleTextures.Get(MagicCircleTextures.Style.Boundary, MagicCircleTextures.Layer.Outer), p, diameter, c0, L, 2, tr);
        f.core = SkillFx.Make("Core", MagicCircleTextures.Get(MagicCircleTextures.Style.Boundary, MagicCircleTextures.Layer.Core), p, diameter, c0, L, 5, tr);
        f.pen = SkillFx.Make("Pen", SkillFx.Square, p, 0.12f, c0, L, 8, tr);
        if (drawMat == null) { Shader sh = Shader.Find("Custom/CircleDraw"); if (sh != null) drawMat = new Material(sh); }
        if (drawMat != null) f.ring.sharedMaterial = drawMat;
        for (int i = 0; i < P; i++)
        {
            f.shine[i] = SkillFx.Make("RopeGlow", SkillFx.Square, p, 0.1f, c0, L, 3, tr);
            f.ropes[i] = SkillFx.Make("Rope", SkillFx.Square, p, 0.1f, c0, L, 4, tr);
            f.pegs[i] = SkillFx.Make("Peg", PegSprite, p, 0.1f, c0, L, 6, tr);
        }
        return f;
    }

    public void Pulse(float power = 1f) => flash = Mathf.Max(flash, power);
    public void Settle() { if (idle <= 0f) idle = 0.0001f; }   // 放った後：薄くなって残る
    public void Close() { if (closeAt < 0f) closeAt = t; }

    Vector3 PegAt(int i, float r) { float a = (90f + spin - i * 360f / P) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r; }

    void LateUpdate()
    {
        float dt = Time.deltaTime; t += dt;
        if (follow != null) transform.position = follow.position + offset; else if (closeAt < 0f && offset != Vector3.zero) Close();
        float k = Mathf.Clamp01(t / draw), close = closeAt >= 0f ? Mathf.Clamp01((t - closeAt) / 0.4f) : 0f;
        if (idle > 0f) idle = Mathf.Min(1f, idle + dt * 1.5f);
        flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
        spin -= (done ? 14f : 0f) * dt + close * 200f * dt;
        float vis = (1f - close) * Mathf.Lerp(1f, 0.5f, idle), white = Mathf.Clamp01(flash * 0.8f), D = dia * (1f + 0.05f * flash);
        Color C(float a, float w = 0f) => SkillFx.A(Color.Lerp(color, Color.white, Mathf.Max(w, white)), Mathf.Clamp01(a * vis + flash * 0.25f * (1f - close)));

        // 縄の輪（0〜42%）：ペンが上から時計回りに一周
        float rk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.42f));
        SkillFx.SetDiameter(ring, D); ring.color = C(1f); ring.transform.localRotation = Quaternion.Euler(0f, 0f, spin);
        if (drawMat != null)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            ring.GetPropertyBlock(mpb);
            mpb.SetFloat("_Prog", close > 0f ? Mathf.Max(0.001f, 1f - close) : rk >= 1f ? 1.0001f : Mathf.Max(0.001f, rk)); mpb.SetFloat("_Mode", 0f); mpb.SetFloat("_Start", 90f);
            mpb.SetFloat("_Dir", 1f); mpb.SetFloat("_Steps", 1f); mpb.SetFloat("_Edge", 0.1f);
            ring.SetPropertyBlock(mpb);
        }
        float pa = (90f - rk * 360f) * Mathf.Deg2Rad;
        pen.transform.position = transform.position + new Vector3(Mathf.Cos(pa), Mathf.Sin(pa), 0f) * D * 0.47f;
        pen.color = new Color(1f, 1f, 1f, rk < 1f && close <= 0f ? 1f : 0f);
        if (rk < 1f && Time.frameCount % 3 == 0) SkillParticles.Burst(pen.transform.position, Color.Lerp(color, Color.white, 0.5f), 2, 0.7f, 0.35f, 0.07f);

        // 杭（30〜66%）と、杭から杭への縄（48〜90%）
        float r = D * 0.355f;
        for (int i = 0; i < P; i++)
        {
            float pk = Mathf.Clamp01((k - 0.30f - i * 0.075f) / 0.06f);
            Vector3 at = transform.position + PegAt(i, r * (1f + 0.35f * (1f - pk) + 0.3f * close));   // 外から内へ打ち込まれる
            pegs[i].transform.position = at;
            pegs[i].transform.localScale = Vector3.one * (dia / 2.7f) * (pk <= 0f ? 0f : 1f + 0.5f * (1f - pk));
            pegs[i].transform.rotation = Quaternion.Euler(0f, 0f, spin - i * 360f / P);
            pegs[i].color = C(pk, 0.45f);
            if (pk >= 1f && !stood[i])
            {
                stood[i] = true;
                SkillFx.Burst(at, 0.1f, 0.7f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.9f), 0.2f, null, "Shadow", 7);
                SkillParticles.Burst(at, color, 5, 1.6f, 0.3f, 0.06f);
            }
            float lk = Mathf.Clamp01((k - 0.48f - i * 0.075f) / 0.12f) * (1f - close);
            Vector3 p0 = transform.position + PegAt(i, r * 0.93f), p1 = transform.position + PegAt((i + 1) % P, r * 0.93f), e = Vector3.Lerp(p0, p1, UiFx.OutCubic(lk));
            Line(shine[i], p0, e, 0.13f, C(lk > 0f ? 0.35f : 0f)); Line(ropes[i], p0, e, 0.045f, C(lk > 0f ? 1f : 0f, 0.3f));
        }

        // 真ん中の葉（88〜100%）
        float ck = Mathf.Clamp01((k - 0.88f) / 0.12f);
        SkillFx.SetDiameter(core, D * Mathf.Lerp(0.4f, 1f, UiFx.OutBack(ck)) * (1f - 0.5f * close)); core.color = C(ck);
        glow.color = SkillFx.A(color, (0.28f * k + 0.5f * flash) * vis); SkillFx.SetDiameter(glow, D * 1.15f);
        if (!done && k >= 1f)
        {
            done = true;
            if (closeAt < 0f) { flash = 1f; SkillFx.Burst(transform.position, dia * 0.85f, dia * 1.35f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.85f), 0.35f); SkillParticles.Burst(transform.position, color, 14, 2.4f, 0.45f, 0.1f); }
        }
        if (close >= 1f) Destroy(gameObject);
    }

    static void Line(SpriteRenderer s, Vector3 a, Vector3 b, float w, Color c)
    {
        Vector3 d = b - a; s.transform.position = (a + b) * 0.5f; s.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        s.transform.localScale = new Vector3(Mathf.Max(0.001f, d.magnitude), w, 1f); s.color = c;
    }

    // 杭（矢羽の付いた矢を打ち込んだ形。先は下）。白で描いて色は掛ける
    static Sprite peg;
    public static Sprite PegSprite
    {
        get
        {
            if (peg != null) return peg;
            string[] rows =
            {
                "#...#...#", "##..#..##", "###.#.###", ".##+#+##.", "..#+#+#..", "...+#+...", "...###...", "..#####..", "..+++++..", "...##+...",
                "...##+...", "...##+...", "...##+...", "...##+...", "..#####..", "..+++++..", "...##+...", "...##+...", "...##+...", "....#....",
            };
            int w = rows[0].Length, h = rows.Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : rows[y][x] == '+' ? new Color(0.62f, 0.62f, 0.68f, 1f) : new Color(1f, 1f, 1f, 0f));
            tex.Apply();
            return peg = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 40f);
        }
    }
}
