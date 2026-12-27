using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 1 章の動物の技に使う、ドットのかけら（docs/CHAPTER1_REWORK.md §34）
//   落ち葉・羽・白い息・土・湯気・地面の爪跡。敵の絵と同じ細かさ（1 ユニット 48 ドット）で、位置もドットにそろえる。光らせない・ぼかさない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WildDots : MonoBehaviour
{
    public enum Kind { Leaf, Feather, Breath, Earth, Gouge, Straw }
    const float Dot = 1f / 48f;
    const int Most = 300;

    class Piece
    {
        public SpriteRenderer sr; public Kind kind; public Vector2 at, v; public float life, age, flutter, fall, spin; public int tint; public bool steam; public Color hue = Color.white;
        public Transform around; public float angle, rise, wide, tall, turn;   // 渦：この相手のまわりを回る
    }
    public static float RealUntil;   // この時刻（unscaledTime）までは、止めた時間の中でも動く（ボスの登場の芝居）
    static WildDots one;
    static WildDots One { get { if (one == null) one = new GameObject("WildDots").AddComponent<WildDots>(); return one; } }
    readonly List<Piece> pieces = new List<Piece>();
    readonly Stack<SpriteRenderer> spare = new Stack<SpriteRenderer>();

    // はじける：四方へ飛んで、ひらひら落ちる
    public static void Burst(Kind kind, Vector3 pos, int count, float speed, float life = 0.7f, float spread = 0.15f)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (i + Random.value) * Mathf.PI * 2f / count; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f);
            Piece p = One.New(kind, (Vector2)pos + d * spread * Random.value, life * Random.Range(0.7f, 1.1f)); if (p == null) return;
            p.v = d * speed * Random.Range(0.5f, 1f) + Vector2.up * speed * 0.35f; p.fall = kind == Kind.Feather ? 1.1f : 1.6f;
        }
    }
    // 息：口から出て、上へ流れて薄れる
    public static void Breath(Vector3 mouth, Vector2 dir, int count = 5, Color? hue = null)
    {
        for (int i = 0; i < count; i++)
        {
            Piece p = One.New(Kind.Breath, (Vector2)mouth + dir * 0.05f * i, 0.45f + 0.09f * i); if (p == null) return;
            p.hue = hue ?? Color.white; p.v = dir * (0.35f + 0.16f * i) + new Vector2(Random.Range(-0.12f, 0.12f), 0.1f); p.fall = -0.5f;
        }
    }
    // 土：dir の向きへ跳ね上がって、重く落ちる
    public static void Kick(Vector3 pos, Vector2 dir, int count, float speed, float spread = 0.5f)
    {
        for (int i = 0; i < count; i++)
        {
            Piece p = One.New(Kind.Earth, (Vector2)pos + Random.insideUnitCircle * 0.1f, Random.Range(0.3f, 0.55f)); if (p == null) return;
            p.v = (dir + Random.insideUnitCircle * spread) * speed * Random.Range(0.5f, 1.1f) + Vector2.up * speed * 0.45f; p.fall = 6.5f;
        }
    }
    // 土の輪：地面を這って、reach まで広がる（縦 6 割の楕円）
    public static void Wave(Vector3 pos, int count, float reach)
    {
        for (int i = 0; i < count; i++)
        {
            float a = (i + Random.value * 0.6f) * Mathf.PI * 2f / count; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f);
            Piece p = One.New(Kind.Earth, (Vector2)pos + d * 0.25f, Random.Range(0.42f, 0.55f)); if (p == null) return;
            p.v = d * reach * 4.2f * Random.Range(0.92f, 1.05f); p.fall = 0f;
        }
    }
    // 湯気：肩から、まっすぐ立ちのぼる
    public static void Steam(Vector3 pos)
    {
        Piece p = One.New(Kind.Breath, (Vector2)pos, Random.Range(0.6f, 0.95f)); if (p == null) return;
        p.steam = true; p.v = new Vector2(Random.Range(-0.12f, 0.12f), 1.1f); p.fall = -0.4f;
    }
    // 地面の爪跡：えぐれた土。seconds の間残る。left＝左の前足
    public static void Gouge(Vector3 pos, bool left, float seconds)
    {
        Piece p = One.New(Kind.Gouge, pos, seconds); if (p == null) return;
        p.tint = left ? 0 : 1; p.v = Vector2.zero; RenderLayers.Set(p.sr, "Shadow"); p.sr.sortingOrder = 4;
    }
    // 渦：body のまわりを回りながら立ちのぼり、体を隠していく。seconds の後は、Burst で弾けさせる
    public static void Swirl(Transform body, int index, int total, float seconds)
    {
        if (body == null) return;
        Piece p = One.New(Kind.Leaf, body.position, seconds); if (p == null) return;
        p.around = body; p.angle = index * 2.4f; p.rise = Random.Range(0.05f, 0.95f); p.wide = Random.Range(0.12f, 0.6f); p.turn = Random.Range(6.5f, 9f);
    }
    public static void Clear(Transform body)
    {
        if (one == null || body == null) return;
        foreach (Piece p in one.pieces) if (p.around == body) { p.around = null; p.life = p.age + Random.Range(0.3f, 0.6f); p.v = Random.insideUnitCircle * 0.9f + Vector2.up * 0.5f; p.fall = 1.6f; }
    }

    Piece New(Kind kind, Vector2 at, float life)
    {
        if (pieces.Count >= Most) return null;
        SpriteRenderer sr = spare.Count > 0 ? spare.Pop() : new GameObject("Dot").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false); sr.enabled = true; sr.color = Color.white; RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 6;
        Piece p = new Piece { sr = sr, kind = kind, at = at, life = life, flutter = Random.value * 6f, spin = Random.Range(7f, 12f), tint = Random.Range(0, kind == Kind.Leaf ? 6 : 3) };
        pieces.Add(p); return p;
    }

    void Update()
    {
        float dt = Time.unscaledTime < RealUntil ? Time.unscaledDeltaTime : Time.deltaTime;
        for (int i = pieces.Count - 1; i >= 0; i--)
        {
            Piece p = pieces[i]; p.age += dt; p.flutter += dt * p.spin;
            if (p.age >= p.life) { p.sr.enabled = false; spare.Push(p.sr); pieces.RemoveAt(i); continue; }
            float k = p.age / p.life;
            if (p.around != null)
            {
                p.angle += p.turn * dt; float grow = Mathf.Clamp01(p.age / 0.7f), s = Mathf.Sin(p.angle); grow = grow * grow * (3f - 2f * grow); float wide = p.wide + 0.85f * (1f - grow);   // 地面の落ち葉が、周りから吸い寄せられて立ちのぼる
                p.at = (Vector2)p.around.position + new Vector2(Mathf.Cos(p.angle) * wide, s * wide * 0.42f - 0.35f + p.rise * grow);
                p.sr.sortingOrder = s < 0f ? 6 : 1;
            }
            else if (p.kind != Kind.Gouge)
            {
                p.v.y -= p.fall * dt; p.v *= Mathf.Exp(-(p.kind == Kind.Breath ? 2.2f : 3.2f) * dt);
                p.at += p.v * dt; if (p.kind == Kind.Leaf || p.kind == Kind.Feather || p.kind == Kind.Straw) p.at.x += Mathf.Sin(p.flutter * 0.8f) * 0.35f * dt;
            }
            Sprite[] set = Set(p.kind);
            p.sr.sprite = p.kind == Kind.Breath ? set[Mathf.Min(3, (int)(k * 4)) + (p.steam ? 4 : 0)] : p.kind == Kind.Gouge ? set[p.tint] : set[p.tint * 4 + ((int)p.flutter & 3)];
            p.sr.transform.position = new Vector3(Mathf.Round(p.at.x / Dot) * Dot, Mathf.Round(p.at.y / Dot) * Dot, 0f);
            // 消える時は薄くせず、ちらついて消える（息だけは段で薄れる）
            if (p.kind == Kind.Breath) p.sr.color = p.hue * new Color(1f, 1f, 1f, (k < 0.35f ? 0.8f : k < 0.7f ? 0.55f : 0.3f) * (p.steam ? 0.7f : 1f));
            else p.sr.enabled = p.around != null || k < 0.75f || ((int)(p.age * 24f) & 1) == 0;
        }
    }

    // ─── 絵：1 文字が 1 ドット（a 暗い・b 中・c 明るい）。向きの違う 4 コマ ───
    static readonly string[][] LeafArt = {
        new[] { "....bbb.", "..bbccb.", ".bbcbbb.", "abcbbba.", ".abbaa..", "a.aa...." },
        new[] { "..bbbb...", ".bccccbb.", "abbbbbbca", ".aabbba..", "...aa...." },
        new[] { ".bbb....", ".bccbb..", ".bbbcbb.", ".abbbcba", "..aabba.", "....aa.a" },
        new[] { "..b..", ".bcb.", ".bcbb", "bbcbb", "bbcba", ".aba.", "..a..", "..a.." } };
    static readonly string[][] LeafSmall = {
        new[] { "..bb.", ".bccb", "abcb.", "aab.." },
        new[] { ".abb.", "abccb", ".aab." },
        new[] { "bb...", "bccb.", ".bcba", "..aab" },
        new[] { ".b.", "bcb", "bcb", "aba", ".a." } };
    static readonly string[][] FeatherArt = {
        new[] { ".....bc", "..bbcb.", "abbba..", "a......" },
        new[] { "..bbbc.", "abbcbbc", ".aabb.." },
        new[] { "cb.....", ".bcbb..", "..abbba", "......a" },
        new[] { ".cb", ".bc", "bcb", "bba", "ab.", ".a." } };
    static readonly string[][] BreathArt = {
        new[] { ".bb.", "bccb", ".bb." },
        new[] { "..bbb.", ".bcccb", "bcccb.", ".bbb.." },
        new[] { "..bb.b", ".b..b.", "b...b.", ".bb..b" },
        new[] { ".b...b", "......", "b...b.", "..b..." } };
    static readonly string[][] EarthArt = { new[] { ".bcc.", "abbcb", "aabbb", ".aaa." }, new[] { ".bc", "abb", "aa." }, new[] { "..bc..", ".bbccb", "abbbbb", "aaabb.", ".aaa.." }, new[] { "bc", "ab" } };
    static readonly string[][] GougeArt = {
        new[] { "...b.....b.....b", "..ba....ba....ba", "..ba...bba....ba", ".baa...ba....baa", ".ba...baa....ba.", "baa...ba....baa.", "ba...baa....ba..", "ba...ba....baa..", "a....ba....ba...", ".....a.....a...." },
        new[] { "b.....b.....b...", "ab....ab....ab..", "ab....abb...ab..", "aab....ab...aab.", ".ab....aab...ab.", ".aab....ab...aab", "..ab....aab...ab", "..aab....ab...ab", "...ab....ab....a", "....a.....a....." } };
    static readonly string[][] StrawArt = { new[] { "......b", "...bcb.", ".bcb...", "ab....." }, new[] { "abbccbb", ".......", "......." }, new[] { "ab.....", ".bcb...", "...bcb.", "......b" }, new[] { "..c", ".b.", ".c.", ".b.", "b..", "a.." } };
    static readonly Color32[][] StrawInk = {
        new[] { new Color32(51, 37, 30, 255), new Color32(123, 89, 65, 255), new Color32(204, 166, 121, 255) },
        new[] { new Color32(51, 37, 30, 255), new Color32(82, 58, 43, 255), new Color32(165, 125, 89, 255) },
        new[] { new Color32(82, 58, 43, 255), new Color32(165, 125, 89, 255), new Color32(224, 192, 146, 255) } };
    static readonly Color32[][] EarthInk = {
        new[] { new Color32(48, 36, 26, 255), new Color32(86, 66, 46, 255), new Color32(124, 100, 72, 255) },
        new[] { new Color32(42, 32, 26, 255), new Color32(74, 56, 42, 255), new Color32(106, 84, 62, 255) },
        new[] { new Color32(58, 44, 30, 255), new Color32(100, 78, 52, 255), new Color32(142, 116, 82, 255) } };
    static readonly Color32[][] GougeInk = { new[] { new Color32(34, 25, 20, 255), new Color32(112, 90, 64, 255) } };
    static readonly Color32[][] LeafInk = {
        new[] { new Color32(70, 44, 26, 255), new Color32(128, 80, 38, 255), new Color32(178, 124, 58, 255) },
        new[] { new Color32(58, 46, 28, 255), new Color32(104, 86, 46, 255), new Color32(152, 130, 72, 255) },
        new[] { new Color32(74, 36, 24, 255), new Color32(134, 62, 34, 255), new Color32(186, 98, 50, 255) } };
    static readonly Color32[][] FeatherInk = {
        new[] { new Color32(20, 18, 28, 255), new Color32(40, 38, 56, 255), new Color32(82, 80, 108, 255) },
        new[] { new Color32(24, 18, 34, 255), new Color32(50, 38, 70, 255), new Color32(96, 78, 126, 255) },
        new[] { new Color32(16, 16, 22, 255), new Color32(32, 34, 46, 255), new Color32(68, 72, 92, 255) } };
    static readonly Color32[][] BreathInk = { new[] { new Color32(150, 156, 160, 255), new Color32(186, 192, 194, 255), new Color32(224, 226, 222, 255) } };
    static Sprite[] straws, leaves, feathers, breaths, earths, gouges;
    public static Sprite LeafFrame(int leaf, int turn) => Set(Kind.Leaf)[(leaf % 6) * 4 + (turn & 3)];
    static Sprite[] Set(Kind k) => k == Kind.Leaf ? leaves ??= Leaves() : k == Kind.Feather ? feathers ??= Make(FeatherArt, FeatherInk) : k == Kind.Straw ? straws ??= Make(StrawArt, StrawInk) : k == Kind.Earth ? earths ??= Make(EarthArt, EarthInk) : k == Kind.Gouge ? gouges ??= Make(GougeArt, GougeInk) : breaths ??= Puffs();
    static Sprite[] Puffs()   // 息・湯気（湯気は大きい）
    {
        List<Sprite> l = new List<Sprite>(Make(BreathArt, BreathInk)); l.AddRange(Make(SteamArt, BreathInk)); return l.ToArray();
    }
    static readonly string[][] SteamArt = {
        new[] { "..bbb..", ".bcccb.", "bcccccb", ".bcccb.", "..bb..." },
        new[] { "..bbbb...", ".bccccbb.", "bcccccccb", "bbccccccb", ".bbccbbb.", "...bb...." },
        new[] { "...bbb...", ".bbccc.b.", "bccc.cccb", ".cc...ccb", "bb.cc.bb.", "..bbb...." },
        new[] { "..b...b..", ".b..b....", "....b..b.", "b.....b..", "...b....." } };
    static Sprite[] Leaves()   // 大きい葉 3 色・小さい葉 3 色
    {
        List<Sprite> l = new List<Sprite>(Make(LeafArt, LeafInk)); l.AddRange(Make(LeafSmall, LeafInk)); return l.ToArray();
    }
    static Sprite[] Make(string[][] art, Color32[][] inks)
    {
        Sprite[] made = new Sprite[inks.Length * art.Length];
        for (int c = 0; c < inks.Length; c++) for (int n = 0; n < art.Length; n++)
        {
            int h = art[n].Length, w = art[n][0].Length; Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { char q = art[n][y][x]; if (q != '.') px[(h - 1 - y) * w + x] = inks[c][q - 'a']; }
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px); t.Apply(false, true);
            Sprite s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f); s.hideFlags = HideFlags.DontSave; made[c * art.Length + n] = s;
        }
        return made;
    }
}
