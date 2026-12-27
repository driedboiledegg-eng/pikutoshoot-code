using System;

// ★ 2026-12-27 漁師（1 章 1 面）。帆布をかぶった大きな塊が、銛を投げ、綱をたぐって引き戻す（土台は LanternFigure。灯りは持たない）
//   見える姿：背に巻貝を負った、浜へ上がってきた魚。頭の後ろは背びれ
//   本当の姿：海が遠のいて使わなくなった帆をかぶり、太い綱の束を背負う銛打ち（中身は描かない）
//   Pose：bx・by＝銛を持つ所（肩からのドット）、ba＝銛の傾き（0＝まっすぐ上、正＝前へ）、draw＝.5 より大きいと銛を持っている
public class FisherFigure : LanternFigure
{
    public override float ShadowWidth => 50f;
    protected override double Stride => 10;
    static readonly Rgb Sail = new Rgb(84, 96, 98), SailLight = new Rgb(142, 146, 134), SailDark = new Rgb(50, 60, 68), Shell = new Rgb(204, 196, 172);
    static readonly Pose Calm = new Pose { hy = 20, lean = .14, nx = -6, fx = 7, light = 1, draw = 1, bx = 16, by = -5, ba = .16 };
    const double Size = 1.12;

    // 綱をたぐる 3 回：手繰った分（0〜1）と、いま引いている強さ。HarpoonLine（飛んだ銛）も同じ値で戻す
    public static double Hauled(double k)
    {
        if (k <= 0) return 0; if (k >= .9) return 1; double t = k / .3, n = Math.Floor(t), u = t - n; return (n + Ease(u / .62)) / 3;
    }

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) return Fall(i.dead);
        Shot o = new Shot { yaw = .61, pose = Calm }; double r = i.sinceRelease; bool wind = i.pull > .01;
        if (i.reload >= 0)   // たぐり寄せる：前へ手を伸ばし、体ごと後ろへ引く × 3 → 銛が手に戻る
        {
            double k = i.reload; o.pose.nx = -11; o.pose.fx = 11;
            if (k >= .9) { o.pose.bx = 14; o.pose.by = 2; o.pose.ba = .5; o.pose.hy = 21; o.pose.lean = .02; o.sway = 4; o.speed = Quick; return o; }
            double u = k / .3 - Math.Floor(k / .3); bool tug = u < .62; o.pose.draw = 0;
            o.pose.bx = tug ? 3 : 19; o.pose.by = tug ? -10 : -5; o.pose.lean = tug ? -.2 : .3; o.pose.hx = tug ? -5 : 2; o.pose.hy = tug ? 17 : 18.5; o.sway = tug ? 4 : -2; o.speed = tug ? Normal : Quick; return o;
        }
        if (i.aiming || r < .62)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; o.pose.nx = -11; o.pose.fx = 12; double at = Math.PI / 2 + rest * .8;
            if (!wind && r < .15) { o.pose.draw = 0; o.pose.bx = 25; o.pose.by = 5; o.pose.ba = at; o.pose.lean = .5; o.pose.hx = 6; o.pose.hy = 20.5; o.sway = -6; o.speed = Snap; }        // 水面を突くように、下から前へ突き出して放す
            else if (!wind && r < .62) { o.pose.draw = 0; o.pose.bx = 22; o.pose.by = 0; o.pose.ba = at; o.pose.lean = .38; o.pose.hx = 4; o.pose.hy = 19; o.speed = Slow; }                 // 綱の走る先を見ている
            else
            {
                double q = wind ? Ease(i.pull * 1.5) : 0; o.pose.bx = Mix(16, -7, q); o.pose.by = Mix(-5, -15, q); o.pose.ba = Mix(.2, at - .12, Ease(q * 1.4)); o.pose.lean = Mix(.14, .3, q); o.pose.hy = Mix(20, 14.5, q); o.pose.hx = -4 * q; o.speed = Normal;   // 沈んで、低く引く
                if (wind && i.pull > .72) { o.pose.bx += 1.6 * Math.Sin(i.time * 17); }   // ねらいを合わせて、前後に小さく揺らす
            }
            return o;
        }
        if (i.walking)   // 重い綱を背負い、銛を杖のように突いて来る
        {
            Pose legs = Calm; double u = Feet(i.distance, 6, 3, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 19.2 + 1.2 * Math.Sin(u * Math.PI); o.pose.lean = .2 + .03 * side; o.pose.ba = .24 + .1 * side; o.pose.by = -5 + 2 * side; o.yaw = .61 + .1 * side; o.sway = 2.4 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; o.pose.hy = 20 + .4 * Math.Sin(i.idle * 1.6 + Kind); double t = (i.idle + Kind * 1.3) % 5.4;
        if (t > 2.4 && t < 3.6) { o.yaw = .95; o.pose.head = -.12; o.sway = 1; }   // 遠のいた海の方を見る
        return o;
    }

    // 帆布：広いひだと、横の縫い目
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)
    {
        double w = lx + Math.Sin(ly * .11) * 2; int th = (int)Math.Floor(w / 7); double f = w - th * 7, l = f < 1.2 ? .7 : f < 3 ? 1.18 : f > 5.6 ? .84 : 1, s = ly + lx * .1 + 200; s -= Math.Floor(s / 14) * 14;
        if (s < 1) l = ((int)Math.Floor(lx) & 3) < 2 ? 1.34 : .8;
        return fromLeft < 2 ? l * 1.14 : toRight < 6 ? l * .7 : l;
    }

    // 綱の束：渦に巻いた太い綱（巻貝に見える）。銛を投げている間は、ひと巻き細い
    void Coil(P m, double r)
    {
        P C(double a, double q) => new P(m.x + Math.Cos(a) * q, Math.Max(2, m.y + Math.Sin(a) * q), m.z);
        Limb(m, m, r * .8, r * .8, new Rgb(44, 36, 32)); double turns = 2.6; int n = 64; P last = C(-1.3, r);
        for (int i = 1; i <= n; i++)
        {
            double u = i / (double)n, q = r * (1 - u * .86); P b = C(-1.3 + u * turns * Math.PI * 2, q); double thick = 2.6 - u * .5;
            Limb(last, b, thick + .7, thick + .7, Dark.Mul(1.3)); last = b;
        }
        last = C(-1.3, r);
        for (int i = 1; i <= n; i++) { double u = i / (double)n; P b = C(-1.3 + u * turns * Math.PI * 2, r * (1 - u * .86)); double thick = 2.5 - u * .8; Limb(last, b, thick, thick, Rope.Mul((i % 3 == 0 ? .72 : i % 3 == 1 ? 1.16 : .98) * (1.06 - .3 * u))); last = b; }
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 55, 16, sway); Shoes(p);
        P sh = On(.6, -5, 7), hand = new P(sh.x + p.bx, Math.Max(5, sh.y + p.by), 11); double s = Math.Sin(p.ba), c = Math.Cos(p.ba); bool armed = p.draw > .5 && p.drop < .5;
        P T(double d, double w = 0) => new P(hand.x + (s * d + c * w) * Size, Math.Max(.5, hand.y + (c * d - s * w) * Size), hand.z);
        { P m = armed ? T(8) : hand; Muzzle = At(m.x, m.y, m.z); }
        P b = On(.56, 17, -3); if (p.drop > .5) b = new P(b.x - 6, 9, 6); else Coil(b, (armed ? 17 : 15) + Vary(5, .8));
        // 背びれ：帆の切れ端と、張った骨
        if (p.drop < .5)
        {
            P f0 = On(.99, 0, 0), f1 = On(.62, 9, -1); const int N = 4; P Rib(int i) { double a = -.42 - i * .36 - p.head + sway * .02, L = 15 - Math.Abs(i - 1.2) * 1.6; P r = new P(Mix(f0.x, f1.x, i / 4.0), Mix(f0.y, f1.y, i / 4.0), 0); return new P(r.x + Math.Sin(a) * L, r.y + Math.Cos(a) * L, 0); }
            Anchor(f0); Add(f0.x + 2, f0.y, 0); for (int i = 0; i < N; i++) { P e = Rib(i), g = Rib(i + 1); Add(e.x, e.y, 0); if (i < N - 1) Add(Mix(Mix(e.x, g.x, .5), Mix(f0.x, f1.x, i / 4.0 + .12), .3), Mix(Mix(e.y, g.y, .5), Mix(f0.y, f1.y, i / 4.0 + .12), .3), 0); }
            Add(f1.x, f1.y, 0); Fill(SailDark.Mul(1.2), Look.Hood); for (int i = 0; i < N; i++) Limb(new P(Mix(f0.x, f1.x, i / 4.0), Mix(f0.y, f1.y, i / 4.0), 0), Rib(i), 1.1, .7, Shell.Mul(.8));
        }
        Tier(.04, 1.1, .5, .86, SailDark.Mul(1.15), 141 + Kind, 5);
        // 裾の綱の房
        for (int i = 0; i < 6; i++) { double a = Math.PI * (.12 + .76 * i / 5); P q = On(.3, Math.Cos(a) * wide * 1.02, Math.Sin(a) * wide * 1.02), e = On(.13, Math.Cos(a) * wide * 1.1 + sway * .5, Math.Sin(a) * wide * 1.1); Limb(q, e, 1.2, .9, Rope.Mul(i % 2 == 0 ? 1 : .8)); }
        Tier(.26, 1.03, .76, .68, Sail, 142 + Kind, 3);
        { P q = On(.5, -3, wide * .92); Anchor(q); P K(double x, double y) { P o = On(.5 + y / tall, -3 + x, wide * .92 + 1.2); return o; } void A(P v) => Add(v.x, v.y, v.z); A(K(-5, 6)); A(K(5, 7)); A(K(6, -5)); A(K(-4, -6)); Fill(SailLight.Mul(.8), Look.Cloak); }   // 継ぎ当て
        Tier(.54, .92, 1, .17, Sail.Mul(1.14), 143 + Kind, 1);
        Cord(.66, .2, .84, 0);
        for (int i = 0; i < 4; i++) { P q = On(.62 + Hash(i, 151 + Kind) * .2, 7 - i * 2.2, wide * .62); Limb(q, q, 1.5, 1.5, Shell.Mul(.62)); Limb(new P(q.x, q.y + .4, q.z), new P(q.x, q.y + .4, q.z), .8, .8, Shell); }   // ふじつぼ
        Face(.77, 7, p.light);
        if (p.drop > .5) { Coil(b, 9); return; }
        if (armed)
        {
            P r0 = T(-20), r1 = new P(b.x + 6, b.y - 11, 4), l = r0; for (int i = 1; i <= 8; i++) { double u = i / 8.0; P q = new P(Mix(r0.x, r1.x, u), Math.Max(1.5, Mix(r0.y, r1.y, u) - 9 * Math.Sin(u * Math.PI)), Mix(r0.z, r1.z, u)); Limb(l, q, .9, .9, Rope.Mul(i % 2 == 0 ? 1 : .8)); l = q; }   // 銛の尻から綱の束へ
            keep = true; Carve(T(0), T(10), T(0, 10), -27, 32, -7, 7, FolkArms.Harpoon); keep = false;
        }
        Cover(sh, hand);
    }
    void Cover(P sh, P hand)
    {
        Anchor(sh); Add(sh.x - 5, sh.y + 5, 8); Add(sh.x + 3, sh.y + 4, 9); Add(hand.x + 1, hand.y + 4, hand.z + 1); Add(hand.x + 2.5, hand.y - 3, hand.z + 1);
        for (int k = 0; k < 6; k++) { double a = k / 5.0; Add(Mix(hand.x - 2, sh.x - 9, a) + hemSway * .3, Math.Max(1, Mix(hand.y - 9, sh.y - 15, a) - (k % 2) * 2.4), 10); }
        Fill(Sail.Mul(1.06), Look.Cloak);
    }
}
