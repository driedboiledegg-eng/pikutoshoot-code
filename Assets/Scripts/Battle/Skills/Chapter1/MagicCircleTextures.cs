using UnityEngine;
using System.Collections.Generic;

// ★ 魔法陣の絵をコードで描く（2026-10-22）
//   1つの魔法陣は3枚の層（外側＝輪と文字・中＝星形・芯＝小さな輪）に分かれていて、層ごとに回して展開する。
//   白で描き、色は SpriteRenderer の color で付ける。ドット絵に合わせて点フィルター
public static class MagicCircleTextures
{
    public enum Style
    {
        Holy,   // 祈り：二重の輪・十字と四角
        Star,   // 占い・炎：五芒星
        Hex,    // 号令：六芒星
        Beast,  // 獣：牙のような三角
        Rune,   // ふつう：文字の輪
        Eye,    // ★ 2026-12-10 狙う・見通す：瞳（外＝まつ毛のような刻みと文字、中＝まぶたの形と虹彩の筋、芯＝瞳孔）。矢雨
        EyeLid, // ★ 2026-12-10 まぶただけ（中の層）。2 枚を逆に回して重ねる（EyeCircleFx）
        EyeIris,// ★ 2026-12-10 虹彩だけ（中の層。ふちと筋と小さな文字）。回す（EyeCircleFx）
        Leaf,   // ★ 2026-12-11 回復（森の恵み）：外＝葉の冠（輪の間に葉が並ぶ）と文字、中＝蔓の波打つ輪、芯＝小さな輪と点（BloomCircleFx）
        LeafPlain, // ★ 2026-12-11 動物（鹿）用：文字の無い葉の冠
        Boundary,  // ★ 2026-12-25 境（渡らずの縄）：外＝綯った縄の輪と文字、芯＝葉。杭と杭の間の縄は BoundaryCircleFx が描く
    }
    public enum Layer { Outer, Middle, Core }

    const int Size = 128;
    static readonly Dictionary<(Style, Layer), Sprite> cache = new Dictionary<(Style, Layer), Sprite>();

    public static Sprite Get(Style style, Layer layer)
    {
        if (cache.TryGetValue((style, layer), out Sprite s) && s != null) return s;
        float[] a = new float[Size * Size];
        Draw(a, style, layer);
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[Size * Size];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a[i]) * 255));
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        s.name = $"MagicCircle_{style}_{layer}";
        cache[(style, layer)] = s;
        return s;
    }

    // ─── 描く ───
    static void Draw(float[] a, Style style, Layer layer)
    {
        const float R = Size / 2f - 1f;
        switch (layer)
        {
            case Layer.Outer:
                Ring(a, R, 1.6f);
                Ring(a, R - 9f, 1f);
                if (style == Style.Beast) { Teeth(a, 12, R - 9f, R - 20f, 1.2f); break; }
                if (style == Style.Leaf || style == Style.LeafPlain)
                {
                    for (int i = 0; i < 14; i++) LeafShape(a, Polar(R - 4.5f, i * 360f / 14f), i * 360f / 14f + 90f, 7f, 2.6f, 1f);   // 輪の間に葉の冠
                    if (style == Style.Leaf) Glyphs(a, 14, R - 15f, 2f, 71);
                    break;
                }
                if (style == Style.Eye)
                {
                    Glyphs(a, 18, R - 4.5f, 2.4f, 97);
                    Ticks(a, 24, R - 9f, R - 17f, 1.1f);   // まつ毛のような細い刻み
                    break;
                }
                if (style == Style.Boundary)
                {
                    for (int i = 0; i < 40; i++) Line(a, Polar(R - 1f, i * 9f), Polar(R - 8f, i * 9f + 7f), 1f);   // 綯った目
                    Glyphs(a, 20, R - 15f, 2f, 131);
                    break;
                }
                Glyphs(a, style == Style.Holy ? 16 : 20, R - 4.5f, 2.4f, (int)style * 31 + 7);
                Ticks(a, style == Style.Hex ? 6 : 8, R - 9f, R - 15f, 1.2f);
                break;

            case Layer.Middle:
                float r = R * 0.72f;
                if (style == Style.EyeLid)
                {
                    Almond(a, R * 0.9f, R * 0.46f, 1.8f);   // まぶた（葉の形）
                    Almond(a, R * 0.84f, R * 0.4f, 1f);     // 内側の細い線
                    Dots(a, 2, R * 0.9f, 2.5f, 0f);          // 目じり・目がしらの点
                    break;
                }
                if (style == Style.Leaf || style == Style.LeafPlain)
                {
                    // 蔓：波打つ輪と、ところどころの小さな葉
                    Vector2 prev = Vector2.zero;
                    for (int i = 0; i <= 96; i++)
                    {
                        float ang = i / 96f * 360f;
                        float rr = r + 2.2f * Mathf.Sin(ang * Mathf.Deg2Rad * 8f);
                        Vector2 p = Polar(rr, ang);
                        if (i > 0) Line(a, prev, p, 1.2f);
                        prev = p;
                    }
                    for (int i = 0; i < 8; i++) LeafShape(a, Polar(r + 4f, i * 45f + 22.5f), i * 45f + 22.5f + 60f, 4.5f, 1.8f, 1f);
                    break;
                }
                if (style == Style.EyeIris)
                {
                    Ring(a, R * 0.4f, 1.6f);                 // 虹彩のふち
                    Ring(a, R * 0.33f, 1f);
                    Ticks(a, 32, R * 0.33f, R * 0.17f, 1f);  // 虹彩の筋
                    Glyphs(a, 8, R * 0.365f, 1.6f, 53);      // 小さな文字
                    break;
                }
                Ring(a, r, 1.2f);
                switch (style)
                {
                    case Style.Holy:
                        Polygram(a, 4, 1, r, 1.2f, 45f);      // 四角
                        Polygram(a, 4, 1, r, 1.2f, 0f);       // ひし形
                        Line(a, new Vector2(0, -r), new Vector2(0, r), 1.2f);
                        Line(a, new Vector2(-r, 0), new Vector2(r, 0), 1.2f);
                        break;
                    case Style.Star:
                        Polygram(a, 5, 2, r, 1.3f, 90f);      // 五芒星
                        Dots(a, 5, r, 3f, 90f);
                        break;
                    case Style.Hex:
                        Polygram(a, 3, 1, r, 1.3f, 90f);      // 六芒星（三角2つ）
                        Polygram(a, 3, 1, r, 1.3f, 270f);
                        Dots(a, 6, r, 2.5f, 90f);
                        break;
                    case Style.Beast:
                        Polygram(a, 6, 1, r, 1.2f, 0f);
                        Teeth(a, 6, r, r * 0.55f, 1.2f);
                        break;
                    case Style.Eye:
                        Almond(a, r * 0.98f, r * 0.52f, 1.4f);          // まぶた（アーモンドの形）
                        Ring(a, r * 0.46f, 1.3f);                        // 虹彩のふち
                        Ticks(a, 28, r * 0.46f, r * 0.24f, 1f);          // 虹彩の筋
                        break;
                    default:
                        Polygram(a, 8, 3, r, 1.1f, 0f);       // 八芒星
                        break;
                }
                break;

            case Layer.Core:
                float c = R * 0.3f;
                Ring(a, c, 1.2f);
                Ring(a, c * 0.55f, 1f);
                Disc(a, 2.5f);
                if (style == Style.Boundary) { for (int i = 0; i < 5; i++) LeafShape(a, Polar(c * 0.62f, 90f + i * 72f), 90f + i * 72f, c * 0.42f, c * 0.2f, 1f); break; }   // 5 枚の葉
                if (style == Style.Eye) { Disc(a, c * 0.62f); Ring(a, c * 1.05f, 1f); break; }   // 瞳孔（塗りつぶし）
                if (style == Style.Leaf || style == Style.LeafPlain) { Dots(a, 6, c * 0.75f, 1.5f, 90f); break; }   // 小さな輪と点（真ん中から芽が出る）
                if (style == Style.Holy) { Polygram(a, 4, 1, c, 1f, 45f); }
                else if (style == Style.Star) { Polygram(a, 5, 2, c * 0.9f, 1f, 270f); }
                else Ticks(a, 6, c, c * 0.6f, 1f);
                break;
        }
    }

    // 葉の形：中心 c、向き deg（先が向く方）、長さの半分 len・幅の半分 wid
    static void LeafShape(float[] a, Vector2 c, float deg, float len, float wid, float lw)
    {
        const int N = 12;
        Vector2 dir = Polar(1f, deg), side = new Vector2(-dir.y, dir.x);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector2 prev = c - dir * len;
            for (int i = 1; i <= N; i++)
            {
                float u = Mathf.Lerp(-1f, 1f, i / (float)N);
                Vector2 p = c + dir * (u * len) + side * (s * wid * (1f - u * u));
                Line(a, prev, p, lw);
                prev = p;
            }
        }
        Line(a, c - dir * len * 0.8f, c + dir * len * 0.6f, 0.8f);   // 葉脈
    }

    // まぶたの形：横幅 w・高さ h のアーモンド（上下 2 本の弧）
    static void Almond(float[] a, float w, float h, float lw)
    {
        const int N = 48;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 prev = new Vector2(-w, 0f);
            for (int i = 1; i <= N; i++)
            {
                float x = Mathf.Lerp(-w, w, i / (float)N);
                float y = side * h * (1f - (x / w) * (x / w));
                Vector2 p = new Vector2(x, y);
                Line(a, prev, p, lw);
                prev = p;
            }
        }
    }

    static void Plot(float[] a, int x, int y, float v)
    {
        if (x < 0 || y < 0 || x >= Size || y >= Size) return;
        int i = y * Size + x;
        if (v > a[i]) a[i] = v;
    }

    static Vector2 C => new Vector2(Size / 2f - 0.5f, Size / 2f - 0.5f);

    static void Ring(float[] a, float r, float w)
    {
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), C) - r);
                if (d <= w * 0.5f + 0.25f) Plot(a, x, y, 1f);
            }
    }

    static void Disc(float[] a, float r)
    {
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                if (Vector2.Distance(new Vector2(x, y), C) <= r) Plot(a, x, y, 1f);
    }

    static void Line(float[] a, Vector2 p0, Vector2 p1, float w)
    {
        p0 += C; p1 += C;
        int minX = Mathf.FloorToInt(Mathf.Min(p0.x, p1.x) - w), maxX = Mathf.CeilToInt(Mathf.Max(p0.x, p1.x) + w);
        int minY = Mathf.FloorToInt(Mathf.Min(p0.y, p1.y) - w), maxY = Mathf.CeilToInt(Mathf.Max(p0.y, p1.y) + w);
        Vector2 d = p1 - p0;
        float len2 = Mathf.Max(0.0001f, d.sqrMagnitude);
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 p = new Vector2(x, y);
                float t = Mathf.Clamp01(Vector2.Dot(p - p0, d) / len2);
                if (Vector2.Distance(p, p0 + d * t) <= w * 0.5f + 0.25f) Plot(a, x, y, 1f);
            }
    }

    static Vector2 Polar(float r, float deg) =>
        new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;

    // n角形の頂点を k 個とばしで結ぶ（5,2＝五芒星）
    static void Polygram(float[] a, int n, int k, float r, float w, float rot)
    {
        for (int i = 0; i < n; i++)
            Line(a, Polar(r, rot + 360f / n * i), Polar(r, rot + 360f / n * ((i + k) % n)), w);
    }

    static void Ticks(float[] a, int n, float r0, float r1, float w)
    {
        for (int i = 0; i < n; i++)
        {
            float deg = 360f / n * i;
            Line(a, Polar(r0, deg), Polar(r1, deg), w);
        }
    }

    static void Dots(float[] a, int n, float r, float dotR, float rot)
    {
        for (int i = 0; i < n; i++)
        {
            Vector2 p = Polar(r, rot + 360f / n * i) + C;
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float d = new Vector2(x, y).magnitude;
                    if (Mathf.Abs(d - dotR) <= 0.7f) Plot(a, Mathf.RoundToInt(p.x + x), Mathf.RoundToInt(p.y + y), 1f);
                }
        }
    }

    // 牙：外から内へ向かう三角
    static void Teeth(float[] a, int n, float r0, float r1, float w)
    {
        for (int i = 0; i < n; i++)
        {
            float deg = 360f / n * i, half = 360f / n * 0.22f;
            Vector2 tip = Polar(r1, deg);
            Line(a, Polar(r0, deg - half), tip, w);
            Line(a, Polar(r0, deg + half), tip, w);
        }
    }

    // 文字のような小さな線（輪に沿って並べる）
    static void Glyphs(float[] a, int n, float r, float size, int seed)
    {
        System.Random rnd = new System.Random(seed);
        for (int i = 0; i < n; i++)
        {
            float deg = 360f / n * (i + 0.5f);
            Vector2 center = Polar(r, deg);
            Vector2 up = Polar(1f, deg), side = new Vector2(-up.y, up.x);
            int strokes = 2 + rnd.Next(2);
            for (int s = 0; s < strokes; s++)
            {
                Vector2 p0 = center + side * ((float)rnd.NextDouble() - 0.5f) * size * 2f + up * ((float)rnd.NextDouble() - 0.5f) * size;
                Vector2 p1 = center + side * ((float)rnd.NextDouble() - 0.5f) * size * 2f + up * ((float)rnd.NextDouble() - 0.5f) * size;
                Line(a, p0, p1, 1f);
            }
        }
    }
}
