using System;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-24 浅瀬の弓長「イスカ」をコードで描く（docs/WORLD_DECISIONS.md。見本は ArtSource/work/world_c2_4/yumiosa.html）
//
//   決まり：中身はずっと人。人の骨組み（腰・ひざ・肩・ひじ）を動かし、外套と姿勢で鷺に見せる。
//   弓を引く間は外套が腕を覆い（翼に見える）、手が見えるのは放った直後だけ。倒れる時の最後の矢だけは腕を隠さない。
//
//   Unity の部品を使わない（絵を書き出して見本と比べられるように）。ゲームに出すのは CodeFigureView。
//   f は前（絵では左）へのドット、h は地面からの高さのドット。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HeronFigure
{
    public const int W = 170, H = 190, GroundY = 150, CenterX = 88;
    public readonly byte[] Pixels = new byte[W * H * 4];   // RGBA。下の行から（Texture2D の並び）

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

    public static readonly Pose Stand = new Pose { hy = 39, lean = .1, fx = 3, fy = 15, bx = -13, by = -23, dx = 3, dy = -20, ba = .5 };
    public static readonly Pose Plant = With(Stand, p => { p.fx = 9; p.nx = -7; p.fy = 0; p.hy = 38; return p; });
    public static readonly Pose Aim = With(Stand, p => { p.fx = 13; p.nx = -12; p.fy = 0; p.hy = 36; p.lean = -.03; p.bx = 27; p.by = -1; p.dx = 22; p.dy = -1; p.ba = 0; p.open = 1; return p; });
    public static readonly Pose Full = With(Aim, p => { p.dx = -6; p.dy = 2; p.draw = 1; p.lean = -.08; p.light = 1; return p; });
    public static readonly Pose Air = With(Stand, p => { p.fx = 16; p.fy = 9; p.nx = -6; p.ny = 5; p.hy = 35; p.lean = .25; p.open = .9; p.bx = 14; p.by = -14; p.dx = -14; p.dy = -12; p.ba = -.6; return p; });
    public static readonly Pose Kneel = With(Stand, p => { p.fx = 13; p.fy = 0; p.nx = -16; p.hy = 21; p.lean = .42; p.head = .3; p.bx = 16; p.by = -18; p.dx = 4; p.dy = -20; p.ba = -.5; p.open = .25; return p; });
    static readonly Pose Hurt = With(Plant, p => { p.lean = .5; p.hx = -3; p.dx = 6; p.dy = -12; p.hy = 36; return p; });
    static readonly Pose Fallen = With(Stand, p => { p.fx = 12; p.fy = 0; p.nx = -17; p.hy = 21; p.lean = .35; p.head = .35; p.bx = 14; p.by = -18; p.dx = 5; p.dy = -13; p.ba = -.4; p.open = .2; return p; });
    static readonly Pose Sky = With(Fallen, p => { p.lean = -.18; p.head = -.55; p.bx = 19; p.by = 20; p.dx = 15; p.dy = 16; p.ba = -.78; p.open = .8; return p; });
    static readonly Pose SkyFull = With(Sky, p => { p.dx = -3; p.dy = -3; p.draw = 1; p.light = .5; return p; });
    static readonly Pose Bowed = With(Fallen, p => { p.lean = .62; p.head = .75; p.bx = 12; p.by = -25; p.dx = 7; p.dy = -25; p.open = 0; p.drop = 1; p.ba = -1.45; return p; });

    static Pose With(Pose p, Func<Pose, Pose> f) => f(p);

    // 倒れる芝居（EnemyDeathEffect の LastArrow と同じ時間割：1.6 秒で弓が落ちる）
    static readonly double[] DeathTimes = { 0, .15, .42, .9, 1.42, 1.5, 1.6, 2.2 };
    static readonly Pose[] DeathPoses = { Plant, Hurt, Fallen, Sky, SkyFull, With(Sky, p => { p.dx = -6; p.dy = -6; return p; }), With(Sky, p => { p.dx = 2; p.dy = -14; p.lean = 0; p.head = -.4; return p; }), Bowed };
    public static Pose Death(double t)
    {
        int i = 0;
        while (i < DeathTimes.Length - 2 && DeathTimes[i + 1] <= t) i++;
        double u = Clamp((t - DeathTimes[i]) / (DeathTimes[i + 1] - DeathTimes[i]));
        return Pose.Lerp(DeathPoses[i], DeathPoses[i + 1], u * u * (3 - 2 * u));
    }

    // 歩き（鷺のように、ひざを高く上げてゆっくり）。c は 1 で 2 歩
    public static Pose Walk(double c)
    {
        Pose p = Stand;
        Leg(c, out p.nx, out p.ny);
        Leg(c + .5, out p.fx, out p.fy);
        p.hy = 36.5 + Math.Abs(Math.Sin(c * 6.283 + .5)) * 1.6;
        p.lean = .14 + Math.Sin(c * 12.57) * .03;
        p.head = -Math.Sin(c * 12.57) * .08;
        return p;
    }
    static void Leg(double q, out double x, out double y)
    {
        q -= Math.Floor(q);
        if (q < .62) { x = Mix(13, -13, q / .62); y = 0; return; }
        double k = (q - .62) / .38;
        x = Mix(-13, 13, Math.Pow(Clamp(k), 1.2)); y = Math.Sin(k * Math.PI) * 17;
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
    public P Eye { get; private set; }
    public P BowHand { get; private set; }

    public struct P { public double x, y; public P(double x, double y) { this.x = x; this.y = y; } }

    enum Look { Cloak, Hood, Flat }
    struct Rgb { public double r, g, b; public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; } public Rgb Mul(double k) => new Rgb(r * k, g * k, b * k); }

    readonly P[] pts = new P[48];
    int count;
    readonly double[] cross = new double[48];
    double hipX;   // 外套の織り目を体に付いて動かす

    static double Mix(double a, double b, double t) => a + (b - a) * t;
    static double Clamp(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
    static int Round(double v) => (int)Math.Floor(v + .5);
    static double Hash(double x, double y) { double s = Math.Sin(x * 127.1 + y * 311.7) * 43758.5453; return s - Math.Floor(s); }
    static P At(double f, double h) => new P(CenterX - f, GroundY - h);
    void Add(double f, double h) { pts[count++] = At(f, h); }

    static byte B(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : Math.Round(v));
    void Put(int x, int y, Rgb c)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        int i = ((H - 1 - y) * W + x) * 4;
        Pixels[i] = B(c.r); Pixels[i + 1] = B(c.g); Pixels[i + 2] = B(c.b); Pixels[i + 3] = 255;
    }

    void Fill(Rgb color, Look look)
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
                        double t = Hash(Math.Floor((x + y * .22 - CenterX + hipX) / 2), Math.Floor((y + x * 2) / 9.0));
                        l = (t > .8 ? 1.32 : t < .28 ? .74 : 1) * (u < .18 ? 1.22 : u > .72 ? .72 : 1);
                    }
                    else if (look == Look.Hood) l = (u > .75 ? .74 : 1) * (Hash(x >> 1, y >> 1) > .8 ? .88 : 1);
                    Put(x, y, color.Mul(l));
                }
            }
        }
        count = 0;
    }

    void Limb(P a, P b, double r1, double r2, Rgb c)
    {
        P p = At(a.x, a.y), q = At(b.x, b.y);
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

    void Line(P a, P b, Rgb c)
    {
        P p = At(a.x, a.y), q = At(b.x, b.y);
        int n = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(q.x - p.x), Math.Abs(q.y - p.y))));
        for (int i = 0; i <= n; i++) Put(Round(Mix(p.x, q.x, i / (double)n)), Round(Mix(p.y, q.y, i / (double)n)), c);
    }

    // 2 本の骨（l1・l2）で a から b へ届かせる。side：曲がる向き
    static void Reach(P a, P b, double l1, double l2, double side, out P joint, out P end)
    {
        double dx = b.x - a.x, dy = b.y - a.y, d = Math.Sqrt(dx * dx + dy * dy); if (d == 0) d = .01;
        double m = Math.Min(d, l1 + l2 - .05);
        dx /= d; dy /= d;
        end = new P(a.x + dx * m, a.y + dy * m);
        m = Math.Max(m, .01);
        double u = (m * m + l1 * l1 - l2 * l2) / (2 * m), v = Math.Sqrt(Math.Max(0, l1 * l1 - u * u)) * side;
        joint = new P(a.x + dx * u - dy * v, a.y + dy * u + dx * v);
    }

    static readonly Rgb Bark = new Rgb(186, 184, 164), Grip = new Rgb(122, 96, 66), Plume = new Rgb(206, 206, 190);
    static readonly double[] Nodes = { -.8, -.52, -.25, .2, .48, .72, .92 };

    // 描く。sway：外套の揺れ（ドット）、release：放った直後の手元ののぞき（0〜1）、bare：腕を隠さない（倒れる時）
    public void Draw(in Pose p, double sway, double release = 0, bool bare = false)
    {
        Array.Clear(Pixels, 0, Pixels.Length);
        hipX = p.hx;
        P hip = new P(p.hx, p.hy + p.jump), sh = new P(hip.x + Math.Sin(p.lean) * 26, hip.y + Math.Cos(p.lean) * 26);
        double tilt = p.lean * .6 + p.head;
        P hd = new P(sh.x + Math.Sin(tilt) * 10 + 1, sh.y + Math.Cos(tilt) * 10);
        P hipN = new P(hip.x - 1, hip.y), hipF = new P(hip.x + 1, hip.y);
        Reach(hipN, new P(p.nx, p.ny + p.jump + 1.5), 20, 20, 1, out P kneeN, out P footN);
        Reach(hipF, new P(p.fx, p.fy + p.jump + 1.5), 20, 20, 1, out P kneeF, out P footF);
        Reach(sh, new P(sh.x + p.bx, sh.y + p.by), 14.5, 14.5, -1, out P elbowB, out P handB);
        Reach(sh, new P(sh.x + p.dx, sh.y + p.dy), 14.5, 14.5, -1, out P elbowD, out P handD);
        Rgb skin = new Rgb(186, 166, 140), far = new Rgb(58, 64, 56), leg = new Rgb(96, 94, 78), legF = new Rgb(66, 68, 60);
        bool cover = !bare, covered = cover && p.open >= .08;

        // 奥の腕・脚
        if (bare) Wing(sh, elbowB, handB, new Rgb(74, 82, 72), false, p.open, sway);
        Limb(hipF, kneeF, 3.4, 2.5, legF); Limb(kneeF, footF, 2.4, 1.6, legF); Limb(footF, new P(footF.x + 5, footF.y - .3), 1.6, 1.1, legF);
        Limb(sh, elbowB, 2.7, 2.2, far); Limb(elbowB, handB, 2.2, 1.7, far);
        DrawBow(p, handB, handD);
        if (!covered || release > .3) Limb(handB, handB, 2, 2, skin.Mul(.86));
        if (covered) Veil(sh, handB, new Rgb(88, 96, 84), 42, 3, p.open, sway, release);

        // 手前の脚・胴・首
        Limb(hipN, kneeN, 3.8, 2.7, leg); Limb(kneeN, footN, 2.6, 1.7, leg); Limb(footN, new P(footN.x + 5, footN.y - .3), 1.7, 1.2, leg);
        double nx = Math.Cos(p.lean), ny = -Math.Sin(p.lean);
        P Body(double u, double w) => new P(Mix(hip.x, sh.x, u) + nx * w, Mix(hip.y, sh.y, u) + ny * w);
        void AddBody(double u, double w) { P q = Body(u, w); Add(q.x, q.y); }
        AddBody(1.1, 2); AddBody(1, 5); AddBody(.6, 5.5); AddBody(.25, 4); AddBody(-.05, 5); AddBody(-.3, 6);
        AddBody(-.32, -6); AddBody(-.05, -5); AddBody(.25, -4); AddBody(.6, -5.5); AddBody(1, -5); AddBody(1.1, -2);
        Fill(new Rgb(92, 84, 66), Look.Cloak);
        Limb(sh, hd, 2.6, 2.6, new Rgb(150, 152, 138));

        // 外套
        double c = 1 - p.open * (cover ? .45 : .8), bl = 1 - p.open * (cover ? .3 : .55), g = hip.y;
        AddBody(1.42, 2.5); AddBody(1.2, 4); AddBody(1, 5); AddBody(.72, 6 + 4 * c); AddBody(.35, 8 + 9 * bl); AddBody(.02, 8 + 9 * bl);
        Add(hip.x + 7 + 4 * c + sway * .4, g - 11); Add(hip.x + 3 + sway * .6, g - 8); Add(hip.x - 2 + sway * .7, g - 14); Add(hip.x - 8 + sway * .9, g - 10);
        Add(hip.x - 15 - 6 * c + sway * 1.4, g - 15); Add(hip.x - 14 - 15 * c + sway * 1.5, g - 7);
        AddBody(.25, -12 - 9 * bl); AddBody(.6, -9 - 6 * bl); AddBody(.95, -6); AddBody(1.2, -4); AddBody(1.42, -3);
        Fill(new Rgb(112, 118, 102), Look.Cloak);
        for (int i = 0; i < 4; i++)
        {
            P a = Body(.8 - i * .17, -2 - i * 1.4 + c * 2), b = new P(a.x - 9 - i * 2 + sway * .5, a.y - 10);
            Line(a, b, new Rgb(72, 78, 68)); Line(new P(a.x + 1, a.y), new P(b.x + 1, b.y), new Rgb(150, 154, 134));
        }

        // 頭巾（長い庇がくちばし、結び紐が冠羽に見える）
        double hc = Math.Cos(tilt), hs = Math.Sin(tilt);
        P Q(double f, double u) => new P(hd.x + f * hc + u * hs, hd.y - f * hs + u * hc);
        void AddQ(double f, double u) { P q = Q(f, u); Add(q.x, q.y); }
        AddQ(-2, 6.4); AddQ(3, 5.6); AddQ(6, 3.2); AddQ(18, -.6); AddQ(6, -1.2); AddQ(4, -4); AddQ(1, -8); AddQ(-5, -7); AddQ(-6, 0); AddQ(-5, 4.5);
        Fill(new Rgb(198, 198, 180), Look.Hood);
        AddQ(18, -.6); AddQ(6, 2.4); AddQ(5, -1);
        Fill(new Rgb(118, 108, 80), Look.Flat);
        Limb(Q(2.4, .9), Q(3.8, .5), 1.2, .8, new Rgb(26, 30, 30));
        Rgb crest = new Rgb(52, 60, 60);
        Line(Q(-3, 5), Q(-15, 1.5 - sway * .4), crest); Line(Q(-3, 4.4), Q(-13, -1 - sway * .4), crest);

        // 手前の腕
        if (covered)
        {
            double q = Math.Max(p.draw, Clamp(p.jump / 20));
            Veil(sh, new P(Math.Min(elbowD.x, sh.x - 9) - q * 11, Math.Max(elbowD.y, sh.y - 3) + q * 5), new Rgb(120, 126, 108), 30 + q * 8, -6, p.open, sway, release);
        }
        else if (bare)
        {
            Wing(sh, elbowD, handD, new Rgb(120, 126, 108), true, p.open, sway);
            Limb(sh, elbowD, 2.9, 2.3, new Rgb(104, 110, 94)); Limb(elbowD, handD, 2.3, 1.8, new Rgb(98, 82, 60)); Limb(handD, handD, 2, 2, skin);
        }
        P e = Q(4, .4);
        Eye = At(e.x, e.y); BowHand = At(handB.x, handB.y);
    }

    void DrawBow(in Pose p, P handB, P handD)
    {
        if (p.drop > .02) return;   // 落ちる弓は、ゲームの武器の絵が受け持つ
        double ca = Math.Cos(p.ba), sa = Math.Sin(p.ba), pull = p.draw;
        P Bp(double s) { double n = -(s * s) * (9 + pull * 7) + 3 * (1 - s * s); return new P(handB.x + sa * s * 44 + ca * n, handB.y + ca * s * 44 - sa * n); }
        P q = Bp(-1);
        for (int i = -19; i <= 20; i++)
        {
            P r = Bp(i / 20.0); double w = Math.Abs(i) < 14 ? 1.35 : .8;
            Limb(q, r, w, w, Math.Abs(i) < 3 ? Grip : Bark); q = r;
        }
        P t0 = Bp(1), t1 = Bp(-1);
        if (p.draw > .03 || (p.dx > 18 && p.open > .6))
        {
            Rgb c = new Rgb(190, 200, 186);
            P s = p.draw > .03 ? handD : new P(Mix(t0.x, t1.x, .5), Mix(t0.y, t1.y, .5));
            Line(t0, s, c); Line(s, t1, c);
        }
        else Line(t0, t1, new Rgb(110, 120, 110));
        P f0 = Bp(.86), f1 = Bp(.84);
        Line(f0, new P(f0.x - 4, f0.y - 6), Plume); Line(f1, new P(f1.x - 3, f1.y - 6), Plume);
        for (int i = 0; i < Nodes.Length; i++)
        {
            if (p.light * 7 <= i + .5) continue;
            P n = Bp(Nodes[i]); P s = At(n.x, n.y); int x = Round(s.x), y = Round(s.y);
            Rgb rim = new Rgb(128, 196, 206);
            Put(x, y, new Rgb(232, 252, 250)); Put(x + 1, y, rim); Put(x - 1, y, rim); Put(x, y + 1, rim); Put(x, y - 1, rim);
        }
        if (p.draw > .15)
        {
            P n = Bp(0), e = new P(n.x + ca * 6, n.y - sa * 6);
            Line(handD, e, new Rgb(150, 222, 228)); Limb(e, e, 1.6, 1.6, new Rgb(214, 246, 246));
        }
    }

    // 腕を隠す翼：外套が腕に掛かって垂れる
    void Veil(P sh, P h, Rgb color, double len, double flare, double open, double sway, double release)
    {
        double v = Clamp(open * 1.4), L = len * (.35 + .65 * v), k = 1 - release * .36, d = flare > 0 ? 1 : -1;
        double tx = Mix(sh.x, h.x + flare, k), ty = Mix(sh.y, h.y, k) + 3;
        P M(double u) => new P(Mix(sh.x, tx, u), Mix(sh.y + 3, ty, u) + Math.Sin(u * Math.PI) * 4 * v);
        void AddM(double u) { P m = M(u); Add(m.x, m.y); }
        Add(sh.x, sh.y + 4); AddM(.3); AddM(.55); AddM(.8); AddM(1); Add(tx + d * 1.5, ty - 4);
        for (int i = 0; i < 6; i++)
        {
            double u = 1 - i / 6.0, drop = L * (1.12 - Math.Abs(u - .86) * .85), z = sway * (.4 + i * .12) - d * 3 * v;
            P a = M(u), b = M(u - .09);
            Add(a.x + z + d * 1.5, a.y - drop); Add(b.x + z * .5, b.y - drop * (u > .4 ? .52 : .8));
        }
        Add(sh.x + (flare > 0 ? 3 : -3), sh.y - L * .8);
        Fill(color, Look.Cloak);
        for (int i = 1; i < 5; i++)
        {
            P a = M(i / 5.0 + .05);
            Line(new P(a.x, a.y - L * .3), new P(a.x + sway * .4 - d * 2 * v, a.y - L * .78), color.Mul(.62));
        }
    }

    // 腕に掛かった外套（腕は隠さない。倒れる時）
    void Wing(P sh, P e, P h, Rgb color, bool back, double open, double sway)
    {
        if (open < .08) return;
        double L = 24 * open; P m = new P(Mix(e.x, h.x, .5), Mix(e.y, h.y, .5));
        Add(sh.x, sh.y + 2); Add(e.x, e.y + 2); Add(h.x, h.y + 2); Add(h.x + sway * .3, h.y - L * .45); Add(Mix(h.x, m.x, .5) + sway * .4, h.y - L * .3);
        Add(m.x + sway * .6, m.y - L * .95); Add(Mix(m.x, e.x, .5) + sway * .6, m.y - L * .75); Add(e.x + sway, e.y - L * 1.35);
        Add(Mix(e.x, sh.x, .6) + sway, e.y - L * 1.05); Add(sh.x - (back ? 8 : -2) + sway, sh.y - L * 1.5);
        Fill(color, Look.Cloak);
    }
}
