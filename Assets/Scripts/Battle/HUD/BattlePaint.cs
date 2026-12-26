using System;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘の画面の部品を、背景と同じ描き込みの量で描く（2026-12-26 開発者「UI が浮いている・情報量が合っていない」）
//   流木を縄で組んだ枠・古い板の面・彫った溝・ガラスのようなつやの棒・ドットの数字。
//   1 つの物に 6〜7 段の色を使い、左上から光を当て、木目・ひび・節・苔を入れる（背景の岸や見張り台と同じ考え）。
//   点の並びだけを作る（左上が 0,0）。絵（Sprite）にするのは BattleSkin
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BattlePaint
{
    public readonly int w, h;
    public readonly Color32[] px;
    public BattlePaint(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }

    static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);
    static readonly Color32 Ink = C(9, 13, 14);
    // 暗い → 明るい
    public static readonly Color32[] Wood = { C(27, 21, 18), C(43, 34, 28), C(63, 50, 39), C(86, 69, 52), C(112, 92, 69), C(141, 119, 90), C(172, 151, 117) };
    public static readonly Color32[] Char = { C(24, 14, 15), C(41, 22, 21), C(62, 32, 28), C(87, 45, 36), C(115, 62, 47), C(147, 86, 63), C(180, 118, 86) };
    static readonly Color32[] Rope = { C(48, 38, 27), C(84, 68, 46), C(124, 103, 70), C(163, 141, 100), C(198, 179, 136) };
    static readonly Color32[] Moss = { C(29, 38, 24), C(46, 58, 32), C(67, 80, 40), C(92, 104, 52), C(122, 131, 70) };
    static readonly Color32[] Plank = { C(13, 18, 19), C(17, 24, 25), C(21, 29, 30), C(26, 35, 35), C(33, 43, 41) };
    static readonly Color32[] PlankFoe = { C(16, 12, 14), C(21, 16, 18), C(27, 20, 22), C(34, 25, 26), C(43, 31, 30) };

    public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = c; }
    public Color32 G(int x, int y) => x >= 0 && y >= 0 && x < w && y < h ? px[y * w + x] : default;
    public void R(int x, int y, int rw, int rh, Color32 c) { for (int j = y; j < y + rh; j++) for (int i = x; i < x + rw; i++) P(i, j, c); }

    // ─── むら（なめらかな乱数 0〜1）───
    static float Hash(int x, int y, int s)
    {
        unchecked { uint n = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }
    }
    static float Noise(float x, float y, int s)
    {
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y); float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        float a = Hash(ix, iy, s), b = Hash(ix + 1, iy, s), c = Hash(ix, iy + 1, s), d = Hash(ix + 1, iy + 1, s);
        return a + (b - a) * fx + (c - a + (a - b - c + d) * fx) * fy;
    }
    // 明るさ 0〜1 を色の段へ。段の境だけ市松にならす
    static Color32 Tone(Color32[] ramp, float v, int x, int y)
    {
        float t = v * ramp.Length + (((x + y) & 1) == 0 ? 0.13f : -0.13f);
        int i = (int)MathF.Floor(t);
        return ramp[i < 0 ? 0 : i >= ramp.Length ? ramp.Length - 1 : i];
    }

    // ─── 丸太 1 本（横か縦）───
    public void Log(int x, int y, int len, int thick, bool vertical, Color32[] ramp, int seed)
    {
        for (int i = 0; i < len; i++)
        {
            int top = Noise(i / 7f, 0f, seed + 1) > 0.62f ? 1 : 0, bot = Noise(i / 9f, 5f, seed + 2) > 0.6f ? 1 : 0;
            if (i == 0 || i == len - 1) { top++; bot++; }
            for (int j = top; j < thick - bot; j++)
            {
                float t = (j + 0.5f) / thick;
                float v = 0.86f - 1.0f * MathF.Abs(t - 0.27f) - (t > 0.72f ? 0.12f : 0f);
                v += (Noise(i / 10f, j * 0.95f, seed + 3) - 0.5f) * 0.55f + (Noise(i / 2.6f, j, seed + 4) - 0.5f) * 0.16f;
                if (Noise(i / 13f, j * 1.3f, seed + 5) > 0.79f) v -= 0.28f;   // ひび
                int kx = (int)(len * (0.24f + 0.5f * Hash(seed, 3, 7)));      // 節
                float kd = MathF.Sqrt((i - kx) * (i - kx) * 0.45f + (j - thick * 0.45f) * (j - thick * 0.45f));
                if (thick >= 5 && kd < 2.4f) v = kd < 0.8f ? 0.12f : kd < 1.6f ? 0.62f : 0.3f;
                if (i < 2 || i > len - 3) v += i < 2 ? 0.14f : -0.1f;         // 切り口
                P(x + (vertical ? j : i), y + (vertical ? i : j), Tone(ramp, v, i, j));
            }
        }
    }

    // ─── 古い板の面（暗くて静か。上に文字が乗る）───
    public void Face(int x, int y, int fw, int fh, bool foe, int seed)
    {
        Color32[] ramp = foe ? PlankFoe : Plank;
        const int row = 13;
        for (int j = 0; j < fh; j++)
            for (int i = 0; i < fw; i++)
            {
                int n = j / row, k = j % row;
                float v = 0.42f + (Hash(n, 1, seed) - 0.5f) * 0.16f;
                v += (Noise(i / 17f, j * 0.8f, seed + n) - 0.5f) * 0.42f;
                if (k == row - 1) v = 0.05f; else if (k == 0 && n > 0) v += 0.2f;   // 板の継ぎ目
                int edge = Math.Min(Math.Min(i, j), Math.Min(fw - 1 - i, fh - 1 - j));
                if (j < 2 || i < 2) v -= 0.3f; else if (edge < 4) v -= 0.12f;        // 枠の影
                P(x + i, y + j, Tone(ramp, v, i, j));
            }
    }

    // ─── 角の縄（ななめに巻いて、端が 1 本たれる）───
    public void Lash(int x, int y, int lw, int lh, int seed, bool tail)
    {
        for (int j = 0; j < lh; j++)
            for (int i = 0; i < lw; i++)
            {
                bool corner = (i == 0 || i == lw - 1) && (j == 0 || j == lh - 1);
                if (corner) continue;
                int s = (i * 2 + j + seed) % 6;
                float v = s == 0 ? 0.05f : s == 1 ? 0.45f : s == 2 ? 0.8f : s == 3 ? 0.95f : s == 4 ? 0.7f : 0.35f;
                v -= 0.45f * MathF.Max(0f, (j + 0.5f) / lh - 0.45f) + (i > lw - 3 ? 0.15f : 0f);
                P(x + i, y + j, Tone(Rope, v, i, j));
            }
        if (!tail) return;
        for (int k = 0; k < 7; k++) { int q = x + lw / 2 + (k > 3 ? 1 : 0); P(q, y + lh + k, Rope[k % 3 == 0 ? 1 : 3]); P(q + 1, y + lh + k, Rope[k % 3 == 1 ? 0 : 2]); }
    }

    // ─── 苔（木の上の辺に乗る。from〜to の間だけ）───
    public void MossOn(int x0, int x1, int y, int deep, int seed)
    {
        for (int i = x0; i < x1; i++)
        {
            float n = Noise(i / 6f, 2f, seed) + 0.25f * Noise(i / 1.7f, 9f, seed) - 0.12f;
            int d = (int)((n - 0.42f) * deep * 2.4f);
            for (int j = 0; j <= d && j < deep + 2; j++)
            {
                int yy = y + j;
                if (G(i, yy).a == 0 && j > 0) continue;
                P(i, yy, Tone(Moss, 0.88f - 0.62f * j / MathF.Max(1f, d) + (Hash(i, j, seed) - 0.5f) * 0.4f, i, j));
            }
        }
    }

    // ─── 彫った溝（上と左は影、下と右のふちに光）───
    public void Well(int x, int y, int ww, int wh, Color32[] ramp)
    {
        R(x, y, ww, wh, Ink);
        for (int i = 1; i < ww - 1; i++) { P(x + i, y + wh, Tone(ramp, 0.5f + (Noise(i / 6f, 1f, x + y) - 0.5f) * 0.4f, i, 0)); P(x + i, y - 1, ramp[0]); }
        for (int j = 1; j < wh - 1; j++) P(x + ww, y + j, ramp[2]);
        for (int j = 1; j < wh - 1; j++) for (int i = 1; i < ww - 1; i++) P(x + i, y + j, j < 3 ? C(14, 13, 14) : Hash(i, j, 5) > 0.85f ? C(34, 29, 28) : C(25, 22, 22));
    }

    // 透けた所のうち、絵に触れる点を墨でふちどる
    public void Outline()
    {
        Color32[] o = (Color32[])px.Clone();
        bool Solid(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && o[y * w + x].a > 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            if (o[y * w + x].a == 0 && (Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1))) px[y * w + x] = Ink;
    }

    // ─── 流木を組んだ板 ───
    public const int Thick = 7;   // 大きい板の枠の太さ（外の墨も入れて 8）
    public static BattlePaint Frame(int w, int h, bool foe, int seed)
    {
        BattlePaint a = new BattlePaint(w, h);
        Color32[] ramp = foe ? Char : Wood;
        int t = Thick;
        a.R(4, 4, w - 8, h - 8, Ink);
        a.Face(t, t, w - t * 2, h - t * 2, foe, seed);
        a.Log(2, 3, h - 6, t - 1, true, ramp, seed + 11); a.Log(w - t - 1, 3, h - 6, t - 1, true, ramp, seed + 23);
        for (int j = t + 1; j < h - t - 1; j++) { a.P(t + 1, j, Ink); a.P(w - t - 2, j, Ink); }
        a.R(t, t + 1, w - t * 2, 1, Ink); a.R(t, h - t - 2, w - t * 2, 1, Ink);
        a.Log(1, 1, w - 2, t, false, ramp, seed + 37); a.Log(1, h - t - 1, w - 2, t, false, ramp, seed + 41);
        if (!foe)
        {
            a.MossOn(14, (int)(w * 0.55f), 1, 4, seed + 51); a.MossOn((int)(w * 0.62f), w - 12, h - t - 1, 3, seed + 57);
        }
        a.Lash(4, 0, 7, t + 2, seed, !foe); a.Lash(w - 11, 0, 7, t + 2, seed + 2, false);
        a.Lash(4, h - t - 2, 7, t + 2, seed + 1, false); a.Lash(w - 11, h - t - 2, 7, t + 2, seed + 4, false);
        a.Outline();
        return a;
    }
    // 詳細の板：面に細い仕切りの溝を入れる（横＝y の所、x0〜x1）
    public void Groove(int x0, int x1, int y) { for (int x = x0; x < x1; x++) { P(x, y, Ink); P(x, y + 1, Hash(x, y, 4) > 0.3f ? C(44, 52, 48) : C(33, 41, 39)); } }
    // 敵の姿の窓：霧の水面。まん中が明るく、暗い敵も形が見える
    public void Window(int x, int y, int ww, int wh, Color32[] frame, int seed)
    {
        Color32[] water = { C(24, 38, 42), C(33, 53, 57), C(45, 70, 73), C(62, 91, 92), C(84, 116, 114), C(110, 143, 137) };
        Well(x, y, ww, wh, frame);
        for (int j = 1; j < wh - 1; j++) for (int i = 1; i < ww - 1; i++)
        {
            float dx = (i - ww * 0.5f) / (ww * 0.5f), dy = (j - wh * 0.45f) / (wh * 0.5f);
            float v = 0.74f - 0.5f * MathF.Sqrt(dx * dx + dy * dy) + (Noise(i / 13f, j / 2.2f, seed) - 0.5f) * 0.4f;
            if (j > wh * 0.7f && Noise(i / 9f, j * 0.9f, seed + 1) > 0.72f) v += 0.16f;   // 足元のさざ波
            if (j < 3 || i < 3) v -= 0.18f;
            P(x + i, y + j, Tone(water, v, i, j));
        }
    }
    // 白い札（色は Image で染める）。上が明るく、下がかげ
    public static BattlePaint Tag(int w, int h)
    {
        BattlePaint a = new BattlePaint(w, h);
        a.R(1, 0, w - 2, h, Ink); a.R(0, 1, w, h - 2, Ink);
        for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++)
        {
            float t = (y - 1f) / (h - 2f); int v = y == 1 ? 255 : (int)(228 - 62 * t + (Noise(x / 6f, y * 0.8f, w) - 0.5f) * 34f);
            if (((x + y) & 1) == 0 && y > 1) v -= 6;
            P2(a, x, y, v);
        }
        return a;
    }
    static void P2(BattlePaint a, int x, int y, int v) => a.P(x, y, C(v, v, v));

    // 細い枠の板（高さ 30 ドットより小さい物）
    public static BattlePaint Slim(int w, int h, bool foe, int seed)
    {
        BattlePaint a = new BattlePaint(w, h);
        Color32[] ramp = foe ? Char : Wood;
        a.R(1, 1, w - 2, h - 2, Ink);
        a.Face(4, 4, w - 8, h - 8, foe, seed);
        a.Log(1, 1, h - 2, 3, true, ramp, seed + 3); a.Log(w - 4, 1, h - 2, 3, true, ramp, seed + 5);
        a.Log(1, 1, w - 2, 3, false, ramp, seed + 7); a.Log(1, h - 4, w - 2, 3, false, ramp, seed + 9);
        if (!foe) a.MossOn(3, w / 2, 1, 2, seed + 13);
        a.Outline();
        return a;
    }
    // 木の輪（スキルのボタン）。年輪に沿った木目で、左上が明るい
    public static BattlePaint Ring(int n, float thick, Color32[] ramp, bool foe, bool moss, int seed)
    {
        BattlePaint a = new BattlePaint(n, n); float c = (n - 1) / 2f;
        Color32[] face = foe ? PlankFoe : Plank;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = x - c, dy = y - c, r = MathF.Sqrt(dx * dx + dy * dy), e = n / 2f - r;
            if (e <= 0f) continue;
            float ang = MathF.Atan2(dy, dx), s = (-dx * 0.6f - dy) / (r + 0.01f);
            if (e <= 1f) a.P(x, y, Ink);
            else if (e <= 1f + thick)
            {
                float t = (e - 1f) / thick, v = 0.5f + 0.27f * s * (t < 0.6f ? 1f : -0.5f) - 0.4f * MathF.Abs(t - 0.4f);
                v += (Noise((ang + 4f) * n * 0.07f, e * 0.9f, seed) - 0.5f) * 0.5f;
                a.P(x, y, Tone(ramp, v, x, y));
                if (moss && s < -0.35f && t < 0.62f && Noise(x / 4f, y / 4f, seed + 8) > 0.5f) a.P(x, y, Tone(Moss, 0.62f - t * 0.5f + (Hash(x, y, 3) - 0.5f) * 0.5f, x, y));
            }
            else if (e <= 2f + thick) a.P(x, y, Ink);
            else a.P(x, y, Tone(face, 0.45f + (Noise(x / 9f, y * 0.7f, seed + 2) - 0.5f) * 0.4f - (e < 5f + thick && s > 0f ? 0.25f : 0f), x, y));
        }
        return a;
    }
    // 上の丸い札
    public static BattlePaint Pill(int w, int h, bool on, int seed)
    {
        BattlePaint a = new BattlePaint(w, h); float R0 = h / 2f, cx0 = R0 - 0.5f, cx1 = w - R0 - 0.5f, cy = (h - 1) / 2f;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float dx = x < cx0 ? x - cx0 : x > cx1 ? x - cx1 : 0f, dy = y - cy, e = R0 - MathF.Sqrt(dx * dx + dy * dy);
            if (e <= 0f) continue;
            float s = (-dx * 0.6f - dy) / R0;
            if (e <= 1f || (e > 3f && e <= 4f)) a.P(x, y, Ink);
            else if (e <= 3f) { float v = 0.48f + 0.3f * s + (Noise(x / 5f, y / 2f, seed) - 0.5f) * 0.4f; a.P(x, y, on ? Tone(Rope, v + 0.35f, x, y) : Tone(Wood, v, x, y)); }
            else a.P(x, y, Tone(Plank, 0.42f + (Noise(x / 8f, y * 0.8f, seed + 1) - 0.5f) * 0.4f, x, y));
        }
        return a;
    }

    // ─── 棒の中身：上につや、中にゆらぎ、下にかげ。c＝明るい・中・暗い ───
    public static BattlePaint Liquid(int w, int h, Color32[] c, int seed)
    {
        BattlePaint a = new BattlePaint(w, h);
        Color32 M(Color32 p, Color32 q, float t) => C((int)(p.r + (q.r - p.r) * t), (int)(p.g + (q.g - p.g) * t), (int)(p.b + (q.b - p.b) * t));
        Color32[] ramp = { M(c[2], Ink, 0.45f), c[2], M(c[2], c[1], 0.5f), c[1], M(c[1], c[0], 0.5f), c[0], M(c[0], C(255, 255, 240), 0.55f) };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float t = (y + 0.5f) / h, v = 0.78f - 0.72f * t;
            v += (Noise(x / 8f, y * 0.7f, seed) - 0.5f) * 0.32f;
            if (y == 1 && Noise(x / 5f, 3f, seed + 1) > 0.45f) v = 0.97f;       // つや
            if (y == h - 1) v = 0.06f;
            if (y == h - 2 && Noise(x / 6f, 7f, seed + 2) > 0.55f) v += 0.2f;   // 底の照り返し
            a.P(x, y, Tone(ramp, v, x, y));
        }
        return a;
    }

    // 影の付いた小さな印（文字の並び。0＝なし、1〜9＝暗い→明るい）
    public void Stamp(int x, int y, string[] m, Color32[] ramp)
    {
        for (int j = 0; j < m.Length; j++) for (int i = 0; i < m[j].Length; i++) if (m[j][i] != '0') P(x + i, y + j, m[j][i] == '9' ? Ink : ramp[m[j][i] - '1']);
    }

    // ─── ドットの数字（7×11。下へ行くほど暗い。墨のふちつき）───
    static readonly string[] Digit =
    {
        "0111110,1111111,1100011,1100011,1100011,1100011,1100011,1100011,1100011,1111111,0111110", "0011100,0111100,1111100,0011100,0011100,0011100,0011100,0011100,0011100,1111111,1111111",
        "0111110,1111111,1100011,0000011,0000111,0011110,0111100,1110000,1100000,1111111,1111111", "0111110,1111111,1100011,0000011,0011110,0011110,0000011,0000011,1100011,1111111,0111110",
        "0000111,0001111,0011011,0110011,1100011,1100011,1111111,1111111,0000011,0000011,0000011", "1111111,1111111,1100000,1100000,1111110,1111111,0000011,0000011,1100011,1111111,0111110",
        "0111110,1111111,1100011,1100000,1111110,1111111,1100011,1100011,1100011,1111111,0111110", "1111111,1111111,0000011,0000111,0000110,0001110,0001100,0011100,0011000,0011000,0011000",
        "0111110,1111111,1100011,1100011,0111110,0111110,1100011,1100011,1100011,1111111,0111110", "0111110,1111111,1100011,1100011,1100011,1111111,0111111,0000011,1100011,1111111,0111110",
    };
    const string SmallChars = "0123456789/.%×";
    static readonly string[] SmallDigit =
    {
        "01110,11011,11011,11011,11011,11011,01110", "00110,01110,00110,00110,00110,00110,01111", "01110,11011,00011,00110,01100,11000,11111", "11110,00011,00011,01110,00011,00011,11110",
        "00111,01111,11011,11011,11111,00011,00011", "11111,11000,11110,00011,00011,11011,01110", "01110,11000,11110,11011,11011,11011,01110", "11111,00011,00110,00110,01100,01100,01100",
        "01110,11011,11011,01110,11011,11011,01110", "01110,11011,11011,11011,01111,00011,01110", "0001,0001,0010,0010,0100,1000,1000", "00,00,00,00,00,11,11", "11001,11010,00010,00100,01000,01011,10011", "00000,00000,10001,01010,00100,01010,10001",
    };
    public static BattlePaint Glyph(char ch, bool small)
    {
        int d = SmallChars.IndexOf(ch);
        if (d < 0) d = 11;
        const int k = 1;
        string[] m = (small || d > 9 ? SmallDigit : Digit)[d].Split(',');
        int gw = m[0].Length, gh = m.Length;
        BattlePaint a = new BattlePaint(gw + 2, gh + 3);
        for (int y = 0; y < gh; y++) for (int x = 0; x < gw; x++) if (m[y / k][x / k] == '1') { float t = (float)y / gh; a.P(x + 1, y + 1, t < 0.12f ? C(255, 255, 255) : t < 0.5f ? C(240, 240, 240) : t < 0.8f ? C(212, 212, 212) : C(176, 176, 176)); }
        a.Outline();
        for (int x = 0; x < a.w; x++) if (a.G(x, gh + 1).a > 0) a.P(x, gh + 2, Ink);
        return a;
    }
}
