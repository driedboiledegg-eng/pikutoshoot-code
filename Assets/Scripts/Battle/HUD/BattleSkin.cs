using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘の画面の部品の絵（2026-12-26。docs/UI_USABILITY_STUDY.md §7）
//   暗い古い板の面。自分の物は流木と縄と苔、敵の物は焼けた赤い木。1 ドット＝4 単位（Dot）。描き方は BattlePaint
//   触る物は丸、見るだけの物は四角。全部コードで描いて、使い回す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BattleSkin
{
    public const float Dot = 4f;

    static Color32 C(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);
    public static readonly Color32 Face = C(15, 26, 29), Ink = C(7, 13, 15), Text = C(236, 232, 214), TextDim = C(130, 146, 140);
    // バーの 3 色（上のつや・中・下のかげ）
    public static readonly Color32[] Green = { C(130, 214, 104), C(66, 152, 66), C(28, 88, 52) };
    public static readonly Color32[] Red = { C(230, 112, 82), C(176, 52, 44), C(100, 24, 32) };
    public static readonly Color32[] Blue = { C(120, 176, 234), C(52, 104, 184), C(24, 52, 112) };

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

    // BattlePaint（左上が 0,0）を絵にする
    static Sprite Make(BattlePaint b, string name)
    {
        Art a = new Art(b.w, b.h);
        for (int y = 0; y < b.h; y++) for (int x = 0; x < b.w; x++) a.P(x, y, b.px[y * b.w + x]);
        return a.Make(name);
    }

    // 木の輪（スキルのボタン）
    public static Sprite WoodDisc => Cached("wood", () => Make(BattlePaint.Ring(47, 3.6f, BattlePaint.Wood, false, true, 6), "battle_wood"));
    // 白い丸（色は Image で付ける。中の面・待ち時間の扇・光）
    public static Sprite WhiteDisc => Cached("white", () => { Art a = new Art(37, 37); for (int y = 0; y < 37; y++) for (int x = 0; x < 37; x++) if ((x - 18) * (x - 18) + (y - 18) * (y - 18) <= 18.3f * 18.3f) a.P(x, y, C(255, 255, 255)); return a.Make("battle_disc"); });
    // 赤い丸（やめる所）
    public static Sprite RedDisc => Cached("red", () => Make(BattlePaint.Ring(39, 3.2f, BattlePaint.Char, true, false, 8), "battle_red"));

    // 自分の HP・MP の板（108×58 ドット）。溝の場所は下の数値
    public const int MeW = 108, MeH = 58;
    public static readonly RectInt HpWell = new RectInt(9, 24, 90, 11), MpWell = new RectInt(40, 39, 59, 9);
    static readonly Color32[] HeartC = { C(92, 20, 30), C(140, 34, 38), C(190, 54, 48), C(226, 92, 72), C(250, 170, 140) };
    static readonly Color32[] DropC = { C(24, 48, 104), C(40, 80, 156), C(66, 122, 206), C(116, 174, 240), C(206, 232, 252) };
    static readonly string[] Heart = { "009909900", "094494390", "945443329", "944433329", "943333219", "094332190", "009321900", "000919000", "000090000" };
    static readonly string[] Drop = { "0009000", "0094900", "0094900", "0943390", "9453329", "9433329", "9433219", "0932190", "0099900" };
    public static Sprite MePlate => Cached("me", () =>
    {
        BattlePaint a = BattlePaint.Frame(MeW, MeH, false, 3);
        a.Well(HpWell.x, HpWell.y, HpWell.width, HpWell.height, BattlePaint.Wood); a.Well(MpWell.x, MpWell.y, MpWell.width, MpWell.height, BattlePaint.Wood);
        a.Stamp(12, 12, Heart, HeartC); a.Stamp(12, 39, Drop, DropC);
        return Make(a, "battle_me");
    });
    public static Sprite DropIcon => Cached("drop", () => { BattlePaint a = new BattlePaint(7, 9); a.Stamp(0, 0, Drop, DropC); return Make(a, "battle_drop"); });
    static readonly string[] Glass = { "9999999", "9444329", "0953190", "0094900", "0094900", "0921290", "9254329", "9999999" };
    public static Sprite GlassIcon => Cached("glass", () => { BattlePaint a = new BattlePaint(7, 8); a.Stamp(0, 0, Glass, new[] { C(84, 68, 46), C(124, 103, 70), C(170, 140, 90), C(214, 186, 126), C(244, 228, 180) }); return Make(a, "battle_glass"); });

    // 敵の板（154×23 ドット）
    public const int FoeW = 154, FoeH = 23;
    public static readonly RectInt FoeWell = new RectInt(5, 13, 127, 6);
    public static Sprite FoePlate => Cached("foe", () => { BattlePaint a = BattlePaint.Slim(FoeW, FoeH, true, 2); a.Well(FoeWell.x, FoeWell.y, FoeWell.width, FoeWell.height, BattlePaint.Char); a.Well(134, 5, 16, 13, BattlePaint.Char); return Make(a, "battle_foe"); });
    // ただの板（w×h ドット）。大きい物は丸太の枠と縄、小さい物は細い枠。iron＝敵・戦いの条件（焼けた赤い木）
    public static Sprite Board(int w, int h, bool iron = false) => Cached("board" + w + "_" + h + iron, () => Make(h >= 50 ? BattlePaint.Frame(w, h, iron, w + h) : BattlePaint.Slim(w, h, iron, w + h), "battle_board"));
    // スキルの詳細の板（説明の上に仕切り）
    public const int SkillW = 260, SkillH = 112;
    public static Sprite SkillPlate => Cached("skillplate", () => { BattlePaint a = BattlePaint.Frame(SkillW, SkillH, false, 9); a.Groove(68, 246, 37); a.Groove(13, 247, 85); return Make(a, "battle_skill"); });
    // 敵の詳細の板（姿の窓・HP の溝・持ち物の上に仕切り）
    public const int EnemyW = 260, EnemyH = 104, EnemyTalkH = 125;
    public static readonly RectInt EnemyWindow = new RectInt(12, 12, 80, 80), EnemyWell = new RectInt(98, 43, 149, 11);
    public static Sprite EnemyPlate(bool talk) => Cached("enemyplate" + talk, () =>
    {
        BattlePaint a = BattlePaint.Frame(EnemyW, talk ? EnemyTalkH : EnemyH, true, 5);
        a.Window(EnemyWindow.x, EnemyWindow.y, EnemyWindow.width, EnemyWindow.height, BattlePaint.Char, 4);
        a.Well(EnemyWell.x, EnemyWell.y, EnemyWell.width, EnemyWell.height, BattlePaint.Char);
        if (talk) a.Groove(13, 247, 95);
        return Make(a, "battle_enemy");
    });
    // 四角い枠の上に重ねる光るふち（色は Image で付ける）
    public static Sprite Rim(int w, int h) => Cached("rim" + w + "_" + h, () => { Art a = new Art(w, h); a.R(1, 0, w - 2, 2, C(255, 255, 255)); a.R(1, h - 2, w - 2, 2, C(255, 255, 255)); a.R(0, 1, 2, h - 2, C(255, 255, 255)); a.R(w - 2, 1, 2, h - 2, C(255, 255, 255)); return a.Make("battle_rim"); });
    // 上の小さなボタン（w×21 ドットの丸い札）。on＝ふつうと違う設定の時（明るい縄の色のふち）
    public static Sprite Pill(int w, bool on = false) => Cached("pill" + w + on, () => Make(BattlePaint.Pill(w, 21, on, w), "battle_pill"));
    // 札（白で描いて Image の色で染める）
    public static Sprite Tag(int w, int h) => Cached("tag" + w + "_" + h, () => Make(BattlePaint.Tag(w, h), "battle_tag"));
    public static Sprite CostTag => Tag(19, 10);
    // ドットの数字
    public static Sprite Glyph(char c, bool small) => Cached("glyph" + c + small, () => Make(BattlePaint.Glyph(c, small), "battle_glyph"));

    // 棒の中身（溝の大きさに合わせて描く）
    public static Sprite Bar(Color32[] c, RectInt well) => Cached("bar" + c[1].r + "_" + c[1].g + "_" + well.width + "_" + well.height, () => Make(BattlePaint.Liquid(well.width - 2, well.height - 2, c, well.width), "battle_bar"));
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
        TopLeft(i.rectTransform, (well.x + 1) * Dot, (well.y + 1) * Dot, (well.width - 2) * Dot, (well.height - 2) * Dot);
        i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; i.fillOrigin = 0;
        return i;
    }
    public static void TopLeft(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
    }
}
