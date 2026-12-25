using System;

// ★ 2026-12-24 エルフの弓兵。しゃがんだ鴨に見える若い見張り。衣装・動きは docs/WORLD_DECISIONS.md
//   見本：ArtSource/work/world_c2_4/gif/（kyuhei_bow・kyuhei_walk）
public class ArcherFigure : CodeFigure
{
    public override float ShadowWidth => 32f;
    protected override double Stride => 12;

    static readonly Pose Crouch = new Pose { hy = 14, lean = .48, nx = -5, fx = 6, bx = -8, by = -12, dx = 7, dy = -13, ba = -1.4 };
    static readonly Pose Up = new Pose { hy = 24, lean = .12, nx = -9, fx = 11, bx = 22, by = -1, dx = 18, dy = -1, open = 1 };

    static Pose Bow(double q, double rest)
    {
        Pose p = Up; p.dx = 18 - 22 * q; p.dy = -1 + 2 * q; p.draw = q; p.lean -= .07 * q;
        return Turn(p, rest);
    }

    public override Shot Motion(in Input i)
    {
        Shot o = new Shot { yaw = .61, pose = Crouch };
        if (i.dead >= 0) { o.pose.hy = 10; o.pose.lean = .72; o.pose.head = .3; o.pose.drop = 1; o.sway = i.dead < .1 ? 3 : i.dead < .2 ? -2 : 0; return o; }   // つぶれるように伏せる
        Pose legs = Crouch; double u = -1;
        if (i.walking) u = Feet(i.distance, 7, 6, ref legs);
        if (i.aiming)
        {
            Aim(i.want, out double yaw, out double rest); o.yaw = yaw;
            double r = i.sinceRelease, a = i.sinceAim;
            if (r < .1) { o.pose = Bow(0, rest); o.pose.lean = -.08; o.pose.ba -= .3; o.pose.dx -= 30; o.pose.hy = 25; o.release = 1; o.sway = 3; o.speed = Snap; }     // 一気に放つ
            else if (r < .28) { o.pose = Bow(0, rest); o.pose.ba += .15; o.pose.dx -= 26; o.pose.dy -= 6; o.release = .8; o.speed = Slow + 5; }                             // ゆっくり戻る
            else if (r < .5) { o.pose = Bow(0, rest); o.pose.dx -= 20; o.pose.dy -= 8; o.speed = Slow; }
            else if (a < .09) { o.pose.hy = 11; o.pose.lean = .62; o.speed = Quick; return o; }                                                                             // 沈む
            else if (i.pull > .01) { o.pose = Bow(Ease(i.pull * 1.9), rest); o.sway = a < .25 ? -3 : 0; o.speed = Normal + 4; }                                             // 立ちながら引く。粗末な弓は引きが浅い（最大 0.55）。早めに引き切って止まる
            else { o.pose = Bow(0, rest); o.pose.dx -= 20; o.pose.dy -= 8; o.speed = Slow; }
            if (u >= 0) { o.pose.nx = legs.nx; o.pose.ny = legs.ny; o.pose.fx = legs.fx; o.pose.fy = legs.fy; }
            return o;
        }
        double d = i.sinceLower;
        if (d < .34 && u < 0) { o.pose.hy = d < .16 ? 11 : 14; o.pose.lean = d < .16 ? .6 : .48; o.sway = d < .1 ? 3 : 0; o.speed = Slow + 5; return o; }   // しゃがみ直す
        if (u >= 0)   // よちよち歩き：1 歩ごとに体が左右に傾く
        {
            double side = Math.Cos(i.distance / Stride * Math.PI);   // +1：手前へ、-1：奥へ
            o.pose = legs; o.pose.hy = 14 + Math.Sin(u * Math.PI); o.pose.lean = .48 - .08 * Math.Sin(u * Math.PI * 2);
            o.yaw = .61 + .12 * side; o.sway = -2 * side; o.speed = Quick;
            return o;
        }
        o.speed = Slow + 3;
        double t = i.idle % 5;   // じっと止まる。時々、首をのばして見る・尾をふる
        if (t > 1.6 && t < 2) { o.pose.head = -.22; o.pose.hy = 15; }
        else if (t >= 2 && t < 2.3) o.yaw = .4;
        else if (t > 4 && t < 4.32) o.sway = (int)((t - 4) / .08) % 2 == 0 ? -2 : 2;
        return o;
    }

    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y)   // 段に重ねた短い藁
    {
        int th = (int)Math.Floor(lx / 2); double v = ly + Hash(th, 1) * 4; int row = (int)Math.Floor(v / 8); double inRow = v - row * 8;
        double k = Hash(th, row), l = inRow < 1.6 ? .62 : inRow > 6.4 ? 1.32 : k > .72 ? 1.2 : k < .25 ? .78 : 1;
        return toRight < 4 ? l * .75 : l;
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); double release = shot.release;
        double cr = Clamp((29 - p.hy) / 14);   // しゃがみ具合
        P hip = new P(p.hx, p.hy + p.jump), sh = new P(hip.x + Math.Sin(p.lean) * 21, hip.y + Math.Cos(p.lean) * 21);
        double tilt = p.lean * .3 + p.head, neck = 8 - cr * 2;
        P hd = new P(sh.x + Math.Sin(tilt) * neck + 1 + cr * 2, sh.y + Math.Cos(tilt) * neck);
        P shN = new P(sh.x, sh.y, 5), shF = new P(sh.x, sh.y, -5), hipN = new P(hip.x, hip.y, 3), hipF = new P(hip.x, hip.y, -3);
        Reach(hipN, new P(p.nx, p.ny + p.jump + 1.5), 16.5, 16.5, 1, out P kneeN, out P footN); kneeN.z = 5; footN.z = 4;
        Reach(hipF, new P(p.fx, p.fy + p.jump + 1.5), 16.5, 16.5, 1, out P kneeF, out P footF); kneeF.z = -5; footF.z = -4;
        Reach(shF, new P(sh.x + p.bx, sh.y + p.by), 12, 12, -1, out P elbowB, out P handB); elbowB.z = -5; handB.z = -3 - 5 * p.open;
        Reach(shN, new P(sh.x + p.dx, sh.y + p.dy), 12, 12, -1, out P elbowD, out P handD); elbowD.z = 6; handD.z = Mix(4, 0, p.draw);
        Rgb straw = new Rgb(128, 116, 88), strawF = new Rgb(92, 86, 68), cloth = new Rgb(86, 84, 68), clothF = new Rgb(62, 64, 56), sandal = new Rgb(156, 118, 80), skin = new Rgb(196, 160, 128);
        Muzzle = p.open < .3 ? At(handB.x, handB.y, handB.z) : At(handB.x + Math.Cos(p.ba) * 7, handB.y - Math.Sin(p.ba) * 7, handB.z);
        bool covered = p.open >= .08, front = p.open > .3;
        P Toe(P t) => new P(t.x + 5, t.y - .3, t.z);
        P Mid(P a, P b, double u) => new P(Mix(a.x, b.x, u), Mix(a.y, b.y, u), Mix(a.z, b.z, u));

        // 奥の腕・脚
        if (!front) { keep = true; DrawBow(p, handB, handD); keep = false; }
        Limb(hipF, kneeF, 3.4, 2.6, clothF); Limb(kneeF, footF, 2.5, 1.6, clothF); Limb(Mid(kneeF, footF, .75), footF, 1.8, 1.7, sandal.Mul(.7)); Limb(footF, Toe(footF), 1.7, 1.2, sandal.Mul(.7));
        if (!covered || release > .3) { Limb(shF, elbowB, 2.5, 2.1, clothF); Limb(elbowB, handB, 2.1, 1.6, clothF); }
        if (covered) Veil(shF, new P(handB.x, handB.y, handB.z - 2), strawF, 17, 2, p.open, sway, release);
        // 手前の脚
        Limb(hipN, kneeN, 3.7, 2.8, cloth); Limb(kneeN, footN, 2.7, 1.7, cloth); Limb(Mid(kneeN, footN, .75), footN, 1.9, 1.8, sandal); Limb(footN, Toe(footN), 1.8, 1.3, sandal);

        { P a = At(hip.x, hip.y), b = At(sh.x, sh.y); Anchor(sh, (b.x - a.x) / Math.Min(-4, b.y - a.y)); }
        {
            // 蓑：しゃがむと丸い体、後ろの結び目が尾に見える
            double H = Math.Max(4.5, sh.y - 27);
            Add(sh.x + 3, sh.y + 4, -2); Add(sh.x + 5 + 2 * cr, sh.y - 1, -7); Add(sh.x + 7 + 4 * cr, sh.y - 9, -9); Add(hip.x + 8 + 8 * cr, H + 8, -8);
            Add(hip.x + 7 + 5 * cr + sway * .3, H + 1, -6); Add(hip.x + 5 + 2 * cr, H + 3, -2); Add(hip.x + 3 + sway * .4, H - 1, 1); Add(hip.x, H + 2, 4); Add(hip.x - 4 + sway * .5, H - .5, 7);
            Add(hip.x - 7 - 3 * cr, H + 3, 7); Add(hip.x - 10 - 6 * cr + sway * .6, H + 1 + 2 * cr, 5);
            Add(hip.x - 11 - 12 * cr + sway, H + 6 + 5 * cr, 2); Add(hip.x - 13 - 15 * cr + sway * 1.3, H + 10 + 9 * cr, 1); Add(hip.x - 9 - 9 * cr + sway * .5, H + 12 + 6 * cr, 3);
            Add(Mix(hip.x, sh.x, .5) - 8 - 5 * cr, Mix(hip.y, sh.y, .5) + 3, 7); Add(sh.x - 6 - 2 * cr, sh.y - 1, 7); Add(sh.x - 3, sh.y + 4, 3);
            Fill(straw, Look.Cloak);
            P tail = new P(hip.x - 12 - 14 * cr + sway * 1.3, H + 10 + 8 * cr, 1);
            Line(tail, new P(tail.x - 2, tail.y + 4, 1), new Rgb(50, 46, 38)); Line(new P(tail.x - 2, tail.y + 4, 1), new P(tail.x + 1, tail.y + 5, 1), new Rgb(50, 46, 38));
            // 前の合わせ目
            Line(new P(sh.x + 6 + 2 * cr, sh.y - 3, -1), new P(hip.x + 8 + 6 * cr, H + 5, -2), new Rgb(70, 58, 42)); Line(new P(sh.x + 6 + 2 * cr, sh.y - 3, 0), new P(hip.x + 8 + 6 * cr, H + 5, -1), new Rgb(178, 156, 112));
        }

        if (front) { keep = true; DrawBow(p, handB, handD); keep = false; }
        if (release > .3 && front) { Limb(Mid(elbowB, handB, .5), handB, 1.9, 1.7, clothF); Limb(handB, handB, 1.9, 1.9, skin); }

        // 頭
        double hc = Math.Cos(tilt), hs = Math.Sin(tilt);
        P Q(double f, double u, double z = 0) => new P(hd.x + f * hc + u * hs, hd.y - f * hs + u * hc, z);
        void AddQ(double f, double u, double z = 0) { P q = Q(f, u, z); Add(q.x, q.y, q.z); }
        Rgb dark = new Rgb(24, 26, 24);
        {
            // 白い結び布（鴨の首輪に見える）
            keep = true;
            Limb(new P(sh.x + 5 + cr, sh.y + 2.5, -4), new P(sh.x - 1, sh.y + 2.5, 5), 1.7, 1.7, new Rgb(226, 224, 206));
            P kn = new P(sh.x - 1, sh.y + 2, 6); Line(kn, new P(kn.x - 3 + sway * .4, kn.y - 6, 7), new Rgb(226, 224, 206)); Line(new P(kn.x - 1, kn.y, 6.5), new P(kn.x - 5 + sway * .5, kn.y - 5, 7), new Rgb(178, 176, 156));
            keep = false;
            Rgb hood = new Rgb(84, 108, 86);
            AddQ(-2, 6.2, 0); AddQ(2, 5.8, -2); AddQ(4.6, 3, -3.4); AddQ(5, -1, -3); AddQ(3, -4.4, -3); AddQ(0, -5, 3); AddQ(-4, -4, 4); AddQ(-5.4, 0, 4); AddQ(-4.6, 4, 2.4);
            Fill(hood, Look.Hood);
            AddQ(-3, 5.6, 0); AddQ(1.6, 5.4, -1.6); AddQ(2.6, 4, 1); AddQ(-2.6, 3.8, 2.6); Fill(new Rgb(126, 150, 120), Look.Flat);
            // 樹皮の短い庇（平たいくちばし）
            AddQ(11, -1.2, -2); AddQ(5, 2, -3.2); AddQ(4.6, 1.8, 2.6); AddQ(11, -1.6, 1.6); AddQ(5, -1.6, 2.2);
            Fill(new Rgb(170, 154, 110), Look.Flat); Line(Q(10.6, -1.8, 1.4), Q(5, -1.8, 2.4), new Rgb(108, 86, 50));
            P e = Q(2.8, 1.4, 3.2), e2 = Q(4.6, 1.8, -3); Limb(e, e, 1, 1, dark); Limb(e2, e2, .6, .6, dark);
            Eye = At(e.x, e.y, e.z); Eye2 = At(e2.x, e2.y, e2.z);
        }

        // 手前の腕
        if (covered)
        {
            double q = p.draw;
            Veil(shN, new P(Math.Min(elbowD.x, sh.x - 5) - q * 5, Math.Max(elbowD.y, sh.y - 3) + q * 3, 8), straw, 15 + q * 3, -3, p.open, sway, release);
        }
    }

    // 粗末な弓：自分で削った短い枝。少し曲がっている
    void DrawBow(in Pose p, P handB, P handD)
    {
        if (p.drop > .02) return;
        double ca = Math.Cos(p.ba), sa = Math.Sin(p.ba), pull = p.draw;
        P Bp(double s) { double n = -(s * s) * (6 + pull * 6) + 2 * (1 - s * s) + (s > .2 && s < .6 ? 1.2 : 0); return new P(handB.x + sa * s * 27 + ca * n, handB.y + ca * s * 27 - sa * n, handB.z); }
        P q = Bp(-1);
        for (int i = -13; i <= 14; i++) { P r = Bp(i / 14.0); double w = Math.Abs(i) < 9 ? 1.3 : .8; Limb(q, r, w, w, Math.Abs(i) < 3 ? new Rgb(206, 200, 178) : new Rgb(138, 110, 78)); q = r; }
        P t0 = Bp(1), t1 = Bp(-1); Rgb str = new Rgb(196, 190, 166);
        if (p.draw > .03) { Line(t0, handD, str); Line(handD, t1, str); P n = Bp(0), e = new P(n.x + ca * 5, n.y - sa * 5, n.z); Line(handD, e, new Rgb(206, 178, 126)); Limb(e, e, 1.2, 1.2, new Rgb(206, 212, 208)); }
        else Line(t0, t1, str);
    }
}
