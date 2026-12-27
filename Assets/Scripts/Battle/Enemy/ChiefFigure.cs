using System;

// ★ 2026-12-26 村長ガレス（A 上着。1 章 8 面のボス）
//   見える姿：何枚も重ねた古い上着の塊。顔のあるべき所に、すり減った日の彫り物の石の板。枯れ木の細い腕
//   本当の姿：出て行った村人の上着を、返す日まで着ている村長（中身は描かない）
//   号令：剣を天へ上げ、空の袖がいっせいに持ち上がる。妻が祈ると、板の溝がともる（回復の合図）。妻が先に倒れると、二度とともらない
//   Pose：hy＝背（20 がふつう）、bx・by＝剣を握る手（前・高さ）、dy＝剣の向き（0＝前、下が正、-π/2＝まっすぐ上）、nx・ny＝空いた手（前・高さ）、
//         fy＝刃を伝う灯（0〜10）、ba＝納めた剣の赤い光（居合）、fx＝指の開き（0〜1）、head＝板の傾き（前が正）、open＝上着と袖の持ち上がり（0〜1）、dx＝腰から前へ折れた角（度。負はのけぞり）、wear＝剣を上着の中へ納めている（0〜1）、great＝1 なら突き、draw＝.5 より大きいと剣を持っている、light＝溝の明るさ
public class ChiefFigure : BrushFigure
{
    public override float ShadowWidth => 96f;
    public override bool Heavy => true;
    public override bool HasDeathAct => true;
    public override float DropAt => (float)LetSword;
    public override float FadeFrom => 3.9f;
    public override bool OwnSize => true;
    protected override double Stride => 16;
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;
    const double Front = .61, Down = Math.PI / 2;
    static readonly Rgb[] Coat = Ramp(0x1a1315, 0x352723, 0x523c33, 0x725547, 0x947160, 0xb49280), Dun = Ramp(0x191416, 0x30282a, 0x4b3f3e, 0x685853, 0x887569, 0xa89484), Blue = Ramp(0x15141c, 0x282734, 0x3c3b4e, 0x545369, 0x706f88, 0x908fa4),
        Stone = Ramp(0x272226, 0x4a4246, 0x6d6264, 0x8d8080, 0xada09c, 0xcbbfb6), Wood = Ramp(0x1f1614, 0x3f2d27, 0x634a3e, 0x876a59, 0xab8c78), Blade = Ramp(0x24160f, 0x482e20, 0x6e4731, 0x936345, 0xb4845f, 0xd2a981), Lamp = Ramp(0x6a4a2c, 0xc98a44, 0xf2c274, 0xffe9b4);

    static readonly Pose Calm = new Pose { hy = 20, bx = 50, by = 60, dy = Down - .06, nx = 25, ny = 21, fx = .3, draw = 1, head = .16, lean = .04 };
    static readonly Pose Awake = new Pose { hy = 20, bx = 47, by = 54, dy = .62, nx = 34, ny = 30, fx = .8, draw = 1, head = .02, lean = .1, open = .3 };

    // ★ 2026-12-27 傷み：上着が 1 枚ずつ落ちる。0＝全部着ている、1＝肩の 1 枚が無い（HP 2/3）、2＝右と左の肩も無い（1/3）、3＝倒れる時
    public int Shed { get; private set; }
    bool widow;
    bool planted, letGo, gone;      // 倒れる時：剣は突き立ったまま・手はもう離れた
    public const double ShedAt = .42, WoundEnd = 2.1, WoundEnd2 = 2.9, GriefEnd = 2.3;                        // 傷みの芝居・妻が先に倒れた時（秒）
    public const double Plant = .5, Shed1 = 1.0, Shed2 = 1.55, Slump = 2.25, LetSword = 3.3;                  // 倒れる芝居（秒）
    // 剣を両手で持つ中段の構え（1 枚目が落ちた後の、ふだんの姿）
    static readonly Pose Both = new Pose { hy = 21, bx = 45, by = 55, dy = -.42, nx = 39, ny = 50, fx = 0, draw = 1, head = .04, lean = .05, dx = 0, open = .04 };

    public override Shot Motion(in Input i)
    {
        widow = i.widowed; planted = letGo = gone = false; Shed = i.dead >= 0 ? Math.Max((int)i.wear, i.dead >= Slump ? 3 : i.dead >= Shed2 ? 2 : i.dead >= Shed1 ? 1 : 0) : i.grip >= 0 && i.grip < ShedAt ? (int)i.wear - 1 : (int)i.wear;
        Shot o = Move(i); ref Pose p = ref o.pose; if (i.widowed && i.grief < 0 && i.dead < 0) p.light = 0; if (i.wear < .5 || i.dead >= 0) return o;
        bool grand = i.rally > 0 || i.sinceRally < 1 || i.hail || i.grief >= 0 || i.reeled >= 0 || i.grip >= 0 && i.grip < 1.2;
        if (!grand && p.wear < .5) { p.nx = p.bx - 6; p.ny = p.by - 5 * Math.Sin(p.dy) - 4; p.fx = 0; }        // もう片方の手も柄に添える
        if (i.wear > 1.5 && !grand && i.lunge <= 0 && !i.melee) { p.dx += 12; p.hy -= 1.2; p.head += .1; o.sway += 1.2 * Math.Sin(i.time * 3.4); p.by -= 3; }   // 1/3：背が丸まり、肩で息をする
        return o;
    }
    Shot Move(in Input i)
    {
        if (i.dead >= 0) return Fallen(i.dead);
        Shot o = new Shot { yaw = Front, pose = i.wear > .5 ? Both : i.awake ? Awake : Calm }; double aim = Clamp(i.want, -.5, 1.45), lamp = i.kin; o.pose.light = lamp;
        if (i.entering) return Enter(i.enter);
        if (i.hail) return Hail(i);
        if (i.reeled >= 0)   // 崩された：のけぞって灯が消える → 背を丸めて沈み、剣を杖のように突いてこらえる
        {
            o.pose = Calm; o.pose.light = 0;
            if (i.reeled < .22) { o.pose.hy = 19; o.pose.dx = -8; o.pose.head = -.3; o.pose.bx = 58; o.pose.by = 70; o.pose.dy = -.5; o.pose.hx = -5; o.pose.open = .7; o.sway = 10; o.speed = Snap; }
            else { o.pose.hy = 17; o.pose.dx = 34; o.pose.head = .6 + .04 * Math.Sin(i.time * 2.6); o.pose.bx = 54; o.pose.by = 62; o.pose.dy = 1.5; o.pose.nx = 44; o.pose.ny = 22; o.pose.open = 0; o.speed = Normal * .6; }
            return o;
        }
        if (i.grief >= 0) return Grief(i);
        if (i.grip >= 0) return i.tolls >= 2 ? Kneel(i.grip) : Slip(i.grip);
        if (i.rally > 0 || i.sinceRally < 1 && i.lunge <= 0 && !i.melee)   // 号令：剣を天へ、袖がいっせいに持ち上がる → 前へ振り下ろして指す
        {
            // 剣を体の後ろへ引いて沈む → 天へ掲げる（ここをいちばん長く見せる）→ 袖が 1 本ずつ持ち上がり、灯が溝から剣先へ昇る → 放つ時は、掲げたままもう一段伸び上がる → 前へ振り下ろして指す
            double r = i.rally;
            if (r > 0 && r < .16) { o.pose = Gather; o.speed = 13; }
            else if (r > 0) { o.pose = Aloft; double q = Clamp((r - .3) / .6); o.pose.open = r < .22 ? .3 : .3 + .6 * q; o.pose.light = Clamp((r - .26) / .2); o.pose.fy = 10 * Clamp((r - .4) / .5); o.sway = r < .24 ? 9 : 1.6 * Math.Sin(i.time * 11) * q; o.speed = r < .24 ? Quick : Normal; }
            else if (i.sinceRally < .62) { o.pose = Aloft; o.pose.hy = 23.5; o.pose.bx = 58; o.pose.by = 109; o.pose.dx = -9; o.pose.head = -.72; o.pose.open = 1; o.pose.light = 1; o.pose.fy = 10; o.sway = i.sinceRally < .12 ? 12 : 2 * Math.Sin(i.time * 12); o.speed = Snap; }
            else { o.pose.bx = 58; o.pose.by = 58; o.pose.dy = Math.Min(aim, .5); o.pose.lean = .22; o.pose.head = .1; o.pose.open = .4; o.pose.light = i.widowed ? 0 : 1; o.pose.nx = 20; o.pose.ny = 24; o.pose.fx = 1; o.sway = -9; o.speed = Snap; }
            return o;
        }
        if (i.iai && (i.lunge > 0 && !i.melee || i.melee && i.strikes == 0))   // 居合：剣を上着の中へ納め、袖が全部止まる → 布のすき間が赤く光る → 納めたまま走る → 抜きざまに斬る
        {
            bool dash = i.lunge > 1.01 || i.melee; double w = i.windT, hot = dash ? 1 : Clamp((w - .34) / .5); o.pose = Sheathed; o.pose.ba = hot; o.pose.light = lamp;
            if (dash) { o.pose.wear = 0; o.pose.bx = 10; o.pose.by = 44; o.pose.dy = 2.62; o.pose.lean = .4; o.pose.hx = 5; o.pose.hy = 16; o.pose.open = .55; o.pose.head = .1; o.sway = -8; o.speed = Quick; }
            else { if (w > .3) o.sway = hot > .9 ? 1.1 * Math.Sin(i.time * 44) : 0; o.speed = w < .3 ? Normal : Slow; }
            return o;
        }
        if (i.lunge > 0 && !i.melee)   // 踏み込み：沈んで剣を引く → 上着をなびかせて走る
        {
            double q = Ease(i.lunge * 1.4); bool run = i.lunge > 1.01; o.pose = Awake; o.pose.light = lamp;
            o.pose.bx = Mix(44, 8, q); o.pose.by = Mix(54, 40, q); o.pose.dy = Mix(.6, 2.3, q); o.pose.hy = 20 - 3.5 * q; o.pose.lean = run ? .34 : .06 + .12 * q; o.pose.head = run ? .02 : .2 * q; o.pose.hx = run ? 4 : -6 * q; o.pose.open = run ? .5 : .15; o.pose.nx = run ? 52 : 40; o.pose.ny = run ? 44 : 34; o.pose.fx = 1; o.sway = run ? 9 : 0; o.speed = run ? Quick : Normal; return o;
        }
        if (i.guardWind >= 0 || i.guards > 0 && i.sinceGuard < .55) return Parry(o, i);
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

    // 矢を弾く：足を止め、剣を小さく引く → 矢の来る向きを横切って払う → 払った形で止まる。振り下ろしと振り上げを交互に
    static Shot Parry(Shot o, in Input i)
    {
        Pose p = Awake; p.light = o.pose.light; double a = Clamp(i.guardAim, -.4, 1.2); p.nx = 26; p.ny = 40; p.fx = .4; p.open = .12; p.lean = .04;
        bool wind = i.guardWind >= 0, down = ((wind ? i.guards : i.guards - 1) & 1) == 0;
        double low = Ease((a - .3) / .7);   // 下から来る矢ほど、剣を体の正面の低い所で払う
        if (wind) { if (down) { p.bx = Mix(40, 50, low); p.by = Mix(88, 84, low); p.dy = Mix(a - 1.75, -.7, low); p.hy = 21; p.head = -.08; } else { p.bx = Mix(34, 6, low); p.by = Mix(38, 40, low); p.dy = Mix(a + 1.35, 2.5, low); p.hy = 18.5; p.head = .12; } o.speed = Quick; }
        else { if (down) { p.bx = Mix(54, 14, low); p.by = Mix(44, 38, low); p.dy = Mix(a + .6, 2.05, low); p.hy = 18.5; p.lean = .16; p.head = .16; } else { p.bx = Mix(54, 30, low); p.by = Mix(66, 42, low); p.dy = Mix(a - .8, .75, low); p.hy = 21; p.lean = .06; p.head = -.1; } p.open = .3; o.sway = i.sinceGuard < .1 ? (down ? -7 : 7) : 0; o.speed = Snap; }
        o.pose = p; return o;
    }

    // 剣術の三連（EnemySwordMotion と同じ時刻）：袈裟 → 逆袈裟 → 突き。振りかぶる → 止まる → 斬る → 振り切った所で止まる
    static Shot Cut(Shot o, in Input i, double aim)
    {
        Pose p = Awake; p.light = o.pose.light; bool hit = i.strikes > 0 && i.sinceStrike < .26; int k = (hit ? i.strikes - 1 : i.strikes) % 3; p.nx = 40; p.ny = 40; p.fx = 1;
        if (!hit && i.strikes >= 3) { p.hy = 19; p.bx = 54; p.by = 52; p.dy = .3; p.nx = 22; p.ny = 40; p.head = .06; p.lean = .1; o.pose = p; o.speed = Slow; return o; }   // 残心：剣先を相手へ向けたまま止まる
        if (!hit)
        {
            if (k == 0) { p.bx = 34; p.by = 101; p.dy = -2.05; p.dx = -5; p.lean = -.1; p.head = -.08; p.hx = -5; p.hy = 21.5; p.open = .4; }
            else if (k == 1) { p.bx = 14; p.by = 36; p.dy = 2.5; p.lean = .2; p.head = .16; p.hy = 17.5; p.hx = 2; p.open = .2; }
            else { p.bx = 12; p.by = 58; p.dy = aim; p.lean = -.02; p.hx = -6; p.hy = 18.5; p.open = .15; p.nx = 54; p.ny = 48; }
            o.pose = p; o.sway = k == 1 ? -4 : 5; o.speed = Quick; return o;
        }
        if (i.iai && k == 0) { p.bx = 57; p.by = 66; p.dy = aim - 1.2; p.lean = .3; p.hx = 6; p.hy = 19; p.open = .95; p.nx = -10; p.ny = 40; p.fx = 1; p.ba = .6; o.sway = 12; }
        else if (k == 0) { p.bx = 50; p.by = 36; p.dy = aim + .75; p.lean = .34; p.hx = 8; p.hy = 18; p.open = .55; p.nx = 6; p.ny = 40; o.sway = -9; }
        else if (k == 1) { p.bx = 52; p.by = 80; p.dy = aim - 1.5; p.lean = .1; p.hx = 8; p.hy = 21.5; p.head = -.1; p.open = .75; p.nx = 10; p.ny = 30; o.sway = 9; }
        else { p.bx = 52; p.by = 54; p.dy = aim; p.great = 1; p.lean = .32; p.hx = 8; p.hy = 17.5; p.open = .5; p.nx = 0; p.ny = 46; o.sway = -9; }
        o.pose = p; o.speed = Snap; return o;
    }

    // 剣を天へ突き上げる：村長の決めの形（登場と号令）。胸を開いて頭（石の板）を持ち上げ、斜め上の剣先を見上げる。空いた手は後ろへ引いて釣り合いを取る
    static readonly Pose Aloft = new Pose { hy = 22.5, bx = 55, by = 103, dy = -1.05, nx = -30, ny = 38, fx = 1, draw = 1, head = -.62, lean = -.05, dx = -7, open = 1 };
    // 突き上げる前：剣を胸の前に引き寄せて沈む。剣先はもう天を向いている
    static readonly Pose Gather = new Pose { hy = 17.5, bx = 43, by = 45, dy = -1.05, nx = 44, ny = 36, fx = .3, draw = 1, head = -.1, lean = .1, dx = 7, open = .04 };
    // 剣術の正しい構え：背すじを伸ばし、剣を体の前に真っすぐ立てる
    static readonly Pose Proper = new Pose { hy = 21.5, bx = 37, by = 58, dy = -1.36, nx = 30, ny = 40, fx = .15, draw = 1, head = -.02, lean = -.02, dx = -2, open = 0 };
    // 剣を上着の中へ納めた形（居合）
    static readonly Pose Sheathed = new Pose { hy = 16.5, bx = 21, by = 47, dy = 2.72, nx = 32, ny = 40, fx = .1, draw = 1, head = .3, lean = .2, open = 0, wear = 1 };

    // 登場（時間割は BossEntranceAct.Hoist と共通）：戸口で背を丸めた布の山 → 腰・背・頭の順に、だんだん姿勢を正す → 正しい構えで止まる → 剣を引き寄せる → 天へ突き上げて見上げる（決め）→ そのまま妻の灯を待つ
    public const double EnterStir = .55, EnterRise = .95, EnterBack = 1.75, EnterProper = 2.45, EnterCoil = 3.15, EnterHoist = 3.5, EnterLit = 3.6, EnterLength = 4.7;
    const double Heavy_ = 4.6;   // だいたい 0.9 秒かけて着く
    static Shot Enter(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Heavy_ }; o.pose.light = 0; o.pose.open = 0;
        if (t < EnterRise)   // 背を丸めて、うつむいている（つぶさない。布は肩から垂れたまま）
        {
            o.pose.hy = 18; o.pose.dx = 40; o.pose.lean = 0; o.pose.head = .7; o.pose.bx = 52; o.pose.by = 17; o.pose.dy = .16; o.pose.nx = 44; o.pose.ny = 15; o.pose.fx = .2;
            if (t > EnterStir) { o.pose.fx = .9; o.pose.nx = 50; o.pose.dx = 38; o.speed = Slow; }              // 指が動き、柄を握り直す
        }
        else if (t < EnterBack) { o.pose.hy = 19.5; o.pose.dx = 26; o.pose.head = .52; o.pose.bx = 50; o.pose.by = 30; o.pose.dy = .75; o.pose.nx = 44; o.pose.ny = 24; o.pose.fx = .5; o.sway = 2; }          // 膝と腰が伸びる。頭はまだ垂れている
        else if (t < EnterProper) { o.pose.hy = 21; o.pose.dx = 8; o.pose.head = .26; o.pose.bx = 44; o.pose.by = 48; o.pose.dy = .1; o.pose.nx = 36; o.pose.ny = 34; o.pose.fx = .3; o.sway = -1.5; }   // 背が起きる。剣先が地面を離れる
        else if (t < EnterCoil) { o.pose = Proper; o.speed = 7; }                                               // 最後に頭が上がり、構えが決まって止まる
        else if (t < EnterHoist) { o.pose = Gather; o.speed = 13; }
        else { o.pose = Aloft; o.sway = t < EnterLit + .06 ? 11 : 1.3 * Math.Sin(t * 4); o.speed = t < EnterLit + .12 ? 46 : Slow; }
        return o;
    }
    // 掲げたまま待つ → 灯が剣先に届き、刃を伝って石の溝にともる
    static Shot Hail(in Input i)
    {
        Shot o = new Shot { yaw = Front, pose = Aloft, speed = Normal }; double s = i.sinceLamp; o.sway = 1.5 * Math.Sin(i.time * 5);
        if (s >= 0) { o.pose.fy = 10 * Clamp(s / .22); o.pose.light = Clamp((s - .2) / .25); if (s > .2) o.pose.hy = 23; if (s < .1) o.sway = 7; }
        else o.pose.open = .55;
        return o;
    }

    // HP 2/3：のけぞる → 肩の上着がずり落ち、空いた手がそれを追う（が、届かない）→ 手を柄へ戻し、両手で中段に構え直す
    static Shot Slip(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm }; o.pose.light = 0;
        if (t < .28) { o.pose.hy = 19; o.pose.dx = -9; o.pose.head = -.34; o.pose.bx = 58; o.pose.by = 66; o.pose.dy = -.3; o.pose.hx = -6; o.pose.open = .55; o.sway = 10; o.speed = Snap; }
        else if (t < 1.2) { o.pose.hy = 18.5; o.pose.dx = 16; o.pose.head = .42; o.pose.bx = 50; o.pose.by = 38; o.pose.dy = 1.0; o.pose.nx = t < .7 ? -44 : -38; o.pose.ny = t < .7 ? 52 : 30; o.pose.fx = 1; o.pose.lean = -.06; o.sway = -2; o.speed = t < .7 ? 12 : 6; }
        else { o.pose = Both; o.pose.hy = 21.5; if (t < 1.5) { o.pose.by = 60; o.pose.dy = -.9; } o.sway = t < 1.4 ? 4 : 0; o.speed = 11; }
        return o;
    }
    // HP 1/3：大きくのけぞる → 膝が落ち、剣を杖にすがる。上着がもう 1 枚落ちる → 震えながら立ち上がる → 両手で構え、顔を上げる
    static Shot Kneel(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm }; o.pose.light = 0;
        if (t < .32) { o.pose.hy = 18.5; o.pose.dx = -13; o.pose.head = -.5; o.pose.bx = 58; o.pose.by = 72; o.pose.dy = -.6; o.pose.hx = -9; o.pose.open = .8; o.sway = 13; o.speed = Snap; return o; }
        if (t < 1.15) { o.pose.hy = 14.5; o.pose.dx = 36; o.pose.head = .66; o.pose.bx = 54; o.pose.by = 66; o.pose.dy = 1.55; o.pose.nx = 48; o.pose.ny = 62; o.speed = 15; o.sway = t < .6 ? -5 : 0; return o; }
        if (t < 2.05) { double u = Ease((t - 1.15) / .9); o.pose.hy = 15 + 5.2 * u; o.pose.dx = 34 - 22 * u; o.pose.head = .6 - .3 * u; o.pose.bx = 54; o.pose.by = 66; o.pose.dy = 1.55; o.pose.nx = 48; o.pose.ny = 62; o.sway = 1.5 * Math.Sin(t * 38) * (1 - u * .6); o.speed = 13; return o; }
        o.pose = Both; o.pose.hy = 21.5; o.pose.by = 60; o.pose.dy = -.75; o.pose.head = -.16; o.pose.open = .35; o.sway = t < 2.2 ? 8 : 0; o.speed = Quick; return o;
    }
    // 妻が先に倒れた：動きが止まる → 妻の方を向き、剣が下がる。溝の灯が一度だけ揺れて、消える → うつむく → 向き直り、両手で構える
    static Shot Grief(in Input i)
    {
        double t = i.grief; Shot o = new Shot { yaw = Front, pose = Calm }; o.pose.light = t < .55 ? .7 : t < 1.25 ? .3 + .25 * Math.Sin(t * 21) : 0;
        if (t < .3) { o.pose.head = -.1; o.pose.bx = 50; o.pose.by = 52; o.pose.dy = .3; o.speed = Quick; }
        else if (t < 1.2) { o.pose.hy = 22; o.pose.dx = -6; o.pose.head = -.58; o.pose.bx = 32; o.pose.by = 34; o.pose.dy = 1.75; o.pose.nx = 62; o.pose.ny = 92; o.pose.fx = 1; o.speed = 8; }          // 手をのばす
        else if (t < 1.75) { o.pose.hy = 17; o.pose.dx = 24; o.pose.head = .62; o.pose.bx = 46; o.pose.by = 36; o.pose.dy = 1.4; o.pose.nx = 30; o.pose.ny = 22; o.pose.fx = .3; o.speed = 7; }
        else { o.pose = Both; o.pose.hy = 21.5; o.pose.head = -.06; o.speed = 12; }
        return o;
    }

    // 倒れる：のけぞる → 剣を突き立て、両手ですがる → 上着が 1 枚ずつ落ち、背が低くなっていく。溝の灯が消える → 手が離れ、残った上着の上に石の板が落ちる。剣だけが立って残る
    Shot Fallen(double t)
    {
        Shot o = new Shot { yaw = Front, pose = Calm, speed = Normal }; ref Pose p = ref o.pose; planted = t >= Plant - .06; letGo = t >= Slump; gone = t >= LetSword; if (gone) o.phase = .5;   // 絵が止まっていても、剣が消えた絵へ描き直す
        p.bx = 54; p.by = 66; p.dy = Down; p.nx = 49; p.ny = 60; p.fx = 0; p.light = widow ? 0 : t < Shed1 ? .6 : t < Shed2 ? .25 + .2 * Math.Sin(t * 24) : 0;
        if (t < .3) { p.hy = 19.5; p.dx = -10; p.head = -.4; p.by = 84; p.dy = -.2; p.open = .6; o.sway = 10; o.speed = Snap; }
        else if (t < Plant) { p.hy = 18; p.dx = 10; p.by = 92; p.head = .1; o.speed = Quick; }
        else if (t < Slump) { double u = Clamp((t - Plant) / (Slump - Plant)); p.hy = 18 - 5 * u; p.dx = 22 + 18 * u; p.head = .3 + .4 * u; o.sway = (1 + 1.4 * u) * Math.Sin(t * 41); o.speed = 13; }
        else { p.hy = t < Slump + .16 ? 7 : 1; p.dx = 30; p.head = .75; p.nx = 40; p.ny = 14; p.fx = .8; o.speed = 15; }
        return o;
    }

    // ─── 置き場所（x：体の真ん中から右が正、y：地面から上） ───
    double tall, lean, shift, swing, fold;
    // 高さ y の所の体の中心は、腰（34）から上が fold だけ前へ折れる。押しつぶさずに、背を丸める・のけぞる
    P T(double x, double y)
    {
        double low = Clamp(1 - y / 90), Y = y * tall, fx = 0, turn = 0;
        if (Math.Abs(fold) > .01 && Y > 34) { double rest = Y - 34, soft = Math.Min(rest, 30), k = fold / 30; double end = k * soft; fx = (1 - Math.Cos(end)) / k; double up = Math.Sin(end) / k; if (rest > 30) { fx += Math.Sin(fold) * (rest - 30); up += Math.Cos(fold) * (rest - 30); } Y = 34 + up; turn = end; }
        return new P(CenterX + x * (1 + (1 - tall) * .22 * low) * Mix(1, Math.Cos(turn), .55) - fx - Math.Sin(lean) * Y * .8 - shift * (1 - low * .6) + swing * low * .8, GroundY - Y + x * .04 - x * Math.Sin(turn) * .5);
    }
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
    // 残像に使う、木剣の形（刃と鍔だけ）
    static readonly FolkArms.Paint Wooden = (d, w, ld, lw) => { double a = Math.Abs(w); bool on = d >= 8 && d <= 11 ? a < 8.5 : d > 11 && d < 58 && a < (d > 47 ? (58 - d) * .4 : 4.2); Rgb c = Blade[w < 0 ? 4 : 2]; return on ? new FolkArms.Ink { r = (byte)c.r, g = (byte)c.g, b = (byte)c.b, a = 255 } : default; };
    static readonly Rgb[] Ember = Ramp(0x4a1410, 0x8e2418, 0xd8402a, 0xff7a4a);
    // 刃を伝う灯：手元から先へ（from〜to は刃の長さの割合）。まわりは橙、芯は明るい
    void BladeLight(P hand, double angle, double k)
    {
        if (k < .05) return; keep = true; double dx = -Math.Cos(angle), dy = Math.Sin(angle), end = 12 + 44 * k;
        P S(double d, double w = 0) => new P(hand.x + dx * d - dy * w, hand.y + dy * d + dx * w);
        Strand(S(12), S(end), 0, 1.6, 1.1, Lamp, .7); Strand(S(12), S(end - 1), 0, .7, .6, Lamp, 2.4);
        if (k > .9) { Strand(S(55, -1), S(61, 0), 0, 2.2, .7, Lamp, 2); Strand(S(56), S(60), 0, 1, .5, Lamp, 3); }   // 剣先に灯がともる
        keep = false;
    }
    // 居合：納めた剣の赤い光が、上着のすき間と虫食いからもれる
    void SeamGlow(P hand, double angle, double k)
    {
        if (k < .05) return; keep = true; double dx = -Math.Cos(angle), dy = Math.Sin(angle);
        P S(double d, double w = 0) => new P(hand.x + dx * d - dy * w, hand.y + dy * d + dx * w);
        double[] a = { 7, 17, 25, 36, 47 }, b = { 14, 22, 33, 43, 53 };
        for (int i = 0; i < a.Length; i++) { double u = Clamp(k * 1.9 - i * .2); if (u <= .05) continue; double w = i % 2 == 0 ? .8 : -1.2; Strand(S(a[i], w), S(Mix(a[i], b[i], u), w * .4), i % 2 == 0 ? .8 : -.8, 2.4 * u, 1.3, Ember, .7 + u); Strand(S(a[i] + 1, w), S(Mix(a[i], b[i] - 1, u), w * .4), i % 2 == 0 ? .8 : -.8, .9, .6, Ember, 3 * u); }
        keep = false;
    }
    void Fist(P q, double angle, double tone)
    {
        double ca = -Math.Cos(angle), sa = Math.Sin(angle);
        for (int i = 0; i < 4; i++) { double d = 4.2 - i * 2.6; P c = new P(q.x + ca * d, q.y + sa * d); double w = i == 0 || i == 3 ? 3 : 3.6; Strand(new P(c.x - sa * w, c.y + ca * w), new P(c.x + sa * w, c.y - ca * w), .8, 1.3, 1.1, Wood, tone - (i & 1) * .6); Strand(new P(c.x - sa * w - ca * 1.3, c.y + ca * w - sa * 1.3), new P(c.x + sa * w - ca * 1.3, c.y - ca * w - sa * 1.3), .8, .5, .5, Wood, 0); }
    }

    // 顔のあるべき所の石の板：すり減った日の彫り物。右上が欠けている
    static readonly double[] Ray = { .10, .62, 1.08, 1.74, 2.16, 2.80, 3.22, 3.80, 4.36, 4.78 };
    double look;
    void Disc(P c, double tilt, double light)
    {
        double kx = 1.05 - .35 * Math.Max(0, look), ky = .45 + .75 * Math.Max(0, look) - .8 * Math.Max(0, -look), flat = 1 - .16 * Math.Abs(look);   // 上を向くと、板の厚みは下に見え、丸が縦に少しつぶれる
        const double R = 20; double cs = Math.Cos(tilt), sn = Math.Sin(tilt); keep = true;
        if (look < .15) for (int i = 0; i < 9; i++) Strand(Off(c, 4 + i, -14 + i), Off(c, 6 + i, -19 + i * .6), 0, 3, 2, Thread, 0);
        for (int y = (int)(c.y - R - 3); y <= c.y + R + 6; y++) for (int x = (int)(c.x - R - 3); x <= c.x + R + 9; x++)
        {
            double qx = x + .5 - c.x, qy = y + .5 - c.y; int z = -1; double X = 0, Y = 0, d = 0, a = 0, chip = 0;
            for (int k = 0; k <= 5; k++)   // 0＝表、奥へ 5 ドットの厚み
            {
                double ex = qx - k * kx, ey = (qy - k * ky) / flat; X = (ex * cs + ey * sn) / .9; Y = -ex * sn + ey * cs; d = X * X + Y * Y; if (d > (R + 1.4) * (R + 1.4)) continue; d = Math.Sqrt(d); a = d > 7.5 ? Math.Atan2(Y, X) : 0;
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
        Pose p = Begin(shot, out swing); tall = Math.Max(.1, .25 + .75 * p.hy / 20); lean = p.lean; shift = p.hx; fold = p.dx * Math.PI / 180; double side = Clamp(Math.Cos(Yaw) / Math.Cos(Front), -1, 1.1), o = Clamp(p.open), fl = swing * o * .6, z = .4 + .6 * tall;
        P hand = new P(CenterX - (p.hx + p.bx) * side, GroundY - p.by * z), claw = new P(CenterX - (p.nx + p.hx * .5) * side, GroundY - p.ny * z); bool sword = p.draw > .5 && p.drop < .5; if (planted) hand = new P(CenterX - 52 * side, GroundY - 57); bool back = p.wear > .5;   // 剣が体の後ろに隠れるのは、居合で納めている間だけ
        Muzzle = new P(hand.x - Math.Cos(p.dy) * 40, hand.y + Math.Sin(p.dy) * 40);
        // 後ろの空の袖（持ち上がる時だけ外へ出る）
        if (o > .12)
        {
            double e = Ease(o * 1.7), e2 = Ease(o * 1.7 - .3), e3 = Ease(o * 1.7 - .65); Flap(T(16, 92), T(Mix(26, 32, e), Mix(70, 106, e)), T(Mix(30, 50, e) + fl, Mix(52, 118, e)), 15, 12, Dun, 2.9, 3);
            if (e2 > .02 && Shed < 2) Flap(T(-20, 72), T(Mix(-26, -46, e2), Mix(56, 74, e2)), T(Mix(-28, -68, e2) + fl, Mix(40, 80, e2)), 15, 11, Coat, 2.9, 5); if (e3 > .02 && Shed < 1) Flap(T(24, 80), T(Mix(30, 48, e3), Mix(60, 84, e3)), T(Mix(34, 56, e3) + fl, Mix(46, 88, e3)), 15, 12, Coat, 2.6, 8);
        }
        if (back && sword) Sword(hand, p.dy);
        hidden = .38 * (1 - Clamp(o * 3)) * Clamp((p.hy - 12) / 6);
        // いちばん下の上着：床に広がって右奥へ引く
        Cloth(Dun, 1.7, 11, 8, 7, .45, 1, Q(-24, 84, 0, 101, 26, 90, 34, 70), Blend(o, Q(-44, 5, -8, 1, 32, 4, 74, 9), Q(-62, 7, -14, 0, 32, 3, 74, 14)), new[] { .82, .72, 2.6, .62, .8, 1.8 });
        // 右へ流れる 2 枚：茶と、藍の継ぎ
        if (Shed < 2) Cloth(Coat, 2, 23, 4.5, 7, .4, 1, Q(8, 98, 26, 90, 36, 66), Blend(o, Q(20, 10, 44, 9, 72, 15), Q(24, 14, 56, 22, 78, 44)), new[] { .7, .76, 2.4 });
        Cloth(Blue, 1.9, 33, 5, 6, .7, .8, Q(2, 74, 14, 78, 26, 72), Blend(o, Q(4, 10, 24, 6, 46, 10), Q(2, 8, 26, 6, 54, 18)), null, new[] { .42, .95, .30, .58 }, Dun);
        // 左前の 3 枚
        Cloth(Dun, 2.4, 41, 3, 6, .8, .4, Q(-34, 74, -26, 82, -16, 80), Blend(o, Q(-43, 9, -32, 5, -20, 7), Q(-70, 26, -46, 12, -22, 8)));
        Cloth(Coat, 2.3, 47, 3, 6, .8, .6, Q(-28, 76, -16, 80, -4, 76), Blend(o, Q(-32, 14, -18, 8, -4, 12), Q(-44, 14, -22, 7, -4, 10)));
        Cloth(Coat, 2.7, 53, 3, 7, .7, .8, Q(-12, 72, -2, 78, 8, 74), Blend(o, Q(-10, 8, 6, 2, 20, 8), Q(-12, 7, 4, 2, 20, 6)), null, new[] { .1, .5, .55, .74 }, Blue);
        hidden = 0;
        // 空いた手：上着のすき間から垂れる枯れ木の腕
        P ar = T(-6, 58), el = new P(Mix(ar.x, claw.x, .5) + 5 * (1 - o), Mix(ar.y, claw.y, .52) + 4); Limbs(ar, el, claw, 2.4); Claw(claw, el, p.fx, 2.7);
        // 肩に重なる上着：虫食いと縫い目。号令で外へひるがえる
        if (Shed < 1) Cloth(Dun, 2.3, 61, 4, 9, .5, 1.1, Q(4, 102, 20, 96, 32, 78), Blend(o, Q(20, 50, 38, 42, 58, 40), Q(26, 62, 52, 66, 78, 74 + fl)), new[] { .35, .55, 3, .62, .7, 2.2, .22, .8, 1.8 });
        Cloth(Coat, 2.9, 67, 3, 9, .6, .8, Q(-14, 90, 0, 98, 14, 94), Blend(o, Q(-20, 58, 0, 42, 24, 36), Q(-16, 52, 14, 42, 48, 52)), new[] { .72, .6, 2.2 });
        if (Shed < 2) Cloth(Coat, 2.6, 71, 2.6, 6, .7, .3, Q(-36, 74, -28, 84, -18, 86), Blend(o, Q(-42, 46, -30, 40, -16, 48), Q(-66, 58 - fl, -42, 40, -16, 42)));
        // 剣の腕
        P sh = T(-28, 76), el2 = new P(Mix(sh.x, hand.x, .5) + 2, Mix(sh.y, hand.y, .5) + 5);
        if (letGo) { if (!gone) Sword(hand, Down); }
        else if (!sword && p.drop > .5) { Limbs(sh, el2, hand, 2.4); Claw(hand, el2, .6, 2.6); }
        else { Limbs(sh, el2, hand, 2.6); Sleeve(sh, Lerp(sh, el2, .6), Lerp(el2, hand, .25), 7.5, 6, Coat, 2.6, 9); Limbs(Lerp(el2, hand, .3), Lerp(el2, hand, .6), hand, 2.8); if (!back) { Sword(hand, p.dy); BladeLight(hand, p.dy, p.fy / 10); if (p.ba > .3) SeamGlow(hand, p.dy, p.ba); } else SeamGlow(hand, p.dy, p.ba); Fist(hand, p.dy, 3); }
        Track(hand, -Math.Cos(p.dy), Math.Sin(p.dy), 60, 9, 34, 56, p.great > .5, sword && !back && !planted ? Wooden : null);
        // 襟と板
        P n = T(-24, 86); Cloth(Dun, 2.6, 83, 3, 5, .7, .8, Q(-30, 94, -12, 104, 8, 98), Q(-40, 72, -16, 66, 8, 74));
        double see = Clamp(-p.head / .7), nod = Clamp(p.head / .7);   // see＝見上げる（首が伸び、板の顔が天を向く）、nod＝うつむく
        if (see > .15) Limbs(Off(n, 6, -6), Off(n, 5, 4 * see), Off(n, 3, 12 * see), 1.6);   // 襟から伸びる枯れ木の首
        P f = new P(n.x - Math.Sin(Math.Max(p.head, 0) + p.lean) * 8 + 3 * see, Math.Min(n.y + nod * 6 - 17 * see, GroundY - 13)); look = see - nod; Disc(f, -.25 - Math.Max(p.head, 0) * .8 + see * .42, p.light);
        if (back && p.ba > .3) for (int i = -3; i <= 3; i++) { P q = Off(f, i * 2.2, -17 - (i & 1)); keep = true; Put(Round(q.x), Round(q.y), Pick(Ember, p.ba * 2.6 - Math.Abs(i) * .4)); keep = false; }
        Outline();
    }
}
