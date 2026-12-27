using System;

// ★ 2026-12-26 木こり（1 章 3・7〜9 面）。背が高く肩の広い、樹皮の塊。薪の束を背負い、手斧を投げる（土台は LanternFigure。灯りは持たない）
//   見える姿：歩き出した古い切り株。頭の先が切り口で、折れた枝が角に見える
//   本当の姿：樹皮と枯れ葉で作った雨よけをかぶり、村の薪を運ぶ木こり（中身は描かない）
//   Pose：by＝斧を振りかぶる高さ（0〜1）、bx＝腕の前への伸び（0〜1）、ba＝斧の傾き（0＝まっすぐ上、負＝後ろ、正＝前）、draw＝.5 より大きいと斧を持っている
public class WoodcutterFigure : LanternFigure
{
    public override float ShadowWidth => 46f;
    protected override double Stride => 9;
    public override float ThrownSize => .6f;   // 飛ぶ手斧を、持っている斧と同じくらいに
    static readonly Rgb Bark = new Rgb(92, 76, 64), Lichen = new Rgb(112, 118, 82), Leaf = new Rgb(150, 104, 54), LeafDark = new Rgb(108, 72, 44),
        Cut = new Rgb(196, 160, 110), Ring = new Rgb(146, 110, 72), Log = new Rgb(104, 82, 62), Steel = new Rgb(118, 122, 122), Edge = new Rgb(208, 212, 202);
    static readonly Pose Calm = new Pose { hy = 20, lean = .16, nx = -6, fx = 7, ba = .3, light = 1, draw = 1 };
    const double AxeSize = 1.3;
    const double Empty = .62;   // 投げてから次の斧を抜くまでの秒

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); f.pose.ba = 1.6; f.pose.dx = i.dead < .1 ? 0 : 30; return f; }
        Shot o = new Shot { yaw = .61, pose = Calm }; double r = i.sinceRelease; bool wind = i.pull > .01;
        if (i.reload >= 0)   // 斧が切れた：しゃがんで背の薪を探る → 2 度引いて → 抜いて立つ
        {
            double k = i.reload; o.pose.draw = k > .82 ? 1 : 0; o.pose.nx = -9; o.pose.fx = 9;
            if (k > .82) { o.pose.by = .55; o.pose.ba = -.9; o.pose.hy = 21; o.pose.lean = .04; o.sway = 4; o.speed = Quick; return o; }
            bool tug = (k > .34 && k < .44) || (k > .6 && k < .7); o.pose.by = .5; o.pose.bx = 0; o.pose.hy = tug ? 15.5 : 13; o.pose.lean = tug ? .3 : .5; o.pose.head = .2; o.sway = tug ? 5 : 0; o.speed = tug ? Quick : Normal; return o;
        }
        if (i.aiming || r < Empty)
        {
            Aim(i.want, out double yaw, out _); o.yaw = yaw; o.pose.nx = -9; o.pose.fx = 10;
            if (!wind && r < .16) { o.pose.bx = 1; o.pose.ba = 1.5; o.pose.lean = .56; o.pose.hx = 5; o.pose.hy = 18; o.pose.draw = 0; o.sway = -6; o.speed = Snap; }   // 薪を割るように、体ごと振り下ろして放す
            else if (!wind && r < Empty) { o.pose.bx = .75; o.pose.ba = 1.7; o.pose.lean = .42; o.pose.hx = 3; o.pose.hy = 18.8; o.pose.draw = 0; o.speed = Slow; }
            else
            {
                double q = wind ? Ease(i.pull * 1.5) : 0;   // 頭の上へ振りかぶり、上で止まる
                o.pose.by = q; o.pose.ba = Mix(.3, -1.2, q); o.pose.lean = Mix(.16, -.13, q); o.pose.hx = -4 * q; o.pose.hy = 20 + 1.6 * q; o.speed = Normal; if (wind && i.pull > .75) o.sway = 1.5;
            }
            return o;
        }
        if (r < Empty + .25) { o.pose.by = .35; o.pose.ba = -1; o.speed = Quick; return o; }   // 背の薪の間から次の斧を抜く
        if (i.walking)   // 重い荷で左右へゆっくり傾く
        {
            Pose legs = Calm; double u = Feet(i.distance, 6, 3.2, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 19 + 1.3 * Math.Sin(u * Math.PI); o.pose.lean = .22 + .03 * side; o.pose.ba = .3 + .07 * side; o.yaw = .61 + .1 * side; o.sway = 2 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; o.pose.hy = 20 + .4 * Math.Sin(i.idle * 1.6 + Kind);
        double t = (i.idle + Kind * 1.3) % 5.2; if (t > 2.4 && t < 2.8) { o.pose.hy = 21.4; o.pose.lean = .08; o.sway = 2; o.speed = Quick; }   // 薪を背負い直す
        return o;
    }

    // 樹皮：太さの違う縦の板と、深い割れ目
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)
    {
        double wob = lx + Math.Sin(ly * .23) * 1.1; int th = (int)Math.Floor(wob / 4.5); double f = wob - th * 4.5, len = 11 + Hash(th, 3) * 9, v = ly + Hash(th, 1) * 17; int row = (int)Math.Floor(v / len);
        double l = f < 1.1 ? .5 : f < 2.2 ? 1.24 : .86 + Hash(th, row) * .26;
        if (v - row * len < 1.3 && f >= 1.1) l = .6;
        return fromLeft < 2 ? l * 1.12 : toRight < 6 ? l * .7 : l;
    }

    void Leaves(double u, double r, int n, int seed)   // 樹皮の合わせ目に差した枯れ葉
    {
        for (int i = 0; i < n; i++)
        {
            double a = Math.PI * (.08 + .84 * (i + Hash(i, seed) * .6) / n), L = 3.6 + Hash(i, seed + 1) * 3; P p = On(u, Math.Cos(a) * r * wide, Math.Sin(a) * r * wide), q = On(Math.Max(.02, u - L / tall), Math.Cos(a) * (r * wide + 2) + hemSway * .4 + (Hash(i, seed + 2) - .5) * 5, Math.Sin(a) * (r * wide + 2));
            Limb(p, q, 1.9, .7, i % 3 == 1 ? LeafDark : i % 3 == 2 ? Leaf.Mul(.84) : Leaf);
        }
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 45, 16.5, sway); Shoes(p);
        P sh = On(.56, -4, 7);
        P hand = new P(Mix(Mix(sh.x + 13, sh.x - 3, p.by), sh.x + 15, p.bx), Mix(Mix(sh.y - 9, tall * 1.04, p.by), sh.y - 3, p.bx), 10);
        double s = Math.Sin(p.ba), c = Math.Cos(p.ba); P T(double d, double w = 0) => new P(hand.x + (s * d + c * w) * AxeSize, Math.Max(1, hand.y + (c * d - s * w) * AxeSize), hand.z);
        { P m = T(14, 3); Muzzle = At(m.x, m.y, m.z); }
        bool axe = p.draw > .5 && p.drop < .5;
        if (axe && p.by > .3) Axe(T);   // 振りかぶった斧は体の後ろ

        if (p.drop > .5)   // 倒れた：縄がほどけて、薪が転がる
            for (int k = 0; k < 7; k++)
            {
                double go = p.dx * (.35 + .65 * Hash(k, 87)) * (k % 3 == 0 ? -.8 : 1), hop = Math.Abs(Math.Sin(p.dx / 30 * Math.PI * 1.5)) * 6 * Hash(k, 88); P l = new P(8 + go, 3 + hop + (1 - Math.Min(1, p.dx / 30)) * 22 * Hash(k, 89), 9 - k * 3); double t = k * .7 + go * .06;
                P m = new P(l.x + Math.Cos(t) * 9, Math.Max(2.5, l.y + Math.Sin(t) * 3), l.z); Limb(l, m, 3.2, 3.2, Dark); Limb(l, m, 2.5, 2.5, Log.Mul(.85 + Hash(k, 83) * .3)); Limb(m, m, 2.2, 2.2, Cut); Limb(m, m, .9, .9, Ring);
            }
        else {
        // 背負った薪の束：丸太の切り口が並ぶ
        double load = p.drop > .5 ? -.2 : 0; P b = On(.66 + load, 15, -2); double sag = sway * .12;
        for (int k = 0; k < 7; k++)
        {
            double a = k * Math.PI / 3 + .26, rr = k == 6 ? 0 : 6.3, x = b.x + Math.Cos(a) * rr + sag, y = Math.Max(3, b.y + Math.Sin(a) * rr), e = 11 + (Hash(k, 81 + Kind) - .5) * 5; Rgb wood = Log.Mul(.82 + Hash(k, 83) * .36);
            Limb(new P(x, y, b.z - 10), new P(x, y, b.z + e), 3.5, 3.5, Dark); Limb(new P(x, y, b.z - 10), new P(x, y, b.z + e), 2.8, 2.8, wood); Line(new P(x, y + 2, b.z - 9), new P(x, y + 2, b.z + e - 1), wood.Mul(1.3));
            P q = new P(x, y, b.z + e + 1.5); Limb(q, q, 2.6, 2.6, Cut.Mul(.9 + Hash(k, 85) * .16)); Limb(q, q, 1.1, 1.1, Ring); Limb(q, q, .5, .5, Cut);
        }

        }
        // 樹皮の板を 3 段に重ねた雨よけ
        Tier(.05, 1, .48, .92, Bark.Mul(.76), 91 + Kind, 3); Leaves(.46, .95, 6, 101 + Kind);
        Tier(.30, 1.04, .72, .86, Bark.Mul(.92), 92 + Kind, 1); Leaves(.68, .92, 5, 111 + Kind);
        Cord(.70, .24, .8, 0);
        Tier(.56, .94, 1, .46, Bark.Mul(1.08), 93 + Kind, 0);
        // 苔：日の当たらない側に少しだけ
        for (int i = 0; i < 5; i++) { P m = On(.34 + i * .1, 5 + Hash(i, 121 + Kind) * 5, wide * (.8 - i * .06)); Limb(m, new P(m.x - 2, m.y - 1, m.z), 1.4, 1, i % 2 == 0 ? Lichen : Lichen.Mul(.8)); }
        // 頭の先：切り口と、折れた枝
        for (int i = 0; i < 3; i++) { double a = i == 0 ? -.75 : i == 1 ? .5 : -.2, L = (i == 2 ? 5 : 8) + Vary(6 + i, 2); P q = On(.95, i == 0 ? 5 : i == 1 ? -4 : 1, i == 2 ? 3 : -3), e = new P(q.x + Math.Sin(a) * L, q.y + Math.Cos(a) * L, q.z); Limb(q, e, 1.8, 1.1, Bark.Mul(.8)); if (i < 2) Limb(new P(Mix(q.x, e.x, .55), Mix(q.y, e.y, .55), q.z), new P(e.x + (i == 0 ? 2.5 : -2.5), e.y - .5, q.z), 1, .7, Bark.Mul(.8)); }
        void Disc(double r, Rgb k) { P o = Spine(1.0); for (int i = 0; i < 16; i++) { double a = Math.PI * 2 * i / 16; Add(o.x + Math.Cos(a) * r, o.y, Math.Sin(a) * r); } Fill(k, Look.Flat); }
        if (p.drop < .5) { Disc(8, Bark.Mul(1.2)); Disc(6.6, Cut); Disc(4.4, Ring); Disc(3.4, Cut); Disc(1.3, Ring); }
        Face(.74, 6.8, p.light);

        if (axe) { if (p.by <= .3) Axe(T); Sleeve(sh, hand, sway * .5); }
        else if (p.drop < .5) Sleeve(sh, hand, sway * .5);
    }

    delegate P Along(double d, double w = 0);
    void Axe(Along T)
    {
        keep = true; Limb(T(-6, 0), T(18, 0), 2.3, 2.3, Dark); Limb(T(-6, 0), T(18, 0), 1.35, 1.35, Pole.Mul(1.15));
        P[] outline = { T(18.6, -2.4), T(20.4, 8.6), T(9.4, 8.6), T(12.2, -2.4) }, face = { T(17.6, -1.6), T(19, 7.8), T(10.8, 7.8), T(13.2, -1.6) };
        foreach (P q in outline) Add(q.x, q.y, q.z); Fill(Dark, Look.Flat); foreach (P q in face) Add(q.x, q.y, q.z); Fill(Steel, Look.Flat);
        Line(T(19, 7.4), T(10.8, 7.4), Edge); Line(T(18.8, 6.6), T(11, 6.6), Edge.Mul(.85)); keep = false;
    }
}
