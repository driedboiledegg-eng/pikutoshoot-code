using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ★ 読めない「この世界の文字」（2026-10-23）
//   手配書の見出しなど、人間側の言葉で書かれた所を、日本語の代わりにこの文字で書く。
//   1文字ずつ、縦の線に枝の線を足した形をドット絵で作る（同じ番号からは必ず同じ形）
public static class RuneText
{
    const int W = 5, H = 7;   // 1文字のマス目（外に1ドットの余白）
    static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();

    // 文字の並びを作る。seed が同じなら同じ言葉に見える
    public static RectTransform Make(Transform parent, int count, float height, Color color, int seed, string name = "Runes")
    {
        RectTransform row = UITheme.NewRect(name, parent);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = height * 0.22f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        float w = height * (W + 2f) / (H + 2f);
        for (int i = 0; i < count; i++)
        {
            Image g = UIArt.Icon(row, Glyph(seed * 31 + i * 7 + 3), "Rune");
            g.color = color;
            g.preserveAspect = false;
            g.rectTransform.sizeDelta = new Vector2(w, height);
        }
        row.sizeDelta = new Vector2(count * w + (count - 1) * h.spacing, height);
        return row;
    }

    public static Sprite Glyph(int seed)
    {
        if (cache.TryGetValue(seed, out Sprite s) && s != null) return s;
        System.Random rnd = new System.Random(seed);
        bool[,] px = new bool[W, H];

        // 縦の線（真ん中か、左右に2本）
        int stems = rnd.Next(4) == 0 ? 2 : 1;
        int[] stemX = stems == 2 ? new[] { 0, 4 } : new[] { 2 };
        foreach (int x in stemX) Line(px, x, 0, x, H - 1);

        // 枝：線の上の点から、角・辺の点へ
        int[] ys = { 0, 2, 4, 6 };
        int[] xs = { 0, 2, 4 };
        int branches = 1 + rnd.Next(3);
        for (int i = 0; i < branches; i++)
        {
            int sx = stemX[rnd.Next(stemX.Length)];
            int sy = ys[rnd.Next(ys.Length)];
            int ex = xs[rnd.Next(xs.Length)];
            if (ex == sx) ex = sx == 2 ? (rnd.Next(2) == 0 ? 0 : 4) : 2;
            int ey = Mathf.Clamp(sy + (rnd.Next(3) - 1) * 2, 0, H - 1);
            Line(px, sx, sy, ex, ey);
        }
        // ときどき小さな点
        if (rnd.Next(3) == 0) px[rnd.Next(2) == 0 ? 0 : 4, 6] = true;

        Texture2D tex = new Texture2D(W + 2, H + 2, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32 clear = new Color32(255, 255, 255, 0), ink = new Color32(255, 255, 255, 255);
        for (int y = 0; y < H + 2; y++)
            for (int x = 0; x < W + 2; x++)
            {
                bool on = x >= 1 && x <= W && y >= 1 && y <= H && px[x - 1, H - y];
                tex.SetPixel(x, y, on ? ink : clear);
            }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, W + 2, H + 2), new Vector2(0.5f, 0.5f), 100f);
        s.name = "rune_" + seed;
        cache[seed] = s;
        return s;
    }

    static void Line(bool[,] px, int x0, int y0, int x1, int y1)
    {
        int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
        while (true)
        {
            px[x0, y0] = true;
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }
}
