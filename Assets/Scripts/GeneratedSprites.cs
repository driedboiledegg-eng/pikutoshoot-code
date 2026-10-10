using UnityEngine;

// コードで生成するUI用の基本スプライト
// （Unity標準のUI素材はバージョンによって読み込めないことがあるため自前で作る）
public static class GeneratedSprites
{
    private static Sprite circle;
    private static Sprite roundedRect;
    private static Sprite roundedRectOutline;
    private static Sprite roundedRectThickOutline;
    private static Sprite radialGlow;
    private static Sprite sparkle;
    private static Sprite softBand;

    // 丸
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            Vector2 center = new Vector2(size / 2f, size / 2f);
            float radius = size / 2f - 1f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = Mathf.Clamp01(radius - dist + 1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();

            circle = Sprite.Create(
                tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }
    }

    // 角丸の四角（9スライス対応。Image.type = Sliced で使う）
    public static Sprite RoundedRect
    {
        get
        {
            if (roundedRect != null) return roundedRect;

            const int size = 64;
            const float r = 18f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, r, size - r);
                    float cy = Mathf.Clamp(py, r, size - r);
                    float dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            tex.Apply();

            roundedRect = Sprite.Create(
                tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return roundedRect;
        }
    }

    // 角丸の「枠だけ」（中は透明。選択中の枠などに使う）
    // 中を塗りつぶさないので、カードの中身を隠さずに枠を重ねられる
    public static Sprite RoundedRectOutline
    {
        get
        {
            if (roundedRectOutline != null) return roundedRectOutline;

            const int size = 64;
            const float r = 18f;
            const float thickness = 6f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, r, size - r);
                    float cy = Mathf.Clamp(py, r, size - r);
                    // 角丸の輪郭からの距離（内側がマイナス）
                    float d = Vector2.Distance(
                        new Vector2(px, py), new Vector2(cx, cy)) - r;

                    float outer = Mathf.Clamp01(-d + 0.5f);          // 外側を削る
                    float inner = Mathf.Clamp01(d + thickness + 0.5f); // 内側を抜く
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, outer * inner));
                }
            tex.Apply();

            roundedRectOutline = Sprite.Create(
                tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return roundedRectOutline;
        }
    }

    // 角丸の「太い枠だけ」（装備中など、ひと目で分かる印に使う）
    public static Sprite RoundedRectThickOutline
    {
        get
        {
            if (roundedRectThickOutline != null) return roundedRectThickOutline;

            const int size = 64;
            const float r = 18f;
            const float thickness = 13f;
            Texture2D tex = NewTexture(size);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float cx = Mathf.Clamp(px, r, size - r);
                    float cy = Mathf.Clamp(py, r, size - r);
                    float d = Vector2.Distance(
                        new Vector2(px, py), new Vector2(cx, cy)) - r;

                    float outer = Mathf.Clamp01(-d + 0.5f);
                    float inner = Mathf.Clamp01(d + thickness + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, outer * inner));
                }
            tex.Apply();

            roundedRectThickOutline = Sprite.Create(
                tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return roundedRectThickOutline;
        }
    }

    // ふんわり光る丸（レア度の後光に使う）
    public static Sprite RadialGlow
    {
        get
        {
            if (radialGlow != null) return radialGlow;

            const int size = 64;
            Texture2D tex = NewTexture(size);
            Vector2 center = new Vector2(size / 2f, size / 2f);
            float radius = size / 2f;

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(
                        new Vector2(x + 0.5f, y + 0.5f), center);
                    float a = Mathf.Clamp01(1f - dist / radius);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();

            radialGlow = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return radialGlow;
        }
    }

    // 四方にとがった星（きらきら用）
    public static Sprite Sparkle
    {
        get
        {
            if (sparkle != null) return sparkle;

            const int size = 64;
            Texture2D tex = NewTexture(size);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // -1〜1 に直してから、四方にとがった形を作る
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float f = Mathf.Sqrt(Mathf.Abs(u)) + Mathf.Sqrt(Mathf.Abs(v));
                    float a = Mathf.Clamp01((1f - f) * 2.6f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();

            sparkle = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return sparkle;
        }
    }

    // 左右がぼけた帯（カードを横切る光に使う）
    public static Sprite SoftBand
    {
        get
        {
            if (softBand != null) return softBand;

            const int size = 64;
            Texture2D tex = NewTexture(size);

            for (int x = 0; x < size; x++)
            {
                float t = (x + 0.5f) / size;
                float a = Mathf.Sin(t * Mathf.PI);
                a *= a;
                Color col = new Color(1f, 1f, 1f, a);
                for (int y = 0; y < size; y++) tex.SetPixel(x, y, col);
            }
            tex.Apply();

            softBand = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            return softBand;
        }
    }

    static Texture2D NewTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }
}
