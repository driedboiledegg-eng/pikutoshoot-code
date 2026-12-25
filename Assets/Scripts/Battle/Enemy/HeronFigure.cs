using System;

// ★ 2026-12-24 浅瀬の弓長「イスカ」（2 章 4 面のボス）。鷺に見える見張りの長。衣装・動きは docs/WORLD_DECISIONS.md
//   見本：ArtSource/work/world_c2_4/gif/（yumiosa_costume・yumiosa_tempo_bow・yumiosa_tempo_walk）
public class HeronFigure : CodeFigure
{
    public override float ShadowWidth => 40f;
    public override bool HasDeathAct => true;
    public override bool Heavy => true;
    protected override double Stride => 16;

    static readonly Pose Stand = new Pose { hy = 39, lean = .1, fx = 3, fy = 15, bx = -13, by = -23, dx = 3, dy = -20, ba = .5 };
    static readonly Pose Plant = With(Stand, p => { p.fx = 9; p.nx = -7; p.fy = 0; p.hy = 38; return p; });
    static readonly Pose Aim0 = With(Stand, p => { p.fx = 13; p.nx = -12; p.fy = 0; p.hy = 36; p.lean = -.03; p.bx = 27; p.by = -1; p.dx = 22; p.dy = -1; p.ba = 0; p.open = 1; return p; });
    static readonly Pose Full = With(Aim0, p => { p.dx = -6; p.dy = 2; p.draw = 1; p.lean = -.08; p.light = 1; return p; });
    static readonly Pose Air = With(Stand, p => { p.fx = 16; p.fy = 9; p.nx = -6; p.ny = 5; p.hy = 35; p.lean = .25; p.open = .9; p.bx = 14; p.by = -14; p.dx = -14; p.dy = -12; p.ba = -.6; return p; });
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


    static readonly Pose Touch = With(Plant, p => { p.lean = .34; p.head = .12; p.bx = 22; p.by = -14; p.dx = 4; p.dy = -20; p.ba = -.62; p.open = .34; p.hy = 34; return p; });
    static readonly Pose Sweep = With(Touch, p => { p.bx = 25; p.by = -8; p.ba = -1; p.lean = .2; return p; });

    // 弓を構えた形。q：引き、edit：崩し（反動など）
    static Pose Bow(in Pose legs, double q, double rest, Func<Pose, Pose> edit = null)
    {
        Pose b = Pose.Lerp(Aim0, Full, q); if (edit != null) b = edit(b);
        Pose p = Pose.LerpUpper(legs, Turn(b, rest), 1); p.draw = b.draw; p.light = b.light;
        return p;
    }

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { yaw = .61, pose = Stand };
        if (i.dead >= 0)
        {
            o.pose = Death(Math.Floor(i.dead * 10) / 10);
            if (i.dead > .9 && i.dead < 1.45 && (int)(i.dead * 10) % 2 == 0) o.pose.dx += 1;   // 腕が震える
            if (i.dead >= 1.6) o.pose.drop = 1;
            return o;
        }
        if (i.leap) { o.pose = Air; o.sway = 3; return o; }
        if (i.volley)   // 矢雨：弓の先で水面をなでる → 掲げて引く（節が 1 つずつ灯る）→ 放つ
        {
            double w = i.volleyWind, q = Step((w - .36) / .5);
            if (i.volleyFired)
            {
                o.pose = Bow(Plant, 0, -1.2, p => { p.dx = -10; p.dy = 6; return p; });
                o.release = i.sinceVolley < .42 ? 1 : 0; o.sway = i.sinceVolley < .1 ? 5 : i.sinceVolley < .22 ? 2 : 0;
            }
            else if (w < .16) o.pose = Touch;
            else if (w < .28) { o.pose = Sweep; o.sway = -2; }
            else if (w < .36) { o.pose = Pose.Lerp(Sweep, Bow(Plant, 0, -1.2), .6); o.sway = -4; }
            else { o.pose = Bow(Plant, q, -1.2); o.sway = w < .46 ? -2 : 0; }
            return o;
        }

        Pose legs = i.kneel ? Kneel : Plant; double u = -1;
        if (!i.kneel && i.walking) { legs = Stand; u = Feet(i.distance, 6, 17, ref legs); legs.hy = u < .62 ? 38 : 36; legs.lean = u < .62 ? .08 : .16; legs.head = u > .3 && u < .5 ? -.12 : 0; }
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw;
            double r = i.sinceRelease, a = i.sinceAim;
            if (r < .14) { o.pose = Bow(legs, 0, rest, p => { p.dx = -15; p.dy = 4; p.lean = -.24; p.ba = -.34; p.head = -.1; return p; }); o.release = 1; o.sway = r < .1 ? 0 : 5; }
            else if (r < .28) { o.pose = Bow(legs, 0, rest, p => { p.dx = -13; p.dy = -3; p.lean = -.1; p.ba = .3; return p; }); if (!i.kneel) o.pose.hy -= 1; o.release = 1; o.sway = r < .22 ? 5 : 3; }
            else if (r < .42) { o.pose = Bow(legs, 0, rest, p => { p.dx = -9; p.dy = -9; p.ba = .08; return p; }); o.release = .6; o.sway = -3; }
            else if (!i.kneel && a < .1) { o.pose = With(Stand, p => { p.hy = 34; p.lean = .24; p.head = -.1; p.fy = 6; p.fx = 6; return p; }); o.yaw = .61; }
            else if (!i.kneel && a < .18) { o.pose = Pose.Lerp(legs, Bow(legs, 0, rest), .55); o.pose.hy = 36; o.sway = 1.5; }
            else if (a < .28 && i.pull < .5) { o.pose = Bow(legs, 0, rest, p => { p.lean = -.14; p.ba = -.16; return p; }); o.sway = -4; }
            else if (i.pull > .01) { double q = Step(i.pull * 1.35); o.pose = Bow(legs, q, rest); o.sway = a < .42 ? -2 : 0; }   // 早めに引き切って止まる
            else o.pose = Bow(legs, 0, rest, p => { p.dx = -7; p.dy = -11; return p; });
            return o;
        }
        if (i.kneel) { o.pose = Kneel; return o; }
        double d = i.sinceLower;
        if (d < .1) { o.pose = Pose.Lerp(Plant, Bow(Plant, 0, 0), .5); o.pose.hy = 36; o.pose.lean = .16; o.yaw = .75; o.sway = 2; return o; }
        if (d < .34) { o.pose = With(Stand, p => { p.hy = d < .22 ? 36 : 39; p.lean = d < .22 ? .2 : .06; return p; }); o.sway = d < .2 ? 3 : -3; return o; }
        if (u >= 0) { o.pose = legs; o.sway = u < .24 ? -1 : u < .34 ? 1 : u < .72 ? 0 : -2; return o; }
        double idle = i.idle % 5.2;   // 立っている時は止まる。時々、首だけ動く
        if (idle > 3 && idle < 3.5) o.pose.head = -.16;
        o.sway = d < .5 ? -1 : 0;
        return o;
    }

    double wetY = 9999;
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)   // 縦に長い葦。裾は水を吸って暗い
    {
        int th = (int)Math.Floor((lx + Math.Floor(ly / 5)) / 3);
        double k = Hash(th, Math.Floor((ly + th * 7) / 19)), l = k > .8 ? 1.3 : k < .28 ? .74 : 1;
        if (fromLeft < 3) l *= 1.25; else if (toRight < 5) l *= .7;
        if (y > wetY + Hash(th, 3) * 4) l *= .66;
        return l;
    }

    static readonly Rgb Bark = new Rgb(186, 184, 164), Grip = new Rgb(122, 96, 66), Plume = new Rgb(206, 206, 190);
    static readonly double[] Nodes = { -.8, -.52, -.25, .2, .48, .72, .92 };

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); double release = shot.release;
        P hip = new P(p.hx, p.hy + p.jump), sh = new P(hip.x + Math.Sin(p.lean) * 26, hip.y + Math.Cos(p.lean) * 26);
        double tilt = p.lean * .6 + p.head;
        P hd = new P(sh.x + Math.Sin(tilt) * 13 + 1.5, sh.y + Math.Cos(tilt) * 13);
        P shN = new P(sh.x, sh.y, 6), shF = new P(sh.x, sh.y, -6), hipN = new P(hip.x, hip.y, 3), hipF = new P(hip.x, hip.y, -3);
        Reach(hipN, new P(p.nx, p.ny + p.jump + 1.5), 20, 20, 1, out P kneeN, out P footN); kneeN.z = 4; footN.z = 4;
        Reach(hipF, new P(p.fx, p.fy + p.jump + 1.5), 20, 20, 1, out P kneeF, out P footF); kneeF.z = -4; footF.z = -4;
        Reach(shF, new P(sh.x + p.bx, sh.y + p.by), 14.5, 14.5, -1, out P elbowB, out P handB); elbowB.z = -5; handB.z = -3 - 8 * p.open;
        Reach(shN, new P(sh.x + p.dx, sh.y + p.dy), 14.5, 14.5, -1, out P elbowD, out P handD); elbowD.z = 7; handD.z = Mix(4, 0, p.draw);
        Rgb skin = new Rgb(186, 166, 140), far = new Rgb(58, 64, 56), leg = new Rgb(96, 94, 78), legF = new Rgb(72, 74, 64);
        bool covered = p.open >= .08;
        P Toe(P t) => new P(t.x + 6, t.y - .3, t.z);

        // 奥の腕・脚
        Limb(hipF, kneeF, 3.4, 2.5, legF); Limb(kneeF, footF, 2.4, 1.6, legF); Limb(footF, Toe(footF), 1.7, 1.2, legF); Wrap(kneeF, footF, .72);
        Limb(shF, elbowB, 2.7, 2.2, far); Limb(elbowB, handB, 2.2, 1.7, far);
        bool front = p.open > .3;   // 背負っている間は体の後ろ、構えたら体の前
        if (!front) { keep = true; DrawBow(p, handB, handD); keep = false; }
        if (covered) Veil(shF, new P(handB.x, handB.y, handB.z - 3 * p.open), new Rgb(88, 96, 84), 40, 3, p.open, sway, release);

        // 手前の脚
        Limb(hipN, kneeN, 3.8, 2.7, leg); Limb(kneeN, footN, 2.6, 1.7, leg); Limb(footN, Toe(footN), 1.8, 1.3, leg); Wrap(kneeN, footN, 1);
        double nx = Math.Cos(p.lean), ny = -Math.Sin(p.lean);
        P Body(double u, double w, double z = 0) => new P(Mix(hip.x, sh.x, u) + nx * w, Mix(hip.y, sh.y, u) + ny * w, z);
        void AddBody(double u, double w, double z) { P q = Body(u, w, z); Add(q.x, q.y, q.z); }
        Limb(sh, hd, 2.8, 2.6, new Rgb(150, 152, 138));

        { P a = At(hip.x, hip.y), b = At(sh.x, sh.y); Anchor(hip, (b.x - a.x) / (b.y - a.y)); }
        // 外套（前の端は奥側、後ろの端は手前側。肩幅が見える）
        double c = 1 - p.open * .45, bl = 1 - p.open * .3, g = hip.y;
        double fr = 5 + 6 * bl;
        wetY = At(hip.x, g - 5, 3).y;
        AddBody(1.42, 2, -2); AddBody(1.2, 3, -4); AddBody(1.04, 3, -8); AddBody(.72, 4 + 2 * c, -9); AddBody(.35, fr, -8); AddBody(.02, fr, -8);
        Add(hip.x + 5 + 3 * c + sway * .4, g - 11, -6); Add(hip.x + 5 + sway * .5, g - 8, -2); Add(hip.x + 3 + sway * .6, g - 13, 1); Add(hip.x + 1 + sway * .7, g - 9, 5);
        Add(hip.x - 5 + sway * .9, g - 14, 7); Add(hip.x - 9 + sway, g - 9, 7); Add(hip.x - 15 - 5 * c + sway * 1.4, g - 14, 5); Add(hip.x - 14 - 13 * c + sway * 1.5, g - 7, 3);
        AddBody(.25, -11 - 8 * bl, 6); AddBody(.6, -8 - 5 * bl, 8); AddBody(.95, -4, 9); AddBody(1.12, -3, 7); AddBody(1.25, -3, 4); AddBody(1.42, -2, 2);
        Fill(new Rgb(112, 118, 102), Look.Cloak);
        wetY = 9999;
        void Pebble(double f, double h, double z) { P a = new P(f, h, z); Limb(a, a, 1.7, 1.7, new Rgb(146, 154, 150)); }
        Pebble(hip.x + 5 + sway * .5, g - 8, -2); Pebble(hip.x + 1 + sway * .7, g - 9, 5); Pebble(hip.x - 9 + sway, g - 9, 7); Pebble(hip.x - 14 - 13 * c + sway * 1.5, g - 7, 3);
        // 前の合わせ目（中の暗い服がのぞく）
        const double gap = 1.2;
        AddBody(1.12, 5, 0); AddBody(.7, 6 + bl * 2, -gap); AddBody(.05, fr + 2, -gap - 1.2); Add(hip.x + 6 + sway * .5, g - 8, -gap); Add(hip.x + 6 + sway * .5, g - 8, gap); AddBody(.05, fr + 2, gap + 1); AddBody(.7, 6 + bl * 2, gap);
        Fill(new Rgb(66, 62, 52), Look.Flat);
        Line(Body(1.12, 5, .5), Body(.7, 6 + bl * 2, gap + .8), new Rgb(158, 162, 142)); Line(Body(.7, 6 + bl * 2, gap + .8), Body(.05, fr + 2, gap + 2), new Rgb(150, 154, 134));
        // 上から見える肩
        AddBody(1.22, -1, -3); AddBody(1.08, 1, -8); AddBody(.98, 3, -7); AddBody(1.05, 5, 0); AddBody(.92, 1, 8); AddBody(1.05, -3, 8.5); AddBody(1.22, -3, 3);
        Fill(new Rgb(140, 145, 126), Look.Cloak);
        for (int i = 0; i < 4; i++)
        {
            P a = Body(.76 - i * .17, -3 - i * 1.4 + c * 2, 8), b = new P(a.x - 8 - i * 2 + sway * .5, a.y - 10, 7);
            Line(a, b, new Rgb(72, 78, 68)); Line(new P(a.x + 1, a.y, a.z), new P(b.x + 1, b.y, b.z), new Rgb(150, 154, 134));
        }

        Rgb plume = new Rgb(214, 214, 198), plume2 = new Rgb(168, 172, 156);
        for (int i = 0; i < 9; i++)   // 肩掛けの縁の白い羽根
        {
            double u = i / 8.0, z = Mix(-8, 9, u), w = 4.5 - Math.Abs(u - .3) * 9;
            P a = Body(1.0 - .04 * (i % 2), w, z); double len = 5 + (i % 3);
            Line(a, new P(a.x - .8 + sway * .3, a.y - len, z), i % 2 == 0 ? plume : plume2); Line(new P(a.x, a.y, z + .9), new P(a.x - .8 + sway * .3, a.y - len + 1.5, z + .9), plume2);
        }
        for (int i = 0; i < 7; i++)   // 胸に垂れる葦の穂
        {
            double z = i - 3; P a = Body(1.1, 5.5, z * .7); double len = 15 - Math.Abs(z) * 2.6 + (i % 2) * 2;
            double hang = Math.Round(sway * .25);
            Line(a, new P(a.x + 1.5 + hang, a.y - len, z * .9), i % 2 == 0 ? plume : plume2);
        }
        keep = true;
        P cl = Body(1.1, 7, 0);   // 葉の留め具（立石と同じ葉の紋）
        for (int i = -3; i <= 3; i++) { double w = (3.2 - Math.Abs(i)) * .8; Line(new P(cl.x, cl.y - i, -w), new P(cl.x, cl.y - i, w), i == 0 ? new Rgb(214, 240, 206) : new Rgb(126, 178, 128)); }
        keep = false;
        for (int i = 0; i < 4; i++)   // 腰の結び布（境の杭と同じ布）。1 本だけ色が違う
        {
            P a = Body(.36, -1 - i * 2.6, 9), b = new P(a.x - 2 + sway * (.6 + i * .15), a.y - 13 - (i * 5 % 7), 9); bool prince = i == 2;
            keep = prince; Rgb cloth = prince ? new Rgb(206, 164, 84) : new Rgb(196, 192, 166);
            Line(a, b, cloth); Line(new P(a.x - .9, a.y, 9), new P(b.x - .9, b.y + 2, 9), cloth.Mul(.74)); Limb(a, a, 1.5, 1.5, cloth); keep = false;
        }

        // 弓は体の手前（前にあるので）。持つ手はその上
        if (front) { keep = true; DrawBow(p, handB, handD); keep = false; }
        if (release > .3 && front) { Limb(new P(Mix(elbowB.x, handB.x, .45), Mix(elbowB.y, handB.y, .45), handB.z), new P(Mix(elbowB.x, handB.x, .85), Mix(elbowB.y, handB.y, .85), handB.z), 2.7, 2.3, new Rgb(158, 142, 110)); Limb(handB, handB, 2, 2, skin); }

        // 頭巾
        double hc = Math.Cos(tilt), hs = Math.Sin(tilt);
        P Q(double f, double u, double z = 0) { double k = f > 7 ? 1 : .8; u *= .8; f *= k; z *= .74; return new P(hd.x + f * hc + u * hs, hd.y - f * hs + u * hc, z); }
        void AddQ(double f, double u, double z = 0) { P q = Q(f, u, z); Add(q.x, q.y, q.z); }
        Rgb crest = new Rgb(52, 60, 60);
        Line(Q(-3, 5, 1), Q(-16, 2.5 - sway * .4, 2), crest); Line(Q(-3, 4.4, 2), Q(-14, -.5 - sway * .4, 4), crest);
        AddQ(-2, 6.6, -1); AddQ(3, 5.8, -3); AddQ(5, 2.6, -4.5); AddQ(5, -2, -4); AddQ(3, -7, -4); AddQ(1, -8, 3); AddQ(-4, -7, 5); AddQ(-5, 0, 5.5); AddQ(-5, 4.5, 3);
        Fill(new Rgb(190, 190, 172), Look.Hood);
        AddQ(-3, 6, 0); AddQ(2, 6, -2); AddQ(5, 4, -1.5); AddQ(3, 4.4, 2); AddQ(-3, 4.6, 3);
        Fill(new Rgb(222, 222, 204), Look.Flat);
        AddQ(19, -1); AddQ(5, 3, -2.6); AddQ(4.5, 3.4, 0); AddQ(4.5, 1.6, 2.4); AddQ(5, -1.4, 1.4);
        Fill(new Rgb(176, 166, 132), Look.Flat);
        Line(Q(18, -1), Q(5, 2.8, .4), new Rgb(216, 206, 172)); Line(Q(17, -1.6), Q(5, -1.4, 1), new Rgb(108, 98, 72));
        Rgb dark = new Rgb(26, 30, 30);
        foreach (double f in new[] { 8.0, 11, 14 }) { P a = Q(f, 1.6 - f * .1, .6); Line(a, new P(a.x, a.y - 1, a.z + .6), new Rgb(84, 74, 54)); }
        Limb(Q(3, 1, 3.6), Q(4, .8, 3), 1.3, .9, dark);
        P e2 = Q(5, 1.4, -3.4); Limb(e2, e2, .8, .8, dark);

        // 手前の腕
        if (covered)
        {
            double q = Math.Max(p.draw, Clamp(p.jump / 20));
            Veil(shN, new P(Math.Min(elbowD.x, sh.x - 9) - q * 11, Math.Max(elbowD.y, sh.y - 3) + q * 5, 11), new Rgb(120, 126, 108), 28 + q * 8, -6, p.open, sway, release);
        }
        P e = Q(3.6, .9, 3.4);
        Eye = At(e.x, e.y, e.z); Eye2 = At(e2.x, e2.y, e2.z);
    }

    void Wrap(P knee, P foot, double k)
    {
        Rgb bark = new Rgb(168, 160, 134).Mul(k), cord = new Rgb(74, 66, 50).Mul(k);
        P M(double u) => new P(Mix(knee.x, foot.x, u), Mix(knee.y, foot.y, u), knee.z);
        void Cord(double u, double w) { P m = M(u); Line(new P(m.x + w, m.y, m.z), new P(m.x - w, m.y - .6, m.z), cord); }
        Limb(M(-.02), M(.1), 2.7, 2.4, bark); Cord(.05, 2.4);
        Limb(M(.42), M(.8), 2.2, 2, bark); Cord(.52, 1.8); Cord(.68, 1.7);
    }

    void DrawBow(in Pose p, P handB, P handD)
    {
        if (p.drop > .02) return;   // 落ちる弓は、ゲームの武器の絵が受け持つ
        double ca = Math.Cos(p.ba), sa = Math.Sin(p.ba), pull = p.draw;
        P Bp(double s) { double n = -(s * s) * (9 + pull * 7) + 3 * (1 - s * s); return new P(handB.x + sa * s * 44 + ca * n, handB.y + ca * s * 44 - sa * n, handB.z); }
        P q = Bp(-1);
        for (int i = -19; i <= 20; i++)
        {
            P r = Bp(i / 20.0); double w = Math.Abs(i) < 14 ? 1.35 : .8;
            Limb(q, r, w, w, Math.Abs(i) < 3 ? Grip : Bark); q = r;
        }
        P t0 = Bp(1), t1 = Bp(-1);
        if (p.draw > .03 || (p.dx > 18 && p.open > .6))
        {
            Rgb c = new Rgb(190, 200, 186);
            P s = p.draw > .03 ? handD : new P(Mix(t0.x, t1.x, .5), Mix(t0.y, t1.y, .5), t0.z);
            Line(t0, s, c); Line(s, t1, c);
        }
        else Line(t0, t1, new Rgb(110, 120, 110));
        P f0 = Bp(.86), f1 = Bp(.84);
        Line(f0, new P(f0.x - 4, f0.y - 6, f0.z), Plume); Line(f1, new P(f1.x - 3, f1.y - 6, f1.z), Plume);
        for (int i = 0; i < Nodes.Length; i++)
        {
            if (p.light * 7 <= i + .5) continue;
            P n = Bp(Nodes[i]); P s = At(n.x, n.y, n.z); int x = Round(s.x), y = Round(s.y);
            Rgb rim = new Rgb(128, 196, 206);
            Put(x, y, new Rgb(232, 252, 250)); Put(x + 1, y, rim); Put(x - 1, y, rim); Put(x, y + 1, rim); Put(x, y - 1, rim);
        }
        if (p.draw > .15)
        {
            P n = Bp(0), e = new P(n.x + ca * 6, n.y - sa * 6, n.z);
            Line(handD, e, new Rgb(150, 222, 228)); Limb(e, e, 1.6, 1.6, new Rgb(214, 246, 246));
        }
    }
}
