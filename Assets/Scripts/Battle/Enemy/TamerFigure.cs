using System;

// ★ 2026-12-26 半魔族の獣使いクルト（怪物ごっこの面・1 本角。1 章 12 面のボス）
//   見える姿：村の毛布を外套にした、細身の青年。子どもたちが木の皮と葉で作った面。本物の角が 1 本だけ、面の切り欠きから出ている。角の無い側には白い花
//   本当の姿：友達を逃がすために一人で戻ってきた子（顔・肌・足は描かない）
//   獣使いの笛：胸の笛を面の口へ当て、反って息を吸う → 吹く。外套と葉が風に流れる
//   半魔の目覚め：胸を押さえて震え、拍ごとに面へひびが入る → 角の側だけ割れて角が伸び、両腕と外套を広げて道をふさぐ（倒れるまで）
//   Pose：hy＝背（20 がふつう）、bx・by＝前の手（前・高さ）、dy＝指の開き（0〜10）、nx・ny＝本の手（右・高さ）、draw＝本の開き（0〜1）、
//         fx＝笛（0＝胸に下がる、10＝口）、fy＝風（0〜10）、open＝外套の広がり（0〜1）、ba＝角の伸び（0〜1）、dx＝面のひび（0〜8、10＝割れた）、light＝目の光、head＝うなずき
public class TamerFigure : BrushFigure
{
    public override float ShadowWidth => 78f;
    public override bool Heavy => true;
    public override bool HasDeathAct => true;
    public override float DropAt => (float)DeadDrop;
    public override float FadeFrom => 4.4f;
    public override bool OwnSize => true;
    public override bool SoftTurn => true;
    protected override double Stride => 15;
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;
    const double Front = .61;
    static readonly Rgb[] Wool = Ramp(0x21161b, 0x3c2a2f, 0x594143, 0x775a57, 0x977871, 0xb8998e), Bark = Ramp(0x20140f, 0x41291f, 0x624234, 0x825a47, 0x9f745d, 0xbd937a), Reed = Ramp(0x2c1c17, 0x6a4a3a, 0x9c7759, 0xc7a27c, 0xe2c6a0), Leaf = Ramp(0x1e1a17, 0x353027, 0x504a37, 0x6c6648, 0x8b8360, 0xaaa07c),
        Linen = Ramp(0x3a2c2b, 0x745e57, 0xa58f80, 0xcdb9a5, 0xe8dac6, 0xf6eedf), Horn = Ramp(0x1d1415, 0x3c2b29, 0x5d4640, 0x80655a, 0xa58877, 0xcbb09c), Blue = Ramp(0x1c2130, 0x2f3a4e, 0x43536b, 0x596b85, 0x7687a0), Cover = Ramp(0x14170f, 0x282f1c, 0x3e492b, 0x57643c, 0x7b8455),
        Void = Ramp(0x08060a, 0x120d12, 0x1f171d), Petal = Ramp(0x8d8378, 0xc9c0b2, 0xece6da, 0xfffdf4), Glow = Ramp(0x7a8184, 0xc3cbc8, 0xf0efe4, 0xffffff),
        Warm = Ramp(0x6b2f1c, 0xa9572a, 0xe0934a, 0xf7c987, 0xffecc4);

    static readonly Pose Calm = new Pose { hy = 20, bx = 10, by = 63, dy = 1, nx = 7, ny = 39, head = .12 };
    static readonly Pose Ready = new Pose { hy = 20, bx = 34, by = 58, dy = 7, nx = 25, ny = 58, book = 1, head = .02, lean = .05, open = .28, dx = 3 };
    static readonly Pose Wall = new Pose { hy = 20.5, bx = 50, by = 78, dy = 10, nx = 43, ny = 66, book = 1, head = -.06, open = 1, ba = 1, dx = 10, light = 1 };

    // 吹く技の 3 節（構えの進みの中の時刻）。3 節とも短く吹き、放つ時に長く吹く
    public static readonly double[] Beats = { .22, .48, .74 };
    public const double BeatLength = .66;   // 1 拍の秒
    public override Shot Motion(in Input i)
    {
        if (i.dead >= 0) return Fallen(i);
        cut = i.demon ? 3 : 0; warm = 0;
        Pose rest = i.demon ? Wall : i.awake ? Ready : Calm; Shot o = new Shot { yaw = Front, pose = rest };
        if (i.entering) return Enter(i.enter, i.time);
        if (i.reeled >= 0)   // 崩された：笛が口から外れてよろめく → 片膝をつき、ずれた面を手で押さえる
        {
            double r = i.reeled; o.pose = Calm; o.pose.dx = rest.dx; o.pose.ba = rest.ba; o.pose.light = rest.light * .4; o.pose.stow = r < .5 ? 1 : 0;
            if (r < .16) { o.pose.hy = 20; o.pose.lean = -.24; o.pose.head = -.42; o.pose.bx = 38; o.pose.by = 88; o.pose.dy = 10; o.pose.nx = 30; o.pose.ny = 56; o.pose.fy = 7; o.sway = -11; o.speed = Snap; }
            else if (r < .5) { o.pose.hy = 13; o.pose.lean = .2; o.pose.head = .6; o.pose.bx = 26; o.pose.by = 50; o.pose.dy = 9; o.pose.nx = 18; o.pose.ny = 40; o.sway = 6; o.speed = Quick; }
            else { double b = Math.Sin(r * 4.4); o.pose.hy = 10.5 + .5 * b; o.pose.lean = .13; o.pose.head = .36 + .03 * b; o.pose.bx = 14; o.pose.by = 84 + b; o.pose.dy = 8; o.pose.nx = 15; o.pose.ny = 38; o.sway = 1.5 * b; o.speed = Normal - 5; }
            return o;
        }
        if (i.grip >= 0) return Wound(i.grip, i.tolls > 0);
        if (i.burst > 0) return Throb(i);
        if (i.sinceBurst < 1.3)   // 割れる：反り上がって毛布が開く → 両腕を広げて立ちはだかる（決め）
        {
            o.pose = Wall; if (i.sinceBurst < .3) { o.pose.hy = 22.5; o.pose.lean = -.14; o.pose.head = -.34; o.pose.by = 92; o.pose.ny = 80; o.pose.fy = 8; o.sway = 10; o.speed = Snap; } else { o.pose.hy = 21.2; o.pose.fy = 4; o.speed = Normal; } return o;
        }
        if (i.flute > 0 || i.sinceFlute < 1.8)   // 獣使いの笛：本を腰へ預け、笛を口へ → 拍に合わせて左右へ揺れながら吹く
        {
            Play(ref o, i.flute > 0 ? Clamp(i.flute * 5) : 1); if (i.demon) { o.pose.ba = 1; o.pose.dx = 10; o.pose.light = 1; } else if (i.awake) o.pose.dx = 3;
            if (i.flute > 0) { double u = (i.flute - Beats[0]) / (Beats[1] - Beats[0]); Dance(ref o, u, Ease((u + .9) / .9)); }
            else { double s = i.sinceFlute; Dance(ref o, 3 + s / BeatLength, 1.15 * Ease((1.9 - s) / .6)); o.pose.fy += 2 * Ease(s / .3) * Ease((1.5 - s) / .5); if (s > 1.35) Lower(ref o, (s - 1.35) / .4); }
            return o;
        }
        if (i.aiming)   // 手引書：本を開き、手をページにのせる → 前へ払って 1 枚目 → 払い返して 2 枚目（0.2 秒おき。葉がはがれて球になる）
        {
            double a = Clamp(i.want, -.4, 1.2), s = i.sinceRelease; bool wind = i.pull >= .02; double q = Ease(i.pull * 1.5);
            if (i.demon)   // 目覚めた後：道をふさいだまま、広げた腕を振って葉を放つ（ページは風でめくれる）
            {
                if (wind) { o.pose.bx = Mix(50, 56, q); o.pose.by = Mix(78, 99, q); o.pose.lean = -.09 * q; o.pose.head = -.06 - .1 * q; o.pose.hx = -2 * q; o.pose.fy = 1 + q; o.sway = 3 * q; o.speed = Normal; }
                else if (s < .17) { o.phase = Math.Min(.93, .12 + s * 5.4); o.pose.bx = 20; o.pose.by = 58 - 12 * a; o.pose.lean = .15; o.pose.head = .1; o.pose.hx = 4; o.pose.fy = 6; o.sway = -9; o.speed = Snap; }
                else if (s < .5) { o.phase = Math.Max(0, .9 - (s - .17) * 4.6); o.pose.bx = 60; o.pose.by = 70; o.pose.lean = .02; o.pose.fy = 5; o.sway = 7; o.speed = Snap; }
                else { o.pose.fy = 2; o.speed = Normal; }
                return o;
            }
            o.pose.book = 1; o.pose.nx = Mix(22, 27, q); o.pose.ny = Mix(54, 58, q); o.pose.open = Math.Max(rest.open * .8, .4); o.pose.dy = 9; o.pose.head = .1; o.pose.dx = rest.dx;
            if (wind) { o.pose.bx = Mix(30, -27, q); o.pose.by = Mix(64, 74, q); o.pose.lean = -.06 * q; o.pose.hx = -3 * q; o.pose.fy = 1; o.sway = 2 * q; o.speed = Normal; }
            else if (s < .17) { o.phase = Math.Min(.93, .12 + s * 5.4); o.pose.bx = 49; o.pose.by = 74 - 18 * a; o.pose.lean = .17; o.pose.hx = 4; o.pose.fy = 6; o.sway = -8; o.speed = Snap; }
            else if (s < .5) { o.phase = Math.Max(0, .9 - (s - .17) * 4.6); o.pose.bx = 4; o.pose.by = 86; o.pose.lean = -.03; o.pose.hx = -1; o.pose.fy = 4; o.sway = 6; o.speed = Snap; }
            else { o.pose.bx = 24; o.pose.by = 66; o.pose.fy = 2; o.speed = Normal; }
            return o;
        }
        if (i.walking)   // 静かに歩く。裾がすべる
        {
            double u = i.distance / Stride * Math.PI, s = Math.Sin(u); o.pose.lean += .05; o.pose.hx = 1.2 * s; o.pose.hy += .35 * Math.Cos(u * 2); o.pose.fy = 1.6 + .8 * s; o.pose.head += .03 * s; if (i.demon) o.pose.open = .82; o.pose.by += 1.2 * s; o.sway = 2.6 + 2 * s; o.speed = Normal; return o;
        }
        o.speed = Slow; double t = i.idle % 7, br = Math.Sin(i.idle * (i.demon ? 2.6 : 1.5)); o.pose.hy += (i.demon ? .8 : .35) * br; if (i.demon) { o.pose.head += .05 * br; o.pose.by += 1.6 * br; o.pose.ny += 1.4 * br; } o.pose.open += .03 + .03 * br; o.sway = 1.4 * Math.Sin(i.idle * 1.5 - .7); o.pose.fy = .8 + .6 * br;
        if (!i.demon && t > 2.6 && t < 4.4) { o.pose.head += i.awake ? -.12 : .2; if (!i.awake) o.pose.by += 2; }   // 笛に目を落とす
        else if (t > 5.4 && t < 5.9) { o.pose.fy = 4; o.sway = 4; o.speed = Normal; }                              // 風が葉を揺らす
        return o;
    }

    // HP 2/3：のけぞる → 割れた面に手をやる → 前へ出ようとする獣を片手で止める（獣がいなければ、友達の逃げた奥を確かめる）→ 自分が一歩前へ出る
    public const double WoundTouch = .16, WoundStop = .62, WoundStep = 1.2, WoundEnd = 1.8;
    static Shot Wound(double r, bool beasts)
    {
        Shot o = new Shot { yaw = Front, pose = Ready, speed = Quick }; o.pose.dx = r < .06 ? 0 : 3;
        if (r < WoundTouch) { o.pose.hy = 20.5; o.pose.lean = -.22; o.pose.head = -.4; o.pose.bx = 34; o.pose.by = 86; o.pose.dy = 10; o.pose.nx = 30; o.pose.ny = 54; o.pose.fy = 7; o.sway = -10; o.speed = Snap; }
        else if (r < WoundStop) { o.pose.hy = 17.4; o.pose.lean = .13; o.pose.head = .42; o.pose.bx = 13; o.pose.by = 85; o.pose.dy = 8; o.pose.nx = 17; o.pose.ny = 44; o.pose.open = .1; o.pose.book = .5; o.sway = 4; }
        else if (r < WoundStep) { o.pose.hy = 19.4; o.pose.wear = beasts ? .3 : 1; o.pose.lean = -.02; o.pose.head = beasts ? .08 : -.02; o.pose.bx = beasts ? 53 : 40; o.pose.by = beasts ? 55 : 62; o.pose.dy = 10; o.pose.open = .5; o.pose.fy = 1.5; o.sway = 2; o.speed = beasts ? Quick : Normal; }
        else { o.pose.hy = 21.3; o.pose.lean = .1; o.pose.head = -.08; o.pose.bx = 45; o.pose.by = 74; o.pose.dy = 9; o.pose.nx = 30; o.pose.ny = 60; o.pose.open = .72; o.pose.fy = 3.5; o.sway = 5; o.speed = Normal; }
        return o;
    }

    // HP 1/3 半魔の目覚めの構え：毛布をかき合わせて胸を押さえる。鼓動 3 回。1 回ごとに、村の人が縫った継ぎ目が温かく光って持ちこたえ、糸が切れる
    public static readonly double[] Pulse = { .3, .58, .82 };
    Shot Throb(in Input i)
    {
        int n = 0; while (n < 3 && i.burst >= Pulse[n]) n++;
        double from = n == 0 ? 0 : Pulse[n - 1], to = n < 3 ? Pulse[n] : 1, k = Clamp((i.burst - from) / (to - from)), shake = .35 + n * .45 + .5 * k; cut = n; warm = n < 3 ? Ease(k * 1.25) : 0;
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Quick }; o.pose.stow = 1; o.pose.bx = 5; o.pose.by = 61; o.pose.dy = 6; o.pose.nx = 2; o.pose.ny = 50; o.pose.dx = 3 + n * 1.7; o.pose.ba = n * .1; o.pose.light = n * .25;
        if (n > 0 && k < .32) { o.pose.hy = 20.4 + n * .3; o.pose.lean = -.03 - n * .02; o.pose.head = -.1 - n * .05; o.pose.open = .16 + n * .1; o.pose.fy = 3 + n; o.sway = 6; o.speed = Snap; }   // どくん：体が持ち上がる
        else { o.pose.hy = 17.6 - n * .5; o.pose.lean = .18 + n * .03; o.pose.head = .4 + .07 * n; o.pose.fy = n * .8; o.pose.hx = .8 * shake * Math.Sin(i.time * 47); o.sway = 1.6 * shake * Math.Sin(i.time * 31); }
        return o;
    }
    // 両手で笛を口へ。先に本を腰の紐へ預け（k 0〜0.4）、それから両手で運ぶ
    static void Play(ref Shot o, double k)
    {
        double a = Ease(k / .4), b = Ease((k - .35) / .65); Pose p = Calm; p.stow = k > .3 ? 1 : 0; p.fx = 10 * b; p.bx = Mix(10, 32, b); p.by = Mix(63, 75, b); p.nx = Mix(Mix(7, 12, a), -15, b); p.ny = Mix(Mix(39, 43, a), 78, b); p.dy = 1; p.head = Mix(.12, 0, b); o.pose = p; o.speed = Normal;
    }
    // 吹き終わり：笛が胸へ戻り、手が腰の本へ下りる（本はまだ腰）
    static void Lower(ref Shot o, double k) { Pose p = Calm; p.stow = 1; p.nx = 12; p.ny = 43; p.fy = 2; p.dx = o.pose.dx; p.ba = o.pose.ba; p.light = o.pose.light; o.pose = p; o.speed = 14; }
    // 拍に合わせて揺れる：1 拍ごとに左右へ体重を移し、拍の間で伸び上がる。笛の先も一緒に上下する。u：拍（整数で拍の頭）
    static void Dance(ref Shot o, double u, double k)
    {
        k = Clamp(k, 0, 1.2); double c = Math.Cos(Math.PI * u), up = -Math.Cos(2 * Math.PI * u);
        o.pose.lean = .13 * k * c; o.pose.hx = -3 * k * c; o.pose.head = -.03 * k - .13 * k * Math.Cos(Math.PI * u - .55); o.pose.hy = 20.2 + .95 * k * up; o.pose.by += 3.4 * k * Math.Sin(2 * Math.PI * u - .6);
        o.pose.fy = 1.5 + 2.3 * k * (.6 + .4 * Math.Sin(Math.PI * u)); o.sway = -5 * k * Math.Sin(Math.PI * u); o.speed = 18;
    }

    // 登場（BossEntranceAct.BeastCall の時刻。2026-12-27 2 回目 §37-2）：
    //   出た時から、友達が逃げた奥を気にして背を向けている → 近づく気配に、はっと止まる → ゆっくり正面へ向き直る → うつむいて胸の笛を手に取り、握りしめる → 顔を上げ、口へ運ぶ → 揺れながら吹く（決め）
    public const double EnterHear = .7, EnterTurn = 1.05, EnterTake = 1.95, EnterVow = 2.5, EnterRaise = 2.95, EnterLit = 3.75, EnterDown = 5.75, EnterLength = 6.35;
    static Shot Enter(double t, double time)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Normal }; o.pose.bx = 15; o.pose.by = 43; o.pose.dy = 6;   // 笛はまだ握っていない
        if (t < EnterHear) { double s = Math.Sin(time * 2.3); o.pose.wear = 1.86 + .14 * s; o.pose.head = .1 * Math.Sin(time * 2.3 + .5); o.pose.lean = .03 * s; o.pose.hx = 1.5 * s; o.pose.hy = 20 + .4 * Math.Sin(time * 4.6); o.pose.fy = 1 + .5 * s; o.sway = 2 * s; o.speed = Slow; }
        else if (t < EnterTurn) { o.pose.wear = 1.9; o.pose.hy = 21.2; o.pose.head = -.04; o.speed = Quick; }
        else if (t < EnterTake) { double q = Ease((t - EnterTurn) / .8); o.pose.wear = 1.9 * (1 - q); o.pose.head = .06; o.pose.hy = 20.4; o.pose.fy = 1 + 3 * Math.Sin(q * Math.PI); o.sway = -5 * Math.Sin(q * Math.PI); }
        else if (t < EnterVow) { double q = Ease((t - EnterTake) / .4); o.pose.head = .4 * q; o.pose.hy = 20 - 1.3 * q; o.pose.lean = .05 * q; o.pose.bx = Mix(15, 10, q); o.pose.by = Mix(43, 61, q); o.pose.dy = q > .7 ? 1 : 6; }
        else if (t < EnterRaise) { o.pose = Calm; o.pose.hy = 21; o.pose.head = -.07; o.pose.by = 65; o.pose.fy = 1.5; o.speed = 13; }
        else if (t < EnterDown) { Play(ref o, Clamp((t - EnterRaise) / .55)); double u = (t - EnterLit) / BeatLength; Dance(ref o, u, Ease((u + .9) / .9)); if (t < EnterLit - .3) o.pose.hy += .5; if (t > EnterLit) o.pose.fy += 2 * Ease((t - EnterLit) / .3); }
        else Lower(ref o, 1);
        return o;
    }

    // 倒れる（EnemyDeathEffect の LastCast と合わせる）：腕が下りる → もう一度、笛を口へ → 息を入れても音は出ない → 笛が落ちる → 道をふさいだまま座りこむ → 角が縮み、面の半分と花が残る
    public const double DeadBreath = 1.95, DeadDrop = 2.55, DeadSit = 2.95, DeadHowl = 3.2;
    static Shot Fallen(in Input i)
    {
        double t = i.dead; Shot o = new Shot { yaw = Front, pose = Calm, speed = Normal }; Pose keep = i.demon ? Wall : i.awake ? Ready : Calm;
        if (t < .16) { o.pose = keep; o.pose.lean = -.16; o.pose.head = -.3; o.pose.fy = 5; o.sway = -8; o.speed = Snap; }
        else if (t < .85) { o.pose.hy = 17; o.pose.head = .45; o.pose.lean = .12; o.pose.by = 46; o.pose.bx = 16; o.pose.dy = 5; o.pose.stow = t > .5 ? 1 : 0; o.pose.nx = 12; o.pose.ny = 43; o.pose.open = .12; o.sway = 3; o.speed = 14; }
        else if (t < DeadDrop)
        {
            double q = Clamp((t - .85) / .85), b = Ease((t - DeadBreath + .3) / .3) * Ease((DeadDrop - .1 - t) / .3); Play(ref o, q); o.pose.stow = 1; o.pose.hy = 17.3 + .7 * Ease(q) + 1.5 * b; o.pose.head = Mix(.4, .1, Ease(q)) - .08 * b; o.pose.lean = .1 - .07 * b; o.pose.hx = .35 * Math.Sin(t * 38) * q; o.pose.fy = .6; o.speed = 14;
        }
        else
        {
            bool sat = t >= DeadSit; o.pose.hy = sat ? 6 : 14; o.pose.head = sat ? t < 3.5 ? .55 : .82 : .5; o.pose.lean = sat ? .1 : .14; o.pose.bx = sat ? 45 : 34; o.pose.by = sat ? 34 : 52; o.pose.nx = sat ? 41 : 26; o.pose.ny = sat ? 32 : 44; o.pose.dy = 6; o.pose.open = .7; o.pose.drop = Math.Min(1, .6 + (t - DeadDrop) * 1.1); o.sway = sat ? 0 : 4; o.speed = sat ? 11 : Normal;
        }
        o.pose.ba = keep.ba * (1 - Ease((t - 3) / .8)); o.pose.dx = keep.dx; o.pose.light = t < DeadDrop ? keep.light * (.75 - .2 * t) : 0; return o;
    }

    public P HornTip; readonly P[] seams = new P[3]; public P SeamAt(int k) => seams[k]; int cut; double warm;   // 角の先・継ぎ目の真ん中・切れた糸の数・次に切れる継ぎ目の光
    public P Tip, BookAt;   // 笛の先・本の真ん中
    double tall, lean, shift, swing, flipping;
    P T(double x, double y) { double low = Clamp(1 - y / 90), Y = y * tall; return new P(CenterX + x * (1 + (1 - tall) * .45 * low) - Math.Sin(lean) * Y * .8 - shift * (1 - low * .6) + swing * low * .8, GroundY - Y + x * .03); }
    P[] Q(params double[] v) { P[] r = new P[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = T(v[i * 2], v[i * 2 + 1]); return r; }
    static P Off(P a, double x, double y) => new P(a.x + x, a.y - y);
    void Leaflet(P a, double ang, double len, double wide, double tone, double seed) => Feather(a, Math.Sin(ang), Math.Cos(ang), len, wide, Leaf, tone, seed);   // ang：0＝真下、正＝右

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out swing); flipping = shot.phase; tall = Math.Max(.1, .25 + .75 * p.hy / 20); lean = p.lean; shift = p.hx; double side = Clamp(Math.Cos(Yaw) / Math.Cos(Front), -1, 1.1), o = Clamp(p.open), w = Clamp(p.fy / 10), z = .35 + .65 * tall, play = Clamp(p.fx / 10); double Z(double a, double b) => Mix(a, b, o);
        P hand = new P(CenterX - p.bx * side - p.hx, GroundY - p.by * z), bookHand = new P(CenterX + p.nx * side - p.hx, GroundY - p.ny * z), c = Off(T(-3, 95), -Math.Sin(p.head) * 9, -Math.Max(0, p.head) * 9 + Math.Min(0, p.head) * 1); if (c.y > GroundY - 12) c.y = GroundY - 12;
        bool held = p.drop < .5; look = Clamp(p.wear, 0, 2); double back = Clamp(look - 1), stow = Clamp(p.stow), bk = Clamp(p.book); lift = (p.by - 75) * 1.1;
        if (back > 0) { double m = Math.Cos(Math.PI * back); hand = new P(CenterX - p.bx * side * m - p.hx, hand.y); bookHand = new P(CenterX + p.nx * side * m - p.hx, bookHand.y); }
        if (play > 0 && held) { double g = Ease(play); hand = Lerp(hand, Off(Lerp(Off(c, -2, -9), Off(c, -43, -21 + lift), .7), 0, -2), g); bookHand = Lerp(bookHand, Off(Lerp(Off(c, -2, -9), Off(c, -43, -21 + lift), .3), 0, -2), g); }
        P bookAt = Lerp(Lerp(Off(bookHand, -2, 2), Off(bookHand, 2, 7), bk), T(12 * side + w * 2, 41), Ease(stow)); double bookTilt = Mix(Mix(-.1, .1 - p.lean, bk), .12 + swing * .01, stow), bookSize = Mix(1, .86, stow);
        BookAt = bookAt;
        void Book() { if (bk < .08) Closed(bookAt, bookTilt, bookSize); else Opened(bookAt, bookTilt, flipping, bk); }
        Muzzle = Off(hand, -5, 1); fl = swing * .5; capeOpen = Math.Max(o, play * .7);
        // 広げた外套の裏：腕から垂れる
        if (o > .05)
        {
            Cloth(Wool, 1.5, 21, 5, 12, .7, .7, Blend(o, Q(-10, 78, -14, 76, -16, 70), Q(-8, 82, -26, 84, -47, 76)), Blend(o, Q(-14, 12, -20, 10, -25, 12), Q(-12, 8, -42, 7, -67, 34 + fl)), new[] { .7, .6, 2.6 });
            Cloth(Wool, 1.5, 27, 5, 12, .7, .8, Blend(o, Q(8, 78, 14, 77, 18, 70), Q(8, 82, 27, 82, 45, 66)), Blend(o, Q(14, 10, 24, 8, 34, 10), Q(16, 8, 50, 8, 78, 32 - fl)), new[] { .62, .66, 3, .85, .5, 1.8 });
        }
        // 風に流れる後ろの布
        if (w > .12) { double e = Ease(w); Cloth(Wool, 1.6, 33, 2.5, 14, .75, .5, Q(6, 70, 14, 58, 18, 40), Blend(e, Q(24, 44, 27, 28, 28, 14), Q(66, 46 + fl, 76, 32 + fl, 74, 16)), new[] { .5, .6, 2 }); Cloth(Wool, 2.2, 35, 2, 13, .75, .5, Q(4, 86, 14, 80, 18, 64), Blend(e, Q(18, 62, 22, 52, 24, 44), Q(56, 72 + fl, 67, 62 + fl, 66, 48 + fl))); }
        // 毛布の裾：右奥へ引く
        Cloth(Wool, 2.1, 41, 5, 11, .55, .9, Q(-13, 72, -2, 82, 10, 80, 17, 70), Blend(o, Q(-21, 6, -7, 0, 13, 1, 40 + w * 16, 7 + w * 5), Q(-42, 9, -14, 0, 22, 1, 52, 10)), new[] { .8, .74, 2.2 });
        Cloth(Wool, 2.7, 43, 2.2, 9, .75, .4, Q(-12, 74, -6, 80, 0, 80), Blend(o, Q(-22, 14, -15, 4, -6, 10), Q(-34, 13, -20, 5, -7, 9)));
        Cloth(Wool, 2.6, 47, 2.6, 9, .75, .9, Q(-1, 80, 8, 82, 16, 74), Blend(o, Q(-5, 7, 8, 2, 25 + w * 6, 9), Q(-6, 6, 12, 2, 32, 8)));
        Seam(1, T(Z(-2, -4), 66), T(Z(-5, -9), 13), 9); Patch(T(Z(8, 9), 22), Z(9, 11), 12 * Clamp(.25 + tall * .8));
        if (back > .4) { Flute(p, c, play); Arm(T(14, 76), bookHand, 5, false, 1, 57); Book(); Arm(T(-11, 76), hand, 11, false, p.dy, 61); }
        else if (stow > .5 && held) { Strand(T(9 * side, 78), Off(bookAt, -1, 7), 1.5, .7, .7, Bark, 1.5); Book(); }   // 本は腰の紐に
        // 肩の布
        P[] rs = Q(-1, 88, 10, 89, 18, 78);
        Cloth(Wool, 3.1, 53, 2.6, 9, .55, .9, rs, Blend(o, Q(5, 54, 18, 38, 29 + w * 12, 30 + w * 14), Q(5, 58, 26, 46, 50, 48 - fl)), new[] { .66, .66, 1.8 }); Seam(2, T(6, 84), T(Z(15, 27), Z(42, 54)), 6);
        if (back <= .4) Flute(p, c, play);
        // 本の手（後ろの手）
        P rsh = T(14, 76);
        if (back > .4 || stow > .5 && held) { } else if (!held) Arm(rsh, bookHand, 5, false, p.dy, 57); else { Arm(rsh, bookHand, Mix(8, -7, bk), true, 0, 57); Book(); if (stow < .25) Knuckles(bookHand, bk > .5); }
        
        if (back <= .4) Arm(T(-11, 76), hand, Mix(11, 14, play), false, p.dy, 61);
        if (back <= .4 && stow > .5 && held) Arm(T(9, 74), bookHand, Mix(6, 15, play), false, 1, 57);
        if (back > .02)   // 背中：毛布が 1 枚で覆う。向き直るにつれて右へ引いていく
        {
            double l = Mix(15, -16, Ease(back)); Cloth(Wool, 2.9, 63, 4.5, 12, .6, .7, Q(l * .8, 86, Mix(16, 1, back), 90, 16, 84), Q(l * 1.25, 9 + fl * .3, Mix(20, 2, back), 4, 27, 10), new[] { .5, .7, 2, .8, .5, 1.6 });
        }
        Mane(c, w, p.head); mir = Math.Cos(Math.PI / 2 * look); Hornlet(Off(c, 0, 0), p.ba, p.head); Mask(c, p.head * .55 + .05, p.dx, p.light); if (look > .1) Nape(c, look); Bouquet(Off(c, -9.5 * mir, 12.5 - Math.Min(look, 1)));
        Outline();
    }

    double mir = 1, lift;   // 角と花：後ろから見ると左右が入れ替わる／笛の先の上下
    double look;   // 奥を振り返る（1＝面が向こうへ回り、手前は葉だけ）
    void Nape(P c, double k) { k = Math.Min(k, 1.75); for (int r = 0; r < 4; r++) for (int j = 0; j < 4; j++) { double h = Hash(r + 9, j + 21); Leaflet(Off(c, -11 + j * 4.2 * k - (1 - k) * 3 + (r & 1) * 2, 11 - r * 6.5), -.35 + j * .12 + (h - .5) * .4, 10 + 3 * h, 3.4, 2.1 + (h > .6 ? .8 : 0) + (j == 0 ? .5 : 0), r * 5 + j + 200); } }
    void Patch(P a, double wide, double high)   // 青い布の継ぎ。粗い糸で縫ってある
    {
        P b = Off(a, wide, .8), d = Off(a, wide + 1.2, -high), e = Off(a, .4, -high + .6); Area(Blue, (x, y) => 2.7 - (x - a.x) * .07 + (((x * 3 + y) / 5 & 1) == 0 ? .5 : 0), a, b, d, e); keep = true;
        P[] k = { a, b, d, e, a }; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { P q = Lerp(k[i], k[i + 1], (j + .5) / 4); Put(Round(q.x), Round(q.y), Linen[2]); Put(Round(q.x) + (i % 2 == 0 ? 0 : 1), Round(q.y) + (i % 2 == 0 ? 1 : 0), Linen[1]); }
        keep = false; seams[0] = Off(a, wide * .5, -high * .5); if (cut == 0 && warm <= .02) return;
        if (cut == 0) { for (int i = 0; i < 4; i++) { Strand(k[i], k[i + 1], 0, .5, .5, Warm, 1 + 2.4 * warm); for (int j = 0; j < 3; j++) { P q = Lerp(k[i], k[i + 1], (j + .5) / 3); Strand(Off(q, -1.4, 1), Off(q, 1.4, -1), 0, .6, .6, Warm, 1.6 + 3 * warm); } } return; }
        Area(Void, (x, y) => .8, Off(a, 1, 0), Off(b, -.5, 0), Off(b, .3, -4.5), Off(a, 1.2, -2.2)); for (int j = 0; j < 4; j++) { P q = Lerp(a, b, (j + .5) / 4); Strand(q, Off(q, 1.2 + fl * .3 + (j & 1), 3 + (j & 1) * 1.5), 1, .5, .4, Linen, 2.6); }   // 上の糸が切れて、口が開いた
    }
    // 毛布の継ぎ目。ふだんは縫い目だけ → 切れる前に温かく光って張る → 切れると口が開き、短い糸が残る
    void Seam(int k, P a, P b, int n)
    {
        seams[k] = Lerp(a, b, .5); double dx = b.x - a.x, dy = b.y - a.y, L = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), ux = dy / L, uy = -dx / L, g = cut == k ? warm : cut < k ? warm * .3 : 0; bool open = cut > k;
        Strand(a, b, 1, open ? 1.1 : .5, open ? 1.5 : .5, g > .02 ? Warm : open ? Void : Wool, g > .02 ? .6 + 2 * g : open ? .8 : 1);
        for (int j = 0; j < n; j++)
        {
            P q = Lerp(a, b, (j + .5) / n); double h = Hash(j, k + 71), w = 1.9 + .5 * g;
            if (open) { double s = (j & 1) == 0 ? 1 : -1; P e = new P(q.x + ux * 1.6 * s, q.y + uy * 1.6 * s); Strand(e, new P(e.x + ux * (1.5 + 2 * h) * s + fl * .35, e.y + uy * s + 2 + 2.5 * h), s, .5, .4, Linen, 2.4 + h); }
            else Strand(new P(q.x - ux * w, q.y - uy * w - .6), new P(q.x + ux * w, q.y + uy * w + .6), 0, g > .4 ? .7 : .5, .5, g > .02 ? Warm : Linen, g > .02 ? 1.6 + 3 * g : 1.5 + h * .6);
        }
    }
    double capeOpen, fl; void Cape() { P[] ls = Q(-13, 80, -4, 88, 5, 88); double o = capeOpen; Cloth(Wool, 3.3, 59, 2.4, 8, .6, .4, ls, Blend(o, Q(-22, 58, -14, 60, -1, 68), Q(-32, 66 + fl, -17, 57, 0, 66)), new[] { .3, .7, 1.4 }); }
    // 腕：毛布の袖から、麻布を巻いた前腕。hold なら指は描かない（本の下に Knuckles）
    void Arm(P sh, P h, double sag, bool hold, double fingers, int seed)
    {
        P el = new P(Mix(sh.x, h.x, .5) - (seed == 61 ? 9 * Clamp(1 - (sh.x - h.x + 4) / 24) : 0), Mix(sh.y, h.y, .5) + sag); double dx = h.x - el.x, dy = h.y - el.y, L = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)); dx /= L; dy /= L;
        Strand(sh, el, 1, 4.6, 4.4, Wool, 2.8); if (seed == 61) Cape(); Strand(Lerp(sh, el, .7), Lerp(el, h, .32), 0, 4.8, 4.4, Wool, 3.1);
        P cuff = Lerp(el, h, .32); Strand(Off(cuff, -dy * 4.4, -dx * 4.4), Off(cuff, dy * 4.4, dx * 4.4), 0, 1.1, 1.1, Wool, 4);
        Strand(cuff, h, 0, 2.7, 2.2, Linen, 3); int n = (int)(Far(cuff, h) / 2.6); for (int i = 1; i <= n; i++) { P q = Lerp(cuff, h, i / (n + .5)); Strand(new P(q.x - dy * 2.4 + dx, q.y + dx * 2.4 + dy), new P(q.x + dy * 2.4 - dx * .4, q.y - dx * 2.4 - dy * .4), 0, .5, .5, Linen, 1); }
        if (hold) return;
        if (fingers < 5)   // 笛を握る：指が 4 本、そろって巻きつく
        {
            P m0 = new P(h.x + dx * 1.5, h.y + dy * 1.5); Strand(h, m0, 0, 2.6, 3, Linen, 2.4); bool flat = Math.Abs(dy) > Math.Abs(dx);
            for (int i = 0; i < 4; i++) { double k = (i - 1.5) * 2; P q = flat ? new P(m0.x + k, m0.y - 1 + Math.Abs(k) * .2) : new P(m0.x + 1, m0.y + k), e = flat ? new P(q.x - .6, q.y - 4.4) : new P(q.x + 3.6, q.y - .4); Strand(q, e, 0, .9, .8, Linen, i % 2 == 0 ? 4.4 : 2.6); }
            return;
        }
        double a = Math.Atan2(dy, dx), sp = fingers / 10; P palm = new P(h.x + dx * 2.2, h.y + dy * 2.2); Strand(h, palm, 0, 2.5, 3, Linen, 3.2);
        for (int i = 0; i < 5; i++) { double k = i - 2, b = a + k * (.1 + .3 * sp) + (1 - sp) * .9, l = (7.6 - Math.Abs(k) * .9) * (.55 + .45 * sp); P m = new P(palm.x + Math.Cos(b) * l * .6, palm.y + Math.Sin(b) * l * .6); double b2 = b + (1 - sp) * 1.1 - .12 * k; Strand(palm, m, 0, 1.1, 1, Linen, 3.6 - (i & 1) * .7); Strand(m, new P(m.x + Math.Cos(b2) * l * .6, m.y + Math.Sin(b2) * l * .6), 0, 1, .6, Linen, 3.9 - (i & 1) * .7); }
    }
    void Knuckles(P h, bool under) { for (int i = 0; i < 4; i++) { P a = under ? Off(h, -4 + i * 2.6, 1) : Off(h, -4, 3.5 - i * 2.3), b = under ? Off(a, .4, 3.4) : Off(a, 4.6, .6); Strand(a, b, 0, 1.1, .9, Linen, 3.8 - (i & 1) * .8); } }

    // 獣使いの手引書（落とす武器の絵と同じ：緑の革・茶の角と帯）
    void Closed(P c, double tilt, double k)
    {
        double cs = Math.Cos(tilt), sn = Math.Sin(tilt); P R(double x, double y) => new P(c.x + (x * cs + y * sn) * k, c.y - (y * cs - x * sn) * k); keep = true;
        Area(Linen, (x, y) => ((x + y) & 1) == 0 ? 2.4 : 1.3, R(-10, 12), R(9, 13.5), R(12, 11), R(-7, 10)); Area(Cover, (x, y) => 2.3 - (x - c.x) * .06 + (c.y - y) * .05 + (Hash(x / 2, y / 2) > .8 ? -.8 : 0), R(-10, 11), R(9, 11.5), R(10, -11), R(-9, -12));
        foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) Strand(R(s * 9, t * 8), R(s * 6.5, t * 10.5), 0, 1.6, 1.6, Bark, 3.4); Strand(R(-9.5, 1), R(9.5, 1.5), 0, 1.3, 1.3, Bark, 2.4); Strand(R(3, 1.4), R(4, 1.4), 0, 2.2, 2.2, Bark, 4); Strand(R(-9.6, 11), R(-8.8, -11.6), 0, .8, .8, Cover, 3.6); keep = false;
    }
    void Opened(P c, double tilt, double flip, double q)   // q：開き。閉じている時は左の半分が右に重なり、背を軸に起き上がって左へ倒れる
    {
        double cs = Math.Cos(tilt), sn = Math.Sin(tilt); double m = -Math.Cos(Math.PI * q), rise = Math.Sin(Math.PI * q), ys = Mix(1.4, 1, q);
        P R(double x, double y) { y *= ys; if (x < 0) { y -= x * .45 * rise; x *= m; } x -= 9 * (1 - q); return new P(c.x + x * cs + y * sn, c.y - y * cs + x * sn); } keep = true;
        Area(Cover, (x, y) => 1.4, R(-17, 6), R(0, 2), R(18, 9), R(16, -7), R(0, -10), R(-15, -9)); Area(Linen, (x, y) => ((y & 1) == 0 ? 1.6 : 2.4), R(-15, 7), R(0, 3), R(16, 10), R(14, -5), R(0, -8), R(-14, -7));
        for (int s = -1; s <= 1; s += 2) { int S = s; Area(Linen, (x, y) => { double u = Math.Abs(x - c.x) / 15; return (S < 0 ? 4.3 : 3.6) - (u < .16 ? 1.6 : 0) + (u > .85 ? .7 : 0); }, R(0, 4), R(s * 5, 8), R(s * 15, s < 0 ? 9 : 12), R(s * 14, s < 0 ? -4 : -2), R(s * 5, -5), R(0, -7)); for (int i = 0; i < 4; i++) { P a = R(s * (4.5 + i * .4), 4.6 - i * 2.8 + (s > 0 ? 1 : 0)), b = R(s * (11.5 - (i & 1) * 2), 6 - i * 2.8 + (s > 0 ? 2 : 0)); Strand(a, b, 0, .5, .5, Leaf, 2.6); if ((i & 1) == 0) Put(Round(b.x), Round(b.y) - 1, Leaf[3]); } }
        Strand(R(0, 4), R(0, -8), 0, .5, .5, Linen, .6);
        if (flip > .06 && flip < .94)   // めくれている途中の 1 枚
        {
            double g = Math.PI * flip, tx = 15 * Math.Cos(g), ty = 13 * Math.Sin(g); Area(Linen, (x, y) => 4.7 - Math.Abs(x - c.x) * .05, R(0, 4), R(tx * .45, 7 + ty * .8), R(tx, 8 + ty), R(tx * .96, -4 + ty), R(tx * .45, -6 + ty * .7), R(0, -7));
            for (int i = 0; i < 3; i++) Strand(R(tx * .3, 3 - i * 3 + ty * .55), R(tx * .8, 4 - i * 3 + ty * .9), 0, .5, .5, Linen, 1.8);
        }
        if (m < 0) Area(Cover, (x, y) => 2.2 + (Hash(x / 2, y / 2) > .8 ? -.8 : 0), R(-17, 6), R(0, 2), R(0, -10), R(-15, -9));   // まだ閉じている側：表紙が見える
        keep = false;
    }
    void Flute(in Pose p, P c, double k)
    {
        P n = T(-3, 82), a0 = T(-7, 74), b0 = T(-12 + swing * .15, 44), a1 = Off(c, -2, -9), b1 = Off(c, -43, -21 + lift), a = Lerp(a0, a1, k), b = Lerp(b0, b1, k);
        if (p.drop > .5) { double f = Clamp(p.drop * 2 - 1); f *= f; a = Lerp(Off(c, -20, -14), new P(CenterX - 44, GroundY - 4), f); b = Lerp(Off(c, -43, -21 + lift), new P(CenterX - 66, GroundY + 3), f); } else { Strand(n, a, k * 4, .6, .6, Bark, 1); Strand(T(2, 82), a, -k * 6, .6, .6, Bark, 1); }
        Tip = b; keep = true; Strand(a, b, 0, 1.9, 2.2, Reed, 3.2); for (int i = 0; i < 6; i++) { P q = Lerp(a, b, .3 + i * .1); Put(Round(q.x - .5), Round(q.y - .5), Void[1]); } P m = Lerp(a, b, .1), m2 = Lerp(a, b, .94); Strand(m, Lerp(a, b, .14), 0, 2.4, 2.4, Bark, 3); Strand(m2, b, 0, 2.6, 2.6, Reed, 2); Put(Round(b.x - .5), Round(b.y - .5), Void[0]); keep = false;
    }

    void Mane(P c, double w, double head)   // 葉のたてがみ。角の側（右）は長く、肩の後ろまで重なる
    {
        double fl = swing * .02 + w * .5;
        for (int row = 4; row >= 0; row--) for (int k = 0; k < 3; k++) { double h = Hash(row, k + 3), x = 9 + k * 3.8 + row * 1.9, y = -5 - row * 5 + k * 2; Leaflet(Off(c, x, y), .32 + k * .2 + fl + (h - .5) * .4, 11 + 4 * h, 3.3, 2.2 + (h > .55 ? .8 : 0) - row * .1, row * 7 + k); }
        for (int ring = 0; ring < 2; ring++) for (int k = 0; k < 17; k++)
        {
            double g = -2.5 + k * 5.2 / 16, h = Hash(k, 11 + ring), len = (g > 0 ? 15 : 11.5) * (.8 + .4 * h) - ring * 2.5; P r = Off(c, Math.Sin(g) * (7 - ring), Math.Cos(g) * (12 - ring * 2)); Leaflet(r, Math.PI - g + fl * (g > 0 ? .8 : .3) * -1 + (h - .5) * .35, len, 3.3, 2 + ring * .7 + (h > .6 ? .7 : 0) - (g > 1 ? .5 : 0), k * 3 + ring * 50);
        }
    }

    // 1 本だけの本物の角。ふし（輪）があり、根もとは子どもたちの糸
    void Hornlet(P c, double grow, double head)
    {
        double g = Clamp(grow); P[] s = { Off(c, 4 * mir, 8), Off(c, 13 * mir, 10), Off(c, 18.5 * mir, 17), Off(c, 17 * mir, 25), Off(c, 9.5 * mir, 29) }, l = { Off(c, 4 * mir, 9), Off(c, 24 * mir, 14), Off(c, 43 * mir, 22), Off(c, 47 * mir, 37), Off(c, 31 * mir, 46) }, k = Blend(g, s, l); HornTip = k[4]; double len = 0; for (int i = 1; i < k.Length; i++) len += Far(k[i], k[i - 1]); int n = (int)(len * 1.7); keep = true;
        for (int i = 0; i <= n; i++)
        {
            double u = i / (double)n; P q = Along(u, k), a = Along(Math.Min(1, u + .03), k), b = Along(Math.Max(0, u - .03), k); double dx = a.x - b.x, dy = a.y - b.y, d = Math.Max(.01, Math.Sqrt(dx * dx + dy * dy)); dx /= d; dy /= d; double at = u * len / Mix(4.2, 5.4, g), f = at - Math.Floor(at), r = Mix(Mix(5.2, 6.6, g), .5, Math.Pow(u, .85)) + (f < .3 ? .35 : 0);
            for (double t = -r; t <= r; t += .5) { double e = t / Math.Max(r, .6), lit = (-dy * -1 * e + dx * e * 0) , nx = -dy * e, ny = dx * e, v = 2.7 - nx * 1.3 - ny * 1.5 + (Math.Abs(nx + ny + .5) < .22 ? .8 : 0) - (f > .84 ? 1.5 : 0) + (f < .2 ? .5 : 0) + u * .6; if (lit > 9) v = 0; Put(Round(q.x - dy * t - .5), Round(q.y + dx * t - .5), Pick(Horn, v)); }
        }
        for (int i = 0; i < 3; i++) { double u = (.16 + i * .055) * Mix(1, .55, g); P q = Along(u, k), a = Along(u + .03, k); double dx = a.x - q.x, dy = a.y - q.y, d = Math.Max(.01, Math.Sqrt(dx * dx + dy * dy)), r = Mix(4.9, 6.2, g); dx /= d; dy /= d; Strand(new P(q.x - dy * r, q.y + dx * r), new P(q.x + dy * r, q.y - dx * r), .8, .6, .6, i == 1 ? Blue : Linen, i == 1 ? 3.4 : 2.6); }
        keep = false;
    }

    // 子どもたちが木の皮で作った、縦長でいびつな面。crack：0＝無傷、3〜8＝角の根もとからひび、9.5 より大きいと角の側が割れ落ちる
    void Mask(P c, double tilt, double crack, double light)
    {
        double cs = Math.Cos(tilt), sn = Math.Sin(tilt); bool broken = crack > 9.4; keep = true; double Split(double Y) => 1.2 - Y * .1 + 1.7 * Math.Sin(Y * .9) + (Hash(Math.Floor(Y / 2), 5) - .5) * 1.6;
        for (int y = -19; y <= 19; y++) for (int x = -14; x <= 17; x++)
        {
            int layer = -1; double X = 0, Y = 0, wd = 0;
            for (int k = 0; k < 4; k++) { double ex = (x - k * 1.0 - 7 * look) / Math.Max(.03, 1 - .5 * look), ey = y - k * .25; X = ex * cs - ey * sn; Y = ex * sn + ey * cs; if (Math.Abs(Y) > 15.6) continue; wd = 9.4 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Abs(Y) / 15.6, 3.2))) * (Y > 2 ? 1 - (Y - 2) * .018 : 1) + (Hash(Math.Floor(Y / 3 + 20), X > 0 ? 2 : 3) - .5) * 1.3; if (Math.Abs(X) > wd || X > 3.5 && Y < -7.5 - (X - 3.5) * -.6) continue; layer = k; break; }
            if (layer < 0) continue; int px = Round(c.x) + x, py = Round(c.y) + y;
            if (broken && X > Split(Y)) { double ed = X - Split(Y); if (Math.Abs(X - 1) > wd - .6 && layer > 0) continue; double ox = X - 5.2, oy = Y + 1.5, d = ox * ox + oy * oy; Put(px, py, light > .05 && d < 5.4 ? Pick(Glow, d < 1.4 ? 3 : light * 2.5 - d * .16) : light > .3 && d < 15 ? Void[2] : ed < 1.1 ? Bark[1] : Void[d < 40 ? 0 : 1]); continue; }
            if (layer > 0) { Put(px, py, Pick(Bark, layer == 1 ? 1.3 : .5)); continue; }
            double grain = Hash(Math.Floor(X * .85 + 40 + .5 * Math.Sin(Y * .35)), 3), fleck = Hash(Math.Floor(X / 1.6 + 30), Math.Floor(Y / 4 + 30)), v = 3.5 - X * .12 - Y * .045 + (grain > .74 ? .7 : grain < .22 ? -1.1 : 0) + (fleck > .88 ? -.8 : 0);
            if (X < -wd + 1.4) v = 4.6; else if (X > wd - 1.5) v -= 1; if (Y > 13.4) v -= .8;
            double e1 = (X + 4.4) * (X + 4.4) / 4.4 + (Y + .6) * (Y + .6) / 7, e2 = (X - 3.4) * (X - 3.4) / 5 + (Y + 1.9) * (Y + 1.9) / 6; if (e1 < 1 || e2 < 1) { Put(px, py, light > .15 && !broken && e2 < .4 ? Pick(Glow, light * 2) : Void[0]); continue; } if (e1 < 1.7 && Y > -.6 || e2 < 1.7 && Y > -1.9) v = 4.8; else if (e1 < 1.6 || e2 < 1.6) v = 1.4;
            double m = 7.4 + (Math.Abs(((X + 6.6) / 3.1 % 2 + 2) % 2 - 1) - .5) * 2.8; if (X > -6.6 && X < 5.6) { if (Math.Abs(Y - m) < .95) { Put(px, py, Void[0]); continue; } if (Y - m >= .95 && Y - m < 1.9) v = 4.6; }
            if (crack > .5 && !broken) { double reach = -13 + crack * 3.4, s = Math.Abs(X - Split(Y) - 1); if (Y < reach && s < .75) { Put(px, py, light > .2 ? Pick(Glow, light * 2.4) : Void[0]); continue; } if (crack > 5.5 && Y > -5 && Y < 2 && Math.Abs(X - 3 - (Y + 5) * .75) < .7) { Put(px, py, Void[1]); continue; } }
            else if (Y < -9 && Math.Abs(X + 3.4 - .2 * Y) < .7) v = .8;
            if (broken && X > Split(Y) - 1.3) v = 5;
            Put(px, py, Pick(Bark, v));
        }
        keep = false; Eye = Off(c, -4, 1); Eye2 = Off(c, 5, 1);
    }

    void Bouquet(P c)   // 角の無い側に、子どもたちが結んだ白い花
    {
        for (int i = 0; i < 5; i++) Leaflet(Off(c, 0, 0), 2.2 + i * .62, 8 + (i & 1) * 2, 2.6, 2.6 + (i & 1) * .6, i + 70); keep = true;
        double[] f = { -4.5, 2.5, 1.5, 4.5, -1, -2, 4.2, -.6 }; for (int i = 0; i < 4; i++)
        {
            P q = Off(c, f[i * 2], f[i * 2 + 1]); int x0 = Round(q.x), y0 = Round(q.y); for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++) { double d = Math.Sqrt(x * x + y * y), a = Math.Atan2(y, x) + i; if (d > 2.35 + .75 * Math.Cos(a * 5)) continue; Put(x0 + x, y0 + y, d < .8 ? Bark[4] : Pick(Petal, 2.9 - (x + y) * .28 - (d > 2.4 ? .5 : 0))); }
        }
        keep = false;
    }
}
