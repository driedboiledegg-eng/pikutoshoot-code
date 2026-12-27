using System;

// ★ 2026-12-26 草刈りの娘（C。1 章 5・6 面）。背の高い草の束が、鎌を前脚のように構えて揺れながら来る（土台は LanternFigure。灯りは持たない）
//   見える姿：刈り草と麦をまとった、細長いかまきり。腰を縄で締め、頭からは穂が垂れる。暗いすき間の奥に目だけ
//   本当の姿：子どもたちの列に入らず、畑に残った草刈りの娘。刈った束を頭からかぶって身を隠している（中身は描かない）
//   Pose：ba＝鎌の傾き（0＝まっすぐ上、正＝前へ倒す）、bx・by＝手の位置のずれ、open＝穂の跳ね
public class ReaperFigure : LanternFigure
{
    public override float ShadowWidth => 32f;
    protected override double Stride => 9;
    static readonly Rgb Grass = new Rgb(84, 82, 46), GrassLight = new Rgb(122, 114, 64), GrassDark = new Rgb(44, 42, 30), Stalk = new Rgb(132, 106, 58), Gold = new Rgb(204, 168, 94),
        Haft = new Rgb(132, 82, 48), Steel = new Rgb(134, 136, 128), Edge = new Rgb(216, 212, 192), Wrap = new Rgb(198, 170, 124);
    static readonly Pose Calm = new Pose { hy = 20, lean = .10, head = .12, nx = -4, fx = 4, ba = .35, light = 1 };

    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) { Shot f = Fall(i.dead); f.pose.open = 1.4; f.pose.dx = i.dead < .06 ? 0 : 34; f.speed = Normal; return f; }   // 束がほどけて散る（dx＝飛んだ長さ）
        Shot o = new Shot { yaw = .61, pose = Calm };
        double hit = i.melee ? (i.sinceStrike <= i.sinceAim ? .5 + i.sinceStrike : Math.Min(.49, i.sinceAim)) : i.bite;
        if (hit >= 0)   // 草の中へ沈むように低く構える → 止まる → 体ごと回して刈り払う → ゆっくり立ち上がる
        {
            Aim(i.want, out double yaw, out _); o.pose.nx = -9; o.pose.fx = 9;
            bool again = i.melee && hit > .76 && hit < 1.12;   // 続けて刈る：腕を引き戻して、もう一度
            if (i.melee && i.strikes >= 3 && hit < .76)   // 3 太刀目は、体ごと 1 回転
            {
                double q = Math.Min(1, (hit - .5) / .24); o.yaw = yaw - .4 - Math.PI * 2 * q; o.pose.hy = 17; o.pose.lean = .2; o.pose.ba = 1.5; o.pose.bx = 10; o.pose.by = -3; o.pose.open = 1.2; o.sway = -9; o.speed = Snap; return o;
            }
            if (hit < .5 || again) { o.yaw = yaw + .42; o.pose.hy = 13.5; o.pose.lean = .22; o.pose.hx = -3; o.pose.ba = -.75; o.pose.bx = -9; o.pose.by = 1; o.sway = 2; o.speed = again ? Normal : Slow + 8; }
            else if (hit < .70) { o.yaw = yaw - .40; o.pose.hy = 16; o.pose.lean = .46; o.pose.hx = 7; o.pose.ba = 1.55; o.pose.bx = 9; o.pose.by = -4; o.pose.open = 1; o.sway = -8; o.speed = Snap; }
            else { o.yaw = yaw - .2; o.pose.hy = 17; o.pose.lean = .30; o.pose.hx = 3; o.pose.ba = 1.2; o.pose.bx = 4; o.speed = Slow; }
            return o;
        }
        if (i.low > .3)   // 草の束のふり：沈んで動かない。滑る時は、低いまま前へ倒れて這う
        {
            double g = i.walking ? 1 : 0, side = Math.Cos(i.distance / Stride * Math.PI);
            if (i.walking) { Pose legs = Calm; Feet(i.distance, 4, 1, ref legs); o.pose = legs; }
            o.pose.hy = 11 + g * 1.5; o.pose.lean = .1 + g * .55; o.pose.head = .26 - g * .4; o.pose.ba = -.1 - g * .6; o.pose.bx = g * -5; o.pose.by = -2;
            o.sway = g > 0 ? 5 + side * 2 : 1.2 * Math.Sin(i.idle * 1.3 + Kind); o.yaw = .61 + g * .12 * side; o.speed = Normal; return o;
        }
        if (i.walking)   // 風に吹かれた麦のように、左右へ大きく揺れる
        {
            Pose legs = Calm; double u = Feet(i.distance, 5, 3, ref legs), side = Math.Cos(i.distance / Stride * Math.PI);
            o.pose = legs; o.pose.hy = 19.2 + .9 * Math.Sin(u * Math.PI); o.pose.lean = .12 + .09 * side; o.pose.head = .14 - .10 * side; o.pose.ba = .35 - .10 * side; o.yaw = .61 + .12 * side; o.sway = 4 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; double t = (i.idle + Kind * 1.5) % 5.6; o.pose.lean = .10 + .05 * Math.Sin(i.idle * 1.3 + Kind); o.sway = 1.5 * Math.Sin(i.idle * 1.3 + Kind - .6);
        if (t > 2 && t < 3.2) { o.pose.hy = 13; o.pose.ba = .1; o.pose.head = .24; o.speed = Normal; }                 // 草の束のふりをして沈む
        else if (t >= 3.2 && t < 3.7) { o.pose.hy = 21.4; o.pose.ba = .6; o.pose.head = -.04; o.pose.open = .5; o.speed = Quick; }   // すっと立ち上がる
        return o;
    }

    // 束：腰から下へ広がる茎、上は穂
    void Stalks(double u0, double r0, double u1, double r1, int n, int seed, Rgb a, Rgb b, Rgb c)
    {
        for (int i = 0; i < n; i++)
        {
            double k = Math.PI * (.03 + .94 * (i + Hash(i, seed) * .8) / n), h = Hash(i, seed + 1);
            P q = On(u1 + (h - .5) * .04, Math.Cos(k) * r1 * wide, Math.Sin(k) * r1 * wide), e = On(Math.Max(.01, u0 + (h - .3) * .07), Math.Cos(k) * r0 * wide + hemSway * .5, Math.Sin(k) * r0 * wide);
            Rgb g = i % 5 == 0 ? c : i % 2 == 0 ? a : b; Limb(q, e, .9, 1.1, g); if (Math.Cos(k) < .2 && i % 3 == 0) Line(new P(q.x + .8, q.y, q.z + 1), new P(e.x + .8, e.y, e.z + 1), g.Mul(1.3));
        }
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out double sway); Stand(p, 63, 11.5, sway); bool up = p.drop < .5;
        P sh = On(.56, -4, 7), hand = On(.50, -15, 7); hand = new P(hand.x + p.bx, hand.y + p.by, hand.z);
        double s = Math.Sin(p.ba), c = Math.Cos(p.ba); P T(double d, double w = 0) => new P(hand.x + s * d + c * w, Math.Max(1, hand.y + c * d - s * w), hand.z);
        { P m = T(12, 8); Muzzle = At(m.x, m.y, m.z); }
        if (up && p.bx < -4) Sickle(T);   // 引いた時は体の後ろ
        Shoes(p);
        // 裾：地面に広がる茎
        Tier(.03, 1.10, .42, .56, GrassDark, 171 + Kind, 5); Stalks(.05, 1.12, .43, .56, 17, 172 + Kind, Grass, Grass.Mul(.72), Stalk);
        // 腰から胸：締めた束
        Tier(.36, .70, .74, .66, Grass.Mul(.70), 173 + Kind, 1); Stalks(.38, .66, .76, .74, 13, 174 + Kind, Grass.Mul(1.05), Grass.Mul(.78), GrassLight);
        for (int k = 0; k < 2; k++) { P last = On(.415 + k * .028, -.66 * wide, 1); for (int j = 1; j <= 7; j++) { double a = Math.PI * j / 7; P q = On(.415 + k * .028, -Math.Cos(a) * .66 * wide, Math.Sin(a) * .7 * wide + 1); Limb(last, q, 1.1, 1.1, j % 2 == 0 ? Rope : Rope.Mul(1.3)); last = q; } }
        // 頭：束の先が割れて穂が垂れ、髪にも触角にも見える
        Tier(.62, 1.00, .98, .42, GrassDark.Mul(1.1), 175 + Kind, 2); Stalks(.64, 1.02, .97, .46, 13, 176 + Kind, Grass, GrassLight.Mul(.92), Stalk);
        Face(.75, 7.2, p.light);
        for (int j = 0; j < 15; j++)
        {
            double k = Math.PI * (j + .5) / 15 + (Hash(j, 177 + Kind) - .5) * .2, L = 11 + Hash(j, 178) * 7, x = Math.Cos(k); bool front = x < -.25 && x > -.8;
            P q = On(.955, x * .36 * wide, Math.Sin(k) * .36 * wide), m = On(1.03 + p.open * .02, x * (.36 * wide + L * .42) + sway * .15, Math.Sin(k) * (.36 * wide + 3)), e = On(Math.Max(.5, 1.03 - L * .0125 * (front ? .5 : 1) + p.open * .05), x * (.36 * wide + L * .92) + sway * .4, Math.Sin(k) * (.36 * wide + 7));
            Line(q, m, Stalk); Line(m, e, Stalk.Mul(.85)); Limb(new P(Mix(m.x, e.x, .35), Mix(m.y, e.y, .35), e.z), e, 1.5, 1.1, j % 3 == 0 ? Gold.Mul(.78) : Gold); Line(e, new P(e.x + (x < 0 ? .8 : -.8), e.y - 2.6, e.z), Gold.Mul(.68));
        }
        for (int j = 0; j < 7; j++) { double a = -.5 + j * .17 + p.lean * .5 + sway * .02; P q = On(.96, 0, 1), e = new P(q.x + Math.Sin(a) * (9 + Hash(j, 179) * 5), q.y + Math.Cos(a) * (8 + Hash(j, 180) * 4), q.z); Line(q, e, j % 2 == 0 ? Stalk : Grass); if (j % 2 == 0) Limb(new P(Mix(q.x, e.x, .6), Mix(q.y, e.y, .6), e.z), e, 1.4, .9, Gold); }
        if (!up)   // 倒れた：束がほどけて、穂と茎が散る
        {
            for (int j = 0; j < 22; j++)
            {
                double a = Math.PI * (.08 + .84 * Hash(j, 191 + Kind)), far = p.dx * (.35 + .65 * Hash(j, 192)), fly = Math.Sin(Math.Min(1, p.dx / 34) * Math.PI) * (8 + 14 * Hash(j, 193)), t = Hash(j, 194) * 3 + p.dx * .05;
                P q = new P(baseF + Math.Cos(a) * far, 2 + (1 - Math.Min(1, p.dx / 34)) * 26 * Hash(j, 195) + fly, 8), e = new P(q.x + Math.Cos(t) * 7, Math.Max(1, q.y + Math.Sin(t) * 4), 8);
                Limb(q, e, .8, .8, j % 3 == 0 ? GrassLight : Stalk); if (j % 2 == 0) Limb(e, new P(e.x + Math.Cos(t) * 2.5, Math.Max(1, e.y + Math.Sin(t) * 1.5), 8), 1.5, 1, Gold);
            }
            return;
        }
        if (p.bx >= -4) Sickle(T);
        // 折れた前脚のような袖
        P el = new P((sh.x + hand.x) / 2 + 1, Math.Min(sh.y, hand.y) - 6, 9); Limb(sh, el, 3.4, 2.8, GrassDark); Limb(el, hand, 2.8, 2.2, GrassDark); Limb(sh, el, 2.4, 1.9, Grass); Limb(el, hand, 1.9, 1.5, Grass.Mul(1.12));
        for (int j = 0; j < 6; j++) { double a = j / 5.0; P q = a < .5 ? new P(Mix(sh.x, el.x, a * 2), Mix(sh.y, el.y, a * 2), 10) : new P(Mix(el.x, hand.x, a * 2 - 1), Mix(el.y, hand.y, a * 2 - 1), 10); Line(q, new P(q.x - 2 + sway * .3, q.y - 6 - Hash(j, 181) * 4, 10), j % 2 == 0 ? Stalk : GrassLight); }
    }

    delegate P Along(double d, double w = 0);
    void Sickle(Along T)   // 草刈り鎌（落とす武器の絵と同じ形：布を巻いた短い柄・大きく弧を描く刃）
    {
        keep = true; P[] b = { T(9), T(14, -1.5), T(19, .5), T(22.5, 5), T(23, 10.5), T(20.5, 16), T(16, 20) }; double[] r = { 2, 2.6, 2.9, 2.7, 2.2, 1.5, .5 };
        Limb(T(-7), T(9), 2.7, 2.6, Dark); for (int i = 0; i < 6; i++) Limb(b[i], b[i + 1], r[i] + .9, r[i + 1] + .8, Dark);
        Limb(T(-6.4), T(9), 1.8, 1.7, Haft); for (int k = 0; k < 2; k++) { Limb(T(-4 + k * 11, -1.7), T(-4 + k * 11, 1.7), 1, 1, Wrap); Limb(T(-2.4 + k * 11, -1.7), T(-2.4 + k * 11, 1.7), .8, .8, Wrap.Mul(.74)); }
        for (int i = 0; i < 6; i++) Limb(b[i], b[i + 1], r[i], r[i + 1], Steel);
        P[] n = { T(13, .8), T(17, 2.4), T(19.8, 6), T(20.2, 10.4), T(18.4, 15), T(16, 20) }; for (int i = 0; i < 5; i++) Line(n[i], n[i + 1], Edge);   // 研いだ内側の刃
        keep = false;
    }
}
