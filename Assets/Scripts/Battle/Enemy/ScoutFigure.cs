using System;

// ★ 2026-12-25 エルフの斥候。低く走るイタチに見える。長く垂れた頭巾の先が尾、口元の白い布が白いのど。武器は梢の短弓
//   Pose.light は、この体では頭巾の先のなびき（0＝垂れる、1＝後ろへまっすぐ）に使う
public class ScoutFigure : RingGuardFigure
{
    public override float ShadowWidth => 34f;
    protected override double Stride => 18;

    static readonly Pose Low = new Pose { hy = 18, lean = 1.02, head = -.3, nx = -7, fx = 8, bx = -4, by = -13, dx = -9, dy = -10, ba = -.95, light = .62 };
    static readonly Pose Up = new Pose { hy = 26, lean = .1, nx = -11, fx = 12, bx = 23, by = -1, dx = 18, dy = -1, open = 1, light = .5 };

    static Pose Bow(double q, double rest) { Pose p = Up; p.dx = 18 - 22 * q; p.dy = -1 + 2 * q; p.draw = q; p.lean -= .1 * q; return Turn(p, rest); }

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { yaw = .61, pose = Low };
        if (i.dead >= 0) { o.pose.hy = 9; o.pose.lean = 1.35; o.pose.head = .3; o.pose.drop = 1; o.pose.light = 0; o.sway = i.dead < .1 ? 3 : 0; return o; }
        Pose legs = Low; double u = -1;
        if (i.walking) u = Feet(i.distance, 10, 9, ref legs);
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; double r = i.sinceRelease, a = i.sinceAim;
            if (r < .1) { o.pose = Bow(0, rest); o.pose.dx -= 30; o.pose.lean = -.1; o.pose.ba -= .25; o.release = 1; }
            else if (r < .24) { o.pose = Bow(0, rest); o.pose.dx -= 26; o.pose.dy -= 6; o.pose.ba += .25; o.pose.light = .8; o.sway = 3; }
            else if (a < .08) { o.pose.hy = 14; o.pose.lean = .9; return o; }                                       // 急に止まって沈む
            else if (a < .16 && i.pull < .5) { o.pose = Bow(0, rest); o.pose.hy = 28; o.pose.light = 1; o.sway = -3; }
            else if (i.pull > .01) o.pose = Bow(Step(i.pull * 1.3), rest);
            else { o.pose = Bow(0, rest); o.pose.dx -= 20; o.pose.dy -= 8; }
            if (u >= 0) { o.pose.nx = legs.nx; o.pose.ny = legs.ny; o.pose.fx = legs.fx; o.pose.fy = legs.fy; }
            return o;
        }
        if (i.sinceLower < .1) { o.pose.hy = 21; o.pose.lean = .6; o.pose.light = .7; o.sway = 2; return o; }
        if (u >= 0)   // 低く走る：腕を後ろへ流し、頭巾の先が伸びる
        {
            o.pose = legs; o.pose.hy = u < .5 ? 20 : 17; o.pose.lean = u < .5 ? 1.02 : 1.1; o.pose.light = u < .5 ? 1 : .8; o.sway = u < .5 ? 2 : -2;
            return o;
        }
        double t = i.idle % 4.4;   // 止まって、首だけすばやく動かす
        if (t > 1.2 && t < 1.7) { o.pose.head = -.75; o.pose.lean = .86; }
        else if (t >= 1.7 && t < 2) { o.pose.head = -.6; o.pose.lean = .86; o.yaw = .4; }
        else if (t > 3.2 && t < 3.35) o.sway = 3;
        return o;
    }

    protected override double Weave(double lx, double ly, double l0, double r0, int y)   // 縦に裂けた布
    {
        int th = (int)Math.Floor((lx + ly * .15) / 3); double k = Hash(th, Math.Floor((ly + th * 5) / 11)), l = k > .74 ? 1.24 : k < .3 ? .76 : 1;
        return l0 < 2 ? l * 1.2 : r0 < 4 ? l * .72 : l;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Solve(p, 21, 8);
        double low = Clamp((p.lean - .2) / .7);
        handB.z = -3 - 5 * p.open; handD.z = Mix(5, 0, p.draw);
        Rgb coat = new Rgb(122, 90, 68), hood = new Rgb(140, 110, 82), cloth = new Rgb(76, 70, 64);
        bool front = p.open > .3;
        Leg(hipF, kneeF, footF, cloth, .66);
        if (!front) { P b = new P(Mix(hip.x, sh.x, .3) - 5, Mix(hip.y, sh.y, .3) + 6, -5); keep = true; Bow(p, b, b, -1.35 + (1 - low) * .7); keep = false; }
        Arm(shF, elbowB, handB, coat, .62);
        Leg(hipN, kneeN, footN, cloth, 1);
        // 上着：後ろの裾が裂けて垂れる
        double nx = Math.Cos(p.lean), ny = -Math.Sin(p.lean);
        P B(double u, double w, double z = 0) => new P(Mix(hip.x, sh.x, u) + nx * w, Mix(hip.y, sh.y, u) + ny * w, z);
        void AddB(double u, double w, double z) { P q = B(u, w, z); Add(q.x, q.y, q.z); }
        { P a = At(hip.x, hip.y), b = At(sh.x, sh.y); Anchor(sh, (b.x - a.x) / Math.Min(-6, b.y - a.y)); }
        double g = hip.y;
        AddB(1.12, 1, -4); AddB(1, 4.5, -6); AddB(.5, 5, -6); AddB(.05, 5.5, -5);
        Add(hip.x + 6 + sway * .2, g - 8, -4); Add(hip.x + 3, g - 5, 0); Add(hip.x + 1 + sway * .3, g - 10, 3); Add(hip.x - 3, g - 6, 6); Add(hip.x - 6 - low * 2 + sway * .4, g - 10, 6);
        Add(hip.x - 8 - low * 3, g - 5, 5); Add(hip.x - 11 - low * 6 + sway * .6, g - 7, 3); Add(hip.x - 8 - low * 3, g + 1, 2);
        AddB(.35, -5, 5); AddB(.8, -5, 6); AddB(1.05, -3, 5);
        Fill(coat, Look.Cloak);
        P w0 = B(.16, 5.5, -4), w1 = B(.16, -5, 5); Limb(w0, w1, 1, 1, new Rgb(82, 58, 42)); Limb(Mid(w0, w1, .45), Mid(w0, w1, .45), 1.4, 1.4, new Rgb(172, 136, 86));   // 帯
        // 肩の布
        AddB(1.2, 0, -3); AddB(1.02, 6, -5); AddB(.78, 6, 0); AddB(.7, 2, 6); AddB(.82, -5, 8); AddB(1.02, -6, 5); AddB(1.18, -3, 1); Fill(coat.Mul(1.16), Look.Cloak);
        if (front) { keep = true; Bow(p, handB, handD, p.ba); keep = false; Limb(handB, handB, 1.7, 1.7, Skin); }

        // 頭巾の先（尾）
        P a0 = Q(-3, 2.5, 1); double ang = Mix(-1.25, .06, p.light); P last = a0;
        for (int i = 1; i <= 9; i++)
        {
            double an = ang + Math.Sin(i * .75 + sway * .45) * (.16 + p.light * .2) + (i > 5 ? .25 : 0), len = 3.9;
            P n = new P(last.x - Math.Cos(an) * len, last.y + Math.Sin(an) * len, 1); n.y = Math.Max(n.y, 2);
            double w = i < 6 ? 2.6 - i * .2 : 2.2 - (i - 6) * .4; Limb(last, n, w, w - .15, i == 6 ? new Rgb(92, 66, 46) : hood.Mul(i % 2 == 0 ? .94 : .82)); last = n;
        }
        Line(last, new P(last.x - 2.5, last.y - 2, 1), hood.Mul(.7));
        // 頭巾
        AddQ(-3, 6, 0); AddQ(2, 6.4, -2); AddQ(6.4, 3.4, -3.4); AddQ(7, .6, -2.6); AddQ(4, -4.6, -3); AddQ(0, -5, 3); AddQ(-4, -4, 4); AddQ(-6, 0, 4); AddQ(-5.4, 4, 2); Fill(hood, Look.Hood);
        AddQ(-3, 5.8, 0); AddQ(2, 6, -1.6); AddQ(4, 4.4, 0); AddQ(-3, 4, 2.6); Fill(hood.Mul(1.22), Look.Flat);
        AddQ(6.6, 2, -2.8); AddQ(6.8, -1.8, -2.4); AddQ(3, -3.2, 2.4); AddQ(3.4, .8, 3); Fill(new Rgb(46, 38, 36), Look.Flat);   // 顔は影の中
        // 口元の白い布（魔物化した時に元の色で残すと、笑った歯に見えるので残さない。印の結び布だけ残す）
        AddQ(7.8, -1.4, -2.2); AddQ(6.2, -5, -2); AddQ(1, -6.6, 2.4); AddQ(-1.4, -4.4, 4.4); AddQ(3, -2, 3.4); Fill(new Rgb(196, 184, 160), Look.Flat); Line(Q(6.6, -2.6, -.4), Q(0, -4.2, 4), new Rgb(150, 136, 112)); Line(Q(5, -4.8, .6), Q(0, -5.6, 3.6), new Rgb(150, 136, 112)); Line(Q(7.4, -1.6, -1.6), Q(3, -2.2, 3.2), Strip);
        Knot(Q(1, -5.4, 3.6), 6, sway);
        Set(Q(4, .8, 2.4), Q(6.4, 1, -2.2));
        Arm(shN, elbowD, handD, coat, 1);
    }

    // 梢の短弓：白い枝が何度も曲がり、苔と小さな葉が付いている
    void Bow(in Pose p, P h, P d, double ba)
    {
        if (p.drop > .02) return;
        double ca = Math.Cos(ba), sa = Math.Sin(ba), pull = p.draw; const double L = 25;
        P Bp(double s) { double n = -(s * s) * (5 + pull * 6) + 2 * (1 - s * s) + Math.Sin(s * 9) * 1.3; return new P(h.x + sa * s * L + ca * n, h.y + ca * s * L - sa * n, h.z); }
        P q = Bp(-1); Rgb white = new Rgb(206, 192, 170), moss = new Rgb(104, 112, 58);
        for (int i = -13; i <= 14; i++) { P r = Bp(i / 14.0); int a = Math.Abs(i); double w = a < 10 ? 1.35 : .9; Limb(q, r, w, w, a < 3 || a == 8 ? moss : white); q = r; }
        foreach (double s in new[] { -.95, -.6, .55, .8, 1 }) { P l = Bp(s); P e = new P(l.x + 2.4 * ca, l.y + 2, l.z); Line(l, e, new Rgb(126, 134, 66)); Limb(e, e, .9, .9, new Rgb(142, 148, 74)); }
        P t0 = Bp(1), t1 = Bp(-1); Rgb str = new Rgb(150, 128, 100);
        if (pull > .03) { Line(t0, d, str); Line(d, t1, str); P n = Bp(0), e = new P(n.x + ca * 5, n.y - sa * 5, n.z); Line(d, e, new Rgb(206, 178, 126)); Limb(e, e, 1.2, 1.2, new Rgb(206, 212, 208)); }
        else Line(t0, t1, str);
    }
}
