using System;

// ★ 2026-12-26 羊飼い（C。1 章 5・6・9 面）。毛の房に埋もれた、背中の高い獣。離れて石を回し投げる（土台は LanternFigure。灯りは持たない）
//   見える姿：もつれた毛が地面まで垂れ、顔のある所だけ暗く空いている。背のこぶは後ろへ高い
//   本当の姿：群れを先に森へ放した羊飼い。残った毛の皮を何枚も重ねて着ている（中身は描かない）
//   Pose：dx・dy・by＝投石紐の先（石の受け）の、手から見た位置（前・手前・高さ）、open＝腕を上げる（0〜1）、draw＝.5 より大きいと石が載っている
public class ShepherdFigure : LanternFigure
{
    public override float ShadowWidth => 50f;
    protected override double Stride => 7;
    const double Empty = .55;
    static readonly Rgb Wool = new Rgb(166, 150, 120), WoolLight = new Rgb(192, 176, 142), WoolDark = new Rgb(142, 126, 98), Deep = new Rgb(72, 60, 48), Hide = new Rgb(58, 48, 44), Leather = new Rgb(140, 84, 48), Cord = new Rgb(176, 122, 72), Stone = new Rgb(158, 156, 144);
    static readonly Pose Calm = new Pose { hy = 20, lean = .34, nx = -6, fx = 7, dx = 1, dy = 0, by = -12, light = 1, draw = 1 };

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); return f; }
        Shot o = new Shot { yaw = .61, pose = Calm }; double r = i.sinceRelease; bool wind = i.pull > .01;
        if (i.aiming || r < Empty)
        {
            Aim(i.want, out double yaw, out _); o.yaw = yaw; o.pose.nx = -9; o.pose.fx = 9;
            if (!wind && r < .16) { o.pose.dx = 21; o.pose.dy = 4; o.pose.by = -3; o.pose.open = .55; o.pose.lean = .62; o.pose.hx = 6; o.pose.hy = 18; o.pose.draw = 0; o.sway = -7; o.speed = Snap; }   // 前へ振り切って放す
            else if (!wind && r < Empty) { o.pose.dx = 6; o.pose.by = -13; o.pose.open = .25; o.pose.lean = .5; o.pose.hx = 3; o.pose.draw = 0; o.speed = Normal; }
            else if (wind) Whirl(ref o, Math.Max(Ease(i.pull * 2.5), Power(i)), i.spin);
            return o;
        }
        if (r < Empty + .5) { o.pose.draw = r < Empty + .3 ? 0 : 1; o.pose.hy = 17; o.pose.lean = .5; o.pose.by = -10; o.speed = Normal; return o; }   // かがんで石を拾い、受けに載せる
        if (i.fumble > .05)   // 当てられて紐が乱れる：よろけて首をすくめ、回す手が下がる
        { o.pose.hy = 17; o.pose.lean = .1; o.pose.head = .2; o.pose.hx = -4; o.sway = 6; o.speed = Quick; Whirl(ref o, .05, i.spin); return o; }
        double power = Power(i);
        if (i.walking)   // 毛の重さで、のしのしと。房が遅れて揺れる
        {
            Pose legs = Calm; double u = Feet(i.distance, 5, 2.6, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 18.8 + 1.4 * Math.Sin(u * Math.PI); o.pose.lean = .38 + .04 * side; o.pose.dx = 1 + 4 * side; o.yaw = .61 + .08 * side; o.sway = 3.6 * side; o.speed = Normal; if (power > .02) Whirl(ref o, power, i.spin); return o;
        }
        if (power > .02) { o.pose.hy = 20 + .4 * Math.Sin(i.idle * 1.6); Whirl(ref o, power, i.spin); return o; }
        o.speed = Slow; double t = (i.idle + Kind * 1.3) % 6; o.pose.hy = 20 + .5 * Math.Sin(i.idle * 1.6 + Kind); o.pose.dx = 1 + 1.5 * Math.Sin(i.idle * 1.6 + Kind);
        if (t > 2 && t < 2.7) { o.sway = ((int)(t / .08) & 1) == 0 ? 4 : -4; o.pose.hy = 18.5; o.speed = Quick; }                                 // 体を震わせて、毛のほこりを払う
        else if (t > 4 && t < 5.2) { o.yaw = .2; o.pose.lean = .22; o.pose.hy = 21.2; }                                                          // 群れを探すように首を回す
        return o;
    }

    // 待つほど石が強くなる（5 秒で最大）：1.5 秒ごろから紐を回し始め、溜まるほど速く、輪が大きく、背が伸びる
    static double Power(in Input i) => Ease((i.whirl - .28) / .5);
    static void Whirl(ref Shot o, double q, double a)
    {
        double R = Mix(6, 24, q); o.pose.dx = Math.Cos(a) * R; o.pose.dy = Math.Sin(a) * R; o.pose.by = Mix(-11, 6, q); o.pose.open = q; o.pose.lean = Mix(o.pose.lean, .12, q); o.pose.hy += 1.2 * q; o.pose.hx = -3 * q; o.sway += 2 * q * Math.Cos(a); o.speed = Mix(Normal, 50, q);
    }

    void Locks(double u, double r, int n, int seed, double len, double thick, double shade)   // もつれた毛の房を 1 段。端から描き、手前（正面）を最後に重ねる
    {
        for (int m = 0; m < n; m++)
        {
            int i = (m & 1) == 0 ? m / 2 : n - 1 - m / 2; double a = Math.PI * (.01 + .98 * (i + .2 + Hash(i, seed) * .6) / n), h = Hash(i, seed + 1), L = len * (.75 + .5 * h) / tall, x = Math.Cos(a), z = Math.Sin(a), R = r * wide, back = Math.Max(0, x);
            P q = On(u + (h - .5) * .05, x * R, z * R), k = On(Math.Max(.02, u - L * .5), x * (R + 2.2) + back * 2 + hemSway * .22, z * (R + 2)), e = On(Math.Max(.01, u - L), x * (R + 1.4) + back * 3 + hemSway * .6 + (Hash(i, seed + 2) - .5) * 4, z * (R + 2));
            Rgb c = (h > .72 ? WoolLight : h > .28 ? Wool : WoolDark).Mul(shade * (x > .7 ? .66 : x > .3 ? .82 : x > -.2 ? .94 : 1.04)); double w = thick * (.85 + .3 * Hash(i, seed + 3));
            Limb(q, k, w + .8, w + .8, Deep); Limb(k, e, w + .8, 1.3, Deep); Limb(q, k, w, w, c); Limb(k, e, w * .95, .8, c);
            Line(new P(k.x + w * .4, k.y + 3, k.z + 1), new P(k.x + w * .2, k.y - 2, k.z + 1), c.Mul(1.22));                                 // 房のよじれ
            if (Hash(i, seed + 4) > .86) { P b = new P(k.x, k.y, k.z + 2); Limb(b, b, 1.2, 1.2, new Rgb(92, 84, 44)); }                      // 引っかかった草の実
        }
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 43, 18, sway); bool up = p.drop < .5;
        P sh = On(.52, 4, 15), low = On(.42, -13, 19), high = On(1.52, -4, 12), hand = new P(Mix(low.x, high.x, p.open), Mix(low.y, high.y, p.open), 17);
        P pouch = new P(hand.x + p.dx, Math.Max(3.5, hand.y + p.by), hand.z + p.dy); { P m = new P(hand.x + 14, hand.y + 2, hand.z); Muzzle = At(m.x, m.y, m.z); }
        if (up && p.open > .3 && p.dy < 0) Sling(hand, pouch, p.draw > .5);   // 頭の後ろを回っている間
        Shoes(p);
        // 背のこぶ：後ろへ高い毛の山
        P b = On(.80, 7, -2); Anchor(b); for (int i = 0; i <= 16; i++) { double a = Math.PI * 2 * i / 16, r = 1 + (Hash(i % 16, 191 + Kind) - .5) * .16; Add(b.x + Math.Cos(a) * 17 * r, b.y + Math.Sin(a) * 14 * r, b.z); } Fill(Deep, Look.Flat);
        Tier(.05, 1.02, .70, .86, Deep, 192 + Kind, 4);
        Locks(.34, 1.0, 11, 200 + Kind * 9, 15, 2.9, .62); Locks(.56, 1.03, 11, 206 + Kind * 9, 14, 3.1, .80); Locks(.76, .96, 10, 212 + Kind * 9, 13, 3.2, .98); Locks(.94, .76, 9, 218 + Kind * 9, 12, 3.1, 1.06);
        for (int i = 0; i < 16; i++)   // こぶの上の巻き毛。下から上へ重ねる
        {
            double h = Hash(i, 231 + Kind), v = i / 15.0, a = Math.PI * Hash(i, 236), rr = 14 * (1 - v * .85); P q = new P(b.x + Math.Cos(a) * rr + 1, b.y + 1 + v * 11, b.z + 4 + Math.Sin(a) * rr * .8), e = new P(q.x + Math.Cos(a) * 3.5 - sway * .15, q.y - 4.5 - h * 3, q.z + 1); Rgb c = h > .6 ? WoolLight : h > .25 ? Wool : WoolDark;
            Limb(q, e, 4, 2.6, Deep); Limb(q, e, 3.2, 1.7, c); Line(new P(q.x + 1, q.y + .5, q.z), new P(Mix(q.x, e.x, .6) + 1, Mix(q.y, e.y, .6), q.z), c.Mul(1.18));
        }
        // 顔：毛のすき間。上から房が掛かる
        { P f = Spine(.62); Limb(new P(f.x + 4, f.y + 3, 0), new P(f.x + 10, f.y + 1, 0), 11.5, 10, Deep); }   // 毛の襟
        FaceAt(p.light);
        for (int i = 0; i < 7; i++) { P f = Spine(.62); double w = (i - 3) * 4.1, k = Math.Abs(i - 3) / 3.0, L = 5 + k * k * 17 + Hash(i, 241) * 2; P q = new P(f.x + 9 - k * 5, f.y + 13 - k * 2, w), e = new P(f.x + 17 - k * 10 + sway * .1, f.y + 12 - k * 2 - L, w * 1.18); Limb(q, e, 3.3, 1.7, Deep); Limb(q, e, 2.5, .9, i % 3 == 0 ? Wool : WoolLight); }
        if (!up) return;
        if (!(p.open > .3 && p.dy < 0)) Sling(hand, pouch, p.draw > .5);
        // 袖：毛の皮
        P el = new P((sh.x + hand.x) / 2 - 1, (sh.y + hand.y) / 2 - 2 * (1 - p.open), 17); Limb(sh, el, 5.4, 4.6, Deep); Limb(el, hand, 4.6, 3, Deep); Limb(sh, el, 4.4, 3.7, Wool); Limb(el, hand, 3.7, 2.1, Wool.Mul(1.08));
        for (int j = 0; j < 5; j++) { double a = (j + .5) / 5; P q = a < .5 ? new P(Mix(sh.x, el.x, a * 2), Mix(sh.y, el.y, a * 2) - 1, 17) : new P(Mix(el.x, hand.x, a * 2 - 1), Mix(el.y, hand.y, a * 2 - 1) - 1, 18), e = new P(q.x - 1.5 + sway * .3, q.y - 6 - Hash(j, 243) * 3, 18); Limb(q, e, 2.6, 1.3, Deep); Limb(q, e, 1.8, .7, j % 2 == 0 ? WoolLight.Mul(.94) : WoolDark.Mul(1.1)); }
    }

    void FaceAt(double light)   // 暗いすき間と、離れた 2 つの目
    {
        P f = Spine(.62), t = new P(f.x + 11, f.y + 3, 0), n = new P(f.x + 17, f.y - 12, 0); Limb(t, n, 8.6, 5.4, Dark); Limb(t, n, 7.6, 4.4, Hide);
        P a = new P(f.x + 19, f.y + .5, 5.5), b = new P(f.x + 19, f.y + .5, -4.5); Eye = At(a.x, a.y, a.z); Eye2 = At(b.x, b.y, b.z); Limb(a, a, 2.2, 2.2, Dark); Limb(b, b, 2.2, 2.2, Dark); Line(new P(n.x + 3, n.y + 1, 3), new P(n.x + 3.5, n.y - .5, 1.5), Dark); Line(new P(n.x + 3, n.y + 1, -2), new P(n.x + 3.5, n.y - .5, -.5), Dark);
        if (light > .15) { keep = true; Rgb g = Dawn ? new Rgb(214, 222, 206) : new Rgb(255, 206, 128).Mul(.4 + .6 * light); Limb(a, a, 1.2, 1.2, g); Limb(b, b, 1, 1, g); keep = false; }
    }

    void Sling(P hand, P c, bool loaded)   // 投石紐（落とす武器の絵と同じ形：編んだ紐 2 本と、革の受けに載せた石）
    {
        keep = true; double dx = c.x - hand.x, dy = c.y - hand.y, L = Math.Sqrt(dx * dx + dy * dy + (c.z - hand.z) * (c.z - hand.z)) + .01; dx /= L; dy /= L;
        for (int s = -1; s <= 1; s += 2) { P q = hand; for (int i = 1; i <= 6; i++) { double a = i / 6.0, w = s * 3.6 * Math.Sin(a * Math.PI * .62); P e = new P(Mix(hand.x, c.x, a) + dy * w, Mix(hand.y, c.y, a) - dx * w, Mix(hand.z, c.z, a)); Limb(q, e, 1.5, 1.5, Dark); Limb(q, e, .8, .8, i % 2 == 0 ? Cord : Cord.Mul(.70)); q = e; } }
        if (loaded) { P t = new P(c.x - dx * 2, c.y - dy * 2, c.z); Limb(t, t, 4, 4, Dark); Limb(t, t, 3.1, 3.1, Stone); }
        if (hand.y - c.y < -1 && L > 14)   // 速く回っている時：石の通り道
        {
            double a = Math.Atan2(c.z - hand.z, c.x - hand.x), R = Math.Sqrt((c.x - hand.x) * (c.x - hand.x) + (c.z - hand.z) * (c.z - hand.z)); P q = c;
            for (int i = 1; i <= 7; i++) { P e = new P(hand.x + Math.Cos(a - i * .17) * R, c.y, hand.z + Math.Sin(a - i * .17) * R); Limb(q, e, 1.7 - i * .2, 1.6 - i * .2, new Rgb(214, 198, 156).Mul(1 - i * .05)); q = e; }
        }
        P l = new P(c.x + dy * 4.6, c.y - dx * 4.6, c.z), r = new P(c.x - dy * 4.6, c.y + dx * 4.6, c.z), m = new P(c.x + dx * 3.4, c.y + dy * 3.4, c.z); Limb(l, m, 2, 2.6, Dark); Limb(m, r, 2.6, 2, Dark); Limb(l, m, 1.2, 1.8, Leather.Mul(1.15)); Limb(m, r, 1.8, 1.2, Leather.Mul(.85)); keep = false;
    }
}
