using System;

// ★ 2026-12-26 熊（1 章・9 章）。狐・猪・狼と同じ四本足の、ざっくりした動物。1 章の森でいちばん大きい
//   ・黒茶の重い体、盛り上がった肩のこぶ、太い足と薄い色の爪、幅の広い頭、短い鼻づら、小さく丸い耳。尾はほとんど見えない。毛並みは描かない
//   ・動き：足を対角に出してのっそり歩く・攻撃の時だけ後ろ足で立ち、前足を振り下ろす
//     荒熊の怒り：頭を下げて左右の前足で地面を 1 回ずつかき（爪あとの出る時と合わせる）、立ち上がって吠え、両手を叩きつける
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、open＝立ち上がり（0〜1。後ろ足を軸に起きる）、head＝頭の上げ下げ、nx・ny／fx・fy＝対角の足の組、
//     ba＝立った時の前足（1＝振り上げ、-1＝振り下ろし）、bx・by＝手前の前足のかき、dx・dy＝奥の前足のかき、draw＝口の開き、light＝まぶた
public class BearFigure : BallFigure
{
    public override float ShadowWidth => 62f;
    protected override double Stride => 14;
    protected override double Size => 1.5;
    const double Front = .84, SlamTime = .7;
    public override double TurnYaw => Front;

    static readonly Rgb[] Fur = Ramp(0x30251f, 0x554236, 0x7d6551);
    static readonly Rgb[] Dark = Ramp(0x1c1614, 0x31261f, 0x47382d);
    static readonly Rgb[] Snout = Ramp(0x5d4836, 0x8e7254, 0xb09370);
    static readonly Rgb[] Claw = Ramp(0x8f8570, 0xcfc4a6, 0xe8dfc4);
    static readonly Rgb Black = new Rgb(17, 14, 13), Glint = new Rgb(230, 214, 176), Mouth = new Rgb(98, 54, 52);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 17 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 2 };
        if (i.dead >= 0) { o.pose.hy = 8; o.pose.head = -.5; o.pose.light = 1; o.pose.drop = 1; o.speed = Normal; return o; }
        if (i.rear > 0)   // 荒熊の怒り
        {
            double k = i.rear;
            if (k > .78) { double w = Ease((k - .78) / .13); o.pose.open = w; o.pose.ba = w; o.pose.head = .3 * w; o.pose.draw = w; o.pose.hx = .7 * Math.Sin(i.time * 42) * w; o.speed = Normal; return o; }
            o.pose.head = -.6 * Ease(k * 6); o.pose.lean = -.08 * Ease(k * 6); o.speed = Quick;
            double Rake(double at) { double d = (k - at) / .1; return d < -1 || d > 1 ? 0 : d; }
            double a = Rake(.35), b = Rake(.7);
            if (a != 0) { o.pose.bx = -a * 7; o.pose.by = a < 0 ? 6 * -a : 0; } else if (b != 0) { o.pose.dx = -b * 7; o.pose.dy = b < 0 ? 6 * -b : 0; }
            return o;
        }
        if (i.sinceRear < SlamTime) { o.pose.ba = -1; o.pose.hx = 3; o.pose.hy = 14.5; o.pose.lean = -.1; o.pose.head = .1; o.pose.draw = 1; o.speed = i.sinceRear < .15 ? Snap : Slow; return o; }
        if (i.bite >= 0)   // 立ち上がって、前足を振り下ろす
        {
            if (i.bite < .55) { double w = Ease(i.bite / .3); o.pose.open = .92 * w; o.pose.ba = w; o.pose.head = .1 * w; o.pose.draw = .6 * w; o.speed = Quick; }
            else if (i.bite < .8) { o.pose.open = .3; o.pose.ba = -1; o.pose.hx = 5; o.pose.head = -.2; o.pose.draw = 1; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.walking) { double u = Feet(i.distance, 6.5, 3.4, ref o.pose), side = Math.Cos(i.distance / Stride * Math.PI); o.pose.hy += 1.1 * Math.Sin(u * Math.PI); o.pose.head = -.16 + .07 * side; o.yaw = Front + .05 * side; o.speed = Normal; }
        else if (i.idle % 3.4 > 1.7) { o.pose.hy += .5; o.pose.head = -.1; }
        if (i.time % 5.4 < .12) o.pose.light = 1;
        return o;
    }

    static Rgb FurSkin(double a, double b, double c, double t) => Flat(Fur, t);
    static Rgb LegSkin(double a, double b, double c, double t) => Dark[t < 1.3 ? 0 : t < 4 ? 1 : 2];
    static Rgb BodySkin(double a, double b, double c, double t) => b < -.55 ? Flat(Dark, t) : Flat(Fur, t);
    static Rgb SnoutSkin(double a, double b, double c, double t) => Flat(Snout, t + .3);
    static Rgb ClawSkin(double a, double b, double c, double t) => Flat(Claw, t + .6);
    static Rgb NoseSkin(double a, double b, double c, double t) => Black;
    static Rgb MouthSkin(double a, double b, double c, double t) => Mouth;

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double _); BeginBalls();
        double r = Clamp(p.open, 0, 1), th = p.lean + r * 1.12, cl = Math.Cos(th), sl = Math.Sin(th); bool down = p.drop > .5;
        // 後ろ足の付け根を軸にして起きる
        double ax = p.hx - 9 + r * 3, ay = p.hy - 1 + p.jump; if (down) ay = p.hy;
        P C(double f, double h, double z = 0) => new P(ax + (f + 9) * cl - (h + 1) * sl, ay + (f + 9) * sl + (h + 1) * cl, z);

        // 後ろ足：太いもも、短いすね、かかとまで着く足
        for (int s = -1; s <= 1; s += 2)
        {
            double mx = s < 0 ? p.nx : p.fx, my = s < 0 ? p.ny : p.fy; P hip = C(-9, -2, s * 4.8), foot = down ? new P(hip.x - 5, 2, s * 8) : new P(-9 + mx * .8 + r * 2, 1.9 + my, s * 5.6);
            P knee = new P(Mix(hip.x, foot.x, .5) + 1.5, Mix(hip.y, foot.y, .5), Mix(hip.z, foot.z, .5));
            Thick(hip, knee, 5.6, 4, FurSkin); Thick(knee, foot, 3.8, 3, LegSkin); Paw(new P(foot.x + 1.6, foot.y, foot.z), 0);
        }
        // 前足：四つ足の時は対角に歩き、立つと振り上げ・振り下ろす
        for (int s = -1; s <= 1; s += 2)
        {
            double mx = s > 0 ? p.nx : p.fx, my = s > 0 ? p.ny : p.fy; P sh = C(8, -1.5, s * 5.6);
            double kx = s > 0 ? p.bx : p.dx, ky = s > 0 ? p.by : p.dy, up = Math.Max(0, p.ba), hit = Math.Max(0, -p.ba);
            P four = down ? new P(sh.x + 8, 2, s * 9) : new P(9.5 + mx * .8 + kx + hit * 3 + p.hx * .5, 1.9 + my + ky, s * 5.8);
            P high = new P(sh.x + Mix(6, 1.5, up), sh.y + Mix(-5, 11, up), s * Mix(8, 14, up)), low = new P(sh.x + 11, Math.Max(2.4, sh.y - 7), s * 4.5);
            double air = Clamp(r * 1.8, 0, 1); P free = new P(Mix(high.x, low.x, hit), Mix(high.y, low.y, hit), Mix(high.z, low.z, hit)), foot = new P(Mix(four.x, free.x, air), Mix(four.y, free.y, air), Mix(four.z, free.z, air));
            P el = new P(Mix(sh.x, foot.x, .5) + Mix(-1, 2.5, air * up), Mix(sh.y, foot.y, .5) - 1.5 * air * up, Mix(sh.z, foot.z, .5) + s * 1.5 * air);
            Thick(sh, el, 5, 3.9, FurSkin); Thick(el, foot, 3.8, 3.1, LegSkin); Paw(new P(foot.x + 1.2 * (1 - air), foot.y, foot.z), air * (up > .3 ? 1 : -.4));
        }
        // 胴：大きな尻・腹・肩のこぶ
        Ball(C(-8.5, -.4), 9, 8, 7.8, th, 0, BodySkin);
        Ball(C(-.5, -.2), 11, 8.6, 8, th, 0, BodySkin);
        Ball(C(7, .8), 8.6, 8.8, 7.8, th, 0, BodySkin);
        Ball(C(5.5, 6.8), 6.8, 5.2, 5.4, th, 0, FurSkin);
        Dot(C(-17.4, 2.5), 1.7, LegSkin);

        // 頭：四つ足では肩より低く前へ。立つと肩の上
        double ha = -.16 + p.head * .75 + r * .05; P nk = C(12, 2.4 + r * 1.5), hd = new P(nk.x + Mix(5.6, 4, r) * Math.Cos(ha), Math.Max(6.8, nk.y + 5 * Math.Sin(ha) + r * 3.4), 0);
        Thick(new P(nk.x - 1.5, nk.y, 0), hd, 7, 6, FurSkin);
        double ca = Math.Cos(ha), sa = Math.Sin(ha); P H(double f, double h, double z) => new P(hd.x + f * ca - h * sa, hd.y + f * sa + h * ca, z);
        for (int s = -1; s <= 1; s += 2) { Ball(H(-1.6, 5, s * 5), 1.4, 2.3, 2.3, ha, 0, (a, b, c, t) => a > .2 && b < .45 && Math.Abs(c) < .6 ? Dark[0] : Flat(Fur, t)); }
        Ball(hd, 6.2, 5.8, 6.7, ha, 0, FurSkin);
        double gape = Clamp(p.draw, 0, 1);
        Ball(H(6, -1.2 + gape * .7, 0), 4.6, 2.7, 3.2, ha + gape * .12, 0, SnoutSkin);
        if (gape > .2) { Ball(H(4.6, -3 - gape * 2.2, 0), 3.8, 1.3, 2.5, ha - gape * .4, 0, SnoutSkin); Ball(H(5.4, -2.4 - gape * .9, 0), 3.2, .6 + gape * 1.2, 2.3, ha - gape * .2, 0, MouthSkin); for (int s = -1; s <= 1; s += 2) Dot(H(8.3, -2.6 + gape * .3, s * 1.8), .75, ClawSkin); }
        Ball(H(10, -.1 + gape, 0), 1.4, 1.4, 1.9, ha, 0, NoseSkin);
        for (int s = -1; s <= 1; s += 2) Ball(H(4.6, 1.7, s * 3.7), 1.1, 1.15, 1.1, 0, 0, (a, b, c, t) => p.light > .5 ? Dark[1] : b > .35 && a > 0 ? Glint : Black);
        P e1 = H(5, 1.7, 4), e2 = H(5, 1.7, -4), m = H(11, -1.6, 0);
        Eye = At(e1.x * Size, e1.y * Size, e1.z * Size); Eye2 = At(e2.x * Size, e2.y * Size, e2.z * Size); Muzzle = At(m.x * Size, m.y * Size, 0);
    }

    // 太い足：玉の間を太さに合わせて空ける（Bone は細かく並べるので、太い足では重い）
    void Thick(P a, P b, double r0, double r1, Skin skin)
    {
        double len = Math.Sqrt(Math.Pow(a.x - b.x, 2) + Math.Pow(a.y - b.y, 2) + Math.Pow(a.z - b.z, 2)); int n = Math.Max(1, (int)Math.Ceiling(len / (Math.Min(r0, r1) * .85)));
        for (int i = 0; i <= n; i++) { double u = i / (double)n; Dot(new P(Mix(a.x, b.x, u), Mix(a.y, b.y, u), Mix(a.z, b.z, u)), Mix(r0, r1, u), skin); }
    }

    void Paw(P at, double raised)   // raised：1＝爪を前上へ向ける
    {
        Ball(at, 3.6, 2.2, 3.2, raised * .9, 0, LegSkin);
        for (int k = -1; k <= 1; k++) Ball(new P(at.x + 3.4 * Math.Cos(raised * .9), Math.Max(.6, at.y - .7 + 3 * Math.Sin(raised * .9)), at.z + k * 1.8), 1.3, .75, .7, raised * .9, 0, ClawSkin);
    }
}
