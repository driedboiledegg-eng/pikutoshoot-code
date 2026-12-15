using UnityEngine;

// ★ 2026-12-14 群猟の狼の紋（開発者「最初にその敵に付与される時のみ、狼の顔（クマと同じ感じ）が敵に重なるように表示」）
//   正面を向いて牙をむく狼の顔をコードで描くドット（56×56・1/32）。紺の地、ふちは青白、つり上がった目に氷の色の光、鼻の上の皺、牙
//   Spawn：敵に重なって、大きめからぱっと縮んで出る → 少し止まる → 薄れて消える（一度きり。高頻度のスキルなので短く）
public class WolfCrestFx : MonoBehaviour
{
    const int N = 56;
    static Sprite face;
    SpriteRenderer sr, glow;
    Transform follow; Vector3 offset;
    float size, t;
    const float Appear = 0.1f, Hold = 0.35f, Fade = 0.25f;
    Color tint;

    public static WolfCrestFx Spawn(Transform follow, Vector3 offset, float size, Color tint, string layer = "Effect", int order = 13)
    {
        GameObject g = new GameObject("WolfCrest");
        g.transform.position = (follow != null ? follow.position : Vector3.zero) + offset;
        WolfCrestFx fx = g.AddComponent<WolfCrestFx>();
        fx.follow = follow; fx.offset = offset; fx.size = size; fx.tint = tint;
        fx.glow = SkillFx.Make("WolfCrestGlow", SkillFx.Glow, g.transform.position, size * 1.2f, SkillFx.A(tint, 0f), layer, order - 1, g.transform);
        fx.sr = SkillFx.Make("WolfCrestFace", Face, g.transform.position, 1f, new Color(1f, 1f, 1f, 0f), layer, order, g.transform);
        fx.sr.transform.localScale = Vector3.one * (size / (N / 32f));
        return fx;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (follow != null) transform.position = follow.position + offset;
        else if (t > Appear) { }   // 敵が倒れても、その場で消えるまで残る
        float k = Mathf.Clamp01(t / Appear);
        float s = Mathf.Lerp(1.4f, 1f, 1f - (1f - k) * (1f - k));
        float fade = t < Appear + Hold ? 1f : 1f - Mathf.Clamp01((t - Appear - Hold) / Fade);
        if (fade <= 0f) { Destroy(gameObject); return; }
        transform.localScale = Vector3.one * s;
        float flash = Mathf.Clamp01(1f - t / 0.15f);
        sr.color = Color.Lerp(new Color(1f, 1f, 1f, 0.9f * k * fade), new Color(0.85f, 0.95f, 1f, 0.9f * k * fade), flash);
        glow.color = SkillFx.A(Color.Lerp(tint, Color.white, flash * 0.5f), (0.3f * k + 0.4f * flash) * fade);
    }

    // ─── 絵（コードで描く）───
    static Sprite Face => face != null ? face : (face = Make());

    static bool Ell(float u, float v, float cx, float cy, float rx, float ry) { float a = (u - cx) / rx, b = (v - cy) / ry; return a * a + b * b < 1f; }
    static bool TriDown(float u, float v, float cx, float top, float bot, float hw) => v > bot && v < top && Mathf.Abs(u - cx) < hw * (v - bot) / (top - bot);
    static bool TriUp(float u, float v, float cx, float bot, float top, float hw) => v > bot && v < top && Mathf.Abs(u - cx) < hw * (top - v) / (top - bot);

    static Sprite Make()
    {
        Color32 body = new Color32(18, 24, 52, 235), rim = new Color32(150, 200, 255, 255), muzzle = new Color32(38, 48, 88, 240),
                line = new Color32(95, 140, 210, 255), fang = new Color32(235, 240, 245, 255), pupil = new Color32(205, 245, 255, 255),
                black = new Color32(4, 4, 12, 245), maw = new Color32(110, 20, 30, 245);
        byte[] k = new byte[N * N];   // 0 空 1 体 2 皺 3 口まわり 4 牙 5 瞳 6 黒 8 口の中
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                int c = 0;
                // 頭：上が広く、下へ細くなる（ほおの毛はぎざぎざ）
                float ang = Mathf.Atan2(v, u);
                float jag = 0.07f * Mathf.Abs(Mathf.Sin(ang * 9f));
                if (Ell(u, v, 0f, 0.08f, 0.66f + jag, 0.52f)) c = 1;
                if (v < 0.1f && Mathf.Abs(u) < 0.72f + jag - (0.1f - v) * 0.9f && v > -0.62f) c = 1;   // ほお
                // とがった耳（内側は黒）
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    if (TriUp(sd * u, v, 0.42f, 0.25f, 0.98f, 0.24f)) c = 1;
                    if (TriUp(sd * u, v, 0.42f, 0.36f, 0.82f, 0.11f)) c = 6;
                }
                // 長い鼻づら
                if (Ell(u, v, 0f, -0.42f, 0.27f, 0.44f)) c = 3;
                // 鼻の上の皺（うなる）
                for (int i = 0; i < 3; i++)
                    if (Mathf.Abs(u) < 0.17f - i * 0.03f && Mathf.Abs(v - (-0.12f - i * 0.07f) - Mathf.Abs(u) * 0.3f) < 0.02f) c = 2;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float bu = sd * u;
                    // つり上がった目（外へ上がる）・くぼみ・氷の色の瞳
                    float ev = v - (0.16f + (bu - 0.27f) * 0.45f);
                    if (Ell(bu, ev + 0.16f, 0.27f, 0.16f, 0.15f, 0.06f)) c = 6;
                    if (Ell(bu, ev + 0.16f, 0.25f, 0.16f, 0.05f, 0.035f)) c = 5;
                    // 眉：中へ下がる怒りの線
                    if (bu > 0.08f && bu < 0.44f && Mathf.Abs(v - (0.3f + (bu - 0.08f) * 0.35f)) < 0.025f) c = 2;
                    // ほおの毛の線
                    if (bu > 0.4f && bu < 0.6f && Mathf.Abs(v - (-0.2f - (bu - 0.4f) * 0.8f)) < 0.02f) c = 2;
                }
                // 鼻
                if (Ell(u, v, 0f, -0.32f, 0.11f, 0.07f)) c = 6;
                // むいた口と牙
                if (Ell(u, v, 0f, -0.66f, 0.2f, 0.1f)) c = 8;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float fx = sd * u;
                    if (TriDown(fx, v, 0.13f, -0.54f, -0.74f, 0.045f)) c = 4;
                    if (TriDown(fx, v, 0.05f, -0.56f, -0.64f, 0.025f)) c = 4;
                    if (TriUp(fx, v, 0.1f, -0.78f, -0.64f, 0.035f)) c = 4;
                }
                k[y * N + x] = (byte)c;
            }
        Color32[] px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int c = k[y * N + x];
                Color32 col = new Color32(0, 0, 0, 0);
                if (c == 1 || c == 3)
                {
                    bool edge = false;
                    for (int dy = -1; dy <= 1 && !edge; dy++)
                        for (int dx = -1; dx <= 1 && !edge; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= N || yy >= N || k[yy * N + xx] == 0) edge = true;
                        }
                    col = edge ? rim : (c == 1 ? body : muzzle);
                }
                else if (c == 2) col = line;
                else if (c == 4) col = fang;
                else if (c == 5) col = pupil;
                else if (c == 6) col = black;
                else if (c == 8) col = maw;
                px[y * N + x] = col;
            }
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 32f);
    }
}
