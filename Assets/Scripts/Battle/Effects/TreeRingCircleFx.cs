using UnityEngine;

// ★ 2026-12-12 年輪の魔法陣（大樹の怒り。docs/SKILL_FX_PLAN.md「大樹の怒り」・MAGIC_CIRCLE_PLAN「組み上がって出す」）
//   ① 刻む：年輪が内側から 1 本ずつ、刃が一周なぞるように刻まれる（刻まれたばかりの所は白く光り、茶金に落ち着く）。輪は少しゆがむ（木の年輪）
//   ② 割れる（Crack）：決めた向きへ、内の輪から外へ地割れが走る（根はここから噴き出す）
//   ③ 続く間：薄く残る（Dim）。Flash で全体が光る
//   ④ 閉じる：外の輪から順に薄れて消える
//   ★ 2026-12-12 目立たせる（開発者「年輪と魔法陣の中間くらいに」）：外の 2 本は太く、外に正円の二重の輪（魔法陣の枠）、
//     外の 2 本の年輪の間に光る文字の帯（ペン先が通ると刻まれる）。線の下に濃い影（暗い地面でも浮く）。光も強く
//   絵はコードで描く（ドット 1/32。地面に描く "Shadow" の並び）。時間はふつうの時間
public class TreeRingCircleFx : MonoBehaviour
{
    const int PPU = 32;
    int n;                       // テクスチャの一辺（ドット）
    Texture2D tex;
    SpriteRenderer sr, glow, shade;
    Color32[] buf;
    float[] born;                // その点が刻まれた時（-1＝まだ）
    byte[] kind;                 // 0＝何もない 1＝年輪 2＝地割れ 3＝節
    int rings;
    float radius, ringTime, gap, t, flash, closeT = -1f, closeTime = 0.5f;
    float[] ringR, phase1, phase2;
    float[] swept;               // 年輪ごとに、刻み終えた角度（度）
    float frameSwept;            // 外の正円の二重の輪（魔法陣の枠）を刻み終えた角度
    float runeSwept;             // 文字の帯を刻み終えた角度
    // 文字（5×5 のドット。エルフの古い文字ふう）
    static readonly string[] Glyphs =
    {
        "..#..|.###.|..#..|.#.#.|#...#",
        "#...#|.#.#.|..#..|..#..|..#..",
        "###..|#..#.|###..|#..#.|#..##",
        "..#..|.#.#.|#...#|.#.#.|..#..",
        "#.#.#|.###.|..#..|..#..|.###.",
        "##...|#.#..|#..#.|#.#..|##...",
    };
    Color ringColor, hotColor;
    public float Dim = 1f;

    public float Radius => radius;
    public float BuildTime => gap * (rings - 1) + ringTime;
    public bool Built => t >= BuildTime;

    // center：中心　diameter：直径　buildTime：刻み終わるまでの秒　ringCount：年輪の数
    public static TreeRingCircleFx Spawn(Vector3 center, float diameter, Color ringColor, float buildTime, int ringCount = 5,
                                         string layer = "Shadow", int order = 2)
    {
        GameObject g = new GameObject("TreeRingCircle");
        g.transform.position = new Vector3(center.x, center.y, 0f);
        TreeRingCircleFx fx = g.AddComponent<TreeRingCircleFx>();
        fx.Init(diameter, ringColor, buildTime, ringCount, layer, order);
        return fx;
    }

    void Init(float diameter, Color c, float buildTime, int ringCount, string layer, int order)
    {
        radius = diameter * 0.5f;
        ringColor = c;
        hotColor = new Color(1f, 0.97f, 0.8f, 1f);
        rings = Mathf.Max(2, ringCount);
        // 内の輪から順に、少しずつ重ねて刻む
        gap = buildTime * 0.55f / (rings - 1);
        ringTime = buildTime - gap * (rings - 1);
        n = Mathf.CeilToInt(diameter * PPU) + 6;
        tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        buf = new Color32[n * n];
        born = new float[n * n];
        kind = new byte[n * n];
        for (int i = 0; i < born.Length; i++) born[i] = -1f;
        ringR = new float[rings]; phase1 = new float[rings]; phase2 = new float[rings]; swept = new float[rings];
        for (int i = 0; i < rings; i++)
        {
            // 外ほど間が狭い（年輪らしく）
            float k = (i + 1f) / rings;
            ringR[i] = radius * Mathf.Pow(k, 0.8f) * 0.8f;
            phase1[i] = Random.Range(0f, 6.28f); phase2[i] = Random.Range(0f, 6.28f);
        }
        glow = SkillFx.Make("RingGlow", SkillFx.Glow, transform.position, diameter * 1.15f, SkillFx.A(c, 0f), layer, order - 1, transform);
        Sprite spr = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), PPU);
        // 線の下の濃い影（1 ドット下）：暗い地面でも線が浮く
        shade = SkillFx.Make("RingsShade", spr, transform.position + Vector3.down / PPU, 1f, new Color(0.08f, 0.04f, 0.02f, 0.75f), layer, order, transform);
        shade.transform.localScale = Vector3.one * 1.02f;
        sr = SkillFx.Make("Rings", spr, transform.position, 1f, Color.white, layer, order + 1, transform);
        sr.transform.localScale = Vector3.one;
        Redraw();
    }

    float RingRadiusAt(int i, float deg)
    {
        float a = deg * Mathf.Deg2Rad;
        return ringR[i] * (1f + 0.05f * Mathf.Sin(3f * a + phase1[i]) + 0.03f * Mathf.Sin(7f * a + phase2[i]));
    }

    void Plot(float x, float y, byte k)
    {
        int px = Mathf.RoundToInt(x * PPU + n * 0.5f), py = Mathf.RoundToInt(y * PPU + n * 0.5f);
        if (px < 0 || py < 0 || px >= n || py >= n) return;
        int id = py * n + px;
        if (born[id] >= 0f && kind[id] >= k) return;
        born[id] = t; kind[id] = k;
    }

    void PlotThick(float x, float y, byte k, int w)
    {
        Plot(x, y, k);
        if (w >= 2) { Plot(x + 1f / PPU, y, k); Plot(x, y + 1f / PPU, k); }
        if (w >= 3) { Plot(x - 1f / PPU, y, k); Plot(x, y - 1f / PPU, k); }
    }
    void Stamp(int glyph, float cx, float cy, float deg)
    {
        string[] rows = Glyphs[glyph % Glyphs.Length].Split('|');
        // 文字は輪の外向きを上にして置く
        float a = (deg - 90f) * Mathf.Deg2Rad;
        Vector2 ux = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), uy = new Vector2(-ux.y, ux.x);
        for (int ry = 0; ry < 5; ry++)
            for (int rx = 0; rx < 5; rx++)
                if (rows[ry][rx] == '#')
                {
                    Vector2 p = new Vector2(cx, cy) + (ux * (rx - 2) + uy * (2 - ry)) / PPU;
                    Plot(p.x, p.y, 4);
                }
    }

    // 地割れ：内の輪から外へ、向き deg（0＝右、反時計回り）へ走る。length は半径の何倍まで
    public void Crack(float deg, float length = 1.05f)
    {
        float a = deg * Mathf.Deg2Rad;
        Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        Vector2 side = new Vector2(-d.y, d.x);
        float from = ringR[0] * 0.6f, to = radius * length;
        float wob = Random.Range(0f, 6.28f);
        for (float s = from; s <= to; s += 0.5f / PPU)
        {
            Vector2 p = d * s + side * Mathf.Sin(s * 9f + wob) * 0.05f;
            Plot(p.x, p.y, 2);
        }
        // 枝の割れ目
        float bs = Mathf.Lerp(from, to, 0.6f);
        Vector2 bp = d * bs;
        Vector2 bd = (d + side * (Random.value < 0.5f ? 0.8f : -0.8f)).normalized;
        for (float s = 0f; s < radius * 0.25f; s += 0.5f / PPU) Plot(bp.x + bd.x * s, bp.y + bd.y * s, 2);
        flash = Mathf.Max(flash, 0.5f);
    }

    public void Flash(float a = 1f) { flash = Mathf.Max(flash, a); }
    public void Close(float seconds) { if (closeT >= 0f) return; closeT = 0f; closeTime = Mathf.Max(0.05f, seconds); }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        // 年輪を刻む（刃が一周なぞる）
        for (int i = 0; i < rings; i++)
        {
            float k = Mathf.Clamp01((t - i * gap) / ringTime);
            float target = UiFx.OutCubic(k) * 360f;
            if (target <= swept[i]) continue;
            float start = phase1[i] * Mathf.Rad2Deg;   // 輪ごとに刻み始めをずらす
            float step = Mathf.Max(0.5f, 40f / Mathf.Max(1f, ringR[i] * PPU));
            for (float a = swept[i]; a <= target; a += step)
            {
                float deg = start + a;
                float r = RingRadiusAt(i, deg);
                PlotThick(Mathf.Cos(deg * Mathf.Deg2Rad) * r, Mathf.Sin(deg * Mathf.Deg2Rad) * r, 1, i >= rings - 2 ? 2 : 1);
                // 節：ところどころに小さな点（年輪の模様）
                if (i % 2 == 1 && Mathf.Repeat(a, 47f) < step)
                {
                    float r2 = r - 1.5f / PPU;
                    Plot(Mathf.Cos(deg * Mathf.Deg2Rad) * r2, Mathf.Sin(deg * Mathf.Deg2Rad) * r2, 3);
                }
            }
            swept[i] = target;
        }
        // 魔法陣の枠：外の正円の二重の輪（最後の年輪と同時に、反対回りで刻む）と、外の 2 本の年輪の間の文字の帯
        {
            float k = Mathf.Clamp01((t - (rings - 1) * gap * 0.7f) / (ringTime + gap));
            float target = UiFx.OutCubic(k) * 360f;
            float r1 = radius * 0.97f, r2 = radius * 0.89f;
            float step = Mathf.Max(0.4f, 30f / (r1 * PPU));
            for (float a = frameSwept; a <= target; a += step)
            {
                float d = (90f - a) * Mathf.Deg2Rad;
                PlotThick(Mathf.Cos(d) * r1, Mathf.Sin(d) * r1, 1, 2);
                PlotThick(Mathf.Cos(d) * r2, Mathf.Sin(d) * r2, 1, 1);
                // 枠の刻み（2 本の輪をつなぐ短い線）
                if (Mathf.Repeat(a, 15f) < step)
                    for (float rr = r2; rr <= r1; rr += 0.5f / PPU) Plot(Mathf.Cos(d) * rr, Mathf.Sin(d) * rr, 1);
            }
            frameSwept = Mathf.Max(frameSwept, target);
            // 文字の帯：外の 2 本の年輪の間に、ペン先が通ると 1 文字ずつ
            float rm = (ringR[rings - 1] + ringR[rings - 2]) * 0.5f;
            int count = Mathf.Clamp(Mathf.RoundToInt(rm * PPU * 6.28f / 9f), 6, 24);
            for (int g = 0; g < count; g++)
            {
                float ga = g * 360f / count;
                if (ga < runeSwept || ga > target) continue;
                float d = (90f + ga) * Mathf.Deg2Rad;
                Stamp(g * 7 + 3, Mathf.Cos(d) * rm, Mathf.Sin(d) * rm, 90f + ga);
            }
            runeSwept = Mathf.Max(runeSwept, target + 0.01f);
        }
        flash = Mathf.Max(0f, flash - dt * 2.5f);
        float close = closeT >= 0f ? Mathf.Clamp01((closeT += dt) / closeTime) : 0f;
        Redraw(close);
        if (glow != null)
        {
            float build = Mathf.Clamp01(t / Mathf.Max(0.01f, BuildTime));
            glow.color = SkillFx.A(Color.Lerp(ringColor, hotColor, flash), (0.42f * build + 0.45f * flash) * Mathf.Clamp01(Dim) * (1f - close));
            if (shade != null) shade.color = new Color(0.08f, 0.04f, 0.02f, 0.75f * Mathf.Clamp01(Dim) * (1f - close));
        }
        if (close >= 1f) Destroy(gameObject);
    }

    void Redraw(float close = 0f)
    {
        Color dark = Color.Lerp(ringColor, Color.black, 0.35f);
        for (int id = 0; id < buf.Length; id++)
        {
            if (born[id] < 0f) { buf[id] = new Color32(0, 0, 0, 0); continue; }
            float age = t - born[id];
            float hot = Mathf.Clamp01(1f - age / 0.25f);
            Color c = kind[id] == 2 ? Color.Lerp(dark, hotColor, Mathf.Max(hot, flash * 0.8f))
                    : kind[id] == 3 ? Color.Lerp(dark, hotColor, hot)
                    : kind[id] == 4 ? Color.Lerp(Color.Lerp(ringColor, hotColor, 0.55f + 0.2f * Mathf.Sin(t * 5f + id)), hotColor, Mathf.Max(hot, flash))
                    : Color.Lerp(Color.Lerp(ringColor, hotColor, 0.2f), hotColor, Mathf.Max(hot, flash * 0.7f));
            float a = (kind[id] == 3 ? 0.8f : 1f) * Mathf.Clamp01(Mathf.Max(Dim, hot));
            // 閉じる：外の輪から順に薄れる
            if (close > 0f)
            {
                int px = id % n, py = id / n;
                float r = new Vector2(px - n * 0.5f, py - n * 0.5f).magnitude / PPU / Mathf.Max(0.01f, radius);
                a *= Mathf.Clamp01((1f - close) * 2f - r + 0.2f);
            }
            c.a = a;
            buf[id] = c;
        }
        tex.SetPixels32(buf);
        tex.Apply(false);
    }

    void OnDestroy() { if (tex != null) Destroy(tex); }
}
