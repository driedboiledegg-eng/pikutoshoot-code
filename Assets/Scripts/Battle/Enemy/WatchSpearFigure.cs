using System;

// ★ 2026-12-26 見回り兵の槍（C）。先頭を歩く役：低くて幅が広く、槍の穂先の根元に灯りを下げて足元を探る（土台は LanternFigure）
//   灯りと槍が 1 本なので、灯りが引けば突きの前ぶれになる（自機は動けない。どの敵を先に狙うかの手がかり）
//   Pose：draw＝突き出し（-.5〜1）、bx・by＝槍を持つ所（肩からのドット）、dy＝槍の傾き（下が正）
public class WatchSpearFigure : LanternFigure
{
    public override float ShadowWidth => 42f;
    protected override double Stride => 9;
    static readonly Pose Calm = new Pose { hy = 20, lean = .26, nx = -6, fx = 7, light = 1, bx = 8, by = -7, dy = -.42, open = .2 };

    static Pose Ready(double q, double rest)
    {
        Pose p = Calm; double f = Math.Max(0, q), at = 5 + q * 17; p.open = .6; p.nx = -10 - f * 3; p.fx = 9 + f * 5; p.hx = -Math.Max(0, -q) * 5 + f * 5; p.hy = 18.8 - f; p.lean = .16 + f * .4;
        p.draw = q; p.dy = rest; p.bx = Math.Cos(rest) * at + 3; p.by = -5 - Math.Sin(rest) * at; return p;
    }

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); f.pose.bx = 8; f.pose.by = -4; f.pose.dy = .1; return f; }
        Shot o = new Shot { yaw = .61, pose = Calm };
        if (i.melee)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw; double r = i.sinceStrike;
            if (r < .1) { o.pose = Ready(1, rest); o.sway = -5; o.speed = Snap; }                     // 灯りごと一気に突く
            else if (r < .24) { o.pose = Ready(.65, rest); o.sway = 3; o.speed = Normal; }
            else { o.pose = Ready(-.7, rest); o.speed = Normal; }                                    // 灯りごと引いて、止まる
            return o;
        }
        if (i.walking)   // のしのし歩き、灯りで足元を左右に探る
        {
            Pose legs = Calm; double u = Feet(i.distance, 6, 4, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = Inland ? 18.4 + 2.2 * Math.Sin(u * Math.PI) : 19 + 1.5 * Math.Sin(u * Math.PI); o.pose.lean = .3; o.pose.dy = -.36 + .13 * side; o.yaw = .61 + .15 * side; o.sway = 3 * side; o.speed = Quick; return o;
        }
        o.speed = Slow + 2; double t = (i.idle + Kind * 1.3) % 4.8; o.pose.hy = 20 + .4 * Math.Sin(i.idle * 2 + Kind);
        if (t > 1.4 && t < 2.3) { o.pose.dy = -.02; o.pose.lean = .36; o.pose.bx = 11; } else if (t > 2.3 && t < 3) { o.pose.dy = -.62; o.pose.lean = .14; o.pose.head = -.1; }   // 足元を照らし、次に顔の前へ掲げる
        return o;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 46, 16.4, sway);
        P sh = Spine(.6); double rest = p.dy; P hand = new P(sh.x + p.bx, Math.Max(p.drop > .5 ? 3 : -40, sh.y + p.by), 4);
        Muzzle = At(sh.x + 6, sh.y);
        Shoes(p);
        Tier(.05, 1.04, .46, .84, Straw.Mul(.78), 81 + Kind, 8);
        Weeds(.4, .9, 10, 91, 14);
        Tier(.26, 1, .74, .6, Straw.Mul(.92), 82 + Kind, 5);
        // 肩に重ねた厚い蓑と、太い縄
        Tier(.38, 1.08, .64, .74, Straw.Mul(1.2), 83 + Kind, 4);
        Weeds(.56, .96, 6, 95, 8);
        for (int k = 0; k < 2; k++) Cord(.57 - k * .035, .07, .8, k == 1 ? 2 : 0);
        Tier(.57, .66, 1, .15, Straw.Mul(1.08), 84 + Kind, 1);
        Head(.75, 1.04, 7.4, p.light);
        double c = Math.Cos(rest), s = Math.Sin(rest); P S(double d, double w = 0) => new P(hand.x + c * d + s * w, hand.y - s * d + c * w, hand.z);
        keep = true;
        if (p.drop < .5)   // 倒れた後は、奪われる本物の槍が落ちるので描かない
        {
        Limb(S(-20), S(27), 2.6, 2.6, Dark); P q = S(-20); for (int i = 1; i <= 6; i++) { P r = S(-20 + i * 7.7, i % 2 == 0 ? .7 : -.4); Limb(q, r, 1.5, 1.5, i % 2 == 0 ? new Rgb(134, 116, 92) : new Rgb(154, 136, 108)); q = r; }
        Limb(S(27), S(38), 3.4, 1.4, Dark); Limb(S(24), S(27.5), 2.2, 2.2, Rope); Limb(S(28), S(37), 2.6, .6, Bone);
        }
        keep = false;
        if (p.drop < .5) Sleeve(sh, hand, sway);
        Lantern(S(23), -sway * .1, 1.15, p.light);
        Lit(42);
    }
}
