using System;

// ★ 2026-12-26 盾兵（C。1 章 4・6〜9 面）。低くて横に広い、石を載せた板屋根の塊（土台は LanternFigure。灯りは持たない）
//   見える姿：屋根を背負ったヤドカリ。板盾で前をふさぎ、上のすき間から目だけがのぞく。棟の先の板が 2 本の角に見える
//   本当の姿：地震で落ちた自分の家の屋根板をかぶり、門を守りに来た村人（中身は描かない）
//   Pose：bx＝盾を前へ出す長さ、by＝盾の真ん中の高さ、ba＝盾の傾き（正＝前へ倒す）
public class ShieldFigure : LanternFigure
{
    public override float ShadowWidth => 50f;
    protected override double Stride => 7;
    static readonly Rgb Slab = new Rgb(126, 112, 96), SlabWarm = new Rgb(134, 104, 74), Under = new Rgb(74, 62, 52), Stone = new Rgb(142, 142, 132), StoneDark = new Rgb(108, 110, 106),
        Plank = new Rgb(160, 110, 64), PlankDark = new Rgb(130, 87, 51), Band = new Rgb(96, 92, 88);
    static readonly Pose Calm = new Pose { hy = 19.5, lean = .12, nx = -7, fx = 8, bx = 0, by = 16, ba = .03, light = 1 };
    bool board;

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); if (i.dead < .22) { f.pose.drop = 0; f.pose.ba = 1.25; f.pose.by = 7; f.pose.bx = 8; } return f; }   // 盾が前へ倒れてから、屋根がつぶれる
        Shot o = new Shot { yaw = .61, pose = Calm };
        double hit = i.melee ? (i.sinceStrike <= i.sinceAim ? .5 + i.sinceStrike : Math.Min(.49, i.sinceAim)) : i.bite;
        if (hit >= 0)   // 盾を引きつけて沈む → 止まる → 体ごと押し出す → ゆっくり戻る
        {
            Aim(i.want, out double yaw, out _); o.yaw = yaw; o.pose.nx = -10; o.pose.fx = 10;
            if (hit < .5) { o.pose.hy = 15; o.pose.lean = .02; o.pose.hx = -5; o.pose.bx = -4; o.pose.by = 17; o.pose.ba = -.12; o.sway = 2; o.speed = Slow + 6; }
            else if (hit < .72) { o.pose.hy = 18; o.pose.lean = .5; o.pose.hx = 7; o.pose.bx = 10; o.pose.by = 23; o.pose.ba = .2; o.sway = -6; o.speed = Snap; }
            else { o.pose.lean = .3; o.pose.hx = 3; o.pose.bx = 4; o.speed = Slow; }
            return o;
        }
        if (i.open)   // 受け止めた後：盾の下が地面に落ちて前へ傾き、目が丸見えになる
        {
            Pose legs = Calm; double u = i.walking ? Feet(i.distance, 3, 1.4, ref legs) : 0; o.pose = legs; o.pose.hy = 21.5 + .5 * Math.Sin(i.time * 5) + .6 * Math.Sin(u * Math.PI); o.pose.lean = -.06; o.pose.bx = 9; o.pose.by = 8; o.pose.ba = .85; o.sway = 1.5 * Math.Sin(i.time * 5); o.speed = Normal; return o;
        }
        if (i.walking)   // 盾を先に進め、体を引き寄せる。1 歩ごとに屋根が傾く
        {
            Pose legs = Calm; double u = Feet(i.distance, 5, 2.6, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 18.2 + 1.2 * Math.Sin(u * Math.PI); o.pose.lean = .2 + .05 * side; o.pose.bx = 1.5 + 1.5 * side; o.pose.by = 17 + 1.6 * Math.Sin(u * Math.PI); o.yaw = .61 + .06 * side; o.sway = 2 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; double t = (i.idle + Kind * 1.4) % 5.4; o.pose.hy = 19.5 + .3 * Math.Sin(i.idle * 1.7 + Kind);
        if (t > 2 && t < 3.4) { o.pose.hy = 15; o.pose.by = 18.5; o.pose.lean = .06; o.speed = Normal; }          // 盾の後ろへ引っ込む
        else if (t >= 3.4 && t < 3.8) { o.pose.hy = 21.5; o.pose.by = 14; o.sway = 2; o.speed = Quick; }              // そっとのぞく
        return o;
    }

    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)   // 屋根板：幅の違う板のすき間・木目
    {
        if (!board) return base.Weave(lx, ly, fromLeft, toRight, y);
        int th = (int)Math.Floor(lx / 5.2); double f = lx - th * 5.2; double l = f < 1 ? .5 : f < 2 ? 1.25 : .84 + Hash(th, 11) * .34;
        if (f > 2.6 && Hash(Math.Floor(lx), 5) > .72) l *= .78;
        return fromLeft < 2 ? l * 1.15 : toRight < 7 ? l * .68 : l;
    }
    void Rock(double u, double dx, double dd, double r, Rgb k) { P q = On(u, dx, dd), e = new P(q.x - r * .7, q.y + .4, q.z); Limb(q, e, r + .9, r + .7, Dark); Limb(q, e, r, r * .85, k); }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 48, 18.5, sway); Shoes(p); bool up = p.drop < .5;
        board = false; Tier(.04, .98, .42, .84, Straw.Mul(.72), 131 + Kind, 3);
        // 板を 4 段に葺いた屋根
        board = true;
        Tier(.22, 1.16, .50, .98, Slab.Mul(.72), 132 + Kind, 1); Tier(.38, 1.08, .66, .84, SlabWarm.Mul(.9), 133 + Kind, 0);
        Tier(.55, .92, .82, .62, Slab, 134 + Kind, 0); Tier(.71, .70, .99, .26, SlabWarm.Mul(1.12), 135 + Kind, 0);
        board = false;
        // 棟の先で交わる 2 枚の板（角に見える）
        for (int s = -1; s <= 1; s += 2) { double a = s * .62 - p.lean * .5 + sway * .02, L = 13 + Vary(5 + s, 2); P q = On(.93, 0, s), e = new P(q.x + Math.Sin(a) * L, q.y + Math.Cos(a) * L, q.z); Limb(q, e, 2.5, 2.3, Dark); Limb(q, e, 1.6, 1.4, s > 0 ? SlabWarm.Mul(1.1) : Slab.Mul(.8)); }
        Limb(On(.95, -3, 2), On(.95, 3, 2), 1.6, 1.6, Rope);
        // 重しの石と、押さえの縄
        P w0 = On(.60, -17, 6); for (int k = 1; k <= 8; k++) { double a = k / 8.0; P q = On(.60 - .05 * Math.Sin(a * Math.PI), Mix(-17, 17, a), 7 + 9 * Math.Sin(a * Math.PI)); Limb(w0, q, .8, .8, Rope); w0 = q; }
        Rock(.66, 12, 9, 3.4, StoneDark); Rock(.45, 17, 8, 3.8, Stone); Rock(.80, -6, 7, 2.6, Stone); if (Kind != 1) Rock(.46, 6, 17, 2.8, StoneDark); if (Kind > 1) Rock(.63, -12, 9, 2.8, StoneDark);
        Face(.78, 7.2, p.light);
        P c = new P(On(.4, 0, 0).x + 15 + p.bx, p.by, 7); Muzzle = At(c.x + 4, c.y, c.z);
        if (up) Shield(c, p.ba);
    }

    // 板盾（落とす武器の絵と同じ形：3 枚の板・鉄の帯 2 本・縄の取っ手）
    void Shield(P c, double tilt)
    {
        keep = true; const double b = .62; double sb = Math.Sin(b), cb = Math.Cos(b), st = Math.Sin(tilt), ct = Math.Cos(tilt);
        P S(double u, double v, double o = 0) => new P(c.x + sb * u + st * v + o, Math.Max(.5, c.y + ct * v), c.z - cb * u);   // u：画面の左が正
        void Quad(double u0, double u1, double v0, double v1, Rgb k, double cut = 0) { P a = S(u0, v0 + cut), q = S(u0, v1 - cut), r = S(u1, v1), s = S(u1, v0); Add(a.x, a.y, a.z); Add(q.x, q.y, q.z); Add(r.x, r.y, r.z); Add(s.x, s.y, s.z); Fill(k, Look.Flat); }
        P h0 = S(13.5, 9); for (int i = 1; i <= 6; i++) { double a = i / 6.0; P q = S(13.5 + 3.6 * Math.Sin(a * Math.PI), 9 - 18 * a); Limb(h0, q, 1.7, 1.7, Dark); h0 = q; }
        h0 = S(13.5, 9); for (int i = 1; i <= 6; i++) { double a = i / 6.0; P q = S(13.5 + 3.6 * Math.Sin(a * Math.PI), 9 - 18 * a); Limb(h0, q, .9, .9, i % 2 == 0 ? Rope : Rope.Mul(1.35)); h0 = q; }
        Quad(14, 4, -18.5, 18.5, Dark, 3); Quad(5, -5, -19.5, 19.5, Dark); Quad(-14, -4, -18.5, 18.5, Dark, 3);
        Quad(12.8, 4.9, -17, 17, Plank, 2.4); Quad(4, -4, -18.3, 18.3, PlankDark.Mul(1.1)); Quad(-12.8, -4.9, -17, 17, PlankDark.Mul(.86), 2.4);
        for (int k = -1; k <= 1; k++) for (int i = 0; i < 3; i++) { double u = -k * 8.6 + (i - 1) * 2.3, v = -13 + Hash(i, 141 + k) * 8, L = 9 + Hash(i, 144 + k) * 12; Line(S(u, v), S(u + (Hash(i, 147 + k) - .5) * 1.4, v + L), (i == 1 ? PlankDark.Mul(k == 1 ? .62 : .72) : Plank.Mul(k == 1 ? .92 : 1.22))); }
        Limb(S(.5, 3), S(.5, 3), 1.5, 1.5, PlankDark.Mul(.6)); Line(S(12.4, -13), S(12.4, 13), Plank.Mul(1.35));
        for (int s = -1; s <= 1; s += 2) { double v = s * 10.8; Quad(13.6, -13.6, v - 2.9, v + 2.9, Dark); Quad(13.2, -13.2, v - 2, v + 2, Band); Line(S(13, v + 1.7), S(-13, v + 1.7), Band.Mul(1.45)); foreach (double u in new[] { 9.5, 0, -9.5 }) Limb(S(u, v), S(u, v), 1, 1, Band.Mul(1.7)); }
        keep = false;
    }
}
