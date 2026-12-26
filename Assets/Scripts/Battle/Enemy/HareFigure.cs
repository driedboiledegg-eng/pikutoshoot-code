using System;

// ★ 2026-12-26 野うさぎ（0 章・1 章・2 章）。蛙と同じ、ざっくりした動物
//   ・丸い背、大きな後ろ足、長い耳（先は黒い）、クリーム色の腹としっぽ。毛並みは描かない
//   ・動き：ぴょんと跳んで進む・体ごとぶつかる。「よけ」を持つ間は耳がぴんと立ち、使った後は寝る（今の決まりのまま）
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、head＝耳（1＝ぴんと立つ、0＝ふつう、-1＝寝る）、
//     ba＝体の伸び（0〜1。跳ぶ時）、open＝丸まる、light＝まぶた
public class HareFigure : BallFigure
{
    public override float ShadowWidth => 25f;
    protected override double Stride => 22;
    const double Front = .9;
    public override double TurnYaw => Front;

    static readonly Rgb[] Fur = Ramp(0x35281f, 0x5e4836, 0x8b6f55);
    static readonly Rgb[] Cream = Ramp(0x9a8d77, 0xd2c7ae, 0xe9e0c9);
    static readonly Rgb[] Dark = Ramp(0x241d19, 0x382e28, 0x4e4239);
    static readonly Rgb Black = new Rgb(24, 19, 15), Glint = new Rgb(238, 226, 190);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Sit = new Pose { hy = 9, lean = .22 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Sit, yaw = Front, speed = Slow + 5 };
        o.pose.head = i.ear;
        if (i.dead >= 0) { o.pose.hy = 5.5; o.pose.lean = 0; o.pose.head = -1; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.sinceHop < .4)   // 脱兎：丸まって横へ跳ぶ
        {
            double q = Clamp(i.sinceHop / .38);
            o.pose.jump = 11 * Math.Sin(Math.PI * q); o.pose.open = 1; o.pose.head = -1; o.speed = Snap; return o;
        }
        if (i.bite >= 0)   // 身を沈めて、体ごとぶつかる
        {
            if (i.bite < .5) { double w = Ease(i.bite / .4); o.pose.hx = -3 * w; o.pose.hy -= 2 * w; o.pose.lean = .22 - .12 * w; o.pose.head = Mix(i.ear, -.7, w); o.speed = Normal; }
            else if (i.bite < .74) { double q = (i.bite - .5) / .24; o.pose.hx = 7; o.pose.jump = 6 * Math.Sin(Math.PI * q); o.pose.ba = 1; o.pose.lean = .05; o.pose.head = -.8; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.walking)   // 1 跳びの 7 割は宙にいる。着く時に体が縮む
        {
            double s = i.distance / Stride, u = s - Math.Floor(s), q = Clamp(u / .72);
            if (u < .72) { o.pose.jump = 6.5 * Math.Sin(Math.PI * q); o.pose.ba = Math.Sin(Math.PI * Math.Min(1, q * 1.25)); o.pose.lean = .3 - .45 * q; o.pose.head = Math.Min(i.ear, -.25); }
            else { o.pose.hy -= 1.3; o.pose.lean = .16; }
            o.speed = Snap;
            return o;
        }
        if (i.idle % 3.2 > 2.5) { o.pose.lean = .5; o.pose.hy += 1.5; o.pose.head = Math.Max(i.ear, .8); }   // ときどき伸び上がって、あたりをうかがう
        if (i.time % 3.9 < .12) o.pose.light = 1;
        return o;
    }

    static Rgb FurSkin(double a, double b, double c, double t) => Flat(Fur, t);
    static Rgb BodySkin(double a, double b, double c, double t) => b < -.38 ? Flat(Cream, t + .8) : Flat(Fur, t);
    static Rgb CreamSkin(double a, double b, double c, double t) => Flat(Cream, t + .4);

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double _); BeginBalls();
        double J = p.jump, hy = p.hy, cl = Math.Cos(p.lean), sl = Math.Sin(p.lean), ext = p.ba * (1 - p.open), curl = p.open; bool down = p.drop > .5; double low = down ? .72 : 1;
        P C(double f, double h, double z = 0) => new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z);

        Dot(C(-10.5 - ext * 1.5, 1), 2.7, CreamSkin);
        for (int s = -1; s <= 1; s += 2)   // 後ろ足：丸いももと、長い足先
        {
            Ball(C(-5 - ext * 2, -1.6, s * 4.6), 5.6, 5.2 * low, 3.1, p.lean, 0, FurSkin);
            P f0 = new P(p.hx - 5 - ext * 9 + curl * 4, 1.5 + J * (1 - ext * .1), s * 5.4);
            if (ext > .15) Bone(C(-7, -3, s * 4.8), f0, 2.4, 1.6, FurSkin);
            Ball(new P(f0.x + 1, f0.y, f0.z), 4.4, 1.5, 1.8, ext * .7, 0, FurSkin);
        }
        Ball(C(-2.5, .4), 9.4 + ext * 2 - curl, (7.6 - ext) * low, 6.2, p.lean, 0, BodySkin);
        Ball(C(4.6 + ext * 1.4, -.4), 5.4, 5.6 * low, 4.8, p.lean, 0, BodySkin);
        for (int s = -1; s <= 1; s += 2)   // 前足：細い 1 本
        {
            P f1 = new P(p.hx + 6.5 + ext * 7 - curl * 3, 1.3 + J * (1 + ext * .1), s * 2.6);
            Bone(C(6, -2.5, s * 2.8), f1, 1.9, 1.4, FurSkin); Ball(new P(f1.x + .8, f1.y, f1.z), 2, 1.3, 1.4, 0, 0, FurSkin);
        }

        P hd = C(9.6 + ext * 2 - curl * 2, 5.4 - ext * 2 - curl * 2); if (down) hd = new P(hd.x, 5, 0);
        // 耳：立つ（1）→ 少し後ろ（0）→ 背に寝る（-1）
        double an = p.head > 0 ? Mix(1.05 + .75, 1.5, p.head) : Mix(1.8, 3.3, -p.head), ex = Math.Cos(an), eh = Math.Sin(an);
        for (int s = -1; s <= 1; s += 2)
            for (int k = 0; k <= 8; k++)
            {
                double u = k / 8.0, w = 1.2 + 1.35 * Math.Sin(Math.PI * Math.Min(1, u * .9 + .12));
                Ball(new P(hd.x - 1.5 + ex * 13.5 * u, hd.y + 3 + eh * 13.5 * u, s * (2.2 + u * 1.8)), 1.1, 1.5, w, 0, 0, (a, b, c, t) => u > .8 ? Flat(Dark, t) : a > .3 && u > .15 && Math.Abs(c) < .55 ? Flat(Cream, 2) : Flat(Fur, t));
            }
        Ball(hd, 5.6, 4.7, 4.5, -.12, 0, (a, b, c, t) => b < -.2 ? Flat(Cream, t + 1) : Flat(Fur, t));
        Ball(new P(hd.x + 3.9, hd.y - 1.4, 0), 2.8, 2.3, 2.7, 0, 0, (a, b, c, t) => Flat(Cream, t + .2));
        Dot(new P(hd.x + 6.6, hd.y - .6, 0), .95, (a, b, c, t) => Black);
        for (int s = -1; s <= 1; s += 2)
            Ball(new P(hd.x + 1.7, hd.y + .9, s * 3.3), 1.6, 1.7, 1.4, 0, 0, (a, b, c, t) => p.light > .5 ? Flat(Fur, 1) : b > .35 && a > .1 ? Glint : Black);
        Eye = At(hd.x + 2.6, hd.y + .9, 3.6); Eye2 = At(hd.x + 2.6, hd.y + .9, -3.6);
        Muzzle = At(hd.x + 7, hd.y - 1, 0);
    }
}
