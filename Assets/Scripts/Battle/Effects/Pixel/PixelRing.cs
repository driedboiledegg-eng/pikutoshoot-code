using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-09 ドットの輪（予告・範囲・溜まった時・衝撃の波）。前のなめらかな光の輪（ShockwaveRing.png）の代わり
//   絵はコードで描く。輪の大きさごとに「ゲームのドット（1 ワールド = 32 ドット）」と同じ細かさの絵を作って使い回す
//   どの大きさの絵も、絵の幅は 2 ワールド（PPU = 幅 / 2）。だから呼び手は今までどおり SetDiameter・localScale で大きさを決めてよい
//   Edge（段のふち）：外を濃い線で切り、内へ 3 段で淡く。ふつうの輪・衝撃の波・範囲
//   Dash（回る刻み）：切れ目のある輪が回り、内の点線が逆に回る。狙っている相手の印
//   Disk（満ちる中身）：中がまばらな点で、ふちが明るい円。予告で真ん中から満ちていく所
public static class PixelRing
{
    public enum Style { Edge, Dash, Disk }

    public const float LineAt = 0.8f;   // Edge・Dash の線は、絵の半径の 0.8 の所（前の輪の見た目の大きさに合わせた）
    public const int PixelsPerUnit = 32;
    public const int DashFrames = 8;
    const int BasePx = 64;

    struct Key
    {
        public Style s; public int px, aspect, frame;
        public override int GetHashCode() => ((int)s * 7919 + px) * 131071 + aspect * 97 + frame;
        public override bool Equals(object o) => o is Key k && k.s == s && k.px == px && k.aspect == aspect && k.frame == frame;
    }
    public struct Info { public Style style; public int px, aspect, frame; }

    static readonly Dictionary<Key, Sprite> cache = new Dictionary<Key, Sprite>();
    static readonly Dictionary<Sprite, Info> info = new Dictionary<Sprite, Info>();

    public static Sprite Base(Style s) => Get(s, BasePx, 100, 0);
    public static bool TryInfo(Sprite sp, out Info i) { i = default; return sp != null && info.TryGetValue(sp, out i); }

    // 直径（ワールド）→ ドットの数。大きいほど刻みを粗くして、作る絵の数を抑える
    public static int Quantize(float worldDiameter)
    {
        int px = Mathf.RoundToInt(worldDiameter * PixelsPerUnit);
        int step = px < 64 ? 2 : px < 128 ? 4 : px < 256 ? 8 : 16;
        px = Mathf.Max(8, (px + step / 2) / step * step);
        return Mathf.Min(px, 640);
    }

    // aspect：縦の比（100 = まん丸、45 = 地面に寝かせた輪）
    public static Sprite Get(Style s, int px, int aspect, int frame)
    {
        if (s != Style.Dash) frame = 0;
        aspect = Mathf.Clamp(aspect, 10, 100);
        Key k = new Key { s = s, px = px, aspect = aspect, frame = frame };
        if (cache.TryGetValue(k, out Sprite sp) && sp != null) return sp;
        int h = Mathf.Max(2, Mathf.RoundToInt(px * aspect / 100f / 2f) * 2);
        Texture2D tex = new Texture2D(px, h, TextureFormat.RGBA32, false)
        { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PixelRing_" + s + px };
        Color32[] c = new Color32[px * h];
        Paint(s, c, px, h, aspect / 100f, frame);
        tex.SetPixels32(c); tex.Apply(false, true);
        sp = Sprite.Create(tex, new Rect(0, 0, px, h), new Vector2(0.5f, 0.5f), px / 2f, 0, SpriteMeshType.FullRect);
        sp.name = tex.name;
        cache[k] = sp;
        info[sp] = new Info { style = s, px = px, aspect = aspect, frame = frame };
        return sp;
    }

    // 縁を回る光の粒（5×5 の十字。真ん中が明るい）
    static Sprite dot;
    public static Sprite Dot
    {
        get
        {
            if (dot != null) return dot;
            Texture2D t = new Texture2D(5, 5, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "PixelDot" };
            Color32[] c = new Color32[25];
            for (int y = 0; y < 5; y++)
            for (int x = 0; x < 5; x++)
            {
                int m = Mathf.Abs(x - 2) + Mathf.Abs(y - 2);
                c[y * 5 + x] = m == 0 ? W(1f) : m == 1 ? W(0.85f) : (m == 2 && (x == 2 || y == 2)) ? W(0.35f) : Clear;
            }
            t.SetPixels32(c); t.Apply(false, true);
            dot = Sprite.Create(t, new Rect(0, 0, 5, 5), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
            return dot;
        }
    }

    static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    static Color32 W(float a) => new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 255f, 0f, 255f));
    static Color32 D(float a) => new Color32(18, 14, 26, (byte)Mathf.Clamp(a * 255f, 0f, 255f));   // 濃い縁（色を掛けても暗いまま）

    static void Paint(Style s, Color32[] c, int w, int h, float aspect, int frame)
    {
        float R = w / 2f;
        float L = R * LineAt;
        float band = Mathf.Clamp(R / 40f, 1f, 2f);          // 内の段の幅（大きい輪ほど少し太く）
        float core = R >= 48f ? 3f : 2f;                     // 明るい線の太さ
        int nd = R < 24f ? 8 : 12;                           // 刻みの数
        float dashPhase = frame / (float)DashFrames * (360f / nd);
        float dotR = L * 0.64f;
        int ndot = Mathf.Max(8, Mathf.RoundToInt(2f * Mathf.PI * dotR / 6f));
        float dotPhase = -frame / (float)DashFrames * (360f / ndot);
        bool[] mask = s == Style.Dash ? new bool[w * h] : null;

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float dx = x + 0.5f - w / 2f, dy = (y + 0.5f - h / 2f) / aspect;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            bool even = ((x + y) & 1) == 0;
            Color32 o = Clear;
            if (s == Style.Edge)
            {
                float o0 = L + core * 0.5f;            // 明るい線の外の端
                if (d >= L - core * 0.5f && d < o0) o = W(1f);
                else if (d >= o0 && d < o0 + 1f) o = D(0.85f);                                  // 外を切る濃い線
                else if (d >= o0 + 1f && d < o0 + 1f + 2f * band) o = even ? W(0.12f) : Clear;   // 外のまばらな光
                else if (d < L - core * 0.5f)
                {
                    float i = L - core * 0.5f - d;     // 線から内へ何ドット
                    if (i < 1f) o = D(0.45f);                                                     // 内も 1 ドット暗く切って、線を立たせる
                    else if (i < 1f + 2f * band) o = W(0.42f);
                    else if (i < 1f + 4f * band) o = W(0.22f);
                    else if (i < 1f + 7f * band) o = even ? W(0.14f) : Clear;
                }
            }
            else if (s == Style.Disk)
            {
                float e = R - d;
                if (e < 0f) o = Clear;
                else if (e < 2f) o = W(1f);
                else if (e < 3f) o = W(0.55f);
                else o = even ? W(0.4f) : ((x & 1) == 0 && (y & 1) == 0 ? W(0.18f) : Clear);
            }
            else   // Dash
            {
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                if (Mathf.Abs(d - L) < core * 0.5f + 0.01f)
                {
                    float u = Mathf.Repeat(ang - dashPhase, 360f / nd) / (360f / nd);
                    if (u < 0.55f) { o = W(1f); mask[y * w + x] = true; }
                }
                else if (Mathf.Abs(d - dotR) < 1f)
                {
                    float u = Mathf.Repeat(ang - dotPhase, 360f / ndot) / (360f / ndot);
                    if (u < 0.34f) o = W(0.7f);
                }
            }
            c[y * w + x] = o;
        }

        if (mask == null) return;
        // 刻みのまわりに 1 ドットの濃い縁
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (mask[y * w + x]) continue;
            bool near = false;
            for (int oy = -1; oy <= 1 && !near; oy++)
            for (int ox = -1; ox <= 1 && !near; ox++)
            {
                int xx = x + ox, yy = y + oy;
                if (xx >= 0 && yy >= 0 && xx < w && yy < h && mask[yy * w + xx]) near = true;
            }
            if (near) c[y * w + x] = D(0.7f);
        }
    }
}
