using System;

// ★ 2026-12-25 エルフの見習い術士。キノコに見える。広い樹皮の笠と、手足が隠れる大きすぎる衣。武器は宿木の杖
//   Pose.light は、この体では笠の下の光（0〜1）、Pose.draw は杖を掲げる高さ（0〜1）
public class MushroomMageFigure : RingGuardFigure
{
    public override float ShadowWidth => 32f;
    protected override double Stride => 9;

    static readonly Pose Quiet = new Pose { hy = 19, head = .16, nx = -3, fx = 3, bx = 4, by = -9, dx = -3, dy = -10 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { yaw = .61, pose = Quiet };
        if (i.dead >= 0) { o.pose.hy = 8; o.pose.lean = .5; o.pose.head = .5; o.pose.drop = 1; o.sway = i.dead < .1 ? 3 : 0; return o; }   // 笠をかぶったまま、しぼむように座り込む
        Pose legs = Quiet; double u = -1;
        if (i.walking) u = Feet(i.distance, 5, 3, ref legs);
        if (i.aiming)
        {
            double r = i.sinceRelease;
            o.yaw = .7; o.pose.nx = -6; o.pose.fx = 7; o.pose.open = 1;
            if (r < .12) { o.pose.hy = 18; o.pose.lean = .3; o.pose.head = -.2; o.pose.draw = .3; o.pose.ba = 1; o.pose.light = 1; o.sway = -3; o.speed = Snap; }         // 杖を一気に振り下ろす
            else if (r < .3) { o.pose.hy = 17; o.pose.lean = .22; o.pose.head = .2; o.pose.draw = .2; o.pose.ba = .8; o.pose.light = .4; o.speed = Slow + 5; }
            else if (r < .5) { o.pose.draw = .1; o.pose.ba = .3; o.speed = Slow; }
            else if (i.pull < .12) { o.pose.draw = .3; o.pose.head = .28; o.pose.light = .2; o.speed = Slow + 5; }                                                    // うつむいて念じ始める
            else { double q = Ease(i.pull * 1.25); o.pose.hy = 20 + q; o.pose.lean = -.08 * q; o.pose.head = .1 - .62 * q; o.pose.draw = .55 + .45 * q; o.pose.light = .4 + .6 * q; o.sway = 2 * (1 - q); }
            if (u >= 0) { o.pose.nx = legs.nx; o.pose.ny = legs.ny; o.pose.fx = legs.fx; o.pose.fy = legs.fy; }
            return o;
        }
        if (u >= 0) { double side = Math.Cos(i.distance / Stride * Math.PI); o.pose = legs; o.pose.hy = 18.5 + 1.5 * Math.Sin(u * Math.PI); o.pose.head = .15 - .05 * Math.Sin(u * 2 * Math.PI); o.yaw = .61 + .09 * side; o.sway = 2 * side; o.speed = Quick; return o; }
        o.speed = Slow;
        double t = i.idle % 4.8;   // 笠の縁を少し上げて、のぞく
        if (t > 1.5 && t < 2.1) o.pose.head = -.06; else if (t > 3.6 && t < 3.8) { o.pose.hy = 18; o.sway = 1; }
        return o;
    }

    protected override double Weave(double lx, double ly, double l0, double r0, int y)   // 大きなひだ
    {
        int th = (int)Math.Floor((lx + Math.Sin(ly * .22) * 1.4) / 3.2); double k = Hash(th, Math.Floor((ly + th * 6) / 13)), l = k > .72 ? 1.2 : k < .3 ? .76 : 1;
        if (y > wetY + Hash(th, 3) * 4) l *= .62;
        return l0 < 2 ? l * 1.15 : r0 < 4 ? l * .74 : l;
    }
    double wetY = 9999;

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Solve(p, 15, 6);
        Rgb robe = new Rgb(178, 156, 126), bark = new Rgb(132, 96, 70), moss = new Rgb(112, 126, 68), glow = new Rgb(196, 226, 178);
        // 杖を持つ手（奥）：ふだんは体の後ろに立て、念じる時は前へ掲げる
        P hand = new P(sh.x + Mix(-7, 13, Math.Min(1, p.draw * 1.6)), sh.y + Mix(-6, 8, p.draw), Mix(-5, -6, p.open));
        double an = p.ba + Mix(-.06, .14, p.open);
        Muzzle = At(hand.x + Math.Sin(an) * 22, hand.y + Math.Cos(an) * 22, hand.z);   // 杖の渦の真ん中
        if (p.draw < .05) Staff(hand, an, p);
        for (int k = 0; k < 2; k++) { P f = k == 0 ? footF : footN; Limb(f, new P(f.x + 5, f.y - .3, f.z), 2, 1.6, Shoe.Mul(k == 0 ? .66 : 1)); }
        // 衣：地面近くまでの広い裾
        double nx = Math.Cos(p.lean), ny = -Math.Sin(p.lean), hem = 3.5, w = 1 + p.open * .22;
        Anchor(new P(hip.x, hip.y));
        wetY = At(hip.x, 8, 4).y;
        if (p.draw >= .05) { P e = Mid(shF, hand, .55); Add(shF.x, shF.y + 2, -4); Add(hand.x, hand.y + 2, hand.z); Add(hand.x + 1, hand.y - 3, hand.z); Add(e.x + 2, e.y - 10, -6); Add(e.x - 1, e.y - 7, -6); Add(shF.x + 2, shF.y - 10, -5); Fill(robe.Mul(.74), Look.Cloak); }
        Add(sh.x + 3, sh.y + 4, -4); Add(sh.x + 6, sh.y - 3, -6); Add(hip.x + 8 * w, hip.y, -8);
        for (int i = 0; i < 8; i++) { double k = i / 7.0, f = Mix(hip.x + 11 * w, hip.x - 12 * w, k), z = Mix(-8, 8, Math.Sin(k * Math.PI * .72)); Add(f + sway * .5, hem + (i % 2) * 2.6 + Hash(i, 2) * 1.5, z); }
        Add(hip.x - 9 * w, hip.y, 7); Add(sh.x - 6, sh.y - 3, 7); Add(sh.x - 3, sh.y + 4, 4); Fill(robe, Look.Cloak);
        // 重ねた上の衣と手前の袖
        Add(sh.x + 3, sh.y + 4, -3); Add(sh.x + 6, sh.y - 2, -5); Add(hip.x + 8 * w + sway * .2, hip.y - 1, -6); Add(hip.x + 3, hip.y - 5, 1); Add(hip.x - 2 + sway * .3, hip.y - 1, 6); Add(hip.x - 7 * w + sway * .4, hip.y - 6, 7); Add(hip.x - 10 * w, hip.y, 5); Add(sh.x - 6, sh.y, 6); Add(sh.x - 3, sh.y + 4, 4);
        Fill(robe.Mul(1.1), Look.Cloak);
        P s1 = new P(sh.x - 2, sh.y, 7), s2 = new P(sh.x + 2 + p.open * 5, sh.y - 11 + p.open * 3, 9); Add(s1.x + 2, s1.y + 2, 5); Add(s2.x + 3, s2.y + 2, 9); Add(s2.x + 3 + sway * .3, s2.y - 6, 9); Add(s2.x - 4 + sway * .4, s2.y - 8, 9); Add(s1.x - 4, s1.y - 2, 7); Fill(robe.Mul(.94), Look.Cloak);
        keep = true; P cl = new P(sh.x + 5.5, sh.y - 3, 0);   // 大きすぎる葉の留め具
        for (int i = -3; i <= 3; i++) { double v = (3.4 - Math.Abs(i)) * .95; Line(new P(cl.x, cl.y - i, -v), new P(cl.x, cl.y - i, v), i == 0 ? new Rgb(196, 214, 140) : new Rgb(132, 158, 78)); }
        keep = false;

        // 顔の影と、念じている時の光
        P fc = Q(1, 0, 0); Limb(fc, Q(1.5, 3, 0), 5.4, 5.6, Dark);
        if (p.light > .1) { keep = true; P g = Q(4.4, 2.6, 0); Limb(g, g, 1.6 + p.light * 1.8, 1.6 + p.light * 1.8, glow.Mul(.62)); if (p.light > .5) Limb(g, g, 1.5, 1.5, glow); keep = false; }
        Set(Q(4.4, .4, 2.8), Q(5.6, .5, -2));

        // 笠：段に重ねた樹皮と苔
        void Ring(double u, double r, double drop, Rgb c) { for (int i = 0; i < 20; i++) { double a = i * Math.PI / 10; AddQ(Math.Cos(a) * r, u - drop * (.5 + .5 * Hash(i, (int)u)), Math.Sin(a) * r); } Fill(c, Look.Flat); }
        Ring(3.4, 17.6, 2.4, bark.Mul(.5)); Ring(4.6, 17.2, 2, bark.Mul(.86)); Ring(7, 14, 1.8, bark); Ring(9.4, 10.6, 1.6, bark.Mul(1.14)); Ring(11.6, 7.4, 1.4, moss.Mul(.86)); Ring(13, 4.6, 1, moss.Mul(1.14));
        for (int i = 0; i < 26; i++) { double a = i * Math.PI / 13, r0 = 15.8 - (i % 3) * 3.3, u0 = 5.4 + (i % 3) * 2.3; Line(Q(Math.Cos(a) * r0, u0, Math.Sin(a) * r0), Q(Math.Cos(a) * (r0 + 1.8), u0 - 1.6, Math.Sin(a) * (r0 + 1.8)), bark.Mul(i % 2 == 0 ? .58 : 1.3)); }
        foreach (int i in new[] { 2, 7, 11, 16 }) { double a = i * .37; P m = Q(Math.Cos(a) * 9, 9.6, Math.Sin(a) * 9); Limb(m, m, 1.4, 1.2, moss); }
        Knot(Q(-6, 5.4, 14), 11, sway);
        if (p.draw >= .05) { Staff(hand, an, p); Limb(hand, hand, 1.6, 1.6, Skin); }
    }

    // 宿木の杖：先が渦を巻き、小さな葉と白い実が付いている
    void Staff(P h, double an, in Pose p)
    {
        if (p.drop > .02) return;
        keep = true;
        double f = Math.Sin(an), u = Math.Cos(an); P S(double s, double w = 0) => new P(h.x + f * s + u * w, h.y + u * s - f * w, h.z);
        double foot = Math.Min(24, (h.y - 1) / Math.Max(.3, u)); Rgb wood = new Rgb(122, 82, 56), leaf = new Rgb(136, 148, 72);
        Limb(S(-foot), S(16), 1.2, 1.5, wood); for (int i = -2; i < 3; i++) { P m = S(i * 6 + 2, .4); Limb(m, m, 1.3, 1.2, wood.Mul(.68)); }
        P c = S(22), last = S(16);
        for (int i = 0; i <= 14; i++) { double a = -Math.PI / 2 - i * .62, r = 5.6 - i * .32; P q = S(22 + Math.Sin(a) * r, Math.Cos(a) * r); Limb(last, q, 1.5, 1.4, i % 3 == 0 ? wood.Mul(1.3) : wood); last = q; }
        for (int i = 0; i < 7; i++) { double a = -.4 + i * .66; P l0 = S(22 + Math.Sin(a) * 6, Math.Cos(a) * 6), l1 = S(22 + Math.Sin(a) * 9.4, Math.Cos(a) * 9.4); Line(l0, l1, wood.Mul(.8)); Limb(l1, l1, 1.4, 1.2, leaf.Mul(i % 2 == 0 ? 1.1 : .86)); if (i % 2 == 1) { P b = S(22 + Math.Sin(a + .2) * 8, Math.Cos(a + .2) * 8); Limb(b, b, .8, .8, new Rgb(222, 214, 190)); } }
        if (p.light > .3) { Rgb g = new Rgb(190, 222, 174); Limb(c, c, 1 + p.light * 1.6, 1 + p.light * 1.6, g); }
        keep = false;
    }
}
