using System;

// ★ 2026-12-26 見回りの長（B。0 章 3 面のボス）。見回り兵の弓と同じ土台で、ひと回り大きく幅が広い（土台は LanternFigure）
//   見える姿：背に大きな光を負った、深海の主。灯りの前に黒い影が立つ
//   本当の姿：村でいちばん大きい灯りを、背負子の横木に下げて背負う見回りの頭。腰に角笛
//   弓を引くほど背の灯りが強くなり、放つと一瞬暗くなって大きく揺れる（撃つ前ぶれ）
public class WatchChiefFigure : LanternFigure
{
    public override float ShadowWidth => 46f;
    public override bool Heavy => true;
    protected override double Stride => 13;
    const double Tall = 76, Wide = 20;
    static readonly Pose Calm = new Pose { hy = 20, lean = .1, nx = -6, fx = 7, light = .82, bx = 3, by = -8 };

    static Pose Ready(double q, double rest)
    {
        Pose p = Calm; p.open = 1; p.nx = -11; p.fx = 12; p.draw = q; p.dy = rest; p.hy = 20.6 - q * .6; p.lean = .1 - .14 * q; p.light = .82 + .18 * q;
        p.bx = Math.Cos(rest) * 30; p.by = -5 - Math.Sin(rest) * 25; p.ba = -.07 * q; return p;
    }

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) return Fall(i.dead);
        Shot o = new Shot { yaw = .61, pose = Calm }; Pose legs = Calm; double u = -1;
        if (i.walking) u = Feet(i.distance, 7, 4, ref legs);
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; double r = i.sinceRelease;
            if (r < .1) { o.pose = Ready(0, rest); o.pose.lean = -.08; o.pose.light = .4; o.release = 1; o.sway = 7; o.speed = Snap; }
            else if (r < .35) { o.pose = Ready(0, rest); o.pose.light = .55; o.release = .5; o.speed = Slow; }
            else if (i.sinceAim < .1) { o.pose.open = .28; o.pose.hy = 17.6; o.speed = Quick; }
            else { o.pose = Ready(i.pull > .01 ? Ease(i.pull * 1.9) : 0, rest); o.speed = i.pull > .01 ? Normal : Slow; }
            if (u >= 0) { o.pose.nx = legs.nx; o.pose.ny = legs.ny; o.pose.fx = legs.fx; o.pose.fy = legs.fy; }
            return o;
        }
        if (i.sinceLower < .3 && u < 0) { o.pose.hy = 18.8; o.sway = i.sinceLower < .1 ? 4 : 0; o.speed = Slow + 4; return o; }
        if (u >= 0)   // 重い歩き：1 歩ごとに沈み、背の灯りが遅れて振れる
        { double side = Math.Cos(i.distance / Stride * Math.PI); o.pose = legs; o.pose.hy = 19.2 + 1.1 * Math.Sin(u * Math.PI); o.pose.lean = .16; o.pose.ba = .05 * side; o.sway = 3 * side; o.speed = Normal; return o; }
        o.speed = Slow; o.pose.hy = 20 + .5 * Math.Sin(i.idle * 1.3); o.pose.light = .82 + .06 * Math.Sin(i.idle * 2.1);
        double t = i.idle % 6.4; if (t > 2 && t < 3.6) { o.yaw = .3; o.pose.head = -.1; } else if (t > 4 && t < 5) { o.pose.head = .12; }
        return o;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, Tall, Wide, sway);
        P sh = Spine(.62); double rest = p.dy; P hand = new P(sh.x + p.bx, sh.y + p.by, 5);
        Muzzle = At(hand.x + Math.Cos(rest) * 8, hand.y - Math.Sin(rest) * 8, hand.z);
        bool up = p.drop < .5;
        // 背負子：左右の柱 2 本と、頭の上の横木。真ん中から大きな灯りを下げる
        double a = p.ba - leanNow * .4, top = up ? 112 * (.3 + .7 * p.hy / 20) : 22;
        P Post(double side, double u) { P b = On(.16, 8, 0); double c = Math.Cos(Yaw), n = Math.Sin(Yaw), h = Mix(b.y, top, u); return new P(b.x + 1 + Math.Sin(a) * (h - b.y) - side * c, h, b.z - 7 + side * n); }
        for (int s = -1; s <= 1; s += 2)
        {
            P q = Post(s * 15, 0); for (int i = 1; i <= 8; i++) { P r = Post(s * 15, i / 8.0); Limb(q, r, 2.4, 2.3, i % 4 == 0 ? Rope : Pole.Mul(.8)); q = r; }
        }
        for (int k = 0; k < 2; k++) { double u = k == 0 ? .97 : .5; P l = Post(-19, u), r = Post(19, u + (k == 0 ? .02 : 0)); Limb(l, r, 2.2, 2.2, Pole.Mul(k == 0 ? 1 : .7)); }
        for (int s = -1; s <= 1; s += 2) { P k = Post(s * 15, .97); Limb(new P(k.x, k.y - 2, k.z + 1), new P(k.x, k.y + 2, k.z + 1), 3.2, 3.2, Rope); P e = Post(s * 18, .97); for (int j = 0; j < 3; j++) Line(new P(e.x + j - 1, e.y - 2, e.z), new P(e.x + j - 1 + sway * .2, e.y - 9 - 4 * Hash(j, s + 9), e.z), j == 1 ? WeedLight : Weed); }
        P hook = Post(0, .97); Lantern(new P(hook.x, Math.Max(3, hook.y), hook.z + 1), -sway * .07, 2.7, p.light);
        // 横に寝かせた矢の束（左右に張り出し、ひれに見える）
        keep = true;
        for (int i = 0; i < 7; i++) { double b = .75 + i * .13, L = 25 - Math.Abs(i - 3) * 2; P q = On(.5 + i * .008, 10, -5), e = new P(q.x - Math.Sin(b) * L, q.y + Math.Cos(b) * L, q.z), f = new P(q.x - Math.Sin(b) * (L - 7), q.y + Math.Cos(b) * (L - 7), q.z); Line(q, f, Pole); Limb(f, e, 1.8, 1.1, Bone.Mul(i % 2 == 0 ? .7 : .5)); }
        keep = false;
        Shoes(p);
        Tier(.04, 1.08, .4, .9, Straw.Mul(.72), 81, 9);
        Weeds(.36, .95, 11, 91, 22);
        Tier(.22, 1.04, .62, .76, Straw.Mul(.86), 82, 6);
        Weeds(.52, .92, 8, 95, 17);
        Tier(.42, 1.02, .82, .5, Straw.Mul(1), 83, 4);
        Tier(.58, .8, .99, .16, Straw.Mul(1.12), 84, 2);
        Head(.77, 1.02, 7.6, p.light);
        Cord(.56, .15, .84, 5);
        // 角笛：腰の前に下げる
        keep = true; P w = On(.33, -7, Wide * .92), m = new P(w.x + 5, w.y - 5, w.z + 1), g = new P(w.x + 12, w.y - 3, w.z + 1);
        if (up) { Limb(w, m, 1.4, 2.4, Bone.Mul(.8)); Limb(m, g, 2.4, 3.8, Bone); Limb(g, new P(g.x + 1, g.y + .5, g.z + 1), 2.2, 2, Dark); }
        if (p.open > .3 && up) { DrawBow(hand, rest, p.draw); keep = false; Sleeve(sh, hand, sway); }
        keep = false; Lit(62);
    }

    void DrawBow(P h, double rest, double pull)
    {
        const double L = 32; double ca = Math.Cos(rest), sa = Math.Sin(rest);
        P Bp(double s) { double n = -(s * s) * (8 + pull * 8) + 2.4 * (1 - s * s); return new P(h.x + sa * s * L + ca * n, h.y + ca * s * L - sa * n, h.z); }
        for (int k = 0; k < 2; k++)
        {
            P q = Bp(-1);
            for (int i = -15; i <= 16; i++) { P r = Bp(i / 16.0); double w = Math.Abs(i) < 9 ? 2.3 : 1.5; if (k == 0) Limb(q, r, w + 1, w + 1, Dark); else Limb(q, r, w, w, Math.Abs(i) < 4 ? Bone : Math.Abs(i) % 5 == 0 ? Rope : new Rgb(168, 146, 112)); q = r; }
        }
        P t0 = Bp(1), t1 = Bp(-1); Rgb str = new Rgb(196, 190, 166);
        if (pull > .03) { P d = new P(h.x - ca * (5 + 18 * pull), h.y + sa * (5 + 18 * pull), h.z), e = new P(h.x + ca * 9, h.y - sa * 9, h.z); Line(t0, d, str); Line(d, t1, str); Limb(d, e, 1, 1, Bone); }
        else Line(t0, t1, str);
    }
}
