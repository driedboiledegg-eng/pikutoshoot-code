using System;

// ★ 2026-12-26 狼（1 章・9 章）。狐・猪と同じ四本足の、ざっくりした動物
//   ・灰色の長い体、黒っぽい背、首のまわりの厚い毛、たれた黒っぽい尾、長い足。頭を肩より低く構えて、狙いながら歩く（狐は頭が高く、尾が上がる）
//   ・目は琥珀色の点（赤い目にしない）。毛並みは描かない
//   ・動き：足を対角に出して忍び寄る・沈んでから跳びついてかむ・前足と後ろ足をそろえて駆ける・頭を空へ向けて吠える（群猟）
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、head＝首の上げ下げ（1 で空を向く）、nx・ny／fx・fy＝対角の足の組、
//     bx＝口の開き、by＝尾の上がり、ba＝駆ける時の体の伸び（-1〜1）、draw＝1 なら駆ける足、light＝まぶた
public class WolfFigure : BallFigure
{
    public override float ShadowWidth => 44f;
    protected override double Stride => 14;
    protected override double Size => Friend > 1 ? 1.62 : 1.18;
    const double Front = .82, Bound = 46, HowlTime = .85;
    public override double TurnYaw => Front;

    static readonly Rgb[] Fur0 = Ramp(0x43464a, 0x72767a, 0x9ea19f), Fur1 = Ramp(0x7d7a70, 0xb3b0a2, 0xd8d5c6);
    static readonly Rgb[] Back0 = Ramp(0x26282d, 0x3f4349, 0x5d6268), Back1 = Ramp(0x5c5b54, 0x85847a, 0xa9a89b);
    static readonly Rgb[] Pale0 = Ramp(0x85837c, 0xbfbbad, 0xe2decf), Pale1 = Ramp(0xa9a497, 0xdcd8c8, 0xf3f0e2);
    Rgb[] Fur => Friend > 0 ? Fur1 : Fur0; Rgb[] Back => Friend > 0 ? Back1 : Back0; Rgb[] Pale => Friend > 0 ? Pale1 : Pale0;
    static readonly Rgb Black = new Rgb(18, 17, 19), Amber = new Rgb(232, 178, 72), Mouth = new Rgb(104, 58, 58);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 18.5, head = .12 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 3 };
        if (i.dead >= 0) { o.pose.hy = 6.5; o.pose.head = -.5; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.bite >= 0)   // 沈んで溜め、跳びついてかむ
        {
            if (i.bite < .55) { double w = Ease(i.bite / .42); o.pose.hx = -4.5 * w; o.pose.hy -= 4 * w; o.pose.lean = -.08 * w; o.pose.head = -.2 * w; o.pose.by = .25 * w; o.speed = Normal; }
            else if (i.bite < .76) { o.pose.hx = 7; o.pose.jump = 3; o.pose.lean = .12; o.pose.head = .1; o.pose.bx = 1; o.pose.by = .5; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.rush)   // 駆ける：低く伸びて、足をそろえて縮む
        {
            double u = i.distance / Bound * 2 * Math.PI;
            o.pose.draw = 1; o.pose.ba = Math.Sin(u); o.pose.jump = 3 * Math.Max(0, Math.Sin(u + .5)); o.pose.lean = -.03 + .09 * Math.Cos(u); o.pose.hy -= 2; o.pose.head = -.08; o.pose.by = .45; o.pose.hx = 2; o.speed = Snap;
            return o;
        }
        if (i.sinceHowl < HowlTime)   // 吠える：頭を空へ
        {
            double q = i.sinceHowl / HowlTime, w = Ease(q * 5) * (1 - Ease((q - .8) * 5));
            o.pose.head = Mix(.12, 1, w); o.pose.lean = .13 * w; o.pose.hx = -1.5 * w; o.pose.bx = w; o.pose.by = .15 * w; o.pose.light = w > .5 ? 1 : 0; o.speed = Quick;
            return o;
        }
        if (i.walking) { double u = Feet(i.distance, 7, 3.6, ref o.pose); o.pose.hy += -1.4 + .8 * Math.Sin(u * Math.PI); o.pose.head = -.06 + .04 * Math.Sin(u * Math.PI); o.sway = Math.Sin(i.distance / Stride * Math.PI) * 1.2; o.speed = Quick; }
        else { if (i.idle % 3 > 1.5) o.pose.hy += .5; o.sway = Math.Sin(i.time * 1.4) * 1.4; }
        if (i.time % 4.8 < .12) o.pose.light = 1;
        return o;
    }

    Rgb FurSkin(double a, double b, double c, double t) => Flat(Fur, t);
    Rgb LegSkin(double a, double b, double c, double t) => Fur[t < 1.3 ? 0 : 1];   // 細い足は 2 段（3 段だとまだらに見える）
    Rgb PawSkin(double a, double b, double c, double t) => Fur[t < 1 ? 1 : 2];
    Rgb BodySkin(double a, double b, double c, double t) => b > .42 ? Flat(Back, t) : b < -.6 ? Flat(Pale, t) : Flat(Fur, t);
    Rgb BackSkin(double a, double b, double c, double t) => Flat(Back, t);
    Rgb PaleSkin(double a, double b, double c, double t) => Flat(Pale, t + .3);
    Rgb NoseSkin(double a, double b, double c, double t) => Black;
    Rgb MouthSkin(double a, double b, double c, double t) => Mouth;

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); BeginBalls();
        double J = p.jump, hy = p.hy, cl = Math.Cos(p.lean), sl = Math.Sin(p.lean), run = p.draw > .5 ? 1 : 0, ext = p.ba * run; bool down = p.drop > .5;
        P C(double f, double h, double z = 0) => new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z);

        // 尾：太く、後ろ下へたれる。付け根のほかは黒っぽい（腰と見分ける）
        P t0 = C(-13, 2.2);
        for (int k = 0; k <= 7; k++)
        {
            double u = k / 7.0, r = 2 + 2.6 * Math.Sin(Math.PI * Math.Pow(u, .9) * .92);
            Dot(new P(t0.x - 18 * u * (.72 + .35 * p.by), Math.Max(r, t0.y - 11 * u * (1 - p.by * 1.15) - 1.5 * Math.Sin(u * Math.PI)), sway * u * u), r, u > .3 ? BackSkin : FurSkin);
        }
        // 足 4 本：長い。足先は白っぽい
        for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++)
        {
            bool near = (s > 0) == (e == 0); double mx = near ? p.nx : p.fx, my = near ? p.ny : p.fy;
            P hip = C(e == 0 ? 8.5 : -10, -1.5, s * 3.6), foot;
            if (down) foot = new P(hip.x + (e == 0 ? 9 : -6), 1.6, s * 7);
            else if (run > 0) foot = new P(hip.x + (e == 0 ? 1 + ext * 12 : -1 - ext * 12) + s, 1.6 + J * 1.2 + (1 - Math.Abs(ext)) * 2.6, s * 4);
            else foot = new P((e == 0 ? 8.5 : -10.5) + mx * .8 + p.hx * .35, 1.5 + my + J * .8, s * 4.2);
            P knee = new P(Mix(hip.x, foot.x, .5) + (e == 0 ? .7 : -2.2), Mix(hip.y, foot.y, .52), Mix(hip.z, foot.z, .5));
            Bone(hip, knee, e == 0 ? 3.2 : 4.2, 2.1, FurSkin); Bone(knee, foot, 2, 1.7, LegSkin);
            Ball(new P(foot.x + 1.2, foot.y, foot.z), 2.7, 1.6, 1.9, 0, 0, PawSkin);
        }
        // 胴：腰・細い腹・深い胸
        Ball(C(-8.5, .2), 7.4, 6, 5.1, p.lean, 0, BodySkin);
        Ball(C(-.5, .5), 10.5, 5.2, 4.7, p.lean, 0, BodySkin);
        Ball(C(7.4, .6), 7, 7.2, 5.7, p.lean, 0, BodySkin);

        // 首と頭。首のまわりに厚い毛
        double na = .28 + p.head * 1.0, ha = -.12 + p.head * .95; if (down) { na = -.5; ha = -.1; }
        P nb = C(10.5, 2.4), hd = new P(nb.x + 8.6 * Math.Cos(na), Math.Max(5.6, nb.y + 8.6 * Math.Sin(na)), 0);
        P mid = new P(Mix(nb.x, hd.x, .42), Mix(nb.y, hd.y, .42), 0);
        Ball(mid, 6, 6.7, 6.1, na * .6, 0, (a, b, c, t) => b > .5 ? Flat(Back, t) : a > .1 && b < -.1 ? Flat(Pale, t + .2) : Flat(Fur, t));
        for (int s = -1; s <= 1; s += 2) Bone(new P(mid.x - .5, mid.y - 2.5, s * 4.6), new P(mid.x - 2.6, mid.y - 6.6, s * 3.4), 2.4, 1, FurSkin);   // 毛の先
        if (Friend > 0) Garland(new P(mid.x - 1.2, mid.y - .6, 0), na * .6, 6.4, 5.8, Friend > 1 ? 7 : 5.4, Friend > 1 ? 13 : 11);
        double ca = Math.Cos(ha), sa = Math.Sin(ha);
        P H(double f, double h, double z) => new P(hd.x + f * ca - h * sa, hd.y + f * sa + h * ca, z);
        double lay = run > 0 || p.bx > .5 || down ? 1 : 0;   // 耳を寝かせる
        for (int s = -1; s <= 1; s += 2)
            for (int k = 0; k <= 5; k++) { double u = k / 5.0; Ball(H(-1.8 - u * (1 + 3.4 * lay), 3.2 + u * (5.6 - 2.8 * lay), s * (3 + u * 1.1)), Mix(1.9, .7, u), 1.4, Mix(2.5, .7, u), 0, 0, u > .7 ? BackSkin : (a, b, c, t) => a > .35 ? Flat(Back, t) : Flat(Fur, t)); }
        Ball(hd, 5.6, 4.7, 5.4, ha, 0, (a, b, c, t) => b < -.1 && Math.Abs(c) > .3 ? Flat(Pale, t + .6) : b > .45 && Math.Abs(c) < .4 ? Flat(Back, t + 1) : Flat(Fur, t));
        Ball(H(6, -1.1, 0), 5.6, 2.5, 2.7, ha, 0, (a, b, c, t) => b < .15 || Math.Abs(c) > .72 ? Flat(Pale, t + .8) : Flat(Fur, t));   // 鼻づら
        if (p.bx > .2) for (int k = 0; k <= 3; k++) { double u = k / 3.0; Dot(H(4 + u * 4.8, -3.2 - u * 3 * p.bx, 0), 1.7 - .5 * u, PaleSkin); if (k > 0) Dot(H(4.6 + u * 4.2, -2.5 - u * 1.5 * p.bx, 0), 1.35, MouthSkin); }
        Dot(H(11.2, -.5, 0), 1.45, NoseSkin);
        for (int s = -1; s <= 1; s += 2)
            Ball(H(3.4, 1.1, s * 3.4), 1.35, 1.25, 1.3, 0, 0, (a, b, c, t) => p.light > .5 ? Flat(Back, 1) : b < .5 && a > -.2 ? (Friend > 0 ? Kind : Amber) : Black);
        P e1 = H(4, 1.1, 4), e2 = H(4, 1.1, -4), m = H(12, -1.4, 0);
        Eye = At(e1.x * Size, e1.y * Size, e1.z * Size); Eye2 = At(e2.x * Size, e2.y * Size, e2.z * Size); Muzzle = At(m.x * Size, m.y * Size, 0);
    }
}
