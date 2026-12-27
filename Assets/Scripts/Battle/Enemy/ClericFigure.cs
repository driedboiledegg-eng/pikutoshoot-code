using System;

// ★ 2026-12-26 聖職者（C。1 章 7・8 面。武器は持たず、後ろから祈りの灯で仲間を守る。土台は LanternFigure）
//   見える姿：古い布と糸を巻きつけた、背の低い繭。縦の細いすき間の奥に、灯りが 1 つ
//   本当の姿：礼拝堂の布をかぶって祈る聖職者（中身は描かない）
//   祈りの灯の時だけ、すき間が開いて灯りがもれる（どの敵を先に狙うかの手がかり）
//   Pose：hy・lean・head は LanternFigure と同じ。open＝すき間の開き（0〜1）、light＝灯りの明るさ（0〜1）
public class ClericFigure : LanternFigure
{
    public override float ShadowWidth => 40f;
    protected override double Stride => 5;
    static readonly Rgb Linen = new Rgb(124, 113, 106), LinenLight = new Rgb(154, 142, 131), LinenDark = new Rgb(84, 74, 74), Deep = new Rgb(50, 43, 46), String = new Rgb(186, 172, 152), Old = new Rgb(74, 72, 94);
    static readonly Pose Calm = new Pose { hy = 20, lean = .16, head = .24, nx = -4, fx = 5, light = .35 };

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); f.pose.light = i.dead < .15 ? .6 : 0; f.pose.open = .5; return f; }
        Shot o = new Shot { yaw = .5, pose = Calm };
        if (i.pray > 0) { double q = Ease(i.pray * 1.2); o.pose.hy = 17.5 + 3 * q; o.pose.lean = .22 - .18 * q; o.pose.head = .4 - .42 * q; o.pose.open = q; o.pose.light = .35 + .55 * q; o.sway = 1.4 * Math.Sin(i.time * 17) * q; o.speed = Normal; return o; }
        if (i.sincePray < .9) { o.pose.hy = 21; o.pose.lean = .02; o.pose.head = -.04; o.pose.open = 1; o.pose.light = i.sincePray < .5 ? 1.8 : 1; o.sway = i.sincePray < .15 ? 5 : 0; o.speed = Quick; return o; }
        if (i.stagger) { o.pose.hy = 16.5 + .3 * Math.Sin(i.time * 2.2); o.pose.lean = .3; o.pose.head = .62; o.pose.open = 0; o.pose.light = .12; o.speed = Slow; return o; }   // 祈った後：灯りが弱まり、深くうつむく
        if (i.bite >= 0) { if (i.bite < .5) { o.pose.lean = -.02; o.pose.hx = -3; } else if (i.bite < .72) { o.pose.lean = .5; o.pose.hx = 6; o.sway = -5; o.speed = Snap; } return o; }
        if (i.walking) { Pose legs = Calm; double u = Feet(i.distance, 3.5, 2, ref legs), side = Math.Cos(i.distance / Stride * Math.PI); o.pose = legs; o.pose.hy = 19.4 + .9 * Math.Sin(u * Math.PI); o.pose.lean = .2; o.yaw = .5 + .1 * side; o.sway = 2.6 * side; return o; }   // 小さな歩幅で、よちよちと揺れる
        o.speed = Slow; double t = (i.idle + Kind * 1.4) % 5.5; o.pose.hy = 20 + .4 * Math.Sin(i.idle * 1.7 + Kind); o.pose.light = .35 + .08 * Math.Sin(i.idle * 4.3 + Kind); if (t > 2.4 && t < 4) { o.pose.head = .46; o.pose.hy = 18.8; }   // こくり、とうつむく
        return o;
    }

    // 体を巻く帯・糸：高さ u0（左）から u1（右）へ
    void Wrap(double u0, double u1, double r, double thick, Rgb c, double gap)
    {
        P q = default; const int N = 14; for (int k = 0; k <= N; k++)
        {
            double a = Math.PI * k / N, x = -Math.Cos(a); P e = On(Mix(u0, u1, k / (double)N) - .035 * Math.Sin(a), x * r * wide, Math.Sin(a) * r * wide); if (k > 0 && !(gap > 0 && Math.Abs(x + .28) < gap)) Limb(q, e, thick, thick, c.Mul(x < -.4 ? 1.08 : x > .5 ? .7 : 1)); q = e;
        }
    }
    static double R(double u) => u < .42 ? Mix(.80, 1.02, u / .42) : Mix(1.02, .30, Math.Pow((u - .42) / .58, 1.5));   // 繭のふくらみ：下も上もすぼまる

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 58, 14, sway); double o = Clamp(p.open), gap = .12 + .2 * o; Shoes(p);
        Tier(.02, .92, .22, .84, Deep.Mul(1.2), 301 + Kind, 11); Tier(.06, .86, .34, .9, LinenDark, 302 + Kind, 5);   // 引きずる布の端
        Tier(.12, .98, .56, 1.02, Linen.Mul(.9), 303 + Kind, 1); Tier(.40, 1.06, .80, .66, Linen, 305 + Kind, 1); Tier(.66, .84, .98, .22, Linen.Mul(1.08), 307 + Kind, 1);
        P On2(double u, double x) => On(u, x * wide * R(u), Math.Sqrt(Math.Max(0, 1 - x * x)) * wide * R(u) + .6);
        // 巻いた帯：左上がりと右上がりが、すき間の両わきで交わる。間に布が見える
        for (int k = 0; k < 4; k++) { double u = .1 + k * .17 + Vary(k, .03), d = (k & 1) == 0 ? .3 : -.27; if (d < 0) u += .24; double r = R(u + d / 2) * 1.05; Rgb c = k == 1 + Kind % 3 ? Old : k == 3 ? LinenLight : Linen.Mul(1.12); Wrap(u - .03, u - .03 + d, r, 1.3, LinenDark.Mul(.75), gap); Wrap(u, u + d, r, 1.6, c, gap); Wrap(u + .022, u + .022 + d, r * 1.02, .5, c.Mul(1.22), gap); }
        // すき間：黒い中に灯り
        for (int s = 0; s <= 24; s++) { double u = .17 + s * .026, w = Math.Pow(Math.Sin(Math.PI * Math.Min(1, (s + .8) / 25.0)), .8) * (1.5 + 3.4 * o); P c = On2(u, -.28); Limb(new P(c.x, c.y, c.z - w), new P(c.x, c.y, c.z + w), 1.1, 1.1, Dark); }
        P lamp = On2(.46, -.28); lamp.z += .5; keep = true;
        if (p.light > .05) { double k = Math.Min(1, p.light), r = 1.4 + 1.3 * o + 1.4 * Math.Max(0, p.light - 1); Limb(new P(lamp.x, lamp.y - 1, lamp.z), new P(lamp.x, lamp.y + 2 + 6 * o, lamp.z), r, r * .4, new Rgb(255, 166, 78).Mul(.55 + .45 * k)); if (k > .3) Limb(lamp, new P(lamp.x, lamp.y + 2.5 * o, lamp.z), r * .5, .6, new Rgb(255, 232, 176).Mul(.65 + .35 * k)); }
        keep = false; Glim(lamp, p.light * (.4 + .4 * o)); Eye = Eye2 = At(lamp.x, lamp.y, lamp.z); Muzzle = Eye;
        for (int k = 0; k < 6; k++) { double u = .2 + k * .125 + Vary(k + 9, .03), d = (k & 1) == 0 ? -.34 : .3; Wrap(u - d * .5, u + d * .5, R(u) * 1.03, .45, String, o > .4 && k < 5 ? gap : 0); }   // 細い糸だけが、すき間を渡る
        // 頭の先：絞った布の端が、前へ垂れる
        P top = Spine(.95); for (int k = 0; k < 5; k++) { double a = .5 + k * .3 + sway * .04; P m = new P(top.x + Math.Sin(a) * 4, top.y + Math.Cos(a) * 4 + 1, top.z + (k - 2)), e = new P(m.x + Math.Sin(a + .7) * (4 + 3 * Hash(k, 5)), m.y + Math.Cos(a + .7) * 5, m.z); Limb(top, m, 2, 1.6, k % 2 == 0 ? Linen : LinenDark); Limb(m, e, 1.5, .7, k % 2 == 0 ? LinenLight : Linen); }
        Wrap(.905, .925, .36, .9, String, 0);
        for (int k = 0; k < 5; k++) { P a = On(.22 + k * .13, (k % 2 == 0 ? .7 : -.66) * wide * R(.22 + k * .13), wide * .5), b = new P(a.x - .5 * sway + (Hash(k, 2) - .5) * 3, Math.Max(1, a.y - 7 - 5 * Hash(k, 8 + Kind)), a.z + 1); Line(a, b, String.Mul(.85)); }   // ほどけた糸
        Lit(12 + 20 * o + 18 * Math.Max(0, p.light - 1));
    }
}
