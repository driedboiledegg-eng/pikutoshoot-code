using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-12 角の紋章（不倒の角。docs/SKILL_FX_PLAN.md「不倒の角」・MAGIC_CIRCLE_PLAN「組み上がって出す」）
//   ① どんと構える（buildTime <= 0。2026-12-13 開発者「すっと成長して完成する演出じゃなくて、どんとどっしり構える感じ」）：
//      骨組み（枠と角の根元）が大きく出て、0.09 秒で持ち主の真ん中へ叩きつけられ、つぶれて戻る（着地の揺れ・衝撃は呼ぶ側）
//      → そのあと角が根元から伸び、枝先が生える（12-13 開発者「骨組みがどんと生成、その後成長するように角が伸びる」「ツノの太さをしっかり」）
//     （buildTime > 0 の時は、枝角が根元から先へ生えて枠が一周する組み上がり）
//   ② 時計：無敵の間、枝先が 1 本ずつ消える（DimTine。残りの数＝残り時間）
//   ③ 吸い込まれる（Absorb）：白く光って縮みながら、持ち主の体へ吸い込まれる
//   絵はコードで描く（ドット 1/32）。持ち主の後ろ（layer / order で渡す）。時間はふつうの時間
public class AntlerCrestFx : MonoBehaviour
{
    const int PPU = 32;
    int w, h;
    Texture2D tex;
    SpriteRenderer sr, glow, shade;
    Color32[] buf;
    float[] born;
    short[] owner;              // -1 なし / 0 枠 / 1.. 枝先（Tine の番号+1） / 100 幹
    readonly List<Vector2[]> tinePts = new List<Vector2[]>();
    readonly List<float> tineStart = new List<float>();
    readonly List<bool> tineOut = new List<bool>();
    readonly List<SpriteRenderer> stars = new List<SpriteRenderer>();
    Vector2[][] beams = new Vector2[2][];
    float size, t, build, flash, absorbT = -1f;
    float frameSwept;
    bool slam; float slamT;
    public const float SlamTime = 0.09f, GrowTime = 0.5f;
    const float Stub = 0.22f;   // 叩きつけた時にもうある角の根元の長さ（幹の割合）
    Color color, hot = new Color(1f, 0.98f, 0.85f, 1f);
    Transform follow; Vector3 offset;

    public int TineCount => tinePts.Count;
    public float BuildTime => build;

    // follow：付いていく相手　offset：相手からのずれ　size：紋章の高さの目安（世界の単位）
    public static AntlerCrestFx Spawn(Transform follow, Vector3 offset, float size, Color color, float buildTime, string layer = "Player", int order = -1)
    {
        GameObject g = new GameObject("AntlerCrest");
        g.transform.position = (follow != null ? follow.position : Vector3.zero) + offset;
        AntlerCrestFx fx = g.AddComponent<AntlerCrestFx>();
        fx.follow = follow; fx.offset = offset;
        fx.Init(size, color, buildTime, layer, order);
        return fx;
    }

    void Init(float s, Color c, float buildTime, string layer, int order)
    {
        size = s; color = c; slam = buildTime <= 0f; build = slam ? 0.01f : Mathf.Max(0.2f, buildTime);
        w = Mathf.CeilToInt(s * 1.5f * PPU) + 6; h = Mathf.CeilToInt(s * 1.2f * PPU) + 6;
        tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        buf = new Color32[w * h]; born = new float[w * h]; owner = new short[w * h];
        for (int i = 0; i < born.Length; i++) { born[i] = -1f; owner[i] = -1; }
        // 幹：根元（下の真ん中）から外へ反って上へ。枝先：幹の途中から上へ 4 本
        for (int side = 0; side < 2; side++)
        {
            float sx = side == 0 ? -1f : 1f;
            // 幹：根元から少し外へ出て、大きく外へ反りながら上がり、先は内へ戻る（鹿の角）
            Vector2[] b = new Vector2[28];
            for (int i = 0; i < b.Length; i++)
            {
                float k = i / (b.Length - 1f);
                float x = 0.1f + 0.62f * Mathf.Sin(k * Mathf.PI * 0.62f) - 0.12f * k * k * k;
                float y = -0.3f + 0.25f * k + 0.62f * k * k;
                b[i] = new Vector2(sx * x, y) * s;
            }
            beams[side] = b;
            float[] at = { 0.18f, 0.42f, 0.64f, 0.84f };
            float[] len = { 0.2f, 0.3f, 0.3f, 0.24f };
            float[] tilt = { -35f, -10f, 0f, 12f };   // 上向きから内へ（-）／外へ（+）
            for (int k = 0; k < 4; k++)
            {
                Vector2 root = b[Mathf.RoundToInt(at[k] * (b.Length - 1))];
                float a = (90f - sx * tilt[k]) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2[] tp = new Vector2[8];
                for (int i = 0; i < tp.Length; i++)
                {
                    float q = i / (tp.Length - 1f);
                    // 先が少し外へ反る
                    tp[i] = root + (d * q + new Vector2(sx * 0.18f * q * q, 0f)) * len[k] * s;
                }
                tinePts.Add(tp);
                tineStart.Add(slam ? SlamTime + GrowTime * 0.6f * Mathf.Max(0f, at[k] - Stub) / (1f - Stub) : build * (0.12f + 0.42f * at[k]));
                tineOut.Add(false);
            }
        }
        glow = SkillFx.Make("CrestGlow", SkillFx.Glow, transform.position, s * 1.5f, SkillFx.A(c, 0f), layer, order - 3, transform);
        Sprite spr = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PPU);
        shade = SkillFx.Make("CrestShade", spr, transform.position + Vector3.down / PPU, 1f, new Color(0.1f, 0.06f, 0.02f, 0.7f), layer, order - 2, transform);
        shade.transform.localScale = Vector3.one;
        sr = SkillFx.Make("Crest", spr, transform.position, 1f, Color.white, layer, order - 1, transform);
        sr.transform.localScale = Vector3.one;
        for (int i = 0; i < tinePts.Count; i++)
        {
            Vector2[] tp = tinePts[i];
            SpriteRenderer st = SkillFx.Make("TineStar", PixelSpark.Star(3), transform.position + (Vector3)tp[tp.Length - 1], 0.22f, SkillFx.A(hot, 0f), layer, order, transform);
            stars.Add(st);
        }
    }

    void Plot(Vector2 p, short who, int thick)
    {
        for (int dx = 0; dx < thick; dx++)
            for (int dy = 0; dy < thick; dy++)
            {
                int c = (thick - 1) / 2, px = Mathf.RoundToInt(p.x * PPU + w * 0.5f) + dx - c, py = Mathf.RoundToInt(p.y * PPU + h * 0.5f) + dy - c;   // 太い線も真ん中に
                if (px < 0 || py < 0 || px >= w || py >= h) continue;
                int id = py * w + px;
                if (born[id] >= 0f) continue;
                born[id] = t; owner[id] = who;
            }
    }
    void PlotLine(Vector2[] pts, float upto, short who, int thick0, int thick1)
    {
        float total = upto * (pts.Length - 1);
        for (int i = 0; i < pts.Length - 1 && i < total; i++)
        {
            float segK = Mathf.Clamp01(total - i);
            Vector2 a = pts[i], b = Vector2.Lerp(pts[i], pts[i + 1], segK);
            int th = Mathf.RoundToInt(Mathf.Lerp(thick0, thick1, i / (pts.Length - 1f)));
            float len = (b - a).magnitude;
            for (float s = 0f; s <= len; s += 0.5f / PPU) Plot(Vector2.Lerp(a, b, len > 0f ? s / len : 0f), who, th);
        }
    }

    // 枝先を 1 本消す（i 番目。火花が散る）
    public void DimTine(int i)
    {
        if (i < 0 || i >= tineOut.Count || tineOut[i]) return;
        tineOut[i] = true;
        Vector2[] tp = tinePts[i];
        Vector3 tip = transform.position + (Vector3)tp[tp.Length - 1];
        SkillParticles.Burst(tip, color, 6, 1.4f, 0.4f, 0.08f, -0.2f);
        SkillFx.Burst(tip, 0.1f, 0.6f, SkillFx.A(hot, 0.8f), 0.2f, SkillFx.Glow, "Effect", 12);
    }
    public void Flash(float a = 1f) { flash = Mathf.Max(flash, a); }
    public void Absorb() { if (absorbT < 0f) { absorbT = 0f; flash = 1f; } }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        Vector3 basePos = (follow != null ? follow.position : transform.position - offset) + offset;
        // 幹 → 枝先 → 枠 → 星
        float bk = slam ? Stub + (1f - Stub) * UiFx.OutCubic(Mathf.Clamp01((t - SlamTime) / (GrowTime * 0.6f))) : UiFx.OutCubic(Mathf.Clamp01(t / (build * 0.55f)));
        for (int side = 0; side < 2; side++) PlotLine(beams[side], bk, 100, 5, 3);   // 太くしっかり
        for (int i = 0; i < tinePts.Count; i++)
        {
            float k = Mathf.Clamp01((t - tineStart[i]) / (slam ? GrowTime * 0.35f : build * 0.22f));
            if (k > 0f) PlotLine(tinePts[i], UiFx.OutCubic(k), (short)(i + 1), 3, 2);
        }
        float fk = slam ? 1f : Mathf.Clamp01((t - build * 0.55f) / (build * 0.45f));
        float target = UiFx.InOut(fk) * 360f;
        float r1 = size * 0.5f, r2 = size * 0.45f;
        Vector2 c0 = Vector2.zero;   // 枠の真ん中＝持ち主の真ん中
        float step = Mathf.Max(0.4f, 30f / (r1 * PPU));
        for (float a = frameSwept; a <= target; a += step)
        {
            // 下から左右へ同時に描く
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                float d = (-90f + sgn * a * 0.5f) * Mathf.Deg2Rad;
                Vector2 u = new Vector2(Mathf.Cos(d), Mathf.Sin(d));
                Plot(c0 + u * r1, 0, 2);
                Plot(c0 + u * r2, 0, 1);
                if (Mathf.Repeat(a, 24f) < step) for (float rr = r2; rr <= r1; rr += 0.5f / PPU) Plot(c0 + u * rr, 0, 1);
            }
        }
        frameSwept = Mathf.Max(frameSwept, target);
        flash = Mathf.Max(0f, flash - dt * 2.5f);

        float absorb = absorbT >= 0f ? Mathf.Clamp01((absorbT += dt) / 0.28f) : 0f;
        float scale = 1f - 0.85f * absorb * absorb;
        transform.position = Vector3.Lerp(basePos, basePos - offset + Vector3.up * 0.25f, absorb);
        float sx = 1f, sy = 1f;
        if (slam)
        {
            // 大きく出て叩きつけられる → つぶれて戻る（ふつうの時間で。止めの間は止まる）
            slamT += Time.deltaTime > 0f ? Time.unscaledDeltaTime * Mathf.Min(1f, Time.timeScale * 4f) : 0f;
            if (slamT < SlamTime) { float q = slamT / SlamTime; sx = sy = Mathf.Lerp(1.7f, 1f, q * q); }
            else
            {
                float q = Mathf.Clamp01((slamT - SlamTime) / 0.3f), d = (1f - q) * (1f - q) * Mathf.Cos(q * Mathf.PI * 2.5f);
                sx = 1f + 0.12f * d; sy = 1f - 0.14f * d;
            }
        }
        transform.localScale = new Vector3(scale * sx, scale * sy, 1f);

        Color dark = Color.Lerp(color, Color.black, 0.6f);
        for (int id = 0; id < buf.Length; id++)
        {
            if (born[id] < 0f) { buf[id] = new Color32(0, 0, 0, 0); continue; }
            float age = t - born[id];
            float hotK = Mathf.Clamp01(1f - age / 0.22f);
            int who = owner[id];
            bool off = who >= 1 && who <= tineOut.Count && tineOut[who - 1];
            Color c = off ? SkillFx.A(dark, 0.25f) : Color.Lerp(Color.Lerp(color, hot, who == 0 ? 0.1f : 0.35f), hot, Mathf.Max(hotK, flash, absorb));
            buf[id] = c;
        }
        tex.SetPixels32(buf); tex.Apply(false);
        float built = Mathf.Clamp01(t / build);
        if (glow != null) glow.color = SkillFx.A(Color.Lerp(color, hot, flash), (0.4f * built + 0.4f * flash) * (1f - absorb));
        for (int i = 0; i < stars.Count; i++)
        {
            if (stars[i] == null) continue;
            float lit = tineOut[i] ? 0f : Mathf.Clamp01((t - tineStart[i] - (slam ? GrowTime * 0.35f : build * 0.22f)) / 0.1f);
            float tw = 0.75f + 0.25f * Mathf.Sin(t * 7f + i * 1.7f);
            stars[i].color = SkillFx.A(hot, lit * tw * (1f - absorb));
        }
        if (absorb >= 1f) Destroy(gameObject);
    }

    void OnDestroy() { if (tex != null) Destroy(tex); }
}
