using System;

// ★ 2026-12-25 エルフの槍衛士。立っている葦の束に見える。背負って肩から立てた葦と高い襟。粗末な槍は束の 1 本に見える
//   Pose.open は、この体では葦の束の開き（0＝閉じた束、1＝割れて槍が出る）、Pose.draw は槍の突き出し（0〜1）
public class ReedSpearFigure : RingGuardFigure
{
    public override float ShadowWidth => 34f;
    protected override double Stride => 12;

    static readonly Pose Still = new Pose { hy = 31, nx = -4, fx = 4, bx = 6, by = -9, dx = -2, dy = -14, ba = 0 };
    static readonly Pose Guard = new Pose { hy = 26, lean = .3, nx = -13, fx = 13, open = 1 };

    // 槍を構える。push：-.4（引く）〜 1（突き切る）
    static Pose Spear(double push, double rest)
    {
        Pose p = Guard; double c = Math.Cos(rest), s = Math.Sin(rest), at = 8 + push * 11;
        p.bx = c * (at + 8); p.by = -5 - s * (at + 8); p.dx = c * (at - 9); p.dy = -5 - s * (at - 9);
        p.ba = rest; p.draw = push; p.lean = .22 + Math.Max(0, push) * .24; p.hy = 26 - Math.Max(0, push) * 2; return p;
    }

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { yaw = .61, pose = Still };
        if (i.dead >= 0) { o.pose.hy = 14; o.pose.lean = .5; o.pose.nx = -10; o.pose.fx = 5; o.pose.open = .7; o.pose.drop = 1; o.pose.head = .5; o.sway = i.dead < .1 ? 3 : 0; return o; }
        Pose legs = Still; double u = -1;
        if (i.walking) u = Feet(i.distance, 7, 5, ref legs);
        if (i.melee)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; double r = i.sinceStrike;
            if (r < .1) { o.pose = Spear(1, rest); o.sway = -3; o.speed = Snap; }                                   // 一気に突く
            else if (r < .2) { o.pose = Spear(.6, rest); o.speed = Normal; }
            else if (i.sinceAim < .06 && r > 1) { o.pose.open = .5; o.pose.hy = 28; o.sway = 3; o.speed = Quick; }    // 束がざわっと割れる
            else { o.pose = Spear(-.4, rest); o.sway = 1; o.speed = Normal + 6; }
            return o;
        }
        if (i.sinceLower < .12) { o.pose = Spear(0, .3); o.pose.open = .5; o.pose.hy = 28; o.sway = 2; o.speed = Normal; return o; }
        if (u >= 0) { o.pose = legs; o.pose.hy = 30.5 + .5 * Math.Sin(u * Math.PI); o.pose.lean = .085 - .035 * Math.Sin(u * 2 * Math.PI); o.sway = 2 * Math.Cos(i.distance / Stride * Math.PI); o.speed = Quick; return o; }
        o.speed = Slow + 3;
        double t = i.idle % 5;   // ほとんど動かない。時々、風に吹かれたように揺れて、ぴたりと止まる
        if (t > 2 && t < 2.8) o.sway = ((int)((t - 2) / .2) & 1) == 0 ? 2 : -1;
        return o;
    }

    protected override double Weave(double lx, double ly, double l0, double r0, int y)   // 1 本ずつの葦
    {
        int th = (int)Math.Floor((lx + ly * .03) / 2); double k = Hash(th, 3), l = k > .74 ? 1.3 : k > .5 ? 1 : k > .24 ? .76 : .55;
        double seg = ly + Hash(th, 7) * 14; if (((int)Math.Floor(seg) % 14 + 14) % 14 == 0) l *= .62;   // 葦の節
        return l0 < 3 ? l * 1.15 : r0 < 5 ? l * .74 : l;
    }

    static readonly Rgb Reed = new Rgb(116, 114, 80), ReedLight = new Rgb(158, 150, 108), ReedDark = new Rgb(72, 74, 54), Rope = new Rgb(150, 116, 78);

    void Stem(double f, double z, double h0, double h1, double fan, double sway, double open, Rgb c, bool cattail)
    {
        P a = new P(f, h0, z), m = new P(f + fan * .35 * (1 + open), Mix(h0, h1, .6), z * 1.05), b = new P(f + fan * (1 + open * .9) + sway * .8, h1 - open * Math.Abs(fan) * .5, z * 1.2);
        Line(a, m, c); Line(m, b, c);
        if (cattail) { P t = new P(b.x + fan * .12, b.y + 6, b.z); Limb(b, t, 1.5, 1.4, new Rgb(142, 82, 48)); Line(t, new P(t.x, t.y + 3, t.z), ReedLight); }
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Solve(p, 20, 8); double o = p.open;
        handB.z = -2; handD.z = 5; Muzzle = At(sh.x + 6, sh.y, 0);
        Rgb cloth = new Rgb(78, 72, 62);
        // 後ろの葦（頭の上まで）
        for (int i = 0; i < 19; i++) { double z = (i % 5 - 2) * 3.2, f = sh.x - 4 - (i % 3) * 2, fan = (Hash(i, 1) - .5) * 15; Stem(f, z, sh.y - 6, sh.y + 20 + Hash(i, 2) * 10, fan, sway, o, i % 3 == 0 ? ReedLight : i % 3 == 1 ? Reed : ReedDark, i == 4 || i == 8); }
        if (o < .3) { keep = true; SpearAt(new P(hip.x + 5, hip.y - 4, -8), 0, 26, p.drop); keep = false; }
        Leg(hipF, kneeF, footF, cloth, .66); Leg(hipN, kneeN, footN, cloth, 1);
        if (o >= .3) Arm(shF, elbowB, handB, Reed, .66);

        // 葦の胴：肩からすねまで
        double nx = Math.Cos(p.lean), ny = -Math.Sin(p.lean), hem = Math.Max(5, hip.y - 25), sp = 3 * o;
        P B(double u, double w, double z = 0) => new P(Mix(hip.x, sh.x, u) + nx * w, Mix(hip.y, sh.y, u) + ny * w, z);
        void AddB(double u, double w, double z) { P q = B(u, w, z); Add(q.x, q.y, q.z); }
        { P a = At(hip.x, hip.y), b = At(sh.x, sh.y); Anchor(sh, (b.x - a.x) / Math.Min(-6, b.y - a.y)); }
        AddB(1.3, 3, -5); AddB(1.1, 7, -8); AddB(.5, 8, -9); AddB(0, 10 + sp, -10);
        for (int i = 0; i < 9; i++)
        {
            double k = i / 8.0, f = Mix(hip.x + 11 + sp, hip.x - 13 - sp * 2, k), z = Mix(-9, 8, Math.Sin(k * Math.PI * .7)); double jag = hem + Hash(i, 4) * 5 + o * 3;
            Add(f + sway * .4, jag, z); if (i < 8) Add(f - 1.2 + sway * .2, jag + 6, z);
        }
        AddB(0, -11 - sp, 7); AddB(.6, -8, 8); AddB(1.1, -6, 8); AddB(1.32, -3, 4);
        Fill(Reed, Look.Cloak);
        // 前に垂れる葦を 1 本ずつ重ねて、束の厚みを出す
        for (int i = 0; i < 16; i++) { double z = Mix(-9, 8, i / 15.0), f = 8 - Math.Max(0, i - 9) * 2.6 + o * 2, top = Mix(hip.y, sh.y, .2 + Hash(i, 11) * .5); Line(new P(f + p.lean * 6, top, z), new P(f + 2 + sway * .4 + (Hash(i, 12) - .5) * (3 + o * 7), hem - 1 + Hash(i, 13) * 7, z * 1.1), i % 3 == 0 ? ReedLight : i % 3 == 1 ? ReedDark : Reed.Mul(1.12)); }
        // 縄
        for (int i = 0; i < 2; i++) { P a = B(.92 - i * .2, 7.5, -8), m = B(.86 - i * .2, 4, 3), b = B(.92 - i * .18, -7, 8); Line(a, m, Rope); Line(m, b, Rope); Line(new P(a.x, a.y - 1, a.z), new P(m.x, m.y - 1, m.z), Rope.Mul(.62)); Line(new P(m.x, m.y - 1, m.z), new P(b.x, b.y - 1, b.z), Rope.Mul(.62)); }
        // 頭巾（襟に半分沈む）
        Rgb hood = new Rgb(108, 106, 78);
        AddQ(-3, 7, 0); AddQ(2, 6.6, -2); AddQ(6.6, 3.2, -3.6); AddQ(6.6, -2, -3); AddQ(3, -5, -3); AddQ(-3, -5, 4); AddQ(-6, 0, 4); AddQ(-5.4, 4.6, 2.4); Fill(hood, Look.Hood);
        AddQ(-3, 6.6, 0); AddQ(2, 6.2, -1.6); AddQ(4, 4.4, 0); AddQ(-3, 4.4, 2.6); Fill(hood.Mul(1.25), Look.Flat);
        AddQ(6.4, 1.6, -3); AddQ(6.4, -3, -2.6); AddQ(2.6, -4, 2.6); AddQ(3.4, .6, 3); Fill(new Rgb(40, 40, 34), Look.Flat);
        Set(Q(3.6, .4, 2.6), Q(6, .7, -2.4));
        // 高い襟：前の葦が口元まで
        for (int i = 0; i < 11; i++) { double z = Mix(-8, 8, i / 10.0), f = 7.5 - Math.Abs(z) * .25 - (i > 7 ? (i - 7) * 2.4 : 0); P a = B(.8, f, z), b = B(1.26 + Hash(i, 6) * .16, f + 1 + o * 2, z * (1.05 + o * .3)); Limb(a, b, .9, .7, i % 3 == 0 ? ReedLight : i % 3 == 1 ? Reed : Reed.Mul(.82)); }
        Knot(B(.86, 5, 4), 13, sway);
        if (o >= .3)
        {
            keep = true; SpearAt(new P(Mix(handB.x, handD.x, .5), Mix(handB.y, handD.y, .5), 3), Math.PI / 2 + p.ba, 27, p.drop); keep = false;
            Limb(handB, handB, 1.7, 1.7, Skin); Arm(shN, elbowD, handD, Reed, 1);
            for (int i = 0; i < 5; i++) { P a = B(1.05, -1 - i * 1.4, 7); Line(a, new P(a.x - 1 + i - 2 + sway * .4, a.y - 9 - Hash(i, 8) * 4, 8.5), i % 2 == 0 ? ReedLight : ReedDark); }   // 肩に掛かる葦
        }
    }

    // 粗末な槍。an：0＝上向き、π/2＝前向き
    void SpearAt(P c, double an, double L, double drop)
    {
        if (drop > .02) return;
        double f = Math.Sin(an), u = Math.Cos(an); P S(double s) => new P(c.x + f * s, c.y + u * s, c.z);
        Limb(S(-L), S(L), 1.2, 1.2, new Rgb(146, 108, 70)); for (int i = -3; i < 4; i++) { P m = S(i * 7); Limb(m, m, 1.25, 1.25, new Rgb(112, 80, 52)); }
        Limb(S(L), S(L + 3), 1.8, 2.2, new Rgb(168, 146, 112)); Limb(S(L + 3), S(L + 10), 2.3, .5, new Rgb(196, 186, 164));
        P k = S(L - 1); Limb(k, k, 1.7, 1.7, Rope); Line(k, new P(k.x - 2, k.y - 7, k.z), Strip); Line(new P(k.x - .8, k.y, k.z), new P(k.x - 3.4, k.y - 5, k.z), StripDark);
    }
}
