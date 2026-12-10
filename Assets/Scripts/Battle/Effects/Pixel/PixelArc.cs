using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-09 ドットの弧（風切り・斬撃の跡など）。頭が太く明るく、尾へ細く、まばらな点になって消える
//   回す時は、絵を回さずに「頭の向き」ごとの絵を作る（64 向き）。斜めにしてもドットが崩れない
//   radiusPx：弧の外の端までの半径（ドット）。thickPx：頭の太さ。lengthDeg：弧の長さ。dir：+1 = 左回り（角度が増える向き）に進む弧
public static class PixelArc
{
    public const int Heads = 64;
    static readonly Dictionary<long, Sprite> cache = new Dictionary<long, Sprite>();

    public static int HeadIndex(float headDeg) => ((Mathf.RoundToInt(headDeg / (360f / Heads)) % Heads) + Heads) % Heads;
    public static int LengthStep(float deg) => Mathf.Clamp(Mathf.RoundToInt(deg / 15f), 1, 22);   // 15° 刻み

    public static Sprite Get(int radiusPx, int thickPx, int lengthStep, int head, int dir)
    {
        radiusPx = Mathf.Clamp(radiusPx, 4, 300); thickPx = Mathf.Clamp(thickPx, 1, 16);
        long key = ((((long)radiusPx * 32 + thickPx) * 32 + lengthStep) * 128 + head) * 3 + (dir > 0 ? 1 : 0);
        if (cache.TryGetValue(key, out Sprite sp) && sp != null) return sp;

        int n = (radiusPx + 2) * 2;
        float headDeg = head * (360f / Heads), len = lengthStep * 15f;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PixelArc" };
        Color32[] c = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            float back = dir > 0 ? Mathf.Repeat(headDeg - ang, 360f) : Mathf.Repeat(ang - headDeg, 360f);   // 頭から尾の方へ何度
            Color32 o = new Color32(0, 0, 0, 0);
            if (back <= len)
            {
                float u = back / len;
                float w = Mathf.Max(1f, thickPx * Mathf.Pow(1f - u, 0.6f));
                float inner = radiusPx - w;
                if (d <= radiusPx && d > inner)
                {
                    bool keep = u < 0.55f || (u < 0.8f ? ((x + y) & 1) == 0 : ((x & 1) == 0 && (y & 1) == 0));
                    if (keep)
                    {
                        float a = radiusPx - d < 1.2f ? 1f : 0.55f;   // 外の端が明るい
                        if (u < 0.08f) a = 1f;                         // 頭はまるごと明るく
                        o = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
            }
            c[y * n + x] = o;
        }
        tex.SetPixels32(c); tex.Apply(false, true);
        sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), PixelRing.PixelsPerUnit, 0, SpriteMeshType.FullRect);
        cache[key] = sp;
        return sp;
    }
}
