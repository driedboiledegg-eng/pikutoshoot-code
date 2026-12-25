using System;

// ★ 2026-12-25 蛙（2 章 3・4・10 面）。前の絵くらいの、ざっくりした蛙
//   ・丸い体にまだらの背、オリーブ色の顔、クリーム色の大きな口、にらむ黒い目、橙の足。いぼ・指・口の中・瞳の色は描かない
//     （開発者「リアルすぎると苦手な人もいる。前のイラストのレベルでいい」）
//   ・脅威度 C なので動きも少なく：足を交互に出して歩く・低く跳びかかる・前足を振り下ろす。泡の守りだけは予告なので、のどを大きくふくらませる
//   ・向きは斜め前の 1 つだけ（左右は絵を裏返す）
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き、nx・ny／fx・fy＝対角の足の組の前後と高さ、bx・by＝振り上げた前足、
//     dx＝横へつぶれる幅、ba＝伸びた後ろ足（0〜1）、open＝のどのふくらみ、light＝まぶた（1 で閉じる）
public class FrogFigure : BallFigure
{
    public override float ShadowWidth => 32f;
    protected override double Stride => 9;
    const double Front = .98;
    public override double TurnYaw => Front;   // 振り向く途中の絵は無し。裏返すだけ

    // 色は 3 段だけ（影・ふつう・光）
    static readonly Rgb[] Back = Ramp(0x4b3e27, 0x7d6a41, 0x9e8a59);
    static readonly Rgb[] Face = Ramp(0x494b2b, 0x757643, 0x959258);
    static readonly Rgb[] Cream = Ramp(0x978361, 0xc9b993, 0xdbcfad);
    static readonly Rgb[] Foot = Ramp(0x64472a, 0x9a774d, 0xb89668);
    static readonly Rgb Black = new Rgb(24, 19, 15), Glint = new Rgb(238, 226, 190);
    static Rgb Flat(Rgb[] ramp, double tone) => ramp[tone < 1.5 ? 0 : tone < 3.7 ? 1 : 2];

    static readonly Pose Sit = new Pose { hy = 9.5, lean = .14 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Sit, yaw = Front, speed = Slow + 3 };
        if (i.dead >= 0) { o.pose.hy = 6.5; o.pose.dx = 2; o.pose.lean = 0; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.puff > 0) { double w = Ease(i.puff); o.pose.open = w; o.pose.hy += 1.5 * w; o.sway = w > .6 ? Math.Sin(i.time * 40) * .8 : 0; o.speed = Normal; return o; }   // のどをふくらませる
        if (i.sincePuff < .2) { o.pose.hy = 8; o.pose.dx = 1; o.speed = Snap; return o; }                                                                             // ぷっと吐く
        if (i.bite >= 0)   // 前足を上げて、振り下ろす
        {
            if (i.bite < .55) { double w = Ease(i.bite / .4); o.pose.hx = -2 * w; o.pose.by = 9 * w; o.pose.bx = 2 * w; o.speed = Normal; }
            else if (i.bite < .74) { o.pose.hx = 5; o.pose.bx = 5; o.speed = Snap; }
            else o.speed = Slow;
            return o;
        }
        if (i.rush)   // 低く跳びかかる
        {
            double q = Clamp(i.sinceRush / .48);
            o.pose.jump = 6 * Math.Sin(Math.PI * q); o.pose.ba = q < .6 ? .8 : .2; o.speed = Quick;
            return o;
        }
        if (i.walking) { double u = Feet(i.distance, 4.5, 3, ref o.pose); o.pose.hy += .8 * Math.Sin(u * Math.PI); o.speed = Quick; }
        else if (i.idle % 2.6 > 1.3) o.pose.hy += .6;   // ゆっくり息をする
        if (i.time % 5.2 < .12) o.pose.light = 1;
        return o;
    }

    // 背のまだら：前後・左右の決まった所に、黒い丸をいくつか
    static readonly double[,] Spots = { { .1, .42, .2 }, { .3, -.38, .17 }, { -.35, .12, .2 }, { -.3, -.55, .19 }, { -.45, .66, .17 }, { .02, -.02, .11 }, { -.75, -.2, .16 }, { -.05, .75, .14 }, { .02, -.72, .15 }, { -.7, .35, .13 } };
    static Rgb BackSkin(double a, double b, double c, double tone)
    {
        if (b < -.4) return Flat(Cream, tone);
        for (int i = 0; i < 10; i++) { double x = a - Spots[i, 0], z = c - Spots[i, 1]; if (x * x + z * z < Spots[i, 2] * Spots[i, 2]) return Flat(Back, tone - 2.4); }
        return Flat(Back, tone);
    }
    static Rgb LegSkin(double a, double b, double c, double tone) => Flat(Back, tone);
    static Rgb FootSkin(double a, double b, double c, double tone) => Flat(Foot, tone);
    static Rgb CreamSkin(double a, double b, double c, double tone) => Flat(Cream, tone + .4);
    static Rgb FaceSkin(double a, double b, double c, double tone) => b < -.12 - .22 * c * c ? Flat(Cream, tone + 1.2) : Flat(Face, tone);   // 口：両はしが下がる

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); BeginBalls();
        double J = p.jump, hy = p.hy, wide = p.dx + sway * .5, cl = Math.Cos(p.lean), sl = Math.Sin(p.lean), ext = p.ba, low = p.drop > .5 ? .8 : 1;
        P C(double f, double h, double z = 0) => new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z);

        for (int s = -1; s <= 1; s += 2)   // 後ろ足：丸いもも と 足先
        {
            double mx = s > 0 ? p.fx : p.nx, my = s > 0 ? p.fy : p.ny;
            Ball(new P(p.hx - 6 + mx * .4 - ext * 4, 6 + my * .5 + J, s * (11.5 + wide)), 7.4, 5.6 * low, 4.6, ext * .4, 0, LegSkin);
            Ball(new P(-4 + mx - ext * 11, 1.6 + my + J, s * (14.5 + wide - ext * 3)), 4.4, 1.6, 2.4, 0, s * .3, FootSkin);
        }
        Ball(C(-2, 0), 12.5, 9.8 * low, 12 + wide, p.lean, 0, BackSkin);
        if (p.open > .05) Ball(C(10 + p.open * 2, -4.5 - p.open), 4 + p.open * 5, 3.5 + p.open * 5, 6 + p.open * 5.5, p.lean, 0, CreamSkin);

        P hd = C(8.5, 1.4);
        Ball(hd, 8.8, 6.8 * low, 10.6 + wide * .5, p.lean * .6, 0, FaceSkin);
        for (int s = -1; s <= 1; s += 2)   // 目：黒い点と、内側へ下がるまぶた
        {
            Ball(new P(hd.x + 2.2, hd.y + 4.6 * low, s * 6.2), 3.6, 3.5, 3.5, 0, s * .4, (a, b, c, t) =>
            {
                double brow = .42 + c * s * .35;
                if (p.light > .5 || a < .15 || b > brow || b < -.5) return Flat(Face, t);
                return b > brow - .42 && c * s < -.25 ? Glint : Black;
            });
        }
        Eye = At(hd.x + 5, hd.y + 4, 6.2); Eye2 = At(hd.x + 5, hd.y + 4, -6.2);
        Muzzle = At(hd.x + 10, hd.y - 1, 0);

        for (int s = -1; s <= 1; s += 2)   // 前足：短い 1 本と、丸い足先
        {
            double mx = s > 0 ? p.nx : p.fx, my = s > 0 ? p.ny : p.fy, claw = s > 0 ? 1 : 0;
            P ft = new P(6.5 + mx * .8 + p.bx * claw + p.hx * .5, 1.7 + my + p.by * claw + J, s * (9.5 + wide + p.by * claw * .5));
            Bone(C(4, -3.5, s * (10 + wide * .4)), ft, 2.7, 2.1, FootSkin);
            Ball(new P(ft.x + 1.6, ft.y - .1, ft.z), 3.6, 1.8, 2.7, 0, 0, FootSkin);
        }
    }
}
