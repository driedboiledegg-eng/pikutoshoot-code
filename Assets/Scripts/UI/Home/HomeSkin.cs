using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの部品の絵（2026-12-26）。戦闘の画面と同じ木と縄（BattlePaint。1 ドット＝4 単位）で描く
//   灯りの板（「出発」だけ）・丸い木のボタン・面の印のひし形・背景を沈める暗さ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class HomeSkin
{
    public const float Dot = BattleSkin.Dot;
    public static readonly Color32 Text = new Color32(236, 232, 214, 255), Dim = new Color32(214, 214, 196, 255), Dark = new Color32(44, 24, 14, 255);

    static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    // 灯りに照らされた板：木の枠はそのまま、面だけを灯りの色の 7 段に置き換える（木目は残す）
    public static Sprite Lit(int w, int h) => BattleSkin.Of("lit" + w + "_" + h, () =>
    {
        BattlePaint a = BattlePaint.Frame(w, h, false, 5);
        const int t = BattlePaint.Thick + 2;
        float lo = 999f, hi = 0f;
        for (int y = t; y < h - t; y++) for (int x = t; x < w - t; x++) { float l = Light(a.G(x, y)); lo = Mathf.Min(lo, l); hi = Mathf.Max(hi, l); }
        for (int y = t; y < h - t; y++) for (int x = t; x < w - t; x++)
        {
            float v = 0.25f + 0.6f * (Light(a.G(x, y)) - lo) / (hi - lo + 1f) + 0.25f * (1f - (y - t) / (float)(h - t * 2));
            v = Mathf.Round(Mathf.Clamp01(v) * 6f) / 6f;
            a.P(x, y, C((int)Mathf.Lerp(176, 255, v), (int)Mathf.Lerp(104, 206, v), (int)Mathf.Lerp(34, 104, v)));
        }
        return a;
    });
    static float Light(Color32 c) => (c.r + c.g + c.b) / 3f;

    public static Sprite Round => BattleSkin.Of("home_round", () => BattlePaint.Ring(51, 3.6f, BattlePaint.Wood, false, true, 6));
    public static Sprite SmallRound => BattleSkin.Of("home_round_s", () => BattlePaint.Ring(29, 2.6f, BattlePaint.Wood, false, false, 3));

    // ホームの案内：丸いボタンの外側の光の輪
    public static Sprite Glow => BattleSkin.Of("home_glow", () =>
    {
        const int r = 37;
        BattlePaint a = new BattlePaint(r * 2 + 1, r * 2 + 1);
        for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
        {
            float d = Mathf.Sqrt(x * x + y * y) - 26f;
            if (d >= 0f && d < 3f) a.P(x + r, y + r, C(255, 214, 120));
            else if (d >= 3f && d < 10f) a.P(x + r, y + r, C(255, 190, 80, 150 - (int)((d - 3f) / 7f * 6f) * 24));
        }
        return a;
    });

    // 面の印：ひし形（r＝半分の幅。中は白で描いて Image の色で染める）と、今いる所の囲み
    public static Sprite Pip(int r) => BattleSkin.Of("home_pip" + r, () => Diamond(r + 1, d => d <= r ? C(255, 255, 255) : C(9, 13, 14)));
    public static Sprite PipFrame => BattleSkin.Of("home_pipframe", () => Diamond(7, d => d == 6 ? C(255, 236, 190) : d == 7 || d == 5 ? C(9, 13, 14) : default));
    static BattlePaint Diamond(int r, System.Func<int, Color32> color)
    {
        BattlePaint a = new BattlePaint(r * 2 + 1, r * 2 + 1);
        for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) { int d = Mathf.Abs(x) + Mathf.Abs(y); if (d <= r) a.P(x + r, y + r, color(d)); }
        return a;
    }

    // することがある印（赤い丸）
    public static Sprite Mark => BattleSkin.Of("home_mark", () =>
    {
        BattlePaint a = new BattlePaint(11, 11);
        for (int y = 0; y < 11; y++) for (int x = 0; x < 11; x++)
        {
            float d = Mathf.Sqrt((x - 5) * (x - 5) + (y - 5) * (y - 5));
            if (d <= 5.4f) a.P(x, y, d > 4.3f ? C(9, 13, 14) : d <= 1.5f ? C(255, 236, 220) : y < 4 ? C(232, 96, 74) : C(204, 62, 48));
        }
        return a;
    });

    // 上下の暗さ（縦 1 列。上から下へ steps 段で濃くなる）
    public static Sprite Shade(int h, int steps, int max) => BattleSkin.Of("home_shade" + h + "_" + max, () =>
    {
        BattlePaint a = new BattlePaint(2, h);
        for (int y = 0; y < h; y++) { Color32 c = C(8, 12, 16, max * Mathf.CeilToInt((y + 1f) / h * steps) / steps); a.P(0, y, c); a.P(1, y, c); }
        return a;
    });
}
