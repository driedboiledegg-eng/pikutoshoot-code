using System;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-24 コードで描く人型の敵の土台（docs/WORLD_DECISIONS.md「敵の見せ方」「動きの付け方」）
//
//   ・中身は人の骨組み。外套や蓑と姿勢で生き物に見せる。外套や蓑を外した姿は描かない（開発者「ゲームでは人型の状態は出さない」）
//   ・向きは「斜め前」：横向きの動きのまま、体を少し手前へ回す（Yaw）
//   ・動き：決めの形を選ぶだけで、間は埋めない（Motion）。模様は骨組みに固定し、小さな揺れでは変えない
//   Unity の部品を使わない（絵を書き出して確かめられるように）。ゲームに出すのは CodeFigureView。
//   f は前（絵では左）、h は地面からの高さ、z は手前側。どれもドット。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public abstract class CodeFigure
{
    public const int W = 170, H = 190, GroundY = 150, CenterX = 88;
    public readonly byte[] Pixels = new byte[W * H * 4];   // RGBA。下の行から（Texture2D の並び）
    public readonly byte[] Keep = new byte[W * H];         // 魔物化しても元の色を残す所（弓・節の光・留め具・結び布）
    protected bool keep;

    // 姿勢。値の並びは Lerp のために配列で持つ
    public struct Pose
    {
        public double hx, hy, lean, head, nx, ny, fx, fy, bx, by, dx, dy, ba, open, draw, jump, light, drop;

        public static Pose Lerp(in Pose a, in Pose b, double u)
        {
            Pose p;
            p.hx = Mix(a.hx, b.hx, u); p.hy = Mix(a.hy, b.hy, u); p.lean = Mix(a.lean, b.lean, u); p.head = Mix(a.head, b.head, u);
            p.nx = Mix(a.nx, b.nx, u); p.ny = Mix(a.ny, b.ny, u); p.fx = Mix(a.fx, b.fx, u); p.fy = Mix(a.fy, b.fy, u);
            p.bx = Mix(a.bx, b.bx, u); p.by = Mix(a.by, b.by, u); p.dx = Mix(a.dx, b.dx, u); p.dy = Mix(a.dy, b.dy, u);
            p.ba = Mix(a.ba, b.ba, u); p.open = Mix(a.open, b.open, u); p.draw = Mix(a.draw, b.draw, u);
            p.jump = Mix(a.jump, b.jump, u); p.light = Mix(a.light, b.light, u); p.drop = Mix(a.drop, b.drop, u);
            return p;
        }

        // 腕・弓・外套の開きだけを混ぜる（脚と腰は a のまま。跳んだ後の片膝で弓を引く時に使う）
        public static Pose LerpUpper(in Pose a, in Pose b, double u)
        {
            Pose p = a;
            p.lean = Mix(a.lean, b.lean, u); p.head = Mix(a.head, b.head, u);
            p.bx = Mix(a.bx, b.bx, u); p.by = Mix(a.by, b.by, u); p.dx = Mix(a.dx, b.dx, u); p.dy = Mix(a.dy, b.dy, u);
            p.ba = Mix(a.ba, b.ba, u); p.open = Mix(a.open, b.open, u);
            return p;
        }
    }


    // ─── ゲームの今の状態（CodeFigureView が入れる）───
    public struct Input
    {
        public double time, idle;                       // 時計、何もせず立っている秒
        public bool walking; public double distance;    // 歩いた長さ（ドット。前が正）
        public bool aiming; public double pull, want;   // 弓を構えているか・引き（0〜1）・狙う向き（下が正。ラジアン）
        public double sinceAim, sinceRelease, sinceLower;   // 構え始め・放った・弓を下ろした時からの秒
        public bool leap, kneel;                        // 跳んでいる・片膝
        public bool volley, volleyFired; public double volleyWind, sinceVolley;   // 矢雨
        public bool melee; public double sinceStrike;   // 近接の攻撃の最中・一撃が当たる瞬間からの秒
        public double dead;                             // 倒れてからの秒（生きている間は -1）
    }
    // 描く 1 枚。同じなら描き直さない
    public struct Shot
    {
        public Pose pose; public double yaw, sway, release;
        // 絵が同じになる姿勢は同じ番号（目に見えない差はまとめる）
        public long Key()
        {
            ulong k = 14695981039346656037UL;
            void A(double v, double unit) { unchecked { k = (k ^ (ulong)(long)Math.Round(v / unit)) * 1099511628211UL; k ^= k >> 29; } }
            A(pose.hx, 1); A(pose.hy, 1); A(pose.lean, .08); A(pose.head, .06); A(pose.jump, 1);
            A(pose.nx, .25); A(pose.ny, .25); A(pose.fx, .25); A(pose.fy, .25); A(pose.bx, .25); A(pose.by, .25); A(pose.dx, .25); A(pose.dy, .25);
            A(pose.ba, .02); A(pose.open, .05); A(pose.draw, .02); A(pose.light, .1); A(pose.drop, .5); A(yaw, .02); A(sway, 1); A(release, .1);
            return unchecked((long)k);
        }
    }
    public abstract Shot Motion(in Input i);
    public abstract void Draw(in Shot shot);
    public abstract float ShadowWidth { get; }        // 足元の影の幅（ドット）
    public virtual bool HasDeathAct => false;         // 倒れる芝居を自分で持つ（無ければその場で崩れて消える）

    // ─── 作り込みの重さ（docs/WORLD_DECISIONS.md「脅威度ごとの作り込み」）───
    public virtual bool Heavy => false;       // S・A・B：姿勢を細かく分け、描く順番を待たせない
    protected abstract double Stride { get; } // 1 歩の長さ（ドット）
    int Phases => Heavy ? 8 : 4;              // 1 歩を何枚に分けるか
    public double StepDots => Stride / Phases;   // この長さを進むごとに体を次の形へ

    // 先に描いておく姿勢（立つ・歩く・構える・放つ・下ろす。重い敵は矢雨・跳ぶ・倒れるも）
    public System.Collections.Generic.IEnumerable<Input> CommonInputs()
    {
        Input n = new Input { dead = -1, sinceAim = 9, sinceRelease = 9, sinceLower = 9, sinceVolley = 9, sinceStrike = 9, want = .84 }, i;
        for (double t = 0; t < 5.2; t += .05) { i = n; i.idle = t; yield return i; }
        for (int k = 0; k < Phases * 2; k++) { i = n; i.walking = true; i.distance = k * StepDots; yield return i; }
        for (double t = 0; t < .5; t += .04) { i = n; i.sinceLower = t; yield return i; }
        foreach (double want in new[] { .48, .72, .96, 1.15 })
        {
            for (double t = 0; t < .5; t += .03) { i = n; i.want = want; i.aiming = true; i.sinceAim = t; i.pull = t * .5; yield return i; }
            for (double q = 0; q <= 1; q += .05) { i = n; i.want = want; i.aiming = true; i.pull = q; yield return i; }
            for (double t = 0; t < .5; t += .03) { i = n; i.want = want; i.aiming = true; i.sinceRelease = t; yield return i; }
        }
        for (double t = 0; t < .4; t += .04) { i = n; i.melee = true; i.sinceStrike = t; yield return i; i.sinceStrike = 9; i.sinceAim = t; yield return i; }
        for (double t = 0; t < (HasDeathAct ? 2.6 : .35); t += .05) { i = n; i.dead = t; yield return i; }
        if (!Heavy) yield break;
        i = n; i.leap = true; yield return i;
        i = n; i.kneel = true; yield return i;
        for (double w = 0; w <= 1; w += .02) { i = n; i.volley = true; i.volleyWind = w; yield return i; }
        for (double t = 0; t < .5; t += .05) { i = n; i.volley = i.volleyFired = true; i.sinceVolley = t; yield return i; }
    }

    // 絵のある所（下の行から。まわりに 2 ドットの余白）
    public void Bounds(out int x0, out int y0, out int w, out int h)
    {
        int l = W, r = -1, b = H, t = -1;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (Pixels[(y * W + x) * 4 + 3] != 0) { if (x < l) l = x; if (x > r) r = x; if (y < b) b = y; if (y > t) t = y; }
        if (r < 0) { l = r = CenterX; b = t = H - GroundY; }
        x0 = Math.Max(0, l - 2); y0 = Math.Max(0, b - 2); w = Math.Min(W, r + 3) - x0; h = Math.Min(H, t + 3) - y0;
    }

    // ─── 動きの共通の道具 ───
    static readonly double[] PullSteps = { 0, .22, .42, .6, .77, .9, 1 }, PullLight = { 0, .5, 1 };
    protected double Step(double q) { double r = 0; foreach (double s in Heavy ? PullSteps : PullLight) if (q >= s - 1e-6) r = s; return r; }

    // 下の自機を狙う時は、弓だけを下げず、体ごと手前へ回す。残りを弓の傾きにする
    protected void Aim(double want, out double yaw, out double rest)
    {
        double unit = Heavy ? .12 : .24; want = Math.Round(want / unit) * unit;
        yaw = want > 0 ? Clamp(Math.Atan(Math.Tan(want) / Depth), .45, .85) : .61;
        rest = want > 0 ? want - Math.Atan(Depth * Math.Tan(yaw)) : want;
    }

    // 歩く足：付いている足は地面から動かさない（進んだ長さの分だけ、体から見て後ろへ下がる）。u は 1 歩の中の進み（0〜1）
    protected double Feet(double distance, double front, double lift, ref Pose p)
    {
        double stride = Stride, s = Math.Floor(distance / StepDots + 1e-6) / Phases, n = Math.Floor(s), u = s - n, stand = front - stride * u, x, y;
        if (u < .12) { x = front - stride + 1; y = lift * .45; }
        else if (u < .24) { x = -1; y = lift * .95; }
        else if (u < .34) { x = front + 3; y = lift * 1.12; }
        else if (u < .62) { x = front + 1; y = lift; }
        else if (u < .72) { x = front + stride * .32; y = lift * .4; }
        else { x = front + stride * (1 - u); y = 0; }
        if (((long)n & 1) == 0) { p.nx = x; p.ny = y; p.fx = stand; p.fy = 0; } else { p.fx = x; p.fy = y; p.nx = stand; p.ny = 0; }
        return u;
    }

    // 弓の向き（下が正。ラジアン）へ、腕と弓をまとめて回す
    public static Pose Turn(Pose p, double angle)
    {
        double a = angle * p.open, c = Math.Cos(a), s = Math.Sin(a), f = p.bx, h = p.by;
        p.bx = f * c + h * s; p.by = h * c - f * s;
        f = p.dx; h = p.dy;
        p.dx = f * c + h * s; p.dy = h * c - f * s;
        p.ba += a; p.lean += a * .15 * p.open; p.head += a * .35 * p.open;
        return p;
    }


    // ─── 描いた後に使う位置（絵の左上からのドット）───
    public P Eye { get; protected set; }
    public P Eye2 { get; protected set; }

    public struct P { public double x, y, z; public P(double x, double y, double z = 0) { this.x = x; this.y = y; this.z = z; } }
    protected double Yaw = .61;
    protected const double Depth = .5, Tall = .95;   // 地面の奥行きは Depth 倍で上下に出る

    protected enum Look { Cloak, Hood, Flat }
    protected struct Rgb { public double r, g, b; public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; } public Rgb Mul(double k) => new Rgb(r * k, g * k, b * k); }

    // 布の織り（lx・ly は骨組みに固定した点からのドット。fromLeft・toRight は布の端までの長さ）。明るさを返す
    protected abstract double Weave(double lx, double ly, double fromLeft, double toRight, int y);

    int anchorX, anchorY; double shear;
    protected void Anchor(P at, double k = 0) { P a = At(at.x, at.y, at.z); anchorX = Round(a.x); anchorY = Round(a.y); shear = Math.Round(k / .2) * .2; }

    // 小さな傾き・上下・揺れでは模様を動かさない（段にそろえる）
    protected Pose Begin(in Shot s, out double sway)
    {
        Pose p = s.pose; Yaw = s.yaw; keep = false; count = 0;
        p.lean = Math.Round(p.lean / .08) * .08; p.head = Math.Round(p.head / .06) * .06; p.hx = Math.Round(p.hx); p.hy = Math.Round(p.hy);
        sway = Math.Round(s.sway);
        Array.Clear(Pixels, 0, Pixels.Length); Array.Clear(Keep, 0, Keep.Length);
        return p;
    }

    readonly P[] pts = new P[48];
    int count;
    readonly double[] cross = new double[48];

    protected static double Mix(double a, double b, double t) => a + (b - a) * t;
    protected static double Clamp(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
    protected static int Round(double v) => (int)Math.Floor(v + .5);
    protected static double Hash(double x, double y) { double s = Math.Sin(x * 127.1 + y * 311.7) * 43758.5453; return s - Math.Floor(s); }
    protected P At(double f, double h, double z = 0) { double c = Math.Cos(Yaw), n = Math.Sin(Yaw); return new P(CenterX - f * c + z * n, GroundY - h * Tall + (f * n + z * c) * Depth); }
    protected void Add(double f, double h, double z = 0) { pts[count++] = At(f, h, z); }

    protected static byte B(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : Math.Round(v));
    protected void Put(int x, int y, Rgb c)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        int i = ((H - 1 - y) * W + x) * 4;
        Pixels[i] = B(c.r); Pixels[i + 1] = B(c.g); Pixels[i + 2] = B(c.b); Pixels[i + 3] = 255; Keep[i / 4] = (byte)(keep ? 255 : 0);
    }

    protected void Fill(Rgb color, Look look)
    {
        double top = double.MaxValue, bottom = double.MinValue;
        for (int i = 0; i < count; i++) { top = Math.Min(top, pts[i].y); bottom = Math.Max(bottom, pts[i].y); }
        int y1 = Math.Min(H - 1, (int)Math.Ceiling(bottom));
        for (int y = Math.Max(0, (int)Math.Floor(top)); y <= y1; y++)
        {
            double Y = y + .5; int n = 0;
            for (int i = 0; i < count; i++)
            {
                P a = pts[i], b = pts[(i + 1) % count];
                if ((a.y <= Y) != (b.y <= Y)) cross[n++] = a.x + (Y - a.y) / (b.y - a.y) * (b.x - a.x);
            }
            Array.Sort(cross, 0, n);
            for (int i = 0; i + 1 < n; i += 2)
            {
                double x0 = cross[i], w = cross[i + 1] - x0; if (w == 0) w = 1;
                for (int x = Round(x0); x < Round(cross[i + 1]); x++)
                {
                    double u = (x - x0) / w, l = 1;
                    if (look == Look.Cloak)
                    {
                        double ly = y - anchorY, lx = x - anchorX - ly * shear;
                        l = Weave(lx, ly, x - x0, x0 + w - x, y);
                        l = l < .62 ? .52 : l < .86 ? .74 : l < 1.15 ? 1 : 1.32;   // 明るさは 4 段だけ
                    }
                    else if (look == Look.Hood) l = u > .75 ? .74 : 1;
                    Put(x, y, color.Mul(l));
                }
            }
        }
        count = 0;
    }

    protected void Limb(P a, P b, double r1, double r2, Rgb c)
    {
        P p = At(a.x, a.y, a.z), q = At(b.x, b.y, b.z);
        double dx = q.x - p.x, dy = q.y - p.y, len = dx * dx + dy * dy, R = Math.Max(r1, r2) + 1;
        if (len == 0) len = 1;
        for (int y = (int)Math.Floor(Math.Min(p.y, q.y) - R); y <= Math.Max(p.y, q.y) + R; y++)
            for (int x = (int)Math.Floor(Math.Min(p.x, q.x) - R); x <= Math.Max(p.x, q.x) + R; x++)
            {
                double u = Clamp(((x + .5 - p.x) * dx + (y + .5 - p.y) * dy) / len);
                double ex = x + .5 - p.x - dx * u, ey = y + .5 - p.y - dy * u, r = Mix(r1, r2, u);
                if (ex * ex + ey * ey > r * r) continue;
                double k = (ex + ey * .5) / r;
                Put(x, y, c.Mul(k < -.35 ? 1.25 : k > .4 ? .68 : 1));
            }
    }

    protected void Line(P a, P b, Rgb c)
    {
        P p = At(a.x, a.y, a.z), q = At(b.x, b.y, b.z);
        int n = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(q.x - p.x), Math.Abs(q.y - p.y))));
        for (int i = 0; i <= n; i++) Put(Round(Mix(p.x, q.x, i / (double)n)), Round(Mix(p.y, q.y, i / (double)n)), c);
    }

    // 2 本の骨（l1・l2）で a から b へ届かせる。side：曲がる向き
    protected static void Reach(P a, P b, double l1, double l2, double side, out P joint, out P end)
    {
        double dx = b.x - a.x, dy = b.y - a.y, d = Math.Sqrt(dx * dx + dy * dy); if (d == 0) d = .01;
        double m = Math.Min(d, l1 + l2 - .05);
        dx /= d; dy /= d;
        end = new P(a.x + dx * m, a.y + dy * m);
        m = Math.Max(m, .01);
        double u = (m * m + l1 * l1 - l2 * l2) / (2 * m), v = Math.Sqrt(Math.Max(0, l1 * l1 - u * u)) * side;
        joint = new P(a.x + dx * u - dy * v, a.y + dy * u + dx * v);
    }

    // 腕を隠す翼：外套が腕に掛かって垂れる
    protected void Veil(P sh, P h, Rgb color, double len, double flare, double open, double sway, double release)
    {
        Anchor(sh);
        double v = Clamp(open * 1.4), L = len * (.35 + .65 * v), k = 1 - release * .36, d = flare > 0 ? 1 : -1;
        double tx = Mix(sh.x, h.x + flare, k), ty = Mix(sh.y, h.y, k) + 3;
        P M(double u) => new P(Mix(sh.x, tx, u), Mix(sh.y + 3, ty, u) + Math.Sin(u * Math.PI) * 4 * v, Mix(sh.z, h.z, u));
        void AddM(double u) { P m = M(u); Add(m.x, m.y, m.z); }
        Add(sh.x, sh.y + 4, sh.z); AddM(.3); AddM(.55); AddM(.8); AddM(1); Add(tx + d * 1.5, ty - 4, h.z);
        for (int i = 0; i < 6; i++)
        {
            double u = 1 - i / 6.0, drop = L * (1.12 - Math.Abs(u - .86) * .85), z = sway * (.4 + i * .12) - d * 3 * v;
            P a = M(u), b = M(u - .09);
            Add(a.x + z + d * 1.5, a.y - drop, a.z); Add(b.x + z * .5, b.y - drop * (u > .4 ? .52 : .8), b.z);
        }
        Add(sh.x + (flare > 0 ? 3 : -3), sh.y - L * .8, sh.z);
        Fill(color, Look.Cloak);
        for (int i = 1; i < 5; i++)
        {
            P a = M(i / 5.0 + .05);
            Line(new P(a.x, a.y - L * .3, a.z), new P(a.x + sway * .4 - d * 2 * v, a.y - L * .78, a.z), color.Mul(.62));
        }
    }
}
