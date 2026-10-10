using UnityEngine;

// 影のテクスチャをコードで自動生成するクラス
// 画像ファイル不要で、黒い半透明の楕円を作る
public static class ShadowSpriteGenerator
{
    private static Sprite cachedShadowSprite;

    // キャッシュされた影Spriteを取得する
    // 最初の呼び出し時だけ生成し、以降は同じものを再利用する
    public static Sprite GetShadowSprite()
    {
        if (cachedShadowSprite != null)
            return cachedShadowSprite;

        cachedShadowSprite = CreateShadowSprite();
        return cachedShadowSprite;
    }

    // 楕円形の影テクスチャを生成する
    private static Sprite CreateShadowSprite()
    {
        int width = 128;
        int height = 64;

        Texture2D tex = new Texture2D(
            width, height, TextureFormat.RGBA32, false);

        // 楕円の中心と半径
        float centerX = width / 2f;
        float centerY = height / 2f;
        float radiusX = width / 2f;
        float radiusY = height / 2f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // 中心からの距離を楕円方程式で計算（0〜1の範囲）
                float dx = (x - centerX) / radiusX;
                float dy = (y - centerY) / radiusY;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                // 中心は濃い黒、外側に行くほど透明にフェード
                float alpha = Mathf.Clamp01(1f - dist);
                // フェードを滑らかにする（端をさらに薄く）
                alpha = Mathf.Pow(alpha, 1.5f);
                // 最大の濃さを抑える（完全な黒だと強すぎるため）
                alpha *= 0.5f;

                tex.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
            }
        }

        tex.Apply();

        // Texture2DからSpriteを作る
        Sprite sprite = Sprite.Create(
            tex,
            new Rect(0, 0, width, height),
            new Vector2(0.5f, 0.5f), // pivotは中心
            100f // pixels per unit
        );

        return sprite;
    }
}