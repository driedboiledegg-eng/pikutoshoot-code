using System;

// ★ 2026-12-25 本物の動物（蛙など）用の筆。丸い玉（楕円体）を立体のまま重ねて描く
//   人型の CodeFigure.Fill は平らな面なので、丸い体は向きを変えた時に形が崩れる。こちらは前後の重なりを 1 ドットずつ比べる
//   ・玉の向きは「前の軸の上下の傾き（pitch）」と「横への開き（turn）」。色は 5〜6 段の組（暗い → 明るい）
//   ・点は骨組みの点（f＝前、h＝高さ、z＝手前側）。見え方は CodeFigure.At と同じ
public abstract class BallFigure : CodeFigure
{
    protected static Rgb[] Ramp(params int[] hex) { Rgb[] r = new Rgb[hex.Length]; for (int i = 0; i < r.Length; i++) r[i] = new Rgb(hex[i] >> 16, hex[i] >> 8 & 255, hex[i] & 255); return r; }
    readonly double[] near = new double[W * H];   // その点に描いた物の近さ（大きいほど手前）
    static readonly double[] far = Far();
    static double[] Far() { double[] f = new double[W * H]; for (int i = 0; i < f.Length; i++) f[i] = -1e9; return f; }
    int top = 0, bottom = H - 1;                  // 前に描いた行だけ消す（毎回全部を消すと、描くより重い）
    protected void BeginBalls() { if (bottom >= top) Array.Copy(far, 0, near, top * W, (bottom - top + 1) * W); top = H; bottom = -1; }

    // 玉の中の向き（a＝前、b＝上、c＝横。長さ 1）と明るさ（0〜5 くらい）を受けて、色を返す
    protected delegate Rgb Skin(double a, double b, double c, double tone);
    protected static Rgb Pick(Rgb[] ramp, double v) => ramp[(int)Clamp(Math.Floor(v), 0, ramp.Length - 1)];

    protected virtual double Size => 1;           // 体の大きさ（位置と太さをまとめて伸ばす）
    protected void Ball(P at, double ra, double rb, double rc, double pitch, double turn, Skin skin)
    {
        double size = Size; at = new P(at.x * size, at.y * size, at.z * size); ra *= size; rb *= size; rc *= size;
        double cy = Math.Cos(Yaw), sy = Math.Sin(Yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch), ct = Math.Cos(turn), st = Math.Sin(turn);
        // 玉の 3 つの軸（f, h, z）
        double af = cp * ct, ah = sp, az = cp * st, bf = -sp * ct, bh = cp, bz = -sp * st, cf = -st, cz = ct;
        // 見る向き：手前へ Tall、上へ Depth
        double vf = Tall * sy, vh = Depth, vz = Tall * cy;
        double da = (vf * af + vh * ah + vz * az) / ra, db = (vf * bf + vh * bh + vz * bz) / rb, dc = (vf * cf + vz * cz) / rc, A = da * da + db * db + dc * dc;
        P s = At(at.x, at.y, at.z); double R = Math.Max(ra, Math.Max(rb, rc)) * 1.12 + 1;
        top = Math.Min(top, Math.Max(0, (int)(s.y - R))); bottom = Math.Max(bottom, Math.Min(H - 1, (int)(s.y + R)));
        for (int y = Math.Max(0, (int)(s.y - R)); y <= Math.Min(H - 1, s.y + R); y++)
            for (int x = Math.Max(0, (int)(s.x - R)); x <= Math.Min(W - 1, s.x + R); x++)
            {
                double X = x + .5 - CenterX, G = (y + .5 - GroundY) / Depth;
                double pf = -X * cy + G * sy - at.x, ph = -at.y, pz = X * sy + G * cy - at.z;
                double qa = (pf * af + ph * ah + pz * az) / ra, qb = (pf * bf + ph * bh + pz * bz) / rb, qc = (pf * cf + pz * cz) / rc;
                double B = qa * da + qb * db + qc * dc, C = qa * qa + qb * qb + qc * qc - 1, D = B * B - A * C;
                if (D < 0) continue;
                double t = (-B + Math.Sqrt(D)) / A; int i = y * W + x;
                if (t <= near[i]) continue;
                double a = qa + da * t, b = qb + db * t, c = qc + dc * t;
                // 面の向き → 絵の中の左右・上下・手前
                double na = a / ra, nb = b / rb, nc = c / rc, nf = na * af + nb * bf + nc * cf, nh = na * ah + nb * bh, nz = na * az + nb * bz + nc * cz, n = Math.Sqrt(nf * nf + nh * nh + nz * nz);
                double nx = (-nf * cy + nz * sy) / n, ng = (nf * sy + nz * cy) / n; nh /= n;
                near[i] = t;
                Put(x, y, skin(a, b, c, 2.1 + (-nx * .5 + nh * .8 + ng * .33) * 2.5));   // 光は左上の手前から
            }
    }
    protected void Dot(P at, double r, Skin skin) => Ball(at, r, r, r, 0, 0, skin);
    protected void Bone(P a, P b, double r0, double r1, Skin skin)
    {
        int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(Math.Pow(a.x - b.x, 2) + Math.Pow(a.y - b.y, 2) + Math.Pow(a.z - b.z, 2)) / 2.4));
        for (int i = 0; i <= n; i++) { double u = i / (double)n; Dot(new P(Mix(a.x, b.x, u), Mix(a.y, b.y, u), Mix(a.z, b.z, u)), Mix(r0, r1, u), skin); }
    }
    // ★ 2026-12-26 笛の仲間（獣使いの笛で自分が呼んだ獣。AllyBeastBody）：明るい毛、クルトの面と同じ葉の首輪と白い花。2＝群れの長
    //   敵の獣は暗い毛のまま。形は同じなので、明るさと首輪で敵・味方が分かる
    public int Friend;
    static readonly Rgb[] Leaf = Ramp(0x2c371d, 0x4d6a2d, 0x7c9a44), Petal = Ramp(0xc9c0b2, 0xf1ecdf, 0xfffdf4);
    static readonly Rgb Heart = new Rgb(176, 132, 84);
    protected static readonly Rgb Kind = new Rgb(206, 236, 200);   // 仲間の目
    protected void Garland(P at, double lean, double tall, double wide, double len, int count)
    {
        double cl = Math.Cos(lean), sl = Math.Sin(lean); int rings = Friend > 1 ? 2 : 1;
        for (int g = 0; g < rings; g++) for (int k = 0; k < count; k++)
        {
            double w = (k + g * .5) * 2 * Math.PI / count, up = Math.Cos(w), z = Math.Sin(w), l = len * (k % 2 == 0 ? 1 : .8) * (1 - g * .15), f0 = -g * 2.6; int tone = k % 3;
            P A(double f, double h, double s) => new P(at.x + f * cl - h * sl, at.y + f * sl + h * cl, at.z + s);
            Bone(A(f0, up * tall, z * wide), A(f0 - l * .8, up * (tall + l * .42) - l * .3, z * (wide + l * .42)), 1.75, .55, (a, b, c, t) => Leaf[t + tone * .5 < 1.9 ? 0 : t + tone * .5 < 3.9 ? 1 : 2]);
        }
        for (int s = -1; s <= 1; s += 2) for (int n = 0; n < rings; n++)   // 白い花
        {
            P c0 = new P(at.x + (1.4 + n * 1.2) * cl - (tall * (.62 - n * .9)) * sl, at.y + tall * (.62 - n * .9), at.z + s * (wide * (n == 0 ? .95 : 1.1) + 1.2));
            for (int k = 0; k < 5; k++) { double w = k * 2 * Math.PI / 5; Dot(new P(c0.x + 1.55 * Math.Cos(w), c0.y + 1.55 * Math.Sin(w), c0.z), 1.05, (a, b, c, t) => Petal[t < 1.6 ? 0 : t < 3.4 ? 1 : 2]); }
            Dot(new P(c0.x, c0.y, c0.z + s * .7), .75, (a, b, c, t) => Heart);
        }
    }
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;
}
