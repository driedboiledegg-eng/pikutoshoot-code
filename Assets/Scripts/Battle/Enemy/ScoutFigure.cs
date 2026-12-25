using System;

// ★ 2026-12-25 エルフの斥候。低く走るイタチに見える。武器は梢の短弓
//   ・立ち上がらない（撃つ時も中腰のまま。立つと人にしか見えない。開発者「斥候だけ人間っぽすぎる」）
//   ・背から足元まで覆う、ほぐした樹皮の外套。手足は中に隠れ、見えるのは足先と、撃つ時の弓を持つ手だけ
//   ・長い首と小さく尖った頭巾、のどの白い布、尾に見える頭巾の先
//   Pose.light は、この体では尾のなびき（0＝垂れる、1＝後ろへまっすぐ）、Pose.open は前へ割れた外套（撃つ時）
public class ScoutFigure : RingGuardFigure
{
    public override float ShadowWidth => 40f;
    protected override double Stride => 18;

    static readonly Pose Low = new Pose { hy = 15, lean = 1.12, nx = -6, fx = 7, bx = 4, by = -10, dx = -4, dy = -10, light = .35 };
    static readonly Pose Aimed = new Pose { hy = 13, lean = .92, nx = -9, fx = 9, head = -.62, bx = 21, by = -3, dx = 16, dy = -3, open = 1, light = .7 };

    static Pose Bow(double q, double rest) { Pose p = Aimed; p.dx = 16 - 16 * q; p.draw = q; p.hy -= q > .6 ? 1 : 0; p = Turn(p, rest * .75); p.head = Aimed.head; return p; }   // 首は上げたまま（腕が顔に重ならない）

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { yaw = .5, pose = Low };
        if (i.dead >= 0) { o.pose.hy = 8; o.pose.lean = 1.4; o.pose.head = -.5; o.pose.drop = 1; o.pose.light = 0; o.sway = i.dead < .1 ? 3 : 0; return o; }
        Pose legs = Low; double u = -1;
        if (i.walking) u = Feet(i.distance, 9, 6, ref legs);
        if (i.aiming)
        {
            double r = i.sinceRelease, a = i.sinceAim;
            Aim(i.want, out double yaw, out double rest);
            if (r < .09) { o.pose = Bow(0, rest); o.pose.dx -= 14; o.pose.hy = 15; o.pose.head = -.45; o.pose.light = 1; o.release = 1; o.sway = 3; o.speed = Snap; }
            else if (r < .5) { o.pose = Bow(0, rest); o.pose.dx -= 12; o.pose.light = .8; o.speed = Slow + 2; }
            else if (a < .08) { o.pose.hy = 12; o.pose.lean = 1.25; o.pose.light = .9; o.speed = Quick; return o; }      // 急に止まって伏せる
            else if (i.pull > .01) { o.pose = Bow(Ease(i.pull * 1.25), rest); o.sway = a < .2 ? -3 : 0; o.speed = Normal + 6; }   // 外套の前から弓が出る
            else { o.pose = Bow(0, rest); o.pose.dx -= 12; o.speed = Slow; }
            if (u >= 0) { o.pose.nx = legs.nx; o.pose.ny = legs.ny; o.pose.fx = legs.fx; o.pose.fy = legs.fy; }
            return o;
        }
        if (i.sinceLower < .3 && u < 0) { o.pose.hy = 14; o.pose.light = .6; o.sway = i.sinceLower < .1 ? 2 : 0; o.speed = Slow + 5; return o; }
        if (u >= 0)   // 背を丸める・伸びる、をくり返して走る
        {
            double k = Math.Sin(u * 2 * Math.PI); o.pose = legs; o.pose.hy = 15 + 2 * k; o.pose.lean = 1.16 - .14 * k; o.pose.head = .1 * k; o.pose.light = .87 - .12 * k; o.sway = 2 * k; o.speed = Quick;
            return o;
        }
        o.speed = i.idle % 4.4 is > 1.2 and < 1.4 ? Quick : Slow + 3;
        double t = i.idle % 4.4;   // 首だけすばやく伸ばして、あたりを見る
        if (t > 1.2 && t < 1.9) { o.pose.head = -.5; o.pose.lean = .98; }
        else if (t >= 1.9 && t < 2.2) { o.pose.head = -.4; o.pose.lean = .98; o.yaw = .3; }
        else if (t > 3.2 && t < 3.35) { o.sway = 3; o.pose.light = .55; }
        return o;
    }

    protected override double Weave(double lx, double ly, double l0, double r0, int y)   // ほぐした樹皮：斜め後ろへ流れる毛並み
    {
        int th = (int)Math.Floor((lx - ly * .55) / 2); double k = Hash(th, Math.Floor((ly + th * 5) / 7)), l = k > .76 ? 1.26 : k < .28 ? .74 : 1;
        return l0 < 2 ? l * 1.15 : r0 < 3 ? l * .76 : l;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Solve(p, 21, 8);
        // 首：肩から前へ長く伸ばす。head が負なら首を上げる
        double up = .42 - p.head * .9; tilt = .1 + p.head * .5; hd = new P(sh.x + Math.Cos(up) * 12, sh.y + Math.Sin(up) * 12 - 1);
        handB.z = -8; handD.z = -2;
        Muzzle = p.open < .3 ? At(sh.x + 6, sh.y, 0) : At(handB.x + Math.Cos(p.ba) * 7, handB.y - Math.Sin(p.ba) * 7, handB.z);
        Rgb fur = new Rgb(134, 98, 70), hood = new Rgb(148, 112, 80), white = new Rgb(204, 194, 170);
        for (int k = 0; k < 2; k++) { P f = k == 0 ? footF : footN; Rgb c = Shoe.Mul(k == 0 ? .6 : 1); Limb(Mid(k == 0 ? kneeF : kneeN, f, .6), f, 2, 1.7, Wraps.Mul(k == 0 ? .5 : .75)); Limb(f, new P(f.x + 5, f.y - .3, f.z), 2, 1.5, c); }

        // 尾（頭巾の先を背に沿わせて、後ろへ長く垂らす）
        double ang = Mix(-.95, .12, p.light); P last = new P(hip.x - 7, hip.y + 4, 0);
        for (int i = 1; i <= 10; i++)
        {
            double an = ang + Math.Sin(i * .7 + sway * .45) * (.14 + p.light * .16) + (i > 5 ? .22 : 0);
            P n = new P(last.x - Math.Cos(an) * 3.4, last.y + Math.Sin(an) * 3.4, 0); n.y = Math.Max(n.y, 2);
            double w = i < 3 ? 2.2 + i * .3 : i < 7 ? 3 : 3 - (i - 6) * .6; Limb(last, n, w, w, i > 8 ? new Rgb(74, 54, 44) : hood.Mul(i % 2 == 0 ? .94 : .8)); last = n;
        }
        if (p.open < .3 && p.drop < .02) { P b = new P(Mix(hip.x, sh.x, .35), Mix(hip.y, sh.y, .35) + 7.5, -4); keep = true; Bow(p, b, b, -Math.PI / 2 + .18); keep = false; }

        // 外套：丸めた背から足元まで
        { P a = At(hip.x, hip.y), b = At(sh.x, sh.y); Anchor(sh, (b.x - a.x) / Math.Min(-6, b.y - a.y)); }
        double hem = p.drop > .5 ? 1.5 : 5; const int N = 11;
        Add(sh.x + 5, sh.y + 3, -3); Add(sh.x + 6, sh.y - 4, -6);
        for (int i = 0; i <= N; i++) { double k = i / (double)N, f = Mix(sh.x + 4 - p.open * 2, hip.x - 11, k), z = Mix(-7, 8, Math.Sin(k * Math.PI * .75)); Add(f - (i % 2) * 1.5 + sway * .5, Mix(sh.y - 13, hem, Math.Min(1, k * 2.2)) * (i % 2 == 0 ? 1 : 1.0) + (i % 2) * 3.4 + Hash(i, 2) * 1.4, z); }
        Add(hip.x - 10, hip.y + 1, 4); Add(hip.x - 6, hip.y + 7, 1); Add(Mix(hip.x, sh.x, .35), Mix(hip.y, sh.y, .35) + 9.5, 0); Add(Mix(hip.x, sh.x, .75), Mix(hip.y, sh.y, .75) + 7, 0);
        Fill(fur, Look.Cloak);
        // 背の明るい毛並み
        for (int i = 0; i < 9; i++) { double k = i / 8.0; P a = new P(Mix(sh.x, hip.x - 6, k), Mix(sh.y + 4, hip.y + 5, k) + Math.Sin(k * Math.PI) * 3, 3); Line(a, new P(a.x - 4, a.y - 3 + sway * .2, 5), i % 2 == 0 ? fur.Mul(1.34) : fur.Mul(.62)); }

        // 首と、のどの白い布
        Limb(new P(sh.x - 1, sh.y - 1, 0), hd, 6, 4.4, hood.Mul(.92));
        Limb(new P(sh.x + 4, sh.y - 4.5, 1), new P(hd.x + 1, hd.y - 3.6, 1), 2.6, 2, white); Line(new P(sh.x + 4, sh.y - 6.6, 2), new P(hd.x, hd.y - 5, 2), white.Mul(.72));
        // 頭：小さく、前へ尖る
        AddQ(-4, 3.6, 0); AddQ(0, 4.8, -1); AddQ(4, 3.6, -2); AddQ(9.6, -.6, -1.4); AddQ(9.4, -2.2, -.4); AddQ(4, -3.8, 1); AddQ(-1, -4.2, 3); AddQ(-5, -1, 3); Fill(hood, Look.Hood);
        AddQ(-3, 3.8, 0); AddQ(1, 4.6, -.8); AddQ(4, 3.2, -.6); AddQ(0, 2.6, 2); Fill(hood.Mul(1.22), Look.Flat);
        AddQ(9, -1.4, -.6); AddQ(4, -1.6, 2.4); AddQ(-1, -2.8, 3.4); AddQ(3, -4.4, 1.6); AddQ(8, -2.8, 0); Fill(white, Look.Flat);
        P e = Q(3.4, .8, 2.6), e2 = Q(5.4, 1, -2.4); Limb(Q(1.6, .8, 2.8), Q(5.4, .2, 1.8), 1.2, 1, Dark); Limb(Q(9.6, -1.2, -.8), Q(9.6, -1.2, -.8), .9, .9, Dark);   // 目の影・鼻先に見える結び目
        Set(e, e2);
        Knot(new P(sh.x + 3, sh.y - 3, 4), 6, sway);

        if (p.open > .3)   // 外套の前から、弓と手首だけが出る
        {
            Limb(Mid(sh, handB, .35), handB, 2.4, 1.8, fur.Mul(.6)); keep = true; Bow(p, handB, handD, p.ba); keep = false; Limb(handB, handB, 1.6, 1.6, Wraps);
            Limb(new P(sh.x - 2, sh.y - 5, 6), handD, 3, 1.8, fur.Mul(.82)); Limb(handD, handD, 1.5, 1.5, Wraps);
        }
    }

    // 梢の短弓：白い枝が何度も曲がり、苔と小さな葉が付いている
    void Bow(in Pose p, P h, P d, double ba)
    {
        if (p.drop > .02) return;
        double ca = Math.Cos(ba), sa = Math.Sin(ba), pull = p.draw; const double L = 19;
        P Bp(double s) { double n = -(s * s) * (5 + pull * 6) + 2 * (1 - s * s) + Math.Sin(s * 9) * 1.3; return new P(h.x + sa * s * L + ca * n, h.y + ca * s * L - sa * n, h.z); }
        P q = Bp(-1); Rgb white = new Rgb(206, 192, 170), moss = new Rgb(104, 112, 58);
        for (int i = -13; i <= 14; i++) { P r = Bp(i / 14.0); int a = Math.Abs(i); double w = a < 10 ? 1.35 : .9; Limb(q, r, w, w, a < 3 || a == 8 ? moss : white); q = r; }
        foreach (double s in new[] { -.95, -.6, .55, .8, 1 }) { P l = Bp(s); P e = new P(l.x + 2.4 * ca, l.y + 2, l.z); Line(l, e, new Rgb(126, 134, 66)); Limb(e, e, .9, .9, new Rgb(142, 148, 74)); }
        P t0 = Bp(1), t1 = Bp(-1); Rgb str = new Rgb(150, 128, 100);
        if (pull > .03) { Line(t0, d, str); Line(d, t1, str); P n = Bp(0), e = new P(n.x + ca * 5, n.y - sa * 5, n.z); Line(d, e, new Rgb(206, 178, 126)); Limb(e, e, 1.2, 1.2, new Rgb(206, 212, 208)); }
        else Line(t0, t1, str);
    }
}
