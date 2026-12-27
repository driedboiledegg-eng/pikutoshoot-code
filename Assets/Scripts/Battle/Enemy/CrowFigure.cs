using System;

// ★ 2026-12-26 鴉（1 章・2 章・0 章）。宙に浮いて羽ばたく、ざっくりした鳥（色は 3 段。羽 1 枚ずつは描かない）
//   ・青みのある黒い体、太いくちばし、先の割れた翼、扇の尾。目は白い光の点だけ（赤い目にしない）
//   ・動き：3 回ほど羽ばたく → 翼を広げて滑る、のくり返し（ずっと羽ばたくと忙しく、描く重さも増える）。つつく時は高く引いてから落ちてくる
//     黒羽の群れだけは予告なので、翼を高く広げて 3 回鳴く → 翼を打ち下ろして頭を突き出す
//   Pose の使い方：hx＝前後、hy＝体の高さ、lean＝体の傾き、head＝首の上げ下げ、by・bx＝翼の付け根・先の角度（×10）、
//     ba＝翼をたたむ（0〜1）、open＝くちばしの開き、light＝まぶた
public class CrowFigure : BallFigure
{
    public override float ShadowWidth => 24f;
    protected override double Stride => 12;
    const double Front = .8;
    public const double FlapTime = .393;   // 羽ばたき 1 回の秒
    public const float RestTime = 1.3f;   // 群れを放った後の休み（打ち下ろしの 0.3 秒を含む）
    public override bool Flies => true;
    public override double TurnYaw => Front;

    static readonly Rgb[] Black0 = Ramp(0x1b1c26, 0x31364a, 0x535d78), Black1 = Ramp(0x5a6072, 0x8a92a4, 0xb6bdc8);
    static readonly Rgb[] Wing0 = Ramp(0x17181f, 0x282b3a, 0x454d66), Wing1 = Ramp(0x4d5365, 0x767e92, 0xa1a9b8);
    Rgb[] Black => Friend > 0 ? Black1 : Black0; Rgb[] Wing => Friend > 0 ? Wing1 : Wing0;
    static readonly Rgb[] Beak = Ramp(0x3a3530, 0x6b6358, 0x9a9080);
    static readonly Rgb Eyes = new Rgb(12, 11, 14), Glint = new Rgb(236, 234, 220);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Hover = new Pose { hy = 23, lean = .22 };

    static void Flap(ref Pose p, double phase, double size = 1) { p.by = (1.5 + 7.5 * Math.Sin(phase)) * size; p.bx = (1 + 10 * Math.Sin(phase - .95)) * size; p.hy -= 1.6 * Math.Sin(phase - .5) * size; }

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Hover, yaw = Front, speed = Quick };
        if (i.dead >= 0) { o.pose.hy = 4; o.pose.lean = -.1; o.pose.by = -1.5; o.pose.bx = -2; o.pose.head = -.3; o.pose.light = 1; o.pose.drop = 1; o.speed = Normal; return o; }
        if (i.caw > 0)   // 翼を高く広げ、頭を上げて 3 回鳴く
        {
            double w = Ease(i.caw * 5), cry = Math.Max(0, Math.Sin(i.caw * Math.PI * 6 - .6));
            o.pose.hy += 5 * w; o.pose.lean = Mix(.22, .62, w); o.pose.by = 5.2 * w - 1.6 * cry; o.pose.bx = 7.6 * w - 2.5 * cry; o.pose.head = .5 * w + .25 * cry; o.pose.open = cry; o.speed = Quick;
            return o;
        }
        if (i.sinceCaw < .4) { double q = Ease(i.sinceCaw / .4); o.pose.hx = 4 * (1 - q); o.pose.by = -8 * (1 - q); o.pose.bx = -10 * (1 - q); o.pose.lean = -.1; o.pose.open = 1 - q; o.speed = Snap; return o; }
        if (i.sinceCaw < RestTime)   // 放った後：翼を半分たたみ、低い所で小さく羽ばたいて休む
        {
            Flap(ref o.pose, i.time * 13, .38); o.pose.hy -= 8; o.pose.lean = .02; o.pose.head = -.28; o.pose.by -= 2.5; o.pose.bx -= 3; o.speed = Normal;
            if (i.sinceCaw % .9 < .14) o.pose.light = 1;
            return o;
        }
        if (i.bite >= 0)   // 高く引いて、くちばしから落ちてくる
        {
            if (i.bite < .52) { double w = Ease(i.bite / .42); o.pose.hx = -4 * w; o.pose.hy += 6 * w; o.pose.lean = Mix(.22, .5, w); o.pose.by = 8 * w; o.pose.bx = 9 * w; o.speed = Normal; }
            else if (i.bite < .76) { o.pose.hx = 8; o.pose.hy -= 7; o.pose.lean = -.45; o.pose.ba = .55; o.pose.by = 5; o.pose.bx = 3; o.speed = Snap; }
            else { Flap(ref o.pose, i.time * 17); o.speed = Quick; }
            return o;
        }
        double T = i.time % 2.1;
        if (T < FlapTime * 3) { Flap(ref o.pose, T / FlapTime * Math.PI * 2); o.speed = 52; }
        else { double g = (T - FlapTime * 3) / .92; o.pose.by = 1.8; o.pose.bx = .4; o.pose.lean = .1; o.pose.hy -= 2.2 * Math.Sin(g * Math.PI); o.speed = Normal; }   // 滑る
        if (i.time % 4.1 < .12) o.pose.light = 1;
        return o;
    }

    Rgb BodySkin(double a, double b, double c, double t) => Flat(Black, t);
    Rgb WingSkin(double a, double b, double c, double t) => Flat(Wing, t);
    Rgb BeakSkin(double a, double b, double c, double t) => Flat(Beak, t);

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double _); BeginBalls();
        double cl = Math.Cos(p.lean), sl = Math.Sin(p.lean); bool down = p.drop > .5;
        P C(double f, double h, double z = 0) => new P(p.hx + f * cl - h * sl, p.hy + p.jump + f * sl + h * cl, z);

        // 尾：後ろへ開く扇
        for (int k = -2; k <= 2; k++) Bone(C(-7, -.4, k * .5), C(-16 + Math.Abs(k) * .8, -1.6, k * 2.1), 1.5, 1.3, WingSkin);
        // 翼：付け根 → ひじ → 先。先は 4 本に割れる
        double A = p.by * .1, B = p.bx * .1, fold = p.ba, L1 = 9 * (1 - .35 * fold), L2 = 11 * (1 - .5 * fold);
        for (int s = -1; s <= 1; s += 2)
        {
            P sh = C(2.4, 2.2, s * 2.6);
            P el = new P(sh.x + 1.2 - fold * 5, sh.y + L1 * Math.Sin(A), sh.z + s * L1 * Math.Cos(A));
            P tip = new P(el.x - 3.4 - fold * 8, el.y + L2 * Math.Sin(B), el.z + s * L2 * Math.Cos(B) * (1 - .4 * fold));
            for (int k = 0; k <= 6; k++) { double u = k / 6.0; Ball(new P(Mix(sh.x, el.x, u) - 2.2, Mix(sh.y, el.y, u) - .3, Mix(sh.z, el.z, u)), Mix(5, 5.6, u), 1.2, 1.6, p.lean * .5, 0, WingSkin); }
            for (int k = 1; k <= 6; k++) { double u = k / 6.0; Ball(new P(Mix(el.x, tip.x, u) - 2.4 + u, Mix(el.y, tip.y, u) - .3, Mix(el.z, tip.z, u)), Mix(5.4, 2.6, u), 1, 1.5, p.lean * .5, 0, WingSkin); }
            for (int k = 0; k < 4; k++)   // 風切り羽
            {
                double u = .52 + k * .16; P r = new P(Mix(el.x, tip.x, u) - 2, Mix(el.y, tip.y, u), Mix(el.z, tip.z, u));
                double dz = Math.Cos(B) * (1.2 + k * 1.5), dh = Math.Sin(B) * (1.2 + k * 1.5);
                Bone(r, new P(r.x - 6.4 + k * 1.9, r.y + dh - .6, r.z + s * dz), 1.05, .7, WingSkin);
            }
        }
        // 体・首・頭
        Ball(C(-2, 0), 8.4, 4.3, 4.1, p.lean, 0, BodySkin);
        Ball(C(3, .6), 5.2, 4.5, 4.1, p.lean, 0, BodySkin);
        P hd = C(8.4, 3.2 + p.head * 4); hd.x += .6; if (down) hd = new P(hd.x, 3.6, 0);
        Bone(C(5, 1.6), hd, 3.8, 3.2, BodySkin);
        Ball(hd, 3.9, 3.6, 3.6, 0, 0, BodySkin);
        if (Friend > 0) { P nk = C(5, 1.6); Garland(new P(Mix(nk.x, hd.x, .35), Mix(nk.y, hd.y, .35), 0), .3, 3.9, 3.6, 3.4, 9); }
        double bp = p.head * .9 + p.lean * .3 - .22;   // くちばし：上と下
        for (int k = 0; k <= 5; k++)
        {
            double u = k / 5.0, len = 7.6 * u, r = Mix(1.75, .5, u);
            Dot(new P(hd.x + 3 + len * Math.Cos(bp + p.open * .3), hd.y - .2 + len * Math.Sin(bp + p.open * .3) - u * u * .8, 0), r, BeakSkin);
            if (p.open > .15 && u < .85) Dot(new P(hd.x + 2.8 + len * .85 * Math.Cos(bp - p.open * .45), hd.y - 1.3 + len * .85 * Math.Sin(bp - p.open * .45), 0), r * .7, BeakSkin);
        }
        for (int s = -1; s <= 1; s += 2)
            Ball(new P(hd.x + 1.7, hd.y + .8, s * 2.6), 1.25, 1.3, 1.2, 0, 0, (a, b, c, t) => p.light > .5 ? Flat(Black, 1) : b > .1 && a > -.1 ? (Friend > 0 ? Kind : Glint) : Eyes);
        // 足：体の下にたたむ
        if (!down) for (int s = -1; s <= 1; s += 2) Bone(C(-1.5, -4, s * 1.7), C(-5, -6.4, s * 1.9), .9, .8, BeakSkin);
        Eye = At(hd.x + 2, hd.y + .8, 2.9); Eye2 = At(hd.x + 2, hd.y + .8, -2.9);
        Muzzle = At(hd.x + 10, hd.y - .5, 0);
    }
}
