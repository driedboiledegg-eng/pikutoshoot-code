using System;

// ★ 2026-12-26 名もなき民（D）。小さな蓑の塊が、竿の先の灯りを前に揺らして近づく（土台は LanternFigure）
//   怖くても、灯りを消さずに来る：立ち止まると小さく震え、体当たりの前は灯りを引いて縮こまる
public class VillagerFigure : LanternFigure
{
    // ★ 浜の漁師（1 章 1 面）：直していた網を引きずり、竿の先には灯りの代わりにガラスの浮き玉
    public bool Fisher;
    public override float ShadowWidth => 32f;
    protected override double Stride => 8;
    static readonly Pose Calm = new Pose { hy = 20, lean = .16, nx = -3, fx = 4, ba = .62, light = 1 };

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) return Fall(i.dead);
        Shot o = new Shot { yaw = .61, pose = Calm };
        if (i.bite >= 0)   // 体当たり：縮こまる → 止まる → 一気に前へ → ゆっくり戻る
        {
            Aim(i.want, out double yaw, out _); o.yaw = yaw; double b = i.bite;
            if (b < .5) { o.pose.hy = 15.5; o.pose.lean = -.12; o.pose.head = .25; o.pose.open = .55; o.pose.ba = .22; o.pose.hx = -3; o.pose.light = .8; o.sway = 2; o.speed = Slow + 6; }
            else if (b < .72) { o.pose.hy = 20.5; o.pose.lean = .62; o.pose.ba = 1; o.pose.hx = 7; o.pose.nx = -8; o.pose.fx = 11; o.sway = -5; o.speed = Snap; }
            else { o.pose.lean = .3; o.pose.hy = 18.5; o.speed = Slow; }
            return o;
        }
        if (i.flinch)   // 仲間が倒れた：首をすくめて、灯りを胸へ引き寄せる
        { o.pose.hy = 14.5; o.pose.lean = -.16; o.pose.head = .3; o.pose.open = .5; o.pose.ba = .18; o.pose.hx = -4; o.sway = 3; o.speed = Quick; return o; }
        if (i.stagger)  // 体当たりの後：のけぞって、よろける
        { o.pose.hy = 18; o.pose.lean = -.2; o.pose.nx = -9; o.pose.fx = 8; o.pose.ba = .95; o.pose.hx = -2; o.sway = 5; o.speed = Quick; return o; }
        if (i.shiver && !i.walking)   // 間合いの外で、踏み出せずに震える。時々のぞく
        {
            double s = (i.time + Kind * .7) % 1.6; bool peek = s > 1.1; o.pose.hy = peek ? 19.6 : 17; o.pose.lean = peek ? .3 : .04; o.pose.head = peek ? .05 : .2; o.pose.ba = peek ? .8 : .42; o.pose.open = .3;
            o.sway = ((int)(i.time / .08) & 1) == 0 ? 1.8 : -1.8; o.speed = Normal; return o;
        }
        if (i.walking)
        {
            Pose legs = Calm; double u = Feet(i.distance, 5, 3, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 19.4 + 1.1 * Math.Sin(u * Math.PI); o.pose.lean = .2 + .05 * Math.Sin(u * Math.PI * 2); o.pose.ba = .62 + .05 * side; o.yaw = .61 + .13 * side; o.sway = 2.6 * side; o.speed = Quick; return o;
        }
        o.speed = Slow + 3; double t = i.idle % 4.4;
        o.pose.hy = 20 + .4 * Math.Sin(i.idle * 2.2);
        if (t > 1.4 && t < 2.2) { o.pose.ba = .78; o.pose.lean = .3; o.pose.head = .12; }                                                  // 灯りを差し出して、のぞく
        else if (t > 3 && t < 3.7) { o.pose.hy = 18.4; o.pose.ba = .5; o.sway = ((int)(t / .07) & 1) == 0 ? 1.6 : -1.6; o.speed = Quick; }   // 震える
        return o;
    }

    void Net()   // 肩から掛かり、後ろへ引きずる網。ふちに木の浮き
    {
        Rgb cord = new Rgb(168, 158, 128); const int A = 7, B = 6; P[,] g = new P[A + 1, B + 1];
        for (int i = 0; i <= A; i++) for (int j = 0; j <= B; j++)
        {
            double a = Math.PI * (.02 + .74 * i / A), v = j / (double)B, r = wide * (.56 + .56 * v), back = Math.Max(0, Math.Cos(a));
            g[i, j] = On(Math.Max(.015, .76 - v * (.60 + .14 * back) + .02 * Math.Sin(i * 2.1 + Kind)), Math.Cos(a) * r + back * v * v * 13 + hemSway * .5 * v, Math.Sin(a) * r + 1.5);
        }
        for (int i = 0; i <= A; i++) for (int j = 0; j < B; j++) { if (Hash(i * 5 + j, 41 + Kind) < .1) continue; Rgb c = (i + j) % 3 == 0 ? cord.Mul(.72) : cord; if (i < A) Line(g[i, j], g[i + 1, j + 1], c); if (i > 0) Line(g[i, j], g[i - 1, j + 1], c); }
        for (int i = 0; i <= A; i += 2) { P q = g[i, B]; Limb(q, new P(q.x + 1, q.y + .6, q.z), 2.1, 1.8, i % 4 == 0 ? new Rgb(176, 134, 86) : new Rgb(146, 108, 70)); }
    }
    void Float(P tip, double swing)   // 縄の編み袋に入ったガラスの浮き玉
    {
        keep = true; double hang = Math.Min(5, Math.Max(0, tip.y - 9)); P m = new P(tip.x - Math.Sin(swing) * (hang + 5), tip.y - hang - 5, tip.z);
        Line(tip, m, Rope.Mul(.8)); Limb(m, m, 5.4, 5.4, new Rgb(30, 52, 56)); Limb(m, m, 4.5, 4.5, new Rgb(72, 122, 116)); Limb(new P(m.x + 1, m.y - 1.4, m.z), new P(m.x + 1, m.y - 1.4, m.z), 2.6, 2.6, new Rgb(112, 164, 148));
        P h = new P(m.x + 1.6, m.y + 2, m.z); Limb(h, h, 1, 1, new Rgb(222, 238, 220)); Line(new P(m.x - 4, m.y + 1, m.z), new P(m.x + 4, m.y - 2, m.z), Rope); Line(new P(m.x + 3, m.y + 4, m.z), new P(m.x - 2, m.y - 4, m.z), Rope); keep = false;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 43, 13.5, sway);
        P foot = On(.42, 4, -6); foot.z = -7; double len = 41;
        Muzzle = At(Spine(.5).x + 8, Spine(.5).y);
        P tip = Rod(new P(foot.x, Math.Max(3, foot.y), foot.z), p.ba, len, p.drop > .5 ? 0 : .34);
        Shoes(p);
        Tier(.06, 1.06, .52, .74, Straw.Mul(.84), 11, 7);
        Weeds(.44, .82, 9, 21, 15);
        Tier(.34, .98, .74, .56, Straw, 12, 4);
        Weeds(.62, .72, 6, 31, 11);
        Tier(.56, .78, .97, .16, Straw.Mul(1.12), 13, 2);
        Head(.7, 1.02, 6.4, p.light);
        P end = new P(tip.x, Math.Max(3, tip.y), tip.z);
        if (Fisher) { Net(); Float(end, -sway * .11); return; }
        Lantern(end, -sway * .11, 1, p.light);
        Lit(34);
    }
}
