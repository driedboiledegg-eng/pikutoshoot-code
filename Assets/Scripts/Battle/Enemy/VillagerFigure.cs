using System;

// ★ 2026-12-26 名もなき民（D）。小さな蓑の塊が、竿の先の灯りを前に揺らして近づく（土台は LanternFigure）
//   怖くても、灯りを消さずに来る：立ち止まると小さく震え、体当たりの前は灯りを引いて縮こまる
public class VillagerFigure : LanternFigure
{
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
        Lantern(new P(tip.x, Math.Max(3, tip.y), tip.z), -sway * .11, 1, p.light);
        Lit(34);
    }
}
