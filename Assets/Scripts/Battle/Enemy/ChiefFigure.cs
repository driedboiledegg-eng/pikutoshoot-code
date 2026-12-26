using System;

// ★ 2026-12-26 村長ガレス（A 上着。1 章 8 面のボス）
//   見える姿：何枚も重ねた古い上着の塊。顔のあるべき所に、すり減った日の彫り物の石の板。枯れ木の細い腕
//   本当の姿：出て行った村人の上着を、返す日まで着ている村長（中身は描かない）
//   号令：剣を天へ上げ、空の袖がいっせいに持ち上がる。妻が祈ると、板の溝がともる（回復の合図）。妻が先に倒れると、二度とともらない
//   Pose：hy＝背（20 がふつう）、bx・by＝剣を握る手（前・高さ）、dy＝剣の向き（0＝前、下が正、-π/2＝まっすぐ上）、nx・ny＝空いた手（前・高さ）、
//         fx＝指の開き（0〜1）、head＝板の傾き（前が正）、open＝上着と袖の持ち上がり（0〜1）、draw＝.5 より大きいと剣を持っている、light＝溝の明るさ
public class ChiefFigure : BrushFigure
{
    public override float ShadowWidth => 96f;
    public override bool Heavy => true;
    public override bool HasDeathAct => true;
    public override float DropAt => 1.5f;
    public override float FadeFrom => 2.35f;
    public override bool OwnSize => true;
    protected override double Stride => 16;
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;
    const double Front = .61, Down = Math.PI / 2;
    static readonly Rgb[] Coat = Ramp(0x1a1315, 0x352723, 0x523c33, 0x725547, 0x947160, 0xb49280), Dun = Ramp(0x191416, 0x30282a, 0x4b3f3e, 0x685853, 0x887569, 0xa89484), Blue = Ramp(0x15141c, 0x282734, 0x3c3b4e, 0x545369, 0x706f88, 0x908fa4),
        Stone = Ramp(0x272226, 0x4a4246, 0x6d6264, 0x8d8080, 0xada09c, 0xcbbfb6), Wood = Ramp(0x1f1614, 0x3f2d27, 0x634a3e, 0x876a59, 0xab8c78), Blade = Ramp(0x24160f, 0x482e20, 0x6e4731, 0x936345, 0xb4845f, 0xd2a981), Lamp = Ramp(0x6a4a2c, 0xc98a44, 0xf2c274, 0xffe9b4);

    static readonly Pose Calm = new Pose { hy = 20, bx = 50, by = 60, dy = Down - .06, nx = 25, ny = 21, fx = .3, draw = 1, head = .16, lean = .04 };
    static readonly Pose Awake = new Pose { hy = 20, bx = 47, by = 54, dy = .62, nx = 34, ny = 30, fx = .8, draw = 1, head = .02, lean = .1, open = .3 };

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) return Fallen(i.dead);
        Shot o = new Shot { yaw = Front, pose = i.awake ? Awake : Calm }; double aim = Clamp(i.want, -.5, 1.45), lamp = i.kin; o.pose.light = lamp;
        if (i.entering) return Enter(i.enter);
        if (i.grip >= 0)   // 構え直し：板がうつむき、上着がしぼむ → 背を伸ばし、空の袖が起き上がる
        {
            if (i.grip < 1) { o.pose = Calm; o.pose.hy = 16; o.pose.head = .5; o.pose.lean = .2; o.speed = Quick; }
            else { o.pose = Awake; o.pose.hy = 22; o.pose.open = .8; o.pose.head = -.14; o.pose.lean = -.06; o.pose.nx = 50; o.pose.ny = 52; o.pose.fx = 1; o.sway = 8; o.speed = Snap; }
            return o;
        }
        if (i.rally > 0 || i.sinceRally < .6)   // 号令：剣を天へ、袖がいっせいに持ち上がる → 前へ振り下ろして指す
        {
            if (i.rally > 0) { double q = Ease(i.rally * 2.2); o.pose.hy = 20 + 2 * q; o.pose.lean = .04 - .1 * q; o.pose.head = .16 - .26 * q; o.pose.bx = Mix(50, 57, q); o.pose.by = Mix(60, 93, q); o.pose.dy = Mix(Down - .06, -Down - .04, q); o.pose.open = Ease(i.rally * 1.7 - .25); o.pose.nx = Mix(25, -34, q); o.pose.ny = Mix(21, 44, q); o.pose.fx = q; o.pose.light = Math.Max(lamp, i.widowed ? 0 : q); o.sway = 2.4 * Math.Sin(i.time * 9) * o.pose.open; o.speed = Normal; }
            else { o.pose.bx = 58; o.pose.by = 58; o.pose.dy = Math.Min(aim, .5); o.pose.lean = .22; o.pose.head = .1; o.pose.open = i.sinceRally < .2 ? .7 : .25; o.pose.light = i.widowed ? 0 : 1; o.pose.nx = 20; o.pose.ny = 24; o.pose.fx = 1; o.sway = -9; o.speed = i.sinceRally < .2 ? Snap : Normal; }
            return o;
        }
        if (i.lunge > 0 && !i.melee)   // 踏み込み：沈んで剣を引く → 上着をなびかせて走る
        {
            double q = Ease(i.lunge * 1.4); bool run = i.lunge > 1.01; o.pose = Awake; o.pose.light = lamp;
            o.pose.bx = Mix(44, 8, q); o.pose.by = Mix(54, 40, q); o.pose.dy = Mix(.6, 2.3, q); o.pose.hy = 20 - 3.5 * q; o.pose.lean = run ? .34 : .06 + .12 * q; o.pose.head = run ? .02 : .2 * q; o.pose.hx = run ? 4 : -6 * q; o.pose.open = run ? .5 : .15; o.pose.nx = run ? 52 : 40; o.pose.ny = run ? 44 : 34; o.pose.fx = 1; o.sway = run ? 9 : 0; o.speed = run ? Quick : Normal; return o;
        }
        if (i.melee) return Cut(o, i, aim);
        if (i.walking)   // 重い上着を引きずる：片側ずつ、ずるりと進む
        {
            double u = i.distance / Stride * Math.PI, side = Math.Sin(u); o.pose.lean += .05 + .03 * side; o.pose.hx = 2 * side; o.pose.hy -= .5 + .5 * Math.Cos(u * 2); o.pose.head += .06 * Math.Sin(u - .7); o.pose.nx += 5 * side; o.pose.ny += 2 * Math.Max(0, side);
            if (!i.awake) { o.pose.dy = Down - .2 - .1 * side; o.pose.by += 3; } o.sway = 3 + 2.5 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; double t = i.idle % 7.5, breath = Math.Sin(i.idle * 1.3); o.pose.hy += .35 * breath; o.pose.open += .04 + .04 * breath; o.sway = 1.2 * Math.Sin(i.idle * 1.3 - .8);
        if (t > 2.4 && t < 4.6) { o.pose.head += .24; o.pose.fx = .7; o.pose.nx += 4; }                                  // 板がゆっくり傾き、指が動く
        else if (t > 5.6 && t < 6.2) { o.pose.open += .22; o.sway = 4; o.speed = Normal; }                               // 誰も通っていない袖が、ひとりでに持ち上がる
        return o;
    }

    // 剣術の三連（EnemySwordMotion と同じ時刻）：袈裟 → 逆袈裟 → 突き。振りかぶる → 止まる → 斬る → 振り切った所で止まる
    static Shot Cut(Shot o, in Input i, double aim)
    {
        Pose p = Awake; p.light = o.pose.light; bool hit = i.strikes > 0 && i.sinceStrike < .26; int k = (hit ? i.strikes - 1 : i.strikes) % 3; p.nx = 40; p.ny = 40; p.fx = 1;
        if (!hit)
        {
            if (k == 0) { p.bx = 22; p.by = 88; p.dy = -2.25; p.lean = -.1; p.head = -.08; p.hx = -5; p.hy = 21.5; p.open = .4; }
            else if (k == 1) { p.bx = 14; p.by = 36; p.dy = 2.5; p.lean = .2; p.head = .16; p.hy = 17.5; p.hx = 2; p.open = .2; }
            else { p.bx = 12; p.by = 58; p.dy = aim; p.lean = -.02; p.hx = -6; p.hy = 18.5; p.open = .15; p.nx = 54; p.ny = 48; }
            o.pose = p; o.sway = k == 1 ? -4 : 5; o.speed = Quick; return o;
        }
        if (k == 0) { p.bx = 50; p.by = 36; p.dy = aim + .75; p.lean = .34; p.hx = 8; p.hy = 18; p.open = .55; p.nx = 6; p.ny = 40; o.sway = -9; }
        else if (k == 1) { p.bx = 52; p.by = 80; p.dy = aim - 1.5; p.lean = .1; p.hx = 8; p.hy = 21.5; p.head = -.1; p.open = .75; p.nx = 10; p.ny = 30; o.sway = 9; }
        else { p.bx = 60; p.by = 50; p.dy = aim; p.lean = .4; p.hx = 11; p.hy = 17.5; p.open = .5; p.nx = 0; p.ny = 46; o.sway = -9; }
        o.pose = p; o.speed = Snap; return o;
    }

    // 登場（BossEntranceAct.SwordDraw の時刻）：上着の山がうずくまっている → 袖の中から柄をつかみ、半分抜いて止まる → 抜き放つ（決め）→ 胸の前に立てる
    static Shot Enter(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Normal };
        if (t < 1.05) { double q = Ease((t - .4) / .35); o.pose.hy = 14; o.pose.lean = .2; o.pose.head = .5; o.pose.bx = Mix(20, 26, q); o.pose.by = Mix(34, 44, q); o.pose.dy = 2.2; o.pose.nx = 34; o.pose.ny = 21; if (t > .75) o.sway = 1.8 * Math.Sin(t * 70); }
        else if (t < 1.8) { o.pose.hy = 22; o.pose.lean = -.08; o.pose.head = -.16; o.pose.bx = 56; o.pose.by = 92; o.pose.dy = -Down + .12; o.pose.open = 1; o.pose.light = t > 1.2 ? 1 : 0; o.pose.nx = -34; o.pose.ny = 44; o.pose.fx = 1; o.sway = t < 1.35 ? 9 : 2 * Math.Sin(t * 8); o.speed = t < 1.3 ? Snap : Normal; }
        else { o.pose = Awake; o.pose.bx = 44; o.pose.by = 58; o.pose.dy = -Down + .1; o.pose.light = .4; o.pose.open = .2; }
        return o;
    }

    // 倒れる：剣を地面に突き立ててすがる → 震える → 溝の光が消え、上着だけが崩れて残る（剣は立ったまま落とす剣に替わる）
    static Shot Fallen(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Normal };
        o.pose.bx = 44; o.pose.by = 58; o.pose.dy = Down; o.pose.nx = 42; o.pose.ny = 60; o.pose.hy = 17; o.pose.lean = .22; o.pose.head = .3; o.pose.light = t < 1 ? .5 : 0;
        if (t < .3) o.speed = Quick; else if (t < 1.5) o.sway = 1.8 * Math.Sin(t * 42);
        if (t > 1.5) { o.pose.hy = t > 1.75 ? 1 : 9; o.pose.head = .7; o.pose.draw = 0; o.pose.drop = 1; o.pose.nx = 52; o.pose.ny = 18; o.pose.by = 24; o.pose.bx = 40; o.pose.fx = 1; o.pose.open = .12; }
        return o;
    }

    // ─── 置き場所（x：体の真ん中から右が正、y：地面から上） ───
    double tall, lean, shift, swing;
    P T(double x, double y) { double low = Clamp(1 - y / 90), Y = y * tall; return new P(CenterX + x * (1 + (1 - tall) * .22 * low) - Math.Sin(lean) * Y * .8 - shift * (1 - low * .6) + swing * low * .8, GroundY - Y + (x * .04)); }
    P[] Q(params double[] v) { P[] r = new P[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = T(v[i * 2], v[i * 2 + 1]); return r; }
    static P Off(P a, double x, double y) => new P(a.x + x, a.y - y);

    // 空の袖：肩から先へ。筒の影とひだ。先はめくれた口で、中は黒い
    void Sleeve(P a, P b, P c, double r0, double r1, Rgb[] ramp, double tone, int seed)
    {
        P[] path = { a, b, c }; double len = Far(a, b) + Far(b, c); int n = (int)(len * 1.5) + 2; P q = a, g = b; double ax = 0, ay = 1;
        for (int i = 0; i <= n; i++)
        {
            double u = i / (double)n; q = Along(u, path); g = Along(Math.Min(1, u + .04), path); if (u < .97) { double l = Math.Max(.01, Far(g, q)); ax = (g.x - q.x) / l; ay = (g.y - q.y) / l; }
            double r = Mix(r0, r1, u) * (1 + .12 * Math.Sin(u * 9 + seed)) + (u > .86 ? (u - .86) * 12 : 0);
            for (double s = -r; s <= r; s += .7) { double k = s / r, dark = ax * .4 - ay * -.0 + 1, v = tone + 1 - (k * (ay >= 0 ? -1 : 1) + .25) * (k * (ay >= 0 ? -1 : 1) + .25) * 2.2; double f = u * 5 + k * 1.3 + Hash(seed, 2); f -= Math.Floor(f); if (f < .16) v -= 1.4; else if (f < .32) v += .5; if (dark < 0) v = 0; double x = q.x - ay * s, y = q.y + ax * s; Put(Round(x - .5), Round(y - .5), Pick(ramp, v)); }
        }
        double w = r1 * 1.05 + 1.6; for (double s = -w; s <= w; s += .5) { double k = Math.Sqrt(Math.Max(0, 1 - s * s / w / w)) * w * .5; for (double d = -k; d <= k; d += .5) { double e = s * s / w / w + d * d / (w * w * .25); Put(Round(q.x - ay * s + ax * d - .5), Round(q.y + ax * s + ay * d - .5), e > .62 ? ramp[d < 0 ? 4 : 3] : Thread[0]); } }
    }
    // 持ち上がった空の袖：中身の無い、平たくしおれた布。先が重みで折れて垂れ、袖口が細く開く
    void Flap(P a, P b, P c, double w0, double w1, Rgb[] ramp, double tone, int seed)
    {
        double dir = c.x > a.x ? 1 : -1; P d = new P(c.x + dir * 5, c.y + w1 * .55), e = new P(c.x + dir * 3, c.y + w1 * 1.7);
        P[] top = { a, b, c, d }, low = { Off(a, 0, -w0), Off(b, dir * 2, -w1 * 1.3), Off(c, -dir * 5, -w1 * 1.3), e };
        edgeLit = true; Cloth(ramp, tone, seed, 3.4, 3, 1, dir * .5, top, low, new[] { .55, .5, 1.6 }); edgeLit = false;
        for (int i = 0; i <= 8; i++) { double u = i / 8.0; P q = Lerp(d, e, u); double w = 1.9 * Math.Sin(u * Math.PI); Strand(Off(q, -w, 0), Off(q, w, 0), 0, 1, 1, Thread, 0); Put(Round(q.x + dir * (w + 1.4)), Round(q.y), ramp[4]); }
    }
    void Limbs(P a, P b, P c, double tone)   // 枯れ木の腕：節と筋
    {
        Strand(a, b, 1.5, 3.4, 2.6, Wood, tone - .3); Strand(b, c, -1, 2.7, 2, Wood, tone); Strand(Off(a, -1, 0), Off(b, -.8, 0), 1.5, .6, .5, Wood, tone + 1); Strand(Off(b, .8, 0), Off(c, .6, 0), -1, .6, .5, Wood, tone - 1.6); Strand(Off(b, -1, 1), Off(b, 1, -1), 0, 2.8, 2.6, Wood, tone + .3);
    }
    void Claw(P h, P from, double open, double tone)   // 長い指。節で折れる
    {
        double dx = h.x - from.x, dy = h.y - from.y + 5, a = Math.Atan2(dy, dx); P palm = new P(h.x + Math.Cos(a) * 3, h.y + Math.Sin(a) * 3); Strand(h, palm, 0, 2.3, 2.9, Wood, tone);
        for (int i = 0; i < 5; i++)
        {
            double o = i - 2, b = a - o * (.12 + open * .25), e = b + (o < 0 ? 1 : -1) * (.06 + open * .26) + .1, l = 10 - Math.Abs(o), m = 11 - Math.Abs(o) * 1.7;
            P k = new P(palm.x + Math.Cos(b) * l, palm.y + Math.Sin(b) * l), t = new P(k.x + Math.Cos(e) * m, k.y + Math.Sin(e) * m); t.y = Math.Min(t.y, GroundY + 5); k.y = Math.Min(k.y, GroundY + 5);
            Strand(palm, k, 0, 1.2, 1, Wood, tone + .2 - i * .2); Strand(k, t, 0, 1.1, .5, Wood, tone + .5 - i * .2); Put(Round(k.x - 1), Round(k.y - 1), Wood[4]);
        }
    }
    // 古木の木剣（落とす武器の絵と同じ形：丸い柄頭・木の鍔・幅の広い刃）。握った所から先へ、絵の端で切れない所まで
    void Sword(P hand, double angle)
    {
        double dx = -Math.Cos(angle), dy = Math.Sin(angle), tip = 58; if (Math.Abs(dx) > .05) tip = Math.Min(tip, (dx < 0 ? hand.x - 3 : W - 4 - hand.x) / Math.Abs(dx)); if (Math.Abs(dy) > .05) tip = Math.Min(tip, (dy < 0 ? hand.y - 3 : H - 4 - hand.y) / Math.Abs(dy));
        P S(double d, double w = 0) => new P(hand.x + dx * d - dy * w, hand.y + dy * d + dx * w); double lit = dy * .6 + dx * .8 > 0 ? -1 : 1, g = 9;
        Strand(S(-6), S(g), 0, 1.7, 1.7, Blade, 1.6); Strand(S(-8.4), S(-7.4), 0, 2.9, 2.9, Blade, 3);
        Area(Blade, (x, y) => { double s = ((x + .5 - hand.x) * -dy + (y + .5 - hand.y) * dx) * lit, t = (x + .5 - hand.x) * dx + (y + .5 - hand.y) * dy, z = Hash(Math.Floor(t / 5), Math.Floor(s / 1.6 + 9)); return (Math.Abs(s) < .6 ? 4.2 : s < -2.8 ? 5 : s < 0 ? 3.3 : s > 3 ? 1 : 2.3) + (z > .8 ? -1 : z < .12 ? .8 : 0); },
            S(tip), S(tip - 5, 2.8), S(tip - 11, 4.3), S(tip * .5, 3.8), S(tip * .4, 4.4), S(g + 1, 4), S(g + 1, -4), S(tip * .55, -4.2), S(tip * .65, -3.7), S(tip - 11, -4.3), S(tip - 5, -2.8));
        Strand(S(g, -8), S(g, 8), 0, 2, 2, Blade, 2.6); Strand(S(g, -8.6), S(g, -8), 0, 2.6, 2.6, Blade, 3.2); Strand(S(g, 8), S(g, 8.6), 0, 2.6, 2.6, Blade, 2.8); Strand(S(g - .6, -6), S(g - .6, 6), 0, .6, .6, Blade, 5);
    }
    void Fist(P q, double angle, double tone)
    {
        double ca = -Math.Cos(angle), sa = Math.Sin(angle);
        for (int i = 0; i < 4; i++) { double d = 4.2 - i * 2.6; P c = new P(q.x + ca * d, q.y + sa * d); double w = i == 0 || i == 3 ? 3 : 3.6; Strand(new P(c.x - sa * w, c.y + ca * w), new P(c.x + sa * w, c.y - ca * w), .8, 1.3, 1.1, Wood, tone - (i & 1) * .6); Strand(new P(c.x - sa * w - ca * 1.3, c.y + ca * w - sa * 1.3), new P(c.x + sa * w - ca * 1.3, c.y - ca * w - sa * 1.3), .8, .5, .5, Wood, 0); }
    }

    // 顔のあるべき所の石の板：すり減った日の彫り物。右上が欠けている
    static readonly double[] Ray = { .10, .62, 1.08, 1.74, 2.16, 2.80, 3.22, 3.80, 4.36, 4.78 };
    void Disc(P c, double tilt, double light)
    {
        const double R = 20; double cs = Math.Cos(tilt), sn = Math.Sin(tilt); keep = true;
        for (int i = 0; i < 9; i++) Strand(Off(c, 4 + i, -14 + i), Off(c, 6 + i, -19 + i * .6), 0, 3, 2, Thread, 0);
        for (int y = (int)(c.y - R - 3); y <= c.y + R + 6; y++) for (int x = (int)(c.x - R - 3); x <= c.x + R + 9; x++)
        {
            double qx = x + .5 - c.x, qy = y + .5 - c.y; int z = -1; double X = 0, Y = 0, d = 0, a = 0, chip = 0;
            for (int k = 0; k <= 5; k++)   // 0＝表、奥へ 5 ドットの厚み
            {
                double ex = qx - k * 1.05, ey = qy - k * .45; X = (ex * cs + ey * sn) / .9; Y = -ex * sn + ey * cs; d = X * X + Y * Y; if (d > (R + 1.4) * (R + 1.4)) continue; d = Math.Sqrt(d); a = d > 7.5 ? Math.Atan2(Y, X) : 0;
                double edge = d < R - 3 ? R : R + .7 * Math.Sin(a * 3 + 1) + .5 * Math.Sin(a * 7) - (Hash(Math.Floor(a * 6 + 20), 4) > .82 ? 1.2 : 0); chip = X * .62 - Y * .78; if (d > edge || chip > 9.9 && chip > 10 + 4.5 * Math.Abs(Math.Sin((X * .78 + Y * .62) * .33 + .6)) + 1.2 * Hash(Math.Floor((X + Y) / 3), 8)) continue; z = k; break;
            }
            if (z < 0) continue;
            if (z > 0) { Put(x, y, Pick(Stone, (z < 2 ? 1.5 : .9) + (Hash(Math.Floor(a * 7), z / 2) > .6 ? .7 : 0) - (qy > 8 ? .7 : 0))); continue; }
            double lit = (-X * cs + Y * sn) * -1, up = -(ex2(X, Y, cs, sn)), v = 3.1 + up * .055 - (qx) * .03, g = Hash(Math.Floor(X / 2.6 + 30), Math.Floor(Y / 2.2 + 30)); v += g > .86 ? .6 : g < .1 ? -.8 : 0; if (Hash(Math.Floor(X / 6 + 9), Math.Floor(Y / 5 + 9)) > .74) v -= .5; if (chip > 7.5) v -= .8; if (lit > 99) v = 0;
            if (d > R - 2 && qx + qy < -4) v += 1.1; else if (d > R - 2) v -= .9;
            bool groove = false; if (d > 8 && d < 16.6) for (int k = 0; k < Ray.Length && !groove; k++)
            {
                double w = a - Ray[k]; if (w < -Math.PI) w += 2 * Math.PI; if (w > Math.PI) w -= 2 * Math.PI; double r0 = 8 + 2.6 * Hash(k, 11), r1 = 13.2 + 3.4 * Hash(k, 12); if (d < r0 || d > r1 || Math.Abs(w) > .8) continue;
                double s = Math.Sin(w) * d, wd = .7 + (d - r0) / (r1 - r0) * 1.1; if (Math.Abs(s) < wd) { groove = true; v = s * (k > 4 ? 1 : -1) > wd - 1 ? 1.5 : .6; if (light > .08 && Math.Abs(s) < wd - .15) { Put(x, y, Pick(Lamp, light * 3.2 - (d > r1 - 1.5 ? 1 : 0))); v = -9; } } else if (Math.Abs(s) < wd + 1 && s < 0) v += .7;
            }
            if (v > -5) { if (light > .3 && d > 6 && d < 18 && !groove) v += .5 * light; Put(x, y, Pick(Stone, v)); }
        }
        Strand(Off(c, 3, -3), Off(c, -2, 2), 1, .5, .5, Stone, .6); Strand(Off(c, -2, 2), Off(c, -1, 6), 0, .5, .5, Stone, .6); keep = false;   // 真ん中のひび
        Eye = Eye2 = c;
    }
    static double ex2(double X, double Y, double cs, double sn) => X * .95 * sn + Y * cs;   // 絵の上下に戻した高さ

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out swing); tall = Math.Max(.1, .25 + .75 * p.hy / 20); lean = p.lean; shift = p.hx; double side = Clamp(Math.Cos(Yaw) / Math.Cos(Front), -1, 1.1), o = Clamp(p.open), fl = swing * o * .6, z = .4 + .6 * tall;
        P hand = new P(CenterX - (p.hx + p.bx) * side, GroundY - p.by * z), claw = new P(CenterX - (p.nx + p.hx * .5) * side, GroundY - p.ny * z); bool sword = p.draw > .5 && p.drop < .5, back = p.bx < 30 && (p.dy < -1.7 || p.dy > 1.7);
        Muzzle = new P(hand.x - Math.Cos(p.dy) * 40, hand.y + Math.Sin(p.dy) * 40);
        // 後ろの空の袖（持ち上がる時だけ外へ出る）
        if (o > .12)
        {
            double e = Ease(o * 1.1); Flap(T(16, 92), T(Mix(26, 34, e), Mix(70, 106, e)), T(Mix(30, 56, e) + fl, Mix(52, 118, e)), 15, 12, Dun, 2.9, 3);
            Flap(T(-20, 72), T(Mix(-26, -46, e), Mix(56, 74, e)), T(Mix(-28, -68, e) + fl, Mix(40, 80, e)), 15, 11, Coat, 2.9, 5); Flap(T(24, 80), T(Mix(30, 54, e), Mix(60, 84, e)), T(Mix(34, 64, e) + fl, Mix(46, 88, e)), 15, 12, Coat, 2.6, 8);
        }
        if (back && sword) Sword(hand, p.dy);
        hidden = .38 * (1 - Clamp(o * 3)) * Clamp((p.hy - 12) / 6);
        // いちばん下の上着：床に広がって右奥へ引く
        Cloth(Dun, 1.7, 11, 8, 7, .45, 1, Q(-24, 84, 0, 101, 26, 90, 34, 70), Blend(o, Q(-44, 5, -8, 1, 32, 4, 74, 9), Q(-62, 7, -14, 0, 32, 3, 74, 14)), new[] { .82, .72, 2.6, .62, .8, 1.8 });
        // 右へ流れる 2 枚：茶と、藍の継ぎ
        Cloth(Coat, 2, 23, 4.5, 7, .4, 1, Q(8, 98, 26, 90, 36, 66), Blend(o, Q(20, 10, 44, 9, 72, 15), Q(24, 14, 56, 22, 78, 44)), new[] { .7, .76, 2.4 });
        Cloth(Blue, 1.9, 33, 5, 6, .7, .8, Q(2, 74, 14, 78, 26, 72), Blend(o, Q(4, 10, 24, 6, 46, 10), Q(2, 8, 26, 6, 54, 18)), null, new[] { .42, .95, .30, .58 }, Dun);
        // 左前の 3 枚
        Cloth(Dun, 2.4, 41, 3, 6, .8, .4, Q(-34, 74, -26, 82, -16, 80), Blend(o, Q(-43, 9, -32, 5, -20, 7), Q(-70, 26, -46, 12, -22, 8)));
        Cloth(Coat, 2.3, 47, 3, 6, .8, .6, Q(-28, 76, -16, 80, -4, 76), Blend(o, Q(-32, 14, -18, 8, -4, 12), Q(-44, 14, -22, 7, -4, 10)));
        Cloth(Coat, 2.7, 53, 3, 7, .7, .8, Q(-12, 72, -2, 78, 8, 74), Blend(o, Q(-10, 8, 6, 2, 20, 8), Q(-12, 7, 4, 2, 20, 6)), null, new[] { .1, .5, .55, .74 }, Blue);
        hidden = 0;
        // 空いた手：上着のすき間から垂れる枯れ木の腕
        P ar = T(-6, 58), el = new P(Mix(ar.x, claw.x, .5) + 5 * (1 - o), Mix(ar.y, claw.y, .52) + 4); Limbs(ar, el, claw, 2.4); Claw(claw, el, p.fx, 2.7);
        // 肩に重なる上着：虫食いと縫い目。号令で外へひるがえる
        Cloth(Dun, 2.3, 61, 4, 9, .5, 1.1, Q(4, 102, 20, 96, 32, 78), Blend(o, Q(20, 50, 38, 42, 58, 40), Q(26, 62, 52, 66, 78, 74 + fl)), new[] { .35, .55, 3, .62, .7, 2.2, .22, .8, 1.8 });
        Cloth(Coat, 2.9, 67, 3, 9, .6, .8, Q(-14, 90, 0, 98, 14, 94), Blend(o, Q(-20, 58, 0, 42, 24, 36), Q(-16, 52, 14, 42, 48, 52)), new[] { .72, .6, 2.2 });
        Cloth(Coat, 2.6, 71, 2.6, 6, .7, .3, Q(-36, 74, -28, 84, -18, 86), Blend(o, Q(-42, 46, -30, 40, -16, 48), Q(-66, 58 - fl, -42, 40, -16, 42)));
        // 剣の腕
        P sh = T(-28, 76), el2 = new P(Mix(sh.x, hand.x, .5) + 2, Mix(sh.y, hand.y, .5) + 5);
        if (!sword && p.drop > .5) { Limbs(sh, el2, hand, 2.4); Claw(hand, el2, .6, 2.6); }
        else { Limbs(sh, el2, hand, 2.6); Sleeve(sh, Lerp(sh, el2, .6), Lerp(el2, hand, .25), 7.5, 6, Coat, 2.6, 9); Limbs(Lerp(el2, hand, .3), Lerp(el2, hand, .6), hand, 2.8); if (!back) Sword(hand, p.dy); Fist(hand, p.dy, 3); }
        // 襟と板
        P n = T(-24, 86); Cloth(Dun, 2.6, 83, 3, 5, .7, .8, Q(-30, 94, -12, 104, 8, 98), Q(-40, 72, -16, 66, 8, 74));
        P f = new P(n.x - Math.Sin(p.head + p.lean) * 8, Math.Min(n.y + Math.Max(0, p.head) * 5, GroundY - 13)); Disc(f, -.25 - p.head * .8, p.light);
        Outline();
    }
}
