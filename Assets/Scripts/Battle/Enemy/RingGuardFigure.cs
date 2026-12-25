using System;

// ★ 2026-12-25 エルフの国の外の輪を守る若い見張り（斥候・槍衛士・見習い術士）の共通の土台
//   元絵：ArtSource/raw/figures/elf_outer_ring_sheet.png。衣装の決まりは docs/WORLD_DECISIONS.md
//   元絵から変えた所：長い耳は頭巾の影に隠す（初めから人だと分かるため）・斥候は手を地面に着けない（四本足に見えるため）
public abstract class RingGuardFigure : CodeFigure
{
    protected static readonly Rgb Strip = new Rgb(226, 220, 200), StripDark = new Rgb(178, 170, 148), Wraps = new Rgb(178, 158, 128), Shoe = new Rgb(98, 72, 54), Dark = new Rgb(26, 24, 24), Skin = new Rgb(186, 156, 128);

    // 骨組みを解いた結果
    protected P hip, sh, hd, shN, shF, hipN, hipF, kneeN, kneeF, footN, footF, elbowB, handB, elbowD, handD;
    protected double tilt;
    protected void Solve(in Pose p, double torso, double neck)
    {
        hip = new P(p.hx, p.hy + p.jump); sh = new P(hip.x + Math.Sin(p.lean) * torso, hip.y + Math.Cos(p.lean) * torso);
        tilt = p.lean * .25 + p.head;
        hd = new P(sh.x + Math.Sin(tilt) * neck + 1.5, sh.y + Math.Cos(tilt) * neck);
        shN = new P(sh.x, sh.y, 5); shF = new P(sh.x, sh.y, -5); hipN = new P(hip.x, hip.y, 3); hipF = new P(hip.x, hip.y, -3);
        Reach(hipN, new P(p.nx, p.ny + p.jump + 1.5), 16.5, 16.5, 1, out kneeN, out footN); kneeN.z = 5; footN.z = 4;
        Reach(hipF, new P(p.fx, p.fy + p.jump + 1.5), 16.5, 16.5, 1, out kneeF, out footF); kneeF.z = -5; footF.z = -4;
        Reach(shF, new P(sh.x + p.bx, sh.y + p.by), 12.5, 12.5, -1, out elbowB, out handB); elbowB.z = -5; handB.z = -3;
        Reach(shN, new P(sh.x + p.dx, sh.y + p.dy), 12.5, 12.5, -1, out elbowD, out handD); elbowD.z = 6; handD.z = 4;
    }
    protected static P Mid(P a, P b, double u) => new P(Mix(a.x, b.x, u), Mix(a.y, b.y, u), Mix(a.z, b.z, u));
    protected P Q(double f, double u, double z = 0) { double c = Math.Cos(tilt), s = Math.Sin(tilt); return new P(hd.x + f * c + u * s, hd.y - f * s + u * c, z); }
    protected void AddQ(double f, double u, double z = 0) { P q = Q(f, u, z); Add(q.x, q.y, q.z); }
    protected void Set(P e, P e2) { Eye = At(e.x, e.y, e.z); Eye2 = At(e2.x, e2.y, e2.z); }

    // 布を巻いた脚・腕
    protected void Leg(P h, P k, P f, Rgb trousers, double dim)
    {
        Limb(h, k, 3.5, 2.7, trousers.Mul(dim)); Limb(k, f, 2.5, 1.8, Wraps.Mul(dim));
        for (int i = 1; i < 4; i++) { P m = Mid(k, f, i * .24); Line(new P(m.x + 1.6, m.y + .5, m.z), new P(m.x - 1.6, m.y - .5, m.z), Wraps.Mul(dim * .66)); }
        P t = new P(f.x + 5, f.y - .3, f.z); Limb(f, t, 2, 1.5, Shoe.Mul(dim));
    }
    protected void Arm(P s, P e, P h, Rgb sleeve, double dim)
    {
        Limb(s, e, 2.9, 2.3, sleeve.Mul(dim)); Limb(e, h, 2.2, 1.7, Wraps.Mul(dim));
        P m = Mid(e, h, .45); Line(new P(m.x - .8, m.y + 1.4, m.z), new P(m.x + .8, m.y - 1.4, m.z), Wraps.Mul(dim * .66));
        Limb(h, h, 1.6, 1.6, Skin.Mul(dim));
    }
    // 見張りの印の白い結び布
    protected void Knot(P a, double len, double sway)
    {
        keep = true;
        Limb(a, a, 1.6, 1.6, Strip); P b = new P(a.x - 1 + sway * .5, a.y - len, a.z), c = new P(a.x - 3 + sway * .7, a.y - len * .7, a.z);
        Line(a, b, Strip); Line(new P(a.x - .8, a.y, a.z), new P(b.x - .8, b.y + 1, b.z), StripDark); Line(a, c, StripDark);
        keep = false;
    }
}
