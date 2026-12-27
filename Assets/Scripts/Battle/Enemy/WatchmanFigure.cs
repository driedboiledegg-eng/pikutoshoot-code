using System;

// ★ 2026-12-26 見回り兵の弓（C）。遠くを見張る役：細くて背が高く、長い竿で灯りを頭のずっと上に掲げる（土台は LanternFigure）
//   背中の矢の束が、魚の背びれに見える。弓はふだん蓑の中に隠し、構える時だけ出す
//   Pose：draw＝弓の引き、bx・by＝弓を持つ所（肩からのドット）、dy＝弓の傾き（下が正）。open が .3 を超えたら弓が出る
public class WatchmanFigure : LanternFigure
{
    public override float ShadowWidth => 30f;
    protected override double Stride => 11;
    static readonly Pose Calm = new Pose { hy = 20, lean = .05, nx = -4, fx = 5, ba = -.06, light = 1, bx = 2, by = -8 };

    static Pose Ready(double q, double rest)
    {
        Pose p = Calm; p.open = 1; p.nx = -8; p.fx = 9; p.draw = q; p.dy = rest; p.hy = 21; p.lean = .05 - .12 * q;
        p.bx = Math.Cos(rest) * 23; p.by = -4 - Math.Sin(rest) * 20; p.ba = -.1 - .05 * q; return p;
    }

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); if (i.dead < .3) { f.pose.ba = .25; f.pose.light = 1; } f.speed = Slow + 4; return f; }   // 長い竿が、遅れてゆっくり倒れる
        Shot o = new Shot { yaw = .61, pose = Calm }; Pose legs = Calm; double u = -1;
        if (i.walking) u = Feet(i.distance, 6, 3.5, ref legs);
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; double r = i.sinceRelease;
            if (r < .1) { o.pose = Ready(0, rest); o.pose.lean = -.1; o.pose.ba = .06; o.release = 1; o.sway = 5; o.speed = Snap; }   // 放つ。高い灯りが遅れて大きく揺れる
            else if (r < .3) { o.pose = Ready(0, rest); o.release = .5; o.speed = Slow + 5; }
            else if (i.sinceAim < .08) { o.pose.open = .28; o.pose.hy = 18; o.speed = Quick; }
            else { o.pose = Ready(i.pull > .01 ? Ease(i.pull * 1.9) : 0, rest); o.speed = i.pull > .01 ? Normal + 4 : Slow; }          // 引く間は灯りがぴたりと止まる
            if (u >= 0) { o.pose.nx = legs.nx; o.pose.ny = legs.ny; o.pose.fx = legs.fx; o.pose.fy = legs.fy; }
            return o;
        }
        if (i.sinceLower < .3 && u < 0) { o.pose.hy = 18.8; o.sway = i.sinceLower < .1 ? 3 : 0; o.speed = Slow + 5; return o; }
        if (u >= 0) { double side = Math.Cos(i.distance / Stride * Math.PI); o.pose = legs; o.pose.hy = 19.7 + .7 * Math.Sin(u * Math.PI); o.pose.lean = .1; o.pose.ba = -.06 + .04 * side; o.yaw = .61 + .07 * side; o.sway = 3 * side; o.speed = Quick; return o; }
        o.speed = Slow; double t = (i.idle + Kind * 1.7) % 5.6; o.pose.hy = 20 + .4 * Math.Sin(i.idle * 1.7 + Kind);
        if (t > 1.2 && t < 2.6) { o.yaw = .22; o.pose.head = -.14; o.sway = -1; } else if (t > 2.6 && t < 4) { o.yaw = 1; o.pose.head = -.14; o.sway = 1; }   // ゆっくり左右を見回す
        return o;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 60, 11.6, sway);
        P sh = Spine(.62); double rest = p.dy; P hand = new P(sh.x + p.bx, sh.y + p.by, 3);
        Muzzle = At(hand.x + Math.Cos(rest) * 7, hand.y - Math.Sin(rest) * 7, hand.z);
        P b = On(.34, 6, -5); P tip = Rod(new P(b.x, Math.Max(3, b.y), b.z), p.ba, 63 + Vary(5, 3), p.drop > .5 ? 0 : .6);
        // 背びれに見える矢の束
        keep = true;
        for (int i = 0; i < 6; i++)
        {
            double a = -.12 - i * .2 - p.lean - p.drop * .5 + sway * .015, L = 21 - i * 1.6 + Hash(i, 71) * 3; P q = On(.62 - i * .035, 6 + i * .5, -4), e = new P(q.x + Math.Sin(a) * L, q.y + Math.Cos(a) * L, q.z);
            P f = new P(q.x + Math.Sin(a) * (L - 6), q.y + Math.Cos(a) * (L - 6), q.z); Line(q, f, Pole); Limb(f, e, 1.7, 1, i % 2 == 0 ? Bone.Mul(.7) : Bone.Mul(.5));
        }
        keep = false;
        Shoes(p);
        Tier(.05, 1.04, .44, .8, Straw.Mul(.8), 41 + Kind, 7);
        Weeds(.38, .86, 8, 51, 18);
        Tier(.25, .98, .66, .64, Straw.Mul(.95), 42 + Kind, 4);
        Weeds(.56, .8, 5, 61, 13);
        Tier(.47, .88, .98, .15, Straw.Mul(1.1), 43 + Kind, 2);
        Head(.75, 1.02, 6.2, p.light);
        Cord(.6, .13, .78, 3);
        if (p.open > .3 && p.drop < .5) { keep = true; DrawBow(hand, rest, p.draw); keep = false; Sleeve(sh, hand, sway); }
        Lantern(new P(tip.x, Math.Max(3, tip.y), tip.z), -sway * .1, 1.15, p.light);
        Lit(46);
    }

    void DrawBow(P h, double rest, double pull)
    {
        double ca = Math.Cos(rest), sa = Math.Sin(rest);
        P Bp(double s) { double n = -(s * s) * (6 + pull * 6) + 2 * (1 - s * s) + (s > .2 && s < .6 ? 1.2 : 0); return new P(h.x + sa * s * 24 + ca * n, h.y + ca * s * 24 - sa * n, h.z); }
        P q = Bp(-1); for (int i = -11; i <= 12; i++) { P r = Bp(i / 12.0); Limb(q, r, 2.7, 2.7, Dark); q = r; }   // 暗い縁（蓑に埋もれないように）
        q = Bp(-1); for (int i = -11; i <= 12; i++) { P r = Bp(i / 12.0); double w = Math.Abs(i) < 8 ? 1.8 : 1.4; int n = Math.Abs(i);
            Rgb k = n < 3 ? (i % 2 == 0 ? new Rgb(140, 70, 50) : new Rgb(94, 48, 38)) : n == 6 || n == 7 ? (i % 2 == 0 ? Rope : Rope.Mul(.7)) : n > 10 ? Bone : new Rgb(172, 140, 96).Mul(n == 4 || n == 9 ? .74 : 1);   // 握りの革・巻いた縄・骨の弓はず・木目
            Limb(q, r, w, w, k); q = r; }
        q = Bp(-.82); for (int i = -8; i <= 10; i++) { P r = Bp(i / 12.0); if (Math.Abs(i) > 2 && i % 4 != 0) Line(new P(q.x + ca * .9, q.y + .5, q.z), new P(r.x + ca * .9, r.y + .5, r.z), new Rgb(224, 196, 146)); q = r; }   // 弓の背に当たる光
        P t0 = Bp(1), t1 = Bp(-1); Rgb str = new Rgb(196, 190, 166);
        if (pull > .03) { P d = new P(h.x - ca * (4 + 15 * pull), h.y + sa * (4 + 15 * pull), h.z), e = new P(h.x + ca * 7, h.y - sa * 7, h.z); Line(t0, d, str); Line(d, t1, str); Line(d, e, new Rgb(206, 186, 140)); P e0 = new P(h.x + ca * 3, h.y - sa * 3, h.z); Limb(e0, e, 2, .7, new Rgb(214, 208, 188)); }
        else Line(t0, t1, str);
    }
}
