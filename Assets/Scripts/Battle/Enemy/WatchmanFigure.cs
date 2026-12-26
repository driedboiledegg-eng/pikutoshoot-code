using System;

// ★ 2026-12-26 見回り兵（C）。背の高い蓑の塊。灯りの竿は背中に縛り、両手を空けている（土台は LanternFigure）
//   ふだんは武器を蓑の中に隠し、構える時だけ合わせ目から出す。弓も槍も、流木を削った手作り
//   Pose：draw＝弓の引き／槍の突き出し、bx・by＝武器を持つ所（肩からのドット）、dy＝武器の傾き（下が正）、fy などの足は共通。open が .3 を超えたら武器が出る
public class WatchmanFigure : LanternFigure
{
    readonly bool spear;
    public WatchmanFigure(bool spear) { this.spear = spear; }
    public override float ShadowWidth => 36f;
    protected override double Stride => 10;
    static readonly Pose Calm = new Pose { hy = 20, lean = .1, nx = -4, fx = 5, ba = .1, light = 1, bx = 2, by = -8 };

    Pose Ready(double q, double rest)
    {
        Pose p = Calm; p.open = 1; p.nx = -9; p.fx = 10; p.draw = q; p.dy = rest;
        if (spear) { p.hy = 18.6 - Math.Max(0, q) * 1.4; p.lean = .16 + Math.Max(0, q) * .3; double c = Math.Cos(rest), s = Math.Sin(rest), at = 6 + q * 13; p.bx = c * at; p.by = -5 - s * at; p.ba = -.3 - Math.Max(0, q) * .2; }
        else { p.hy = 21; p.lean = .06 - .12 * q; p.bx = Math.Cos(rest) * 24; p.by = -4 - Math.Sin(rest) * 20; p.ba = -.32 - .06 * q; }
        return p;
    }

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) return Fall(i.dead);
        Shot o = new Shot { yaw = .61, pose = Calm }; Pose legs = Calm; double u = -1;
        if (i.walking) u = Feet(i.distance, 6, 3.5, ref legs);
        if (i.melee)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; double r = i.sinceStrike;
            if (r < .1) { o.pose = Ready(1, rest); o.sway = -4; o.speed = Snap; }                                         // 一気に突く
            else if (r < .22) { o.pose = Ready(.6, rest); o.speed = Normal; }
            else if (i.sinceAim < .07 && r > 1) { o.pose.open = .28; o.pose.hy = 18; o.sway = 3; o.speed = Quick; }        // 蓑がふくらむ
            else { o.pose = Ready(-.5, rest); o.sway = 1; o.speed = Normal + 4; }
            return o;
        }
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; double r = i.sinceRelease;
            if (r < .1) { o.pose = Ready(0, rest); o.pose.lean = -.1; o.pose.ba = -.16; o.release = 1; o.sway = 4; o.speed = Snap; }   // 放つ。背中の灯りが遅れて揺れる
            else if (r < .3) { o.pose = Ready(0, rest); o.release = .5; o.speed = Slow + 5; }
            else if (i.sinceAim < .08) { o.pose.open = .28; o.pose.hy = 17.6; o.sway = 3; o.speed = Quick; }
            else { o.pose = Ready(i.pull > .01 ? Ease(i.pull * 1.9) : 0, rest); o.speed = i.pull > .01 ? Normal + 4 : Slow; }
            if (u >= 0) { o.pose.nx = legs.nx; o.pose.ny = legs.ny; o.pose.fx = legs.fx; o.pose.fy = legs.fy; }
            return o;
        }
        if (i.sinceLower < .3 && u < 0) { o.pose.hy = 18.4; o.sway = i.sinceLower < .1 ? 3 : 0; o.speed = Slow + 5; return o; }
        if (u >= 0) { double side = Math.Cos(i.distance / Stride * Math.PI); o.pose = legs; o.pose.hy = 19.5 + Math.Sin(u * Math.PI); o.pose.lean = .15; o.pose.ba = .1 + .05 * side; o.yaw = .61 + .1 * side; o.sway = 2.4 * side; o.speed = Quick; return o; }
        o.speed = Slow + 2; double t = i.idle % 5.2; o.pose.hy = 20 + .4 * Math.Sin(i.idle * 1.9);
        if (t > 1.6 && t < 2.5) { o.yaw = .3; o.pose.head = -.12; } else if (t > 2.5 && t < 3.4) { o.yaw = .95; o.pose.head = -.12; }        // 左右を見回す
        return o;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 54, 14.5, sway);
        P sh = Spine(.62); double rest = p.dy; bool out_ = p.open > .3 && p.drop < .5;
        P hand = new P(sh.x + p.bx, sh.y + p.by, 3);
        Muzzle = spear ? At(sh.x + 6, sh.y) : At(hand.x + Math.Cos(rest) * 7, hand.y - Math.Sin(rest) * 7, hand.z);
        // 背中の竿と灯り（頭の後ろから上へ出て、前へしなる）
        P b = On(.4, 7, -5); P tip = Rod(new P(b.x, Math.Max(3, b.y), b.z), p.ba, 45, p.drop > .5 ? 0 : .72);
        Shoes(p);
        Tier(.05, 1.04, .46, .78, Straw.Mul(.8), 41, 8);
        Weeds(.4, .84, 10, 51, 18);
        Tier(.26, .98, .66, .62, Straw.Mul(.95), 42, 5);
        Weeds(.56, .8, 7, 61, 13);
        Tier(.47, .88, .98, .15, Straw.Mul(1.1), 43, 2);
        Head(.72, 1.02, 7, p.light);
        // 夜回りの印：貝を通した縄を、肩から斜めに掛ける
        P last = On(.6, -11, 5);
        for (int k = 0; k <= 7; k++) { double a = k / 7.0; P q = On(.6 - .13 * Math.Sin(a * Math.PI), Mix(-10.5, 10.5, a), 5 + 7 * Math.Sin(a * Math.PI)); Line(last, q, Rope); if (k % 2 == 1) { P s = new P(q.x, q.y - 2, q.z); Limb(s, s, 1.6, 1.3, Shell); } last = q; }
        if (out_)
        {
            keep = true; if (spear) DrawSpear(hand, rest); else DrawBow(hand, rest, p.draw, sh, shot.release); keep = false;
            // 武器を持つ所に蓑が掛かり、手は見せない
            P s0 = new P(sh.x + 3, sh.y + 1, 7), m = new P(hand.x, hand.y + 2.5, hand.z + 2); Anchor(s0);
            Add(s0.x, s0.y + 3, 6); Add(m.x + 1, m.y, m.z); Add(m.x + 2, m.y - 5, m.z); for (int k = 0; k < 6; k++) { double a = k / 5.0; Add(Mix(m.x - 1, s0.x - 5, a) + sway * .3, Mix(m.y - 9, s0.y - 15, a) - (k % 2) * 3, Mix(m.z, 8, a)); }
            Add(s0.x - 5, s0.y, 7); Fill(Straw.Mul(1.02), Look.Cloak);
        }
        Lantern(new P(tip.x, Math.Max(3, tip.y), tip.z), -sway * .1, 1.15, p.light);
        Lit(38);
    }

    void DrawSpear(P h, double rest)
    {
        double c = Math.Cos(rest), s = Math.Sin(rest); P S(double d, double w = 0) => new P(h.x + c * d + s * w, h.y - s * d + c * w, h.z);
        Limb(S(-22), S(30), 2.5, 2.5, Dark); P q = S(-22); for (int i = 1; i <= 6; i++) { P r = S(-22 + i * 8, (i % 2 == 0 ? .7 : -.4)); Limb(q, r, 1.4, 1.4, i % 2 == 0 ? new Rgb(134, 116, 92) : new Rgb(154, 136, 108)); q = r; }
        P n = S(25); Limb(n, S(28), 2, 2, Rope); Limb(S(28), S(37), 2.4, .5, new Rgb(206, 198, 176));   // 魚の骨を削った穂先
        Line(S(31), S(28.5, 4), new Rgb(180, 170, 148));
    }
    void DrawBow(P h, double rest, double pull, P sh, double release)
    {
        double ca = Math.Cos(rest), sa = Math.Sin(rest);
        P Bp(double s) { double n = -(s * s) * (6 + pull * 6) + 2 * (1 - s * s) + (s > .2 && s < .6 ? 1.2 : 0); return new P(h.x + sa * s * 24 + ca * n, h.y + ca * s * 24 - sa * n, h.z); }
        P q = Bp(-1); for (int i = -11; i <= 12; i++) { P r = Bp(i / 12.0); Limb(q, r, 2.7, 2.7, Dark); q = r; }   // 暗い縁（蓑に埋もれないように）
        q = Bp(-1); for (int i = -11; i <= 12; i++) { P r = Bp(i / 12.0); double w = Math.Abs(i) < 8 ? 1.7 : 1.2; Limb(q, r, w, w, Math.Abs(i) < 3 ? Shell : new Rgb(178, 160, 128)); q = r; }
        P t0 = Bp(1), t1 = Bp(-1); Rgb str = new Rgb(196, 190, 166);
        if (pull > .03) { P d = new P(h.x - ca * (4 + 15 * pull), h.y + sa * (4 + 15 * pull), h.z), e = new P(h.x + ca * 7, h.y - sa * 7, h.z); Line(t0, d, str); Line(d, t1, str); Line(d, e, new Rgb(206, 186, 140)); Limb(e, e, 1.3, 1.2, new Rgb(214, 208, 188)); }
        else Line(t0, t1, str);
    }
}
