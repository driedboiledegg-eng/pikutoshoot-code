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
    public enum Kind { None, HandAxe, HuntingBow, BeastBook, Harpoon, Sling, SlingStaff, TideSpear, Hoe, Sickle, WoodenSword, Stick, CrudeBow, CrudeSpear, PlankShield }
    // 動く所：pull＝弦の引き（0〜1）・nocked＝矢をつがえている・open＝本の開き（0〜1）・flip＝めくれている 1 枚（0〜1）
    public struct State { public double pull, open, flip; public bool nocked, loaded; }   // loaded：投石紐・投石器の受けに石が載っている

    public static Kind For(string dataName)
    {
        switch (dataName)
        {
            case "P_HandAxe": return Kind.HandAxe; case "P1_HuntingBow": return Kind.HuntingBow; case "P_BeastGrimoire": return Kind.BeastBook;
            case "P1_FisherHarpoon": return Kind.Harpoon; case "P1_Sling": return Kind.Sling; case "P1_SlingStaff": return Kind.SlingStaff; case "P_GateSpear": return Kind.TideSpear;
            case "P_Hoe": return Kind.Hoe; case "P_Sickle": return Kind.Sickle; case "P_WoodenSword": return Kind.WoodenSword;
            case "P_Stick": return Kind.Stick; case "P_CrudeBow": return Kind.CrudeBow; case "P_CrudeSpear": return Kind.CrudeSpear; case "P_CrudeShield": return Kind.PlankShield;   // 0 章
        }
        return Kind.None;
    }
    public static bool IsBow(Kind k) => k == Kind.HuntingBow || k == Kind.CrudeBow;
    // 飛ばす物が無い武器（近距離）
    public static bool NoShot(Kind k) => k == Kind.None || k == Kind.Hoe || k == Kind.Sickle || k == Kind.WoodenSword || k == Kind.Stick || k == Kind.CrudeSpear || k == Kind.PlankShield;
    // 絵の届く所（真ん中から。1 ユニット 48 ドットの時）
    public static void Reach(Kind k, in State s, out double x0, out double x1, out double y0, out double y1)
    {
        if (k == Kind.HandAxe) { x0 = -15; x1 = 23; y0 = -41; y1 = 40; }
        else if (IsBow(k)) { x0 = s.nocked ? -36 : -17; x1 = 14 + 24 * s.pull; y0 = -43; y1 = 43; }
        else if (k == Kind.Harpoon) { x0 = -8; x1 = 8; y0 = -41; y1 = 41; }
        else if (k == Kind.Sling) { x0 = -14; x1 = 14; y0 = -31; y1 = 32; }
        else if (k == Kind.SlingStaff) { x0 = -11; x1 = 11; y0 = -41; y1 = 41; }
        else if (k == Kind.TideSpear) { x0 = -9; x1 = 9; y0 = -41; y1 = 41; }
        else if (k == Kind.Hoe) { x0 = -20; x1 = 16; y0 = -40; y1 = 42; }
        else if (k == Kind.Sickle) { x0 = -26; x1 = 28; y0 = -34; y1 = 36; }
        else if (k == Kind.WoodenSword) { x0 = -13; x1 = 13; y0 = -42; y1 = 42; }
        else if (k == Kind.Stick) { x0 = -13; x1 = 24; y0 = -42; y1 = 42; }
        else if (k == Kind.CrudeSpear) { x0 = -13; x1 = 9; y0 = -42; y1 = 42; }
        else if (k == Kind.PlankShield) { x0 = -31; x1 = 25; y0 = -35; y1 = 35; }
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
        if (!IsBow(k)) return;
        for (int i = 0; i <= N; i++) { double v = i * 2.0 / N - 1, q = Math.Abs(v), n = 3 - q * q * (12 + s.pull * 4) + Math.Max(0, q - .74) * (22 - s.pull * 2); bx[i] = -n * 1.62 - 3; by[i] = v * 40 * (1 - s.pull * .1); }
        if (k == Kind.CrudeBow) for (int i = 0; i <= N; i++) { double v = i * 2.0 / N - 1; bx[i] += (1 - v * v) * (1.5 * Math.Sin(v * 7.3 + .8) + .8 * Math.Sin(v * 15)); }   // 枝のままなので、まっすぐでない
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
            case Kind.Stick: return Branch(x, y, lx, ly);
            case Kind.CrudeSpear: return StoneSpear(x, y, lx, ly);
            case Kind.PlankShield: return Plank(x, y, lx, ly);
            case Kind.WoodenSword: return Sword(y, x, ly, lx);
        }
        return IsBow(kind) ? Bow(x, y, lx, ly) : Book(x, y, lx, ly);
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
            const double Z = 1.3; double d = (nockX - x) / Z - 14, w = y / Z; FolkArms.Ink a = kind == Kind.CrudeBow ? Twig(d, w, -lx, ly) : Shaft(d, w, -lx, ly); if (a.a != 0) return a;
        }
        double best = 1e9, off = 0, at = 0, nx = 0, ny = 0;
        int near = (int)((y / by[N] + 1) * .5 * N); if (Math.Abs(x - bx[Math.Max(0, Math.Min(N, near))]) < 12) for (int i = Math.Max(0, Math.Min(N - 3, near - 3)); i < Math.Min(N, Math.Max(3, near + 4)); i++)
        {
            double ex = bx[i + 1] - bx[i], ey = by[i + 1] - by[i], L = ex * ex + ey * ey, u = ((x - bx[i]) * ex + (y - by[i]) * ey) / L; u = u < 0 ? 0 : u > 1 ? 1 : u;
            double px = x - bx[i] - ex * u, py = y - by[i] - ey * u, q = px * px + py * py; if (q >= best) continue;
            best = q; double l = Math.Sqrt(L); nx = ey / l; ny = -ex / l; off = px * nx + py * ny; at = (i + u) * 2 / N - 1;
        }
        if (kind == Kind.CrudeBow) return CrudeLimb(x, y, lx, ly, best, off, at, nx, ny);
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
    // 粗末な弓：曲がった枝 1 本。握りにぼろ布・節・折れた小枝。先に紐を結んだだけ
    static FolkArms.Ink CrudeLimb(double x, double y, double lx, double ly, double best, double off, double at, double nx, double ny)
    {
        double v = Math.Abs(at), run = at * 42, r = v < .2 ? 3.5 : Mix(3.3, 1.6, (v - .2) / .8), lit = nx * lx + ny * ly;
        double k1 = Math.Abs(run - 21), k2 = Math.Abs(run + 25); if (k1 < 2.6) r += 1.1 * (1 - k1 / 2.6); if (k2 < 2.6) r += .9 * (1 - k2 / 2.6);   // 節
        bool knot = v > .9 && v < .97; if (knot) r = 2.7;
        if (best < r * r)
        {
            if (v < .2) return FolkArms.Wrap(run, off, r, lit, 188, 166, 126);
            if (knot) return FolkArms.Wrap(run, off, r, lit, 206, 180, 130);
            double k = k1 < 1.6 || k2 < 1.6 ? .74 : 1; FolkArms.Ink c = FolkArms.Wood(run, off, r, lit, 17, 142, 106, 70);
            if (Hash(Math.Floor(run / 5), 91) < .26 && off * lit > -.4) return I(196, 160, 108, Tone(off / r * lit));   // 皮のむけた所
            return I(c.r, c.g, c.b, k);
        }
        double tx = x + 7.5, ty = y - 19.5, u = tx * -.62 + ty * .78, w = tx * .78 + ty * .62; if (u > 0 && u < 6.5 && Math.Abs(w) < 1.3) return u > 5.2 ? I(212, 180, 128) : I(134, 98, 64, Tone(w * lx));   // 折れた小枝
        double ry = -5 - y, rx = x + 9.5 + ry * .28; if (ry > 0 && ry < 11 - Math.Abs(rx) * .7 && Math.Abs(rx) < 2.7 - ry * .06) return I(188, 166, 126, rx < -.9 ? 1.12 : rx > .9 ? .66 : .92);   // 垂れたぼろ布
        double line = bx[0] + (nockX - bx[0]) * (1 - Math.Abs(y) / by[N]); if (Math.Abs(y) < by[N] && Math.Abs(x - line) < .7 + .3 * st.pull) return I(206, 184, 138, Hash(Math.Floor(y / 2), 12) < .3 ? .78 : 1);
        return None;
    }
    // 粗末な矢：石を割った矢じりと、葉を挟んだだけの羽根
    public static FolkArms.Ink Twig(double d, double w, double ld, double lw)
    {
        double a = Math.Abs(w);
        if (d >= 7 && d < 13.5) { double hw = d < 9 ? Mix(1.4, 2.8, (d - 7) / 2) : 2.8 * (13.5 - d) / 4.5; if (Hash(Math.Floor(d / 1.5), w > 0 ? 2 : 5) < .3) hw -= .6; if (a < hw) return I(168, 168, 158, w * lw > 0 ? 1.22 : .72); }
        if (d >= -14 && d < -7) { double hw = Mix(2.9, 1, (d + 14) / 7), s = d - a * 1.1; s -= Math.Floor(s / 3.2) * 3.2; if (d - a * .9 < -15.6) hw = 0; if (a >= .7 && a < hw && s > .9) return w > 0 ? I(150, 146, 84, w * lw > 0 ? 1.16 : .82) : I(176, 146, 92, w * lw > 0 ? 1.16 : .82); }
        if (d < -14 || d > 8 || Math.Abs(w - .35 * Math.Sin(d * .6)) >= .95) return None;
        return d > 5.4 || d < -5.6 && d > -7.4 ? I(196, 172, 126, w * lw > 0 ? 1.15 : .8) : I(158, 118, 76, w * lw > .1 ? 1.16 : w * lw < -.3 ? .74 : 1);
    }
    // ─── 木の枝：曲がった生木。先は折れてささくれ、横枝に葉が 2 枚。握りにぼろ布 ───
    static FolkArms.Ink Branch(double x, double y, double lx, double ly)
    {
        double c = 2.6 * Math.Sin(y * .068 + .5) + .9 * Math.Sin(y * .21), m = x + 1 - c, r = y < -34 ? Mix(5.4, 4.6, (y + 40) / 6) : Mix(4.6, 3.3, (y + 34) / 70);
        double n1 = Math.Abs(y - 7), n2 = Math.Abs(y + 11); if (n1 < 4) r += 1.3 * (1 - n1 / 4); if (n2 < 3) r += .9 * (1 - n2 / 3);
        // 横枝（右上へ）と葉
        double bx0 = x - 2, by0 = y - 6, u = bx0 * .72 + by0 * .69, w = bx0 * .69 - by0 * .72 + .9 * Math.Sin(u * .35);
        for (int i = 0; i < 2; i++)   // 葉
        {
            double px = x - (i == 0 ? 13 : 14), py = y - (i == 0 ? 18.5 : 16.5), an = i == 0 ? 1.45 : -.35, ca = Math.Cos(an), sa = Math.Sin(an), q = px * ca + py * sa, s = -px * sa + py * ca;
            if (q > -1 && q < 8.5) { double hw = 2.5 * Math.Sin((q + 1) / 9.5 * Math.PI); if (Math.Abs(s) < hw) return Math.Abs(s) < .5 ? I(176, 190, 108) : I(112, 142, 66, (s * (lx * -sa + ly * ca) > 0 ? 1.2 : .78)); }
        }
        if (u > 0 && u < 17 && Math.Abs(w) < Mix(2.3, 1.1, u / 17)) return FolkArms.Wood(u, w, 2.2, lx * .69 - ly * .72, 8, 122, 92, 64);
        double sx = x + 3, sy = y + 11, su = -sx * .86 + sy * .5, sw = sx * .5 + sy * .86; if (su > 0 && su < 6.5 && Math.Abs(sw) < 1.6) return su > 5 ? I(206, 172, 118) : I(116, 88, 62, Tone(sw * ly));   // 折れた跡
        double top = 40.5 - (m + 3) * 1.5 - 2.6 * Math.Abs(((x * .55 + 50) % 1) - .5) * 2;   // ななめに折れた先
        if (y < -40.5 || y > top || Math.Abs(m) >= r) return None;
        if (y > top - 7 + m * .4) return I(214, 182, 128, (Hash(Math.Floor(x), 4) < .35 ? .74 : 1) * (m * lx > 1 ? 1.1 : .94));   // 折れ口の白い木
        if (y > -36 && y < -20) return FolkArms.Wrap(y, m, r, lx, 176, 154, 118);
        if (y < -39) return I(196, 162, 112, .9);
        FolkArms.Ink k = FolkArms.Wood(y, m, r, lx, 37, 124, 94, 66);
        double moss = Math.Sin(y * .23 + 1) + Math.Sin(x * .9 + y * .11); if (moss > 1.25 && Hash(Math.Floor(x), Math.Floor(y) + 40) < .75) return I(134, 142, 88, Tone(m / r * lx) * .95);   // 苔
        double ring = Math.Abs(y - 7) + Math.Abs(m) * .7; if (ring < 1.6) return I(70, 50, 38); if (ring < 3) return I(150, 114, 78);
        return k;
    }
    // ─── 粗末な槍：曲がった棒の先を割り、欠いた石を挟んで紐で縛る ───
    static FolkArms.Ink StoneSpear(double x, double y, double lx, double ly)
    {
        double c = 1.3 * Math.Sin(y * .062 + .4), m = x - c, a = Math.Abs(m);
        if (y > 19)   // 石の穂先：左右で形が違う、打ち欠いた面
        {
            double b = 41 - y, hw = b < 12 ? (m > 0 ? 6.2 : 5.2) * Math.Pow(Math.Max(0, b) / 12, .8) : Mix(m > 0 ? 6.2 : 5.2, 3, (b - 12) / 8); if (Hash(Math.Floor(y / 2.4), m > 0 ? 4 : 7) < .34) hw -= 1.1;
            if (b > 0 && a < hw && (y > 23.5 || a > 2.2))
            {
                double ridge = m - 1.1 * Math.Sin(y * .5), cell = Hash(Math.Floor((y + m * 1.4) / 3.6), ridge > 0 ? 21 : 27), k = (ridge * lx > 0 ? 1.14 : .74) * (cell < .3 ? .84 : cell > .75 ? 1.12 : 1); if (hw - a < 1.1) k = m * lx > 0 ? 1.4 : .9;
                return I(158, 162, 160, k);
            }
        }
        if (y > 13 && y < 25.5 && a < 3.9) { double x1 = Math.Abs(m - (y - 22) * .9), x2 = Math.Abs(m + (y - 22) * .9); if (y > 19 && (x1 < 1 || x2 < 1)) return I(214, 186, 134, Tone(m / 3.9 * lx)); if (y <= 20) return FolkArms.Wrap(y, m, 3.9, lx, 194, 164, 114); }
        double ry = 14 - y, rx = x + 3.6 + ry * .3 - c; if (ry > 0 && ry < 12 && Math.Abs(rx) < 2.4 - ry * .05 && ry < 11.5 - Math.Abs(rx)) return I(150, 82, 62, rx < -.7 ? 1.14 : rx > .8 ? .66 : .94);   // 赤茶のぼろ布
        if (y < -41 || y > 24 || a >= 2.7) return None;
        if (y > -35 && y < -25) return FolkArms.Wrap(y, m, 2.7, lx, 178, 150, 108);
        return FolkArms.Wood(y, m, 2.7, lx, 13, 146, 112, 74);
    }
    // ─── 板盾：幅も色も違う 3 枚の板・鉄の帯 2 本と鋲・縄の取っ手（盾兵の盾と同じ形）───
    static FolkArms.Ink Plank(double x, double y, double lx, double ly)
    {
        double a = Math.Abs(x), h = Math.Abs(y), band = Math.Abs(h - 18.6);
        if (a < 23.4 && band < 3.5)   // 帯
        {
            double e = 3.5 - band, up = y > (y > 0 ? 18.6 : -18.6) ? ly : -ly; for (int i = -1; i <= 1; i++) { double qx = x - i * 16, qy = band, q = qx * qx + qy * qy, dy = y - (y > 0 ? 18.6 : -18.6); if (q < 4.6) return I(150, 152, 150, Tone((qx * lx + dy * ly) / 2)); if (q < 8.5 && qx * lx + dy * ly < 0) return I(58, 58, 60); }
            double hh = Hash(Math.Floor(x / 2.5), Math.Floor(y / 2) + 9), k = (e < 1.1 ? Tone(up) : 1) * (hh < .2 ? .84 : hh > .85 ? 1.12 : 1); return Math.Sin(x * .5 + y) + Hash(Math.Floor(x), Math.Floor(y)) > 1.45 ? I(136, 88, 60, k) : I(98, 100, 102, k);
        }
        if (x < -20)   // 縄の取っ手
        {
            double c = -22 - 6 * Math.Sqrt(Math.Max(0, 1 - y * y / 225)), s = y + (x - c) * .9; if (h < 15 && Math.Abs(x - c) < 1.8) { s -= Math.Floor(s / 3.2) * 3.2; return I(182, 146, 96, Tone((x - c) / 1.8 * lx) * (s < 1.1 ? .6 : 1.05)); }
        }
        int b = x < -7.6 ? 0 : x < 7.2 ? 1 : 2; double l = b == 0 ? -22 : b == 1 ? -7.6 : 7.2, r = b == 0 ? -7.6 : b == 1 ? 7.2 : 22, top = b == 1 ? 34 : 31.5; if (b != 1) top -= Math.Max(0, a - 17) * .8; top -= Hash(Math.Floor(x / 3), y > 0 ? 3 : 6) * 1.4;
        if (a > 22 || h > top) return None; double lo = x - l, hi = r - x; if (lo < .8 && b > 0) return I(44, 32, 28);   // 板のすき間
        double lane = Math.Floor(x * .8 + 40), at = y + Hash(lane, 5) * 14, g = Hash(lane + b * 9, Math.Floor(at / 11)), k0 = g < .28 ? .78 : g > .84 ? 1.14 : 1;
        double kx = x - (b == 0 ? -14 : b == 1 ? 1.5 : 15), ky = y - (b == 0 ? 6 : b == 1 ? -5 : 9), kn = kx * kx * 1.8 + ky * ky * .6; if (kn < 3) k0 = .5; else if (kn < 7) k0 = .82; else if (kn < 11) k0 = 1.16;   // 節
        if (lo < 2) k0 = lx < 0 ? 1.34 : .66; else if (hi < 1.6) k0 = lx < 0 ? .62 : 1.3; else if (top - h < 1.6) k0 = Tone(y > 0 ? ly : -ly); if (band < 5.2 && y * ly < (y > 0 ? 18.6 : -18.6) * ly) k0 *= .7;   // 帯の影
        return b == 0 ? I(168, 122, 80, k0) : b == 1 ? I(144, 102, 68, k0) : I(126, 88, 60, k0);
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
