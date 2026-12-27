using System;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 自機の周りを回る武器を、敵が持つ武器と同じ描き方で描く（docs/PLAYER_LOOK_PLAN.md）
//   武器の上の場所（x＝右・y＝上。真ん中が 0。ドット）を渡すと、その 1 ドットの色を返す。無い所は a＝0
//   ・lx・ly：光の来る向き（武器の向きから見た）。武器が回っても、光はいつも左上から当たる
//   ・形と材料は敵の手の武器（FolkArms・HunterFigure の弓・TamerFigure の本）と同じ。大きい分だけ描き込む
//   Unity の部品は使わない。ゲームに出すのは WeaponLook
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class WeaponArt
{
    public enum Kind { None, HandAxe, HuntingBow, BeastBook, Harpoon, Sling, SlingStaff, TideSpear, Hoe, Sickle, WoodenSword }
    // 動く所：pull＝弦の引き（0〜1）・nocked＝矢をつがえている・open＝本の開き（0〜1）・flip＝めくれている 1 枚（0〜1）
    public struct State { public double pull, open, flip; public bool nocked, loaded; }   // loaded：投石紐・投石器の受けに石が載っている

    public static Kind For(string dataName)
    {
        switch (dataName)
        {
            case "P_HandAxe": return Kind.HandAxe; case "P1_HuntingBow": return Kind.HuntingBow; case "P_BeastGrimoire": return Kind.BeastBook;
            case "P1_FisherHarpoon": return Kind.Harpoon; case "P1_Sling": return Kind.Sling; case "P1_SlingStaff": return Kind.SlingStaff; case "P_GateSpear": return Kind.TideSpear;
            case "P_Hoe": return Kind.Hoe; case "P_Sickle": return Kind.Sickle; case "P_WoodenSword": return Kind.WoodenSword;
        }
        return Kind.None;
    }
    // 絵の届く所（真ん中から。1 ユニット 48 ドットの時）
    public static void Reach(Kind k, in State s, out double x0, out double x1, out double y0, out double y1)
    {
        if (k == Kind.HandAxe) { x0 = -15; x1 = 23; y0 = -41; y1 = 40; }
        else if (k == Kind.HuntingBow) { x0 = s.nocked ? -36 : -13; x1 = 14 + 24 * s.pull; y0 = -43; y1 = 43; }
        else if (k == Kind.Harpoon) { x0 = -8; x1 = 8; y0 = -41; y1 = 41; }
        else if (k == Kind.Sling) { x0 = -14; x1 = 14; y0 = -31; y1 = 32; }
        else if (k == Kind.SlingStaff) { x0 = -11; x1 = 11; y0 = -41; y1 = 41; }
        else if (k == Kind.TideSpear) { x0 = -9; x1 = 9; y0 = -41; y1 = 41; }
        else if (k == Kind.Hoe) { x0 = -20; x1 = 16; y0 = -40; y1 = 42; }
        else if (k == Kind.Sickle) { x0 = -26; x1 = 28; y0 = -34; y1 = 36; }
        else if (k == Kind.WoodenSword) { x0 = -13; x1 = 13; y0 = -42; y1 = 42; }
        else { x0 = -46; x1 = 46; y0 = -36; y1 = 46; }
    }

    static readonly FolkArms.Ink None = default;
    static double Mix(double a, double b, double t) => a + (b - a) * (t < 0 ? 0 : t > 1 ? 1 : t);
    static FolkArms.Ink I(double r, double g, double b, double k = 1) => FolkArms.I(r, g, b, k);
    static double Tone(double l) => FolkArms.Tone(l);
    static double Hash(double x, double y) => FolkArms.Hash(x, y);

    // 1 枚ごとに 1 回呼ぶ（曲がった弓の形を先に出しておく）
    static Kind kind; static State st;
    const int N = 36; static readonly double[] bx = new double[N + 1], by = new double[N + 1]; static double nockX;
    public static void Begin(Kind k, in State s)
    {
        kind = k; st = s;
        if (k != Kind.HuntingBow) return;
        for (int i = 0; i <= N; i++) { double v = i * 2.0 / N - 1, q = Math.Abs(v), n = 3 - q * q * (12 + s.pull * 4) + Math.Max(0, q - .74) * (22 - s.pull * 2); bx[i] = -n * 1.62 - 3; by[i] = v * 40 * (1 - s.pull * .1); }
        nockX = bx[0] + s.pull * 22;
    }
    public static FolkArms.Ink At(double x, double y, double lx, double ly)
    {
        if (kind == Kind.HandAxe) return Axe(x, y, lx, ly);
        FolkArms.Ink c;
        switch (kind)   // 敵の手の武器と同じ絵を、細かさだけドットに合わせて大きく
        {
            case Kind.Harpoon: FolkArms.Detail = 1.4; c = FolkArms.Harpoon(y / 1.4 + 2.6, x / 1.4, ly, lx); FolkArms.Detail = 1; return c;
            case Kind.Hoe: FolkArms.Detail = 1.75; c = FolkArms.Hoe(y / 1.75 + 11.5, (9 - x) / (y < 26 && x > 1 ? 1.3 : 1.75), ly, -lx); FolkArms.Detail = 1; return c;
            case Kind.Sickle: FolkArms.Detail = 1.85; c = FolkArms.Sickle(y / 1.85 + 9.5, (x + 14) / (y < -2 ? 1.35 : 1.85), ly, lx); FolkArms.Detail = 1; return c;
            case Kind.SlingStaff: return Staff(x, y, lx, ly);
            case Kind.Sling: return Sling(x, y, lx, ly);
            case Kind.TideSpear: return Spear(y, x, ly, lx, false);
            case Kind.WoodenSword: return Sword(y, x, ly, lx);
        }
        return kind == Kind.HuntingBow ? Bow(x, y, lx, ly) : Book(x, y, lx, ly);
    }
    // ─── 手斧：木の柄（先が少し太り、握りに赤茶の布）と、下へひげの垂れた鉄の頭。首を革ひもで縛る。木こりの斧（FolkArms.Axe）と同じ形 ───
    public static FolkArms.Ink Axe(double x, double y, double lx, double ly)
    {
        double bend = 1.6 * Math.Sin((y + 38) * .045), m = x + 6 - bend, hw = y < -33 ? Mix(3.4, 5, (-33 - y) / 5) : Mix(3.4, 4.2, (y + 20) / 50);
        double f = (x + 13) / 34;   // 頭：峰（左）0 → 刃（右）1
        if (f > 0 && f < 1.02)
        {
            double top = 33.5 + 4.5 * f * f - (f < .3 ? 0 : 0), low = f < .36 ? 17.5 : 17.5 + 2.5 * Math.Sin((f - .36) * 5) - Math.Pow(Math.Max(0, (f - .4) / .6), 1.7) * 15, edge = 20.6 - (y - 21) * (y - 21) * .013;
            if (Hash(Math.Floor(y / 2.5), 3) < .16) edge -= 1;   // 刃こぼれ
            if (y < top && y > low && x < edge)
            {
                if (Math.Abs(m) < 3.2 && y > 29.5) return Math.Abs(m) < .8 ? I(120, 84, 56) : I(196, 158, 108, y > 32 ? 1.1 : .86);   // 柄の先とくさび
                double e = edge - x; if (e < 2) return Hash(Math.Floor(y / 1.6), 8) < .2 ? I(196, 198, 190) : I(230, 230, 216);
                double t = top - y < 1.6 ? ly : y - low < 1.8 ? -ly : f < .05 ? -lx : 0;
                bool bevel = e < 7.5; if (e > 7.5 && e < 8.6) t -= .45;
                double k = Tone(t * .95 + (bevel ? .42 : f < .42 ? .0 : .1)), h = Hash(Math.Floor(x / 2) + 5, Math.Floor(y / 3)), rust = Math.Sin(x * .33 + 1) + Math.Sin(y * .41 + x * .16) + (f < .45 ? .55 : -.35);
                if (f > .38 && f < .44) k *= .7;   // 柄を通す厚い所と、薄い刃の境
                k *= h < .16 ? .86 : h > .88 ? 1.1 : 1;
                if (!bevel && rust > 1.1 && Hash(Math.Floor(x), Math.Floor(y) + 70) < .8) return I(124, 82, 58, k);
                return I(112, 117, 122, k);
            }
        }
        if (y > 5.5 && y < 17.6 && Math.Abs(m) < hw + 1.6)   // 革ひも：上は横巻き、下は斜めの十字
        {
            double lit = Tone(m / (hw + 1.6) * lx * 1.1); if (y > 12.5) { double s = y - Math.Floor(y / 2.6) * 2.6; return I(176, 134, 88, s < .9 ? lit * .5 : lit); }
            double c1 = Math.Abs(m - (y - 9) * 1.15), c2 = Math.Abs(m + (y - 9) * 1.15); if (c1 < 1.5 || c2 < 1.5) return I(176, 134, 88, c1 < 1.5 && c2 < 1.5 ? lit * 1.1 : lit * .92);
        }
        if (y < -39 || y > 18 || Math.Abs(m) >= hw) return None;
        double v = m / hw * lx;
        if (y < -22 && y > -34) return FolkArms.Wrap(y, m, hw, lx, 146, 66, 50);
        if (y < -37.6) return I(148, 112, 74, .7);
        FolkArms.Ink w = FolkArms.Wood(y, m, hw, lx, 23, 144, 106, 68); return w;
    }

    // ─── 投石器：先が二またの杖。革の受けに石 ───
    static FolkArms.Ink Staff(double x, double y, double lx, double ly)
    {
        const double Z = 1.25; double d = y / Z + 10.8, w = x / Z;
        if (st.loaded) { FolkArms.Ink s = FolkArms.Stone((d - 36.4) / 4.2, w / 4.2, ly, lx); if (s.a != 0) return s; }
        if (Math.Abs(w) < 4.4 && Math.Abs(d - 32.4 - w * w * .09) < 1.7) return I(112, 66, 46, Tone(d > 32.4 ? ly : -ly));
        FolkArms.Detail = Z; FolkArms.Ink c = FolkArms.Crook(d, w, ly, lx); FolkArms.Detail = 1; if (c.a != 0) return c;
        double a = Math.Abs(w), e = 32.8 + (a - 3) * 1.7; return a > 3 && a < 6 && Math.Abs(d - e) < .9 ? I(200, 172, 126, ((int)Math.Floor(d * 1.3) & 1) == 0 ? .7 : 1.05) : None;
    }
    // ─── 投石紐：編んだ紐 2 本と、革の受け。上が指に掛ける輪、下に石 ───
    static FolkArms.Ink Sling(double x, double y, double lx, double ly)
    {
        if (st.loaded) { FolkArms.Ink s = FolkArms.Stone((y + 17) / 5.6, x / 5.6, ly, lx); if (s.a != 0 && y > -20.5 - .02 * x * x) return s; }
        double px = x / 8.6, py = (y + 19.5) / 9.5, rim = y + 17.5 - (st.loaded ? 0 : 1.5) + x * x * .015 * -1;   // 受け：丸い底の革
        if (px * px + py * py < 1 && rim < 0) { double k = Tone((px * lx + py * ly) * 1.1); if (rim > -1.8) return I(170, 112, 70, k * 1.15); if (Math.Abs(py + .72 - px * px * .5) < .09 && ((int)Math.Floor(x) & 1) == 0) return I(206, 164, 112); return I(140, 84, 48, k * (Hash(Math.Floor(x / 2), Math.Floor(y / 2)) < .2 ? .84 : 1)); }
        double q = Math.Sqrt(x * x * 1.6 + (y - 28) * (y - 28)); if (q < 3.6 && q > 1.5) return I(176, 138, 88, Tone((x * lx + (y - 28) * ly) / 3));
        if (y > -19 && y < 26)
        {
            double u = (26 - y) / 45, c = 8 * Math.Sin(Math.Pow(u, .8) * Math.PI * .56), v = Math.Abs(x) - c; if (Math.Abs(v) < 1.6) { double s = y + (x < 0 ? -v : v) * 1.1; s -= Math.Floor(s / 3.4) * 3.4; double k = Tone((x < 0 ? -v : v) / 1.6 * lx); return u > .86 ? I(146, 90, 54, k) : I(172, 134, 86, s < 1.2 ? k * .56 : k * 1.06); }
        }
        return None;
    }
    // ─── 潮見の槍：骨の穂先と鉄のつば、縄を巻いた柄。門番の槍と同じ形（t＝柄に沿って先へ、w＝横）。great：3 本に 1 本の大きい槍（穂先が潮の色に灯る）───
    public static FolkArms.Ink Spear(double t, double w, double lt, double lw, bool great)
    {
        double a = Math.Abs(w), b = 40 - t, L = 25;
        if (b >= 0 && b < L)
        {
            double hw = b < L * .3 ? 3.4 * b / (L * .3) : b < L * .6 ? Mix(3.4, 5.6, (b - L * .3) / (L * .3)) : b < L * .8 ? Mix(5.6, 4.9, (b - L * .6) / (L * .2)) : Mix(4.9, 2.7, (b - L * .8) / (L * .1)); if (a > 1 && Hash(Math.Floor(t / 2), w > 0 ? 4 : 7) < .16) hw -= .8;
            if (a < hw)
            {
                double k = a < .7 ? 1.16 : w * lw > 0 ? 1.02 : .7; if (Hash(Math.Floor(t / 3), Math.Floor(w / 2) + 31) < .18) k *= .86; if (b > L * .84) k *= .8;
                if (great) { double g = Math.Max(0, 1 - Math.Abs(a - hw * .35) / 2.4); return g > .3 ? I(172, 238, 222, .8 + .25 * g) : I(146, 196, 178, k); }
                return I(222, 200, 160, k);
            }
        }
        if (Math.Abs(b - L - 1) < 1.7 && a < 7.4) return I(104, 104, 104, a > 6 ? 1.2 : Tone((b < L + 1 ? lt : -lt) * .8));
        if (b > L - 1.5 && b < L + 4 && Math.Abs(a - 7) < 1.3) return I(104, 104, 104, Tone((w > 0 ? lw : -lw) * .7));
        if (b > L + 2 && b < L + 9.5 && a < 3) return FolkArms.Wrap(t, w, 3, lw, 92, 128, 106);   // 潮の色の布
        if (b >= L && t > -40 && a < 2.4) { if (t < -36) return I(104, 104, 104, Tone(w / 2.4 * lw)); double s = t + 60; s -= Math.Floor(s / 15) * 15; return s < 4 && t < 4 ? FolkArms.Wrap(t, w, 2.4, lw, 178, 138, 96) : FolkArms.Wood(t, w, 2.4, lw, 71, 132, 92, 62); }
        return None;
    }
    // ─── 古木の木剣：丸い柄頭・木の鍔・幅の広い刃（村長の剣と同じ形）。樋の彫りと、古いひび ───
    static FolkArms.Ink Sword(double t, double w, double lt, double lw)
    {
        double a = Math.Abs(w), d = t + 40, q = Math.Sqrt((d - 3) * (d - 3) + w * w);
        if (q < 3.9 && d < 6) return I(158, 114, 80, Tone(((d - 3) * lt + w * lw) / 3.9));
        if (d > 19.5 && d < 24.5 && a < 11.4) { double e = a > 8.8 ? 0 : 1; if (Math.Abs(d - 22) < 2.5 - e * .5) return I(150, 106, 74, Tone(((d - 22) / 2.4 * lt + (a > 9.6 ? w / a * lw : 0)) * .9) * (Hash(Math.Floor(w / 3), 6) < .25 ? .84 : 1)); }
        if (d > 4 && d <= 20 && a < 2.7) return d > 7 && d < 18 ? FolkArms.Wrap(d, w, 2.7, lw, 196, 164, 118) : FolkArms.Wood(d, w, 2.7, lw, 3, 126, 86, 58);
        if (d < 24 || d > 80.5) return None;
        double hw = d > 67 ? Mix(5.2, .4, Math.Pow((d - 67) / 13.5, 1.5)) : d > 40 && d < 58 ? 4.8 : 5.3; if (Hash(Math.Floor(d / 3), w > 0 ? 14 : 17) < .14) hw -= .9; if (a > hw) return None;
        double side = w * lw > 0 ? 1.1 : .74, grain = Hash(Math.Floor(w * .9 + 30), Math.Floor((d + Hash(Math.Floor(w * .9 + 30), 2) * 11) / 9)), v = side * (grain < .26 ? .82 : grain > .86 ? 1.14 : 1);
        if (hw - a < 1.2) v = w * lw > 0 ? 1.42 : .56;
        else if (a < 1.1 && d < 66) v = w * lw > 0 ? .62 : 1.3;   // 樋
        double crack = Math.Abs(w - 2.6 + .6 * Math.Sin(d * .7)); if (d > 44 && d < 56 && crack < .55) v = .46;
        return I(154, 108, 72, v);
    }

    // ─── 狩猟弓：短く太い反り弓。握りは革・先は角・2 か所を縄で縛る ───
    static FolkArms.Ink Bow(double x, double y, double lx, double ly)
    {
        if (st.nocked)   // つがえた矢（矢じりは左）
        {
            const double Z = 1.3; double d = (nockX - x) / Z - 14, w = y / Z; FolkArms.Ink a = Shaft(d, w, -lx, ly); if (a.a != 0) return a;
        }
        double best = 1e9, off = 0, at = 0, nx = 0, ny = 0;
        int near = (int)((y / by[N] + 1) * .5 * N); for (int i = Math.Max(0, Math.Min(N - 3, near - 3)); i < Math.Min(N, Math.Max(3, near + 4)); i++)
        {
            double ex = bx[i + 1] - bx[i], ey = by[i + 1] - by[i], L = ex * ex + ey * ey, u = ((x - bx[i]) * ex + (y - by[i]) * ey) / L; u = u < 0 ? 0 : u > 1 ? 1 : u;
            double px = x - bx[i] - ex * u, py = y - by[i] - ey * u, q = px * px + py * py; if (q >= best) continue;
            best = q; double l = Math.Sqrt(L); nx = ey / l; ny = -ex / l; off = px * nx + py * ny; at = (i + u) * 2 / N - 1;
        }
        double v = Math.Abs(at), r = v < .2 ? 3.7 : v < .74 ? Mix(3.7, 2.9, (v - .2) / .54) : Mix(2.9, 1.7, (v - .74) / .26), run = at * 42;
        bool rope = v > .33 && v < .41 || v > .67 && v < .74; if (rope) r += .7;
        if (best < r * r)
        {
            double lit = nx * lx + ny * ly;
            if (v < .19) return FolkArms.Wrap(run, off, r, lit, 126, 88, 60);
            if (rope) return FolkArms.Wrap(run, off, r, lit, 190, 160, 112);
            if (v > .82) return I(206, 194, 164, Tone(off / r * lit * 1.1) * (Hash(Math.Floor(run / 2), 5) < .3 ? .84 : 1));
            return FolkArms.Wood(run, off, r, lit, 61, 134, 92, 60);
        }
        // 弦
        double top = by[N], sx = Math.Abs(bx[0] + (nockX - bx[0]) * (1 - Math.Abs(y) / top)); if (Math.Abs(y) < top && Math.Abs(x - (bx[0] + (nockX - bx[0]) * (1 - Math.Abs(y) / top))) < .62 + .3 * st.pull) return I(222, 214, 188);
        return None;
    }
    // 自機の矢：羽根は白茶（赤は敵の攻撃の色なので使わない）
    public static FolkArms.Ink Leaf(double d, double w, double ld, double lw) { double q = d * d + w * w; if (q < 2.9) return q < .7 ? I(252, 240, 170) : I(196, 160, 70); FolkArms.Ink c = FolkArms.LeafBall(d, w, ld, lw); return c.a == 0 ? c : I(c.r * .86, c.g * 1.16, c.b * .9); }   // 葉の球：実は金色
    public static FolkArms.Ink Shaft(double d, double w, double ld, double lw)
    {
        FolkArms.Ink c = FolkArms.Arrow(d, w, ld, lw); if (c.a != 0 && d < -5 && Math.Abs(w) >= .7) { double k = c.r / 200.0; return I(208, 196, 166, k); } return c;
    }

    // ─── 獣使いの手引書：緑の布の表紙・木の皮の角と帯。開くとページに葉の絵 ───
    //   閉じている時は左の半分が右に重なり、背を軸に起き上がって左へ倒れる（敵の本と同じ開き方）
    static FolkArms.Ink Book(double x, double y, double lx, double ly)
    {
        double q = st.open, m = -Math.Cos(Math.PI * q), rise = Math.Sin(Math.PI * q), pw = Mix(39, 33, q), ph = Mix(27, 22, q), X = x + pw * .5 * (1 - q);
        if (st.flip > .04 && st.flip < .96)   // めくれている 1 枚
        {
            double g = Math.PI * st.flip, c = Math.Cos(g), s = Math.Sin(g), w = 29 * c; if (Math.Abs(w) > 1.5) { double u = X / w; if (u > 0 && u < 1) { double b = y - s * 17 * u * (1.5 - .5 * u) + (1 - u) * 2; if (b > -19 && b < 19) return Math.Abs(b) > 17.8 || u > .95 ? I(190, 166, 136) : I(240, 228, 202, .86 + .2 * u - (Hash(Math.Floor(X / 2), Math.Floor(b / 3)) < .1 ? .16 : 0)); } }
        }
        FolkArms.Ink a = None;
        if (Math.Abs(m) > .06) { double u = -X / m; if (u > 0 && u < pw + 3) a = m < 0 ? Cover(u, y - u * .42 * rise, pw, ph, lx, ly) : Page(-u, y - u * .42 * rise, pw, ph, lx, ly, q); }
        if (a.a != 0) return a;
        return X >= 0 ? Page(X, y, pw, ph, lx, ly, q) : X > -3.4 && q < .5 ? Spine(X, y, ph, lx) : None;
    }
    static FolkArms.Ink Spine(double X, double y, double ph, double lx)
    {
        if (Math.Abs(y) > ph - .5) return None; double r = Math.Abs(Math.Abs(y) - ph * .55); return r < 1.6 ? I(150, 108, 78, Tone(-lx * .8)) : I(66, 78, 46, Tone(-lx * .8));
    }
    // 表紙（u＝背からの長さ）
    static FolkArms.Ink Cover(double u, double y, double pw, double ph, double lx, double ly)
    {
        double a = Math.Abs(y); if (u > pw || a > ph) return None;
        double cu = pw - u, cy = ph - a; if (cu + cy < 2) return None;                                       // 角を少し落とす
        double k = u < 1.3 ? Tone(-lx) : cu < 1.3 ? Tone(lx) : cy < 1.3 ? Tone(y > 0 ? ly : -ly) : 1;             // 縁に当たる光
        if (Math.Abs(y + 2) < 3.4)   // 木の皮の帯と、骨の留め具
        {
            double b = y + 2, h = u - pw * .72; if (Math.Abs(h) < 4.6 && Math.Abs(b) < 5.6) { double e = Math.Max(Math.Abs(h) / 4.6, Math.Abs(b) / 3.4); return e > .55 ? I(214, 196, 158, h * lx + b * ly > 0 ? 1.1 : .78) : I(48, 34, 28); }
            if (Math.Abs(b) > 2.5) return I(120, 82, 60, b * ly > 0 ? 1.35 : .55); double s = u - Math.Floor(u / 5) * 5; return I(120, 82, 60, s < 1 && Math.Abs(b) < .8 ? 1.7 : Hash(Math.Floor(u / 3), Math.Floor(b)) < .25 ? .84 : 1);
        }
        if (cu + cy < 11 || u + cy < 9) { double e = cu + cy < 11 ? 11 - cu - cy : 9 - u - cy; return e < 1.4 ? I(134, 96, 70, .55) : I(134, 96, 70, k * (Hash(Math.Floor(u / 2), Math.Floor(y / 2)) < .25 ? .82 : 1.06)); }   // 角の皮
        if (u > 3 && u < 5) return I(38, 46, 28);                                                            // 背のみぞ
        {   // 葉の印：軸と葉脈
            double fx = u - pw * .53, fy = y - 13, c = (fx * .5 + fy * .87), w = fx * .87 - fy * .5, hw = 6.2 * (1 - c * c / 88) * (c > 0 ? 1 - c / 22 : 1);
            if (Math.Abs(c) < 9.2 && Math.Abs(w) < hw) { double vein = Math.Abs(c - Math.Abs(w) * .8) % 3.4; return Math.Abs(w) < .6 ? I(92, 96, 52) : vein < .8 ? I(128, 128, 70) : I(178, 172, 104, w * (lx * .87 - ly * .5) > 0 ? 1.12 : .92); }
            if (c <= -9 && c > -13 && Math.Abs(w) < .8) return I(160, 152, 92);
        }
        double t = Hash(Math.Floor(u / 2), Math.Floor(y / 2)), f = Hash(Math.Floor(u), Math.Floor(y) + 40); k *= t > .84 ? .8 : t < .1 ? 1.16 : 1; if ((((int)Math.Floor(u) + (int)Math.Floor(y)) & 1) == 0) k *= .93; if (f < .03) return I(120, 126, 82, k);
        return I(74, 90, 52, k * (1.08 - .2 * u / pw));
    }
    // 開いた面（X が負＝左のページ）。まわりに表紙が少し見え、下と外の縁にページの重なり
    static FolkArms.Ink Page(double X, double y, double pw, double ph, double lx, double ly, double q)
    {
        double u = Math.Abs(X), side = X < 0 ? -1 : 1, curl = Math.Sin(Math.Min(1, u / (pw * .8)) * Math.PI) * 2.6 * q, a = Math.Abs(y);
        if (u > pw || a > ph || pw - u + ph - a < 2) return None;
        if (u > pw - 2.2 || a > ph - 1.8) return I(74, 90, 52, u > pw - 2.2 ? Tone(side * lx) : Tone(y > 0 ? ly : -ly));     // 表紙の縁
        double top = ph - 4 + curl - (q < .5 ? 1.5 : 0), low = -ph + 6 + curl;
        if (y > top + 1.2) return I(74, 90, 52, .7);
        if (y < low || u > pw - 5) { double line = y < low ? low - y : u - pw + 5; return I(196, 170, 138, ((int)Math.Floor(line * 1.2) & 1) == 0 ? .74 : 1.02); }   // 重なったページ
        if (u < .8) return I(110, 88, 72);
        double k = u < 5 ? .74 + u * .05 : 1.0; k *= side * lx < 0 ? 1.03 : .95; if (Hash(Math.Floor(u / 2) + side * 9, Math.Floor(y / 2)) < .08) k *= .92;
        double fy = y - curl;
        double lu = u - pw * .47, lv = fy - 6;                                                                // 上：葉の絵、下：字の列
        double lw2 = 5.6 * (1 - lv * lv / 60); if (Math.Abs(lv) < 7.6 && Math.Abs(lu) < lw2) return Math.Abs(lu) < .6 || Math.Abs(lv - Math.Abs(lu) * .7) % 3.2 < .8 ? I(96, 104, 56) : I(150, 152, 88);
        if (fy < -4 && fy > low + 2 - curl) { double row = -4 - fy; if (row % 3.6 < 1.1 && u > 7 && u < pw - 8 - Hash(Math.Floor(row / 3.6), side + 3) * 7 && Hash(Math.Floor(u / 2), Math.Floor(row / 3.6) + side) > .24) return I(134, 108, 82); }
        return I(238, 224, 196, k);
    }
}
