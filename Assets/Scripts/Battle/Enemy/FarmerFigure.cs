using System;

// ★ 2026-12-26 農民（1 章）。低くて横に広い。濡れた海藻の山を背負い、鍬を担ぐ（土台は LanternFigure の蓑。灯りは持たない）
//   見える姿：海藻に覆われた、甲羅の高い獣。鍬の先が 1 本の角に見える
//   本当の姿：畑の肥やしにする海藻を、背負子で浜から運ぶ途中の村人（中身は描かない）
//   Pose：ba＝鍬の傾き（0＝まっすぐ上、負＝後ろへ担ぐ、正＝前へ振り下ろす）、open＝海藻の跳ね
public class FarmerFigure : LanternFigure
{
    public bool Hay;     // 浜でない面（畑・村・道）：海藻の代わりに、刈った麦わらの束を背負う
    public override float ShadowWidth => 46f;
    protected override double Stride => 7;
    static readonly Pose Calm = new Pose { hy = 20, lean = .46, nx = -6, fx = 7, ba = -.62, light = 1 };

    static Pose Bite { get { Pose p = Calm; p.ba = 1.62; p.lean = .74; p.hx = 7; p.hy = 17.5; p.nx = -10; p.fx = 12; p.open = .3; return p; } }   // 打ち込んだ鍬に体重が乗ったままの形

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); f.pose.ba = 1.7;
            if (i.dead < .16) { f.pose.hy = 21; f.pose.lean = -.12; f.pose.open = 1; f.speed = Quick; } else { f.pose.lean = .85; f.pose.open = 1.6; f.pose.hx = 5; f.sway = i.dead < .3 ? -6 : 0; f.speed = Quick; }   // のけぞる → 荷が崩れ、その下へ沈む
            return f; }
        Shot o = new Shot { yaw = .61, pose = Calm };
        double hit = i.melee ? (i.sinceStrike <= i.sinceAim ? .5 + i.sinceStrike : Math.Min(.49, i.sinceAim)) : i.bite;
        if (hit >= 0)   // 鍬を後ろへ振りかぶる → 止まる → 重さごと振り下ろす → 土に刺さったまま、ゆっくり起こす
        {
            Aim(i.want, out double yaw, out _); o.yaw = yaw;
            if (hit < .5) { o.pose.ba = -1.05; o.pose.lean = .16; o.pose.hy = 21; o.pose.hx = -4; o.sway = 2; o.speed = Slow + 6; }
            else if (hit < .72) { o.pose.ba = 1.62; o.pose.lean = .74; o.pose.hx = 7; o.pose.hy = 18; o.pose.nx = -10; o.pose.fx = 12; o.pose.open = 1; o.sway = -6; o.speed = Snap; }
            else { o.pose = Bite; o.speed = Normal; }
            return o;
        }
        if (i.stuck >= 0)   // 鍬が土に刺さって抜けない：2 回ゆすって、最後に体ごと引き抜く
        {
            Aim(i.want, out double yaw, out _); o.yaw = yaw; o.pose = Bite; double k = i.stuck;
            if (k > .82) { o.pose.ba = .1; o.pose.lean = .08; o.pose.hy = 21; o.pose.hx = -5; o.pose.open = .8; o.sway = 5; o.speed = Quick; }
            else if ((k > .22 && k < .36) || (k > .52 && k < .68)) { o.pose.ba = 1.48; o.pose.lean = .5; o.pose.hx = 1; o.pose.hy = 16.5; o.sway = 3; o.speed = Quick; }
            else o.speed = Normal;
            return o;
        }
        if (i.walking)   // 荷の重さで 1 歩ごとに沈む。海藻が遅れて揺れる
        {
            Pose legs = Calm; double u = Feet(i.distance, 5, 3, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 17.4 + 3 * Math.Sin(u * Math.PI); o.pose.lean = .5 + .05 * Math.Sin(u * Math.PI * 2); o.pose.ba = -.62 + .05 * side; o.yaw = .61 + .08 * side; o.sway = 3.4 * side; o.speed = Normal; return o;
        }
        o.speed = Slow + 2; double t = (i.idle + Kind * 1.1) % 5; o.pose.hy = 20 + .5 * Math.Sin(i.idle * 1.8);
        if (t > 2 && t < 2.35) { o.pose.hy = 21.6; o.pose.lean = .36; o.pose.open = .7; o.sway = 2; o.speed = Quick; }   // 荷を背負い直す
        return o;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 35, 17.5, sway); Shoes(p);
        P sh = On(.50, p.ba > 0 ? -5 : 3, 6); Muzzle = At(sh.x + 6, sh.y);
        P hand = new P(sh.x + 3, sh.y - 1, 9); double s = Math.Sin(p.ba), c = Math.Cos(p.ba); P S(double d, double w = 0) => new P(hand.x + s * d + c * w, Math.Max(1, hand.y + c * d - s * w), hand.z);
        // 背負った海藻の山
        P b = On(.92, 12, -1); double lift = p.open * 2.5;
        Rgb wet = new Rgb(50, 52, 34), shine = new Rgb(124, 122, 78), brown = new Rgb(88, 64, 38);
        if (Hay) { wet = new Rgb(104, 84, 48); shine = new Rgb(206, 176, 104); brown = new Rgb(140, 108, 58); }
        Anchor(b); for (int i = 0; i <= 16; i++) { double a = Math.PI * 2 * i / 16, r = 1 + (Hash(i % 16, 51 + Kind) - .5) * .22; Add(b.x + Math.Cos(a) * 19.5 * r, b.y + lift + 3 + Math.Sin(a) * 15.5 * r, b.z); }
        Fill(wet, Look.Cloak);
        Tier(.05, 1.06, .56, .80, Straw.Mul(.80), 61 + Kind, 4);
        for (int i = 0; i < 34; i++)   // 山から垂れる、濡れた帯。ふちが光る
        {
            double a = -.35 + 3.75 * i / 33, h = Hash(i, 53 + Kind), L = 15 + h * 17; P q = new P(b.x + Math.Cos(a) * 17, b.y + lift + 3 + Math.Sin(a) * 12.5 * (.55 + .45 * Hash(i, 57)), b.z + 9), m = new P(q.x + Math.Cos(a) * 3.5 + sway * .25, q.y - L * .5 + p.open * 3, q.z + 2), e = new P(m.x + (Hash(i, 59) - .5) * 5 + sway * .55, Math.Max(1.5, m.y - L * .5), m.z);
            Rgb k = i % 4 == 0 ? brown : i % 4 == 2 ? Hay ? new Rgb(166, 136, 76) : new Rgb(72, 76, 42) : wet.Mul(1.15); Limb(q, m, 1.9, 1.7, k); Limb(m, e, 1.6, .7, k); if (i % 2 == 0) Line(new P(q.x - .8, q.y, q.z + 1), new P(m.x - .8, m.y, m.z + 1), shine);
        }
        // 前の蓑・背負い縄・低い頭
        Tier(.34, .96, .80, .52, Straw, 62 + Kind, 1);
        Weeds(.52, .84, 5, 71, 9); Cord(.70, .22, .62, 0);
        Tier(.60, .62, 1.02, .14, Straw.Mul(1.16), 63 + Kind, 0);
        Head(.72, 1.05, 6.6, p.light);
        if (p.drop < .5)   // 倒れた後は、奪われる本物の鍬が落ちる
        {
            keep = true; Limb(S(-9), S(31), 2.4, 2.4, Dark); P q = S(-9); for (int i = 1; i <= 5; i++) { P r = S(-9 + i * 8, i % 2 == 0 ? .5 : -.4); Limb(q, r, 1.4, 1.4, i % 2 == 0 ? Pole : Pole.Mul(1.22)); q = r; }
            Limb(S(30, -1), S(26, 13), 3, 2.6, Dark); Limb(S(30, 0), S(26.4, 12), 1.9, 1.7, new Rgb(112, 114, 112)); Line(S(27.5, 9), S(26, 13), new Rgb(196, 200, 190)); Limb(S(28), S(31.5), 2, 2, Rope); keep = false;
            Sleeve(sh, hand, sway * .5);
        }
    }
}
