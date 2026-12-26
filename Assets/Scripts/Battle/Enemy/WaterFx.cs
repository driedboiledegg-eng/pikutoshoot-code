using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-25 水のある面のボスの演出（浅瀬の弓長。docs/WORLD_DECISIONS.md「弓長の演出を作る順番」3・4）
//   背景と同じ 1 ドット（32 ドット/ユニット）で描く。波紋は水面に寝かせる（縦 0.42 倍）
//   Leap  ：踏み切り。真ん中に高い水柱
//   Land  ：着地。外へ開く低いしぶきと、三重の波紋・羽根 1 枚
//   Calm  ：波紋だけ（構え直し・布が落ちた所）
//   Arrow ：最後の矢。光の矢が 1 本昇り、弾けずに尾から消える
//   Cloth ：金茶の布。ひらひら落ちて水に着き、流れていく
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WaterFx : MonoBehaviour
{
    public enum Kind { Leap, Land, Calm, Arrow, Cloth }
    const int W = 160, H = 150, CX = 80, CY = 30;   // CX・CY：基準の点（下から）
    const float Ppu = 32f, Flat = 0.42f, DrawEvery = 1f / 31f;

    static readonly Color32[] Water = { new Color32(70, 128, 130, 190), new Color32(128, 186, 180, 220), new Color32(172, 216, 206, 235), new Color32(240, 252, 246, 255) };
    static readonly Color32[] Light = { new Color32(74, 138, 150, 200), new Color32(124, 192, 202, 235), new Color32(168, 226, 230, 255), new Color32(255, 255, 255, 255) };
    static readonly Color32[] Gold = { new Color32(92, 52, 20, 255), new Color32(142, 85, 32, 255), new Color32(187, 119, 44, 255), new Color32(216, 150, 62, 255), new Color32(236, 180, 92, 255) };

    struct Drop { public Vector2 p, v; public float born; public int size; }
    readonly List<Drop> drops = new List<Drop>();
    readonly float[] jag = new float[13];
    Kind kind;
    float t, timer = 1f, life, height, dir = 1f;
    bool landed;
    Color32[] low, high;           // 水面の波紋・その手前のしぶき
    Texture2D lowTex, highTex;

    public static WaterFx Spawn(Kind kind, Vector3 at, float dir = 1f, float height = 0f)
    {
        at = new Vector3(Mathf.Round(at.x * Ppu) / Ppu, Mathf.Round(at.y * Ppu) / Ppu, 0f);
        WaterFx f = new GameObject("WaterFx_" + kind).AddComponent<WaterFx>();
        f.transform.position = at;
        f.kind = kind; f.dir = dir; f.height = height * Ppu;
        f.life = kind == Kind.Cloth ? 3.4f : kind == Kind.Arrow ? 1.5f : 1.3f;
        for (int i = 0; i < f.jag.Length; i++) f.jag[i] = Random.value;
        f.low = new Color32[W * H]; f.high = new Color32[W * H];
        f.lowTex = f.Layer("Low", "Enemy", -39); f.highTex = f.Layer("High", kind == Kind.Cloth || kind == Kind.Arrow ? "Effect" : "Enemy", 60);
        if (kind == Kind.Leap || kind == Kind.Land)
            for (int i = 0; i < 22; i++)
            {
                float side = (i + Random.value) / 22f * 2f - 1f, up = kind == Kind.Leap ? Random.Range(60f, 128f) * (1f - Mathf.Abs(side) * 0.45f) : Random.Range(34f, 78f);
                f.drops.Add(new Drop { p = new Vector2(side * (kind == Kind.Leap ? 9f : 26f), 0f), v = new Vector2(side * Random.Range(18f, kind == Kind.Leap ? 38f : 62f), up), born = Random.Range(0f, 0.12f), size = Random.value < 0.3f ? 2 : 1 });
            }
        f.Draw();
        return f;
    }

    Texture2D Layer(string name, string layer, int order)
    {
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(CX / (float)W, CY / (float)H), Ppu, 0, SpriteMeshType.FullRect);
        RenderLayers.Set(sr, layer);
        sr.sortingOrder = order;
        return tex;
    }

    void Update()
    {
        t += Time.deltaTime; timer += Time.deltaTime;
        if (t >= life) { Destroy(gameObject); return; }
        if (timer < DrawEvery) return;
        timer = 0f;
        Draw();
    }

    void Draw()
    {
        System.Array.Clear(low, 0, low.Length); System.Array.Clear(high, 0, high.Length);
        switch (kind)
        {
            case Kind.Leap: Ring(t, 6f, 40f, 0.8f); Ring(t - 0.12f, 4f, 28f, 0.8f); Column(); Drops(); break;
            case Kind.Land: Ring(t, 12f, 66f, 1.1f); Ring(t - 0.13f, 8f, 50f, 1f); Ring(t - 0.28f, 6f, 34f, 0.9f); Crown(); Drops(); break;
            case Kind.Calm: Ring(t, 10f, 58f, 1.1f); Ring(t - 0.22f, 6f, 40f, 1f); break;
            case Kind.Arrow: LastArrow(); break;
            case Kind.Cloth: Cloth(); break;
        }
        lowTex.SetPixels32(low); lowTex.Apply(false, false);
        highTex.SetPixels32(high); highTex.Apply(false, false);
    }

    static void Put(Color32[] px, float x, float y, Color32 c)
    {
        int i = CX + Mathf.RoundToInt(x), j = CY + Mathf.RoundToInt(y);
        if (i >= 0 && j >= 0 && i < W && j < H) px[j * W + i] = c;
    }
    // 薄くなる代わりに、点が抜けていく（背景の水面と同じ見え方）
    static bool Gone(int seed, float k) => ((seed * 73 + (seed >> 3) * 31) & 63) / 64f < k;

    // 広がる輪。明るい上の縁と暗い下の縁。広がるほど切れ切れになる
    void Ring(float at, float from, float to, float len)
    {
        float k = at / len;
        if (k < 0f || k >= 1f) return;
        float r = Mathf.Lerp(from, to, 1f - (1f - k) * (1f - k));
        int n = Mathf.CeilToInt(r * 7f);
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f, wob = Mathf.Sin(a * 5f + jag[0] * 6f) * 0.7f;
            int piece = Mathf.FloorToInt(a * (4f + r * 0.12f) + jag[1] * 9f);
            if (Gone(piece, k * 1.15f - 0.1f)) continue;
            float x = Mathf.Cos(a) * (r + wob), y = Mathf.Sin(a) * (r + wob) * Flat;
            Put(low, x, y, Water[k < 0.35f ? 3 : k < 0.7f ? 2 : 1]);
            if (k < 0.6f) Put(low, x, y - 1f, Water[y < 0f ? 1 : 0]);
        }
    }

    // 水の塊：横に並んだ筋がつながった形。中を明るい筋が昇り、上の縁は泡立って点が抜ける。根元は水面に溶ける
    //   half：横の半分、top：高さ（s＝-1〜1）、spread：上ほど外へ開く、arc：根元を手前へ丸く下げる
    void Mass(float half, System.Func<float, float> top, float spread, float arc)
    {
        for (int x = -Mathf.RoundToInt(half); x <= half; x++)
        {
            float s = x / half, spike = Mathf.PerlinNoise(x * 0.42f + jag[2] * 40f, jag[3] * 9f), fine = jag[((x % 13) + 13) % 13];
            float h = top(s) * (0.35f + spike * 0.95f + fine * 0.18f), y0 = -Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)) * arc;
            for (int y = 0; y < h; y++)
            {
                float u = y / h, streak = Mathf.PerlinNoise(x * 0.55f + 50f, y * 0.11f - t * 5f + fine * 2f);
                if (u > 0.5f && Gone(x * 7 + y / 2 * 13, (u - 0.5f) * 1.1f)) continue;
                if (y < 3 && Gone(x * 11 + y * 5, 0.55f - y * 0.18f)) continue;
                int c = u > 0.84f ? 3 : streak > 0.6f ? 2 : streak > 0.36f ? 1 : 0;
                float px = x + spread * s * u;
                Put(high, px, y0 + y, Water[c]);
                if (spread > 8f) Put(high, px + Mathf.Sign(s), y0 + y, Water[Mathf.Max(0, c - 1)]);   // 外へ開く所のすき間を埋める
            }
        }
    }
    void Column()
    {
        const float Len = 0.62f;
        if (t > Len) return;
        Mass(13f, s => Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01((t - Mathf.Abs(s) * 0.06f) / Len), 0.65f)) * (62f - Mathf.Abs(s) * 46f), 5f + 10f * t / Len, 4f);
    }
    void Crown()
    {
        const float Len = 0.5f;
        if (t > Len) return;
        Mass(27f + 14f * t / Len, s => Mathf.Sin(Mathf.PI * Mathf.Pow(t / Len, 0.6f)) * (9f + Mathf.Abs(s) * 17f), 13f, 12f);
    }
    void Drops()
    {
        foreach (Drop d in drops)
        {
            float a = t - d.born;
            if (a < 0f) continue;
            float x = d.p.x + d.v.x * a, y = d.p.y + d.v.y * a - 130f * a * a;
            if (y < -6f) continue;
            for (int j = 0; j < d.size; j++) for (int i = 0; i < d.size; i++) Put(high, x + i, y + j, Water[j == d.size - 1 ? 3 : 2]);
            if (d.v.y - 260f * a < -30f) Put(high, x, y + d.size, Water[1]);   // 落ちる時は尾を引く
        }
    }

    // 光の矢：初めは速く、上がるほど遅い。最後は尾から順に消える
    void LastArrow()
    {
        float k = Mathf.Clamp01(t / 1.1f), go = 96f * (1f - (1f - k) * (1f - k)), fade = Mathf.Clamp01((t - 0.7f) / 0.75f);
        Vector2 d = new Vector2(dir * 0.3f, 1f).normalized, n = new Vector2(-d.y, d.x), tip = d * go;
        const int Len = 17;
        for (int i = 0; i < Len; i++)
        {
            float u = i / (float)Len;   // 0＝先、1＝矢羽
            if (1f - u < fade * 1.15f) continue;
            Vector2 p = tip - d * i;
            Put(high, p.x, p.y, Light[i < 3 ? 3 : 2]);
            if (i > 0 && i < 4) { Vector2 a = p + n * i * 0.7f, b = p - n * i * 0.7f; Put(high, a.x, a.y, Light[2]); Put(high, b.x, b.y, Light[2]); }   // やじり
            if (i > Len - 6) { Vector2 a = p + n * 2f - d, b = p - n * 2f - d; Put(high, a.x, a.y, Light[1]); Put(high, b.x, b.y, Light[1]); }          // 矢羽
        }
        for (int i = 0; i < 26; i++)   // 通った跡：ぽつぽつと残って消える
        {
            float back = Len + i * 3f;
            if (back > go || Gone(i * 5 + 3, 0.35f + fade + i / 30f)) continue;
            Vector2 p = tip - d * back + n * ((i % 3) - 1);
            Put(high, p.x, p.y, Light[i < 5 ? 1 : 0]);
        }
    }

    // 結び目のない金茶の布：左右に揺れながら落ち、水に着くと寝て、流れながら沈む
    void Cloth()
    {
        const float Fall = 0.95f;
        float k = Mathf.Clamp01(t / Fall), wet = Mathf.Clamp01((t - Fall) / 0.35f), run = Mathf.Max(0f, t - Fall), fade = Mathf.Clamp01((run - 1.5f) / 0.9f);
        if (t >= Fall && !landed) { landed = true; Spawn(Kind.Calm, transform.position + new Vector3(dir * 10f / Ppu, 0f, 0f)); }
        float x0 = dir * (10f * k + run * 20f) + Mathf.Sin(t * 5f) * 5f * (1f - wet), y0 = height * (1f - k * k * (0.6f + 0.4f * k)) - run * 3.5f;
        const int Len = 23;
        float slope = Mathf.Lerp(1.25f + Mathf.Sin(t * 6f) * 0.5f, 0f, wet), px = x0, py = y0;   // 0＝水面に寝る
        for (int i = 0; i < Len; i++)
        {
            float u = i / (float)Len, bend = slope * (1f + Mathf.Sin(t * 9f - u * 5f) * 0.45f * (1f - wet));
            px += dir * Mathf.Cos(bend); py += -Mathf.Sin(bend) * 0.9f;
            float wave = Mathf.Sin(u * 9f - t * 4f) * 1.3f * wet;
            if (Gone(i * 3 + 1, fade * 1.2f)) continue;
            Color32[] px2 = wet > 0f ? low : high;
            float lit = Mathf.Sin(u * 9f - t * (wet > 0f ? 4f : 9f));
            int c = lit > 0.35f ? 4 : lit > -0.4f ? 3 : 2;
            for (int w = -1; w <= 1; w++)
                if (wet < 0.5f) Put(px2, px + w * Mathf.Sin(bend), py + w * Mathf.Cos(bend), Gold[Mathf.Clamp(c - w - 1, 0, 4)]);
                else Put(px2, px, py + wave + w, Gold[Mathf.Clamp(c + w - 1, 0, 4)]);
            if (wet >= 0.5f && (i & 1) == 0) Put(px2, px, py + wave - 2f, Water[0]);   // 水に映る影
        }
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>()) if (sr.sprite != null) Destroy(sr.sprite);
        if (lowTex != null) Destroy(lowTex);
        if (highTex != null) Destroy(highTex);
    }
}
