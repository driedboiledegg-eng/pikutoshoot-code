using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-15 くるくる回る正四面体のクリスタル（楔の結界の楔の代わり。開発者「小さい魔法陣の上に正 4 面体のクリスタルを生成、くるくる回す」）
//   絵はコードで作る：正四面体を縦の軸で回した 12 コマを、ドットで塗る（面ごとの明るさ・縁取り）。ふわふわ上下する
public class SpinCrystal : MonoBehaviour
{
    const int W = 18, H = 22, Frames = 12;
    static readonly Dictionary<int, Sprite[]> cache = new Dictionary<int, Sprite[]>();

    Sprite[] frames;
    SpriteRenderer sr;
    float t, fps = 12f, baseY;
    public SpriteRenderer Renderer => sr;

    public static SpinCrystal Make(Transform parent, Vector3 worldPos, Color color, float height, string layer = "Effect", int order = 12)
    {
        GameObject g = new GameObject("SpinCrystal");
        if (parent != null) g.transform.SetParent(parent, true);
        g.transform.position = worldPos;
        SpinCrystal c = g.AddComponent<SpinCrystal>();
        c.frames = Get(color);
        c.sr = g.AddComponent<SpriteRenderer>();
        c.sr.sprite = c.frames[0];
        RenderLayers.Set(c.sr, layer);
        c.sr.sortingOrder = order;
        c.baseY = g.transform.localPosition.y;
        g.transform.localScale = Vector3.one * (height / (H / 32f));
        c.t = Random.value;
        return c;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (sr != null && frames != null) sr.sprite = frames[(int)(t * fps) % Frames];
        Vector3 p = transform.localPosition;
        p.y = baseY + 0.05f * Mathf.Sin(t * 3f);
        transform.localPosition = p;
    }

    static Sprite[] Get(Color color)
    {
        int key = ((int)(color.r * 255) << 16) | ((int)(color.g * 255) << 8) | (int)(color.b * 255);
        if (cache.TryGetValue(key, out Sprite[] s)) return s;
        s = new Sprite[Frames];
        float rt = Mathf.Sqrt(8f / 9f);
        Vector3[] v0 = {
            new Vector3(0f, 1f, 0f),
            new Vector3(rt, -1f / 3f, 0f),
            new Vector3(-rt * 0.5f, -1f / 3f, rt * 0.866f),
            new Vector3(-rt * 0.5f, -1f / 3f, -rt * 0.866f),
        };
        int[][] faces = { new[] { 0, 1, 2 }, new[] { 0, 2, 3 }, new[] { 0, 3, 1 }, new[] { 1, 3, 2 } };
        Vector3 light = new Vector3(-0.45f, 0.6f, 0.65f).normalized;
        Color dark = Color.Lerp(color, Color.black, 0.6f), lit = Color.Lerp(color, Color.white, 0.35f);
        Color32 outline = Color.Lerp(color, Color.black, 0.75f);
        for (int f = 0; f < Frames; f++)
        {
            Quaternion q = Quaternion.Euler(14f, f * (120f / Frames), 0f);   // 3 回で同じ形にもどる（120 度）
            Vector3[] v = new Vector3[4];
            for (int i = 0; i < 4; i++) v[i] = q * v0[i];
            Color32[] px = new Color32[W * H];
            float[] depth = new float[W * H];
            for (int i = 0; i < depth.Length; i++) depth[i] = float.NegativeInfinity;
            float sc = 8.6f;
            foreach (int[] fc in faces)
            {
                Vector3 a = v[fc[0]], b = v[fc[1]], c = v[fc[2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(n, (a + b + c) / 3f) < 0f) n = -n;   // 外向き
                if (n.z < 0f) continue;                               // 奥向きの面は描かない（視線は +z から）
                float k = Mathf.Clamp01(0.25f + 0.75f * Vector3.Dot(n, light));
                Color col = Color.Lerp(dark, lit, k); col.a = 1f;
                Vector2 A = P(a, sc), B = P(b, sc), C = P(c, sc);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                        if (!Bary(p, A, B, C, out float u, out float vv, out float w)) continue;
                        float z = a.z * u + b.z * vv + c.z * w;
                        if (z <= depth[y * W + x]) continue;
                        depth[y * W + x] = z;
                        float edge = Mathf.Min(u, Mathf.Min(vv, w));
                        px[y * W + x] = edge < 0.04f ? (Color32)Color.Lerp(col, Color.white, 0.45f) : (Color32)col;   // 稜線を明るく
                    }
            }
            // 外の縁取り
            Color32[] o = (Color32[])px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (px[y * W + x].a != 0) continue;
                    bool near = (x > 0 && px[y * W + x - 1].a != 0) || (x < W - 1 && px[y * W + x + 1].a != 0) ||
                                (y > 0 && px[(y - 1) * W + x].a != 0) || (y < H - 1 && px[(y + 1) * W + x].a != 0);
                    if (near) o[y * W + x] = outline;
                }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(o); tex.Apply();
            s[f] = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 32f);
        }
        cache[key] = s;
        return s;
    }
    static Vector2 P(Vector3 v, float sc) => new Vector2(W * 0.5f + v.x * sc, H * 0.5f + v.y * sc * 1.15f - 0.5f);
    static bool Bary(Vector2 p, Vector2 a, Vector2 b, Vector2 c, out float u, out float v, out float w)
    {
        float d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
        u = v = w = 0f;
        if (Mathf.Abs(d) < 1e-5f) return false;
        u = ((b.y - c.y) * (p.x - c.x) + (c.x - b.x) * (p.y - c.y)) / d;
        v = ((c.y - a.y) * (p.x - c.x) + (a.x - c.x) * (p.y - c.y)) / d;
        w = 1f - u - v;
        return u >= 0f && v >= 0f && w >= 0f;
    }
}
