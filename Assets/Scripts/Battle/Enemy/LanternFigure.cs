using System;

// ★ 2026-12-26 0 章の「灯りを持つ魔物」の共通の土台（名もなき民・見回り兵。docs/CHAPTER0_REWORK.md §2）
//   見える姿：海藻と藁の塊。頭の上から灯りが垂れ、獲物を誘う深海の魚に見える
//   本当の姿：蓑を頭からかぶり、竿の先に灯りを下げて夜回りをする村人（中身は描かない）
//   Pose の使い方：hy＝背の高さ（20 がふつう）、lean＝前かがみ、head＝頭の先のうなずき、ba＝竿の傾き（0＝まっすぐ上、正＝前）、
//                   open＝蓑のふくらみ（0〜1）、light＝灯りの明るさ（0〜1）、sway＝蓑と灯りの揺れ
public abstract class LanternFigure : CodeFigure
{
    // 土地の飾り：海の底（0 章）＝濡れた蓑に海藻と貝。陸（1 章）＝乾いた蓑に草の葉と麦の穂、木の札
    public bool Inland;
    public bool Dawn;    // ★ 2026-12-26 朝（1 章 1 面から）：灯りの火は消えている。目は朝の光をうすく返す
    // 1 体ずつの小さな差（0＝基本の形）。強さは同じなので、別の敵に見えない程度に
    public int Kind;
    protected double Vary(int k, double amount) => Kind == 0 ? 0 : (Hash(Kind * 7 + k, 23) - .5) * 2 * amount;

    protected Rgb Straw => Inland ? new Rgb(88, 74, 54) : new Rgb(70, 64, 58);
    protected Rgb StrawLight => Inland ? new Rgb(128, 108, 74) : new Rgb(100, 90, 76);
    protected Rgb StrawDark => Inland ? new Rgb(54, 45, 38) : new Rgb(42, 39, 40);
    protected Rgb Weed => Inland ? new Rgb(56, 66, 38) : new Rgb(36, 48, 46);
    protected Rgb WeedLight => Inland ? new Rgb(92, 100, 54) : new Rgb(56, 70, 60);
    protected Rgb Charm => Inland ? new Rgb(158, 120, 78) : new Rgb(196, 186, 162);
    protected static readonly Rgb Ear = new Rgb(178, 146, 84), Bone = new Rgb(206, 198, 176),
        Rope = new Rgb(134, 112, 80), Pole = new Rgb(112, 86, 60), Dark = new Rgb(20, 18, 24), Iron = new Rgb(52, 44, 42);

    // 蓑の上の点：高さの割合 u（0＝地面、1＝頭の先）・画面の横 dx・手前 dd（ドット）
    protected double tall, wide, leanNow, nod, baseF, hemSway;
    protected void Stand(in Pose p, double height, double width, double sway)
    {
        tall = height * (1 + Vary(1, .07)) * (.3 + .7 * p.hy / 20); wide = width * (1 + Vary(2, .07)) * (1 + Math.Max(0, 20 - p.hy) * .022 + p.open * .2); leanNow = p.lean; nod = p.head; baseF = p.hx; hemSway = sway;
    }
    protected P Spine(double u) { double h = tall * u; return new P(baseF + Math.Sin(leanNow) * h * (.55 + .45 * u) + Math.Sin(nod) * tall * .5 * Math.Max(0, u - .55), h * (1 - .1 * Math.Abs(Math.Sin(leanNow)))); }
    protected P On(double u, double dx, double dd) { P s = Spine(u); double c = Math.Cos(Yaw), n = Math.Sin(Yaw); return new P(s.x - dx * c + dd * n, s.y, dx * n + dd * c); }
    void AddOn(double u, double dx, double dd) { P q = On(u, dx, dd); Add(q.x, q.y, q.z); }

    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)   // 縦の藁。所々に濡れた暗い筋
    {
        int th = (int)Math.Floor((lx + ly * lx * .012) / 2); double k = Hash(th, 5), v = ly + Hash(th, 1) * 6; int row = (int)Math.Floor(v / 9);
        double l = k > .8 ? 1.3 : k > .36 ? 1 : k > .14 ? .76 : .55;
        if (v - row * 9 < 1.4 && Hash(th, row) > .55) l *= .62;
        return fromLeft < 2 ? l * 1.15 : toRight < 5 ? l * .7 : l;
    }

    // 蓑の 1 段：u0（裾）から u1（上）まで。裾はぎざぎざ、後ろは尾のように長い
    protected void Tier(double u0, double r0, double u1, double r1, Rgb c, int seed, double tail)
    {
        P top = Spine(u1), low = Spine(u0); { P a = At(top.x, top.y), b = At(low.x, low.y); Anchor(top, (b.x - a.x) / Math.Max(4, b.y - a.y)); }
        const int N = 15; r0 *= wide; r1 *= wide; double c0 = Math.Cos(Yaw);
        for (int i = 0; i <= N; i++)
        {
            double a = Math.PI * i / N, x = Math.Cos(a), jag = (i % 2 == 0 ? 0 : 2.6 + Hash(i, seed) * 3) / tall, back = Math.Max(0, x * c0);   // x の正が後ろ（左向きの絵なので右）
            AddOn(Math.Max(0, u0 + (back > .5 ? -.02 : 0) + jag), x * r0 + back * back * tail + hemSway * .5 * (1 - u0), Math.Sin(a) * r0);
        }
        for (int i = 0; i <= 8; i++) { double a = Math.PI + Math.PI * i / 8; AddOn(u1, Math.Cos(a) * r1, Math.Sin(a) * r1); }
        Fill(c, Look.Cloak);
    }

    // 垂れる海藻
    protected void Weeds(double u, double r, int n, int seed, double len)
    {
        n += (int)Math.Round(Vary(3, 2)); seed += Kind * 3; if (Inland) len *= .62;   // 草の葉は短い
        for (int i = 0; i < n; i++)
        {
            double a = Math.PI * (.06 + .88 * (i + Hash(i, seed) * .7) / n), L = len * (.6 + Hash(i, seed + 1) * .7) / tall;
            P p = On(u, Math.Cos(a) * r * wide, Math.Sin(a) * r * wide), q = On(Math.Max(.01, u - L * .55), Math.Cos(a) * (r * wide + 1.6), Math.Sin(a) * (r * wide + 1.6)), e = On(Math.Max(.01, u - L), Math.Cos(a) * (r * wide + 1.4) + hemSway * .5 + (Hash(i, 9) - .5) * 3, Math.Sin(a) * (r * wide + 2));
            Rgb c = i % 3 == 0 ? WeedLight : Weed; Line(p, q, c); Line(q, e, c); if (i % 2 == 0) Line(new P(p.x + .9, p.y, p.z), new P(q.x + .9, q.y, q.z), Weed.Mul(.8));
            if (Inland && i % 4 == 1) { Limb(q, e, 1.5, 1, Ear); Line(e, new P(e.x + .6, e.y - 2.5, e.z), Ear.Mul(.7)); }   // 麦の穂
        }
    }

    // 頭：先を縄で縛った束が後ろへ寝て、背びれに見える。前に暗いすき間、奥で目が灯りを映す
    protected void Head(double uFace, double uTip, double size, double light)
    {
        P k = Spine(uTip - .1); Limb(On(uTip - .1, -2.2, 1), On(uTip - .1, 2.2, 1), 1.6, 1.6, Rope);
        for (int i = 0; i < 7; i++) { double a = -.35 + Vary(4, .5) - i * .24 - leanNow * .5 + nod * .5 + hemSway * .06, L = 6 + i * 1.1 + Hash(i, 3) * 2; P m = new P(k.x + Math.Sin(a * .6) * L * .5, k.y + 1 + Math.Cos(a * .6) * L * .5, k.z), e = new P(m.x + Math.Sin(a * 1.25) * L * .6, m.y + Math.Cos(a * 1.25) * L * .6, k.z); Line(new P(k.x, k.y + 1, k.z), m, i % 2 == 0 ? Straw : StrawDark); Line(m, e, i % 3 == 0 ? StrawLight : i % 3 == 1 ? Straw : StrawDark); }
        Face(uFace, size, light);
    }
    // 顔：暗いすき間と、奥の目だけ
    protected void Face(double uFace, double size, double light)
    {
        P s = Spine(uFace); double r = size;
        P F(double w, double h, double o) => new P(s.x + o, s.y + h, w);
        Add(s.x + r * .72, s.y + r * .82, -r * .5); Add(s.x + r * .72, s.y + r * .82, r * .5); Add(s.x + r * 1.02, s.y - r * .1, r * .72); Add(s.x + r * 1.02, s.y - r * .8, r * .42); Add(s.x + r * 1.02, s.y - r * .8, -r * .42); Add(s.x + r * 1.02, s.y - r * .1, -r * .72);
        Fill(Dark, Look.Flat);
        P e1 = F(r * .34, -r * .08, r * 1.02), e2 = F(-r * .34, -r * .08, r * 1.02); Eye = At(e1.x, e1.y, e1.z); Eye2 = At(e2.x, e2.y, e2.z);
        for (int i = 0; i < 4; i++) { double w = (i - 1.5) * r * .42; Line(F(w, r * .85, r * .8), F(w + (Hash(i, 7) - .5) * 2, r * (.25 + .3 * Hash(i, 8)), r * 1.06), i % 2 == 0 ? Straw : StrawDark); }   // すき間に掛かる藁
        if (light > .15) { keep = true; Rgb g = Dawn ? new Rgb(214, 222, 206) : new Rgb(255, 206, 128).Mul(.4 + .6 * light); Limb(e1, e1, 1.1, 1.1, g); Limb(e2, e2, .9, .9, g); keep = false; }
    }

    // ─── 竿と灯り ───
    public P Lamp { get; private set; }          // 灯りの真ん中（絵の左上からのドット）
    public double LampLight { get; private set; }
    protected P Tip(P foot, double angle, double len) => new P(foot.x + Math.Sin(angle) * len, foot.y + Math.Cos(angle) * len, foot.z);
    protected P Rod(P foot, double angle, double len, double bend)   // しなった竿。先を返す
    {
        P q = foot; for (int i = 1; i <= 9; i++) { double u = i / 9.0; P r = Tip(foot, angle + bend * u * u, len * u); Limb(q, r, 1.35 - .5 * u, 1.3 - .5 * u, i % 3 == 0 ? Pole.Mul(.72) : Pole); q = r; }
        return q;
    }
    protected void Lantern(P tip, double swing, double size, double light)
    {
        if (Dawn) light = 0;
        keep = true; double s = Math.Sin(swing), c = Math.Cos(swing), cy = Math.Cos(Yaw), sy = Math.Sin(Yaw);
        double hang = Math.Min(4, Math.Max(0, tip.y - 11 * size));                      // 地面に着いたら、ひもはたるむ
        P D(double down, double side) { double x = -s * down + c * side; return new P(tip.x - x * cy, tip.y - c * down - s * side, tip.z + x * sy); }   // side は画面の右
        void Box(double d0, double d1, double w0, double w1, Rgb k) { void A(double d, double w) { P q = D(hang + d * size, w * size); Add(q.x, q.y, q.z); } A(d0, -w0); A(d0, w0); A(d1, w1); A(d1, -w1); Fill(k, Look.Flat); }
        Line(tip, D(hang, 0), Rope.Mul(.8));
        Rgb hot = new Rgb(255, 240, 190), warm = light > .05 ? new Rgb(255, 176, 78).Mul(.35 + .65 * light) : Dawn ? new Rgb(116, 128, 122) : new Rgb(54, 46, 46);
        Box(0, 2.6, 1, 4.6, Iron.Mul(1.5)); Box(2.4, 10.4, 3.9, 3.4, Iron);                 // 屋根・枠
        Box(3.2, 9.4, 3, 2.6, warm); if (light > .3) Box(4.4, 8.6, 1.6, 1.4, hot);          // 火
        if (Dawn) { Line(D(hang + 4.2 * size, -1.4 * size), D(hang + 7 * size, -1.4 * size), new Rgb(196, 206, 192)); Box(8, 9.4, 1.2, 1.2, StrawDark); }   // ガラスの光と、消えた芯
        Line(D(hang + 3 * size, 0), D(hang + 4.4 * size, 0), Iron); Line(D(hang + 8.4 * size, 0), D(hang + 9.6 * size, 0), Iron);
        Box(10, 11.4, 4.2, 4.2, Iron.Mul(1.3));
        P m = D(hang + 6.4 * size, 0); keep = false; Lamp = At(m.x, m.y, m.z); LampLight = light;
    }
    protected void Glim(P at, double light) { Lamp = At(at.x, at.y, at.z); LampLight = light; }   // 竿の灯りの代わりに、体の中の灯り（聖職者）
    // 武器を持つ所に掛かる蓑。手は見せない
    protected void Sleeve(P sh, P hand, double sway)
    {
        P s0 = new P(sh.x + 3, sh.y + 1, 7), m = new P(hand.x, hand.y + 2.5, hand.z + 2); Anchor(s0);
        Add(s0.x, s0.y + 3, 6); Add(m.x + 1, m.y, m.z); Add(m.x + 2, m.y - 5, m.z);
        for (int k = 0; k < 6; k++) { double a = k / 5.0; Add(Mix(m.x - 1, s0.x - 5, a) + sway * .3, Mix(m.y - 9, s0.y - 15, a) - (k % 2) * 3, Mix(m.z, 8, a)); }
        Add(s0.x - 5, s0.y, 7); Fill(Straw.Mul(1.02), Look.Cloak);
    }
    // 体に斜めに掛けた縄と、夜回りの印（貝・木の札）
    protected void Cord(double u, double drop, double r, int charms)
    {
        P last = On(u, -r * wide, 5);
        for (int k = 1; k <= 10; k++) { double a = k / 10.0; P q = On(u - drop * Math.Sin(a * Math.PI), Mix(-r, r, a) * wide, 5 + wide * .6 * Math.Sin(a * Math.PI)); Limb(last, q, .8, .8, Rope); if (charms > 0 && k % (10 / charms) == 1) { P s = new P(q.x, q.y - 2, q.z + 1); if (Inland) Limb(s, new P(s.x, s.y - 2, s.z), 1.2, 1.2, Charm); else Limb(s, s, 1.6, 1.3, Charm); } last = q; }
    }
    // 灯りに近い所ほど、蓑が暖かく照らされる（4 段）
    protected void Lit(double reach)
    {
        if (LampLight < .05) return;
        int x0 = Math.Max(0, (int)(Lamp.x - reach)), x1 = Math.Min(W - 1, (int)(Lamp.x + reach)), y0 = Math.Max(0, (int)(Lamp.y - reach)), y1 = Math.Min(H - 1, (int)(Lamp.y + reach));
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            int k = (H - 1 - y) * W + x, i = k * 4; if (Pixels[i + 3] == 0 || Keep[k] != 0) continue;
            double dx = x - Lamp.x, dy = y - Lamp.y, d = 1 - Math.Sqrt(dx * dx + dy * dy) / reach; if (d <= 0) continue;
            double f = Math.Ceiling(d * d * 5 - .35) / 5 * LampLight; if (f <= 0) continue;
            Pixels[i] = B(Pixels[i] * (1 + f * 1.5) + 34 * f); Pixels[i + 1] = B(Pixels[i + 1] * (1 + f * .95) + 16 * f); Pixels[i + 2] = B(Pixels[i + 2] * (1 + f * .25));
        }
    }
    protected void Shoes(in Pose p)
    {
        P f = new P(p.fx, p.fy + 1.5, -3), n = new P(p.nx, p.ny + 1.5, 4);
        Limb(f, new P(f.x + 4.5, f.y - .3, f.z), 2, 1.6, StrawDark.Mul(.7)); Limb(n, new P(n.x + 4.5, n.y - .3, n.z), 2, 1.6, StrawDark);
    }
    // 倒れる：蓑がその場にしぼみ、灯りが落ちて消える
    protected static Shot Fall(double dead)
    {
        Shot o = new Shot { yaw = .61 }; o.pose.hy = dead < .12 ? 16 : 3; o.pose.lean = .35; o.pose.open = .9; o.pose.ba = dead < .12 ? .5 : 1.72; o.pose.light = dead < .2 ? 1 : 0; o.pose.drop = 1; o.pose.nx = -3; o.pose.fx = 4; o.sway = dead < .1 ? 4 : 0; o.speed = Normal; return o;
    }
}
