using System;

// ★ 2026-12-26 狐（1 章 2〜4・9〜12 面、0 章、2 章）。四本足の動物
//   ・枯れ葉色のくすんだ細い体、ひざから下と顔は黒く沈み、白い点の目だけが見える。大きすぎる耳、長い足、ばらけた太いしっぽ
//   ・動き：軽い駆け足で斜めに走る → ぴたりと止まり、首をかしげてこちらを見る。化かしだけは予告なので、低く伏せてしっぽを立てて大きく振る → くるっと回って跳ぶ
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、head＝首の上げ下げ、nx・ny・fx・fy＝足の運び（BallFigure.Gait）、bx・by＝頭の突き出し、
//     dx＝首のかしげ、ba＝しっぽの上がり（0〜1）、sway＝しっぽの横振れ、light＝まぶた（1 で閉じる）
public class FoxFigure : BallFigure
{
    public override float ShadowWidth => 34f;
    protected override double Stride => 12;
    const double Front = .86;
    public override double TurnYaw => Front;
    public override bool FacesTravel => true;
    public override double Cycle(double pace) => Clamp(20 + 8 * pace, 24, 48);

    static readonly Rgb[] Fur = Ramp(0x4b3323, 0x7f5a3c, 0xa98560);
    static readonly Rgb[] Cream = Ramp(0x6f624f, 0xa3957a, 0xc9bd9e);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 16.5, ba = .3, head = -.1 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 3, phase = i.phase };
        if (i.dead >= 0) { o.pose.hy = 6; o.pose.head = -.6; o.pose.ba = 0; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.trick > 0)   // 化かしの構え：前を低く伏せ、しっぽを立てて大きく振る
        {
            double w = Ease(i.trick * 1.6);
            o.pose.hy -= 4.5 * w; o.pose.lean = -.2 * w; o.pose.head = -.1 * w; o.pose.ba = .3 + .7 * w; o.sway = Math.Sin(i.time * 11) * 7 * w; o.speed = Normal;
            return o;
        }
        if (i.sinceTrick < .5)   // くるっと回って跳ぶ
        {
            double q = Clamp(i.sinceTrick / .45);
            o.yaw = Front + 2 * Math.PI * q; o.pose.jump = 13 * Math.Sin(Math.PI * q); o.pose.ba = .8; o.pose.hy += 1; o.speed = Snap;
            return o;
        }
        if (i.sinceTrick < 1.15 && !i.walking) { o.pose.dx = i.sinceTrick < .66 ? 0 : .62; o.pose.head = .1; o.pose.ba = .5; o.speed = Quick; return o; }   // 化けた後：何食わぬ顔で、写しと一緒に首をかしげる
        if (i.bite >= 0)   // 身を引いて、頭を突き出す
        {
            if (i.bite < .55) { double w = Ease(i.bite / .42); o.pose.hx = -4 * w; o.pose.hy -= 2.5 * w; o.pose.bx = -2 * w; o.pose.head = -.15 * w; o.pose.ba = .3 + .3 * w; o.speed = Normal; }
            else if (i.bite < .74) { o.pose.hx = 6; o.pose.bx = 4; o.pose.by = -2; o.pose.ba = .15; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.walking || i.rush)
        {
            double run = Ease((i.pace - 1.1) / .8);
            Stepping(ref o.pose, run, Mix(.46, .28, run), Cycle(i.pace), Size);
            o.yaw = Heading(Front, i.climb, run); o.pose.hy -= 1.5 * run; o.pose.head = -.1 - .25 * run; o.pose.ba = Mix(.34, .42, run); o.sway = Math.Sin(i.phase * 2 * Math.PI) * 1.8; o.speed = Quick;
        }
        else   // 止まって、首をかしげる
        {
            double q = i.idle % 2.6; o.pose.dx = q < .12 ? 0 : q < 1.3 ? .5 : -.42; o.pose.head = .1; o.sway = Math.Sin(i.time * 1.7) * 2.4; if (q % 1.3 < .4) o.speed = Quick;
        }
        if (i.time % 4.6 < .12) o.pose.light = 1;
        return o;
    }

    static Rgb FurSkin(double a, double b, double c, double t) => Flat(Fur, t);
    static Rgb BodySkin(double a, double b, double c, double t) => b < -.55 ? Flat(Cream, t) : Flat(Fur, t);
    static Rgb CreamSkin(double a, double b, double c, double t) => Flat(Cream, t + .3);

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); BeginBalls();
        double run = p.ny * p.nx, w = shot.phase * 2 * Math.PI, ext = -Math.Cos(w + .5) * run, trot = (1 - p.ny) * p.nx; bool down = p.drop > .5;
        double J = p.jump + 3.6 * Math.Max(0, -ext) + 1.5 * trot * Math.Abs(Math.Sin(w)), hy = p.hy, lean = p.lean + .13 * run * Math.Sin(w - .3), cl = Math.Cos(lean), sl = Math.Sin(lean);
        P C(double f, double h, double z = 0) { f *= 1 + .14 * ext; return new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z); }

        // しっぽ：太く、毛がばらける。駆けると後ろへ流れて波打つ
        P t0 = C(-11, 1.5); double up = p.ba;
        for (int k = 0; k <= 9; k++)
        {
            double u = k / 9.0, r = 1.6 + 3.1 * Math.Sin(Math.PI * Math.Pow(u, .95) * .94);
            P q = new P(t0.x - 23 * u * (1 - .5 * up), Math.Max(r, t0.y + (-9 + 27 * up) * u + (up - .3) * 5 * u * u + 3 * run * u * Math.Sin(w - 3 * u)), sway * u * u);
            Dot(q, r, u > .64 ? CreamSkin : FurSkin);
            if (k > 2) for (int s = -1; s <= 1; s += 2) Lock(q, new P(q.x - 5.5, Math.Max(.6, q.y - 3.4 + (k % 3) * 1.6), q.z + s * 3.6), 2, u > .6 ? Cream : Fur, k);
        }
        // 足 4 本：長くて細い。ひざから下は黒い
        for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++)
        {
            Gait(p, shot.phase, e == 0, s > 0, 4.5 + 2 * p.ny, out double mx, out double my);
            P hip = C(e == 0 ? 8 : -8.5, -1.5, s * 3), foot = down ? new P(hip.x + (e == 0 ? 7 : -5), 1.6, s * 6) : new P((e == 0 ? 8 : -9) + mx + p.hx * .4, 1.4 + my + J * (e == 0 ? .95 : .88), s * 3.4);
            double bend = my * .35; P knee = new P(Mix(hip.x, foot.x, .5) + (e == 0 ? .6 + bend : -1.8 - bend * .4), Mix(hip.y, foot.y, .46), Mix(hip.z, foot.z, .5));
            Bone(hip, knee, e == 0 ? 2.6 : 3.5, 1.6, FurSkin); Bone(knee, foot, 1.5, 1.2, NightSkin);
            Ball(new P(foot.x + 1.2, foot.y - .1, foot.z), 2.4, 1.3, 1.5, 0, 0, NightSkin);
        }
        // 胴：腰・腹・胸
        Ball(C(-7, .2), 6.8, 5.6, 4.9, lean, 0, FurSkin);
        Ball(C(0, .6), 10, 4.1, 3.9, lean, 0, BodySkin);
        Ball(C(7.2, .4), 5.8, 6, 5, lean, 0, FurSkin);
        Ball(C(9.6, -.4), 4.6, 5.2, 4, lean, 0, CreamSkin);

        for (int s = -1; s <= 1; s += 2)   // 垂れた毛の束と、逆立った背
        {
            for (int k = 0; k < 5; k++) { double f = 9.5 - k * 4.2, l = Mix(8, 4, k / 4.0) * (k % 2 == 0 ? 1 : .74); Lock(C(f, 3, s * 3.8), C(f - 2.6 - 2 * run, 3 - l, s * 4.8), 2.3, Fur, k); }
            for (int k = 0; k < 3; k++) Lock(C(9 - k * 4.4, 4.4 - k * .3, s * 1.6), C(4.6 - k * 4.6, 6.6 - k * .7, s * 2.8), 1.9, Fur, k + 1);
        }

        // 首と頭：黒い顔。首ごとかしげる（roll）
        double roll = p.dx, cr = Math.Cos(roll), sr = Math.Sin(roll);
        P hd = new P(C(16, 0).x + p.bx, Math.Max(5.5, C(16, 7).y + p.by + p.head * 10), roll * 3);
        P H(double f, double h, double z) => new P(hd.x + f, hd.y + h * cr + z * sr, hd.z + z * cr - h * sr);
        Bone(C(8.5, 2.5), new P(hd.x - 2.5, hd.y - 1.5, hd.z), 4.2, 3.2, FurSkin);
        for (int k = 0; k < 7; k++) { double q = (k + .5) * 2 * Math.PI / 7, u = Math.Cos(q), z = Math.Sin(q); Lock(H(-2, u * 2.6, z * 3), H(-8, u * 5 - 2.8, z * 5.6), 2.2, u < -.2 ? Cream : Fur, k); }
        for (int s = -1; s <= 1; s += 2)   // 耳：大きすぎる三角。内側は暗い
        {
            double lay = down || p.bx > 2 ? 4 : run * 2.4;
            for (int k = 0; k <= 7; k++) { double u = k / 7.0; Ball(H(-1.4 - u * (1.4 + lay), 2.6 + u * (9.2 - lay * 1.1), s * (2.9 + u * 2.3)), Mix(1.9, .6, u), 1.4, Mix(3.3, .6, u), 0, 0, (a, b, c, t) => u > .7 || a > .3 && Math.Abs(c) < .7 ? NightSkin(a, b, c, t) : Flat(Fur, t)); }
        }
        Ball(hd, 5, 4.3, 5, 0, 0, (a, b, c, t) => a < -.3 ? Flat(Fur, t) : NightSkin(a, b, c, t));
        Ball(H(5.8, -1.7, 0), 5.8, 1.8, 1.9, -.16, 0, NightSkin);
        if (p.light < .5) for (int s = -1; s <= 1; s += 2) Dot(H(3.6, .8, s * 2.7), 1.15, (a, b, c, t) => Stare);
        Ink();
        P e1 = H(4.6, .8, 2.8), e2 = H(4.6, .8, -2.8); Eye = At(e1.x, e1.y, e1.z); Eye2 = At(e2.x, e2.y, e2.z);
        Muzzle = At(hd.x + 11, hd.y - 2, 0);
    }
}
