using UnityEngine;

// 画面全体に奥行き感を出すグラデーションオーバーレイを
// コードで自動生成するクラス
public static class DepthOverlayGenerator
{
    private static Sprite cachedOverlaySprite;

    public static Sprite GetOverlaySprite()
    {
        if (cachedOverlaySprite != null)
            return cachedOverlaySprite;

        cachedOverlaySprite = CreateOverlaySprite();
        return cachedOverlaySprite;
    }

    // 縦方向のグラデーションテクスチャを生成する
    // 上：暗い青みがかった色（奥）
    // 中央：透明（通常）
    // 下：暖色の薄い色（手前）
    private static Sprite CreateOverlaySprite()
    {
        // ★ 横方向にも濃淡をつけるので、横も解像度を持たせる
        int width = 64;
        int height = 256;

        Texture2D tex = new Texture2D(
            width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < height; y++)
        {
            // tはY座標を0〜1に正規化（0=下端、1=上端）
            float t = (float)y / height;

            Color vertical;

            if (t > 0.55f)
            {
                // 上部45%：奥行きを感じる暗い青
                float fade = Mathf.InverseLerp(0.55f, 1f, t);
                vertical = new Color(0.05f, 0.1f, 0.25f, fade * 0.9f);
            }
            else if (t < 0.3f)
            {
                // 下部30%：手前を感じる暖色
                float fade = Mathf.InverseLerp(0.3f, 0f, t);
                vertical = new Color(0.3f, 0.2f, 0.05f, fade * 0.8f);
            }
            else
            {
                vertical = new Color(0f, 0f, 0f, 0f);
            }

            for (int x = 0; x < width; x++)
            {
                // ★ 左右の端を落とす（画面を縁取る影）
                //   横に置いた木が地面から浮いて見えるのは、
                //   端だけ明るいまま残っているため。影を重ねて沈ませる。
                float u = (float)x / (width - 1);
                float edge = Mathf.Max(
                    Mathf.InverseLerp(0.22f, 0f, u),
                    Mathf.InverseLerp(0.78f, 1f, u));

                Color side = new Color(
                    0.04f, 0.06f, 0.10f, edge * edge * 0.55f);

                tex.SetPixel(x, y, Over(side, vertical));
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, width, height),
            new Vector2(0.5f, 0.5f),
            100f
        );
    }

    // 上に重ねる色の合成（アルファ合成）
    private static Color Over(Color top, Color bottom)
    {
        float a = top.a + bottom.a * (1f - top.a);
        if (a <= 0.0001f) return new Color(0f, 0f, 0f, 0f);

        Color rgb = (top * top.a
            + bottom * bottom.a * (1f - top.a)) / a;

        return new Color(rgb.r, rgb.g, rgb.b, a);
    }
}