using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘の画面の部品の絵（2026-12-26。docs/UI_USABILITY_STUDY.md §7）
//   黒っぽい青緑の面。自分の物は木と縄、敵の物は赤みのある鉄。1 ドット＝4 単位（Dot）
//   触る物は丸、見るだけの物は四角。全部コードで描いて、使い回す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BattleSkin
{
    public const float Dot = 4f;

    static Color32 C(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);
    public static readonly Color32 Face = C(15, 26, 29), Ink = C(7, 13, 15), Text = C(236, 232, 214), TextDim = C(130, 146, 140);
    static readonly Color32 Edge = C(58, 82, 82), Hi = C(120, 146, 138), Clear = C(0, 0, 0, 0), Empty = C(30, 24, 24);
    static readonly Color32 W1 = C(74, 52, 35), W2 = C(112, 81, 52), W3 = C(158, 120, 78);
    static readonly Color32 R0 = C(84, 68, 44), R1 = C(150, 126, 84), R2 = C(200, 176, 124);
    static readonly Color32 IronFace = C(24, 17, 20), IronEdge = C(120, 58, 54), IronHi = C(186, 104, 90);
    // バーの 3 色（上のつや・中・下のかげ）
    public static readonly Color32[] Green = { C(130, 224, 104), C(66, 172, 70), C(30, 108, 56) };
    public static readonly Color32[] Red = { C(236, 112, 84), C(196, 58, 48), C(126, 30, 36) };
    public static readonly Color32[] Blue = { C(120, 176, 244), C(52, 108, 200), C(26, 58, 130) };

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // 絵の下書き（左上が 0,0。はみ出した点は捨てる）
    class Art
    {
        public readonly int w, h; readonly Color32[] px;
        public Art(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }
        public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) px[(h - 1 - y) * w + x] = c; }
        public void R(int x, int y, int rw, int rh, Color32 c) { for (int j = y; j < y + rh; j++) for (int i = x; i < x + rw; i++) P(i, j, c); }
        public Sprite Make(string name, bool smooth = false)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px); t.Apply();
            Sprite s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            s.name = name; s.hideFlags = HideFlags.DontSave;
            return s;
        }
    }

    static Sprite Cached(string key, System.Func<Sprite> make)
    {
        if (cache.TryGetValue(key, out Sprite s) && s != null) return s;
        return cache[key] = make();
    }

    // 四角い板（ふち 1 ドット＋内側の墨）
    static void Box(Art a, int x, int y, int w, int h, Color32 face, Color32 edge, Color32 hi)
    {
        a.R(x + 1, y, w - 2, h, Ink); a.R(x, y + 1, w, h - 2, Ink);
        a.R(x + 1, y + 1, w - 2, h - 2, edge); a.R(x + 2, y + 1, w - 4, 1, hi);
        a.R(x + 2, y + 2, w - 4, h - 4, face); a.R(x + 2, y + 2, w - 4, 1, Ink);
    }
    static void Well(Art a, int x, int y, int w, int h) { a.R(x, y, w, h, Ink); a.R(x + 1, y + 1, w - 2, h - 2, Empty); }
    static void Rope(Art a, int x, int y)
    {
        for (int k = 0; k < 6; k++)
            for (int r = 0; r < 8; r++) { int v = (k + r) % 4; a.P(x + k, y + r, r == 0 || r == 7 ? Ink : v < 1 ? R0 : v < 3 ? R2 : R1); }
    }

    // 木のふちの丸（スキルのボタン）
    public static Sprite WoodDisc => Cached("wood", () => Disc(47, W1, W2, W3, Face));
    // 白い丸（色は Image で付ける。中の面・待ち時間の扇・光）
    public static Sprite WhiteDisc => Cached("white", () => { Art a = new Art(39, 39); for (int y = 0; y < 39; y++) for (int x = 0; x < 39; x++) if ((x - 19) * (x - 19) + (y - 19) * (y - 19) <= 19.4f * 19.4f) a.P(x, y, C(255, 255, 255)); return a.Make("battle_disc"); });
    // 赤い丸（やめる所）
    public static Sprite RedDisc => Cached("red", () => Disc(39, IronEdge, C(160, 68, 56), IronHi, C(36, 17, 20, 230)));
    static Sprite Disc(int n, Color32 dark, Color32 mid, Color32 light, Color32 face)
    {
        Art a = new Art(n, n); float c = (n - 1) / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy), e = n / 2f - r, s = (-dx - dy) / (r + 0.01f);
                if (e <= 0f) continue;
                a.P(x, y, e <= 1f ? Ink : e <= 3.3f ? (s > 0.55f ? light : s > -0.6f ? mid : dark) : e <= 4.3f ? Ink : face);
            }
        return a.Make("battle_disc_" + n);
    }

    // 自分の HP・MP の板（108×55 ドット）。溝の場所は下の数値
    public const int MeW = 108, MeH = 55;
    public static readonly RectInt HpWell = new RectInt(6, 19, 96, 12), MpWell = new RectInt(42, 34, 60, 9);
    static readonly string[] Heart = { "01100110", "11111111", "11111111", "11111111", "01111110", "00111100", "00011000" };
    static readonly string[] Drop = { "0001000", "0011100", "0011100", "0111110", "0111110", "0111110", "0011100" };
    static void Pat(Art a, int x, int y, string[] m, Color32 c) { for (int j = 0; j < m.Length; j++) for (int i = 0; i < m[j].Length; i++) if (m[j][i] == '1') a.P(x + i, y + j, c); }
    public static Sprite MePlate => Cached("me", () =>
    {
        Art a = new Art(MeW, MeH);
        a.R(0, 0, MeW, MeH, Ink); a.R(1, 1, MeW - 2, MeH - 2, W2); a.R(1, 1, MeW - 2, 1, W3); a.R(1, MeH - 2, MeW - 2, 1, W1); a.R(3, 3, MeW - 6, MeH - 6, Face);
        Pat(a, 7, 8, Heart, C(232, 74, 64)); Pat(a, 8, 35, Drop, C(96, 156, 244));
        Well(a, HpWell.x, HpWell.y, HpWell.width, HpWell.height); Well(a, MpWell.x, MpWell.y, MpWell.width, MpWell.height);
        Rope(a, 0, 0); Rope(a, MeW - 6, 0); Rope(a, 0, MeH - 8); Rope(a, MeW - 6, MeH - 8);
        return a.Make("battle_me");
    });

    // 敵の板（154×21 ドット）
    public const int FoeW = 154, FoeH = 21;
    public static readonly RectInt FoeWell = new RectInt(3, 11, 129, 7);
    public static Sprite FoePlate => Cached("foe", () => { Art a = new Art(FoeW, FoeH); Box(a, 0, 0, FoeW, FoeH, IronFace, IronEdge, IronHi); Well(a, FoeWell.x, FoeWell.y, FoeWell.width, FoeWell.height); a.R(134, 3, 17, 15, Ink); return a.Make("battle_foe"); });
    // ただの板（w×h ドット）。iron＝敵・戦いの条件（赤みの鉄）
    public static Sprite Board(int w, int h, bool iron = false) => Cached("board" + w + "_" + h + iron, () => { Art a = new Art(w, h); Box(a, 0, 0, w, h, iron ? IronFace : Face, iron ? IronEdge : Edge, iron ? IronHi : Hi); return a.Make("battle_board"); });
    // 上の小さなボタン（w×21 ドットの丸い札）。on＝ふつうと違う設定の時（こはくのふち）
    public static Sprite Pill(int w, bool on = false) => Cached("pill" + w + on, () =>
    {
        const int h = 21; Art a = new Art(w, h);
        Color32[] cs = { Ink, on ? C(214, 160, 72) : Edge, Face };
        for (int i = 0; i < 3; i++)
        {
            float r = 10.5f - i, cx0 = 10f, cx1 = w - 11f, cy = 10f;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dx = x < cx0 ? x - cx0 : x > cx1 ? x - cx1 : 0f, dy = y - cy; if (dx * dx + dy * dy <= r * r) a.P(x, y, cs[i]); }
        }
        return a.Make("battle_pill");
    });
    // 消費の札（19×10 ドット。白で描いて Image の色で染める）
    public static Sprite CostTag => Cached("cost", () => { Art a = new Art(19, 10); a.R(1, 0, 17, 9, Ink); a.R(0, 1, 19, 8, Ink); a.R(1, 1, 17, 8, C(225, 225, 225)); a.R(2, 1, 15, 1, C(255, 255, 255)); return a.Make("battle_cost"); });

    // バーの中身（縦に 3 色）
    public static Sprite Bar(Color32[] c) => Cached("bar" + c[1].r + "_" + c[1].g, () => { Art a = new Art(4, 8); a.R(0, 0, 4, 2, c[0]); a.R(0, 2, 4, 4, c[1]); a.R(0, 6, 4, 2, c[2]); return a.Make("battle_bar"); });
    public static Sprite White => Cached("flat", () => { Art a = new Art(4, 4); a.R(0, 0, 4, 4, C(255, 255, 255)); return a.Make("battle_white"); });

    // 狙っている所だけ明るく残す暗幕（穴の半径＝半分の辺の HoleRate 倍）
    public const float HoleRate = 0.05f;
    public static Sprite Spot => Cached("spot", () =>
    {
        const int n = 512; Art a = new Art(n, n);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f, r = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f); a.P(x, y, C(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HoleRate, HoleRate * 2.6f, r))))); }
        return a.Make("battle_spot", true);
    });

    // ─── 部品を置く ───
    public static Image Picture(Transform parent, Sprite s, string name, bool raycast = false)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        Image i = g.GetComponent<Image>(); i.sprite = s; i.raycastTarget = raycast;
        i.gameObject.AddComponent<PaperSkinned>();   // 塗り直しで色を変えられないように
        return i;
    }
    // 板の中の溝に合わせて中身を置く（ドットの四角）
    public static Image Fill(RectTransform plate, RectInt well, Sprite s, string name)
    {
        Image i = Picture(plate, s, name);
        TopLeft(i.rectTransform, (well.x + 2) * Dot, (well.y + 2) * Dot, (well.width - 4) * Dot, (well.height - 4) * Dot);
        i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; i.fillOrigin = 0;
        return i;
    }
    public static void TopLeft(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
    }
}
