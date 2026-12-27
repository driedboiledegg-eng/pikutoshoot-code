using System;

// ★ 2026-12-26 見張り番（C。1 章 4・7・9 面）。細い体に、大きな背負い籠を逆さにかぶる（土台は LanternFigure。灯りは持たない）
//   見える姿：歩く蜂の巣。編み目のすき間から目がのぞき、二またの杖が触角のように伸びる
//   本当の姿：やぐらで物見をしていた村人。落石よけに収穫の籠をかぶり、投げる石を網に入れて下げている（中身は描かない）
//   Pose：ba＝投石器の傾き（0＝まっすぐ上、負＝後ろへ引く、正＝前へ振る）、by＝手の高さ、draw＝.5 より大きいと石が載っている
public class SlingWatchFigure : LanternFigure
{
    public override float ShadowWidth => 34f;
    protected override double Stride => 9;
    const double Empty = .5;
    static readonly Rgb Wicker = new Rgb(122, 88, 56), Rim = new Rgb(166, 126, 80), Staff = new Rgb(146, 84, 48), Wrap = new Rgb(206, 176, 128), Leather = new Rgb(96, 54, 40), Stone = new Rgb(150, 150, 138);
    static readonly Pose Calm = new Pose { hy = 20, lean = .06, nx = -4, fx = 5, ba = -.08, by = 0, light = 1, draw = 1 };
    bool basket;

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); f.pose.lean = i.dead < .12 ? -.1 : .1; f.pose.fx = 7; f.pose.nx = -7; return f; }   // 籠がまっすぐ、かぶさるように落ちる
        if (i.reload >= 0)   // 石が切れた：深くかがんで、網から 2 個拾う
        {
            Shot g = new Shot { yaw = .5, pose = Calm }; double k = i.reload * 2 % 1; g.pose.hy = i.reload > .88 ? 18 : 12.5 + (k > .5 ? 1.4 : 0); g.pose.lean = .34; g.pose.hx = 3; g.pose.by = k > .5 ? -1 : -6; g.pose.ba = .9; g.pose.draw = 0; g.pose.nx = -7; g.pose.fx = 8; g.sway = k > .5 ? 2 : -2; g.speed = Quick; return g;
        }
        Shot o = new Shot { yaw = .61, pose = Calm }; double r = i.sinceRelease; bool wind = i.pull > .01;
        if (i.aiming || r < Empty)
        {
            Aim(i.want, out double yaw, out _); o.yaw = yaw; o.pose.nx = -6; o.pose.fx = 6;
            if (!wind && r < .14) { o.pose.ba = 1.2; o.pose.lean = .42; o.pose.hx = 5; o.pose.hy = 18; o.pose.by = 3; o.pose.draw = 0; o.sway = -6; o.speed = Snap; }   // 頭ごしに振り抜く
            else if (!wind && r < Empty) { o.pose.ba = .95; o.pose.lean = .28; o.pose.hx = 2; o.pose.draw = 0; o.speed = Slow; }
            else { double q = wind ? Ease(i.pull * 1.5) : 0; o.pose.ba = Mix(-.08, -.75, q); o.pose.lean = Mix(.06, -.16, q); o.pose.hx = -4 * q; o.pose.hy = 20 + q; o.pose.by = 17 * q; o.speed = Normal; if (wind && i.pull > .75) o.sway = 1.5; }
            return o;
        }
        if (r < Empty + .3) { o.pose.ba = .5; o.pose.by = -4; o.pose.hy = 18; o.pose.lean = .2; o.pose.draw = r < Empty + .2 ? 0 : 1; o.speed = Quick; return o; }   // 網から石を取って載せる
        if (i.walking)
        {
            Pose legs = Calm; double u = Feet(i.distance, 5, 3, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 19.4 + .9 * Math.Sin(u * Math.PI); o.pose.lean = .12; o.pose.head = .05 * side; o.pose.ba = -.08 + .05 * side; o.yaw = .61 + .07 * side; o.sway = 3 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; double t = (i.idle + Kind * 1.7) % 6; o.pose.hy = 20 + .3 * Math.Sin(i.idle * 1.7 + Kind);
        if (t > 1.4 && t < 2.8) { o.yaw = .2; o.pose.hy = 21.4; o.pose.head = -.1; } else if (t > 2.8 && t < 4.2) { o.yaw = 1.02; o.pose.hy = 21.4; o.pose.head = -.1; }   // 背伸びして遠くを見回す
        return o;
    }

    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)   // 籠：縦の骨に、太い蔓を互い違いに編む
    {
        if (!basket) return base.Weave(lx, ly, fromLeft, toRight, y);
        int col = (int)Math.Floor(lx / 3.6), row = (int)Math.Floor((ly + lx * lx * .006) / 2.7); double f = lx - col * 3.6, g = ly + lx * lx * .006 - row * 2.7;
        double l = ((col + row) & 1) == 0 ? (g < 1 ? 1.3 : g > 1.9 ? .74 : 1) : (f < 1.1 ? .5 : g > 1.8 ? .55 : .8);
        return fromLeft < 3 ? l * 1.15 : toRight < 8 ? l * .7 : l;
    }
    void Ring(double u, double r, double k, Rgb c) { P last = On(u, -r * wide, 0); for (int i = 1; i <= 12; i++) { double a = Math.PI * i / 12; P q = On(u, -Math.Cos(a) * r * wide, Math.Sin(a) * r * wide * .9); Limb(last, q, k, k, i % 2 == 0 ? c : c.Mul(.82)); last = q; } }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 56, 12, sway); bool up = p.drop < .5;
        P hand = On(.40, -19, 5); hand = new P(hand.x, hand.y + p.by, hand.z); double s = Math.Sin(p.ba), c = Math.Cos(p.ba); P T(double d, double w = 0) => new P(hand.x + s * d + c * w, Math.Max(1, hand.y + c * d - s * w), hand.z);
        { P m = p.ba < -.3 ? new P(hand.x + 20, hand.y + 22, hand.z) : T(38); Muzzle = At(m.x, m.y, m.z); }   // 石は振り抜いた先から飛ぶ
        if (up && p.ba < -.3) Sling(T, p.draw > .5);   // 引いた時は籠の後ろ
        Shoes(p);
        Tier(.05, 1.0, .36, .72, Straw.Mul(.78), 151 + Kind, 5); Weeds(.32, .82, 5, 161, 10); Tier(.22, .96, .58, .62, Straw.Mul(.98), 152 + Kind, 3);
        // 石を入れた網
        { P b = On(.33, 3, 13); double g = sway * .4; Limb(On(.5, 3, 9), new P(b.x + g, b.y + 4, b.z), .8, .8, Rope); double[] px = { -3, 2.6, 0, -2.4, 2.4 }, py = { 0, .4, -3.4, 3.2, 3.4 }; for (int i = 0; i < 5; i++) { P q = new P(b.x + g + px[i], Math.Max(2, b.y + py[i]), b.z + (i == 2 ? 2 : 0)); Limb(q, q, 3.3, 3.3, Dark); } for (int i = 0; i < 5; i++) { P q = new P(b.x + g + px[i], Math.Max(2, b.y + py[i]), b.z + (i == 2 ? 2 : 0)); Limb(q, q, 2.4, 2.4, Stone.Mul(.8 + .25 * Hash(i, 163))); }
          for (int i = -1; i <= 1; i++) { Line(new P(b.x + g + i * 3 - 3, b.y + 5, b.z + 3), new P(b.x + g + i * 3 + 2, b.y - 5, b.z + 3), Rope); Line(new P(b.x + g + i * 3 + 3, b.y + 5, b.z + 3), new P(b.x + g + i * 3 - 2, b.y - 5, b.z + 3), Rope.Mul(.8)); } }
        // 逆さの背負い籠
        basket = true; Tier(.46, 1.42, .78, 1.24, Wicker.Mul(.96), 153 + Kind, 0); Tier(.74, 1.28, 1.0, .66, Wicker.Mul(1.08), 154 + Kind, 0); basket = false;
        Ring(.49, 1.42, 2, Rim); Ring(.76, 1.28, 1.2, Rim.Mul(.86));
        { P o = Spine(1.0); for (int i = 0; i < 14; i++) { double a = Math.PI * 2 * i / 14; Add(o.x + Math.Cos(a) * wide * .7, o.y, Math.Sin(a) * wide * .7); } Fill(Wicker.Mul(.7), Look.Flat); Ring(1.0, .68, 1.2, Rim); }
        for (int i = 0; i < 6; i++) { double a = -.9 + i * .36 + Vary(6, .2); P q = On(.98, Math.Cos(i * 2.1) * 6, 2), e = new P(q.x + Math.Sin(a) * (5 + Hash(i, 165) * 5), q.y + Math.Cos(a) * (4 + Hash(i, 166) * 5), q.z); Line(q, e, i % 2 == 0 ? Rim : Wicker.Mul(.7)); }   // ほつれた蔓
        for (int k = 0; k < 2; k++) { P q = On(.70, 15, -2 + k * 5), m = On(.48, 17 + sway * .4, -2 + k * 5), e = On(.30, 14 + sway, -1 + k * 5); Limb(q, m, 1.3, 1.3, Leather); Limb(m, e, 1.3, .9, Leather.Mul(1.2)); }   // 背負い紐
        Face(.66, 7.4, p.light);
        if (up) { P sh = On(.50, -3, 7); if (p.ba >= -.3) Sling(T, p.draw > .5); Sleeve(sh, hand, sway * .5); }
    }

    delegate P Along(double d, double w = 0);
    // 投石器（落とす武器の絵と同じ形：長い杖の先が二またで、革の受けに石を載せる）
    void Sling(Along T, bool loaded)
    {
        keep = true;
        P[] rod = { T(-20, .6), T(-8, -.5), T(4, .5), T(16, -.4), T(27, 0) }, l = { T(26), T(31, -5.4), T(41, -6.6) }, r = { T(26), T(31, 5.4), T(41, 6.6) };
        void Path(P[] a, double r0, double r1, Rgb k) { for (int i = 0; i + 1 < a.Length; i++) Limb(a[i], a[i + 1], Mix(r0, r1, i / (double)a.Length), Mix(r0, r1, (i + 1) / (double)a.Length), k); }
        Path(rod, 2.6, 2.6, Dark); Path(l, 2.4, 2.1, Dark); Path(r, 2.4, 2.1, Dark); Path(rod, 1.6, 1.6, Staff); Path(l, 1.5, 1.2, Staff.Mul(1.15)); Path(r, 1.5, 1.2, Staff);
        foreach (double d in new[] { -9.0, 8, 23 }) for (int k = 0; k < 2; k++) Limb(T(d + k * 2, -1.8), T(d + k * 2, 1.8), .8, .8, k == 0 ? Wrap : Wrap.Mul(.75));
        Limb(T(39, -6.4), T(41, -6.6), 1.4, 1.4, Wrap); Limb(T(39, 6.4), T(41, 6.6), 1.4, 1.4, Wrap);
        Line(T(39, -6), T(33.5, -2.5), Wrap); Line(T(39, 6), T(33.5, 2.5), Wrap); Limb(T(33.4, -2.6), T(33.4, 2.6), 1.8, 1.8, Leather);
        if (loaded) { Limb(T(36), T(36), 4, 4, Dark); Limb(T(36), T(36), 3.1, 3.1, Stone); }
        keep = false;
    }
}
