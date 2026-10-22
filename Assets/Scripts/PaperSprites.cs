using UnityEngine;

// ★ 古い紙・木の机の絵をコードで描く（2026-10-22、UIを中世ファンタジーの古い紙の雰囲気に）
//   白っぽく描いておき、Image の色で紙・札の色を付ける（UITheme の色）
public static class PaperSprites
{
    static Sprite parchment, tag, wood, rule;

    // 値ノイズ（なめらかなランダム）
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 2147483647;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    static float Noise(float x, float y, int seed, int periodX = 0)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        int x1 = x0 + 1;
        if (periodX > 0) { x0 = ((x0 % periodX) + periodX) % periodX; x1 = ((x1 % periodX) + periodX) % periodX; }
        float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y0 + 1, seed), d = Hash(x1, y0 + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Fbm(float x, float y, int seed, int periodX = 0)
    {
        float v = 0f, amp = 0.5f, f = 1f;
        for (int i = 0; i < 4; i++)
        {
            v += amp * Noise(x * f, y * f, seed + i * 17, periodX > 0 ? periodX * (int)f : 0);
            amp *= 0.5f; f *= 2f;
        }
        return v;
    }

    // 古い紙：ふちがギザギザに破れて焼けたように茶色く、全体にまだらなしみ（9スライス）
    public static Sprite Parchment
    {
        get
        {
            if (parchment != null) return parchment;
            const int size = 128, border = 30;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // ふちまでの距離（ふちはギザギザ）
                    float d = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    float along = (x < border || x > size - border) ? y : x;
                    float tear = 1.5f + Fbm(along * 0.25f, (x < size / 2 ? 0 : 7) + (y < size / 2 ? 0 : 13), 3) * 4.5f;
                    if (d < tear) { tex.SetPixel(x, y, Color.clear); continue; }
                    float e = d - tear;
                    // まだら・しみ
                    float mottle = Fbm(x * 0.06f, y * 0.06f, 11);
                    float v = 0.9f + 0.1f * mottle;
                    // ふちの焼け（茶色く暗く）
                    float burn = Mathf.Clamp01(1f - e / 12f);
                    burn = burn * burn;
                    Color c = new Color(v, v * 0.97f, v * 0.92f, 1f);
                    c = Color.Lerp(c, new Color(0.62f, 0.42f, 0.24f, 1f), burn * 0.75f);
                    if (e < 1.2f) c = Color.Lerp(c, new Color(0.35f, 0.22f, 0.12f, 1f), 0.6f);  // いちばん外のふち
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            parchment = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            parchment.name = "Parchment";
            return parchment;
        }
    }

    // 紙の札（ボタン用）：ふちが少しだけ不ぞろいで、下にうすい影（押せる物らしく）
    public static Sprite Tag
    {
        get
        {
            if (tag != null) return tag;
            const int size = 64, border = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    // 角を少し丸める
                    float cx = Mathf.Clamp(x + 0.5f, 6f, size - 6f), cy = Mathf.Clamp(y + 0.5f, 6f, size - 6f);
                    float corner = 6f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float rough = 0.5f + Noise(x * 0.5f + y * 0.5f, 3f, 5) * 1.2f;
                    if (corner < 0f || d < rough) { tex.SetPixel(x, y, Color.clear); continue; }
                    float v = 0.94f + 0.06f * Fbm(x * 0.12f, y * 0.12f, 21);
                    if (y < 4) v *= 0.72f;              // 下の影
                    else if (y > size - 4) v *= 1.04f;  // 上の明るいふち
                    Color c = new Color(v, v, v, 1f);
                    if (d - rough < 1.2f) c = new Color(v * 0.45f, v * 0.38f, v * 0.3f, 1f); // 輪郭（墨色）
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            tag = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            tag.name = "PaperTag";
            return tag;
        }
    }

    // 木の机（敷き詰めて使う。Image.type = Tiled）：横長の板と木目
    public static Sprite Wood
    {
        get
        {
            if (wood != null) return wood;
            const int size = 128, plank = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int p = y / plank;
                    float ly = y % plank;
                    // 木目：横に長く伸びたノイズ（左右でつながる）
                    float grain = Fbm(x * 0.0625f, y * 0.45f + p * 9f, 31 + p, 8);
                    float v = 0.78f + 0.3f * grain;
                    v *= 0.92f + 0.08f * Mathf.Sin((y * 0.9f + grain * 6f));
                    if (ly < 1.5f) v *= 0.45f;          // 板のすき間
                    else if (ly < 3f) v *= 1.08f;
                    // 板ごとに少し色を変える
                    v *= 0.9f + 0.1f * Hash(p, 0, 77);
                    tex.SetPixel(x, y, new Color(v, v * 0.95f, v * 0.9f, 1f));
                }
            tex.Apply();
            wood = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 50f);
            wood.name = "WoodDesk";
            return wood;
        }
    }

    // 区切りの線（インクのかすれた線）
    public static Sprite Rule
    {
        get
        {
            if (rule != null) return rule;
            const int w = 128, h = 6;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float center = Mathf.Abs(y - (h - 1) / 2f);
                    float ink = Mathf.Clamp01(1.4f - center) * (0.6f + 0.4f * Noise(x * 0.3f, y, 41));
                    float fade = Mathf.Clamp01(Mathf.Min(x, w - 1 - x) / 10f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, ink * fade));
                }
            tex.Apply();
            rule = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(12, 0, 12, 0));
            rule.name = "InkRule";
            return rule;
        }
    }
}
