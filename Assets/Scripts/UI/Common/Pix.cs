using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ UI の面をコードだけで描く（2026-11-26。docs/UI_REBUILD.md §2）
//
//   絵のファイルは 1 枚も使わない。ここで小さなドット絵の板（12×12 ドット）を作り、
//   9 スライスで引き伸ばして全部の面に使う。
//     ・1 ドット ＝ 4 テクセル ＝ 画面の 4 単位（small の時は 2 単位）
//     ・Frame／Raised／Well／Slot は Image.color が「ふちの色」。
//       中の暗い面は絵の中に焼いてあるので、色を 1 つ渡すだけで「ふち＋暗い面」の板になる
//     ・Solid は中まで色の付いた板（決めるボタン・札）
//     ・Flat／Outline／OutlineThick は色をそのまま使う（ただの面・枠線）
//   画面の奥の星空（Backdrop）もここで作る。
//
//   ※ 色空間はリニア。絵の明るさ（shade）は「リニアで掛けた後」に狙いの色になる値にしてある
//     （暗い面は、普通に掛けるより少し明るい値が要る）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Pix
{
    public const int Dot = 4;      // 1 ドットのテクセル数
    const int Tile = 12;           // 板 1 枚のドット数
    const int Edge = 4;            // 9 スライスのふち（ドット）

    public enum Shape
    {
        Frame,          // 面：ふち＋暗い面（画面の板・枠）
        Raised,         // 浮いた面：明るいふち＋少し明るい面（行・押せる物）
        Solid,          // 中まで色の板（決めるボタン・札・印）
        Well,           // くぼみ：細いふち＋とても暗い面（数字の入れ物・窓）
        Slot,           // 絵の入れ物：ふちの色がにじむ暗い面（レアリティの枠）
        Flat,           // ただの面（角を 1 ドット欠いただけ）
        Outline,        // 枠線（1 ドット）
        OutlineThick,   // 枠線（2 ドット）
    }

    static readonly Sprite[] sprites = new Sprite[8];
    static Sprite disc;

    public static Sprite Get(Shape shape)
    {
        int i = (int)shape;
        if (sprites[i] != null) return sprites[i];

        int size = Tile * Dot;
        Color32[] px = new Color32[size * size];
        int cut = shape == Shape.Flat ? 1 : 2;
        for (int ty = 0; ty < size; ty++)
        {
            int y = ty / Dot;
            for (int tx = 0; tx < size; tx++)
            {
                int x = tx / Dot;
                Shade(shape, Ring(x, y, Tile, Tile, cut), y, Tile, out float shade, out float alpha);
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(shade) * 255f);
                px[(size - 1 - ty) * size + tx] = new Color32(v, v, v, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        Texture2D tex = NewTexture(size, size, FilterMode.Bilinear);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        float b = Edge * Dot;
        Sprite s = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        s.name = "pix_" + shape.ToString().ToLowerInvariant();
        sprites[i] = s;
        return s;
    }

    // ふちから何ドット目か（外＝-1）。角は斜めに cut ドット欠く
    static int Ring(int x, int y, int w, int h, int cut)
    {
        int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));
        int cx = Mathf.Min(x, w - 1 - x), cy = Mathf.Min(y, h - 1 - y);
        int corner = cx + cy - cut;
        if (corner < 0) return -1;
        return Mathf.Min(d, corner);
    }

    // 形ごとの明るさ。r＝ふちからのドット数、y＝上からのドット数
    static void Shade(Shape s, int r, int y, int h, out float shade, out float alpha)
    {
        alpha = r < 0 ? 0f : 1f;
        switch (s)
        {
            case Shape.Frame:
                shade = r <= 0 ? 0.10f : r == 1 ? (y >= h - 2 ? 0.72f : 1f) : y == 2 ? 0.42f : y == h - 3 ? 0.28f : 0.35f;
                break;
            case Shape.Raised:
                shade = r <= 0 ? 0.10f : r == 1 ? (y >= h - 2 ? 0.62f : 1f) : y == 2 ? 0.48f : y >= h - 4 ? 0.25f : 0.36f;
                break;
            case Shape.Solid:
                shade = r <= 0 ? 0.18f : y == 1 ? 1f : y >= h - 3 ? 0.70f : 0.95f;
                break;
            case Shape.Well:
                shade = r <= 0 ? 1f : r == 1 ? 0.55f : y == 2 ? 0.28f : 0.40f;
                break;
            case Shape.Slot:
                shade = r <= 0 ? 1f : r == 1 ? 0.55f : y == 2 ? 0.12f : 0.19f;
                break;
            case Shape.Outline:
                shade = 1f; alpha = r == 0 ? 1f : 0f;
                break;
            case Shape.OutlineThick:
                shade = 1f; alpha = (r == 0 || r == 1) ? 1f : 0f;
                break;
            default:
                shade = 1f;
                break;
        }
    }

    static Texture2D NewTexture(int w, int h, FilterMode filter)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = filter;
        return tex;
    }

    public static bool IsPix(Sprite s) => s != null && s.name.StartsWith("pix_");

    // 枠つきの板か（縁がつぶれないよう、大きさに合わせてドットの大きさを変える物）
    public static bool IsPlate(Sprite s)
    {
        if (s == null) return false;
        return s == sprites[(int)Shape.Frame] || s == sprites[(int)Shape.Raised] || s == sprites[(int)Shape.Solid]
            || s == sprites[(int)Shape.Well] || s == sprites[(int)Shape.Slot]
            || s == sprites[(int)Shape.Outline] || s == sprites[(int)Shape.OutlineThick];
    }

    // 板の大きさに合わせてドットの大きさを選ぶ（PixFit を付ける）。大きさが決まっていない板・色で面を選ぶ古い入口に使う
    public static Image Fit(Image img)
    {
        PixFit.Add(img);
        return img;
    }

    // 形と色を Image に付ける。small＝小さい物（48 単位より小さい札・印・ゲージ）は 1 ドット 2 単位にする
    public static Image Apply(Image img, Shape shape, Color tint, bool small = false)
    {
        if (img == null) return null;
        img.sprite = Get(shape);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = small ? 2f : 1f;
        img.color = tint;
        return img;
    }

    public static Image Box(Transform parent, Shape shape, Color tint, string name = "Box", bool raycast = false, bool small = false)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        Apply(img, shape, tint, small);
        img.raycastTarget = raycast;
        return img;
    }

    // ドットの丸（12 ドット）。小さな印・玉・ゲージの目盛りに使う
    public static Sprite Disc
    {
        get
        {
            if (disc != null) return disc;
            int size = Tile * Dot;
            Color32[] px = new Color32[size * size];
            float c = Tile * 0.5f;
            for (int ty = 0; ty < size; ty++)
            {
                float dy = ty / Dot + 0.5f - c;
                for (int tx = 0; tx < size; tx++)
                {
                    float dx = tx / Dot + 0.5f - c;
                    bool inside = dx * dx + dy * dy <= c * c;
                    px[(size - 1 - ty) * size + tx] = new Color32(255, 255, 255, inside ? (byte)255 : (byte)0);
                }
            }
            Texture2D tex = NewTexture(size, size, FilterMode.Bilinear);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            disc = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            disc.name = "pix_disc";
            return disc;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 点線の輪（軌道の絵）。dots＝点の数。太さは 1 ドット
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    static readonly System.Collections.Generic.Dictionary<int, Sprite> rings = new System.Collections.Generic.Dictionary<int, Sprite>();

    // diameterDots＝輪の直径（ドット）。gap＝点と点のあいだ（ドット。0 で実線）
    public static Sprite OrbitRing(int diameterDots, int gap = 2)
    {
        diameterDots = Mathf.Clamp(diameterDots, 8, 240);
        int key = diameterDots * 16 + Mathf.Clamp(gap, 0, 15);
        if (rings.TryGetValue(key, out Sprite s) && s != null) return s;

        int n = diameterDots;
        Color32[] px = new Color32[n * n];
        float c = n * 0.5f, rad = n * 0.5f - 0.5f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                bool on = Mathf.Abs(d - rad + 0.5f) <= 0.5f;
                if (on && gap > 0)
                {
                    // 輪に沿った長さで点と切れ目を分ける
                    float along = (Mathf.Atan2(dy, dx) + Mathf.PI) * rad;
                    on = Mathf.Repeat(along, gap + 1f) < 1f;
                }
                px[y * n + x] = new Color32(255, 255, 255, on ? (byte)255 : (byte)0);
            }
        }
        Texture2D tex = NewTexture(n, n, FilterMode.Point);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        s = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f / Dot);
        s.name = "pix_ring";
        rings[key] = s;
        return s;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の奥：星空（270×480 ドット。上から下へ色が変わり、星雲と星がある）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public enum Sky { Home, Forge, Shop, Death, Codex, Title }

    public const int SkyW = 270, SkyH = 480;
    static readonly Sprite[] skies = new Sprite[6];
    static readonly int[,] Bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

    public static Sprite Backdrop(Sky sky)
    {
        int i = (int)sky;
        if (skies[i] != null) return skies[i];

        Color32 top, bottom; Vector3 neb; int seed;
        switch (sky)
        {
            case Sky.Forge: top = Hex(0x0E1018); bottom = Hex(0x1A1826); neb = new Vector3(58f, 30f, 16f); seed = 11; break;
            case Sky.Shop:  top = Hex(0x0A1420); bottom = Hex(0x10263A); neb = new Vector3(16f, 44f, 52f); seed = 23; break;
            case Sky.Death: top = Hex(0x0D0A18); bottom = Hex(0x1C1030); neb = new Vector3(52f, 14f, 44f); seed = 31; break;
            case Sky.Codex: top = Hex(0x0A1220); bottom = Hex(0x14203A); neb = new Vector3(20f, 34f, 60f); seed = 43; break;
            case Sky.Title: top = Hex(0x070A16); bottom = Hex(0x151A3C); neb = new Vector3(40f, 24f, 70f); seed = 3; break;
            default:        top = Hex(0x0B1020); bottom = Hex(0x131A36); neb = new Vector3(34f, 20f, 58f); seed = 7; break;
        }

        int w = SkyW, h = SkyH;
        float[] r = new float[w * h], g = new float[w * h], b = new float[w * h];
        const int steps = 10;
        for (int y = 0; y < h; y++)
        {
            float f = y / (h - 1f);
            float q = f * steps;
            int q0 = Mathf.FloorToInt(q);
            float qf = q - q0;
            for (int x = 0; x < w; x++)
            {
                float bay = Bayer[y & 3, x & 3];
                // 空の色：10 段に分け、段の境目は網点でつなぐ
                int qi = qf > (bay + 0.5f) / 16f ? q0 + 1 : q0;
                float f2 = Mathf.Min(1f, qi / (float)steps);
                float cr = Mathf.Lerp(top.r, bottom.r, f2), cg = Mathf.Lerp(top.g, bottom.g, f2), cb = Mathf.Lerp(top.b, bottom.b, f2);
                // 星雲：ゆるい雲を 4 段の濃さにして網点でつなぐ
                float n = Fbm(x / 48f, y / 48f, seed);
                float n2 = Fbm(x / 30f + 9f, y / 30f + 3f, seed);
                float lvl = Mathf.Floor(Mathf.Max(0f, n - 0.5f) * 2f * 4f + bay / 16f) / 4f;
                int k = y * w + x;
                r[k] = cr + neb.x * lvl * (0.6f + 0.4f * n2);
                g[k] = cg + neb.y * lvl;
                b[k] = cb + neb.z * lvl;
            }
        }

        // 星（青白・金・水色。たまに十字に光る）
        int count = w * h / 260;
        for (int sIdx = 0; sIdx < count; sIdx++)
        {
            int sx = (int)(Hash(sIdx, 1, seed) * w), sy = (int)(Hash(sIdx, 2, seed) * h);
            float kind = Hash(sIdx, 3, seed);
            Vector3 col = kind < 0.7f ? new Vector3(200f, 210f, 255f) : kind < 0.9f ? new Vector3(255f, 236f, 190f) : new Vector3(170f, 230f, 255f);
            float bright = 0.35f + 0.65f * Hash(sIdx, 4, seed);
            Star(r, g, b, w, h, sx, sy, col * bright);
            if (Hash(sIdx, 5, seed) < 0.08f)
            {
                Vector3 arm = col * (bright * 0.45f);
                Star(r, g, b, w, h, sx - 1, sy, arm); Star(r, g, b, w, h, sx + 1, sy, arm);
                Star(r, g, b, w, h, sx, sy - 1, arm); Star(r, g, b, w, h, sx, sy + 1, arm);
            }
        }

        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int k = y * w + x;
                px[(h - 1 - y) * w + x] = new Color32(Byte(r[k]), Byte(g[k]), Byte(b[k]), 255);
            }
        Texture2D tex = NewTexture(w, h, FilterMode.Point);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f / Dot);
        sp.name = "pix_sky_" + sky.ToString().ToLowerInvariant();
        skies[i] = sp;
        return sp;
    }

    static void Star(float[] r, float[] g, float[] b, int w, int h, int x, int y, Vector3 c)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return;
        int k = y * w + x;
        r[k] = Mathf.Max(r[k], c.x); g[k] = Mathf.Max(g[k], c.y); b[k] = Mathf.Max(b[k], c.z);
    }

    static byte Byte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);
    static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);

    // 0〜1 の乱数（場所と種で決まる）
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            n = (n ^ (n >> 13)) * 1274126177u;
            n ^= n >> 16;
            return (n & 0xFFFFFF) / 16777216f;
        }
    }

    static float Noise(float x, float y, int seed)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float xf = x - xi, yf = y - yi;
        float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
    }

    static float Fbm(float x, float y, int seed) =>
        Noise(x, y, seed) * 0.5f + Noise(x * 2f, y * 2f, seed) * 0.25f + Noise(x * 4f, y * 4f, seed) * 0.125f + Noise(x * 8f, y * 8f, seed) * 0.0625f;
}
