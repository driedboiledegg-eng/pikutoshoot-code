using UnityEngine;

// ★ 古い「紙・木」の絵は無くした（2026-11-27 UI をコードだけの点の板に）。
//   名前だけ残して、点の平らな板（Pix の Flat）を返す。新しいコードは Pix / UITheme を直に使う
public static class PaperSprites
{
    public static Sprite Parchment => Pix.Get(Pix.Shape.Flat);
    public static Sprite Tag => Pix.Get(Pix.Shape.Flat);
    public static Sprite Wood => Pix.Get(Pix.Shape.Flat);
    public static Sprite Rule => Pix.Get(Pix.Shape.Flat);
}
