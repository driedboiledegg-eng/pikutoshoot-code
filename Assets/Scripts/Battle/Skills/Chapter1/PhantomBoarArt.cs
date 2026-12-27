using UnityEngine;

// ★ 2026-12-26 自分が使う「幻猪の突進」の猪。コードで描く猪（BoarFigure）を、淡い青の光でできた姿（Friend＝3）で描き、絵にして使い回す
//   赤は敵の攻撃の色なので、自機の炎と同じ青にする。絵は右向き・真ん中が基準。要る時に 1 枚ずつ作る（1 枚 約 1.5ms）
public static class PhantomBoarArt
{
    public static readonly Color Tone = new Color(0.5f, 0.84f, 1f, 0.9f);     // 魔法陣・粒・輪
    public static readonly Color Body = new Color(1f, 1f, 1f, 0.9f);          // 体（少し透ける）
    public const float DotsPerUnit = 48f;
    const int Frames = 8, Wide = 90, Tall = 64, Middle = 25;                  // Middle：絵の真ん中の、足元からの高さ
    const float Stride = 1.7f;                                                // 1 跳びで進む長さ
    static readonly Sprite[] sprites = new Sprite[(Frames + 1) * 5];
    static readonly double[] Yaws = { .84, .3, -.3, -.75, -1.2 };              // 走る向きごとの体の向き：手前 → 真横 → 奥（後ろ姿）
    static BoarFigure figure;

    public static bool On => CodeFigureView.Preview != 0;
    public static Sprite Brace(Vector2 dir) => Get(Frames, View(dir));        // 頭を下げて地面を蹴る構え
    public static Sprite Run(float moved, Vector2 dir) => Get((int)(Mathf.Repeat(moved / Stride, 1f) * Frames) % Frames, View(dir));
    static int View(Vector2 dir)
    {
        float up = Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg;   // -90＝真下、90＝真上
        return up < -25f ? 0 : up < 5f ? 1 : up < 30f ? 2 : up < 60f ? 3 : 4;
    }

    static Sprite Get(int n, int view)
    {
        int at = view * (Frames + 1) + n;
        if (sprites[at] != null) return sprites[at];
        if (figure == null) figure = new BoarFigure { Friend = 3 };
        CodeFigure.Input i = new CodeFigure.Input { dead = -1, bite = -1, grip = -1, enter = -1, time = 0.3 };
        i.sinceTrick = i.sinceHop = i.sinceRush = i.sinceCaw = i.sinceHowl = 10;
        if (n < Frames) { i.rush = true; i.pace = 4; i.phase = n / (double)Frames; } else i.charge = 1;
        CodeFigure.Shot shot = figure.Motion(i); shot.yaw = Yaws[view];
        figure.Draw(new CodeFigure.Mover().Step(shot, 0.1));
        int low = CodeFigure.H - CodeFigure.GroundY + Middle - Tall / 2;
        Color32[] dots = new Color32[Wide * Tall];
        for (int y = 0; y < Tall; y++) for (int x = 0; x < Wide; x++)
        {
            int o = ((low + y) * CodeFigure.W + CodeFigure.CenterX + Wide / 2 - 1 - x) * 4;   // 左向きの体を右向きに
            dots[y * Wide + x] = new Color32(figure.Pixels[o], figure.Pixels[o + 1], figure.Pixels[o + 2], figure.Pixels[o + 3]);
        }
        Texture2D t = new Texture2D(Wide, Tall, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        t.SetPixels32(dots); t.Apply(false, true);
        sprites[at] = Sprite.Create(t, new Rect(0, 0, Wide, Tall), new Vector2(0.5f, 0.5f), DotsPerUnit, 0, SpriteMeshType.FullRect);
        sprites[at].hideFlags = HideFlags.DontSave;
        return sprites[at];
    }
}
