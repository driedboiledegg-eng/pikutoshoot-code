using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 魔法陣用のルーン文字（ドット絵）をコードで作る
//
// 画像素材を用意しなくても魔法陣らしく見えるよう、7×7ドットの文字を8種類持つ。
//   ・GlyphAtlas：8文字を横に並べたテクスチャ（浮かび上がる文字のパーティクル用）
//   ・RingBand ：上下に細い線、その間に文字が並ぶ帯（リングのLineRenderer用）
// 色は白で作り、使う側で属性の色を掛ける。
// 本番の魔法陣素材ができたら、このテクスチャを差し替えればよい。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class RuneGlyphs
{
    public const int GlyphCount = 8;
    const int GlyphSize = 7;
    const int Cell = 8;   // 1文字分のマス（文字7ドット＋余白1）

    // 「#」がドット。古代文字（ルーン）っぽい形
    static readonly string[][] Patterns =
    {
        new[] { "..#....", "..#..#.", "..#.#..", "..##...", "..#..#.", "..#.#..", "..##..." },
        new[] { "...#...", "..#.#..", ".#.#.#.", "#..#..#", ".#.#.#.", "..#.#..", "...#..." },
        new[] { "#..#..#", ".#.#.#.", "..###..", "...#...", "...#...", "...#...", "...#..." },
        new[] { "...#...", "..###..", ".#.#.#.", "#..#..#", "...#...", "...#...", "...#..." },
        new[] { "..###..", ".#...#.", "#.....#", "#..#..#", "#.....#", ".#...#.", "..###.." },
        new[] { "....#..", "...#...", "..#....", ".#####.", "....#..", "...#...", "..#...." },
        new[] { "...#...", "..#.#..", ".#...#.", "..#.#..", "...#...", "..#.#..", ".#...#." },
        new[] { "...#...", "..#.#..", "..#.#..", ".#.#.#.", ".#...#.", "#.....#", "#######" },
    };

    static Texture2D glyphAtlas;
    static Texture2D ringBand;

    // 8文字を横一列に並べたテクスチャ（64×8）
    public static Texture2D GlyphAtlas
    {
        get
        {
            if (glyphAtlas != null) return glyphAtlas;

            glyphAtlas = NewTexture(Cell * GlyphCount, Cell, "RuneGlyphAtlas", TextureWrapMode.Clamp);
            Color[] pixels = Clear(glyphAtlas.width * glyphAtlas.height);
            for (int g = 0; g < GlyphCount; g++)
                DrawGlyph(pixels, glyphAtlas.width, g, g * Cell, 0, 1f);

            glyphAtlas.SetPixels(pixels);
            glyphAtlas.Apply();
            return glyphAtlas;
        }
    }

    // リング用の帯（64×16）：上下の線＋文字4つ＋文字の間の小さな点。横に繰り返して使う
    public static Texture2D RingBand
    {
        get
        {
            if (ringBand != null) return ringBand;

            const int w = 64, h = 16;
            ringBand = NewTexture(w, h, "RuneRingBand", TextureWrapMode.Repeat);
            Color[] pixels = Clear(w * h);

            for (int x = 0; x < w; x++)
            {
                Set(pixels, w, x, 1, 0.6f);
                Set(pixels, w, x, 14, 0.6f);
            }

            int[] order = { 0, 3, 5, 1 };
            for (int i = 0; i < order.Length; i++)
            {
                int left = i * 16 + 2;
                DrawGlyph(pixels, w, order[i], left, 4, 1f);

                // 文字と文字の間の点
                int dot = i * 16 + 12;
                Set(pixels, w, dot, 7, 0.8f);
                Set(pixels, w, dot + 1, 7, 0.8f);
                Set(pixels, w, dot, 8, 0.8f);
                Set(pixels, w, dot + 1, 8, 0.8f);
            }

            ringBand.SetPixels(pixels);
            ringBand.Apply();
            return ringBand;
        }
    }

    static Texture2D NewTexture(int w, int h, string name, TextureWrapMode wrap)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = wrap,
            name = name
        };
    }

    static Color[] Clear(int length)
    {
        Color[] pixels = new Color[length];
        for (int i = 0; i < length; i++) pixels[i] = new Color(1f, 1f, 1f, 0f);
        return pixels;
    }

    // テクスチャは下から上へ行が増えるので、文字の1行目（上）を上側に描く
    static void DrawGlyph(Color[] pixels, int texWidth, int glyph, int left, int bottom, float alpha)
    {
        string[] rows = Patterns[glyph];
        for (int r = 0; r < GlyphSize; r++)
        {
            for (int c = 0; c < GlyphSize; c++)
            {
                if (rows[r][c] != '#') continue;
                Set(pixels, texWidth, left + c, bottom + (GlyphSize - 1 - r), alpha);
            }
        }
    }

    static void Set(Color[] pixels, int w, int x, int y, float a)
    {
        int h = pixels.Length / w;
        if (x < 0 || x >= w || y < 0 || y >= h) return;
        int i = y * w + x;
        pixels[i] = new Color(1f, 1f, 1f, Mathf.Max(pixels[i].a, a));
    }
}
