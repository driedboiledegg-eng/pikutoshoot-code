using System;

// ★ 2026-12-26 ボスの登場の霧の絵（Unity の部品を使わない計算だけ。絵を書き出して確かめられるように）。出すのは EntranceMist
//   ・横へ流れる大きな塊と、逆へ流れる細かい筋を重ねる。濃さは 9 段（ドットの絵になじむ）
//   ・open が 0 以上になると、足元の少し上を中心に霧が輪の形に退く
public class MistField
{
    const int N = 128;
    static float[] big, fine;
    static float[] Soft(int seed, int r)   // ならした乱数（端がつながる）。0〜1
    {
        Random rnd = new Random(seed); float[] a = new float[N * N], b = new float[N * N];
        for (int i = 0; i < a.Length; i++) a[i] = (float)rnd.NextDouble();
        for (int pass = 0; pass < 6; pass++)   // 横と縦を交互に 3 回ずつ
        {
            bool side = (pass & 1) == 0; int R = side ? r : Math.Max(1, r / 2);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++) { float s = 0; for (int k = -R; k <= R; k++) s += side ? a[y * N + (x + k & N - 1)] : a[(y + k & N - 1) * N + x]; b[y * N + x] = s / (2 * R + 1); }
            float[] t = a; a = b; b = t;
        }
        float lo = 9, hi = -9; foreach (float v in a) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
        for (int i = 0; i < a.Length; i++) a[i] = (a[i] - lo) / (hi - lo);
        return a;
    }

    public readonly int W, H; readonly float unit;       // unit：1 ドットの長さ（ユニット）
    public readonly byte[] Back, Front;                  // RGBA。下の行から
    static readonly byte[] Alpha = MakeAlpha();
    static byte[] MakeAlpha() { byte[] a = new byte[10]; for (int i = 0; i < 10; i++) a[i] = (byte)Math.Round(255 * Math.Pow(Math.Min(.94, i / 9.0), 1.5)); return a; }   // 色の足し算がリニアなので、その分薄く
    public MistField(int w, int h, float unit)
    {
        W = w; H = h; this.unit = unit; Back = new byte[w * h * 4]; Front = new byte[w * h * 4];
        if (big == null) { big = Soft(4, 7); fine = Soft(9, 3); }
        for (int i = 0; i < w * h; i++) { Back[i * 4] = Front[i * 4] = 158; Back[i * 4 + 1] = Front[i * 4 + 1] = 182; Back[i * 4 + 2] = Front[i * 4 + 2] = 178; }
    }

    // left・bottom：左下の点の、足元からの位置（ユニット）。amount：全体の濃さ（0〜1）
    // x0〜y1：計算する範囲（ドット。カメラに映る所だけ）
    public void Fill(double left, double bottom, double time, double amount, double open, int x0 = 0, int y0 = 0, int x1 = 9999, int y1 = 9999)
    {
        x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(W, x1); y1 = Math.Min(H, y1);
        const double Dots = 32;   // 背景の 1 ドットの大きさで模様を置く
        double R = open > 0 ? 7.2 * (1 - Math.Exp(-open * 2.6)) : 0, rimK = open > 0 ? Math.Max(0, 1 - open * 1.1) * .45 : 0;
        for (int y = y0; y < y1; y++)
        {
            double Y = bottom + (y + .5) * unit; int v = (int)Math.Floor(Y * Dots * 1.4) & N - 1, v2 = v + 31 & N - 1;
            double low = Math.Min(1, Math.Max(0, (1.25 - Y) / 1.45)), dy = (Y - .8) * 1.35;
            for (int x = x0; x < x1; x++)
            {
                double X = left + (x + .5) * unit, u = X * Dots + time * 9, u2 = X * Dots - time * 14;
                double f = Math.Floor(u), g = Math.Floor(u2); int a = (int)f & N - 1, b = (int)g & N - 1; f = u - f; g = u2 - g;
                double q = (big[v * N + a] * (1 - f) + big[v * N + (a + 1 & N - 1)] * f) * .65 + (fine[v2 * N + b] * (1 - g) + fine[v2 * N + (b + 1 & N - 1)] * g) * .35;
                double k = .25 + q * 1.25, hole = 1, rim = 0;
                if (open > 0) { double r = Math.Sqrt(X * X + dy * dy); hole = Math.Min(1, Math.Max(0, (r - R + .44) / .69)); double e = (r - R) / .35; rim = e * e > 9 ? 0 : Math.Exp(-e * e) * rimK; }
                int i = (y * W + x) * 4 + 3;
                Back[i] = Alpha[Step((.62 * k * hole + rim) * amount)]; Front[i] = Alpha[Step(((.28 + .5 * low) * k * hole + rim * .5) * amount)];
            }
        }
    }
    static int Step(double a) => (int)(Math.Min(.94, Math.Max(0, a)) * 9 + .5);
}
