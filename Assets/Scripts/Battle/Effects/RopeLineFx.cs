using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-25 渡らずの縄：2 本の杭の間に張った光の縄（浅瀬の弓長のスキル NoCrossRopeSkill）
//   縄は 33 個の点のばね（張った弦）。Hold で引っかかった物に引かれ、放すと震えて戻る
//   見た目：ぼんやりした光 → 綯った縄（斜めの目が流れる）→ 白い芯。縄から下へ、文字の流れる薄い光の幕が垂れる
//   Knot：結び布（白い布が 2 枚垂れる）が 1 つ付く　Wrap：捕まえた物に縄が 2 巻き　Snap：切れて両側の杭へ縮む　Tighten：光って細かく震える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class RopeLineFx : MonoBehaviour
{
    const int N = 33;
    const float Step = 1f / 240f, Tension = 9000f, Damp = 7f;

    class Strand { public LineRenderer glow, body, core; }
    class HoldInfo { public int node; public Transform who; public float until, max; public Vector2 pull; }
    class KnotInfo { public float u; public Transform root; public SpriteRenderer sr; public float swing, vel, age; }
    class WrapInfo { public Transform who; public float until, radius, age; public LineRenderer[] loops; }

    Vector3 a, b;
    readonly Vector2[] off = new Vector2[N], vel = new Vector2[N];
    readonly Vector3[] pts = new Vector3[N];
    readonly List<HoldInfo> holds = new List<HoldInfo>();
    readonly List<KnotInfo> knots = new List<KnotInfo>();
    readonly List<WrapInfo> wraps = new List<WrapInfo>();
    Strand left, right;
    Mesh veil; MeshRenderer veilR; Vector3[] vv; Color[] vc; Vector2[] vu;
    Color color;
    float t, growTime, veilHeight, flash, tight, closeAt = -1f, snapAt = -1f, snapU = 0.5f, acc;
    const float SnapTime = 0.42f, CloseTime = 0.3f;

    public int Knots => knots.Count;
    public Vector3 A => a;
    public Vector3 B => b;
    public bool Ending => closeAt >= 0f || snapAt >= 0f;
    public float Grown => Mathf.Clamp01(t / growTime);

    public static RopeLineFx Spawn(Vector3 a, Vector3 b, Color color, float growTime = 0.25f, float veilHeight = 0.85f)
    {
        GameObject g = new GameObject("RopeLine_Auto");
        RopeLineFx f = g.AddComponent<RopeLineFx>();
        f.color = color; f.growTime = Mathf.Max(0.05f, growTime); f.veilHeight = veilHeight;
        f.SetEnds(a, b);
        f.left = f.MakeStrand("L"); f.right = f.MakeStrand("R");
        f.MakeVeil();
        f.Refresh();
        return f;
    }

    public void SetEnds(Vector3 na, Vector3 nb) { na.z = 0f; nb.z = 0f; a = na; b = nb; }
    public Vector3 At(float u)
    {
        float x = Mathf.Clamp01(u) * (N - 1); int i = Mathf.Min(N - 2, (int)x);
        return Vector3.Lerp(pts[i], pts[i + 1], x - i);
    }
    // 点 p に一番近い所（0〜1）と、そこまでの距離・どちら側か（＋−）
    public float Project(Vector3 p, out float dist, out float side)
    {
        Vector2 d = b - a, q = p - a;
        float len2 = Mathf.Max(0.0001f, d.sqrMagnitude), u = Vector2.Dot(q, d) / len2;
        side = d.x * q.y - d.y * q.x;
        dist = Vector2.Distance(p, (Vector2)a + d * Mathf.Clamp01(u));
        return u;
    }

    // 引っかかる：who に引かれる（max まで）。seconds たつと放れて震える
    public void Hold(Transform who, float u, float seconds, float max = 0.55f)
        => holds.Add(new HoldInfo { who = who, node = Mathf.Clamp(Mathf.RoundToInt(u * (N - 1)), 2, N - 3), until = t + seconds, max = max });
    // はじく：近くの点を push の向きへ動かす
    public void Pluck(float u, Vector2 push)
    {
        int c = Mathf.RoundToInt(Mathf.Clamp01(u) * (N - 1));
        for (int i = 1; i < N - 1; i++) vel[i] += push * Mathf.Exp(-(i - c) * (i - c) / 8f);
    }
    public void Flash(float power = 1f) => flash = Mathf.Max(flash, power);
    public void Tighten(float power) => tight = power;

    public void Knot(float u)
    {
        u = Mathf.Clamp(u, 0.06f, 0.94f);
        foreach (KnotInfo o in knots) if (Mathf.Abs(o.u - u) < 0.055f) u = Mathf.Clamp(o.u + (u >= o.u ? 0.06f : -0.06f), 0.06f, 0.94f);   // 重ならないように少しずらす
        SpriteRenderer sr = SkillFx.Make("Knot", ClothSprite, At(u), 0.1f, Color.white, "Effect", 9, transform);
        knots.Add(new KnotInfo { u = u, root = sr.transform, sr = sr, vel = Random.Range(-400f, 400f) });
    }
    public void Wrap(Transform who, float radius, float seconds)
    {
        WrapInfo w = new WrapInfo { who = who, radius = radius, until = t + seconds, loops = new LineRenderer[2] };
        for (int i = 0; i < 2; i++) { w.loops[i] = MakeLine("Wrap", 0.07f, TwistTexture, 8); w.loops[i].positionCount = 17; }
        wraps.Add(w);
    }
    public void Snap(float u)
    {
        if (Ending) return;
        snapAt = t; snapU = Mathf.Clamp(u, 0.1f, 0.9f); flash = 1f;
        Vector3 p = At(snapU);
        SkillFx.Burst(p, 0.2f, 1.6f, SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.9f), 0.25f);
        SkillParticles.Burst(p, color, 16, 3.4f, 0.45f, 0.08f, 1f);
        Pluck(snapU, Vector2.up * 6f);
        FlyKnots();
    }
    public void Close() { if (!Ending) { closeAt = t; FlyKnots(); } }

    // 結び布がほどけて舞い落ちる
    void FlyKnots()
    {
        foreach (KnotInfo k in knots)
        {
            if (k.sr == null) continue;
            k.root.SetParent(null, true);
            k.sr.gameObject.AddComponent<RopeClothFall>().Init(k.sr);
        }
        knots.Clear();
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        t += dt; flash = Mathf.MoveTowards(flash, 0f, dt * 3.5f);
        for (int i = holds.Count - 1; i >= 0; i--)
        {
            HoldInfo h = holds[i];
            if (h.who == null || t >= h.until || Ending) { holds.RemoveAt(i); continue; }
            Vector3 rest = Vector3.Lerp(a, b, h.node / (N - 1f));
            h.pull = Vector2.ClampMagnitude(h.who.position - rest, h.max);
        }
        acc += dt;
        while (acc >= Step) { acc -= Step; Sim(); }
        Refresh();
        if (closeAt >= 0f && t > closeAt + CloseTime || snapAt >= 0f && t > snapAt + SnapTime) Destroy(gameObject);
    }

    void Sim()
    {
        for (int i = 1; i < N - 1; i++)
        {
            Vector2 f = Tension * (off[i - 1] + off[i + 1] - 2f * off[i]) - Damp * vel[i];
            vel[i] += f * Step;
        }
        for (int i = 1; i < N - 1; i++) off[i] += vel[i] * Step;
        foreach (HoldInfo h in holds) { off[h.node] = Vector2.Lerp(off[h.node], h.pull, 0.2f); vel[h.node] = Vector2.zero; }
    }

    void Refresh()
    {
        float shake = tight * 0.035f;
        for (int i = 0; i < N; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (N - 1f)) + (Vector3)off[i];
            if (shake > 0f && i > 0 && i < N - 1) p.y += Mathf.Sin(t * 90f + i * 1.7f) * shake;
            pts[i] = p;
        }
        float fade = closeAt >= 0f ? 1f - Mathf.Clamp01((t - closeAt) / CloseTime) : 1f;
        if (snapAt >= 0f)
        {
            // 切れた所から両側の杭へ縮みながら、端がはね上がって垂れる
            float s = Mathf.Clamp01((t - snapAt) / SnapTime), e = 1f - (1f - s) * (1f - s);
            float lu = snapU * (1f - e), ru = Mathf.Lerp(snapU, 1f, e);
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), edge = u <= snapU ? Mathf.Clamp01(1f - (lu - u) * 5f) : Mathf.Clamp01(1f - (u - ru) * 5f);
                pts[i] += new Vector3(0f, (Mathf.Sin(s * 9f) * 0.22f - s * 0.35f) * edge, 0f);
            }
            fade = 1f - s * s;
            Draw(left, 0f, lu, fade); Draw(right, ru, 1f, fade);
        }
        else
        {
            // 両端の杭から真ん中へ走ってつながる
            float g = UiFx.OutCubic(Grown);
            Draw(left, 0f, g >= 1f ? 1f : 0.5f * g, fade); Draw(right, 1f - 0.5f * g, 1f, g >= 1f ? 0f : fade);
        }
        DrawVeil(snapAt >= 0f ? 0f : fade * Mathf.Clamp01((t - growTime) / 0.3f));
        DrawKnots(); DrawWraps(fade);
    }

    void Draw(Strand s, float from, float to, float alpha)
    {
        bool on = alpha > 0.01f && to - from > 0.005f;
        s.glow.enabled = s.body.enabled = s.core.enabled = on;
        if (!on) return;
        int n = Mathf.Max(2, Mathf.CeilToInt((to - from) * (N - 1)) + 1);
        s.glow.positionCount = s.body.positionCount = s.core.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = At(Mathf.Lerp(from, to, i / (n - 1f)));
            s.glow.SetPosition(i, p); s.body.SetPosition(i, p); s.core.SetPosition(i, p);
        }
        float pulse = 0.85f + 0.15f * Mathf.Sin(t * 6f), hot = Mathf.Clamp01(flash + tight * 0.7f);
        Set(s.glow, SkillFx.A(color, (0.6f + 0.4f * hot) * alpha * pulse), 0.46f + 0.34f * hot);
        Set(s.body, SkillFx.A(Color.Lerp(color, Color.white, hot), alpha), 0.17f + 0.03f * hot);
        Set(s.core, SkillFx.A(Color.Lerp(color, Color.white, 0.82f), (0.35f + 0.6f * hot) * alpha), 0.025f + 0.045f * hot);
        s.body.material.mainTextureOffset = new Vector2(-t * 0.9f, 0f);
    }
    static void Set(LineRenderer l, Color c, float w) { l.startColor = l.endColor = c; l.widthMultiplier = w; }

    void DrawVeil(float alpha)
    {
        veilR.enabled = alpha > 0.01f;
        if (!veilR.enabled) return;
        Vector3 d = (b - a).normalized, down = new Vector3(d.y, -d.x, 0f);
        if (down.y > 0f) down = -down;
        float hot = Mathf.Clamp01(flash + tight * 0.6f), len = Vector3.Distance(a, b);
        for (int i = 0; i < N; i++)
        {
            float u = i / (N - 1f), wave = 0.85f + 0.15f * Mathf.Sin(t * 3f + i * 0.6f);
            vv[i * 2] = pts[i]; vv[i * 2 + 1] = pts[i] + down * (veilHeight * wave * (0.75f + 0.25f * alpha));
            Color top = SkillFx.A(Color.Lerp(color, Color.white, hot), (0.85f + 0.15f * hot) * alpha);
            vc[i * 2] = top; vc[i * 2 + 1] = SkillFx.A(color, 0f);
            float x = u * len / 1.4f + t * 0.22f;
            vu[i * 2] = new Vector2(x, 1f); vu[i * 2 + 1] = new Vector2(x, 0f);
        }
        veil.vertices = vv; veil.colors = vc; veil.uv = vu; veil.RecalculateBounds();
    }

    void DrawKnots()
    {
        foreach (KnotInfo k in knots)
        {
            k.age += Time.deltaTime;
            Vector3 p = At(k.u);
            int i = Mathf.Clamp(Mathf.RoundToInt(k.u * (N - 1)), 1, N - 2);
            k.vel += (-k.swing * 160f - vel[i].x * 60f - k.vel * 5f) * Mathf.Min(Time.deltaTime, 0.05f);
            k.swing = Mathf.Clamp(k.swing + k.vel * Mathf.Min(Time.deltaTime, 0.05f), -45f, 45f);
            k.root.position = p; k.root.rotation = Quaternion.Euler(0f, 0f, k.swing);
            float s = UiFx.OutBack(Mathf.Clamp01(k.age / 0.18f)) * 1.15f;
            k.root.localScale = new Vector3(s, s, 1f);
            k.sr.color = Color.Lerp(Color.Lerp(Color.white, color, 0.12f), Color.white, flash);
        }
    }

    void DrawWraps(float fade)
    {
        for (int n = wraps.Count - 1; n >= 0; n--)
        {
            WrapInfo w = wraps[n];
            w.age += Time.deltaTime;
            if (w.who == null || t >= w.until || Ending)
            {
                foreach (LineRenderer l in w.loops) if (l != null) Destroy(l.gameObject);
                wraps.RemoveAt(n); continue;
            }
            float k = UiFx.OutCubic(Mathf.Clamp01(w.age / 0.2f)), r = w.radius * Mathf.Lerp(1.7f, 1f, k) * (1f - 0.12f * tight);
            for (int j = 0; j < 2; j++)
            {
                LineRenderer l = w.loops[j];
                Vector3 c = w.who.position + new Vector3(0f, (j == 0 ? 0.16f : -0.08f) * w.radius * 2f, 0f);
                float tilt = j == 0 ? 0.16f : -0.14f;
                for (int i = 0; i < 17; i++)
                {
                    float an = Mathf.PI * (1f + i / 16f * k);   // 手前の半周だけ（後ろは体に隠れる）
                    float x = Mathf.Cos(an) * r;
                    l.SetPosition(i, c + new Vector3(x, Mathf.Sin(an) * r * 0.32f + x * tilt, 0f));
                }
                Set(l, SkillFx.A(Color.Lerp(color, Color.white, Mathf.Clamp01(flash + tight * 0.7f)), fade), 0.09f + 0.03f * tight);
            }
        }
    }

    // ─── 作る ───
    Strand MakeStrand(string n) => new Strand { glow = MakeLine(n + "Glow", 0.26f, SoftTexture, 5), body = MakeLine(n + "Body", 0.11f, TwistTexture, 6), core = MakeLine(n + "Core", 0.03f, null, 7) };
    LineRenderer MakeLine(string n, float width, Texture2D tex, int order)
    {
        GameObject g = new GameObject(n); g.transform.SetParent(transform, false);
        LineRenderer l = g.AddComponent<LineRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null) l.material = new Material(sh);
        if (tex != null) { l.material.mainTexture = tex; l.textureMode = LineTextureMode.Tile; l.textureScale = new Vector2(1f, 1f); }
        l.useWorldSpace = true; l.widthMultiplier = width; l.numCapVertices = 2; l.numCornerVertices = 2;
        RenderLayers.Set(l, "Effect"); l.sortingOrder = order;
        return l;
    }
    void MakeVeil()
    {
        GameObject g = new GameObject("Veil"); g.transform.SetParent(transform, false);
        veil = new Mesh { name = "RopeVeil" }; veil.MarkDynamic();
        vv = new Vector3[N * 2]; vc = new Color[N * 2]; vu = new Vector2[N * 2];
        int[] tri = new int[(N - 1) * 6];
        for (int i = 0; i < N - 1; i++)
        {
            int o = i * 6, p = i * 2;
            tri[o] = p; tri[o + 1] = p + 2; tri[o + 2] = p + 1; tri[o + 3] = p + 1; tri[o + 4] = p + 2; tri[o + 5] = p + 3;
        }
        veil.vertices = vv; veil.colors = vc; veil.uv = vu; veil.triangles = tri;
        g.AddComponent<MeshFilter>().sharedMesh = veil;
        veilR = g.AddComponent<MeshRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null) veilR.material = new Material(sh);
        veilR.material.mainTexture = VeilTexture;
        RenderLayers.Set(veilR, "Effect"); veilR.sortingOrder = 4;
    }
    void OnDestroy()
    {
        if (veil != null) Destroy(veil);
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) if (r is LineRenderer || r is MeshRenderer) Destroy(r.material);
    }

    static Texture2D twist, veilTex, soft; static Sprite cloth;
    // ぼんやりした光：縁へ向けて薄くなる
    static Texture2D SoftTexture
    {
        get
        {
            if (soft != null) return soft;
            soft = new Texture2D(2, 16, TextureFormat.RGBA32, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
            for (int y = 0; y < 16; y++) { float d = 1f - Mathf.Abs(y - 7.5f) / 7.5f; for (int x = 0; x < 2; x++) soft.SetPixel(x, y, new Color(1f, 1f, 1f, d * d)); }
            soft.Apply(); return soft;
        }
    }
    // 綯った縄：斜めの目
    static Texture2D TwistTexture
    {
        get
        {
            if (twist != null) return twist;
            twist = new Texture2D(8, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 4; y++) for (int x = 0; x < 8; x++)
            {
                int k = (x + y) % 4; float v = k == 0 ? 0.3f : k == 3 ? 0.62f : k == 1 ? 1f : 0.88f;
                twist.SetPixel(x, y, new Color(v, v, v, 1f));
            }
            twist.Apply(); return twist;
        }
    }
    // 光の幕：縦の筋と、流れる文字
    static Texture2D VeilTexture
    {
        get
        {
            if (veilTex != null) return veilTex;
            const int W = 64, H = 28;
            veilTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
            float[] v = new float[W * H]; System.Random r = new System.Random(27);
            for (int x = 0; x < W; x++) { float s = 0.22f + 0.2f * (float)r.NextDouble(); for (int y = 0; y < H; y++) v[y * W + x] = s; }
            for (int g = 0; g < 5; g++)
            {
                int cx = g * 13 + 3, cy = 13;
                for (int y = 0; y < 9; y++) if (y != 4 || g % 2 == 0) v[(cy + y - 4) * W + cx + 3] = 1f;      // 縦の軸
                for (int k = 0; k < 3; k++)
                {
                    int yy = cy - 4 + r.Next(9), l = 2 + r.Next(2), dir = r.Next(2) == 0 ? -1 : 1;
                    for (int x = 1; x <= l; x++) v[Mathf.Clamp(yy + (k == 1 ? x : 0), 0, H - 1) * W + cx + 3 + dir * x] = 1f;
                }
            }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) veilTex.SetPixel(x, y, new Color(1f, 1f, 1f, v[y * W + x]));
            veilTex.Apply(); return veilTex;
        }
    }
    // 結び布：結び目から白い布が 2 枚垂れる（結び目が支点）
    public static Sprite ClothSprite
    {
        get
        {
            if (cloth != null) return cloth;
            string[] rows =
            {
                "...###...", "..#####..", "..##+##..", "...###...", "..##+##..", ".##+.+##.", ".##+.+##.", "##+...+##", "##+...+##",
                "##+...+##", "##+...+##", "+##...##+", ".+#...#+.", "..+...+..",
            };
            int w = rows[0].Length, h = rows.Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : rows[y][x] == '+' ? new Color(0.7f, 0.72f, 0.8f, 1f) : new Color(1f, 1f, 1f, 0f));
            tex.Apply();
            return cloth = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1f - 1.5f / h), 40f);
        }
    }
}
