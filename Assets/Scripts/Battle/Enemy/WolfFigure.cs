using System;

// ★ 2026-12-26 狼（1 章・9 章）。四本足の動物
//   ・野の狼：灰をかぶったような、ぼさぼさに垂れた毛。顔と足は黒く沈み、白い点の目だけが見える。肩が高く、頭は肩より低い、腹は細い
//   ・笛の仲間（Friend）：前の明るい毛・琥珀色ではなく淡い緑の目・葉の首輪
//   ・動き：対角の足で速足 → 速くなると、後ろ足で蹴って伸びる駆け足。沈んでから跳びついてかむ → 跳びのく。頭を空へ向けて吠える（群猟）
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、head＝首の上げ下げ（1 で空を向く）、nx・ny・fx・fy＝足の運び（BallFigure.Gait）、
//     bx＝口の開き、by＝尾の上がり、light＝まぶた
public class WolfFigure : BallFigure
{
    public override float ShadowWidth => 44f;
    protected override double Stride => 14;
    protected override double Size => Friend > 1 ? 1.62 : 1.18;
    const double Front = .82; public const float HowlTime = .85f;
    public override double TurnYaw => Front;
    public override bool FacesTravel => true;
    public override double Cycle(double pace) => Clamp(26 + 8 * pace, 32, 66) * (Friend > 1 ? 1.3 : 1);
    bool Wild => Friend == 0;

    static readonly Rgb[] Fur0 = Ramp(0x35363a, 0x5f6063, 0x7f7f7a), Fur1 = Ramp(0x7d7a70, 0xb3b0a2, 0xd8d5c6);
    static readonly Rgb[] Back0 = Ramp(0x1f2024, 0x3b3d42, 0x5c5e61), Back1 = Ramp(0x5c5b54, 0x85847a, 0xa9a89b);
    static readonly Rgb[] Pale0 = Ramp(0x57554f, 0x8d897d, 0xb9b4a4), Pale1 = Ramp(0xa9a497, 0xdcd8c8, 0xf3f0e2);
    Rgb[] Fur => Friend > 0 ? Fur1 : Fur0; Rgb[] Back => Friend > 0 ? Back1 : Back0; Rgb[] Pale => Friend > 0 ? Pale1 : Pale0;
    static readonly Rgb Black = new Rgb(18, 17, 19), Mouth = new Rgb(104, 58, 58);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Stand = new Pose { hy = 19, head = .12 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Stand, yaw = Front, speed = Slow + 3, phase = i.phase }; if (Wild) o.pose.head = -.16;
        o.pose.open = i.pack;   // 群猟の連携：背と首の毛が逆立つ
        if (i.dead >= 0) { o.pose.hy = 6.5; o.pose.head = -.5; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.bite >= 0)   // 沈んで溜め、跳びついてかむ
        {
            if (i.bite < .55) { double w = Ease(i.bite / .42); o.pose.hx = -4.5 * w; o.pose.hy -= 4 * w; o.pose.lean = -.08 * w; o.pose.head = -.2 * w; o.pose.by = .25 * w; o.speed = Normal; }
            else if (i.bite < .76) { o.pose.hx = 7; o.pose.jump = 3; o.pose.lean = .12; o.pose.head = .1; o.pose.bx = 1; o.pose.by = .5; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.away)   // かんだ後：前足で押して、こちらを見たまま跳びのく
        {
            Stepping(ref o.pose, 1, .3, Cycle(i.pace), Size); o.pose.lean = .16; o.pose.jump = 3.5; o.pose.head = -.3; o.pose.by = .3; o.speed = Quick;
            return o;
        }
        if (i.sinceHowl < HowlTime)   // 吠える：頭を空へ
        {
            double q = i.sinceHowl / HowlTime, w = Ease(q * 5) * (1 - Ease((q - .8) * 5));
            o.pose.head = Mix(.12, 1, w); o.pose.lean = .13 * w; o.pose.hx = -1.5 * w; o.pose.bx = w; o.pose.by = .15 * w; o.pose.light = w > .5 ? 1 : 0; o.speed = Quick;
            return o;
        }
        if (i.walking || i.rush)
        {
            double run = Ease((i.pace - 1.3) / .9), low = i.pace < 1 ? .2 : 0;   // ゆっくりの時は、頭を下げて忍び寄る
            Stepping(ref o.pose, run, Mix(.5, .3, run), Cycle(i.pace), Size);
            o.yaw = Heading(Front, i.climb, run); o.pose.hy -= 1 + 1.5 * run + 2.2 * i.pack; o.pose.head = (Wild ? -.2 : -.06) - low - .08 * i.pack; o.pose.by = .15 + .35 * run; o.sway = Math.Sin(i.phase * 2 * Math.PI) * 1.3; o.speed = Quick;
        }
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
        double run = p.ny * p.nx, w = shot.phase * 2 * Math.PI, ext = -Math.Cos(w + .5) * run, trot = (1 - p.ny) * p.nx; bool down = p.drop > .5;
        double J = p.jump + 3.4 * Math.Max(0, -ext) + 1.3 * trot * Math.Abs(Math.Sin(w)), hy = p.hy, lean = p.lean + .13 * run * Math.Sin(w - .3), cl = Math.Cos(lean), sl = Math.Sin(lean);
        P C(double f, double h, double z = 0) { f *= 1 + .13 * ext; return new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z); }

        // 尾：太く、後ろ下へたれる。駆けると後ろへ流れる
        P t0 = C(-13, 2.2);
        for (int k = 0; k <= 7; k++)
        {
            double u = k / 7.0, r = (2 + 2.6 * Math.Sin(Math.PI * Math.Pow(u, .9) * .92)) * (Wild ? .8 : 1);
            P q = new P(t0.x - 18 * u * (.72 + .35 * p.by), Math.Max(r, t0.y - 11 * u * (1 - p.by * 1.15) - 1.5 * Math.Sin(u * Math.PI) + 2 * ext * u), sway * u * u);
            Dot(q, r, u > .3 ? BackSkin : FurSkin);
            if (Wild && k > 1) Lock(q, new P(q.x - 4.5, Math.Max(.6, q.y - 4.5), q.z + (k % 2 * 2 - 1) * 1.5), 1.6, Back, k);
        }
        // 足 4 本：長い。野の狼は、ひざから下が黒い
        for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++)
        {
            Gait(p, shot.phase, e == 0, s > 0, 4.5 + 2.5 * p.ny, out double mx, out double my);
            P hip = C(e == 0 ? 8.5 : -10, -1.5, s * 3.6), foot = down ? new P(hip.x + (e == 0 ? 9 : -6), 1.6, s * 7) : new P((e == 0 ? 8.5 : -10.5) + mx + p.hx * .35, 1.5 + my + J * .85, s * 4);
            double bend = my * .35;   // 上げた足は、ひざを折る
            P knee = new P(Mix(hip.x, foot.x, .5) + (e == 0 ? .7 + bend : -2.2 - bend * .4), Mix(hip.y, foot.y, .52), Mix(hip.z, foot.z, .5));
            Bone(hip, knee, e == 0 ? 3.2 : 4.2, 2, FurSkin); Bone(knee, foot, 1.9, 1.5, Wild ? NightSkin : LegSkin);
            Ball(new P(foot.x + 1.2, foot.y, foot.z), 2.7, 1.5, 1.8, 0, 0, Wild ? NightSkin : PawSkin);
        }
        // 胴：腰・細い腹・深い胸
        Ball(C(-8.5, .2), 7.4, 6, 5.1, lean, 0, BodySkin);
        Ball(C(-.5, Wild ? 1.1 : .5), 10.5, Wild ? 4.4 : 5.2, Wild ? 4 : 4.7, lean, 0, BodySkin);
        Ball(C(7.4, Wild ? 1.6 : .6), 7, 7.2, Wild ? 5.2 : 5.7, lean, 0, BodySkin);

        if (Wild) for (int s = -1; s <= 1; s += 2)   // 垂れた毛の束：肩から腰へ、だんだん短く
        {
            for (int k = 0; k < 6; k++) { double f = 10.5 - k * 4, l = Mix(10.5, 5, k / 5.0) * (k % 2 == 0 ? 1 : .76); Lock(C(f, 3.6, s * 4.4), C(f - 3 - 2 * run, 3.6 - l, s * 5.8), 2.7, Fur, k); }
            for (int k = 0; k < 5; k++) Lock(C(10.5 - k * 4, 6 - k * .4, s * 2), C(5.8 - k * 4.2 + 1.6 * p.open, 8.8 - k * .8 - (k % 2) * 1.2 + (5 - k * .35) * p.open, s * (3.4 - 1.6 * p.open)), 2.3, Back, k);   // 逆立った背
        }

        // 首と頭。首のまわりに厚い毛
        double na = .28 + p.head * 1.0, ha = -.12 + p.head * .95; if (down) { na = -.5; ha = -.1; }
        P nb = C(10.5, Wild ? 3.2 : 2.4), hd = new P(nb.x + 8.6 * Math.Cos(na), Math.Max(5.6, nb.y + 8.6 * Math.Sin(na)), 0);
        P mid = new P(Mix(nb.x, hd.x, .42), Mix(nb.y, hd.y, .42), 0);
        Ball(mid, 6, 6.7, 6.1, na * .6, 0, (a, b, c, t) => b > .5 ? Flat(Back, t) : a > .1 && b < -.1 ? Flat(Pale, t + .2) : Flat(Fur, t));
        if (Wild) for (int k = 0; k < 9; k++)   // 首のまわりの、長い毛の束
        {
            double q = k * 2 * Math.PI / 9, up = Math.Cos(q), z = Math.Sin(q), l = k % 2 == 0 ? 7.5 : 5.6;
            Lock(new P(mid.x + 1.5, mid.y + up * 5, z * 4.6), new P(mid.x - l * .75, mid.y + up * 7.4 - (up < 0 ? 2.4 : .6) + (up > 0 ? 3.6 * up * p.open : 0), z * (7 + 1.6 * p.open)), 2.7, up > .5 ? Back : up < -.2 ? Pale : Fur, k);
        }
        else for (int s = -1; s <= 1; s += 2) Bone(new P(mid.x - .5, mid.y - 2.5, s * 4.6), new P(mid.x - 2.6, mid.y - 6.6, s * 3.4), 2.4, 1, FurSkin);   // 毛の先
        if (Friend > 0) Garland(new P(mid.x - 1.2, mid.y - .6, 0), na * .6, 6.4, 5.8, Friend > 1 ? 7 : 5.4, Friend > 1 ? 13 : 11);
        double ca = Math.Cos(ha), sa = Math.Sin(ha);
        P H(double f, double h, double z) => new P(hd.x + f * ca - h * sa, hd.y + f * sa + h * ca, z);
        double lay = run > .5 || p.bx > .5 || down ? 1 : 0;   // 耳を寝かせる
        for (int s = -1; s <= 1; s += 2)
            for (int k = 0; k <= 5; k++) { double u = k / 5.0; Ball(H(-1.8 - u * (1 + 3.4 * lay), 3.2 + u * (5.6 - 2.8 * lay), s * (3 + u * 1.1)), Mix(1.9, .7, u), 1.4, Mix(2.5, .7, u), 0, 0, u > .7 ? BackSkin : (a, b, c, t) => a > .35 ? Flat(Back, t) : Flat(Fur, t)); }
        if (Wild) { Ball(hd, 5.6, 4.6, 5, ha, 0, (a, b, c, t) => a < -.25 ? Flat(Back, t) : NightSkin(a, b, c, t)); Ball(H(6.6, -1.4, 0), 6.4, 2.3, 2.4, ha, 0, NightSkin); }
        else Ball(hd, 5.6, 4.7, 5.4, ha, 0, (a, b, c, t) => b < -.1 && Math.Abs(c) > .3 ? Flat(Pale, t + .6) : b > .45 && Math.Abs(c) < .4 ? Flat(Back, t + 1) : Flat(Fur, t));
        if (!Wild) Ball(H(6, -1.1, 0), 5.6, 2.5, 2.7, ha, 0, (a, b, c, t) => b < .15 || Math.Abs(c) > .72 ? Flat(Pale, t + .8) : Flat(Fur, t));   // 鼻づら
        if (p.bx > .2) for (int k = 0; k <= 3; k++) { double u = k / 3.0; Dot(H(4 + u * 4.8, -3.2 - u * 3 * p.bx, 0), 1.7 - .5 * u, Wild ? NightSkin : PaleSkin); if (k > 0) Dot(H(4.6 + u * 4.2, -2.5 - u * 1.5 * p.bx, 0), 1.35, MouthSkin); }
        if (Wild && p.bx > .4) for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) Dot(H(6 + k * 2.2, -2.9, s * 1.9), .7, (a, b, c, t) => Stare);   // 牙
        Dot(H(11.2, -.5, 0), 1.45, NoseSkin);
        for (int s = -1; s <= 1; s += 2)
            if (Wild) { if (p.light < .5) Dot(H(3.8, 1.1, s * 3.1), 1.15, (a, b, c, t) => Stare); }
            else Ball(H(3.4, 1.1, s * 3.4), 1.35, 1.25, 1.3, 0, 0, (a, b, c, t) => p.light > .5 ? Flat(Back, 1) : b < .5 && a > -.2 ? Kind : Black);
        if (Wild) Ink();
        P e1 = H(4, 1.1, 4), e2 = H(4, 1.1, -4), m = H(12, -1.4, 0);
        Eye = At(e1.x * Size, e1.y * Size, e1.z * Size); Eye2 = At(e2.x * Size, e2.y * Size, e2.z * Size); Muzzle = At(m.x * Size, m.y * Size, 0);
    }
}
