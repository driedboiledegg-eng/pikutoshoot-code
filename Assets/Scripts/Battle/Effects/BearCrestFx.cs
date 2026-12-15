using UnityEngine;

// ★ 2026-12-14 荒熊の紋（開発者「爪だとちょっとわかりにくい。くまの顔の紋様にできますか」・見本：吠える熊の顔の看板）
//   正面を向いた熊の顔をコードで描くドット（56×56・1/32）。口を閉じた顔と、吠える顔（口を大きく開けて牙）の 2 枚
//   黒に近い赤の地、ふちは血の赤、くぼんだ目に赤い光の点、牙は骨の色
//   Appear(秒)：大きめから縮みながら浮かぶ／Roar()：吠える顔に替わり、どんと大きく → 戻る・白く光る／Absorb(先, 秒)：縮んで吸い込まれる／Close(秒)：薄れて消える
public class BearCrestFx : MonoBehaviour
{
    const int N = 56;
    static Sprite calm, roar;
    SpriteRenderer sr, glow, eyeL, eyeR;
    Transform follow; Vector3 offset;
    float size, appear = 0.2f, t, roarAt = -1f, closeAt = -1f, closeTime = 0.3f, eyeLevel;
    float alpha = 0.9f;
    Vector3 absorbTo; bool absorbing;
    Color tint;

    public static BearCrestFx Spawn(Transform follow, Vector3 offset, float size, Color tint, float appearTime, string layer = "Effect", int order = 4)
    {
        GameObject g = new GameObject("BearCrest");
        g.transform.position = (follow != null ? follow.position : Vector3.zero) + offset;
        BearCrestFx fx = g.AddComponent<BearCrestFx>();
        fx.follow = follow; fx.offset = offset; fx.size = size; fx.tint = tint; fx.appear = Mathf.Max(0.05f, appearTime);
        fx.glow = SkillFx.Make("BearCrestGlow", SkillFx.Glow, g.transform.position, size * 1.1f, SkillFx.A(tint, 0f), layer, order - 1, g.transform);
        fx.sr = SkillFx.Make("BearCrestFace", Calm, g.transform.position, 1f, new Color(1f, 1f, 1f, 0f), layer, order, g.transform);
        fx.sr.transform.localScale = Vector3.one * (size / (N / 32f));
        for (int i = 0; i < 2; i++)
        {
            SpriteRenderer e = SkillFx.Make("BearCrestEye", SkillFx.Glow, g.transform.position, size * 0.1f, new Color(1f, 0.25f, 0.15f, 0f), "Effect", 12, g.transform);
            e.transform.localPosition = new Vector3((i == 0 ? -0.27f : 0.27f) * size * 0.5f, 0.17f * size * 0.5f, 0f);
            if (i == 0) fx.eyeL = e; else fx.eyeR = e;
        }
        return fx;
    }

    public void SetEyes(float level) { eyeLevel = Mathf.Clamp01(level); }
    public void Roar() { roarAt = t; sr.sprite = Roaring; eyeLevel = 1f; }
    public void Close(float seconds) { if (closeAt < 0f) { closeAt = t; closeTime = Mathf.Max(0.05f, seconds); } }
    public void Absorb(Vector3 to, float seconds) { absorbTo = to; absorbing = true; follow = null; Close(seconds); }

    void Update()
    {
        t += Time.deltaTime;
        if (follow != null) transform.position = follow.position + offset;
        float k = Mathf.Clamp01(t / appear);
        float s = Mathf.Lerp(1.35f, 1f, 1f - (1f - k) * (1f - k));
        float a = alpha * k;
        float flash = 0f;
        if (roarAt >= 0f)
        {
            float r = t - roarAt;
            // どんと大きく → 少し縮んで戻る
            s *= r < 0.08f ? Mathf.Lerp(1f, 1.3f, r / 0.08f) : 1f + 0.3f * Mathf.Exp(-(r - 0.08f) * 9f) * Mathf.Cos((r - 0.08f) * 22f);
            flash = Mathf.Clamp01(1f - r / 0.25f);
        }
        float fade = 1f;
        if (closeAt >= 0f)
        {
            float c = Mathf.Clamp01((t - closeAt) / closeTime);
            fade = 1f - c;
            if (absorbing) { transform.position = Vector3.Lerp(transform.position, absorbTo, c); s *= Mathf.Lerp(1f, 0.15f, c * c); fade = 1f - c * c; }
            if (c >= 1f) { Destroy(gameObject); return; }
        }
        transform.localScale = Vector3.one * s;
        sr.color = new Color(1f, Mathf.Lerp(1f, 1f, flash), Mathf.Lerp(1f, 1f, flash), a * fade);
        if (flash > 0f) sr.color = Color.Lerp(sr.color, new Color(1f, 0.95f, 0.9f, a * fade), flash * 0.6f);
        glow.color = SkillFx.A(Color.Lerp(tint, Color.white, flash * 0.5f), (0.25f * k + 0.45f * flash) * fade);
        float blink = eyeLevel * (0.8f + 0.2f * Mathf.Sin(t * 14f));
        eyeL.color = eyeR.color = new Color(1f, 0.25f, 0.15f, blink * fade);
    }

    // ─── 絵（コードで描く）───
    static Sprite Calm => calm != null ? calm : (calm = Make(false));
    static Sprite Roaring => roar != null ? roar : (roar = Make(true));

    static bool Ell(float u, float v, float cx, float cy, float rx, float ry) { float a = (u - cx) / rx, b = (v - cy) / ry; return a * a + b * b < 1f; }
    static bool TriDown(float u, float v, float cx, float top, float bot, float hw) => v > bot && v < top && Mathf.Abs(u - cx) < hw * (v - bot) / (top - bot);
    static bool TriUp(float u, float v, float cx, float bot, float top, float hw) => v > bot && v < top && Mathf.Abs(u - cx) < hw * (top - v) / (top - bot);

    // ★ 2026-12-14 不気味に（開発者「ちょっとクマがかわいすぎるかも、不気味にして」）：
    //   毛はぎざぎざに逆立ち、耳は欠け、黒くくぼんだ目に赤い光の点、深い眉の皺と片目の傷、鼻の上の皺、
    //   閉じた口でも牙がのぞく。吠える顔は、血の色の口を大きく開け、長い牙とよだれ
    static Sprite Make(bool open)
    {
        Color32 body = new Color32(35, 8, 10, 230), rim = new Color32(190, 25, 20, 255), muzzle = new Color32(66, 14, 14, 235),
                line = new Color32(150, 30, 25, 255), fang = new Color32(235, 215, 190, 255), pupil = new Color32(255, 60, 40, 255),
                black = new Color32(5, 0, 0, 245), maw = new Color32(120, 12, 10, 245);
        byte[] k = new byte[N * N];   // 0 空 1 体 2 皺・傷 3 口まわり 4 牙 5 瞳 6 くぼみ 7 喉の黒 8 口の中
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                int c = 0;
                float ang = Mathf.Atan2(v + 0.02f, u);
                float jag = 0.09f * Mathf.Abs(Mathf.Sin(ang * 11f)) + 0.04f * Mathf.Abs(Mathf.Sin(ang * 23f + 1.3f));
                if (v > 0.35f && Mathf.Abs(u) < 0.4f) jag *= 0.3f;
                if (Ell(u, v, 0f, -0.02f, 0.76f + jag, 0.72f + jag)) c = 1;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float ex = u - sd * 0.56f, ey = v - 0.6f;
                    if (ex * ex + ey * ey < 0.21f * 0.21f && !(sd * ex > 0.05f && ey > 0.04f && ey < 0.12f)) c = 1;   // 欠けた耳
                }
                if (Ell(u, v, 0f, -0.2f, 0.36f, 0.4f)) c = 3;
                for (int i = 0; i < 2; i++)
                {
                    float yy = i == 0 ? 0f : -0.07f;
                    if (Mathf.Abs(u) < 0.2f - i * 0.04f && Mathf.Abs(v - (yy + 0.08f - Mathf.Abs(u) * 0.35f)) < 0.022f) c = 2;   // 鼻の上の皺
                }
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    float bu = sd * u;
                    if (Ell(bu, v, 0.3f, 0.2f, 0.16f, 0.09f) && v < 0.2f + (bu - 0.14f) * 0.6f + 0.06f) c = 6;   // くぼんだ目
                    if (Ell(bu, v, 0.27f, 0.17f, 0.045f, 0.04f)) c = 5;                                          // 赤い瞳
                    if (bu > 0.1f && bu < 0.5f && Mathf.Abs(v - (0.3f + (bu - 0.1f) * 0.55f)) < 0.03f) c = 2;     // 眉の皺
                    if (sd == -1 && Mathf.Abs((v - 0.2f) - (bu - 0.3f) * -1.6f) < 0.025f && v > 0.05f && v < 0.45f) c = 2;   // 片目の傷
                }
                if (Ell(u, v, 0f, 0.02f, 0.15f, 0.09f)) c = 6;
                if (Ell(u, v, 0f, 0.05f, 0.05f, 0.02f)) c = 2;
                if (!open)
                {
                    if (v > -0.42f && v < -0.26f && Mathf.Abs(u) < 0.3f - (v + 0.34f) * (v + 0.34f) * 2f) c = 7;
                    if (v > -0.42f && v < -0.26f && Mathf.Abs(u) < 0.27f && Mathf.FloorToInt((u + 0.3f) / 0.06f) % 2 == 0 && Mathf.Abs(v + 0.34f) < 0.05f) c = 4;
                    for (int sd = -1; sd <= 1; sd += 2) if (TriDown(sd * u, v, 0.2f, -0.22f, -0.48f, 0.05f)) c = 4;
                }
                else
                {
                    float lip = 0.03f * Mathf.Abs(Mathf.Sin(u * 40f));
                    if (Ell(u, v, 0f, -0.44f, 0.33f + lip, 0.36f)) c = 8;
                    if (Ell(u, v, 0f, -0.5f, 0.2f, 0.22f)) c = 7;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float fx = sd * u;
                        if (TriDown(fx, v, 0.22f, -0.1f, -0.42f, 0.06f)) c = 4;
                        if (TriDown(fx, v, 0.1f, -0.1f, -0.22f, 0.035f)) c = 4;
                        if (TriUp(fx, v, 0.18f, -0.8f, -0.56f, 0.05f)) c = 4;
                        if (TriUp(fx, v, 0.06f, -0.8f, -0.68f, 0.03f)) c = 4;
                    }
                    if ((Mathf.Abs(u - 0.05f) < 0.012f && v > -0.62f && v < -0.3f) || (Mathf.Abs(u + 0.14f) < 0.012f && v > -0.5f && v < -0.25f)) c = 2;   // よだれ
                }
                k[y * N + x] = (byte)c;
            }
        Color32[] px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int c = k[y * N + x];
                Color32 col = new Color32(0, 0, 0, 0);
                if (c == 1)
                {
                    bool edge = false;
                    for (int dy = -1; dy <= 1 && !edge; dy++)
                        for (int dx = -1; dx <= 1 && !edge; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= N || yy >= N || k[yy * N + xx] == 0) edge = true;
                        }
                    col = edge ? rim : body;
                }
                else if (c == 2) col = line;
                else if (c == 3) col = muzzle;
                else if (c == 4) col = fang;
                else if (c == 5) col = pupil;
                else if (c == 6 || c == 7) col = black;
                else if (c == 8) col = maw;
                px[y * N + x] = col;
            }
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 32f);
    }
}
