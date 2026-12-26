using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-25 境の陣（渡らずの縄）：水面に寝た光の陣
//   背景と同じカメラ（奥行き ×0.6）・同じ粗さ（1 ユニット 32 ドット）で、1 枚の絵を毎秒 20 回描き直す（絵を拡大・回転しないのでギザギザしない）
//   大きい陣：綯った縄の輪をペンがなぞる → 杭が 5 本、水に刺さって立つ → 杭から杭へ縄が渡る → 5 枚の葉が灯る
//   小さい陣（Small）：縄の輪と刻みだけ
//   色は暗・中・明の 3 段。白く光るのは描いた所と、Pulse の時だけ。さざ波で行ごとに揺れ、ところどころ切れる。Pulse で波紋が広がる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BoundaryCircleFx : MonoBehaviour
{
    const int P = 5; const float Ppu = 32f, Depth = 0.6f, Margin = 1.32f, PegR = 0.72f; const int Top = 22;
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    SpriteRenderer sheet, glow; readonly SpriteRenderer[] pegs = new SpriteRenderer[P]; readonly bool[] stood = new bool[P];
    Texture2D tex; Color32[] px; float[] pr, pa; int w, h, fh; float R;   // pr・pa：その点の、輪の真ん中からの遠さ（1＝外の輪）と向き（0〜1。上から時計回り）
    Color32 dark, mid, light, white, pool;
    Color color; float dia, draw, t, flash, idle, closeAt = -1f, wave = -1f, next, life = -1f; bool done, small; Transform follow; Vector3 offset;

    public static BoundaryCircleFx Spawn(Vector3 pos, float diameter, Color color, float drawTime, Transform follow) => Make(pos, diameter, color, drawTime, follow, false, -1f);
    public static BoundaryCircleFx Small(Vector3 pos, float diameter, Color color, float life, float drawTime = 0.2f) => Make(pos, diameter, color, drawTime, null, true, life);

    static BoundaryCircleFx Make(Vector3 pos, float diameter, Color color, float drawTime, Transform follow, bool small, float life)
    {
        GameObject g = new GameObject("BoundaryCircle_Auto");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        BoundaryCircleFx f = g.AddComponent<BoundaryCircleFx>();
        f.color = color; f.dia = diameter; f.draw = Mathf.Max(0.08f, drawTime); f.follow = follow; f.small = small; f.life = life;
        if (follow != null) f.offset = g.transform.position - follow.position;
        f.Build(); f.Paint();
        return f;
    }

    void Build()
    {
        bool red = color.r > color.g;
        dark = red ? new Color32(104, 22, 34, 215) : new Color32(12, 70, 92, 215);
        mid = red ? new Color32(204, 58, 46, 240) : new Color32(52, 172, 174, 240);
        light = red ? new Color32(255, 148, 104, 255) : new Color32(150, 238, 224, 255);
        white = red ? new Color32(255, 236, 214, 255) : new Color32(240, 255, 250, 255);
        pool = red ? new Color32(58, 14, 30, 72) : new Color32(6, 40, 60, 72);
        R = dia * 0.5f * Ppu; w = Mathf.CeilToInt(R * 2f * Margin); fh = Mathf.CeilToInt(R * 2f * Margin * Depth); h = fh + (small ? 0 : Top);
        tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        px = new Color32[w * h]; pr = new float[w * fh]; pa = new float[w * fh];
        for (int y = 0; y < fh; y++) for (int x = 0; x < w; x++)
        {
            float dx = (x + 0.5f - w * 0.5f) / R, dy = (y + 0.5f - fh * 0.5f) / (R * Depth);
            pr[y * w + x] = Mathf.Sqrt(dx * dx + dy * dy); pa[y * w + x] = Mathf.Repeat(Mathf.Atan2(dx, dy) / (Mathf.PI * 2f), 1f);
        }
        const string L = "Shadow"; Vector3 p = transform.position;
        glow = SkillFx.Make("Glow", SkillFx.Glow, p, 1f, SkillFx.A(color, 0f), L, 1, transform);
        sheet = new GameObject("Sheet").AddComponent<SpriteRenderer>(); sheet.transform.SetParent(transform, false);
        sheet.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, fh * 0.5f / h), Ppu);
        RenderLayers.Set(sheet, L); sheet.sortingOrder = 2;
        if (small) return;
        for (int i = 0; i < P; i++)
        {
            pegs[i] = SkillFx.Make("Peg", PegSprite, p, 0.1f, SkillFx.A(color, 0f), L, 4, transform);
            pegs[i].transform.localScale = Vector3.one * (40f / Ppu);
            pegs[i].sortingOrder = PegAt(i).y > 0f ? 3 : 5;
        }
    }

    public void Pulse(float power = 1f) { flash = Mathf.Max(flash, power); if (power > 0.4f) wave = 0f; next = 0f; }
    public void Settle() { if (idle <= 0f) idle = 0.0001f; }   // 放った後：明るい所が減って残る
    public void Close() { if (closeAt < 0f) closeAt = t; }
    // ★ 2026-12-25 使い手が跳んだ：陣はその場に残って、ほどける
    public static void Leave(Transform who)
    {
        foreach (BoundaryCircleFx f in FindObjectsByType<BoundaryCircleFx>(FindObjectsSortMode.None)) if (f.follow == who) { f.follow = null; f.Close(); }
    }
    static Vector3 PegAt(int i) { float a = (i + 0.5f) / P * Mathf.PI * 2f; return new Vector3(Mathf.Sin(a), Mathf.Cos(a) * Depth, 0f); }   // 真上は体に隠れるので半分ずらす

    float Closing => closeAt >= 0f ? Mathf.Clamp01((t - closeAt) / 0.4f) : 0f;
    void LateUpdate()
    {
        float dt = Time.deltaTime; t += dt;
        if (follow != null) transform.position = follow.position + offset; else if (closeAt < 0f && offset != Vector3.zero) Close();
        if (life > 0f && t >= life - 0.4f) Close();
        if (idle > 0f) idle = Mathf.Min(1f, idle + dt * 1.5f);
        flash = Mathf.MoveTowards(flash, 0f, dt * 3f);
        if (wave >= 0f) { wave += dt / 0.45f; if (wave > 1f) wave = -1f; }
        // ドットの升にそろえる（使い手がゆっくり動いても、絵がにじまない）
        Vector3 at = transform.position; sheet.transform.position = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, 0f);
        float k = Mathf.Clamp01(t / draw), close = Closing;
        if (!done && k >= 1f) { done = true; Pulse(); if (!small) SkillParticles.Burst(at, color, 14, 2.4f, 0.45f, 0.1f); }
        glow.color = SkillFx.A(color, (0.16f * k + 0.4f * flash) * (1f - close)); SkillFx.SetDiameter(glow, dia * 1.3f);
        Vector3 gs = glow.transform.localScale; gs.y *= Depth; glow.transform.localScale = gs;
        if (!small) for (int i = 0; i < P; i++)
        {
            float pk = Mathf.Clamp01((k - 0.30f - i * 0.075f) / 0.07f);
            Vector3 q = sheet.transform.position + PegAt(i) * (dia * 0.5f * PegR);
            pegs[i].transform.position = q + Vector3.up * ((1f - pk * pk) * 0.9f + close * 0.35f);   // 上から打ち込まれる
            pegs[i].color = pk <= 0f ? Color.clear : SkillFx.A(Color.Lerp((Color)light, Color.white, flash), 1f - close);
            if (pk >= 1f && !stood[i]) { stood[i] = true; SkillParticles.Burst(q, Color.Lerp(color, Color.white, 0.4f), 6, 1.8f, 0.35f, 0.06f, 2f); }
        }
        if (t >= next) { next = t + 0.05f; Paint(); }
        if (close >= 1f) Destroy(gameObject);
    }

    static int Hash(int n) { n = (n << 13) ^ n; return (n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff; }

    void Paint()
    {
        System.Array.Clear(px, 0, px.Length);
        float k = Mathf.Clamp01(t / draw), close = Closing, rk = Mathf.SmoothStep(0f, 1f, small ? k : Mathf.Clamp01(k / 0.42f));
        float ringEnd = close > 0f ? 1f - close : rk, inner = small ? k : Mathf.Clamp01((k - 0.35f) / 0.4f), core = Mathf.Clamp01((k - 0.85f) / 0.15f) * (1f - close);
        float half = small ? 1.7f : 3.1f, band = 1f - (half + 0.5f) / R, turns = Mathf.Round(R * (small ? 0.62f : 0.5f));
        float thin = small ? band - 5f / R : band - 12f / R, glyphR = band - 7.6f / R;
        int glyphs = Mathf.Max(8, Mathf.RoundToInt(R * 0.42f));
        for (int y = 0; y < fh; y++)
        {
            // さざ波：行ごとに左右へ 0〜1 ドットずれる
            int shift = Mathf.RoundToInt(0.95f * Mathf.Sin(y * 0.55f + t * 3f) * Mathf.Sin(y * 0.17f - t * 1.1f));
            for (int x = 0; x < w; x++)
            {
                int sx = x + shift; if (sx < 0 || sx >= w) continue;
                float r = pr[y * w + sx], a = pa[y * w + sx]; int o = y * w + x;
                if (wave >= 0f)   // 波紋が外へ
                {
                    float d = (r - Mathf.Lerp(small ? 0.7f : 0.95f, Margin - 0.03f, 1f - (1f - wave) * (1f - wave))) * R;
                    if (Mathf.Abs(d) < 0.8f && ((x + y) & 1) * wave < 0.55f) { px[o] = wave < 0.35f ? light : mid; continue; }
                }
                if (r > 1.02f) continue;
                bool drawn = a <= ringEnd; float fresh = close > 0f || ringEnd >= 1f ? 1f : (ringEnd - a) / 0.09f;
                if (drawn && r < band) px[o] = pool;   // 輪の中の水が少し沈む（線が読める）
                float dr = (r - band) * R;
                bool gap = Mathf.Sin(a * 47f + y * 0.7f + t * 1.6f) * Mathf.Sin(a * 19f - t * 0.9f) > 0.86f;   // 水のきらめきで線が切れる
                if (Mathf.Abs(dr) <= half && drawn)
                {
                    float u = Mathf.Repeat(a * turns + dr * 0.13f - t * 0.35f, 1f);
                    Color32 c = Mathf.Abs(dr) > half - 0.9f || u < 0.2f ? dark : u < 0.62f - 0.25f * flash ? mid : idle > 0.5f && gap ? mid : light;
                    if (fresh < 1f || flash > 0.75f && u >= 0.2f && Mathf.Abs(dr) <= half - 0.9f) c = white;
                    px[o] = c;
                }
                else if (r < band && drawn && inner > 0f)
                {
                    if (Mathf.Abs((r - thin) * R) < 0.6f && a < inner && !gap) px[o] = flash > 0.6f ? light : mid;
                    else if (!small && Mathf.Abs((r - glyphR) * R) < 2.6f && a < inner)
                    {
                        float g = a * glyphs; int gi = (int)g, gx = (int)((g - gi) * (R * 6.28f * glyphR / glyphs)), gy = Mathf.RoundToInt((r - glyphR) * R) + 2;
                        if (gx < 4 && (gx == 1 || (Hash(gi * 53 + gx * 7 + gy * 31) & 3) == 0)) px[o] = flash > 0.6f ? light : mid;
                    }
                    else if (small && r < thin && Mathf.Abs(Mathf.Repeat(a * 6f, 1f) - 0.5f) * r * R < 0.55f && r > thin * 0.45f) px[o] = dark;
                }
                if (!small && core > 0f && r < 0.46f)   // 5 枚の葉
                {
                    float rr = r / (0.46f * UiFx.OutBack(core)); if (rr >= 1f) continue;
                    float side = Mathf.Abs(Mathf.Repeat(a * P, 1f) - 0.5f) * 2f, wid = Mathf.Sin(rr * Mathf.PI) * 0.72f + 0.02f, e = (side - wid) * r * R * 0.63f;
                    if (Mathf.Abs(e) < 0.65f) px[o] = flash > 0.5f ? white : light;
                    else if (e < 0f) px[o] = side * r * R < 0.8f ? mid : dark;
                }
            }
        }
        if (!small) for (int i = 0; i < P; i++) Rope(i, Mathf.Clamp01((k - 0.48f - i * 0.075f) / 0.12f) * (1f - close));
        tex.SetPixels32(px); tex.Apply(false);
    }

    // 杭から杭へ渡る縄（水面から浮いて、少したるむ）と、その下の影
    void Rope(int i, float grow)
    {
        if (grow <= 0f) return;
        Vector3 a = PegAt(i) * (R * PegR), b = PegAt((i + 1) % P) * (R * PegR); int n = Mathf.CeilToInt((b - a).magnitude * 1.5f); int last = int.MinValue;
        for (int j = 0; j <= n * grow; j++)
        {
            float u = j / (float)n; Vector3 g = Vector3.Lerp(a, b, u) + new Vector3(w * 0.5f, fh * 0.5f, 0f);
            int x = (int)g.x, y = (int)g.y, ry = y + 13 - Mathf.RoundToInt(Mathf.Sin(u * Mathf.PI) * (3.5f + Mathf.Sin(t * 3f + i) * 0.8f));
            if (x * 4096 + ry == last) continue; last = x * 4096 + ry;
            Dot(x, y, pool, true);
            Color32 c = flash > 0.6f ? white : (x + ry) % 4 < 2 ? light : mid;
            Dot(x, ry - 1, dark, false); Dot(x, ry, c, false); Dot(x, ry + 1, flash > 0.6f ? light : mid, false);
        }
    }
    void Dot(int x, int y, Color32 c, bool under) { if (x < 0 || y < 0 || x >= w || y >= h) return; int o = y * w + x; if (!under || px[o].a < 100) px[o] = c; }
    void OnDestroy() { if (sheet != null) Destroy(sheet.sprite); if (tex != null) Destroy(tex); }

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
