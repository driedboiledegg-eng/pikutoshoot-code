using System;

// ★ 2026-12-27 村長の体から落ちた上着 1 枚（FallenCoat が使う）。肩の高さから、空気をはらんでずり落ち、石畳でくしゃりと山になる
//   村長が「返す日まで着ている」出て行った村人の上着なので、戦いが終わるまでその場に残る
public class CoatFigure : BrushFigure
{
    public override float ShadowWidth => 50f;
    protected override double Stride => 1;
    protected override double Weave(double lx, double ly, double fromLeft, double toRight, int y) => 1;
    static readonly Rgb[] Coat = Ramp(0x1a1315, 0x352723, 0x523c33, 0x725547, 0x947160, 0xb49280), Dun = Ramp(0x191416, 0x30282a, 0x4b3f3e, 0x685853, 0x887569, 0xa89484), Blue = Ramp(0x15141c, 0x282734, 0x3c3b4e, 0x545369, 0x706f88, 0x908fa4);
    public int Kind; public double Fall;   // Fall：0＝肩の上、1＝落ち切った
    public override Shot Motion(in Input i) => new Shot();
    public override void Draw(in Shot shot)
    {
        Begin(new Shot(), out _); double u = Clamp(Fall), down = u * u, flat = Ease((u - .62) / .38), h = Mix(24, 0, down), sway = 9 * Math.Sin(u * 5.2) * (1 - flat);
        Rgb[] main = Kind == 1 ? Coat : Dun, lining = Kind == 2 ? Coat : Blue; int s = 200 + Kind * 17; double w = Kind == 1 ? 1.12 : 1;
        P A(double x, double y, double X, double Y) => new P(CenterX + Mix(x + sway, X * w, flat), GroundY - Mix(h + y, Y, flat));
        // 裏地 → 背中 → 襟と片袖。落ち切ると、低い山と、前へ投げ出された袖になる
        Cloth(lining, 1.4, s, 5, 5, .7, .8, new[] { A(-15, 38, -20, 13), A(2, 42, 4, 17), A(20, 34, 30, 11) }, new[] { A(-22, 2, -40, 1), A(2, -4, -2, -3), A(27, 5, 45, 2) });
        Cloth(main, 2.5, s + 3, 4.5, 6, .6, .7, new[] { A(-18, 42, -24, 12), A(-2, 47, -4, 20), A(15, 42, 20, 15) }, new[] { A(-24, 9, -35, 0), A(-4, 3, -10, -4), A(19, 8, 30, -1) }, new[] { .3, .55, 2.4, .66, .4, 1.8 }, new[] { .55, .82, .4, .72 }, lining);
        edgeLit = true;
        Cloth(main, 2.9, s + 7, 3, 3, 1, .4, new[] { A(12, 40, 8, 16), A(22, 32, 24, 13), A(28, 20, 40, 7) }, new[] { A(5, 28, 4, 7), A(14, 20, 20, 4), A(20, 10, 37, -2) });
        Cloth(main, 3.1, s + 9, 2.5, 2, .8, .4, new[] { A(-13, 48, -14, 20), A(-2, 52, -3, 23), A(9, 48, 8, 20) }, new[] { A(-11, 40, -15, 13), A(-1, 42, -4, 15), A(8, 40, 7, 13) });
        edgeLit = false; Outline();
    }
}
