using System;

// ★ 2026-12-26 門番（A。1 章 4 面のボス。筆は弓長と同じ BrushFigure）
//   見える姿：村の鐘を頭から被った、背の高い守護者。縄で縛られた藁の体、地面に届きそうな腕、鉄の指。顔は無く、鐘のひびから光だけがもれる
//   本当の姿：知らせの鐘を下げて二十年門に立つ番人（中身は描かない）
//   ひびが広がって光る＝槍が来る前ぶれ（どの敵を先に狙うか・いつスキルを使うかの手がかり）。足音は無く、すべるように進む
//   Pose：hy＝背（20 がふつう）、bx・by＝槍を握る手（前・高さ）、dy＝槍の向き（0＝前、下が正、-π/2＝まっすぐ上）、fy＝握った所から穂先まで、
//         nx・ny＝奥の手（後ろ・高さ）、ba・dx＝奥の手も柄を握る、fx＝指の開き（0〜1）、head＝鐘の傾き（前が正）、open＝ひびの開き（0〜1）、draw＝.5 より大きいと槍を持っている、light＝光の強さ
public class GatekeeperFigure : BrushFigure
{
    public override float ShadowWidth => 62f;
    public override bool Heavy => true;
    public override bool HasDeathAct => true;
    public override float DropAt => 1.5f;
    public override float FadeFrom => 3f;
    public override bool OwnSize => true;
    protected override double Stride => 14;
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;
    const double Front = .61, Empty = .6, GreatEmpty = .95, Long = 144, GreatLong = 186, Up = -Math.PI / 2;
    static readonly Rgb[] Void = Ramp(0x0f0b0b, 0x1a1412, 0x241b18, 0x30241e, 0x3d2e26), Straw = Ramp(0x1a1311, 0x33251e, 0x523a2b, 0x7b5941, 0xa57d59, 0xcca679),
        Wood = Ramp(0x1f1511, 0x3a291f, 0x573e2d, 0x775640, 0x967052), Iron = Ramp(0x151416, 0x2b2a2c, 0x474648, 0x6a6967, 0x959290), Bone = Ramp(0x4a3728, 0x86674b, 0xbd9a72, 0xe0c69d, 0xf6e7c6),
        Cord = Ramp(0x2a1d15, 0x573f2b, 0x866246, 0xb48b62, 0xdab88a), Bell = Ramp(0x1d1712, 0x40342a, 0x685643, 0x917757, 0xbd9e70, 0xdfc294), Rust = Ramp(0x1e2722, 0x37463b, 0x51655a, 0x6e8577, 0x8fa694), Shaft = Ramp(0x21140d, 0x43291b, 0x68432c, 0x8d6142, 0xb0835b);

    static readonly Pose Calm = new Pose { hy = 20, bx = 48, by = 86, dy = Up + .03, fy = 58, nx = 33, ny = 58, fx = .2, draw = 1, light = .6, open = .12, head = .15, lean = .05 };
    static readonly Pose Awake = new Pose { hy = 19.5, lean = .1, bx = 47, by = 84, dy = Up + .12, fy = 58, nx = 36, ny = 60, fx = .8, draw = 1, light = 1, open = .45, head = .2 };

    // ─── 槍の持ち方（2026-12-27 作り直し）───
    //   ba＝奥の手も柄を握る（0〜1）、dx＝握った手から奥の手までの柄の上の長さ（前が正）
    // 肩を軸に腕を回す：th＝腕の向き（0＝前、π/2＝真上）、len＝腕の長さ
    static void Swing(ref Pose p, double th, double len) { p.bx = 18 + Math.Sin(p.lean) * 78 + len * Math.Cos(th); p.by = 97 * (.3 + .7 * p.hy / 20) + len * Math.Sin(th); }
    // 投げる：0〜 持ち替える（奥の手で柄を支え、握る手を穂先の側から後ろへすべらせる）→ 肩を軸に、頭の上の後ろまで振りかぶる → 止まる → 腕を振り下ろして放つ
    public const double ThrowTime = 1.08; const double Regrip = .34, Cocked = .68, Whip = .93, Support = 82;
    static Pose Throwing(double s, double aim, ref Shot o)
    {
        Pose p = Calm; p.open = .3 + .7 * Clamp(s / Whip); p.light = .7 + .3 * Clamp(s / Whip); p.fx = .5;
        if (s < Regrip)
        {
            double u = Ease(s / .16), v = Ease((s - .12) / .2); p.hy = 20 - 1.5 * u; p.lean = .1; p.head = .2; p.ba = u; p.bx = Mix(48, 36, u) - 6 * v; p.by = Mix(86, 84, u) - 8 * v; p.dy = Mix(Up + .03, -.72, u); p.fy = Mix(58, 100, v); p.dx = p.fy - Support; o.speed = 45; return p;
        }
        if (s < Whip)
        {
            double u = Ease((s - Regrip) / (Cocked - Regrip)), hold = Clamp((s - Cocked) / (Whip - Cocked)); p.ba = 0; p.hy = 20 + .8 * u; p.lean = .1 - .3 * u - .03 * hold; p.head = .15 - .1 * u; Swing(ref p, Mix(-.35, 2.08, u) + .08 * hold, Mix(34, 66, u)); p.dy = Mix(-.72, .24, u); p.fy = 100; p.hx = -5 * u;
            p.nx = Mix(20, -44, u); p.ny = Mix(74, 84, u); p.fx = 1; o.speed = 45; o.sway = u > .9 ? 1.6 * Math.Sin(s * 60) : 6 * u; return p;
        }
        double w = Clamp((s - Whip) / (ThrowTime - Whip - .02)); w *= w; p.hy = 20 - 1.5 * w; p.lean = -.23 + .5 * w; p.head = .05 + .2 * w; Swing(ref p, Mix(2.16, .7, w), Mix(66, 54, w)); p.dy = Mix(.24, Math.Max(aim, .3), w); p.fy = 100; p.hx = Mix(-5, 5, w); p.nx = Mix(-44, 44, w); p.ny = Mix(84, 64, w); p.fx = 1; o.sway = -6 * w; o.speed = 110; return p;
    }
    // ─── 3 本目の大槍（2026-12-27）───　鐘は鳴らさない（鐘＝突いて来る合図と分ける）
    //   0〜 手の槍を背へしまう → 両手を肩ごしに藁の奥へ → ぐっ、ぐっと 2 回で長い槍を引き抜く → 頭の上の後ろまで振りかぶり、反って止まる → 体ごと倒れ込むように投げる
    public const double GreatTime = 1.72, Tug1 = .36, Tug2 = .8; const double Drawn = 1.04, GreatCocked = 1.32, GreatWhip = 1.55;
    static Pose GreatThrow(double s, double aim, ref Shot o)
    {
        Pose p = Calm; p.open = .15 + .85 * Clamp(s / GreatWhip); p.light = .5 + .5 * Clamp(s / GreatWhip); p.fx = .5; o.speed = 45;
        if (s < .18) { p.bx = 4; p.by = 99; p.dy = -1.95; p.fy = 62; p.lean = .16; p.head = .3; p.draw = s < .13 ? 1 : 0; return p; }
        if (s < Drawn)
        {
            double a = Ease((s - Tug1) / .2), re = Ease((s - .6) / .16), b = Ease((s - Tug2) / .2); p.great = 2; p.draw = s < .3 ? 0 : 1; p.ba = 1; p.dx = -27; p.dy = Up + .36 - .1 * b; p.bx = 45;
            p.by = 102 + 32 * a - 28 * re + 30 * b; p.fy = 24 + 4 * a + 28 * re + 2 * b; p.hy = 15.5 + 3 * a - 2.5 * re + 5.5 * b; p.lean = .24 - .2 * a + .15 * re - .27 * b; p.head = .34 - .2 * a + .16 * re - .4 * b; p.hx = 3 - 4 * a + 3 * re - 5 * b;
            bool tug = (s > Tug1 && s < Tug1 + .12) || (s > Tug2 && s < Tug2 + .12); o.sway = tug ? -9 : 4 + 1.5 * Math.Sin(s * 50); return p;
        }
        p.great = 1;
        if (s < GreatWhip)
        {
            double u = Ease((s - Drawn) / (GreatCocked - Drawn)), hold = Clamp((s - GreatCocked) / (GreatWhip - GreatCocked)); p.hy = 21 - 2 * u - .8 * hold; p.lean = -.1 - .18 * u - .06 * hold; p.head = -.1 + .1 * u; Swing(ref p, Mix(1.0, 2.1, u) + .08 * hold, Mix(48, 64, u)); p.dy = Mix(Up + .26, .22, u); p.fy = Mix(58, 128, u); p.hx = -2 - 3 * u - hold;
            p.nx = Mix(-14, -48, u); p.ny = Mix(104, 80, u); p.fx = 1; o.sway = u > .9 ? 2 * Math.Sin(s * 62) : 8 * u; return p;
        }
        double w = Clamp((s - GreatWhip) / (GreatTime - GreatWhip - .02)); w *= w; p.hy = 18.2 - 3 * w; p.lean = -.34 + .8 * w; p.head = .28 * w; Swing(ref p, Mix(2.18, .66, w), Mix(64, 42, w)); p.dy = Mix(.22, Math.Max(aim, .3), w); p.fy = 128; p.hx = Mix(-6, 7, w); p.nx = Mix(-48, 52, w); p.ny = Mix(80, 70, w); p.fx = 1; o.sway = -12 * w; o.speed = 110; return p;
    }
    // 大槍を放った後：勢いで前へのめり、手が地面をこする → ゆっくり起き上がる（ふつうの槍より隙が長い）
    static Pose GreatThrown(double r, ref Shot o)
    {
        Pose p = Calm; p.draw = 0; p.fx = 1; double u = Ease(r / .18), back = Ease((r - .5) / .42); p.lean = Mix(.46 + .08 * u, .12, back); p.hy = Mix(15.2 - 4.2 * u, 19.5, back); p.head = Mix(.28 + .3 * u, .2, back); Swing(ref p, Mix(Mix(.5, -1.05, u), -1.15, back), Mix(42, 44, back)); p.hx = Mix(7 + 2 * u, 0, back);
        p.nx = Mix(52, 40, back); p.ny = Mix(70 - 40 * u, 48, back); p.open = Mix(1, .3, back); p.light = Mix(1, .6, back); p.dy = .8; o.sway = r < .2 ? -14 : 3 * (1 - back); o.speed = r < .18 ? 80 : 16; return p;
    }
    // 放った後：振り抜いた腕が、そのまま下まで回ってから戻る
    static Pose Thrown(double r, ref Shot o)
    {
        Pose p = Calm; p.draw = 0; p.fx = 1; double u = Ease(r / .16), back = Ease((r - .3) / .3); p.lean = Mix(.27 + .11 * u, .1, back); p.hy = Mix(18.5 - 1.5 * u, 19.5, back); p.head = .26; Swing(ref p, Mix(Mix(.5, -.95, u), -1.1, back), Mix(56, 44, back)); p.hx = Mix(5 + 4 * u, 0, back);
        p.nx = 48; p.ny = Mix(66, 46, back); p.open = Mix(1, .3, back); p.light = Mix(1, .6, back); p.dy = .8; o.sway = r < .2 ? -8 : 2; o.speed = r < .16 ? 80 : Normal; return p;
    }
    // 両手の槍：胸の前から、狙う向き a へまっすぐ。d＝胸から前の手まで（引くと短く、突くと長い）
    static void Pike(ref Pose p, double a, double d, double tip) { p.bx = -3 + d * Math.Cos(a); p.by = 80 * (.3 + .7 * p.hy / 20) - d * Math.Sin(a); p.dy = a; p.fy = tip; p.ba = 1; p.dx = -30; }
    // 突進の構え：腰を落とし、両手で柄を握って穂先を自機へ向ける。q：0＝構えた所、1＝引ききった所
    static Pose Brace(double q, double aim)
    {
        Pose p = Calm; p.hy = 18 - 1.5 * q; p.lean = .16 + .1 * q; p.head = .14 + .1 * q; p.hx = -7 * q; p.fx = .3; p.ba = 1; p.dx = -36; p.bx = Mix(38, 18, q); p.by = Mix(56, 62, q); p.dy = Clamp(aim * .58, .36, .72); p.fy = Mix(88, 82, q); return p;   // 横から見える斜めの構え。突く瞬間に、自機へまっすぐ振り込む
    }

    // HP 1/3 から：槍にもたれぎみに立ち、欠けた所から光がもれ続ける
    static readonly Pose Worn = new Pose { hy = 18, lean = .17, bx = 46, by = 80, dy = Up + .16, fy = 58, nx = 34, ny = 46, fx = 1, draw = 1, light = 1, open = .7, head = .32 };
    public override Shot Motion(in Input i) { Shot o = Move(i); o.pose.wear = i.wear; return o; }
    Shot Move(in Input i)
    {
        if (i.dead >= 0) return Fallen(i.dead);
        Shot o = new Shot { yaw = Front, pose = i.wear > 1.5 ? Worn : i.awake ? Awake : Calm }; Pose rest = o.pose; double r = i.sinceRelease, aim = Clamp(i.want, -.6, 1.5);
        if (i.entering) return Enter(i.enter);
        if (i.grip >= 0) return Wound(i, rest);
        if (i.broken || i.stopped) return Struck(i);
        if (i.lunge > 0 || i.thrust)   // 大技：槍を返して石突きで鐘を打つ → 低く沈んで引き、ひびが開いていく → すべって来る → 突く → 刺さった槍を抜く
        {
            double jolt = i.knockHeavy ? .5 : .38;
            if (!i.thrust && i.sinceKnock < jolt)   // 構えにチャージを当てられた：のけぞって鐘が揺れるが、光は消えない（技は続く）
            {
                double m = (i.knockHeavy ? 1.15 : .85) * (1 - .5 * Ease((i.sinceKnock - .25) / .25)); Pose p = Brace(.3, aim); p.light = 1; p.open = 1; p.lean = -.26 * m; p.head = -.5 * m; p.hx = -8 * m; p.by += 16 * m; p.dy += .3 * m; o.pose = p; o.sway = 13 * m; o.speed = Snap; return o;
            }
            if (i.thrust)
            {
                double s = i.sinceThrust, bite = Clamp(aim, .5, 1.42); Pose p = Brace(0, aim); p.open = 1; p.light = 1; p.lean = .38; p.hy = 15.5; p.head = .12; p.hx = 8; Pike(ref p, bite, 46, 90); o.sway = -9; o.speed = Snap;   // 両腕を伸ばして突ききる
                if (s >= .1) { p.hy = 14.5; Pike(ref p, bite, 42, 90); p.hx = 7; p.open = .5; p.light = .6; o.sway = 3; o.speed = Quick; }   // 穂先が地面に刺さる
                if (s >= .38) { p.hx = -4; p.lean = -.06; p.hy = 19; p.head = .02; Pike(ref p, bite * .8, 20, 84); o.sway = 6; }   // 体ごと引いて抜く
                o.pose = p;
            }
            else if (i.lunge < 1.01 && i.tolls == 0)   // 続けての 2 回目：鐘は打たない。抜いた槍を、そのまま構え直す
            {
                double k = Clamp(i.windT / i.windLen); o.pose = Brace(Ease((i.windT - .12) / .3), aim); o.pose.open = .4 + .6 * k; o.pose.light = .7 + .3 * k; o.sway = k > .8 ? 2 * Math.Sin(i.time * 45) : 5; o.speed = 30;
            }
            else if (i.lunge < 1.01 && i.windT < TollAt + (i.tolls - 1) * TollGap) { o.pose = Calm; Knocking(ref o, i.windT); }
            else if (i.lunge < 1.01)
            {
                double since = i.windT - TollAt - (i.tolls - 1) * TollGap, k = Clamp(since / Math.Max(.1, i.windLen - i.windT + since)), q = Ease((k - .14) / .3), pull = Ease((k - .45) / .4);
                Pose p = Calm; Knock(ref p, 1); p.dx = -36; o.pose = Pose.Lerp(p, Brace(pull, aim), q); o.pose.draw = 1; o.pose.drop = 0;
                o.pose.open = since < .1 ? .8 : .15 + .85 * k * k; o.pose.light = since < .1 ? 1 : .45 + .55 * k; Toll(ref o, since); if (since > .2) o.speed = 30; if (k > .85) o.sway = 2 * Math.Sin(i.time * 45);
            }
            else { Pose p = Brace(.75, aim); p.lean = .34; p.head = .06; p.hx = 4; p.open = 1; p.light = 1; o.pose = p; o.sway = 9; o.speed = Quick; }   // 構えたまま、すべって来る
            return o;
        }
        bool wind = i.pull > .01;
        double empty = i.great ? GreatEmpty : Empty;
        if (i.aiming || r < empty)   // 槍を投げる：ひびが開く → 引いて止まる → 放つ → 手だけが残る
        {
            o.pose = !wind && r < empty ? (i.great ? GreatThrown(r, ref o) : Thrown(r, ref o)) : i.great ? GreatThrow(i.sinceAim, aim, ref o) : Throwing(i.sinceAim, aim, ref o);
            return o;
        }
        if (r < empty + .22) { o.pose.bx = 4; o.pose.by = 99; o.pose.dy = -1.95; o.pose.fy = 62; o.pose.head = .3; o.pose.lean = .14; o.pose.draw = r < empty + .08 ? 0 : 1; o.speed = Quick; return o; }   // 肩ごしに、背の藁の中から次の槍を引き抜く
        if (i.walking)   // 足音の無い歩き：体はほとんど上下せず、鐘だけが遅れて揺れる
        {
            double u = i.distance / Stride * Math.PI, side = Math.Sin(u); o.pose.lean += .08; o.pose.hy -= .5; o.pose.hx = 1.5 * side; o.pose.head += .07 * side; o.pose.ny += 2 * side; o.pose.nx += 3; o.pose.by += 1.5 * Math.Max(0, side); o.sway = 3 + 2 * side; o.speed = Normal; return o;
        }
        o.speed = Slow; double t = i.idle % 7;
        if (t > 2 && t < 4.4) { o.pose.head += .26 * Ease((t - 2) / 2); o.pose.fx = Math.Max(rest.fx, .5); } else if (t >= 4.4 && t < 4.8) { o.pose.head -= .06; o.sway = 4; o.speed = Snap; }   // 首がゆっくり傾き、かくんと戻る
        return o;
    }

    public const double TollAt = .243, TollGap = .42, WoundAt = .34;   // 鐘を打つ時刻（構えに入ってからの秒）・2 回目までの間・傷みの芝居で最初に打つ時刻
    public const double EnterToll = 1.72, EnterLit = 2.5, EnterLength = 4.1;   // EnterToll：槍を叩きつける、EnterLit：ひびが光り、名前が出る
    // 最後に打つまで：引く → 打つ → 震えながら、もう一度引く
    static void Knocking(ref Shot o, double t)
    {
        if (t < TollAt) { bool hit = t > TollAt - .08; Knock(ref o.pose, hit ? 1 : 0); o.speed = hit ? Snap : 48; return; }
        double s = (t - TollAt) % TollGap; Knock(ref o.pose, s < .09 || s > TollGap - .08 ? 1 : 0); o.pose.light = .9; o.pose.open = .6; Toll(ref o, s); if (s >= .09 && s <= TollGap - .08) { o.pose.bx = 70; o.pose.by = 70; o.speed = 40; }
    }
    // HP が減った時：自分の鐘を打つ（2/3 は 1 回、1/3 は 2 回）→ 最後の一打ちで、ひびが広がる・ふちが欠ける → 光をもらしながら、ゆっくり向き直る
    static Shot Wound(in Input i, in Pose rest)
    {
        Shot o = new Shot { yaw = Front, pose = Calm }; int n = i.tolls < 1 ? 1 : i.tolls; double t = i.grip - (WoundAt - TollAt), s = t - TollAt - (n - 1) * TollGap;
        if (t < 0) { o.pose.hy = 16; o.pose.lean = .26; o.pose.head = .5; o.pose.light = 0; o.pose.open = .1; o.speed = Quick; return o; }   // がくんとうなだれて、光が消える
        if (s < 0) { Knocking(ref o, t); return o; }
        Pose p = Calm; Knock(ref p, 1); double u = Ease((s - .3) / .45); p.open = 1; p.light = 1; p.hy = 21; p.lean = -.1; Pose z = rest; z.open = 1; z.light = 1; o.pose = Pose.Lerp(p, z, u); o.pose.draw = 1; Toll(ref o, s); if (s > .25) o.speed = Quick; return o;
    }
    // 石突きで鐘を打つ：0＝穂先を前下へ返して、石突きを鐘の前に構える、1＝引いて打つ
    static void Knock(ref Pose p, double hit) { p.dy = 1.15; p.fy = 104; p.bx = Mix(64, 35, hit); p.by = Mix(74, 90, hit); p.nx = 36; p.ny = 56; p.fx = .7; p.lean = Mix(.08, .02, hit); p.head = Mix(.3, -.12, hit); }
    // 打たれた鐘の震え：頭がはね、体の藁が波打つ
    static void Toll(ref Shot o, double since) { double e = Math.Exp(-since * 5.5); o.pose.head += -.42 * e * Math.Cos(since * 34); o.pose.hy += 1.6 * e; o.sway += 15 * e * Math.Cos(since * 24); o.speed = Snap; }

    // 大技を止められた：槍を弾かれてのけぞり、鐘がずれて光が消える。崩れている間は、槍にすがって沈む
    static Shot Struck(in Input i)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Quick }; double s = i.sinceStop; o.pose.light = 0; o.pose.open = .1; o.pose.fx = 1;
        if (i.stopped && s < .2) { o.pose.bx = 58; o.pose.by = 104; o.pose.dy = -.75; o.pose.lean = -.3; o.pose.head = -.55; o.pose.hx = -8; o.pose.nx = 60; o.pose.ny = 92; o.sway = 13; o.speed = Snap; return o; }
        if (i.broken) { o.pose.hy = 10.5; o.pose.lean = .3; o.pose.head = .5 + .04 * Math.Sin(i.time * 2.4); o.pose.bx = 46; o.pose.by = 78; o.pose.dy = Up + .12; o.pose.fy = 50; o.pose.nx = 34; o.pose.ny = 8; o.pose.light = Math.Sin(i.time * 7) > .55 ? .35 : .08; o.sway = 1.5 * Math.Sin(i.time * 3); o.speed = Normal; return o; }
        o.pose.lean = .22; o.pose.head = .5; o.pose.hy = 16.5; o.pose.bx = 48; o.pose.by = 58; o.pose.dy = -.95; o.pose.ny = 34; o.sway = 3 * Math.Sin(i.time * 9); o.speed = Normal; return o;
    }

    // 登場（BossEntranceAct.TollIn の時刻に合わせる）：光の無いまま、うなだれて立つ → 鐘がかくんと起き、両手で槍を握って沈む → 頭の上まで持ち上げて、ためる → 石突きを地面に叩きつける → 鐘が大きく揺れ、揺れながらひびが開いて光る
    static Shot Enter(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Slow }; o.pose.light = 0; o.pose.open = .05; o.pose.head = .34 + .2 * Ease(t / .3); o.pose.lean = .12; o.pose.hy = 18.8; o.pose.dx = -40;
        if (t < .32) return o;
        if (t < .62) { o.pose.head = .1; o.pose.ba = 1; o.pose.hy = 16.5; o.pose.lean = .2; o.pose.by = 78; o.sway = 4; o.speed = t < .42 ? Snap : Quick; return o; }
        o.pose.ba = 1; double s = t - EnterToll;
        if (s < 0)
        {
            double up = Ease((t - .62) / .5), down = Clamp((t - 1.52) / (EnterToll - 1.52 - .02)); down *= down;
            o.pose.hy = Mix(Mix(16.5, 22, up), 15, down); o.pose.lean = Mix(Mix(.2, -.2, up), .26, down); o.pose.head = Mix(Mix(.1, -.3, up), .2, down); o.pose.bx = Mix(Mix(48, 30, up), 50, down); o.pose.by = Mix(Mix(78, 150, up), 82, down); o.pose.dy = Up + Mix(-.24 * up, .02, down); o.pose.hx = Mix(-5 * up, 4, down);
            o.speed = down > 0 ? 110 : up > .98 ? Quick : Normal; o.sway = up > .98 && down == 0 ? 1.8 * Math.Sin(t * 55) : -5 * up; if (up > .98 && down == 0) o.pose.by += 1.2 * Math.Sin(t * 60); return o;
        }
        double e = Math.Exp(-s * 1.15), lit = s - (EnterLit - EnterToll), rise = Ease((s - .85) / .8); Pose a = o.pose; a.hy = 15 - 1.5 * Math.Exp(-s * 9); a.lean = .24; a.bx = 50; a.by = 80; a.dy = Up + .02; a.hx = 4;
        Pose z = Awake; z.dx = -40; o.pose = Pose.Lerp(a, z, rise); o.pose.draw = 1; o.pose.head = Mix(.12, z.head, rise) + .62 * e * Math.Sin(s * 9.5 + .4); o.pose.open = lit < 0 ? .05 : Mix(1, z.open, Ease((lit - .5) / .6)) * Ease(lit / .16); o.pose.light = Clamp(lit / .1);
        o.sway = 15 * e * Math.Cos(s * 9.5); o.speed = s < .12 ? Snap : 40; return o;   // 名前が出ている間は、ひびを光らせたまま
    }

    // 倒れる：槍にすがって沈む → 震えながら立とうとする → 鐘が小さく 1 回鳴る → 手が柄をすべり落ち、槍が離れる → 藁の体が沈んでほどけ、鐘だけが地面に残る → 光が消える
    //   鳴る・崩れる・着く・消える時刻は CodeFigureView.GateFall と合わせる
    public const double LastToll = 1.05, Sink = 1.6, Settle = 2.2, LightOut = 2.65;
    static Shot Fallen(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Quick }; o.pose.ba = 1; o.pose.dx = -34; o.pose.bx = 40; o.pose.by = 84; o.pose.dy = Up + .05; o.pose.fy = 46; o.pose.fx = 1; double flick = Math.Sin(t * 31) > .2 ? 1 : .55;
        o.pose.hy = 10; o.pose.lean = .34; o.pose.head = .55; o.pose.light = .4 * flick; o.pose.open = .5;
        if (t < .24) return o;
        if (t < LastToll)
        {
            double u = Ease((t - .24) / .66); o.pose.hy = 10 + 6.5 * u + .5 * Math.Sin(t * 47); o.pose.lean = .34 - .16 * u; o.pose.head = .55 - .5 * u + .03 * Math.Sin(t * 53); o.pose.light = (.4 + .6 * u) * flick; o.pose.open = .5 + .5 * u; o.sway = 1.5 * Math.Sin(t * 43); return o;
        }
        double e = Math.Exp(-(t - LastToll) * 3.2), slip = Ease((t - 1.2) / .3);
        if (t < 1.5)
        {
            o.pose.hy = Mix(15.5, 11, slip); o.pose.lean = Mix(.2, .3, slip); o.pose.head = Mix(.2, .5, slip) - .34 * e * Math.Cos((t - LastToll) * 22); o.pose.by = 84 - 36 * slip; o.pose.fy = 46 + 36 * slip; o.pose.dx = -34 + 20 * slip; o.pose.light = .9 - .3 * slip; o.pose.open = .8; o.sway = 9 * e * Math.Cos((t - LastToll) * 20); return o;
        }
        o.pose.ba = 0; o.pose.draw = 0; o.pose.drop = 1; o.pose.bx = 40; o.pose.by = 26; o.pose.nx = 40; o.pose.ny = 20; o.pose.hy = 10; o.pose.lean = .28; o.pose.head = .55; o.pose.light = .5 * flick; o.pose.open = .5; o.speed = Normal;
        if (t < Sink) return o;
        o.pose.hy = -7.5; o.pose.by = 3; o.pose.ny = 3; o.pose.lean = .05; o.pose.head = t < Settle ? .34 : .2; o.release = Ease((t - Sink - .15) / .5); o.speed = t < Settle ? 13 : Quick;
        o.pose.light = t < LightOut ? .55 * flick * (1 - .6 * Clamp((t - Settle) / (LightOut - Settle))) : 0; o.pose.open = t < LightOut ? .35 : 0; return o;
    }

    // ─── 置き場所（x：体の真ん中から右が正、y：地面から上） ───
    double tall, lean, shift, swing, side, shed; P neck;   // shed：倒れて藁の体がほどけた割合（1 で鐘だけ）
    double hc, hs;
    P T(double x, double y) { double low = Clamp(1 - y / 100), Y = y * tall; return new P(CenterX + x * (1 + (1 - tall) * .7 * low) - Math.Sin(lean) * Y * .8 - shift - swing * 1.3 * low, GroundY - Y); }
    P N(double x, double y) { y -= 104; return new P(neck.x + x * hc + y * -hs, neck.y - y * hc - x * hs); }   // 鐘と角：首を軸に傾く
    static P Off(P a, double x, double y) => new P(a.x + x, a.y - y);

    // 藁の束 1 つ：根元 a から向き ang（0＝真下、正＝右）へ。先は 3 本のとがった穂に割れる。左上が明るく、右下のふちが暗い
    readonly double[] laneTone = new double[24], laneEnd = new double[24], laneOff = new double[24];
    void Lock(P a, double ang, double len, double wide, double curl, double tone, int seed)
    {
        int n = Math.Max(3, (int)(len * 1.2)), half = Math.Min(10, (int)Math.Ceiling(wide)); double x = a.x - .5, y = a.y - .5, st = len / n, dx = Math.Sin(ang), dy = Math.Cos(ang), cs = Math.Cos(curl / n), sn = Math.Sin(curl / n), shine = dx > .15 ? -1 : 1, e0 = .74 + .16 * Hash(1, seed), e2 = .66 + .2 * Hash(2, seed);
        for (int j = -half; j <= half; j++)
        {
            double k = j / wide, h = Hash(j + 9, seed), side = k * shine; int tip = k < -.36 ? 0 : k > .36 ? 2 : 1;
            laneOff[j + half] = Math.Abs(k - (tip - 1) * .68); laneEnd[j + half] = tip == 0 ? e0 : tip == 2 ? e2 : 1;
            laneTone[j + half] = side > .7 ? -9 : tone + (side < 0 ? .5 : -side * 1.5) + (h > .66 ? .5 : h < .3 ? -.9 : 0);
        }
        for (int i = 0; i <= n; i++)
        {
            double t = i / (double)n, w = wide * Math.Min(1, .4 + t * 1.8), v0 = t < .16 ? -1.3 : t < .34 ? -.5 : t > .7 ? .45 : .1; bool flat = dx > .4 || dx < -.4;
            for (int j = -half; j <= half; j++)
            {
                if (j > w || -j > w) continue; double end = laneEnd[j + half]; if (t > end) continue;
                double lo = end - .42; if (t > lo && laneOff[j + half] > (end - t) / .42 * .42 + .04) continue;
                double v = laneTone[j + half] + v0; int px = Round(x + dy * j), py = Round(y - dx * j); Rgb c = Straw[v < 1 ? 0 : v > 5 ? 5 : (int)v]; Put(px, py, c); if (flat) Put(px, py + 1, c);
            }
            x += dx * st; y += dy * st; double q = dx * cs + dy * sn; dy = dy * cs - dx * sn; dx = q;
        }
    }
    void Horn(double sd, double tone)
    {
        P[] path = { N(sd * 12, 130), N(sd * 26, 137), N(sd * 39, 130), N(sd * 43, 111) }; int n = sd > 0 ? 20 : 22;   // 奥の角は先が欠けている
        for (int i = 0; i < n; i++) { double u = i / 22.0, w = 4.7 * Math.Pow(1 - u, .62) + .5; Strand(Along(u, path), Along(u + 1 / 22.0, path), 0, w, w, Bone, tone + .35 + (i == 6 || i == 11 || i == 15 ? -.8 : 0) + u * .4); }
        if (sd > 0) { P e = Along(.9, path); Strand(e, Off(e, -1.5, -5), 0, 1.3, .5, Bone, tone - 1); Strand(e, Off(e, 2.4, -3), 0, .8, .5, Bone, tone); }
        for (int i = 0; i < 3; i++) Coil(N(sd * (13 + i * 2.8), 136 + i * .7), N(sd * (13 + i * 2.8), 124 + i), 1.5, 2.7 - (sd > 0 ? .7 : 0));
    }
    void Coil(P a, P b, double r, double tone) => Strand(a, b, 1.5, r, r, Cord, tone);   // 巻いた縄 1 巻き

    // 太い注連縄：斜めのよりを 1 つずつ
    void Rope(double x0, double y0, double x1, double y1, double sag, double r, double tone)
    {
        for (int i = 0; i <= 12; i++) { double u = i / 12.0; P a = T(Mix(x0, x1, u), Mix(y0, y1, u) - Math.Sin(u * Math.PI) * sag); Strand(Off(a, -1.5, -r), Off(a, 1.5, -r - 1.5), 0, 1.2, 1.2, Void, 0); }   // 下に落ちる影
        int n = (int)Math.Round((x1 - x0) / (r * 1.45));
        for (int i = 0; i <= n; i++)
        {
            double u = i / (double)n; P a = T(Mix(x0, x1, u), Mix(y0, y1, u) - Math.Sin(u * Math.PI) * sag); double k = r * (.8 + .2 * Math.Sin(u * Math.PI)), v = tone - u * 1.2;
            Strand(Off(a, -k * .95, k * .75), Off(a, k * .95, -k * .75), 0, k * .74, k * .74, Cord, v - .4); Strand(Off(a, -k * .7, k * .85), Off(a, k * .5, k * .1), 0, .7, .7, Cord, v + 1);
            Strand(Off(a, -k * 1.45, k * .45), Off(a, k * .4, -k * 1.05), 0, .6, .6, Void, 1);
        }
    }
    void Robe()
    {
        if (shed > .95) return; P[] left = { T(-14, 100), T(-14, 74), T(-23, 42), T(-34, 10) }, right = { T(14, 100), T(12, 74), T(20, 42), T(46, 9) };
        if (shed < .4) Area(Void, (x, y) => .8, left[0], left[1], left[2], Lerp(left[3], left[2], .1), Lerp(right[3], right[2], .1), right[2], right[1], right[0]);
        for (int row = 0; row < 6; row++)
        {
            int n = 12 - row / 2; double v = .95 - row * .165;
            for (int i = 0; i < n; i++)
            {
                if (Hash(i, 61 + row) < shed) continue; double h = Hash(i, 31 + row), h2 = Hash(i, 77 + row), u = (i + .2 + h * .6) / n, vv = Clamp(v + (h2 - .5) * .1); P a = Lerp(Along(vv, left), Along(vv, right), u);
                double ang = (u - .46) * (.5 + 1.0 * vv) + (u > .7 ? (u - .7) * 2.6 * vv : 0) - swing * .02 * vv, len = (19 + 10 * h) * (.75 + .25 * tall) * (u > .75 && row < 2 ? 1.25 : 1); if (a.y + len * Math.Cos(ang) > GroundY + 9) len = Math.Max(7, (GroundY + 9 - a.y) / Math.Max(.3, Math.Cos(ang)));
                double near = 1 - Math.Min(1, Math.Abs(u - .36) * 2.1), tone = 1.75 + near * 1.25 + (h2 > .62 ? 1.1 : 0) - (u > .62 ? (u - .62) * 2.6 : 0) - vv * .35;
                Lock(a, ang, len, 3.2 + h2 * 1.5, (h - .45) * .5 + (u > .7 ? .35 * vv : 0) - swing * .02, tone, i * 13 + row * 7);
            }
        }
    }
    // 肩にかぶさる藁：鐘の下から放射に広がる。奥の長い束 → 手前の短く明るい束
    void Mantle()
    {
        double z = Math.Min(1, tall + .15);
        for (int ring = 0; ring < 3; ring++)
        {
            int n = ring == 0 ? 20 : ring == 1 ? 15 : 10; double span = ring == 0 ? 2.15 : ring == 1 ? 1.75 : 1.25;
            for (int k = 0; k < n; k++)
            {
                int i = (k & 1) == 0 ? k / 2 : n - 1 - k / 2; if (Hash(i, 91 + ring) < shed) continue; double h = Hash(i, 41 + ring), u = (i + .2 + .6 * h) / n * 2 - 1, g = u * span; P a = T(Math.Sin(g) * (15 - ring * 2), 108 - Math.Cos(g) * (ring == 0 ? 3 : 5 + ring));
                Lock(a, g + swing * .014, (ring == 0 ? 25 : ring == 1 ? 14 + 9 * Math.Abs(u) : 9 + 5 * Math.Abs(u)) * (.75 + .45 * h) * z, 3.1 + h * 1.2, (u > 0 ? -1 : 1) * .3 * Math.Abs(u) + swing * .01, (ring == 0 ? 1.5 : 2.6 - ring * .3) + (h > .6 ? .6 : 0) - (u > .25 ? (u - .25) * 1.5 : 0), i * 11 + ring * 5 + 200);
            }
        }
    }
    P Elbow(P a, P c, double droop) => new P(Mix(a.x, c.x, .5), Mix(a.y, c.y, .5) + droop);
    void Arm(P a, P c, double tone, double droop, double bend = 0)   // 枯れ木の腕。縄を巻いた所とむき出しの所がある
    {
        P b = Off(Elbow(a, c, droop), bend, 0); Strand(a, b, 0, 4, 3.5, Wood, tone - .3); Strand(b, c, 0, 3.4, 2.9, Wood, tone);
        for (int s = 0; s < 2; s++)
        {
            P p = s == 0 ? a : b, q = s == 0 ? b : c; double ex = q.x - p.x, ey = q.y - p.y, L = Math.Max(1, Math.Sqrt(ex * ex + ey * ey)); ex /= L; ey /= L; int m = (int)(L / 2.9);
            for (int i = 1; i <= m; i++) { if (i % 6 == 4 || i % 6 == 5) continue; P o = new P(p.x + ex * i * 2.9, p.y + ey * i * 2.9); double w = 4.3 - s * .5; Strand(new P(o.x - ey * w, o.y + ex * w), new P(o.x + ey * w, o.y - ex * w), .8, 1.1, 1.1, Cord, tone + .3 - (Hash(i, s + 3) > .6 ? .7 : 0)); }
        }
        P f = Lerp(b, c, .8); Strand(Off(f, 1, -2), Off(f, 1.5 + swing * .3, -11), 0, 1.1, .5, Straw, 1.8);
    }
    void Claw(P h, P from, double open, double tone)   // 長い鉄の指。甲から 4 本、節で折れる
    {
        double dx = h.x - from.x, dy = h.y - from.y + 6, d = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), a = Math.Atan2(dy / d, dx / d); P palm = new P(h.x + Math.Cos(a) * 5, h.y + Math.Sin(a) * 5); Strand(h, palm, 0, 2.6, 3.6, Iron, tone - .2);
        for (int i = 0; i < 4; i++)
        {
            double o = i - 1.5, b = a - o * (.13 + open * .27), e = b + (o < 0 ? 1 : -1) * (.1 + open * .3) + .12, l = 11 - Math.Abs(o) * 1.2, m = 12 - Math.Abs(o) * 2;
            P k = new P(palm.x + Math.Cos(b) * l, palm.y + Math.Sin(b) * l), t = new P(k.x + Math.Cos(e) * m, k.y + Math.Sin(e) * m); if (t.y > GroundY + 4) t.y = GroundY + 4; if (k.y > GroundY + 4) k.y = GroundY + 4;
            Strand(palm, k, 0, 1.6, 1.3, Iron, tone + .3 - i * .25); Strand(k, t, 0, 1.4, .5, Iron, tone + .5 - i * .25); Strand(Off(k, -.5, .5), k, 0, 1.6, 1.6, Iron, tone + 1 - i * .25);
        }
    }
    void Fist(P q, double ca, double sa, double tone)
    {
        for (int i = 0; i < 4; i++) { double d = 4.4 - i * 2.8; P c = new P(q.x + ca * d, q.y + sa * d); double w = i == 0 || i == 3 ? 3.4 : 4.2; Strand(new P(c.x - sa * w, c.y + ca * w), new P(c.x + sa * w, c.y - ca * w), .8, 1.4, 1.2, Iron, tone - (i & 1) * .5); Strand(new P(c.x - sa * w - ca * 1.4, c.y + ca * w - sa * 1.4), new P(c.x + sa * w - ca * 1.4, c.y - ca * w - sa * 1.4), .8, .5, .5, Iron, 0); }
    }
    // 潮見の槍（落とす武器の絵と同じ形）。head：握った所から穂先まで。後ろは絵の端で切れないように短く見せる
    public P Butt { get; private set; }
    public P SpearMiddle { get; private set; }
    void Spear(P hand, double angle, double head)
    {
        double dx = -Math.Cos(angle), dy = Math.Sin(angle), back = (great ? GreatLong : Long) - head, z = great ? 1.45 : 1; if (!free) {
        if (dy > .05) back = Math.Min(back, (hand.y - 4) / dy); if (Math.Abs(dx) > .05) { double room = dx < 0 ? W - 4 - hand.x : hand.x - 4, ahead = dx < 0 ? hand.x - 3 : W - 3 - hand.x; back = Math.Min(back, room / Math.Abs(dx)); head = Math.Min(head, ahead / Math.Abs(dx)); }
        if (dy < -.05) head = Math.Min(head, (hand.y - 3) / -dy); if (dy > .05) head = Math.Min(head, (H - 4 - hand.y) / dy);
        if (dy < -.05) back = Math.Min(back, (GroundY + 2 - hand.y) / -dy);   // 石突きは地面より下へ出ない
        }
        Butt = new P(hand.x - dx * back, hand.y - dy * back); SpearMiddle = new P(hand.x + dx * (head - back) / 2, hand.y + dy * (head - back) / 2);
        P S(double d, double w = 0) => new P(hand.x + dx * d - dy * w, hand.y + dy * d + dx * w); double b = great ? 44 : 29; keep = true;
        if (dy > .05 && !free) { Strand(S(-back), S(head - b), 0, 3.3 * z, 3.2 * z, Void, .6); Strand(S(head - b - 1, -8.8 * z), S(head - b - 1, 8.8 * z), 0, 2.6, 2.6, Void, .6); Strand(S(head - b), S(head), 0, 6.6 * z, .9, Void, .6); }   // 前へ向けた槍：体の藁に埋もれないように、暗い縁を敷く
        Strand(S(-back), S(head - b + 2), 0, 2.6 * z, 2.4 * z, Shaft, 2.3); for (double d = -back + 8; d < head - b - 4; d += great ? 22 : 16) for (int k = 0; k < (great ? 4 : 2); k++) Strand(S(d + k * 2.4, -3.2 * z), S(d + k * 2.4, 3.2 * z), 0, 1.1, 1.1, Cord, 2.9 - (k & 1) * .5);
        if (great) for (int k = 0; k < 7; k++) { double w0 = (k - 3) * 1.6, len = 17 + 7 * Hash(k, 511); Strand(S(head - b - 9, w0), S(head - b - 9 - len, w0 * 2.3), 0, 1.5, .5, Straw, 3.6 - Math.Abs(k - 3) * .5 + (k & 1) * .7); }   // 大槍だけ：つばの下に藁の束
        double lit = dy * .6 + dx * .8 > 0 ? -1 : 1;
        Area(Bone, (x, y) => { double s = ((x + .5 - hand.x) * -dy + (y + .5 - hand.y) * dx) * lit, t = (x + .5 - hand.x) * dx + (y + .5 - hand.y) * dy; return (Math.Abs(s) < .6 ? 4 : s < 0 ? 3.2 : 1.9) - (Hash(Math.Floor(t / 3), Math.Floor(s / 2)) > .8 ? .9 : 0); }, S(head), S(head - b * .3, 3.6 * z), S(head - b * .62, 6.2 * z), S(head - b * .8, 5.4 * z), S(head - b * .86, 3 * z), S(head - b, 2.8 * z), S(head - b, -2.8 * z), S(head - b * .86, -3 * z), S(head - b * .8, -5.4 * z), S(head - b * .55, -6 * z), S(head - b * .3, -3.6 * z));
        Strand(S(head - b - 1, -8 * z), S(head - b - 1, 8 * z), 0, 1.9 * z, 1.9 * z, Iron, 2.6); for (int k = -1; k <= 1; k += 2) Strand(S(head - b - 3, k * 8.4 * z), S(head - b + (great ? 6 : 1.5), k * 8.4 * z), 0, 1.6, 1.6, Iron, 3); for (int k = 0; k < 3; k++) Strand(S(head - b - 5 - k * 2.3, -3.2 * z), S(head - b - 5 - k * 2.3, 3.2 * z), 0, 1.2, 1.2, Cord, 3 - (k & 1) * .6); keep = false;
    }

    // 飛んでいる槍：紙の真ん中に、槍だけを描く。a＝向き（ふつうの角度。0＝右、π/2＝上）
    public void DrawSpear(double a, bool big = false)
    {
        Array.Clear(Pixels, 0, Pixels.Length); double dx = Math.Cos(a), dy = -Math.Sin(a); free = true; great = big; Spear(new P(W / 2, H / 2), Math.Atan2(dy, -dx), (big ? GreatLong : Long) / 2); free = great = false; Outline();
    }
    bool free, great;   // great：今描いているのは大槍

    // 頭から被った村の鐘。上から見下ろした回転体：上の輪から順に「その点を最初に覆う輪」を探して塗る（口の中は見えない）
    static readonly double[,] Shape = { { 5, 147.5, 1 }, { 7.4, 146.6, 1 }, { 7.6, 145, -1.4 }, { 10, 144.2, .8 }, { 10.6, 142.6, -1.4 }, { 12.8, 141.8, 1.2 }, { 14.2, 139.8, 1 }, { 14, 138, -1.5 }, { 14.6, 134, 0 }, { 15.2, 129, 0 }, { 16, 124, 0 }, { 17, 119.4, 0 }, { 18.2, 118, 1.3 }, { 18.4, 116.4, -1.3 }, { 19.6, 113.6, 0 }, { 21.4, 111, 0 }, { 22.4, 109.6, 1.6 }, { 22.4, 107.8, 1 }, { 21.6, 106.4, -1.6 } };
    const double Flat = .32, Big = .89; static Rgb[] cast;   // Big：鐘の大きさ。cast：まっすぐ立てた鐘の絵（半ドット刻み。1 度だけ作り、傾けて写す）
    const int CW = 104, CH = 108;
    static void Cast()
    {
        cast = new Rgb[CW * CH]; int n = Shape.GetLength(0) * 2 - 1; for (int k = 0; k < cast.Length; k++) cast[k] = new Rgb(-1, 0, 0);
        for (int cy = 0; cy < CH; cy++) for (int cx = 0; cx < CW; cx++)
        {
            double X = (cx + .5 - CW / 2) / 2, Y = 151 - (cy + .5) / 2;
            for (int i = 0; i < n; i++)
            {
                int k = i / 2; bool mid = (i & 1) == 1; double R = mid ? (Shape[k, 0] + Shape[k + 1, 0]) / 2 : Shape[k, 0], h = mid ? (Shape[k, 1] + Shape[k + 1, 1]) / 2 : Shape[k, 1]; if (Math.Abs(X) > R) continue;
                double e = Flat * Math.Sqrt(R * R - X * X); if (Y < h - e || Y > h + e) continue;
                double z = X / R, g = Math.Asin(z), f = Shape[k, 2], v = 3.5 + (i < 4 ? .5 : 0) + f * (f > 0 ? 1 : 1.1) - (z + .42) * (z + .42) * 1.9; if (z > .94) v = .3; bool wall = f == 0, green = false;
                if (wall) { double a = Hash(Math.Floor(g * 9), Math.Floor(h / 4 + Hash(Math.Floor(g * 9), 3) * 3)); v += a > .8 ? .7 : a < .25 ? -.7 : 0; green = Hash(Math.Floor(g * 13 + 40), Math.Floor(h / 3.5)) + (h - 118) / 60 > .86 && v > 1.2; }
                cast[cy * CW + cx] = Pick(green ? Rust : Bell, green ? v - .5 : v); break;
            }
        }
    }
    void BellHead(in Pose p)
    {
        if (cast == null) Cast();
        Horn(1, 2.2); Horn(-1, 2.9);
        for (int i = 0; i < 11; i++) { double a = i / 11.0 * Math.PI * 1.16 - .25, b = a + .42; Strand(N(Math.Cos(a) * 5.6, 143 + Math.Sin(a) * 6), N(Math.Cos(b) * 5.6, 143 + Math.Sin(b) * 6), 0, 1.2, 1.2, Bell, 3.4 - (i < 5 ? 1.2 : 0)); }   // 吊り手の輪
        for (int i = 0; i < 9; i++) { double a = (i / 8.0 - .5) * 2.7; P q = N(Math.Sin(a) * 19, 107 - Math.Cos(a) * 7); Strand(Off(q, 0, 0), Off(q, .8, -3.2), 0, 3, 2.2, Void, .6); }   // 鐘が藁に落とす影
        double chip = Clamp(p.wear - 1); P c = N(0, 122);
        for (int y = (int)c.y - 31; y < c.y + 30; y++) for (int x = (int)c.x - 29; x <= c.x + 29; x++)
        {
            double qx = x + .5 - c.x, qy = y + .5 - c.y, X = (qx * hc - qy * hs) / Big, Y = 104 + (18 - (qx * hs + qy * hc)) / Big; int cx = (int)(X * 2 + CW / 2), cy = (int)((151 - Y) * 2); if (cx < 0 || cy < 0 || cx >= CW || cy >= CH) continue;
            Rgb k = cast[cy * CW + cx]; if (k.r < 0) continue;
            if (chip > .05)   // ふちの欠け：ひびの根元で、三角に割れ落ちた所。中は暗く、奥から光がもれる
            {
                double nx = X * Big + 8, ny = 104 + 18 - (qx * hs + qy * hc) - 100, top = (12.5 - Math.Abs(nx) * 1.45 + (Hash(Math.Floor(nx / 2), 5) - .5) * 4) * chip;
                if (ny < top) { bool rim = ny > top - 1.6; Put(x, y, rim && nx < 0 ? Bell[5] : rim ? Void[0] : p.light < .1 || ny > 7.5 ? Void[1] : Leak[ny > 5 ? 0 : ny > 3 ? 1 : 2]); continue; }
            }
            Put(x, y, k);
        }
        Crack(p); keep = false;
        if (shed > .5) return;
        P s0 = N(1, 100), s1 = N(1 - swing * .3, 95.5); Strand(s0, s1, 0, .8, .8, Cord, 1.6); Strand(s1, Off(s1, -.2, -2.5), 0, 1.7, 2.5, Bell, 3.4);   // 鐘の舌
    }
    static P Line3(P[] q, double u) { double d = Math.Min(2.999, u * 3); int n = (int)d; return Lerp(q[n], q[n + 1], d - n); }
    static readonly Rgb[] Leak = { new Rgb(42, 62, 64), new Rgb(96, 134, 132), new Rgb(170, 206, 198) };
    // ひび：ぎざぎざの割れ目。黒いふちの中に光。開くほど幅が広がる
    void Crack(in Pose p)
    {
        double wide = .7 + 2 * Clamp(p.open); P[] k = { N(-5.5, 100.5), N(-3.5, 107), N(-6, 112), N(-1.5, 117.5), N(-4, 122), N(1.5, 127), N(2.5, 132) }; keep = true; Rgb[] lamp = { new Rgb(42, 62, 64), new Rgb(96, 134, 132), new Rgb(170, 206, 198), new Rgb(228, 243, 234), new Rgb(253, 255, 248) };
        for (int pass = 0; pass < 2; pass++)
        {
            if (pass == 1 && p.light < .1) break;
            for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++)
            {
                double u = (i + j / 6.0) / 6, w = wide * (1.05 - u * .75) * Math.Min(1, .35 + u * 3.2); P a = Lerp(k[i], k[i + 1], j / 6.0), b = Lerp(k[i], k[i + 1], (j + 1) / 6.0);
                if (pass == 0) Strand(Off(a, .6, 0), Off(b, .6, 0), 0, w + .9, w + .9, Void, 0); else if (u > .04 && u < .8 + .16 * p.open) Strand(Off(a, -.3, 0), Off(b, -.3, 0), 0, Math.Max(.5, w - .2), Math.Max(.5, w - .2), lamp, .6 + 3.2 * p.light - (u < .12 || u > .72 ? 1.2 : 0));
            }
        }
        double grown = Clamp(p.wear);   // 傷み：ひびから枝が走る
        if (grown > .05) for (int b = 0; b < 4; b++)
        {
            P[] q = b == 0 ? new[] { k[3], N(4, 116), N(7, 119), N(12.5, 114.5) } : b == 1 ? new[] { k[2], N(-10, 114.5), N(-12, 119), N(-13.5, 123) } : b == 2 ? new[] { k[5], N(5, 124.5), N(9, 127), N(11, 124) } : new[] { k[1], N(1, 105), N(4, 108.5), N(9, 105) };
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 9; i++)
            {
                double u = i / 9.0, v = (i + 1) / 9.0; if (u >= grown || (pass == 1 && (p.light < .1 || u > .75))) break; double w = .8 * (1 - u * .5);
                P a0 = Line3(q, u), a1 = Line3(q, v); if (pass == 0) Strand(Off(a0, .5, 0), Off(a1, .5, 0), 0, w + .35, w + .2, Void, 0); else Strand(a0, a1, 0, .5, .5, lamp, .2 + 1.9 * p.light - u * 1.4);
            }
        }
        Eye = Eye2 = Lerp(k[2], k[3], .7);
    }

    public override void Draw(in Shot shot)
    {
        Pose p = Begin(shot, out swing); shed = Clamp(shot.release); tall = Math.Max(.1, .3 + .7 * p.hy / 20) * .95; lean = p.lean; shift = p.hx; side = Clamp(Math.Cos(Yaw) / Math.Cos(Front), -1, 1.1);
        neck = T(0, 104); if (neck.y > GroundY - 4) neck.y = GroundY - 4; neck.y = Mix(neck.y, GroundY - 3, shed); double tilt = -(p.head + p.lean * .4); hc = Math.Cos(tilt); hs = Math.Sin(tilt);
        bool spear = p.draw > .5 && p.drop < .5, raised = p.by > 112, pulling = p.great > 1.5, front = !pulling && (p.bx > 14 || p.ba > .3 || p.by > 100); great = p.great > .5; double ca = -Math.Cos(p.dy), sa = Math.Sin(p.dy), reach = Clamp(-p.nx / 25);
        P hand = new P(CenterX - (p.hx + p.bx) * side, GroundY - p.by * (.4 + .6 * tall / .95)), far = new P(CenterX + (p.nx - p.hx * .5) * side, GroundY - p.ny * (.4 + .6 * tall / .95)), sh = T(-18, 97), sf = T(Mix(18, -13, reach), 95);
        double hold = spear ? Clamp(p.ba) : 0; far = Lerp(far, new P(hand.x + ca * p.dx, hand.y + sa * p.dx), hold);   // 奥の手も柄を握る
        double mid = hold > .5 ? p.fy - 4 : p.fy - (great ? GreatLong : Long) / 2; Muzzle = new P(hand.x + ca * mid, hand.y + sa * mid);   // 投げる時は槍の真ん中（飛ぶ槍の絵の真ん中）、両手の突きは穂先
        if (spear && !front) Spear(hand, p.dy, p.fy);
        Robe();
        if (shed < .3) for (int i = 0; i < 3; i++) for (int k = 0; k < 2; k++) Lock(T(-8 + i * 7, 69), (i - 1) * .32 - swing * .02, (20 - i % 2 * 4 + (k == 0 ? 2 : 0)) * Math.Min(1, tall + .1), k == 0 ? 4.6 : 3.4, 0, k == 0 ? -4 : 4.4 - i * .4, 300 + i);   // 縄の房
        if (shed < .5) Rope(-15, 75.5, 14, 70, 4, 3.2, 2.9); if (shed < .7) Rope(-17, 85, 16, 82, 5, 4.3, 3.8);
        if (shed < .3) Strand(T(-23, 56), T(27, 44), -4, 1.3, 1.3, Cord, 2, true);
        P fe = Elbow(sf, far, 3); if (shed < .5) Arm(sf, far, 2.2, 3); if (hold < .5 && shed < .5) Claw(far, fe, p.fx, 2.5);
        bool pike = spear && hold > .5 && p.dy > .8, reachBack = !front && !pulling && p.by > 80;   // pike：両手で前へ構えた槍は、鐘と肩の藁の下を通る　reachBack：背へ回した手は鐘に隠れる
        raised |= pulling; if (!raised && shed < .5) Arm(sh, hand, 2.7, 5);
        if (pike) { Spear(hand, p.dy, p.fy); Fist(far, ca, sa, 2.6); Fist(hand, ca, sa, 3.2); }
        if (reachBack) { if (spear) Fist(hand, ca, sa, 2.6); else Claw(hand, Elbow(sh, hand, 5), .6, 2.4); }
        Mantle(); BellHead(p);
        if (raised) Arm(sh, hand, 2.7, 3, -20 * Clamp((p.by - 104) / 36));   // 上げた腕は鐘の手前。ひじを外へ張る
        if (pike || (reachBack && shed < .5)) { Outline(); return; }
        if (spear && front) Spear(hand, p.dy, p.fy);
        if (hold >= .5) Fist(far, ca, sa, 2.6);
        if (spear) Fist(hand, ca, sa, 3.2); else if (shed < .5) Claw(hand, Elbow(sh, hand, 5), .6, 2.9);
        Outline();
    }
}
