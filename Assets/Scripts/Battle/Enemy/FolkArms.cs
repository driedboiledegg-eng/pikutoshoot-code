using System;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 1 章の村人の武器と、飛ばす物の描き込み（開発者「武器の書き込み量が少なくてのっぺりしている。球も」）
//   武器の上の場所（d＝柄に沿った長さ・w＝横）を渡すと、その 1 ドットの色を返す。無い所は a＝0
//   ・持っている武器（CodeFigure.Carve）と、飛んでいる弾（CodeShot）が同じ絵を使う
//   ・光は左上から（武器が回っても、光の当たる面は変わらない）。明るさは 5 段
//   ・木目・節・巻いた布・錆・欠けは、武器の上の場所で決まる（動かしても、模様が泳がない）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class FolkArms
{
    public struct Ink { public byte r, g, b, a; }
    public delegate Ink Paint(double d, double w, double ld, double lw);   // ld・lw：光の来る向き（武器の向きから見た）

    public static double Detail = 1;   // ★ 2026-12-27 自機の武器は大きく描くので、木目・巻き・錆の細かさだけをドットに合わせる（形は同じ）
    static readonly Ink None = default;
    public static double Hash(double x, double y) { double s = Math.Sin(x * 127.1 + y * 311.7) * 43758.5453; return s - Math.Floor(s); }
    static double Mix(double a, double b, double t) => a + (b - a) * (t < 0 ? 0 : t > 1 ? 1 : t);
    static byte B(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
    public static Ink I(double r, double g, double b, double k = 1) => new Ink { r = B(r * k), g = B(g * k), b = B(b * k), a = 255 };
    public static double Tone(double l) => l > .6 ? 1.5 : l > .18 ? 1.2 : l > -.25 ? .96 : l > -.65 ? .72 : .52;

    // 丸い棒の木：縦の木目・節・明るい縁
    public static Ink Wood(double d, double w, double r, double lw, double seed, double R, double G, double B0)
    {
        double k = Tone(w / r * lw * 1.15); d *= Detail; w *= Detail; double lane = Math.Floor(w + 8), at = d + Hash(lane, seed) * 9;
        double g = Hash(lane + seed, Math.Floor(at / 6)); if (g < .3) k *= .74; else if (g > .86) k *= 1.16;
        double cell = Math.Floor((d + seed) / 11), n = (cell + .25 + .5 * Hash(cell, seed + 3)) * 11 - seed, kn = (d - n) * (d - n) * .6 + (w - .3) * (w - .3);
        if (kn < .7) k *= .5; else if (kn < 2.4 && d > n) k *= 1.14;
        return I(R, G, B0, k);
    }
    // 巻いた布・縄：斜めの縞
    public static Ink Wrap(double d, double w, double r, double lw, double R, double G, double B0)
    {
        double k = Tone(w / r * lw * 1.1), s = (d + w * .55) * (1 + (Detail - 1) * .45); s -= Math.Floor(s / 2.4) * 2.4;
        return I(R, G, B0, s < .8 ? k * .58 : k);
    }
    // 打った鉄：むら・錆（rust 0〜1）
    static Ink Iron(double d, double w, double lit, double rust, double seed)
    {
        d *= Detail; w *= Detail; double k = Tone(lit), h = Hash(Math.Floor(d / 1.6) + seed, Math.Floor(w / 1.6)), f = Hash(Math.Floor(d) + seed, Math.Floor(w) + 9);
        if (h < .22) k *= .84; else if (h > .84) k *= 1.12;
        return f < rust ? I(136, 88, 58, k * .95) : I(122, 126, 128, k);
    }
    static readonly double[] EdgeColor = { 226, 226, 210 };
    static Ink Honed(double along, double seed) => Hash(Math.Floor(along * Detail / 1.5), seed) < .24 ? I(EdgeColor[0], EdgeColor[1], EdgeColor[2], .74) : I(EdgeColor[0], EdgeColor[1], EdgeColor[2]);

    // ─── 槍：骨の穂先（d −20〜44）───
    public static Ink Spear(double d, double w, double ld, double lw)
    {
        double a = Math.Abs(w);
        if (d > 27.5 && d < 44)   // 穂先：両側の面で明るさが違う。根元はくすみ、縁は欠けている
        {
            double hw = d < 31.5 ? Mix(2.2, 4.7, (d - 27.5) / 4) : 4.7 * (44 - d) / 12.5; if (a > .6 && Hash(Math.Floor(d / 1.4), w > 0 ? 4 : 7) < .22) hw -= .9;
            if (a >= hw) return None;
            double k = a < .5 ? 1.12 : w * lw > 0 ? 1.06 : .7; if (d < 31) k *= .82; if (Hash(Math.Floor(d / 2), Math.Floor(w * 1.2) + 31) < .16) k *= .84;
            return I(212, 203, 178, k);
        }
        if (d > 22.5 && d <= 28.5 && a < 3.1) return Wrap(d, w, 3.1, lw, 154, 126, 86);
        double m = w - .6 * Math.Sin(d * .33);
        if (d > -21 && d <= 23 && Math.Abs(m) < 2.4) return d < -17 ? Wrap(d, m, 2.4, lw, 112, 92, 70) : d > 1 && d < 7 ? Wrap(d, m, 2.4, lw, 132, 72, 52) : Wood(d, m, 2.4, lw, 5, 142, 120, 92);
        return None;
    }
    // ─── 鍬：柄（d −9〜32）と、手前へ折れた鉄の刃 ───
    public static Ink Hoe(double d, double w, double ld, double lw)
    {
        double s = ((d - 30) * -4 + (w + 1) * 14) / 14.56, c = ((d - 30) * 14 + (w + 1) * 4) / 14.56;
        if (s > 1.5 && s < 15 && Math.Abs(c) < 2.6 + s * .16)
        {
            if (s > 13) return Honed(c, 12);
            double t = c * (ld * .96 + lw * .27) / 3; if (Math.Abs(c - .4) < .55 && s < 11) t += .5;   // 真ん中の峰
            return Iron(s, c, t, s < 6 ? .34 : .1, 3);
        }
        if (d > 27 && d < 33 && Math.Abs(w) < 3.1) return Wrap(d, w, 3.1, lw, 148, 122, 84);
        double m = w - .5 * Math.Sin(d * .36 + 1);
        return d > -10 && d <= 28 && Math.Abs(m) < 2.35 ? d > 12 && d < 16 ? Wrap(d, m, 2.35, lw, 120, 100, 74) : Wood(d, m, 2.35, lw, 11, 136, 104, 70) : None;
    }
    // ─── 草刈り鎌：布を巻いた短い柄と、大きく弧を描く刃 ───
    static readonly double[] Sd = { 9, 14, 19, 22.5, 23, 20.5, 16 }, Sw = { 0, -1.5, .5, 5, 10.5, 16, 20 }, Sr = { 2.3, 3.2, 3.6, 3.4, 2.8, 2, .7 };
    public static Ink Sickle(double d, double w, double ld, double lw)
    {
        double best = 1e9, off = 0, rad = 1, at = 0, nd = 0, nw = 0;
        if (d > 5 && w > -6 && w < 22) for (int i = 0; i < 6; i++)
        {
            double ax = Sd[i], ay = Sw[i], bx = Sd[i + 1] - ax, by = Sw[i + 1] - ay, len = Math.Sqrt(bx * bx + by * by), u = ((d - ax) * bx + (w - ay) * by) / (len * len); u = u < 0 ? 0 : u > 1 ? 1 : u;
            double ex = d - ax - bx * u, ey = w - ay - by * u, q = ex * ex + ey * ey; if (q >= best) continue;
            best = q; rad = Sr[i] + (Sr[i + 1] - Sr[i]) * u; off = (ex * by - ey * bx) / len; at = i * 5.5 + u * 5.5; nd = by / len; nw = -bx / len;   // off が正＝弧の外側（峰）
        }
        if (best < rad * rad && d > 8.6)
        {
            double n = off / rad; if (n < -.32) return Honed(at, 21);                       // 研いだ内側
            if (n > .62) return Iron(at, off, (nd * ld + nw * lw) * .9, .2, 7);             // 厚い峰
            return n > .1 && n < .42 ? Iron(at, off, -.45, .1, 7) : Iron(at, off, (nd * ld + nw * lw) * .4 + .1, at < 9 ? .3 : .08, 7);   // 樋（浅い溝）
        }
        if (d <= -8 || d > 10.5 || Math.Abs(w) >= 2.5) return None;
        return d > -5 && d < 1 || d > 7 ? Wrap(d, w, 2.5, lw, 204, 176, 130) : Wood(d, w, 2.5, lw, 17, 146, 92, 54);
    }
    // ─── 手斧：木の柄（d −7〜19）と、下へ広がる鉄の頭。投げた時は、同じ絵が回って飛ぶ ───
    public static Ink Axe(double d, double w, double ld, double lw)
    {
        double f = (w + 3.6) / 13, e = 9.9 - (d - 15) * (d - 15) * .055, lo = Mix(12.4, 8.8, f * f), hi = Mix(18.4, 21.2, f * f);
        if (w > -3.6 && w < e && d > lo && d < hi)
        {
            if (Math.Abs(w - .1) < 1.7 && d > 16.6) return I(188, 152, 104, d > 17.6 ? 1.12 : .8);   // 柄の先と、打ち込んだくさび
            if (w > e - 1.5 / Math.Sqrt(Detail)) return Honed(d, 33);
            if (w > e - 3.1) return Iron(d, w, .55, .03, 41);                                 // 研ぎ下ろした面
            double t = d - lo < 1.2 ? -ld * .9 : hi - d < 1.2 ? ld * .9 : w < -2.2 ? -lw * .9 : .05;
            return Iron(d, w, t, w < 3 ? .3 : .12, 41);
        }
        double m = w - .35 * Math.Sin(d * .4);
        if (d <= -8 || d > 13 || Math.Abs(m) >= 2.2) return None;
        return d < -3.5 ? Wrap(d, m, 2.2, lw, 176, 74, 54) : Wood(d, m, 2.2, lw, 23, 148, 112, 74);
    }
    // ─── 銛：長い木の柄（d −26〜18）と、かえしの付いた鉄の先。首に赤い布 ───
    public static Ink Harpoon(double d, double w, double ld, double lw)
    {
        double a = Math.Abs(w);
        if (d > 18 && d < 31.5)
        {
            double hw = d < 25 ? 1.3 : 3.6 * (31.5 - d) / 6.5; if (d >= 23.4 && d < 25) hw = 3.6;
            double barb = w > 0 ? 20.6 : 22.4, k = (a - 1) / 4.4; if (k > 0 && k < 1 && d > barb + (1 - k) * 3.4 - .2 && d < barb + (1 - k) * 3.4 + 2.2) return w * lw > 0 ? Honed(d, 43) : Iron(d, w, -.2, .16, 43);   // 後ろへ開いたかえし
            if (a >= hw) return None;
            return d > 25 && a > hw - 1.1 ? Honed(d, 47) : Iron(d, w, w * lw > 0 ? .7 : -.4, .12, 43);
        }
        if (d > 13.5 && d <= 18.6 && a < 2.7) return Wrap(d, w, 2.7, lw, 176, 74, 54);
        if (d < -22 && d > -26.5) { double q = Math.Sqrt((d + 24.4) * (d + 24.4) + w * w); return q < 2.5 && q > .9 ? Iron(d, w, w * lw, .3, 45) : None; }   // 綱を通す輪
        double m = w - .4 * Math.Sin(d * .3); if (d <= -22.5 || d > 14 || Math.Abs(m) >= 2) return None;
        return d > -4 && d < 3 ? Wrap(d, m, 2, lw, 158, 132, 92) : Wood(d, m, 2, lw, 51, 140, 116, 86);
    }
    // ─── 投石器の杖：先が二また（d −20〜41）。受けと石は別に描く ───
    public static Ink Crook(double d, double w, double ld, double lw)
    {
        double a = Math.Abs(w);
        if (d > 24)
        {
            double c = d < 31 ? Mix(0, 5.4, (d - 24) / 7) : Mix(5.4, 6.7, (d - 31) / 10), r = Mix(2, 1.5, (d - 24) / 17); if (d > 42) return None;
            double v = a - c; if (Math.Abs(v) < r) { double s = w < 0 ? -v : v; return d > 38 ? Wrap(d, s, r, lw, 200, 172, 126) : Wood(d, s, r, lw, w < 0 ? 29 : 37, 134, 96, 60); }
            return None;
        }
        double m = w - .6 * Math.Sin(d * .3); if (d <= -21 || Math.Abs(m) >= 2.4) return None;
        return d > -10 && d < -6 || d > 7 && d < 11 || d > 21 ? Wrap(d, m, 2.4, lw, 194, 166, 120) : Wood(d, m, 2.4, lw, 29, 134, 96, 60);
    }
    // ─── 矢（d −14〜14。d の大きい方が矢尻）───
    public static Ink Arrow(double d, double w, double ld, double lw)
    {
        double a = Math.Abs(w);
        if (d >= 7.5 && d < 14.5) { double hw = d < 9 ? Mix(1.6, 3, (d - 7.5) / 1.5) : 3 * (14.5 - d) / 5.5; if (a < hw) return a < .5 ? I(238, 236, 220) : w * lw > 0 ? I(226, 224, 208) : I(136, 138, 142); }
        if (d >= -14.5 && d < -5)   // 矢羽根：斜めの切れ目
        {
            double hw = d < -11.5 ? Mix(1.8, 3.2, (d + 14.5) / 3) : Mix(3.2, 1.3, (d + 11.5) / 6.5);
            if (a >= .7 && a < hw) { double s = d - a * .9; s -= Math.Floor(s / 2.6) * 2.6; return s < .8 ? I(136, 54, 42) : w * lw > 0 ? I(222, 112, 78) : I(182, 74, 54); }
        }
        if (d < -14 || d > 8.5 || a >= .95) return None;
        return d > 5.6 || d < -4 && d > -5.8 ? I(112, 84, 58, w * lw > 0 ? 1.3 : .9) : I(206, 174, 124, w * lw > .1 ? 1.16 : w * lw < -.3 ? .74 : 1);
    }
    // ─── 葉の球（獣使いの手引書）：4 枚の葉が渦に巻いた玉。葉脈と縁だけ明るい。真ん中に赤い実が 1 つ（敵の攻撃の色）───
    public static Ink LeafBall(double d, double w, double ld, double lw)
    {
        double q = Math.Sqrt(d * d + w * w); if (q > 9.5) return None; if (q < 1.7) return q < .8 ? I(236, 128, 92) : I(168, 58, 44);
        double a = Math.Atan2(w, d) - q * .2, s = a / (Math.PI / 2); int n = (int)Math.Floor(s); double f = s - n, edge = 5.6 + 3.8 * Math.Sin(Math.Min(1, f * 1.15) * Math.PI); if (q > edge) return None;
        double l = (d * ld + w * lw) / Math.Max(1, q), k = l > .5 ? 1.25 : l > 0 ? 1.05 : l > -.5 ? .84 : .66; if (f < .1) k *= .5; else if (Math.Abs(f - .5) < .06 + .02 * q / 9) return I(214, 212, 158, .7 + .3 * k); if (q > edge - 1.1) k *= 1.2;
        return (n & 1) == 0 ? I(132, 140, 84, k) : I(112, 116, 66, k);
    }
    // ─── 石：割れた面ごとに明るさが違う（半径 1 の中の場所で描く）───
    static readonly double[] Fx = { .1, .72, .3, -.5, -.78, -.2, .62, -.1 }, Fy = { .05, .3, .8, .66, -.12, -.8, -.6, .45 };
    public static Ink Stone(double d, double w, double ld, double lw)
    {
        double a = Math.Atan2(w, d), q = Math.Sqrt(d * d + w * w), rim = 1 + .10 * Math.Cos(a * 3 + .6) + .06 * Math.Cos(a * 5 + 2); if (q > rim) return None;
        double b1 = 9, b2 = 9; int n = 0; for (int i = 0; i < 8; i++) { double x = d - Fx[i], y = w - Fy[i], z = x * x + y * y; if (z < b1) { b2 = b1; b1 = z; n = i; } else if (z < b2) b2 = z; }
        double l = (Fx[n] * ld + Fy[n] * lw) * .95 + (d * ld + w * lw) * .35 + .12, k = l > .62 ? 1.12 : l > .2 ? .98 : l > -.15 ? .8 : l > -.55 ? .6 : .45;
        if (b2 - b1 < .10) k *= l > 0 ? 1.12 : .78;   // 面と面の角
        if (Hash(Math.Floor(d * 5) + 3, Math.Floor(w * 5)) < .09) k *= .72;
        return I(214, 203, 178, k);
    }
}
