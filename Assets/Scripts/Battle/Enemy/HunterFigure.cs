using System;

// ★ 2026-12-27 狩人（1 章 2・3・10 面）。枯れた下草ごと動く、低く長い塊（緑の森に溶けないよう、葉は枯れた色）。いちばん遠くで伏せ、長く引いてから 1 本だけ撃つ（土台は LanternFigure。灯りは持たない）
//   見える姿：地面に伏せた大きな獣。背中のしだが、たてがみに見える。止まっていると、ただの茂み
//   本当の姿：苔としだと羽根を編んだ覆いをかぶり、獣道に伏せて待つ猟師（中身は描かない）
//   Pose：bx・by＝弓を持つ所（肩からのドット）、ba＝弓の傾き（下が正）、draw＝弓の引き、open＝弓を起こしている（0〜1）
public class HunterFigure : LanternFigure
{
    public override float ShadowWidth => 50f;
    protected override double Stride => 9;
    public const double Cycle1 = 1.55;   // 構え始めてから放つまでの秒
    static readonly Rgb Moss = new Rgb(98, 78, 56), MossDark = new Rgb(64, 52, 44), Fern = new Rgb(172, 140, 84), FernDark = new Rgb(128, 98, 62), Dry = new Rgb(116, 120, 66),
        Quill = new Rgb(104, 80, 62), QuillTip = new Rgb(206, 194, 164), Horn = new Rgb(204, 190, 156);
    static readonly Pose Calm = new Pose { hy = 15, lean = .66, nx = -8, fx = 9, light = 1, bx = 13, by = -9, ba = .75 };

    static Pose Ready(double q, double rest)
    {
        Pose p = Calm; p.open = 1; p.draw = q; p.hy = Mix(16.5, 13.5, q); p.lean = Mix(.62, .56, q); p.nx = -11; p.fx = 12; p.hx = -3 * q;
        p.ba = rest; p.bx = 24 + 3 * q; p.by = -4 - 2 * q - Math.Sin(rest) * 6; p.head = -.1; return p;
    }

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) return Fall(i.dead);
        Shot o = new Shot { yaw = .61, pose = Calm }; double r = i.sinceRelease;
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw;
            if (r < .1) { o.pose = Ready(0, rest); o.pose.hy = 17.5; o.pose.lean = .68; o.pose.bx = 28; o.release = 1; o.sway = 6; o.speed = Snap; }   // 放つ：背のしだだけが、ざっと揺れる
            else if (r < .6) { o.pose = Ready(0, rest); o.release = .5; o.speed = Slow; }                                                             // 放った形のまま、行方を見ている
            else if (i.pull < .12) { o.pose = Ready(0, rest); o.speed = Normal; }                                                                     // 茂みの中から弓が起きる
            else { o.pose = Ready(Ease((i.pull - .1) * 1.75), rest); o.speed = Slow + 5; }                                                            // 沈みながら深く引く → 引き切ると、ぴたりと止まる
            return o;
        }
        if (i.walking)   // 伏せたまま、するすると進む
        {
            Pose legs = Calm; double u = Feet(i.distance, 7, 2, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 15.5 + .8 * Math.Sin(u * Math.PI); o.pose.lean = .7; o.yaw = .61 + .06 * side; o.sway = 2.5 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; double t = (i.idle + Kind * 1.4) % 6; o.pose.hy = 12.5 + .3 * Math.Sin(i.idle * 1.5 + Kind); o.pose.lean = .72;   // 伏せて、茂みになる
        if (t > 3.2 && t < 4.4) { o.pose.hy = 15.5; o.pose.head = -.16; }   // 頭だけ起こして、獲物を見る
        return o;
    }

    // 苔：幅の広い房が垂れる（細かい藁ではない）
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)
    {
        int th = (int)Math.Floor((lx + Math.Sin(ly * .2) * 1.2) / 5); double f = lx + Math.Sin(ly * .2) * 1.2 - th * 5, v = ly + Hash(th, 2) * 13; int row = (int)Math.Floor(v / 10); double k = Hash(th, row);
        double l = f < 1.1 ? .72 : f < 2.4 && k > .45 ? 1.2 : 1; if (v - row * 10 > 8.2 && f > 1) l = .56;
        return fromLeft < 2 ? l * 1.16 : toRight < 5 ? l * .7 : l;
    }

    // しだの葉 1 枚：弓なりの軸の両側に、先ほど短い小葉
    void Leaf(P b, double a, double bend, double len, Rgb c, double wide)
    {
        const int N = 9; P q = b; a += hemSway * .035;
        for (int i = 1; i <= N; i++)
        {
            double u = i / (double)N, t = a + bend * u, L = wide * (1.05 - u) * (i == 1 ? .6 : 1); P e = new P(q.x + Math.Sin(t) * len / N, Math.Max(.5, q.y + Math.Cos(t) * len / N), q.z);
            for (int s = -1; s <= 1; s += 2) { double w = t + s * 1.05; Limb(e, new P(e.x + Math.Sin(w) * L, Math.Max(.3, e.y + Math.Cos(w) * L), e.z), 1.15, .6, s < 0 ? c : c.Mul(.74)); }
            Line(q, e, c.Mul(1.28)); q = e;
        }
    }
    void Feather(P b, double a, double len)
    {
        a += hemSway * .03; double s = Math.Sin(a), c = Math.Cos(a); P T(double d) => new P(b.x + s * d, b.y + c * d, b.z);
        Limb(T(0), T(len * .7), 1, 2, Quill); Limb(T(len * .7), T(len), 1.9, .7, QuillTip); Line(T(1), T(len - 1), Quill.Mul(.6));
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 47, 15.5, sway);
        P sh = On(.6, -3, 6), hand = new P(sh.x + p.bx, Math.Max(9, sh.y + p.by), 9); double rest = p.ba;
        Muzzle = At(hand.x + Math.Cos(rest) * 9, hand.y - Math.Sin(rest) * 9, hand.z);
        Shoes(p); double flat = p.drop > .5 ? 1.1 : 0;
        // 背のしだ：奥の列（たてがみのように、後ろへ流れる）
        for (int i = 0; i < 6; i++) Leaf(On(.9 - i * .14, 2 + i * 2.6, -6), -.62 - i * .16 - flat * .5 + Vary(4, .1), -.9, 29 - i * 1.2 + Hash(i, 31 + Kind) * 5, FernDark, 6);
        Tier(.03, 1.12, .5, .92, MossDark.Mul(1.12), 131 + Kind, 25);
        for (int i = 0; i < 4; i++) Leaf(On(.42 - i * .03, 13 - i * 8, 7 + i), -1.9 + i * .95, i < 2 ? -.5 : .5, 14 + Hash(i, 37 + Kind) * 3, FernDark.Mul(1.15), 5);   // 裾の下草
        Tier(.24, 1.05, .74, .74, Moss, 132 + Kind, 14);
        for (int i = 0; i < 4; i++) Leaf(On(.7 - i * .13, 4 + i * 4, 6), -1.05 - i * .2 - flat * .2, -.85, 24 + Hash(i, 41 + Kind) * 5, i == 2 ? Dry.Mul(.86) : i == 0 ? Fern.Mul(.86) : Fern, 6);
        Tier(.5, .9, 1, .2, Moss.Mul(1.12), 133 + Kind, 7);
        // 頭の後ろの羽根
        for (int i = 0; i < 4; i++) Feather(On(.97 - i * .035, 1 + i * 1.6, 2 - i), -.55 - i * .27 - p.head - flat * .4, 14 - i * 1.2);
        for (int i = 0; i < 3; i++) Leaf(On(.88 - i * .06, 2 + i * 3, 8), -1.35 - i * .25, -.6, 17 + i * 2, i == 1 ? Fern.Mul(1.1) : Moss.Mul(1.35), 5);   // 首から肩を覆う葉
        Face(.77, 7.6, p.light);
        for (int i = 0; i < 4; i++) Leaf(On(.99 - i * .02, 1.5 - i * 1.8, 1 + i * 3), .55 + i * .22, 1.15, 13 - i, i % 2 == 0 ? Fern : FernDark.Mul(1.25), 3.8);   // 額から顔へ垂れる葉
        if (p.drop < .5) { Sleeve2(sh, hand); keep = true; DrawBow(hand, rest, p.draw, p.open); keep = false; }
    }
    // 弓を持つ所に掛かる苔。手は見せない
    void Sleeve2(P sh, P hand)
    {
        Anchor(sh); Add(sh.x - 4, sh.y + 4, 7); Add(sh.x + 3, sh.y + 3, 8); Add(hand.x - 1, hand.y + 3.5, hand.z + 1); Add(hand.x + 2, hand.y - 2, hand.z + 1);
        for (int k = 0; k < 6; k++) { double a = k / 5.0; Add(Mix(hand.x - 2, sh.x - 8, a) + hemSway * .3, Math.Max(1, Mix(hand.y - 7, sh.y - 15, a) - (k % 2) * 3.4), 9); }
        Fill(Moss.Mul(1.04), Look.Cloak);
    }

    // 狩猟弓：短く太い、角の先の反り弓。少し寝かせて持つ
    void DrawBow(P h, double rest, double pull, double up)
    {
        double ca = Math.Cos(rest), sa = Math.Sin(rest), half = 23, cant = Mix(14, 9, up);
        P Bp(double s) { double q = Math.Abs(s), n = 3 - q * q * (12 + pull * 4) + Math.Max(0, q - .74) * (22 - pull * 2), l = s * half * (1 - pull * .1); return new P(h.x + sa * l + ca * n, h.y + ca * l - sa * n, h.z - s * cant); }
        P a = Bp(-1); for (int i = -13; i <= 14; i++) { P b = Bp(i / 14.0); Limb(a, b, 3, 3, Dark); a = b; }
        a = Bp(-1); for (int i = -13; i <= 14; i++)
        {
            P b = Bp(i / 14.0); int n = Math.Abs(i); double w = n < 4 ? 2.1 : n < 10 ? 2.2 : 1.6;
            Rgb k = n < 3 ? (i % 2 == 0 ? new Rgb(126, 92, 62) : new Rgb(84, 62, 46)) : n > 11 ? Horn : n == 9 || n == 5 ? Rope : new Rgb(122, 84, 58).Mul(n % 3 == 0 ? .84 : 1.04); Limb(a, b, w, w, k); a = b;
        }
        P t0 = Bp(1), t1 = Bp(-1), mid = new P((t0.x + t1.x) / 2, (t0.y + t1.y) / 2, h.z); Rgb str = new Rgb(212, 206, 182);
        if (up < .5 || pull < .03 && up < .9) { Line(t0, t1, str); return; }
        double back = Mix(8, 25, pull); P d = new P(h.x - ca * back, h.y + sa * back, h.z); Line(t0, d, str); Line(d, t1, str);
        if (pull > .02) { P o = new P(d.x + ca * 18, d.y - sa * 18, h.z + 1); Carve(o, new P(o.x + ca * 10, o.y - sa * 10, o.z), new P(o.x + sa * 10, o.y + ca * 10, o.z), -15, 15, -4, 4, FolkArms.Arrow); }
    }
}
