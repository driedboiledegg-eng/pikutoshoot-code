using System;

// ★ 2026-12-26 猪（0 章・1 章）。四本足の動物
//   ・野の猪：高く盛り上がった肩、背から首へ逆立つ剛毛、黒く沈んだ顔に白い点の目と長い牙。毛は束になって垂れる
//   ・笛の仲間・幻の猪（Friend）：前のなめらかな姿のまま
//   ・動き：1 本ずつ足を運び、肩を沈めてどっしり歩く・牙を下から突き上げる・突進は鼻先が地面につくほど頭を下げて、背を丸めて駆ける
//     幻猪の突進の構えは予告なので、頭を低く下げて前足で地面を大きくかく
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、head＝頭の上げ下げ、nx・ny・fx・fy＝足の運び（BallFigure.Gait）、
//     bx・by＝地面をかく前足、light＝まぶた
public class BoarFigure : BallFigure
{
    public override float ShadowWidth => 44f;
    protected override double Stride => 12.5;
    protected override double Size => Friend == 3 ? 1.4 : 1.16;   // 狐より一回り大きい
    const double Front = .84;
    public override double TurnYaw => Front;
    public override double Cycle(double pace) => pace > 2 ? Clamp(26 + 5 * pace, 36, 64) : 22;
    bool Wild => Friend == 0;

    static readonly Rgb[] Fur0 = Ramp(0x2b231e, 0x54463a, 0x786653), Fur1 = Ramp(0x7a6248, 0xb0936c, 0xd2b88f), Fur3 = Ramp(0x3c7fae, 0x7cc3e6, 0xc9eefc);   // 3＝幻の猪（光の体。PhantomBoarArt）
    static readonly Rgb[] Mane0 = Ramp(0x211a17, 0x33281f, 0x4d3e31), Mane1 = Ramp(0x54412f, 0x785e44, 0x96795a), Mane3 = Ramp(0x28557f, 0x4488b8, 0x8fd0ee);
    Rgb[] Fur => Friend == 3 ? Fur3 : Friend > 0 ? Fur1 : Fur0; Rgb[] Mane => Friend == 3 ? Mane3 : Friend > 0 ? Mane1 : Mane0; Rgb[] Snout => Friend == 3 ? Fur3 : Snout0;
    static readonly Rgb[] Snout0 = Ramp(0x4f3b31, 0x86685a, 0xa98a78);
    static readonly Rgb[] Tusk = Ramp(0xa39a82, 0xe2dac0, 0xf4efdc);
    static readonly Rgb Black = new Rgb(20, 16, 13);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 16.5 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 3, phase = i.phase };
        if (i.dead >= 0) { o.pose.hy = 8; o.pose.head = -.4; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.rush)   // 突進：鼻先が地面につくほど頭を下げる
        {
            Stepping(ref o.pose, 1, .3, Cycle(i.pace), Size); o.pose.lean = -.1; o.pose.head = -1.25; o.pose.hx = 2; o.speed = Snap;
            return o;
        }
        if (i.skid > 0) { o.pose.hx = -4; o.pose.hy = 14; o.pose.lean = .14; o.pose.head = .1; o.pose.bx = 6; o.pose.dx = 6; o.speed = Quick; return o; }   // 外れた：前足で踏ん張って滑る
        if (i.daze > 0) { o.pose.hy = 15.4; o.pose.hx = 1.2 * Math.Sin(i.time * 5); o.pose.head = -.45 + .5 * Math.Sin(i.time * 15) * Clamp(i.daze * 2, 0, 1); o.pose.lean = .05 * Math.Sin(i.time * 5); o.yaw = Front + .16 * Math.Sin(i.time * 15); if (i.time % .5 < .2) o.pose.light = 1; o.speed = Quick; return o; }   // 当たった：頭を振ってふらつく
        if (i.back) { Stepping(ref o.pose, 0, .6, Cycle(i.pace), Size); o.pose.lean = -.05; o.pose.head = -.55; o.pose.hx = -1; o.speed = Quick; return o; }   // 助走を取る後ずさり
        if (i.charge > 0)   // 突進の構え：頭を下げ、前足で地面をかく
        {
            double w = Ease(i.charge * 3), s = Math.Sin(i.time * 9);
            o.pose.hx = -3 * w; o.pose.lean = -.16 * w; o.pose.head = -1.2 * w; o.pose.bx = (s * 5.5 - 1) * w; o.pose.by = Math.Max(0, Math.Cos(i.time * 9)) * 4.5 * w; o.speed = Quick;
            return o;
        }
        if (i.bite >= 0)   // 頭を沈めて、牙を突き上げる
        {
            if (i.bite < .55) { double w = Ease(i.bite / .42); o.pose.hx = -3.5 * w; o.pose.lean = -.1 * w; o.pose.head = -.8 * w; o.speed = Normal; }
            else if (i.bite < .76) { o.pose.hx = 6; o.pose.lean = .1; o.pose.head = .75; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.walking)   // 肩が沈み、頭が遅れて上下する
        {
            double w = i.phase * 4 * Math.PI;
            Stepping(ref o.pose, 0, .64, Cycle(i.pace), Size); o.pose.hy += .9 * Math.Sin(w); o.pose.lean = .03 * Math.Sin(w * .5); o.pose.head = -.3 + .1 * Math.Sin(w - 1); o.speed = Quick;
        }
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
        double run = p.ny * p.nx, w = shot.phase * 2 * Math.PI, ext = -Math.Cos(w + .5) * run; bool down = p.drop > .5;
        double J = p.jump + 2.4 * Math.Max(0, -ext), hy = p.hy, lean = p.lean + .09 * run * Math.Sin(w - .3), cl = Math.Cos(lean), sl = Math.Sin(lean);
        P C(double f, double h, double z = 0) { f *= 1 + .1 * ext; return new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z); }

        // 細いしっぽ
        Bone(C(-14, 2), C(-17.5, -2 + run * 6), .9, .8, FurSkin); Dot(C(-18, -3 + run * 7), 1.4, ManeSkin);
        // 足 4 本：太いもも と 細い足先。歩く時は 1 本ずつ
        for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++)
        {
            double mx, my; if (run > .4) Gait(p, shot.phase, e == 0, s > 0, 5, out mx, out my); else { Foot(shot.phase + WalkAt(e == 0, s > 0), Clamp(p.fy, .3, .8), p.fx, 3.6, out mx, out my); mx *= p.nx; my *= p.nx; }
            double paw = e == 0 && s > 0 ? 1 : 0;
            P hip = C(e == 0 ? 7.5 : -9, -2.5, s * 4.6), foot = down ? new P(hip.x + (e == 0 ? 8 : -6), 1.7, s * 8)
                : new P((e == 0 ? 8 : -9) + mx + p.bx * paw + (paw > 0 ? 1.5 * Math.Min(1, Math.Abs(p.bx)) : 0) + p.hx * .3, 1.6 + my + J * .9 + p.by * paw, s * 5);
            P knee = new P(Mix(hip.x, foot.x, .55) + (e == 0 ? .8 + my * .3 : -1.4), Mix(hip.y, foot.y, .55), Mix(hip.z, foot.z, .5));
            Bone(hip, knee, e == 0 ? 4 : 4.8, 2.4, FurSkin); Bone(knee, foot, 2, 1.7, Wild ? NightSkin : ManeSkin);
            Ball(new P(foot.x + .8, foot.y, foot.z), 2.3, 1.6, 1.9, 0, 0, Wild ? NightSkin : ManeSkin);
        }
        // 胴：腰・腹・盛り上がった肩。背に黒っぽいたてがみ
        Ball(C(-7.5, .4), 8.4, 7.4, 6.4, lean, 0, BackSkin);
        Ball(C(0, .4), 11, 7.6, 6.6, lean, 0, BackSkin);
        Ball(C(6.4, Wild ? 3 : 2), 8, Wild ? 9.4 : 8.6, 6.9, lean, 0, BackSkin);
        if (Wild)
        {
            for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 6; k++) { double f = 10 - k * 4, l = Mix(12, 7, k / 5.0) * (k % 2 == 0 ? 1 : .78); Lock(C(f, 5.5 - k * .3, s * 5.4), C(f - 2.5 - 2 * run, 5.5 - l, s * 7.2), 2.8, Fur, k); }
            for (int k = 0; k < 9; k++) { double u = k / 8.0; Lock(C(Mix(13, -9, u), Mix(9.5, 6.6, u), (k % 2 * 2 - 1) * 1.4), C(Mix(9.5, -15, u), Mix(17, 10, u) - (k % 2) * 1.5, (k % 2 * 2 - 1) * 2.4), 2.1, Mane, k + 1); }   // 逆立つ剛毛
        }
        else for (int k = 0; k <= 7; k++) { double u = k / 7.0; Ball(C(Mix(11, -8, u), Mix(9.4, 7.4, u) + .9 * (k % 2)), 2, 1.9, 1.3, 0, 0, ManeSkin); }

        // 頭：くさび形。低く付く
        double a0 = -.2 + p.head * .7; P nk = C(10, 3.4 + 3.2 * Math.Min(0, p.head)), hd = new P(nk.x + 6 * Math.Cos(a0), Math.Max(6.5, nk.y + 6 * Math.Sin(a0)), 0);
        Bone(nk, hd, 7.4, Wild ? 5.4 : 6, FurSkin);
        if (Wild) Ball(hd, 6.4, 5.6, 5.5, a0, 0, (a, b, c, t) => a < -.1 ? Flat(Fur, t) : NightSkin(a, b, c, t)); else Ball(hd, 6.4, 6, 5.9, a0, 0, FurSkin);
        if (Friend > 0 && Friend < 3) Garland(new P(nk.x - 1.4, nk.y - .8, 0), a0 * .5, 7.8, 7, 5.6, 12);
        double ca = Math.Cos(a0), sa = Math.Sin(a0);
        P H(double f, double h, double z) => new P(hd.x + f * ca - h * sa, hd.y + f * sa + h * ca, z);
        if (Wild) for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) Lock(H(-1 - k * 1.5, 3 - k * 3.4, s * 4.4), H(-6 - k, -k * 4.4, s * 7), 2.4, Fur, k);   // ほおの毛
        Ball(H(5, -1.4, 0), Wild ? 5.4 : 4.6, Wild ? 3.3 : 3.9, Wild ? 3.2 : 3.9, a0, 0, Wild ? NightSkin : FurSkin);
        Ball(H(Wild ? 9.6 : 8.8, -1.4, 0), 1.7, Wild ? 2.6 : 3.2, Wild ? 2.7 : 3.4, a0, 0, (a, b, c, t) => Wild ? Night[t < 2.6 ? 1 : 2] : a > .2 && b > -.5 && b < .45 && Math.Abs(Math.Abs(c) - .42) < .2 ? Black : Flat(Snout, t + .5));
        for (int s = -1; s <= 1; s += 2)
        {
            double big = Wild ? 1.45 : 1; for (int k = 0; k <= 5; k++) { double u = k / 5.0; Dot(H(5.2 + u * 1.8 * big, -3 + u * 5.4 * big * (1 - .15 * u), s * (4 - (Wild ? .8 : 0) + 1.8 * big * Math.Sin(u * 2))), Mix(1.25, .6, u), TuskSkin); }   // 牙：下あごから上へ反る
            for (int k = 0; k <= 4; k++) { double u = k / 4.0; Ball(H(-2.6 - u * 2.4, 4 + u * 4, s * (4 + u * 2)), 1.5, 1.4, Mix(2.4, .8, u), 0, 0, u > .5 ? ManeSkin : FurSkin); }      // 耳
            if (Wild) { if (p.light < .5) Dot(H(3.2, 2.2, s * 3.9), 1.1, (a, b, c, t) => Stare); }
            else Ball(H(2.8, 2.2, s * 4.5), 1.35, 1.4, 1.3, 0, 0, (a, b, c, t) => p.light > .5 ? Flat(Fur, 1) : b > 0 && a > -.2 ? Kind : Black);
        }
        if (Wild) Ink();
        P e1 = H(3.2, 2.2, 5), e2 = H(3.2, 2.2, -5), m = H(10.4, -1.4, 0);
        Eye = At(e1.x * Size, e1.y * Size, e1.z * Size); Eye2 = At(e2.x * Size, e2.y * Size, e2.z * Size); Muzzle = At(m.x * Size, m.y * Size, 0);
    }
}
