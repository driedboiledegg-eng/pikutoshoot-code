using System;

// ★ 2026-12-24 浅瀬の弓長「イスカ」（2 章 4 面のボス）。鷺に見える見張りの長。衣装・動きは docs/WORLD_DECISIONS.md
//   ★ 2026-12-25 衣装を作り直し（羽根の外套・背の境の杭 5 本・白い結び布）。元の絵：ArtSource/raw/figures/heron_boss_base・shoot・walk・acts
//   足は見せない（歩く時は、中の膝が裾を押し出す動きで見せる。開発者「足が悪目立ちする」）。体の置き場所は、元の絵を高さ 130 ドットに縮めた時の位置をそのまま使う
public class HeronFigure : BrushFigure
{
    public override float ShadowWidth => 62f;
    public override bool HasDeathAct => true;
    public override bool Heavy => true;
    public override double TurnYaw => 1.1;
    protected override double Stride => 18;

    static readonly Pose Stand = new Pose { hy = 39, lean = .1, fx = 9, fy = 0, nx = -9, bx = -13, by = -23, dx = 3, dy = -20, ba = .5 };
    static readonly Pose Plant = With(Stand, p => { p.fx = 9; p.nx = -7; p.fy = 0; p.hy = 38; return p; });
    static readonly Pose Aim0 = With(Stand, p => { p.fx = 13; p.nx = -12; p.fy = 0; p.hy = 36; p.lean = -.03; p.bx = 27; p.by = -1; p.dx = 22; p.dy = -1; p.ba = 0; p.open = 1; return p; });
    static readonly Pose Full = With(Aim0, p => { p.dx = -6; p.dy = 2; p.draw = 1; p.lean = -.08; p.light = 1; return p; });
    static readonly Pose Air = With(Stand, p => { p.fx = 16; p.fy = 9; p.nx = -6; p.ny = 5; p.hy = 35; p.lean = .25; p.open = .12; p.jump = 12; p.bx = 31; p.by = 10; p.dx = -25; p.dy = 9; p.ba = .1; p.open = 1; p.lean = .16; p.head = -.1; return p; });   // 外套を広げて跳ぶ
    static readonly Pose Kneel = With(Stand, p => { p.fx = 13; p.fy = 0; p.nx = -16; p.hy = 21; p.lean = .42; p.head = .3; p.bx = 16; p.by = -18; p.dx = 4; p.dy = -20; p.ba = -.5; p.open = .25; return p; });
    static readonly Pose Hurt = With(Plant, p => { p.lean = .5; p.hx = -3; p.dx = 6; p.dy = -12; p.hy = 36; return p; });
    static readonly Pose Fallen = With(Stand, p => { p.fx = 12; p.fy = 0; p.nx = -17; p.hy = 21; p.lean = .35; p.head = .35; p.bx = 14; p.by = -18; p.dx = 5; p.dy = -13; p.ba = -.4; p.open = .2; return p; });
    static readonly Pose Sky = With(Fallen, p => { p.lean = -.18; p.head = -.55; p.bx = 19; p.by = 20; p.dx = 15; p.dy = 16; p.ba = -.78; p.open = .8; return p; });
    static readonly Pose SkyFull = With(Sky, p => { p.dx = -3; p.dy = -3; p.draw = 1; p.light = .5; return p; });
    static readonly Pose Bowed = With(Fallen, p => { p.lean = .62; p.head = .75; p.bx = 12; p.by = -25; p.dx = 7; p.dy = -25; p.open = 0; p.drop = 1; p.ba = -1.45; return p; });

    static Pose With(Pose p, Func<Pose, Pose> f) => f(p);

    // 倒れる芝居（EnemyDeathEffect の LastArrow と同じ時間割：1.6 秒で弓が落ちる）
    static readonly double[] DeathTimes = { 0, .15, .42, .9, 1.42, 1.5, 1.6, 2.2 };
    static readonly Pose[] DeathPoses = { Plant, Hurt, Fallen, Sky, SkyFull, With(Sky, p => { p.dx = -6; p.dy = -6; return p; }), With(Sky, p => { p.dx = 2; p.dy = -14; p.lean = 0; p.head = -.4; return p; }), Bowed };
    static Pose Death(double t)
    {
        int i = 0;
        while (i < DeathTimes.Length - 2 && DeathTimes[i + 1] <= t) i++;
        double u = Clamp((t - DeathTimes[i]) / (DeathTimes[i + 1] - DeathTimes[i]));
        return Pose.Lerp(DeathPoses[i], DeathPoses[i + 1], u * u * (3 - 2 * u));
    }


    // 登場（3.4 秒）：霧の中でうずくまる → 首をもたげる → 沈む → 外套が一気に開いて弓が現れる（1.85 秒が決め）→ ゆっくり下ろす
    public const double EnterOpen = 1.8, EnterClimax = 1.85, EnterLength = 3.4;
    static readonly Pose Hunched = With(Stand, p => { p.hy = 27; p.lean = .5; p.head = .5; return p; });
    static readonly Pose Raised = With(Stand, p => { p.hy = 41; p.lean = -.02; p.head = -.3; return p; });
    static readonly Pose Gather = With(Stand, p => { p.hy = 31; p.lean = .34; p.head = .2; return p; });
    static readonly Pose Spread = With(Aim0, p => { p.hy = 40; p.lean = -.14; p.head = -.12; p.bx = 30; p.by = 13; p.dx = -23; p.dy = 11; p.ba = .12; p.light = 1; return p; });
    static Shot Enter(double t)
    {
        Shot o = new Shot { yaw = .61, pose = Hunched, speed = Slow };
        if (t < .8) return o;
        if (t < 1.6) { o.pose = Raised; o.speed = 6; return o; }
        if (t < EnterOpen) { o.pose = Gather; o.speed = Quick; return o; }
        if (t < 2.65) { o.pose = Spread; o.release = t < 2.1 ? 1 : 0; o.sway = t < 1.95 ? 6 : t < 2.2 ? 2 : 0; o.speed = t < 2 ? Snap : Slow; return o; }
        o.pose = Stand; o.speed = 7; return o;
    }

    static readonly Pose Touch = With(Plant, p => { p.lean = .34; p.head = .12; p.bx = 22; p.by = -14; p.dx = 4; p.dy = -20; p.ba = -.62; p.open = .34; p.hy = 34; return p; });
    static readonly Pose Sweep = With(Touch, p => { p.bx = 25; p.by = -8; p.ba = -1; p.lean = .2; return p; });

    // 弓を構えた形。q：引き、edit：崩し（反動など）
    static Pose Bow(in Pose legs, double q, double rest, Func<Pose, Pose> edit = null)
    {
        Pose b = Pose.Lerp(Aim0, Full, q); if (edit != null) b = edit(b);
        Pose p = Pose.LerpUpper(legs, Turn(b, rest), 1); p.draw = b.draw; p.light = b.light;
        return p;
    }

    // 構え直し：金茶の布を握ってうつむく → 顔を上げ、弓を大きく張る
    static readonly Pose Grip = With(Stand, p => { p.hy = 35; p.lean = .3; p.head = .42; p.bx = 17; p.by = -17; p.dx = 15; p.dy = -9; p.ba = -.55; p.open = .22; p.drop = -1; return p; });   // drop -1：布を握って引いている

    public override Shot Motion(in Input i)
    {
        Shot o = Act(i);
        if (i.awake && i.dead < 0) o.pose.light = 2;   // 2：弓の節に加えて、葉の留め具も光る
        return o;
    }
    Shot Act(in Input i)
    {
        Shot o = new Shot { yaw = .61, pose = Stand };
        if (i.dead >= 0)
        {
            o.pose = Death(i.dead); o.speed = Quick;
            if (i.dead > .9 && i.dead < 1.45 && (int)(i.dead * 10) % 2 == 0) o.pose.dx += 1;   // 腕が震える
            if (i.dead >= 1.6) o.pose.drop = i.dead >= 2 ? 2 : 1;   // 2：金茶の布も落ちた
            return o;
        }
        if (i.entering) return Enter(i.enter);
        if (i.grip >= 0)
        {
            if (i.grip < 1) { o.pose = Grip; o.speed = Normal; if (i.grip > .3 && (int)(i.grip * 16) % 2 == 0) o.pose.dy += 1; }   // 握った手が震える
            else { o.pose = Spread; o.sway = i.grip < 1.12 ? 6 : 0; o.release = i.grip < 1.2 ? 1 : 0; o.speed = Snap; }
            return o;
        }
        if (i.leap) { o.pose = Air; o.sway = 3; o.speed = Quick; return o; }
        if (i.volley)   // 矢雨：弓の先で水面をなでる → 掲げて引く（節が 1 つずつ灯る）→ 放つ
        {
            double w = i.volleyWind, q = Ease((w - .36) / .42); o.speed = Slow + 4;
            if (i.volleyFired)
            {
                o.pose = Bow(Plant, 0, -1.2, p => { p.dx = -10; p.dy = 6; return p; });
                o.release = i.sinceVolley < .42 ? 1 : 0; o.sway = i.sinceVolley < .1 ? 5 : 0; o.speed = i.sinceVolley < .15 ? Snap : Slow;
            }
            else if (w < .16) o.pose = Touch;
            else if (w < .28) { o.pose = Sweep; o.sway = -2; }
            else if (w < .36) { o.pose = Pose.Lerp(Sweep, Bow(Plant, 0, -1.2), .6); o.sway = -4; }
            else { o.pose = Bow(Plant, q, -1.2); o.sway = w < .46 ? -2 : 0; }
            return o;
        }

        Pose legs = i.kneel ? Kneel : Plant; double u = -1;
        if (!i.kneel && i.walking) { legs = Stand; u = Feet(i.distance, 6, 17, ref legs); legs.hy = 37 + Math.Cos((u - .4) * 2 * Math.PI) * 1.2; legs.lean = .12 - Math.Cos((u - .4) * 2 * Math.PI) * .04; legs.head = -.1 * Math.Sin(u * Math.PI * 2); o.speed = Quick; }
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw;
            double r = i.sinceRelease, a = i.sinceAim;
            // 放つのは一気に、戻りはゆっくり。構えは沈んでから開く
            if (r < .12) { o.pose = Bow(legs, 0, rest, p => { p.dx = -15; p.dy = 4; p.lean = -.24; p.ba = -.34; p.head = -.1; return p; }); o.release = 1; o.sway = 5; o.speed = Snap; }
            else if (r < .32) { o.pose = Bow(legs, 0, rest, p => { p.dx = -13; p.dy = -3; p.lean = -.1; p.ba = .2; return p; }); if (!i.kneel) o.pose.hy -= 1; o.release = 1; o.sway = 3; o.speed = Slow + 5; }
            else if (r < .55) { o.pose = Bow(legs, 0, rest, p => { p.dx = -9; p.dy = -9; p.ba = .08; return p; }); o.release = .3; o.speed = Slow; }
            else if (!i.kneel && a < .1) { o.pose = With(Stand, p => { p.hy = 34; p.lean = .24; p.head = -.1; return p; }); o.yaw = .61; o.speed = Quick; }
            else if (i.pull > .01) { o.pose = Bow(legs, Ease(i.pull * 1.3), rest); o.sway = a < .4 ? -3 : 0; o.speed = Normal + 4; }   // 早めに引き切って止まる
            else { o.pose = Bow(legs, 0, rest, p => { p.dx = -7; p.dy = -11; return p; }); o.speed = Slow; }
            return o;
        }
        if (i.kneel) { o.pose = Kneel; o.speed = Quick; return o; }
        double d = i.sinceLower;
        if (d < .4 && u < 0) { o.pose = With(Stand, p => { p.hy = d < .2 ? 36 : 39; p.lean = d < .2 ? .18 : .1; return p; }); o.sway = d < .2 ? 3 : 0; o.speed = Slow + 2; return o; }   // 弓をゆっくり下ろす
        if (u >= 0) { o.pose = legs; o.sway = Math.Sin(i.distance / Stride * Math.PI) * 1.5; return o; }
        double idle = i.idle % 5.2;   // 立っている時は止まる。時々、首だけ動く
        if (idle > 3 && idle < 3.5) o.pose.head = -.16;
        o.speed = Slow;
        return o;
    }

    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;

    static readonly Rgb[] White = Ramp(0x4e3a36, 0x8d6f62, 0xc09c88, 0xe2c4ac, 0xf6e4cc), Slate = Ramp(0x211c20, 0x3b3539, 0x565157, 0x77727a, 0x9c979c),
        Dusk = Ramp(0x181315, 0x2c2527, 0x40373a, 0x574c4f, 0x74686a), Reed = Ramp(0x1f1615, 0x3a2a25, 0x59423a, 0x7d6051, 0xa5846c),
        Wood = Ramp(0x2a1c18, 0x4c372b, 0x71563f, 0x987a58, 0xc6a67c), Branch = Ramp(0x5a4236, 0x957a62, 0xc4a88a, 0xe4ccae, 0xf8ead2),
        Aged = Ramp(0x453628, 0x7a6450, 0xa48c70, 0xc2aa8a, 0xd8c4a4), OldWood = Ramp(0x2a2420, 0x504840, 0x766c60, 0x988e80, 0xb8ae9e), NewWood = Ramp(0x4a2e1c, 0x7c5434, 0xa97c50, 0xcfa271, 0xecc896),
        Gold = Ramp(0x5c3414, 0x8e5520, 0xbb772c, 0xd8963e, 0xecb45c), Leaf = Ramp(0x2a3418, 0x4a5a28, 0x6b7d38, 0x8c9c4c, 0xb4c074),
        Void = Ramp(0x0c0a0d, 0x171317, 0x241d20, 0x33292a, 0x44383a), Skin = Ramp(0x5c4032, 0x94705a, 0xc49c80, 0xe2bfa0, 0xf4dcc0);
    static readonly double[] Nodes = { -.8, -.52, -.25, .2, .48, .72, .92 };

    // ─── 体の置き場所（x：体の真ん中から右が正、y：地面から上。立っている時の絵の位置）を、今の姿勢の絵の上の点へ ───
    double tall, leanK, shiftX, up, swing;
    P T(double x, double y)
    {
        double low = Clamp(1 - y / 82), Y = y < 82 ? y * tall : 82 * tall + y - 82;
        x = x * (1 + (1 - tall) * .35 * low) - swing * 1.5 * low - leanK * Math.Max(0, Y - 14) - shiftX;
        return new P(CenterX + x, GroundY - Y - up);
    }
    static P Off(P a, double x, double y) => new P(a.x + x, a.y - y);

    // 羽根の列：S(u, v) の面（v は上から下）に、下の列から重ねる
    void Plumage(Func<double, double, P> S, int rows, int cols, double len, double wide, double white, double tone, double seed, double blow)
    {
        for (int r = rows - 1; r >= 0; r--)
        {
            double v = r / (double)rows;
            for (int c = cols - 1; c >= 0; c--)
            {
                double h = Hash(r * 7 + c, seed), u = (c + ((r & 1) == 0 ? .25 : .7)) / cols + (h - .5) * .25 / cols;
                P a = S(u, v), b = S(u, v + .12); double k = Hash(c * 5 + r, seed + 9);
                double t = tone - v * .7 + (k - .5) * .9;
                Rgb[] ramp = v < white + (h - .5) * .08 ? White : v > .62 + (k - .5) * .2 ? Dusk : Slate;
                if (ramp == White) t = 2.6 + (k - .5) * .7;
                Feather(a, b.x - a.x + blow, b.y - a.y, len * (.85 + h * .35) * (1 + v * .15), wide * (.9 + k * .25), ramp, t, r * 31 + c + seed);
            }
        }
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); double release = shot.release, cy = Math.Cos(Yaw), sy = Math.Sin(Yaw);
        tall = Clamp((p.hy + 26 * Math.Cos(p.lean)) / 65, .5, 1.05); leanK = Math.Sin(p.lean - .1) * .85; shiftX = p.hx; up = p.jump; swing = sway;
        bool hold = p.open > .15, air = p.jump > 3; double wing = Clamp((p.open - .3) / .6), blow = release * Math.Max(0, sway) * .8 + (air ? 3 : 0);
        P Vec(double f, double h) => new P(-f * cy, h * Tall - f * sy * Depth);          // 弓と腕の向き（横向きの長さ → 絵の上の長さ）
        P sho = T(-7, 82);
        double far = 1.12 + wing * .75;
        P handB = Off(sho, Vec(p.bx * far, p.by * far).x + 2, Vec(p.bx * far, p.by * far).y), handD = Off(T(0, 82), Vec(p.dx * 1.05, p.dy).x + 2, Vec(p.dx * 1.05, p.dy).y);

        Muzzle = !hold ? Off(sho, -10, -6) : Off(handB, Vec(Math.Cos(p.ba) * 13, -Math.Sin(p.ba) * 13).x, Vec(Math.Cos(p.ba) * 13, -Math.Sin(p.ba) * 13).y);

        // 背の弓・境の杭
        if (!hold && p.drop < .02) { keep = true; BackBow(p.light); keep = false; }
        // 背の杭：歴代の長が立てた境の杭。4 本は先代たちの物で、右ほど古い（苔・ひび・折れた先）。中央の 1 本だけ、新しい自分の杭
        double[] ages = { .3, 1, .5, .75, 0 };
        double[,] st = { { -7, 121, 2.5 }, { 25, 118, 2.9 }, { 0, 130, 2.9 }, { 17, 128, 3.1 }, { 8, 136, 3.5 } };
        for (int i = 0; i < 5; i++)
        {
            double x = st[i, 0], y = st[i, 1], r = st[i, 2]; P tip = T(x, y), foot = T(4 + (x - 5) * .8, 74);
            double age = ages[i]; Rgb[] cloth = age > .6 ? Aged : White;
            Stake(foot, tip, r, age == 0 ? NewWood : age > .4 ? OldWood : Wood, i * 13 + 2, age);
            P At2(double d) { double L = Math.Sqrt(Math.Pow(foot.x - tip.x, 2) + Math.Pow(foot.y - tip.y, 2)); return Lerp(tip, foot, d / L); }
            double tie = age > .4 ? 15 + age * 3 : r * 2.8 + 2;   // 布を結ぶ高さ
            keep = true;
            for (int k = 0; k < 3; k++) { P q = At2(tie + k * 1.4); Strand(Off(q, -r - .3, -.5), Off(q, r + .3, .7), 0, .7, .7, cloth, k == 2 ? 1 : 2.6 - (k & 1)); }
            P kn = At2(tie + 3);
            knots = 7; if (i != 0 && i != 2) Strip(cloth, 1.1, 2.7, i + 40, Off(kn, r * .7, 0), Off(kn, r * .7 + 1 + blow * .5, -8), Off(kn, r - sway * .3 + blow, -13 - i * 1.5));
            keep = false; knots = 0;
            for (int k = 0; k < age * 16; k++)   // 苔：左の面と、折れた先のまわり
            {
                double h = Hash(k, i + 70); P m = At2((age > .4 ? (age - .3) * 9 + 3 : r * 3 + 8) + h * h * 26); int mx = Round(m.x - r + 1 + Hash(k, i + 80) * r * 1.3), my = Round(m.y);
                if (mx > 0 && my > 0 && Pixels[((H - 1 - my) * W + mx) * 4 + 3] != 0 && Keep[(H - 1 - my) * W + mx] == 0) Put(mx, my, Leaf[k % 3]);
            }
        }
        for (int i = 0; i < 3; i++) Strand(T(-4, 101 - i * 4), T(21, 94 - i * 3), 2, .7, .7, Reed, 3, true);

        // 足は見せない。中の膝が裾を交互に押し出し、上げた足の分だけ裾が持ち上がる（v：上から下、u：左から右。奥の足は左、手前の足は右寄り）
        P Knee(double u, double v)
        {
            double g = Clamp((v - .3) / .7); g *= g * (3 - 2 * g);
            double a = Math.Exp(-Math.Pow((u - .22) / .24, 2)), b = Math.Exp(-Math.Pow((u - .72) / .24, 2));
            return new P(-(a * p.fx + b * p.nx) * .62 * g, (a * p.fy + b * p.ny) * .34 * g, (a * p.fx + b * p.nx) * .09 * g);
        }

        // 体の下地 → 葦 → 羽根
        P[] edgeL = { T(-12, 88), T(-24, 62), T(-28, 32), T(-31, 1) }, edgeR = { T(16, 90), T(27, 66), T(31, 42), T(36, 17), T(50 - wing * 6, 2) };
        double flap = air ? 14 : 0;
        if (air) { edgeR[4] = Off(T(48, 0), 8, -8); edgeR[3] = T(52, 24); edgeR[2] = T(48, 48); edgeR[1] = T(36, 72); edgeL[2] = T(-38, 36); edgeL[3] = T(-42, 14); }
        Area(Void, (x, y) => 1, T(-10, 90), T(-22, 62), T(-26, 32), T(-27, 6 + flap), T(0, 6 + flap), T(28, 6 + flap), T(33, 17), T(29, 42), T(25, 66), T(15, 90));
        double hem = air ? .86 : 1;
        P Front(double u, double v) { P k = Knee(u, v); return Off(Flat(u, v), k.x, k.y); }
        P Flat(double u, double v) => Lerp(Along(v * hem, T(-12, 84), T(-19, 56), T(-25, 28), T(-29, 0)), Along(v * hem, T(4, 84), T(7, 56), T(13, 28), T(23, 0)), u);
        for (int layer = 0; layer < 3; layer++)
            for (int i = 0; i < 17; i++)
            {
                double h = Hash(i, layer + 11), u = (i + h * .8) / 17, v0 = .02 + layer * .02 + h * .5, v1 = Math.Min(1.02, v0 + .35 + Hash(i, layer + 21) * .4);
                if (layer == 0) { v0 = .3; v1 = 1.03 - Hash(i, 44) * .07; }
                Strand(Front(u, v0), Front(u + (h - .5) * .05, v1), (h - .5) * 2, 1.1, .7, Reed, (layer == 0 ? 1.2 : 1.6 + Hash(i, layer + 31) * 1.7 - v1 * .7) + Knee(u, (v0 + v1) / 2).z * 1.6);   // 押し出された所は明るい
            }
        for (int i = 0; i < 5; i++) { double v = .32 + i * .13; Strand(Front(.12 + i % 2 * .3, v + .06), Front(.5 + i % 3 * .16, v - .03), -1.5, .6, .6, Reed, 3.2); }   // からんだ小枝
        P Left(double u, double v) => Lerp(Along(v, edgeL), Along(v, T(-10, 88), T(-17, 62), T(-20, 32), T(-22, 4)), 1 - u);
        Plumage((u, v) => { P k = Knee(0, v); return Off(Left(1 - u, v), k.x, k.y * .6); }, 7, 2, 18, 3.6, .2, 2.6, 3, -3);
        P Right(double u, double v) => Lerp(Along(v, T(-4, 88), T(1, 64), T(7, 40), T(12, 18), T(18, 3)), Along(v, edgeR), Math.Min(1, u));
        Plumage((u, v) => { P a = Right(u * .92, v), k = Knee(1, v); double n = Clamp(1 - u * 1.6); return new P(a.x + v * u * 6 + k.x * n, a.y - k.y * n); }, 7, 5, 22, 4.3, .17, 2.7, 5, 6.5 + blow * .6);
        for (int i = 0; i < 9; i++) { double u = i / 9.0 * .8; if (air) break; P a = Front(u, .84 + Hash(i, 60) * .06); Strand(a, Front(u + .01, .97 + Hash(i, 61) * .05), 0, 1, .6, Reed, 1.4 + Hash(i, 62)); }

        // 弓を持つ腕に掛かった外套（翼）
        if (hold)
        {
            double w = Math.Max(.35, wing); P end = Off(handB, 5, -3), low = new P(Mix(T(-26, 30).x, handB.x + 2, .3 + w * .5) - p.draw * 7, Math.Min(GroundY - 12 - up, handB.y + 30 + w * 40)), inn = T(-1, 22);
            P Wing(double u, double v) { P a = Off(Lerp(sho, end, u), 0, -Math.Sin(u * Math.PI) * 2), b = Lerp(inn, low, u); return new P(Mix(a.x, b.x, v) + Math.Sin(v * 2.6) * u * 2, Mix(a.y, b.y, v * (1 - u * .12))); }
            Area(Void, (x, y) => 1, sho, Wing(.5, .02), Wing(.95, .04), Wing(.95, .85), Wing(.5, .9), Wing(.05, .8));
            Plumage(Wing, 6, 5, 23, 4.2, .19, 2.9, 77, -3 * w + blow * .4);
        }

        // 肩の白い羽根と、垂れる結び布
        P Cape(double u, double v) => Off(Along(u, T(-13, 86), T(-4, 88), T(8, 89), T(19, 87)), (u - .32) * 42 * v, -v * 17);
        Plumage(Cape, 3, 6, 15, 3, 2, 3, 15, blow * .5);
        keep = true;
        double hang = Math.Round(sway * .8);
        void Cloth(Rgb[] ramp, double x, double y, double len, double wide, double out_, double seed, double tone = 2.9) =>
            Strip(ramp, wide, tone, seed, T(x, y), Off(T(x, y), out_ * .5 + blow * .6 - hang * .3, -len * .5), Off(T(x, y), out_ + blow * 1.6 - hang, -len + blow * .8));
        knots = 12;   // 1 人追い返すごとに 1 つ結ぶ。古い布ほど黄ばむ
        if (!hold) Cloth(Aged, -20, 72, 24, 1.5, -5, 1, 2.6);
        Cloth(Aged, 22, 78, 22, 1.7, 7, 3, 2.6); Cloth(White, 13, 82, 30, 1.9, 6, 2); Cloth(Aged, 8, 50, 19, 1.5, 10, 4, 2.5);
        Cloth(Aged, -10, 78, 22, 1.7, -4, 5, 2.4); Cloth(White, -8, 78, 40, 2, -1, 6, 2.6); Cloth(White, -7, 80, 28, 2.2, -1.5, 7, 3.1);
        Loose = T(-4, 80); knots = 0; torn = false; if (p.drop < 1.5 && p.drop > -.5) Cloth(Gold, -4, 80, 33, 1.9, 2, 8, 2.8); torn = true;   // ただ 1 人通した人の布。結び目が無く、裂けていない
        keep = false;

        // 弦を引く腕の袖
        if (hold)
        {
            P back = Off(sho, 25 + wing * 9 + p.draw * 6, wing * 3 + p.draw * 2), end = Off(handD, 4, 0);
            P Sleeve(double u, double v) { P a = Off(Lerp(back, end, u), 0, Math.Sin(u * Math.PI) * 2); return Off(a, (1 - u) * 14 * v + 2 * v, -v * (17 + wing * 22 + p.draw * 12) * (1.1 - u * .6)); }
            Plumage(Sleeve, 3, 5, 20, 3.8, .3, 2.9, 33, 1 + blow * .5);
        }

        // 襟：首から胸の留め具へ集まる布
        P neck = T(-6, 97), chest = T(-11, 84);
        Area(Reed, (x, y) => 1 + Hash(x - y, 3), Off(neck, -5, 4), Off(neck, 6, 4), T(14, 89), T(5, 84), T(-10, 81), T(-17, 85));
        for (int i = 0; i < 8; i++) Strand(Off(chest, i * .8, 1), Lerp(Off(neck, 5, 3), T(15, 88), i / 7.0), 3 - i * .35, 1.2, 1.2, Reed, i % 2 == 0 ? 2.4 : 1.4);
        for (int i = 0; i < 3; i++) Strand(Off(neck, -5 - i * 2, 1 - i * 4), Off(chest, -1, 2 - i), -1.5, 1.2, 1, Reed, i % 2 == 0 ? 2.5 : 1.5);
        Strand(Off(chest, 2, 2), T(9, 86), 1, 1, 1, White, 2, true);
        Hood(p, sway);
        keep = true;   // 葉の留め具
        P cl = Off(chest, 0, 1);
        Area(Leaf, (x, y) => Math.Abs(x + .5 - cl.x) < .6 ? .6 : x < cl.x ? 3 - ((y - x) % 3 == 0 ? 1 : 0) : 2 - ((y + x) % 3 == 0 ? 1 : 0), Off(cl, 0, 2.6), Off(cl, -2, 4.4), Off(cl, -4.2, 3), Off(cl, -4, 0), Off(cl, 0, -5), Off(cl, 4, 0), Off(cl, 4.2, 3), Off(cl, 2, 4.4));
        if (p.light > 1.5)   // 構え直した後：葉脈が光る
        {
            int lx = Round(cl.x), ly = Round(cl.y); Rgb core = new Rgb(232, 252, 250), rim = new Rgb(128, 196, 206);
            for (int k = -3; k <= 4; k++) Put(lx, ly + k, k > -2 && k < 3 ? core : rim);
            foreach (int k in new[] { -1, 1 }) { Put(lx + k, ly, core); Put(lx + k * 2, ly - 1, rim); Put(lx + k * 3, ly - 2, rim); Put(lx + k, ly + 2, rim); }
        }
        keep = false;

        if (hold)
        {
            void Wrist(P h, P from)
            {
                double dx = from.x - h.x, dy = from.y - h.y, d = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)); dx /= d; dy /= d;
                for (int k = 5; k >= 0; k--) { P q = new P(h.x + dx * (2 + k * 1.3), h.y + dy * (2 + k * 1.3)); double r = 1.9 + k * .12; Strand(new P(q.x - dy * r, q.y + dx * r), new P(q.x + dy * r, q.y - dx * r), 0, .7, .7, Skin, k % 2 == 0 ? 2 : 1); }
            }
            void Hand(P h) { Area(Skin, (x, y) => 2.8 - (x + .5 - h.x) * .5 - ((y & 1) == 0 ? .7 : 0), Off(h, -2.4, 1.6), Off(h, 1, 2.4), Off(h, 2.6, .6), Off(h, 2, -2.2), Off(h, -1.8, -2.2)); }
            Wrist(handB, Off(sho, 0, -4));
            keep = true; DrawBow(p, handB, handD, Vec); keep = false; Hand(handB);
            if (p.drop < .02) { Wrist(handD, Off(sho, 24, 2)); Hand(handD); if (release > .3) for (int k = -1; k < 2; k++) Strand(handD, Off(handD, 3.5, 1.5 + k * 1.8), 0, .6, .5, Skin, 3); }
        }
        if (p.drop < -.5)   // 金茶の布を握る：結び目から手までぴんと張り、握った先が垂れる
        {
            keep = true; torn = false; knots = 0;
            Strip(Gold, 2, 3, 8, Loose, Lerp(Loose, handD, .5), handD);
            Strip(Gold, 2.2, 2.6, 9, handD, Off(handD, 1, -8), Off(handD, 3 - sway * .3, -17));
            torn = true;
            Area(Skin, (x, y) => (y & 1) == 0 ? 3 : 1.6, Off(handD, -3.4, 2), Off(handD, 1, 3.2), Off(handD, 3.4, 1), Off(handD, 3, -2.8), Off(handD, -2.4, -3));
            keep = false;
        }
        Outline();
    }

    // 白樺の皮の頭巾（長い庇がくちばしに見える）・影の中の顔・黒い結び紐
    void Hood(in Pose p, double sway)
    {
        double a = (p.lean - .1) * .6 + p.head, c = Math.Cos(a), s = Math.Sin(a); P o = T(-8, 100);
        P Q(double x, double y) => Off(o, x * c - y * s, x * s + y * c);
        for (int i = 0; i < 4; i++) Strand(Q(3, 5 - i), Q(17 + i * 1.5, 1 - i * 3.5 - sway * .5), -6 + i * .7, .7, .5, Void, 2.4);
        Area(Reed, (x, y) => ((x + y) % 3 == 0 ? 1 : 2) + (x > o.x + 4 ? -.6 : 0), Q(-4, 4), Q(3, 7), Q(7, 3), Q(8, -5), Q(5, -11), Q(-3, -12));
        Area(Void, (x, y) => 0, Q(-6, 1), Q(1, 2), Q(3, -4), Q(1, -12), Q(-3, -13), Q(-4.5, -6));
        Strand(Q(3, -1), Q(-1, -12), -1, 1, .9, Reed, 3);
        P tip = Q(-21, -5);
        Area(Branch, (x, y) => { double lx = (x + .5 - o.x) * c - (y + .5 - o.y) * s, ly = -(x + .5 - o.x) * s - (y + .5 - o.y) * c; double v = 1.9 + ly * .34 + (lx < -7 ? .9 + (lx + 21) * -.02 : 0) - Math.Max(0, lx - 1) * .35; return Hash(Math.Floor(lx / 2 + ly * 1.3), 8) > .8 ? v - .9 : v; },
            tip, Q(-9, 3.4), Q(-6, 6.6), Q(-1, 8.6), Q(4, 7.6), Q(7, 4), Q(6.4, 0), Q(4, .4), Q(2.5, -2.4), Q(.6, .2), Q(-2, -.6), Q(-6, -.8), Q(-12, -2.6));
        Strand(tip, Q(-7, -.7), 0, .5, .6, Branch, .4);
        Strand(Q(-8, 3.2), Q(-5.5, 0), .6, .5, .5, Branch, .6); Strand(Q(1, 8), Q(2.6, 4), .8, .5, .5, Branch, .8);
        Area(Skin, (x, y) => (x + y) % 3 == 0 ? 1.4 : 2.4, Q(4, 2.4), Q(11, 5), Q(6, -.6));   // 長い耳
        Eye = Q(-3.4, -3.6); Eye2 = Q(-.4, -3.4);
    }

    static readonly double[,] Buds = { { -.9, 1, 4 }, { -.62, -1, 4 }, { -.4, -1, 3 }, { .34, -1, 4 }, { .6, 1, 4 }, { .8, -1, 4 }, { .94, 1, 4 } };
    // 白く乾いた 1 本の枝（星穿ちの長弓）。節・芽・縄の巻き
    void Limbs(Func<double, P> B, double pull)
    {
        P q = B(-1);
        for (int i = -23; i <= 24; i++)
        {
            double s = i / 24.0, r = 2.3 - Math.Abs(s) * 1.35 + (Hash(i / 5, 90) - .5) * .5; P n = B(s);
            Strand(q, n, 0, r, r, Branch, 3 + (Hash(i, 91) > .75 ? -1 : 0)); q = n;
        }
        for (int i = 0; i < Buds.GetLength(0); i++)
        {
            P a = B(Buds[i, 0]), b = B(Buds[i, 0] + .06); double dx = b.x - a.x, dy = b.y - a.y, d = Math.Max(.1, Math.Sqrt(dx * dx + dy * dy)), k = Buds[i, 1] * Buds[i, 2];
            P e = new P(a.x - dy / d * k + dx / d * 1.6, a.y + dx / d * k + dy / d * 1.6); Strand(a, e, 0, .6, .6, Branch, 1.6); Strand(e, Off(e, .4, 1.4), 0, 1, .8, Wood, 3);
        }
        foreach (double s in new[] { -.55, -.12, .12, .5 })
            for (int k = 0; k < 3; k++) { P a = B(s + k * .035), b = B(s + k * .035 + .03); double dx = b.x - a.x, dy = b.y - a.y, d = Math.Max(.1, Math.Sqrt(dx * dx + dy * dy)); Strand(new P(a.x - dy / d * 2.4, a.y + dx / d * 2.4), new P(a.x + dy / d * 2.4, a.y - dx / d * 2.4), 0, .6, .6, Wood, k == 1 ? 3 : 1.6); }
    }
    void BackBow(double light)
    {
        P B(double s) => Along((s + 1) / 2, T(22, 62), T(28, 84), T(33, 102), T(31, 119), T(20, 134));
        Limbs(B, 0);
        if (light > 1) Lights(B, light);
    }
    // 弓の節の光（light × 7 個まで、下から順に）
    void Lights(Func<double, P> B, double light)
    {
        for (int i = 0; i < Nodes.Length; i++)
        {
            if (light * 7 <= i + .5) continue;
            P s = B(Nodes[i]); int x = Round(s.x), y = Round(s.y); Rgb rim = new Rgb(128, 196, 206);
            Put(x, y, new Rgb(232, 252, 250)); Put(x + 1, y, rim); Put(x - 1, y, rim); Put(x, y + 1, rim); Put(x, y - 1, rim);
        }
    }

    void DrawBow(in Pose p, P handB, P handD, Func<double, double, P> vec)
    {
        if (p.drop > .02) return;   // 落ちる弓は、ゲームの武器の絵が受け持つ
        double ca = Math.Cos(p.ba), sa = Math.Sin(p.ba), pull = p.draw;
        P Bp(double s) { double n = -(s * s) * (10 + pull * 8) + 1.5 * Math.Sin(s * 7), l = s * (45 - pull * 3); P v = vec(sa * l + ca * n, ca * l - sa * n); return Off(handB, v.x, v.y); }
        P t0 = Bp(1), t1 = Bp(-1); bool grip = p.draw > .03;
        P mid = grip ? handD : Lerp(t0, t1, .5);
        Strand(t0, mid, 0, .5, .5, Branch, 1); Strand(mid, t1, 0, .5, .5, Branch, 1);
        Limbs(Bp, pull);
        Lights(Bp, p.light);
        if (p.draw > .15)
        {
            P f = vec(ca * 11, -sa * 11), e = Off(handB, f.x, f.y);
            Strand(handD, e, 0, .6, .6, Ramp(0x4a8a96, 0x7cc0ca, 0xa8e2e6, 0xd6f6f6, 0xffffff), 2); Strand(e, Off(e, f.x * .3, f.y * .3), 0, 1.6, .6, Ramp(0x4a8a96, 0x7cc0ca, 0xa8e2e6, 0xd6f6f6, 0xffffff), 3);
        }
    }
}
