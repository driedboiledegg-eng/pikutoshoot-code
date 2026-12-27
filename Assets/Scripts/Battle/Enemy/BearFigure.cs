using System;

// ★ 2026-12-26 熊（1 章・9 章）。四本足の動物。1 章の森でいちばん大きい
//   ・山のように盛り上がった肩、地面近くまで束になって垂れた黒茶の毛、黒く沈んだ顔に小さな白い点の目、長い爪
//   ・動き：1 本ずつ足を運び、着くたびに肩が沈む。頭は低く、左右へゆれる。攻撃の時だけ後ろ足で立ち、前足を振り下ろす
//     荒熊の怒り：頭を下げて左右の前足で地面を 1 回ずつかき（爪あとの出る時と合わせる）、立ち上がって吠え、両手を叩きつける
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、open＝立ち上がり（0〜1。後ろ足を軸に起きる）、head＝頭の上げ下げ、nx・fx・fy＝足の運び（BallFigure.Foot）、
//     ba＝立った時の前足（1＝振り上げ、-1＝振り下ろし）、bx・by＝手前の前足のかき、dx・dy＝奥の前足のかき、draw＝口の開き、light＝まぶた
public class BearFigure : BallFigure
{
    public override float ShadowWidth => 62f;
    protected override double Stride => 14;
    protected override double Size => 1.5;
    const double Front = .84, SlamTime = .7;
    public override double TurnYaw => Front;
    public override double Cycle(double pace) => 34;

    static readonly Rgb[] Fur = Ramp(0x241d1a, 0x493b32, 0x6a5849);
    static readonly Rgb[] Dark = Ramp(0x1c1614, 0x31261f, 0x47382d);
    static readonly Rgb[] Claw = Ramp(0x8f8570, 0xcfc4a6, 0xe8dfc4);
    static readonly Rgb Black = new Rgb(17, 14, 13), Mouth = new Rgb(98, 54, 52);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 17, head = -.22 };

    public override Shot Motion(in Input i)
    {
        Shot o = Move(i);
        if (i.dead >= 0) return o;
        o.release = i.rage; if (i.rage > .5) o.pose.light = -1;   // 怒っている間：毛が逆立ち、目が赤い
        if (i.rage <= 0 && i.sinceRage < 1.6 && i.bite < 0 && i.rear <= 0) { o.pose.head = -.75 + .08 * Math.Sin(i.time * 9); o.pose.hy -= 1; o.pose.lean -= .06; }   // 解けた後：頭を下げて息をつく
        return o;
    }
    Shot Move(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 2, phase = i.phase };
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
        if (i.walking)   // 1 歩ごとに、体の重さが乗る
        {
            double w = i.phase * 4 * Math.PI, q = i.phase * 2 * Math.PI;
            Stepping(ref o.pose, 0, .68, Cycle(i.pace), Size); o.pose.hy += 1.3 * Math.Sin(w); o.pose.lean = -.04 + .04 * Math.Sin(w + .6); o.pose.head = -.4 + .1 * Math.Sin(w - 1.2); o.yaw = Front + .09 * Math.Sin(q); o.speed = Normal;
        }
        else if (i.idle % 3.4 > 1.7) { o.pose.hy += .5; o.pose.head = -.1; }
        if (i.time % 5.4 < .12) o.pose.light = 1;
        return o;
    }

    static Rgb FurSkin(double a, double b, double c, double t) => Flat(Fur, t);
    static Rgb LegSkin(double a, double b, double c, double t) => NightSkin(a, b, c, t);
    static Rgb BodySkin(double a, double b, double c, double t) => b < -.55 ? Flat(Dark, t) : Flat(Fur, t);
    static Rgb ClawSkin(double a, double b, double c, double t) => Flat(Claw, t + .6);
    static readonly Rgb Red = new Rgb(224, 52, 36);
    static readonly Skin RedEye = (a, b, c, t) => Red, WhiteEye = (a, b, c, t) => Stare;
    static Rgb NoseSkin(double a, double b, double c, double t) => Black;
    static Rgb MouthSkin(double a, double b, double c, double t) => Mouth;

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double _); BeginBalls(); double up1 = Clamp(shot.release, 0, 1);
        double r = Clamp(p.open, 0, 1), th = p.lean + r * 1.12, cl = Math.Cos(th), sl = Math.Sin(th); bool down = p.drop > .5;
        // 後ろ足の付け根を軸にして起きる
        double ax = p.hx - 9 + r * 3, ay = p.hy - 1 + p.jump; if (down) ay = p.hy;
        P C(double f, double h, double z = 0) => new P(ax + (f + 9) * cl - (h + 1) * sl, ay + (f + 9) * sl + (h + 1) * cl, z);

        // 後ろ足：太いもも、短いすね、かかとまで着く足
        for (int s = -1; s <= 1; s += 2)
        {
            Foot(shot.phase + WalkAt(false, s > 0), Clamp(p.fy, .3, .8), p.fx, 4, out double mx, out double my); mx *= p.nx; my *= p.nx; P hip = C(-9, -2, s * 4.8), foot = down ? new P(hip.x - 5, 2, s * 8) : new P(-9 + mx + r * 2, 1.9 + my, s * 5.6);
            P knee = new P(Mix(hip.x, foot.x, .5) + 1.5, Mix(hip.y, foot.y, .5), Mix(hip.z, foot.z, .5));
            Thick(hip, knee, 5.6, 4, FurSkin); Thick(knee, foot, 3.8, 3, LegSkin); Paw(new P(foot.x + 1.6, foot.y, foot.z), 0);
        }
        // 前足：四つ足の時は対角に歩き、立つと振り上げ・振り下ろす
        for (int s = -1; s <= 1; s += 2)
        {
            Foot(shot.phase + WalkAt(true, s > 0), Clamp(p.fy, .3, .8), p.fx, 4.4, out double mx, out double my); mx *= p.nx; my *= p.nx; P sh = C(8, -1.5, s * 5.6);
            double kx = s > 0 ? p.bx : p.dx, ky = s > 0 ? p.by : p.dy, up = Math.Max(0, p.ba), hit = Math.Max(0, -p.ba);
            P four = down ? new P(sh.x + 8, 2, s * 9) : new P(9.5 + mx + kx + hit * 3 + p.hx * .5, 1.9 + my + ky, s * 5.8);
            P high = new P(sh.x + Mix(6, 1.5, up), sh.y + Mix(-5, 11, up), s * Mix(8, 14, up)), low = new P(sh.x + 11, Math.Max(2.4, sh.y - 7), s * 4.5);
            double air = Clamp(r * 1.8, 0, 1); P free = new P(Mix(high.x, low.x, hit), Mix(high.y, low.y, hit), Mix(high.z, low.z, hit)), foot = new P(Mix(four.x, free.x, air), Mix(four.y, free.y, air), Mix(four.z, free.z, air));
            P el = new P(Mix(sh.x, foot.x, .5) + Mix(-1, 2.5, air * up), Mix(sh.y, foot.y, .5) - 1.5 * air * up, Mix(sh.z, foot.z, .5) + s * 1.5 * air);
            Thick(sh, el, 5, 3.9, FurSkin); Thick(el, foot, 3.8, 3.1, LegSkin); Paw(new P(foot.x + 1.2 * (1 - air), foot.y, foot.z), air * (up > .3 ? 1 : -.4));
        }
        // 胴：大きな尻・腹・肩のこぶ
        Ball(C(-8.5, -.4), 9, 8, 7.8, th, 0, BodySkin);
        Ball(C(-.5, -.2), 11, 8.6, 8, th, 0, BodySkin);
        Ball(C(7, .8), 8.6, 8.8, 7.8, th, 0, BodySkin);
        Ball(C(5.5, 7.6), 7.4, 6, 5.6, th, 0, FurSkin);
        for (int s = -1; s <= 1; s += 2)   // 垂れた毛の束と、こぶの上の逆立った毛
        {
            for (int k = 0; k < 7; k++) { double f = 11.5 - k * 4.1, l = Mix(14, 10, k / 6.0) * (k % 2 == 0 ? 1 : .8); P a = C(f, 5 - k * .3, s * 6.8), b = C(f - 2.4, 5 - l, s * 8.6); b.y = Math.Max(b.y, 2.2); Lock(a, b, 3, Fur, k); }
            for (int k = 0; k < 5; k++) Lock(C(11 - k * 3.6, 11 - k * .9, s * 2), C(6.5 - k * 4 + 1.5 * up1, 14.6 - k * 1.7 - k % 2 + (6.5 - k * .5) * up1, s * (3.8 - 1.4 * up1)), 2.4 + .3 * up1, Fur, k + 1);
        }
        Dot(C(-17.4, 2.5), 1.7, LegSkin);

        // 頭：四つ足では肩より低く前へ。立つと肩の上
        double ha = -.16 + p.head * .75 + r * .05; P nk = C(12, 2.4 + r * 1.5), hd = new P(nk.x + Mix(5.6, 4, r) * Math.Cos(ha), Math.Max(6.8, nk.y + 5 * Math.Sin(ha) + r * 3.4), 0);
        Thick(new P(nk.x - 1.5, nk.y, 0), hd, 7, 6, FurSkin);
        double ca = Math.Cos(ha), sa = Math.Sin(ha); P H(double f, double h, double z) => new P(hd.x + f * ca - h * sa, hd.y + f * sa + h * ca, z);
        for (int s = -1; s <= 1; s += 2) { Ball(H(-1.6, 5, s * 5), 1.4, 2.3, 2.3, ha, 0, (a, b, c, t) => a > .2 && b < .45 && Math.Abs(c) < .6 ? Dark[0] : Flat(Fur, t)); }
        Ball(hd, 6.2, 5.6, 6.1, ha, 0, (a, b, c, t) => a < -.05 ? Flat(Fur, t) : NightSkin(a, b, c, t));
        for (int k = 0; k < 9; k++) { double q = k * 2 * Math.PI / 9, u = Math.Cos(q), z = Math.Sin(q); Lock(H(-1.5, u * 4.4, z * 5.2), H(-6.5 - 1.2 * up1, u * (7.4 + 3 * up1) - 2.6 * (1 - up1), z * (8.6 + 2 * up1)), 2.6, Fur, k); }   // 首のまわり
        double gape = Clamp(p.draw, 0, 1);
        Ball(H(6, -1.2 + gape * .7, 0), 4.8, 2.5, 2.9, ha + gape * .12, 0, NightSkin);
        if (gape > .2) { Ball(H(4.6, -3 - gape * 2.2, 0), 3.8, 1.3, 2.4, ha - gape * .4, 0, NightSkin); Ball(H(5.4, -2.4 - gape * .9, 0), 3.2, .6 + gape * 1.2, 2.3, ha - gape * .2, 0, MouthSkin); for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) Dot(H(8.6 - k * 2, -2.7 + gape * .3, s * 1.9), .8, (a, b, c, t) => Stare); }
        Ball(H(10, -.1 + gape, 0), 1.4, 1.4, 1.9, ha, 0, NoseSkin);
        if (p.light < .5) for (int s = -1; s <= 1; s += 2) Dot(H(4.9, 1.7, s * 3.1), .95 + .2 * up1, p.light < -.5 ? RedEye : WhiteEye);
        Ink();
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
        for (int k = -1; k <= 1; k++) Ball(new P(at.x + 4 * Math.Cos(raised * .9), Math.Max(.6, at.y - .7 + 3 * Math.Sin(raised * .9)), at.z + k * 1.8), 2, .8, .75, raised * .9, 0, ClawSkin);
    }
}
