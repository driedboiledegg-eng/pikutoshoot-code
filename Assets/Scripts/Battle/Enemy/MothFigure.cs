using System;

// ★ 2026-12-26 聖職者ルチア（C 蛾。1 章 8 面のボス。村長の妻）
//   見える姿：毛羽立った灰色の翅をたたんだ、背の高い蛾。頭巾の中は黒い空洞。胸の毛のすき間に、小さな火が 1 つ
//   本当の姿：礼拝堂の最後の灯りを胸に抱いて守る聖職者（中身は描かない）。翅の継ぎ当ては、夫の上着と同じ布
//   祈りの灯：翅を左右いっぱいに広げ、触角が立ち、火が高く燃える（回復の合図）
//   Pose：hy＝背（20 がふつう）、open＝翅の開き（0〜1）、light＝火の高さ（0〜1）、ba＝触角（0＝垂れる、1＝立つ）、head＝うなずき、lean＝前かがみ、jump は使わない
public class MothFigure : BrushFigure
{
    public override float ShadowWidth => 84f;
    public override bool Heavy => true;
    public override bool HasDeathAct => true;
    public override float DropAt => 2.4f;
    public override float FadeFrom => 3.5f;
    public override bool OwnSize => true;
    protected override double Stride => 30;
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;
    const double Front = .61;
    static readonly Rgb[] Wing = Ramp(0x1d1819, 0x3a3130, 0x5b4e4a, 0x7f7068, 0xa39287, 0xc6b7aa), Fur = Ramp(0x2a2322, 0x4c413d, 0x73665f, 0x9b8c82, 0xc0b1a5, 0xdfd3c7), Spot = Ramp(0x1a1618, 0x2f292b, 0x4b4143, 0x6b5a4e, 0x8e7a66), Void = Ramp(0x0b080a, 0x15100f, 0x211918, 0x30241f),
        Blue = Ramp(0x15141c, 0x282734, 0x3c3b4e, 0x545369, 0x706f88, 0x908fa4), Brown = Ramp(0x1a1214, 0x35251f, 0x533a2d, 0x6d4c3b, 0x8a6650), Fire = Ramp(0xc8702c, 0xf0a04a, 0xffd080, 0xfff0c4);

    public const double DeadOut = 1.25, DeadSink = 2.3, Cover = 2.6, GriefEnd = 5.4;   // Cover：夫の上着の所に着いて、おおい始める
    public const double EnterOpen = 1.9, EnterFold = 4.5;
    static readonly Pose Calm = new Pose { hy = 20, light = .3, head = .1 };
    public override Shot Motion(in Input i) { Shot o = Move(i); if (i.widowed && i.pray <= 0 && i.sincePray > 1.4 && i.grief < 0) o.pose.light = 0; return o; }   // 夫が倒れた後は、祈る時しか火がともらない
    Shot Move(in Input i)
    {
        Shot o = new Shot { yaw = Front, pose = Calm };
        if (i.dead >= 0)   // 倒れる：翅をゆっくりいっぱいに開き、火が一度だけ高く燃える → 火が消える → 触角が垂れ、翅が静かにたたまれる → 布だけが残る
        {
            double t = i.dead; o.speed = 6;
            if (t < DeadOut) { double u = Ease(t / .9); o.pose.open = .9 * u; o.pose.ba = u; o.pose.light = .3 + .7 * u; o.pose.hy = 20 + 1.2 * u; o.pose.head = .1 - .3 * u; o.sway = 1.8 * Math.Sin(t * 5); }
            else if (t < DeadSink) { o.pose.open = .3; o.pose.ba = 0; o.pose.light = 0; o.pose.head = .55; o.pose.hy = 16.5; o.speed = 3.8; }
            else { o.pose.hy = t < DeadSink + .35 ? 9 : 1; o.pose.head = .8; o.pose.light = 0; o.pose.lean = .25; o.speed = 5; }
            return o;
        }
        if (i.grief >= 0)   // 夫が先に倒れた：息をのんで翅がひらく → 火を消し、夫の上着の上へ深くかがんで、翅でおおう → 火のないまま、身を起こす
        {
            double t = i.grief; o.speed = 5;
            if (t < .7) { o.pose.open = .5; o.pose.ba = 1; o.pose.light = .8; o.pose.hy = 21; o.pose.head = -.12; o.speed = 9; }
            else if (t < Cover) { double u = Ease((t - .7) / 1.2); o.pose.open = .14; o.pose.ba = .4 * (1 - u); o.pose.light = .8 - .45 * u; o.pose.head = .1 + .3 * u; o.pose.lean = .12; o.pose.hy = 21 - 2 * u; o.sway = 4 + 1.4 * Math.Sin(t * 3); }   // 静かにすべって行く
            else if (t < 4.5) { double u = Ease((t - Cover) / .9); o.pose.open = .14 + .5 * u; o.pose.ba = 0; o.pose.light = Math.Max(0, .35 - .5 * u); o.pose.head = .4 + .32 * u; o.pose.lean = .12 + .1 * u; o.pose.hy = 19 - 5 * u; o.sway = 1.2 * Math.Sin(t * 1.9); }
            else { o.pose.light = 0; o.pose.head = .3; o.speed = 3.8; }
            return o;
        }
        if (i.entering)   // 登場（BossEntranceAct.GiveLamp の時刻）：翅を閉じてうつむく → 火がゆっくりともる → 翅がゆっくりひらく（決め）→ 夫へ火を送る → 深くうなずきながら翅をたたむ。どれも 1 秒より長くかける
        {
            double t = i.enter; o.speed = Normal; double lit = Ease((t - .8) / 1.2), rise = Ease((t - EnterOpen) / 1.3), fold = Ease((t - EnterFold) / 1.5), o1 = rise * (1 - fold);
            o.pose.hy = 17.6 + 1 * lit + 2.4 * o1 + 1.4 * fold; o.pose.head = Mix(.5 - .18 * lit, -.14, rise) + .34 * Math.Sin(Math.PI * Clamp((t - EnterFold) / 1.9)) + .24 * fold; o.pose.light = .4 * lit + .6 * o1 - .1 * fold;
            o.pose.open = .07 * lit * (1 - rise) + o1; o.pose.ba = .2 * lit * (1 - rise) + o1; o.pose.lean = .05 * (1 - rise); o.sway = 1.6 * Math.Sin(t * 1.7) * (.4 + .6 * o1);
            return o;
        }
        if (i.reeled >= 0) { o.pose.light = .08; o.pose.open = i.reeled < .25 ? .3 : 0; o.pose.hy = 17.6; o.pose.head = .55; o.pose.lean = .06; o.speed = i.reeled < .25 ? Quick : Slow; return o; }   // 崩された：火が弱まり、翅をすぼめてうつむく
        if (i.pray > 0)   // 祈りの灯の構え：いったん翅を閉じて沈む → ゆっくり開いていく。火が伸びる
        {
            double q = Ease((i.pray - .18) / .75); bool shut = i.pray < .18; o.pose.open = shut ? 0 : .82 * q; o.pose.ba = q; o.pose.light = .3 + .55 * q; o.pose.hy = shut ? 17.5 : 18 + 2.4 * q; o.pose.head = shut ? .4 : .34 - .4 * q; o.sway = 1.6 * Math.Sin(i.time * 2.4) * q; o.speed = Slow; return o;
        }
        if (i.sincePray < 2.6)   // 灯りを放つ：いっぱいに開いて保つ → 静かにたたむ
        {
            if (i.sincePray < 1.3) { o.pose.open = 1; o.pose.ba = 1; o.pose.light = 1; o.pose.head = -.14; o.pose.hy = 21; o.sway = 1.8 * Math.Sin(i.time * 2.2); o.speed = Slow; } else { o.pose.light = .45; o.pose.head = i.sincePray < 2 ? .34 : .12; o.speed = 3.6; }
            return o;
        }
        if (i.bite >= 0)   // 武器を持たない攻撃：身を引く → 翅であおぐ
        {
            if (i.bite < .5) { o.pose.lean = -.1; o.pose.hy = 18.5; o.pose.open = .3; o.pose.ba = .5; o.speed = Normal; } else if (i.bite < .72) { o.pose.lean = .3; o.pose.open = .62; o.pose.ba = .2; o.pose.head = .2; o.sway = -7; o.speed = Snap; } else o.speed = Slow + 4;
            return o;
        }
        if (i.walking)   // 床をすべる。裾だけが遅れて流れる
        {
            double u = i.distance / Stride * Math.PI, side = Math.Sin(u); o.pose.lean = .07; o.pose.hx = 1.2 * side; o.pose.open = .05 + .04 * side; o.pose.ba = .12; o.pose.head = .14; o.sway = 3 + 1.6 * side; o.speed = 5; return o;
        }
        o.speed = Slow; double w = i.idle % 6.4, br = Math.Sin(i.idle * 1.5); o.pose.hy += .3 * br; o.pose.open = .03 + .03 * br; o.sway = 1.2 * Math.Sin(i.idle * 1.5 - .7); o.pose.light = .3 + .06 * Math.Sin(i.idle * 5.3);
        if (w > 2 && w < 3.6) { o.pose.open = .15; o.pose.hy += .5; o.speed = 3.6; }                                                        // 翅が、深い息のようにゆっくりふくらむ
        else if (w > 4.6 && w < 5.8) { o.pose.head = .32; o.pose.ba = .22; o.speed = 3.6; }                                                                   // 胸の火をのぞきこむ
        return o;
    }

    double tall, lean, shift, swing;
    P T(double x, double y) { double low = Clamp(1 - y / 90), Y = y * tall; return new P(CenterX + x * (1 + (1 - tall) * .15 * low) - Math.Sin(lean) * Y * .8 - shift + swing * low * .8, GroundY - Y + x * .03); }
    P[] Q(params double[] v) { P[] r = new P[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = T(v[i * 2], v[i * 2 + 1]); return r; }
    static P Off(P a, double x, double y) => new P(a.x + x, a.y - y);

    // 翅の目玉の模様：灰茶の輪。翅の上の点 c に、横 rx・縦 ry
    void Eyespot(P c, double rx, double ry, double seed)
    {
        for (int y = (int)(c.y - ry - 1); y <= c.y + ry + 1; y++) for (int x = (int)(c.x - rx - 1); x <= c.x + rx + 1; x++)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || Pixels[((H - 1 - y) * W + x) * 4 + 3] == 0) continue; double dx = (x + .5 - c.x) / rx, dy = (y + .5 - c.y) / ry, d = Math.Sqrt(dx * dx + dy * dy) + (Hash(x / 2, y / 2 + seed) - .5) * .1; if (d > 1) continue;
            double v = d < .46 ? .5 + (dx + dy < -.35 ? .8 : 0) : d < .70 ? 4 - (dx > .2 ? 1 : 0) : d < .82 ? 1.6 : 2.4; if (Hash(x, seed) > .72) v -= .7; Put(x, y, Pick(Spot, v));
        }
    }
    // 毛の束を、根元 a から向き ang（0＝真下、正＝右）へ
    void Tuft(P a, double ang, double len, double wide, double tone, double seed) => Feather(a, Math.Sin(ang), Math.Cos(ang), len, wide, Fur, tone, seed);

    void Antenna(P root, double sd, double up)
    {
        P m = Off(root, Mix(-9 + sd * 5, sd * 5 - 1, up), Mix(6 - sd * 2, 15, up)), e = Off(root, Mix(-17 + sd * 9 , sd * 13 - 2, up) + swing * .3, Mix(-15 + sd * 6, 33, up)); P[] k = { root, m, e };
        for (int i = 0; i < 18; i++)
        {
            double u = i / 17.0; P a = Along(u, k), b = Along(Math.Min(1, u + .06), k), c = Along(Math.Max(0, u - .06), k); double dx = b.x - c.x, dy = b.y - c.y, d = Math.Max(.1, Math.Sqrt(dx * dx + dy * dy)); dx /= d; dy /= d; double w = 4.6 * Math.Sin(Math.PI * Math.Min(1, .12 + u * .95));
            if (u > .14) for (int s = -1; s <= 1; s += 2) Strand(a, new P(a.x + dx * 2.6 - dy * w * s, a.y + dy * 2.6 + dx * w * s), 0, .7, .5, Fur, s * dy < 0 ? 3.4 : 2);
        }
        for (int i = 0; i < 12; i++) Strand(Along(i / 12.0, k), Along((i + 1) / 12.0, k), 0, 1.1 - i * .05, 1.1 - i * .05, Fur, 1.4);
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out swing); tall = Math.Max(.1, .25 + .75 * p.hy / 20); lean = p.lean; shift = p.hx; double o = Clamp(p.open), cx = Mix(-24, -4, o), fl = swing * o; double Z(double a, double b) => Mix(a, b, o);
        P flame = T(cx - 1, 64); Muzzle = flame;
        // 開いた時だけ見える、裏の翅と毛の裾
        if (o > .06) { Cloth(Wing, 1.2, 91, 9, 8, .8, .3, Q(cx - 6, 74, cx - 18, 66, cx - 26, 56), Blend(o, Q(-28, 6, -36, 5, -42, 8), Q(-16, 5, -44, 6, -66, 16))); Cloth(Wing, 1.1, 93, 9, 8, .8, .3, Q(cx + 6, 74, cx + 18, 66, cx + 26, 56), Blend(o, Q(-20, 5, 10, 4, 50, 8), Q(10, 5, 38, 5, 64, 14))); }
        // 胴：前のすき間は黒い
        Cloth(Wing, 1.5, 95, 9, 6, .8, .6, Q(cx - 10, 86, cx, 90, cx + 14, 84), Blend(o, Q(-45, 4, -20, 1, 18, 3), Q(-34, 4, -4, 1, 30, 3)));
        Area(Void, (x, y) => y < flame.y + 14 ? 1.4 : .5, T(cx - 3, 80), T(cx + 5, 80), T(cx + Z(5, 6), 40), T(cx + Z(3, 4), 5), T(cx - Z(6, 5), 5), T(cx - 5, 40));
        edgeLit = true;
        // 左の翅
        Cloth(Wing, 2.6, 101, Z(4, 11), Z(6, 11), Z(1, .75), -.35, Blend(o, Q(-31, 82, -38, 80, -41, 68), Q(-12, 82, -42, 101, -82, 92 + fl)), Blend(o, Q(-32, 5, -40, 3, -48, 8), Q(-18, 26, -46, 14, -85, 76 + fl)), new[] { .8, .45, Z(1.2, 2.4), .55, .78, Z(1.2, 2.6) }, o > .25 ? new[] { .5, .66, .06, .3 } : null, Brown);
        Eyespot(Lerp(T(-41, 32), T(-50, 60 + fl * .4), o), Z(4.6, 12), Z(10, 13), 3);
        // 右の翅：右奥へ長く引く
        Cloth(Wing, 2.6, 107, Z(9, 11), Z(9, 11), Z(.42, .75), Z(1, .6), Blend(o, Q(-20, 84, -4, 96, 14, 72), Q(6, 82, 38, 101, 76, 92 - fl)), Blend(o, Q(-22, 4, 14, 2, 77, 12), Q(12, 26, 40, 14, 79, 76 - fl)), new[] { .46, .56, Z(2.6, 2), .74, .58, 3, .52, .84, 2.2 }, new[] { Z(.46, .3), Z(.74, .5), Z(.1, .05), Z(.32, .28) }, Blue);
        if (o < .5) Cloth(Brown, 2.6, 113, 2.5, 3, 1, .5, Blend(o, Q(3, 60, 10, 61, 17, 55), Q(20, 74, 26, 74, 32, 74)), Blend(o, Q(6, 47, 14, 43, 22, 45), Q(22, 62, 28, 60, 34, 62)));   // 夫の上着と同じ布
        Eyespot(Lerp(T(-7, 28), T(44, 60 - fl * .4), o), Z(10, 12.5), Z(12.5, 13), 7);
        edgeLit = false;
        // すき間の両わきに垂れる毛
        for (int s = 0; s < 2; s++) for (int i = 6; i >= 0; i--) { double y = 12 + i * 9.5, x = s == 0 ? cx - 6 - (6 - i) * .5 : cx + 7 + (6 - i) * .6; Tuft(T(x, y + 9), (s == 0 ? -.1 : .14) + (Hash(i, s) - .5) * .3 - swing * .02, (15 + 4 * Hash(i, s + 3)) * Math.Min(1, tall + .1), 3.4, (s == 0 ? 3 : 2.5) + (i & 1) * .5, i * 5 + s * 31); }
        // 胸の火
        Flame(flame, p.light, p.drop);
        // 肩に垂れる毛：下の段から上へ、屋根のように重ねる。火の前は空ける
        for (int row = 0; row < 6; row++)
        {
            double y = 63 + row * 6.6, half = 19 - row * 1.9; int n = 10 - row / 2; for (int k = 0; k < n; k++)
            {
                int i = (k & 1) == 0 ? k / 2 : n - 1 - k / 2; double h = Hash(i, 41 + row), g = (i + .25 + .5 * h) / n * 2 - 1, x = g * half; if (row < 3 && Math.Abs(x + 1) < 5.5) continue;
                Tuft(T(cx + 3 + x + (g > 0 ? 2 : 0), y + 10 - g * g * 7), g * .5 + .07 - swing * .015, (15 - row * .5) * (.8 + .4 * h) * Math.Min(1, tall + .1), 3.8 - row * .1, 2.4 + row * .22 - (g > .5 ? .8 : 0) + (h > .6 ? .5 : 0), i * 7 + row * 13);
            }
        }
        Hood(p, cx, o);
        Lit(flame, p.light);
        Outline();
    }

    void Hood(in Pose p, double cx, double o)   // 毛の頭巾。前へ伸びた口の中は、黒い空洞
    {
        double nod = p.head + p.lean * .5; P c = Off(T(cx - Mix(5, 1, o), 95), -Math.Sin(nod) * 7, -Math.Max(0, nod) * 9); if (c.y > GroundY - 8) c.y = GroundY - 8;
        for (int y = 6; y <= 17; y++) for (int x = -13; x <= 14; x++) { int X = Round(c.x) + x, Y = Round(c.y) + y; if (x * x / 190.0 + (y - 6) * (y - 6) / 121.0 < 1 && X >= 0 && X < W && Y >= 0 && Y < H) { int i = ((H - 1 - Y) * W + X) * 4; if (Pixels[i + 3] != 0) for (int j = 0; j < 3; j++) Pixels[i + j] = (byte)(Pixels[i + j] * .55); } }   // 頭巾が胸に落とす影
        for (int ring = 0; ring < 2; ring++) for (int k = 0; k < 11; k++) { int i = (k & 1) == 0 ? k / 2 : 10 - k / 2; double g = (i / 10.0 - .5) * 3.3 + Mix(.55, .1, o), h = Hash(i, 71 + ring); Tuft(Off(c, 2 + Math.Sin(g) * (5 - ring * 2), 1 + Math.Cos(g) * 4), Math.PI - g * 1.05 - .22, (ring == 0 ? 16 : 12.5) * (.8 + .4 * h), 3.6, 2.6 + ring * .7 - (g > .7 ? 1 : 0), i * 3 + 90 + ring * 40); }   // 頭の上から後ろへ逆立つ毛
        Antenna(Off(c, 5, 8), 1, p.ba);
        double fx = Mix(-5, -2, o), tx = Mix(.34, .08, o) + nod * .25, cs = Math.Cos(tx), sn = Math.Sin(tx);   // 口の向き
        for (int y = -14; y <= 14; y++) for (int x = -14; x <= 14; x++)
        {
            double X = x * cs - y * sn, Y = x * sn + y * cs, w = Y < 0 ? 10.5 * Math.Sqrt(Math.Max(0, 1 - Y * Y / 110)) : 10.5 - Y * .42, n = (Hash(Math.Floor((X + 30) / 2.4), 7) - .5) * 2.6; if (Math.Abs(X) > w || Y > 9.5 + n) continue;
            double v = 3.9 - X * .09 - Y * .05 + (Hash(Math.Floor((X + 30) / 1.6), Math.Floor((Y + 30) / 6)) > .62 ? .6 : -.2) - (X > w - 2 ? 1.3 : 0); if (Y > 8 + n) v = 4.4;
            double q = (X - fx * .5) * (X - fx * .5) / 34 + (Y - 3.4) * (Y - 3.4) / (Y < 3.4 ? 40 : 30); if (q < 1) v = -1; else if (q < 1.35) v = X + Y < 2 ? 4.6 : 1.4;
            Put(Round(c.x) + x, Round(c.y) + y, v < 0 ? Pick(Void, Y > 5 && p.light > .5 ? 2.2 : .3) : Pick(Fur, v));
        }
        Antenna(Off(c, -4, 9), -1, p.ba); Eye = Eye2 = Off(c, fx * .5, -3);
    }
    void Flame(P c, double light, double drop)
    {
        keep = true; Strand(Off(c, 0, -2), Off(c, 0, -7), 0, 1.4, 1.6, Fur, 3); if (light > .04)
        {
            double h = 5 + 15 * light, w = 1.7 + 1.9 * light; P b = Off(c, 0, -1);
            for (int y = 0; y <= h; y++) { double u = y / h, r = w * Math.Pow(Math.Sin(Math.PI * Math.Min(1, .22 + u * .78)), .9), sx = Math.Sin(u * 3 + swing) * u * 1.3; for (int x = Round(-r); x <= r; x++) { double d = Math.Abs(x) / Math.Max(.6, r); Put(Round(b.x + sx + x - .5), Round(b.y - y - .5), Pick(Fire, 3.6 - d * 2.2 - (u > .75 ? 1.2 : 0) + (u < .15 ? -1 : 0))); } }
        }
        keep = false;
    }
    void Lit(P c, double light)   // 火に近い所ほど暖かく照らされる（段で）
    {
        if (light < .05) return; double reach = 16 + 34 * light;
        for (int y = Math.Max(0, (int)(c.y - reach)); y <= Math.Min(H - 1, c.y + reach); y++) for (int x = Math.Max(0, (int)(c.x - reach)); x <= Math.Min(W - 1, c.x + reach); x++)
        {
            int k = (H - 1 - y) * W + x, i = k * 4; if (Pixels[i + 3] == 0 || Keep[k] != 0) continue; double dx = x - c.x, dy = y - c.y + 4, d = 1 - Math.Sqrt(dx * dx + dy * dy) / reach; if (d <= 0) continue; double f = Math.Ceiling(d * d * 5 - .3) / 5 * (.35 + .65 * light); if (f <= 0) continue;
            Pixels[i] = B(Pixels[i] * (1 + f * .75) + 30 * f); Pixels[i + 1] = B(Pixels[i + 1] * (1 + f * .32) + 10 * f); Pixels[i + 2] = B(Pixels[i + 2] * (1 - f * .25));
        }
    }
}
