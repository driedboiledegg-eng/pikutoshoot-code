using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-09 ドットの小物（コードで描く。1 ワールド 32 ドット＝キャラと同じ細かさ。docs/SKILL_FX_PLAN.md）
//   Star(arm)：十字のきらめき（腕の長さ arm ドット。腕を伸ばし縮みさせて光らせる＝回さないのでドットが崩れない）
//   Feather(i)：小さな羽（3 種。ひらひら落ちる余韻・羽が散る時に使う）
public static class PixelSpark
{
    public const int PixelsPerUnit = 32;
    static readonly Dictionary<int, Sprite> stars = new Dictionary<int, Sprite>();
    static Sprite[] feathers;

    public static Sprite Star(int arm)
    {
        arm = Mathf.Clamp(arm, 1, 24);
        if (stars.TryGetValue(arm, out Sprite sp) && sp != null) return sp;
        int n = arm * 2 + 3, c = n / 2;
        Color32[] px = new Color32[n * n];
        void Put(int x, int y, float a) { if (x < 0 || y < 0 || x >= n || y >= n) return; int i = y * n + x; byte b = (byte)(Mathf.Clamp01(a) * 255f); if (b > px[i].a) px[i] = new Color32(255, 255, 255, b); }
        // 真ん中は 3×3 でまるごと明るく
        for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) Put(c + x, c + y, (x == 0 || y == 0) ? 1f : 0.6f);
        // 縦横の腕：先へ行くほど細く薄く、先の方は 1 つおき
        for (int k = 2; k <= arm + 1; k++)
        {
            float u = (k - 1f) / arm;
            if (u > 0.7f && (k & 1) == 1) continue;
            float a = 1f - u * 0.55f;
            Put(c + k, c, a); Put(c - k, c, a); Put(c, c + k, a); Put(c, c - k, a);
        }
        // 斜めの短い腕（腕の 3 分の 1）
        for (int k = 2; k <= Mathf.Max(1, arm / 3); k++) { float a = 0.5f; Put(c + k, c + k, a); Put(c - k, c + k, a); Put(c + k, c - k, a); Put(c - k, c - k, a); }
        sp = MakeSprite(px, n, n, "PixelStar");
        stars[arm] = sp;
        return sp;
    }

    public static Sprite Feather(int i)
    {
        if (feathers == null)
        {
            feathers = new Sprite[3];
            // 7×3〜9×3 の小さな羽（白で描き、色は呼び手が付ける）。縦長。軸が明るく、羽の縁が少し暗い
            string[][] art =
            {
                new[] { ".#.", "###", "###", "###", "###", ".#.", ".#." },
                new[] { ".#.", ".##", "###", "###", "##.", ".#.", ".#.", ".#." },
                new[] { ".#.", "##.", "###", "###", ".##", "###", ".#.", ".#.", ".#." },
            };
            for (int f = 0; f < 3; f++)
            {
                string[] rows = art[f];
                int w = 3, h = rows.Length;
                Color32[] px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[h - 1 - y][x];
                    if (ch != '#') continue;
                    byte a = (byte)(x == 1 ? 255 : 190);
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
                feathers[f] = MakeSprite(px, w, h, "PixelFeather");
            }
        }
        return feathers[((i % 3) + 3) % 3];
    }

    static Sprite MakeSprite(Color32[] px, int w, int h, string name)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name };
        tex.SetPixels32(px); tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
    }
}
