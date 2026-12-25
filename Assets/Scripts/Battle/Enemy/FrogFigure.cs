using System;

// ★ 2026-12-25 蛙（2 章 3・4 面、10 面）。前の絵の見た目と動きを受け継ぐ（開発者「見た目と動きは気に入ってる」）
//   ・いぼだらけの黄土色の背、オリーブ色の顔、クリーム色の大きな口、にらむ黒い目、橙の足先
//   ・対角の足を交互に出して歩く。近づくと後ろ足を伸ばして跳びかかり、前足でひっかいて口を開ける。泡の守りは、のどをふくらませて吐く
//   Pose の使い方：hx・hy＝胴の真ん中、lean＝胴の傾き（上向きが正）、head＝頭の傾き、nx・ny／fx・fy＝対角の足の組の前後と高さ、
//     bx・by＝振り上げた前足、dx＝横へつぶれる幅、ba＝伸びた後ろ足（0〜1）、open＝のどのふくらみ、draw＝口の開き、light＝まぶた（1 で閉じる）
public class FrogFigure : BallFigure
{
    public override float ShadowWidth => 34f;
    protected override double Stride => 9;
    public override bool Symmetric => true;

    static readonly Rgb[] Back = Ramp(0x2b2114, 0x4c3a1d, 0x74592a, 0x98793a, 0xbb9a4d, 0xd8bd72);
    static readonly Rgb[] Face = Ramp(0x2a2b14, 0x47491d, 0x676a28, 0x878834, 0xa9a546, 0xc9c068);
    static readonly Rgb[] Cream = Ramp(0x6e5230, 0x9c7a48, 0xc6a468, 0xe2c88c, 0xf2e0ae, 0xfaf0cc);
    static readonly Rgb[] Toe = Ramp(0x40261a, 0x71441f, 0xa06a32, 0xc98f4c, 0xe6b878, 0xf4d8a4);
    static readonly Rgb Black = new Rgb(18, 14, 12), Gold = new Rgb(222, 178, 76), Glint = new Rgb(250, 240, 208), Mouth = new Rgb(120, 52, 50);

    static readonly Pose Sit = new Pose { hy = 9.5, lean = .16, nx = 0, fx = 0 };

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { pose = Sit, yaw = i.want > 0 ? Mix(.62, 1.42, Clamp(i.want / 1.1)) : .62, speed = Slow + 3 };
        if (i.dead >= 0) { o.pose.hy = 5.5; o.pose.dx = 4; o.pose.lean = 0; o.pose.light = 1; o.pose.drop = 1; o.speed = Quick; return o; }
        if (i.puff > 0 || i.sincePuff < .5)   // 泡の守り：のどをふくらませて震える → ぷっと吐く → ぺたん
        {
            double r = i.sincePuff;
            if (r > .5) { double w = Ease(i.puff); o.pose.open = w; o.pose.hy = 9.5 + 2 * w; o.pose.lean = .16 + .2 * w; o.pose.dx = 1.5 * w; o.sway = w > .5 ? Math.Sin(i.time * 48) * 1.2 : 0; o.speed = Normal; }
            else if (r < .1) { o.pose.draw = 1; o.pose.hy = 11; o.pose.hx = 2; o.pose.lean = .3; o.pose.dx = -1.5; o.speed = Snap; }
            else { o.pose.hy = r < .25 ? 7.5 : 9.5; o.pose.dx = r < .25 ? 2.5 : 0; o.speed = r < .25 ? Quick : Slow; }
            return o;
        }
        if (i.bite >= 0)   // 前足を上げてのけぞる → 一気に振り下ろしてかみつく → ゆっくり戻る
        {
            double k = i.bite;
            if (k < .55) { double w = Ease(k / .4); o.pose.hx = -4 * w; o.pose.hy = 9.5 - 1.5 * w; o.pose.lean = .16 + .24 * w; o.pose.by = 11 * w; o.pose.bx = 3 * w; o.pose.dx = 1.5 * w; o.speed = Normal; }
            else if (k < .74) { o.pose.hx = 8; o.pose.hy = 10; o.pose.lean = -.02; o.pose.head = .1; o.pose.bx = 6; o.pose.by = 1; o.pose.draw = 1; o.pose.ba = .5; o.pose.dx = -1; o.speed = Snap; }
            else { o.pose.hx = 2; o.pose.ba = .1; o.speed = Slow; }
            return o;
        }
        if (i.rush)   // 跳びかかる：後ろ足を伸ばして弧を描く
        {
            double q = Clamp(i.sinceRush / .48);
            if (q < .1) { o.pose.hy = 7; o.pose.dx = 2; o.speed = Snap; return o; }
            o.pose.jump = 12 * Math.Sin(Math.PI * (q - .1) / .9); o.pose.ba = q < .6 ? 1 : .35; o.pose.lean = Mix(.42, -.2, q); o.pose.hy = 11; o.pose.dx = -1.5; o.pose.bx = q > .5 ? 5 : -3; o.speed = Quick + 8;
            return o;
        }
        if (i.sinceRush < .16) { o.pose.hy = 6.8; o.pose.dx = 3; o.speed = Snap; o.sway = -2; return o; }   // 着地でつぶれる
        if (i.walking)
        {
            double u = Feet(i.distance, 4.5, 4, ref o.pose), s = Math.Sin(u * Math.PI);
            o.pose.hy = 9.2 + 1.3 * s; o.pose.lean = .16 + .05 * s; o.pose.head = -.1 * s; o.speed = Quick;
        }
        // のどは、いつも細かく脈打つ。ときどき大きく一息・まばたき
        double b = i.time % 3.7; o.pose.open = .1 + .07 * Math.Sin(i.time * 15);
        if (b > 2.4 && b < 3) { o.pose.open = .38 * Math.Sin((b - 2.4) / .6 * Math.PI); if (!i.walking) o.pose.hy += .7; }
        double e = i.time % 2.9; if (e < .12) o.pose.light = 1;
        return o;
    }

    // 背の模様（いぼ・まだら）：上から見た 48×48 の表を 1 度だけ作る（前後 × 左右 → 明るさの足し引き）
    const int Cells = 48;
    static readonly float[] Pattern = Lay();
    static float[] Lay()
    {
        float[] t = new float[Cells * Cells]; const int n = 46;
        for (int y = 0; y < Cells; y++)
            for (int x = 0; x < Cells; x++)
            {
                double a = (y + .5) / Cells * 2 - 1, c = (x + .5) / Cells * 2 - 1, v = Math.Abs(c) < .09 ? .9 : Hash(Math.Floor(a * 7), Math.Floor(c * 7 + 9)) > .72 ? -.8 : 0;
                for (int i = 0; i < n; i++)
                {
                    double r = Math.Sqrt((i + .5) / n) * .98, g = i * 2.39996 + .5, size = .085 + Hash(i, 3) * .06, d = Math.Sqrt(Math.Pow(a - r * Math.Cos(g), 2) + Math.Pow(c - r * Math.Sin(g), 2)), kind = Hash(i, 8);
                    if (d > size + .035 || kind > .8) continue;
                    v = d > size ? -1.1 : kind < .45 ? -2.8 : 1.2;   // ふち・黒い斑・明るいいぼ
                }
                t[y * Cells + x] = (float)v;
            }
        return t;
    }
    static Rgb BackSkin(double a, double b, double c, double tone)
    {
        if (b < -.45) return Pick(Cream, tone);
        int y = (int)Clamp((a + 1) * .5 * Cells, 0, Cells - 1), x = (int)Clamp((c + 1) * .5 * Cells, 0, Cells - 1);
        return Pick(Back, tone + Pattern[y * Cells + x]);
    }
    static Rgb LegSkin(double a, double b, double c, double tone) => Pick(Back, tone + (Math.Sin(a * 7 + 1) > .45 ? -1.4 : .2));   // 足の縞
    static Rgb ToeSkin(double a, double b, double c, double tone) => Pick(Toe, tone + .3);
    static Rgb CreamSkin(double a, double b, double c, double tone) => Pick(Cream, tone + .4);
    static Rgb FaceSkin(double a, double b, double c, double tone)
    {
        double lip = -.1 - .22 * c * c;                                       // 口：両はしが下がる
        if (b < lip) return b > lip - .13 ? new Rgb(52, 38, 22) : Pick(Cream, tone + 1);
        if (b < lip + .16) return Pick(Cream, tone + .2);                      // くちびる
        if (Math.Abs(c) < .12) return Pick(Back, tone + 1);                    // 鼻筋
        if (a > .8 && b < .32 && Math.Abs(Math.Abs(c) - .26) < .07) return Face[0];   // 鼻の穴
        return Pick(Face, tone + (Hash(Math.Floor(a * 5 + 9), Math.Floor(c * 6 + 9)) > .7 ? -1.5 : 0));
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); BeginBalls();
        double J = p.jump, hy = p.hy + sway * .4, wide = p.dx - sway * .25, cl = Math.Cos(p.lean), sl = Math.Sin(p.lean), ext = p.ba;
        P C(double f, double h, double z = 0) => new P(p.hx + f * cl - h * sl, hy + J + f * sl + h * cl, z);
        double flat = p.drop > .5 ? .7 : 1;

        // 後ろ足：太ももを畳む ←→ 後ろへ伸ばす
        for (int s = -1; s <= 1; s += 2)
        {
            double mx = s > 0 ? p.fx : p.nx, my = s > 0 ? p.fy : p.ny;       // 対角の組：手前の後ろ足は、奥の前足と一緒
            P hip = C(-8, -2, s * (8 + wide * .5));
            P knee = new P(Mix(hip.x + 7, hip.x - 5, ext) + mx * .4, Mix(6.5 + my * .5 + J, hip.y - 3, ext), s * Mix(15 + wide, 10, ext));
            P heel = new P(Mix(-11 + mx, hip.x - 13, ext), Mix(2 + my + J, hip.y - 6, ext), s * Mix(14 + wide, 8, ext));
            Ball(new P((hip.x + knee.x) / 2, (hip.y + knee.y) / 2, (hip.z + knee.z) / 2), 7.6, 5.2 * flat, 4.6, Math.Atan2(knee.y - hip.y, knee.x - hip.x) * .6, 0, LegSkin);
            Bone(knee, heel, 3, 2.2, LegSkin);
            for (int k = -1; k <= 1; k++) { double a = k * .5 + .25, L = 6.5; P t = new P(heel.x + Mix(Math.Cos(a), -.9, ext) * L, Mix(1 + my + J, heel.y - 3, ext), heel.z + s * Math.Sin(a) * L * (1 - ext * .4)); Bone(new P(heel.x, heel.y - .6, heel.z), t, 1.5, 1.1, ToeSkin); }
        }
        // 胴
        Ball(C(-2, 0), 13 - wide * .2, (9.4 + p.open * .5) * flat, 12 + wide, p.lean, 0, BackSkin);
        // のどのふくらみ
        if (p.open > .05) Ball(C(11 + p.open * 2, -4.5 - p.open), 4 + p.open * 5.5, 3.5 + p.open * 5.5, 6 + p.open * 6, p.lean, 0, CreamSkin);

        // 頭
        double hp = p.lean * .6 + p.head + p.draw * .22; P hd = C(9, 1.6);
        double ch = Math.Cos(hp), sh = Math.Sin(hp);
        P Hd(double f, double h, double z) => new P(hd.x + f * ch - h * sh, hd.y + f * sh + h * ch, z);
        if (p.draw > .15)   // 開いた口：下あごと、口の中
        {
            Ball(new P(hd.x + 1.5, hd.y - 2 - p.draw * 4, 0), 8, 3, 9 + wide * .5, hp - p.draw * .5, 0, CreamSkin);
            Ball(new P(hd.x + 2, hd.y - 1.5 - p.draw * 2, 0), 7.6, 3 + p.draw, 8.4 + wide * .5, hp - p.draw * .2, 0, (a, b, c, t) => t < 2 ? Black : Mouth);
        }
        Ball(hd, 9.2, 6.4 * flat, 10.4 + wide * .6, hp, 0, FaceSkin);
        for (int s = -1; s <= 1; s += 2)   // 目：盛り上がったまぶたの下から、にらむ
        {
            P e = Hd(2.6, 4.6, s * 6.4); double lid = p.light;
            Ball(e, 3.9, 3.7, 3.6, hp, s * .5, (a, b, c, t) =>
            {
                double brow = Mix(.44, -.7, lid) + c * s * .3;               // 内側へ下がるまぶた
                if (a < .1 || b > brow || b < -.62) return Pick(Face, t + (b > brow ? .5 : -.8));
                if (b > brow - .24) return Black;
                if (b > brow - .5 && c < -.2 && a > .3) return Glint;
                return Math.Abs(c) < .62 ? Black : Gold;
            });
        }
        Eye = At(hd.x + 6, hd.y + 4, 6.4); Eye2 = At(hd.x + 6, hd.y + 4, -6.4);
        Muzzle = At(hd.x + 11, hd.y - 1, 0);

        // 前足：ひじを張って、つま先は少し内へ
        for (int s = -1; s <= 1; s += 2)
        {
            double mx = s > 0 ? p.nx : p.fx, my = s > 0 ? p.ny : p.fy, claw = s > 0 ? 1 : .15;
            P sh0 = C(6, -2.5, s * (9 + wide * .4)), ft = new P(9.5 + mx + p.bx * (J > 1 ? 1 : claw) + p.hx * .5, 1.4 + my + p.by * claw + J + Math.Min(J, 5) * .5, s * (10 + wide + p.by * claw * .55));
            P el = new P((sh0.x + ft.x) / 2 - 1.5, (sh0.y + ft.y) / 2 + .5, s * (13.5 + wide));
            Bone(sh0, el, 3.1, 2.4, LegSkin); Bone(el, ft, 2.3, 1.7, ToeSkin);
            for (int k = -1; k <= 1; k++) { double a = k * .65 - .1; Bone(ft, new P(ft.x + Math.Cos(a) * 4.4, ft.y - .5, ft.z + s * Math.Sin(a) * 4.4), 1.3, .9, ToeSkin); }
        }
    }
}
