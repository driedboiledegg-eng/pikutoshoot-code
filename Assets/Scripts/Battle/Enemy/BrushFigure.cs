using System;

// ★ 2026-12-25 書き込みの多いボス用の筆。羽根・葦・布・縄・木を 1 つずつ重ねて描く（面に模様を付けるだけの CodeFigure.Fill より細かい）
//   ・色は 5 段の組（暗い → 明るい）。光は左上から。下に重なる物に影が落ちる
//   ・点は絵の左上からのドット（P の x・y）。最後に Outline で外側を暗く縁取る
public abstract class BrushFigure : CodeFigure
{
    protected static Rgb[] Ramp(params int[] hex) { Rgb[] r = new Rgb[hex.Length]; for (int i = 0; i < r.Length; i++) r[i] = new Rgb(hex[i] >> 16, hex[i] >> 8 & 255, hex[i] & 255); return r; }
    protected static readonly Rgb Ink = new Rgb(22, 15, 18);

    protected static Rgb Pick(Rgb[] ramp, double v) => ramp[(int)Clamp(Math.Floor(v), 0, ramp.Length - 1)];
    protected static P Lerp(P a, P b, double u) => new P(Mix(a.x, b.x, u), Mix(a.y, b.y, u));
    // 折れ線の上の点（u は 0〜1。点は等間隔とみなす）
    protected static P Along(double u, params P[] p)
    {
        double k = Clamp(u) * (p.Length - 1); int i = Math.Min((int)k, p.Length - 2);
        P a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; double t = k - i;
        double S(double A, double B, double C, double D) => B + .5 * t * (C - A + t * (2 * A - 5 * B + 4 * C - D + t * (3 * (B - C) + D - A)));
        return new P(S(a.x, b.x, c.x, d.x), S(a.y, b.y, c.y, d.y));
    }

    // 羽根 1 枚：付け根 a から向き (dx, dy) へ。tone は明るさ（段の番号）
    protected void Feather(P a, double dx, double dy, double len, double wide, Rgb[] ramp, double tone, double seed)
    {
        double d = Math.Sqrt(dx * dx + dy * dy); if (d < .01) return; dx /= d; dy /= d;
        double lit = dy * .35 + dx * .9 > 0 ? 1 : -1;   // 明るい側（左上）
        double cut = .45 + Hash(seed, 5) * .4;                       // ほつれた切れ込み
        double ex = a.x + dx * len, ey = a.y + dy * len, m = wide + 1;
        for (int y = (int)(Math.Min(a.y, ey) - m); y <= Math.Max(a.y, ey) + m; y++)
            for (int x = (int)(Math.Min(a.x, ex) - m); x <= Math.Max(a.x, ex) + m; x++)
            {
                double px = x + .5 - a.x, py = y + .5 - a.y, t = (px * dx + py * dy) / len; if (t < 0 || t > 1 || Math.Abs(px * -dy + py * dx) > wide) continue;
                double s = (px * -dy + py * dx) * -lit;   // 正＝影の側
                double w = wide * Math.Min(1, .55 + t * 2) * Math.Pow(Math.Min(1, (1 - t) * 1.9), .75);
                if (Math.Abs(s) > w) continue;
                if (s > w * .45 && Math.Abs(t - cut) < .035) { Put(x, y, ramp[0]); continue; }
                double v = tone + (s < 0 ? .75 : -.3) + (t - .5) * .9;
                double barb = Math.Floor(t * len * .8 - Math.Abs(s) * .9);
                if (Hash(barb, seed) > .87) v += s < 0 ? .7 : -.7;
                if (Math.Abs(s) < .5 && t < .86) v = tone - 1.1;       // 軸
                if (s > w - 1 || t > 1 - 1.3 / len) v = 0;             // 影の縁
                else if (s < -w + 1) v = tone + 1.5;                  // 光の縁
                if (t < .4) v -= t < .22 ? 1.5 : .8; else if (t > .7 && s < 0) v += .5;   // 上の羽根の影・先の光
                Put(x, y, Pick(ramp, v));
            }
    }

    // 細い物（葦・縄・紐）：a → b。bend はふくらみ
    protected void Strand(P a, P b, double bend, double r0, double r1, Rgb[] ramp, double tone, bool twist = false)
    {
        double dx = b.x - a.x, dy = b.y - a.y, len = Math.Sqrt(dx * dx + dy * dy); if (len < .5) return;
        double nx = -dy / len, ny = dx / len; int n = (int)Math.Ceiling(len * 1.5);
        for (int i = 0; i <= n; i++)
        {
            double u = i / (double)n, k = Math.Sin(u * Math.PI) * bend, r = Mix(r0, r1, u);
            double cx = a.x + dx * u + nx * k, cy = a.y + dy * u + ny * k;
            for (int y = Round(cy - r); y < Round(cy + r) || y == Round(cy - r); y++)
                for (int x = Round(cx - r); x < Round(cx + r) || x == Round(cx - r); x++)
                {
                    double e = (x + .5 - cx + (y + .5 - cy) * .6) / Math.Max(r, .6);
                    double v = tone + (e < -.3 ? 1 : e > .45 ? -1 : 0);
                    if (twist && ((int)(u * len / 2) & 1) == 0) v -= 1;
                    Put(x, y, Pick(ramp, v));
                }
        }
    }

    // 布の帯：点をつないで垂らす。先は裂けている（torn が false なら、まっすぐ切れたまま）。knots：この長さごとに結び目（0 は無し）
    protected bool torn = true; protected double knots;
    protected void Strip(Rgb[] ramp, double wide, double tone, double seed, params P[] path)
    {
        double len = 0; for (int i = 1; i < path.Length; i++) len += Math.Sqrt(Math.Pow(path[i].x - path[i - 1].x, 2) + Math.Pow(path[i].y - path[i - 1].y, 2));
        int n = (int)Math.Ceiling(len * 1.6);
        for (int i = 0; i < n; i++)
        {
            double u = i / (double)n; P c = Along(u, path), q = Along(Math.Min(1, u + .03), path);
            double dx = q.x - c.x, dy = q.y - c.y, d = Math.Sqrt(dx * dx + dy * dy); if (d < .001) { dx = 0; dy = 1; d = 1; }
            double nx = dy / d, ny = -dx / d, w = wide * Math.Min(1, .7 + u), at = knots > 0 ? (u * len + Math.Sin(u * 7 + seed * 2) * 2.4 + knots * 2 - 3 - seed % 3) % knots : 99, left = (1 - u) * len;
            bool knot = at < 2.6 && left > 5, pinch = knots > 0 && !knot && left > 5 && (at < 3.6 || at > knots - 1); if (knot) w = wide + .9; else if (pinch) w = Math.Max(.6, wide * .55);
            for (double s = -w; s <= w; s += .5)
            {
                double k = torn ? Hash(Math.Floor(s * .9 + 9), seed) : 0;
                if ((1 - u) * len < k * 5 - .5) continue;                       // 裂けた先
                double v = tone + (s < -w * .2 ? .8 : s > w * .5 ? -1.1 : 0);
                if (Hash(Math.Floor(s + 20), seed + 3) > .7) v -= .9;             // 縦のしわ
                if (knot) v = s < 0 ? tone + 1.2 : tone; else if (pinch) v = tone - 1.3 - (s > 0 ? .8 : 0);
                if (s > w - .6) v = tone - 2.2;
                if ((1 - u) * len < k * 5 + .8) v -= 1;
                Put(Round(c.x + nx * s - .5), Round(c.y + ny * s - .5), Pick(ramp, v));
            }
        }
    }

    // 面：中の色は shade（絵の中の x・y → 段の番号）で決める
    protected void Area(Rgb[] ramp, Func<int, int, double> shade, params P[] p)
    {
        double top = 1e9, bottom = -1e9; foreach (P q in p) { top = Math.Min(top, q.y); bottom = Math.Max(bottom, q.y); }
        for (int y = Math.Max(0, (int)top); y <= Math.Min(H - 1, bottom); y++)
        {
            double Y = y + .5; Span<double> c = stackalloc double[32]; int n = 0;
            for (int i = 0; i < p.Length; i++)
            {
                P a = p[i], b = p[(i + 1) % p.Length];
                if ((a.y <= Y) != (b.y <= Y) && n < 32) { double X = a.x + (Y - a.y) / (b.y - a.y) * (b.x - a.x); int j = n++; while (j > 0 && c[j - 1] > X) { c[j] = c[j - 1]; j--; } c[j] = X; }
            }
            for (int i = 0; i + 1 < n; i += 2) for (int x = Round(c[i]); x < Round(c[i + 1]); x++) Put(x, y, Pick(ramp, shade(x, y)));
        }
    }

    // 杭：付け根 a から先 b へ。先はとがり、木目がある。age（0〜1）：古いほど先が折れ、ひびと欠けが増える
    protected void Stake(P a, P b, double r, Rgb[] ramp, double seed, double age = 0)
    {
        double dx = b.x - a.x, dy = b.y - a.y, len = Math.Sqrt(dx * dx + dy * dy); dx /= len; dy /= len;
        double R = r + 2;
        for (int y = (int)(Math.Min(a.y, b.y) - R); y <= Math.Max(a.y, b.y) + R; y++)
            for (int x = (int)(Math.Min(a.x, b.x) - R); x <= Math.Max(a.x, b.x) + R; x++)
            {
                double px = x + .5 - a.x, py = y + .5 - a.y, t = px * dx + py * dy, s = px * -dy + py * dx, tip = len - t;
                if (t < 0 || tip < 0 || Math.Abs(s) > Math.Min(r, tip * .42 + .3)) continue;
                if (age > .4 && tip < (age - .3) * 9 + Hash(Math.Floor(s * .8 + 30), seed + 1) * 4 * age) continue;   // 折れた先
                if (Math.Abs(s) > r - 1.1 && Hash(Math.Floor(t / 3), seed + (s > 0 ? 5 : 6)) < age * .35) continue;       // 欠けたふち
                bool cone = tip < r * 2.4; double g = Hash(Math.Floor(s * 1.1 + 40), seed);
                double v = cone ? 3.4 - s / r * 1.2 : 2 - s / r * 1.3 + (g > .7 ? .9 : g < .3 ? -1 : 0);
                if (!cone && Hash(Math.Floor(t / 5), Math.Floor(s) + seed) > .86) v -= 1;
                if (Math.Abs(tip - r * 2.4) < .6) v = 1;
                if (age > .2 && Math.Abs(s - (Hash(Math.Floor(t / 4), seed + 8) - .5) * 1.6) < .5 && Hash(Math.Floor(t / 9), seed + 7) < age) v = 0;   // ひび
                if (s > Math.Min(r, tip * .42 + .3) - 1) v = 0;
                Put(x, y, Pick(ramp, v));
            }
    }

    // ★ 2026-12-26 古い布 1 枚（村長の上着・蛾の翅）：上の線 top から下の線 low へ、ひだを 1 本ずつ垂らす
    //   folds：ひだの数、jag：裾のほつれ（ドット）、hang：1＝まっすぐ、小さいほど裾が外へ流れる、side：右へ行くほど暗く（負なら左へ）
    //   holes：虫食い（u, v, 半径 の組）、patch：継ぎ当て（u0, u1, v0, v1）と、その色。下に重なる物へ影を落とす
    protected double hidden;  // 上の段に隠れて見えない所（v）は塗らない
    protected bool edgeLit;   // 上の線を明るく縁取る（翅の前の縁）
    int layer; readonly int[] stamp = new int[W * H];
    protected void Cloth(Rgb[] ramp, double tone, int seed, double folds, double jag, double hang, double side, P[] top, P[] low, double[] holes = null, double[] patch = null, Rgb[] patchRamp = null)
    {
        layer++; double wt = 0, wl = 0; for (int i = 1; i < top.Length; i++) wt += Far(top[i], top[i - 1]); for (int i = 1; i < low.Length; i++) wl += Far(low[i], low[i - 1]);
        int n = (int)(Math.Max(wt, wl) * 1.22) + 2; double sway0 = (Hash(seed, 1) - .5) * 5;
        for (int c = 0; c <= n; c++)
        {
            double u = c / (double)n; P a = Along(u, top), b = Along(u, low); double dx = b.x - a.x, dy = b.y - a.y, L = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), w = Mix(wt, wl, .6);
            double q = folds * (u + .075 * Math.Sin(u * 6 + seed) + .03 * Math.Sin(u * 14 + seed * 2)), id = Math.Floor(q), fr = q - id, h = Hash(id, seed), from = .34 * Hash(id, seed + 5), amp = .9 + .9 * h, ridge = Math.Sin(fr * 2 * Math.PI);
            double tq = q * 1.8 + seed * .37, ti = Math.Floor(tq), tf = tq - ti, cut = jag * (Math.Abs(tf - .5) * 1.7 * (.35 + Hash(ti, seed + 9)) + (1 - ridge) * .28), end = 1 - Math.Min(.7, cut / L), thread = Hash(c / 2, seed + 4);
            double flat = tone - (u - .35) * 1.3 * side + (h - .5) * .7 + (thread > .86 ? .35 : thread < .14 ? -.35 : 0); int m = (int)(L * 1.12) + 1; bool curl = ridge > .15;
            for (int r = (int)(hidden * m); r <= m; r++)
            {
                double v = r / (double)m; if (v > end) break;
                double x = a.x + dx * v * (hang + (1 - hang) * v) + sway0 * v * (1 - v) * 4 * .5, y = a.y + dy * v, s = .15 + .95 * Clamp((v - from) * 2), t = flat + ridge * amp * s * 1.25, e = (end - v) * L; Rgb[] use = ramp;
                if (fr > .84) t -= 1.7 * s; if (edgeLit) { if (v * L < 2.2) t += 1.2; } else if (v * L < 3) t -= 1.6; else if (v * L < 7) t -= .7;
                if (patch != null && u > patch[0] && u < patch[1] && v > patch[2] && v < patch[3])
                {
                    double pe = Math.Min(Math.Min(u - patch[0], patch[1] - u) * w, Math.Min(v - patch[2], patch[3] - v) * L); use = patchRamp;
                    if (pe < 1) t = .4; else if (pe < 3.2 && ((int)((u * w + v * L) / 1.6) & 3) == 0) { use = Thread; t = 3; }   // 縫い目
                }
                if (curl) { double lip = 1.4 + 2.6 * ridge; if (e < lip) t = e < 1 ? tone - .3 : .7; else if (e < lip + 1.5) t = tone + 1.4; } else if (e < 1.5) t = tone + .5;   // めくれた裾：裏は暗く、ふちが光る
                if (holes != null) for (int i = 0; i < holes.Length; i += 3)
                    {
                        double hu = (u - holes[i]) * w, hv = (v - holes[i + 1]) * L * .8, d = hu * hu + hv * hv, R = holes[i + 2]; if (d > (R + 1.6) * (R + 1.6)) continue;
                        d = Math.Sqrt(d) + (Hash(Math.Floor(hu * .7 + 9), Math.Floor(hv * .7 + 9) + i) - .5) * 1.1; if (d < R) { use = Thread; t = 0; } else if (d < R + 1) t = Math.Max(t, tone) + .9;
                    }
                Put2(x, y, Pick(use, t));
            }
            // 裾の下に落ちる影
            for (int s = 1; s <= 4; s++) { int x = Round(a.x + dx * end - .5), y = Round(a.y + dy * end + s - .5); if (x < 0 || y < 0 || x >= W || y >= H) break; int i = (H - 1 - y) * W + x; if (stamp[i] == layer || Pixels[i * 4 + 3] == 0) continue; stamp[i] = layer; for (int j = 0; j < 3; j++) Pixels[i * 4 + j] = (byte)(Pixels[i * 4 + j] * (s < 3 ? .5 : .72)); }
        }
    }
    protected static readonly Rgb[] Thread = Ramp(0x120d0f, 0x4a382c, 0x8a6e52, 0xb8987a);
    protected static double Far(P a, P b) => Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));
    void Put2(double x, double y, Rgb c) { int X = Round(x - .5), Y = Round(y - .5); Put(X, Y, c); if (X >= 0 && Y >= 0 && X < W && Y < H) stamp[(H - 1 - Y) * W + X] = layer; }
    protected static P[] Blend(double u, P[] a, P[] b) { P[] r = new P[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = Lerp(a[i], b[i], u); return r; }

    // 絵の外側を 1 ドットの暗い線で縁取る
    readonly byte[] edge = new byte[W * H];
    protected void Outline()
    {
        // 絵のある所だけを見る（紙を広げても重くならないように）
        int l = W, r = -1, t = H, b = -1; for (int i = 0; i < edge.Length; i++) { byte v = Pixels[i * 4 + 3]; edge[i] = v; if (v == 0) continue; int px = i % W, py = H - 1 - i / W; if (px < l) l = px; if (px > r) r = px; if (py < t) t = py; if (py > b) b = py; }
        byte[] was = edge; keep = false;
        for (int y = Math.Max(1, t - 1); y <= Math.Min(H - 2, b + 1); y++)
            for (int x = Math.Max(1, l - 1); x <= Math.Min(W - 2, r + 1); x++)
            {
                int i = (H - 1 - y) * W + x;
                if (was[i] == 0 && (was[i - 1] | was[i + 1] | was[i - W] | was[i + W]) != 0) Put(x, y, Ink);
            }
    }
}
