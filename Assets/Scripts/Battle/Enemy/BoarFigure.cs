using System;

// ★ 2026-12-26 猪（0 章・1 章）。狐と同じ四本足の、ざっくりした動物
//   ・盛り上がった肩、背のたてがみ（黒っぽい帯）、低く下げた大きな頭、平たい鼻、白い牙、細い足。毛並みは描かない
//   ・動き：足を対角に出して重く歩く・牙を下から突き上げる・前足と後ろ足をそろえて駆ける
//     幻猪の突進の構えは予告なので、頭を低く下げて前足で地面を大きくかく
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、head＝頭の上げ下げ、nx・ny／fx・fy＝対角の足の組、
//     bx・by＝地面をかく前足、ba＝駆ける時の体の伸び（-1〜1）、draw＝0 なら歩き・1 なら駆ける足、light＝まぶた
public class BoarFigure : BallFigure
{
    public override float ShadowWidth => 44f;
    protected override double Stride => 12.5;
    protected override double Size => 1.16;   // 狐より一回り大きい
    const double Front = .84, Bound = 39;   // Bound：駆ける時の 1 跳びの長さ
    public override double TurnYaw => Front;

    static readonly Rgb[] Fur0 = Ramp(0x382b22, 0x64503d, 0x8c7459), Fur1 = Ramp(0x7a6248, 0xb0936c, 0xd2b88f);
    static readonly Rgb[] Mane0 = Ramp(0x211a17, 0x33281f, 0x4d3e31), Mane1 = Ramp(0x54412f, 0x785e44, 0x96795a);
    Rgb[] Fur => Friend > 0 ? Fur1 : Fur0; Rgb[] Mane => Friend > 0 ? Mane1 : Mane0;
    static readonly Rgb[] Snout = Ramp(0x4f3b31, 0x86685a, 0xa98a78);
    static readonly Rgb[] Tusk = Ramp(0xa39a82, 0xe2dac0, 0xf4efdc);
    static readonly Rgb Black = new Rgb(20, 16, 13), Glint = new Rgb(238, 226, 190);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 16.5 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 3 };
        if (i.dead >= 0) { o.pose.hy = 8; o.pose.head = -.4; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.rush)   // 駆ける：前足と後ろ足をそろえて、体を伸び縮みさせる
        {
            double u = i.distance / Bound * 2 * Math.PI;
            o.pose.draw = 1; o.pose.ba = Math.Sin(u); o.pose.jump = 2.6 * Math.Max(0, Math.Sin(u + .5)); o.pose.lean = -.07 + .07 * Math.Cos(u); o.pose.head = -.55; o.pose.hx = 2; o.speed = Snap;
            return o;
        }
        if (i.charge > 0)   // 突進の構え：頭を下げ、前足で地面をかく
        {
            double w = Ease(i.charge * 3), s = Math.Sin(i.time * 9);
            o.pose.hx = -3 * w; o.pose.lean = -.17 * w; o.pose.head = -.75 * w; o.pose.bx = (s * 5.5 - 1) * w; o.pose.by = Math.Max(0, Math.Cos(i.time * 9)) * 4.5 * w; o.speed = Quick;
            return o;
        }
        if (i.bite >= 0)   // 頭を沈めて、牙を突き上げる
        {
            if (i.bite < .55) { double w = Ease(i.bite / .42); o.pose.hx = -3.5 * w; o.pose.lean = -.1 * w; o.pose.head = -.8 * w; o.speed = Normal; }
            else if (i.bite < .76) { o.pose.hx = 6; o.pose.lean = .1; o.pose.head = .75; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.walking) { double u = Feet(i.distance, 5.5, 3, ref o.pose); o.pose.hy += .8 * Math.Sin(u * Math.PI); o.pose.head = -.12 + .08 * Math.Sin(u * Math.PI); o.speed = Quick; }
        else if (i.idle % 3 > 1.5) o.pose.head = -.18;
        if (i.time % 5 < .12) o.pose.light = 1;
        return o;
    }

    Rgb FurSkin(double a, double b, double c, double t) => Flat(Fur, t);
    Rgb BackSkin(double a, double b, double c, double t) => b > .5 && Math.Abs(c) < .34 ? Flat(Mane, t) : b < -.6 ? Flat(Fur, t - 1) : Flat(Fur, t);
    Rgb ManeSkin(double a, double b, double c, double t) => Flat(Mane, t);
    Rgb SnoutSkin(double a, double b, double c, double t) => Flat(Snout, t);
    Rgb TuskSkin(double a, double b, double c, double t) => Flat(Tusk, t + .8);

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double _); BeginBalls();
        double J = p.jump, hy = p.hy, cl = Math.Cos(p.lean), sl = Math.Sin(p.lean), run = p.draw > .5 ? 1 : 0, ext = p.ba * run; bool down = p.drop > .5;
        P C(double f, double h, double z = 0) => new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z);

        // 細いしっぽ
        Bone(C(-14, 2), C(-17.5, -2 + run * 6), .9, .8, FurSkin); Dot(C(-18, -3 + run * 7), 1.4, ManeSkin);
        // 足 4 本：太いもも と 細い足先
        for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++)
        {
            bool near = (s > 0) == (e == 0); double mx = near ? p.nx : p.fx, my = near ? p.ny : p.fy;
            P hip = C(e == 0 ? 7.5 : -9, -2.5, s * 4.6), foot;
            if (down) foot = new P(hip.x + (e == 0 ? 8 : -6), 1.7, s * 8);
            else if (run > 0) foot = new P(hip.x + (e == 0 ? 1 + ext * 9 : -1 - ext * 9) + s * .8, 1.6 + J * 1.2 + (1 - Math.Abs(ext)) * 2.4, s * 4.8);
            else { double paw = e == 0 && s > 0 ? 1 : 0; foot = new P((e == 0 ? 8 : -9) + mx * .8 + p.bx * paw + (paw > 0 ? 1.5 * Math.Min(1, Math.Abs(p.bx)) : 0), 1.6 + my + p.by * paw, s * 5); }
            P knee = new P(Mix(hip.x, foot.x, .55) + (e == 0 ? .8 : -1.4), Mix(hip.y, foot.y, .55), Mix(hip.z, foot.z, .5));
            Bone(hip, knee, e == 0 ? 4 : 4.8, 2.4, FurSkin); Bone(knee, foot, 2, 1.7, ManeSkin);
            Ball(new P(foot.x + .8, foot.y, foot.z), 2.3, 1.6, 1.9, 0, 0, ManeSkin);
        }
        // 胴：腰・腹・盛り上がった肩。背に黒っぽいたてがみ
        Ball(C(-7.5, .4), 8.4, 7.4, 6.4, p.lean, 0, BackSkin);
        Ball(C(0, .4), 11, 7.6, 6.6, p.lean, 0, BackSkin);
        Ball(C(6.4, 2), 8, 8.6, 6.9, p.lean, 0, BackSkin);
        for (int k = 0; k <= 7; k++) { double u = k / 7.0; Ball(C(Mix(11, -8, u), Mix(9.4, 7.4, u) + .9 * (k % 2)), 2, 1.9, 1.3, 0, 0, ManeSkin); }

        // 頭：くさび形。低く付く
        double a0 = -.2 + p.head * .7; P nk = C(10, 3.4), hd = new P(nk.x + 6 * Math.Cos(a0), Math.Max(6.5, nk.y + 6 * Math.Sin(a0)), 0);
        Bone(nk, hd, 7.4, 6, FurSkin);
        Ball(hd, 6.4, 6, 5.9, a0, 0, FurSkin);
        if (Friend > 0) Garland(new P(nk.x - 1.4, nk.y - .8, 0), a0 * .5, 7.8, 7, 5.6, 12);
        double ca = Math.Cos(a0), sa = Math.Sin(a0);
        P H(double f, double h, double z) => new P(hd.x + f * ca - h * sa, hd.y + f * sa + h * ca, z);
        Ball(H(5, -1.4, 0), 4.6, 3.9, 3.9, a0, 0, FurSkin);
        Ball(H(8.8, -1.4, 0), 1.7, 3.2, 3.4, a0, 0, (a, b, c, t) => a > .2 && b > -.5 && b < .45 && Math.Abs(Math.Abs(c) - .42) < .2 ? Black : Flat(Snout, t + .5));
        for (int s = -1; s <= 1; s += 2)
        {
            for (int k = 0; k <= 4; k++) { double u = k / 4.0; Dot(H(5.2 + u * 1.8, -3 + u * 5.4 * (1 - .15 * u), s * (4 + 1.8 * Math.Sin(u * 2))), Mix(1.25, .6, u), TuskSkin); }   // 牙：下あごから上へ反る
            for (int k = 0; k <= 4; k++) { double u = k / 4.0; Ball(H(-2.6 - u * 2.4, 4 + u * 4, s * (4 + u * 2)), 1.5, 1.4, Mix(2.4, .8, u), 0, 0, u > .5 ? ManeSkin : FurSkin); }      // 耳
            Ball(H(2.8, 2.2, s * 4.5), 1.35, 1.4, 1.3, 0, 0, (a, b, c, t) => p.light > .5 ? Flat(Fur, 1) : b > (Friend > 0 ? 0 : .35) && a > (Friend > 0 ? -.2 : .1) ? (Friend > 0 ? Kind : Glint) : Black);
        }
        P e1 = H(3.2, 2.2, 5), e2 = H(3.2, 2.2, -5), m = H(10.4, -1.4, 0);
        Eye = At(e1.x * Size, e1.y * Size, e1.z * Size); Eye2 = At(e2.x * Size, e2.y * Size, e2.z * Size); Muzzle = At(m.x * Size, m.y * Size, 0);
    }
}
