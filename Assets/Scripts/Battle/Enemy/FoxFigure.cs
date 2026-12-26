using System;

// ★ 2026-12-26 狐（1 章 2〜4・9〜12 面、2 章）。蛙と同じ、ざっくりした動物（docs/WORLD_DECISIONS.md「C・D の敵はこのくらいで止める」）
//   ・狐色の細い体、クリーム色のあごと胸、黒っぽい足と耳の先、体の半分ほどある太いしっぽ。毛並み・牙・瞳の色は描かない
//   ・動き：足を対角に出して小走り・頭を突き出してかみつく。化かしだけは予告なので、低く伏せてしっぽを立てて大きく振る → くるっと回って跳ぶ
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、head＝首の上げ下げ、nx・ny／fx・fy＝対角の足の組、bx・by＝頭の突き出し、
//     ba＝しっぽの上がり（0〜1）、sway＝しっぽの横振れ、light＝まぶた（1 で閉じる）
public class FoxFigure : BallFigure
{
    public override float ShadowWidth => 34f;
    protected override double Stride => 12;
    const double Front = .86;
    public override double TurnYaw => Front;

    static readonly Rgb[] Fur = Ramp(0x64432c, 0x9c6a40, 0xbd8f60);
    static readonly Rgb[] Cream = Ramp(0x9c8a6c, 0xd0c09c, 0xe6dabb);
    static readonly Rgb[] Dark = Ramp(0x2a201a, 0x44342a, 0x5f4a3a);
    static readonly Rgb Black = new Rgb(24, 19, 15), Glint = new Rgb(238, 226, 190);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 14.5, ba = .3 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 3 };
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
        if (i.bite >= 0)   // 身を引いて、頭を突き出す
        {
            if (i.bite < .55) { double w = Ease(i.bite / .42); o.pose.hx = -4 * w; o.pose.hy -= 2.5 * w; o.pose.bx = -2 * w; o.pose.head = -.15 * w; o.pose.ba = .3 + .3 * w; o.speed = Normal; }
            else if (i.bite < .74) { o.pose.hx = 6; o.pose.bx = 4; o.pose.by = -2; o.pose.ba = .15; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.walking) { double u = Feet(i.distance, 6, 3.4, ref o.pose); o.pose.hy += .9 * Math.Sin(u * Math.PI); o.pose.ba = .42; o.sway = Math.Sin(i.distance / Stride * Math.PI) * 1.6; o.speed = Quick; }
        else { if (i.idle % 2.8 > 1.4) o.pose.hy += .5; o.sway = Math.Sin(i.time * 1.7) * 2.4; }
        if (i.time % 4.6 < .12) o.pose.light = 1;
        return o;
    }

    static Rgb FurSkin(double a, double b, double c, double t) => Flat(Fur, t);
    static Rgb BodySkin(double a, double b, double c, double t) => b < -.55 ? Flat(Cream, t) : Flat(Fur, t);
    static Rgb CreamSkin(double a, double b, double c, double t) => Flat(Cream, t + .3);
    static Rgb DarkSkin(double a, double b, double c, double t) => Flat(Dark, t);
    static Rgb NoseSkin(double a, double b, double c, double t) => Black;

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); BeginBalls();
        double J = p.jump, hy = p.hy, cl = Math.Cos(p.lean), sl = Math.Sin(p.lean); bool down = p.drop > .5;
        P C(double f, double h, double z = 0) => new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z);

        // しっぽ：付け根から後ろへ下がり、太くなって、先は細くクリーム色
        P t0 = C(-11, 1.5); double up = p.ba;
        for (int k = 0; k <= 9; k++)
        {
            double u = k / 9.0, r = 1.8 + 3.9 * Math.Sin(Math.PI * Math.Pow(u, .95) * .94);
            P q = new P(t0.x - 23 * u * (1 - .5 * up), Math.Max(r, t0.y + (-9 + 27 * up) * u + (up - .3) * 5 * u * u), sway * u * u);
            Dot(q, r, u > .64 ? CreamSkin : FurSkin);
        }
        // 足 4 本：ももから細い足先へ。下半分は黒っぽい
        for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++)
        {
            bool near = (s > 0) == (e == 0); double mx = near ? p.nx : p.fx, my = near ? p.ny : p.fy;
            P hip = C(e == 0 ? 8 : -8.5, -1.5, s * 3.2), foot = down ? new P(hip.x + (e == 0 ? 7 : -5), 1.6, s * 6) : new P((e == 0 ? 8 : -9) + mx * .8 + p.hx * .4, 1.5 + my + J * (e == 0 ? 1 : .92), s * 3.8);
            P knee = new P(Mix(hip.x, foot.x, .5) + (e == 0 ? .6 : -1.6), Mix(hip.y, foot.y, .5), Mix(hip.z, foot.z, .5));
            Bone(hip, knee, e == 0 ? 2.8 : 3.8, 2, FurSkin); Bone(knee, foot, 1.9, 1.5, DarkSkin);
            Ball(new P(foot.x + 1.2, foot.y - .1, foot.z), 2.5, 1.5, 1.7, 0, 0, DarkSkin);
        }
        // 胴：腰・腹・胸
        Ball(C(-7, .2), 6.8, 5.6, 4.9, p.lean, 0, FurSkin);
        Ball(C(0, 0), 10, 5.1, 4.6, p.lean, 0, BodySkin);
        Ball(C(7.2, .4), 5.8, 6, 5, p.lean, 0, FurSkin);
        Ball(C(9.6, -.4), 4.6, 5.2, 4, p.lean, 0, CreamSkin);

        // 首と頭
        double hu = p.head * 10;
        P hd = new P(C(15.5, 0).x + p.bx, Math.Max(5.5, C(15.5, 8.5).y + p.by + hu), 0);
        Bone(C(8.5, 2.5), new P(hd.x - 2, hd.y - 1.5, 0), 4.4, 3.8, FurSkin);
        for (int s = -1; s <= 1; s += 2)   // 耳：大きな三角。先は黒い
        {
            double lay = down || p.bx > 2 ? 3.5 : 0;
            for (int k = 0; k <= 6; k++) { double u = k / 6.0; Ball(new P(hd.x - 1.6 - u * (1.2 + lay), hd.y + 3.4 + u * (6.8 - lay * 1.2), s * (3.3 + u * 1.7)), Mix(2.2, .7, u), 1.5, Mix(3.5, .8, u), 0, 0, u > .72 ? DarkSkin : (a, b, c, t) => a > .35 ? Flat(Dark, t) : Flat(Fur, t)); }
        }
        Ball(hd, 5.4, 4.7, 5.9, 0, 0, (a, b, c, t) =>
        {
            if (b < -.18 + .1 * Math.Abs(c)) return Flat(Cream, t + 1.2);   // ほおとあご
            return Flat(Fur, t);
        });
        Ball(new P(hd.x + 5.6, hd.y - 1.7, 0), 5, 2.1, 2.3, -.14, 0, (a, b, c, t) => b < .05 ? Flat(Cream, t + 1.4) : Flat(Fur, t));
        Dot(new P(hd.x + 10.3, hd.y - 1.9, 0), 1.35, NoseSkin);
        for (int s = -1; s <= 1; s += 2)
            Ball(new P(hd.x + 3.6, hd.y + .9, s * 3.1), 1.5, 1.6, 1.5, 0, 0, (a, b, c, t) => p.light > .5 ? Flat(Fur, 1) : b > .45 && a > .1 ? Glint : Black);
        Eye = At(hd.x + 4.6, hd.y + .9, 3.1); Eye2 = At(hd.x + 4.6, hd.y + .9, -3.1);
        Muzzle = At(hd.x + 11, hd.y - 2, 0);
    }
}
