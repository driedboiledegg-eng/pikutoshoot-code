using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ UI の小さな絵（アイコン・刻印の玉・紋）をコードだけで描く（2026-11-26。docs/UI_REBUILD.md §2）
//
//   絵のファイルは使わない。16×16 ドットの絵を文字で書いておき、起動してから絵にする。
//     ・色の付いた絵（coin・sword など）：濃い縁取りつき。Image.color は白のまま使う
//     ・白い絵（gear・close・left など）：縁取りなし。Image.color で好きな色にできる
//     ・刻印の玉（Gem）：形＝枠の種類（六角＝メイン／丸＝便利／ひし形＝サブ）、
//       色＝系統（金＝メイン・水色＝便利・紫＝サブ・赤＝血・緑＝狙い）、中の印＝刻印ごと
//     ・スキルの紋（Seal）：暗い丸＋色の輪＋印（水色＝便利・金＝型・紫＝補）
//   絵を足す時は data に 16 行足すだけ（文字と色の対応は palette）。
//   ※ このファイルの絵のデータは手で直してよい（もとは作業用のスクリプトで並べた）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class PixIcons
{
    const int N = 16;      // 絵 1 枚のドット数
    const int Scale = 4;   // 1 ドットのテクセル数

    static readonly Dictionary<char, Color32> palette = new Dictionary<char, Color32>
    {
        { '#', new Color32(10, 14, 28, 255) },      // 縁取り
        { 'w', new Color32(246, 248, 255, 255) },   // 白
        { 'g', new Color32(184, 194, 224, 255) },   // 明るい灰
        { 'G', new Color32(120, 132, 170, 255) },   // 灰
        { 'k', new Color32(60, 70, 104, 255) },     // 暗い灰
        { 'y', new Color32(242, 193, 78, 255) },    // 金
        { 'Y', new Color32(255, 232, 150, 255) },
        { 'o', new Color32(186, 128, 40, 255) },
        { 'c', new Color32(95, 212, 232, 255) },    // 水色
        { 'C', new Color32(196, 242, 250, 255) },
        { 't', new Color32(38, 128, 160, 255) },
        { 'p', new Color32(176, 124, 240, 255) },   // 紫
        { 'P', new Color32(222, 194, 255, 255) },
        { 'q', new Color32(108, 68, 170, 255) },
        { 'r', new Color32(229, 86, 75, 255) },     // 赤
        { 'R', new Color32(255, 156, 144, 255) },
        { 'e', new Color32(150, 44, 46, 255) },
        { 'n', new Color32(95, 210, 122, 255) },    // 緑
        { 'N', new Color32(176, 242, 186, 255) },
        { 'm', new Color32(44, 130, 72, 255) },
        { 'b', new Color32(91, 155, 245, 255) },    // 青
        { 'B', new Color32(174, 208, 255, 255) },
        { 'u', new Color32(48, 88, 170, 255) },
        { 'a', new Color32(150, 100, 60, 255) },    // 茶
        { 'A', new Color32(204, 154, 98, 255) },
        { 'z', new Color32(94, 60, 38, 255) },
    };

    static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    static readonly Color32 Outline = new Color32(10, 14, 28, 255);

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static bool Has(string name) => !string.IsNullOrEmpty(name) && data.ContainsKey(name);

    // 名前から絵を出す（無い名前は null）
    public static Sprite Get(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (cache.TryGetValue(name, out Sprite s) && s != null) return s;
        if (!data.TryGetValue(name, out string[] rows)) return null;
        Color32[] dots = new Color32[N * N];
        for (int y = 0; y < N; y++)
        {
            string row = rows[y];
            for (int x = 0; x < N; x++)
            {
                char ch = x < row.Length ? row[x] : '.';
                dots[y * N + x] = ch != '.' && palette.TryGetValue(ch, out Color32 c) ? c : Clear;
            }
        }
        s = Build(dots, "ico_" + name);
        cache[name] = s;
        return s;
    }

    // 16×16 のドット（上の行から）を絵にする。透明なドットには隣の色を入れておく（縁がにじまない）
    static Sprite Build(Color32[] dots, string name)
    {
        int size = N * Scale;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                Color32 c = dots[y * N + x];
                if (c.a == 0) c = Neighbour(dots, x, y);
                for (int sy = 0; sy < Scale; sy++)
                {
                    int row = (size - 1 - (y * Scale + sy)) * size;
                    for (int sx = 0; sx < Scale; sx++) px[row + x * Scale + sx] = c;
                }
            }
        }
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixels32(px);
        tex.Apply(false, true);
        Sprite s = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        s.name = name;
        return s;
    }

    static Color32 Neighbour(Color32[] dots, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= N || ny >= N) continue;
                Color32 c = dots[ny * N + nx];
                if (c.a != 0) return new Color32(c.r, c.g, c.b, 0);
            }
        return new Color32(255, 255, 255, 0);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 刻印の玉・スキルの紋
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 系統の色（面・明るい面・暗い面）
    static readonly Color32[][] families =
    {
        new[] { new Color32(242, 193, 78, 255), new Color32(255, 232, 150, 255), new Color32(186, 128, 40, 255) },    // 0 金（メイン・型）
        new[] { new Color32(95, 212, 232, 255), new Color32(196, 242, 250, 255), new Color32(38, 128, 160, 255) },    // 1 水色（便利）
        new[] { new Color32(176, 124, 240, 255), new Color32(222, 194, 255, 255), new Color32(108, 68, 170, 255) },   // 2 紫（サブ・補）
        new[] { new Color32(229, 86, 75, 255), new Color32(255, 156, 144, 255), new Color32(150, 44, 46, 255) },      // 3 赤（血）
        new[] { new Color32(95, 210, 122, 255), new Color32(176, 242, 186, 255), new Color32(44, 130, 72, 255) },     // 4 緑（狙い）
        new[] { new Color32(60, 70, 104, 255), new Color32(120, 132, 170, 255), new Color32(36, 44, 70, 255) },       // 5 灰（鍵のかかった枠）
    };

    public static Color FamilyColor(UniqueEffectType t) => (Color)families[FamilyOf(t)][0];
    public static Color FamilyColor(SkillEngraveType t) => (Color)families[FamilyOf(t)][0];

    static int FamilyOf(UniqueEffectType t)
    {
        if (Engravings.IsBloodOnly(t)) return 3;
        if (Engravings.IsAim(t)) return 4;
        Engravings.SlotKind k = Engravings.KindOfType(t);
        return k == Engravings.SlotKind.Main ? 0 : k == Engravings.SlotKind.Utility ? 1 : 2;
    }

    static int FamilyOf(SkillEngraveType t)
    {
        SkillEngravings.SlotKind k = SkillEngravings.KindOfType(t);
        return k == SkillEngravings.SlotKind.Main ? 0 : k == SkillEngravings.SlotKind.Utility ? 1 : 2;
    }

    // 武器の刻印の玉
    public static Sprite Gem(UniqueEffectType t)
    {
        string key = "gem:" + (int)t;
        if (cache.TryGetValue(key, out Sprite s) && s != null) return s;
        Engravings.SlotKind k = Engravings.KindOfType(t);
        int shape = k == Engravings.SlotKind.Main ? 0 : k == Engravings.SlotKind.Utility ? 1 : 2;
        s = Build(GemDots(shape, FamilyOf(t), (int)t + 3, true), "ico_gem_" + t.ToString().ToLowerInvariant());
        cache[key] = s;
        return s;
    }

    // 空いている枠（まだ何も入っていない）
    public static Sprite GemEmpty => Get("socket");

    // 鍵のかかった枠（暗い玉に鍵穴）
    public static Sprite GemLocked
    {
        get
        {
            const string key = "gem:locked";
            if (cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Color32[] dots = GemDots(1, 5, 0, false);
            // 鍵穴
            int[] hole = { 7, 5, 8, 5, 6, 6, 7, 6, 8, 6, 9, 6, 7, 7, 8, 7, 7, 8, 8, 8, 7, 9, 8, 9, 7, 10, 8, 10 };
            for (int i = 0; i < hole.Length; i += 2) dots[hole[i + 1] * N + hole[i]] = Outline;
            s = Build(dots, "ico_gem_locked");
            cache[key] = s;
            return s;
        }
    }

    // スキルの紋
    public static Sprite Seal(SkillEngraveType t)
    {
        if (t == SkillEngraveType.None) return null;
        string key = "seal:" + (int)t;
        if (cache.TryGetValue(key, out Sprite s) && s != null) return s;
        Color32[] fam = families[FamilyOf(t)];
        Color32[] dots = new Color32[N * N];
        Color32 inner = new Color32(22, 28, 50, 255);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = x - 7.5f, dy = y - 7.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                dots[y * N + x] = d > 7.6f ? Clear : d > 6.7f ? Outline : d > 5.4f ? fam[0] : inner;
            }
        Rune(dots, (int)t + 1000, fam[1]);
        s = Build(dots, "ico_seal_" + t.ToString().ToLowerInvariant());
        cache[key] = s;
        return s;
    }

    // 玉の形（0＝六角・1＝丸・2＝ひし形）。左上が明るく、右下が暗い
    static Color32[] GemDots(int shape, int family, int seed, bool rune)
    {
        Color32[] fam = families[family];
        Color32[] dots = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                if (!InGem(shape, x, y)) { dots[y * N + x] = Clear; continue; }
                bool edge = !(InGem(shape, x - 1, y) && InGem(shape, x + 1, y) && InGem(shape, x, y - 1) && InGem(shape, x, y + 1));
                float d = (x - 7.5f) + (y - 7.5f);
                dots[y * N + x] = edge ? Outline : d < -4f ? fam[1] : d > 4f ? fam[2] : fam[0];
            }
        if (rune) Rune(dots, seed, Outline);
        return dots;
    }

    static bool InGem(int shape, int x, int y)
    {
        if (x < 0 || y < 0 || x >= N || y >= N) return false;
        float dx = Mathf.Abs(x - 7.5f), dy = Mathf.Abs(y - 7.5f);
        if (shape == 0) return dx <= 6f && dy <= 7.5f - dx * 0.55f;
        if (shape == 1) return dx * dx + dy * dy <= 6.6f * 6.6f;
        return dx + dy <= 7.5f;
    }

    // 中の印（6×6。真ん中で点対称。刻印ごとに決まった形になる）
    static void Rune(Color32[] dots, int seed, Color32 color)
    {
        uint bits = 0;
        for (int k = 0; k < 64; k++)
        {
            bits = Hash((uint)(seed * 31 + k * 977 + 5)) & 0x3FFFF;
            int on = 0;
            for (int i = 0; i < 18; i++) if ((bits >> i & 1) != 0) on++;
            if (on >= 6 && on <= 11) break;
        }
        for (int ry = 0; ry < 3; ry++)
            for (int rx = 0; rx < 6; rx++)
            {
                if ((bits >> (ry * 6 + rx) & 1) == 0) continue;
                dots[(5 + ry) * N + 5 + rx] = color;
                dots[(10 - ry) * N + 10 - rx] = color;
            }
    }

    static uint Hash(uint n)
    {
        unchecked
        {
            n = n * 374761393u + 668265263u;
            n = (n ^ (n >> 13)) * 1274126177u;
            n ^= n >> 16;
            return n;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 絵のデータ（16×16。文字 1 つ＝1 ドット。「.」は透明）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    static readonly Dictionary<string, string[]> data = new Dictionary<string, string[]>
    {
        { "coin", new[] {
            "......####......",
            "....##YYYo##....",
            "...#YYyyyyYo#...",
            "..#Yyyyyyyyyo#..",
            ".#YyyyYooyyyyo#.",
            ".#YyyyYooyyyyo#.",
            "#YyyyyYooyyyyyo#",
            "#YyyyyYooyyyyyo#",
            "#YyyyyYooyyyyyo#",
            "#oyyyyYooyyyyyo#",
            ".#YyyyYooyyyyo#.",
            ".#oyyyYooyyyyo#.",
            "..#oyyyyyyyyo#..",
            "...#ooyyyyoo#...",
            "....##oooo##....",
            "......####......",
        } },
        { "shard", new[] {
            ".......##.......",
            "......#Cc#......",
            ".....#CCcc#.....",
            "....#CCCccc#....",
            "....#CwCccc#....",
            "...#CwCCcccc#...",
            "..#CCCCCcccct#..",
            "...#cccCtttt#...",
            "...#cccctttt#...",
            "....#cccttt#....",
            "....#cccttt#....",
            ".....#cctt#.....",
            ".....#cctt#.....",
            "......#ct#......",
            "......#ct#......",
            ".......##.......",
        } },
        { "medal", new[] {
            "......####......",
            "....##PPPq##....",
            "...#PPppppPq#...",
            "..#Pppppppppq#..",
            ".#Pppwwwwwwppq#.",
            ".#Pppwwwwwwppq#.",
            "#Ppppwqwwqwpppq#",
            "#Ppppwqwwqwpppq#",
            "#Ppppwwwwwwpppq#",
            "#qppppwwwwppppq#",
            ".#Ppppwqwwpppq#.",
            ".#qppppppppppq#.",
            "..#qppppppppq#..",
            "...#qqppppqq#...",
            "....##qqqq##....",
            "......####......",
        } },
        { "lock", new[] {
            "......####......",
            ".....#gggg#.....",
            "....#gggggg#....",
            "....#gg##gg#....",
            "...#ggg##ggg#...",
            "...#gg#..#gg#...",
            "...#gg####gg#...",
            "..#YyyYYYYyyo#..",
            "..#Yyyyyyyyyo#..",
            "..#Yyyy##yyyo#..",
            "..#Yyyy##yyyo#..",
            "..#Yyyy##yyyo#..",
            "..#Yyyyyyyyyo#..",
            "..#Yyyyyyyyyo#..",
            "..#oooooooooo#..",
            "...##########...",
        } },
        { "star", new[] {
            "......#o#.......",
            "......#o#.......",
            ".....#Yyo#......",
            ".....#Yyo#......",
            "#####Yyyyo#####.",
            "oYYYYyyyyyYYYYo#",
            "#ooyyyyyyyyyoo#.",
            ".##oyyyyyyyo##..",
            "...#Yyyyyyo#....",
            "...#Yyyyyyo#....",
            "...#Yyyyyyo#....",
            "..#Yyyoooyyo#...",
            "..#Yoo###ooo#...",
            "..#o##...##o#...",
            "...#.......#....",
            "................",
        } },
        { "star_off", new[] {
            "......GkG.......",
            "......GkG.......",
            ".....GkkkG......",
            ".....GkkkG......",
            "GGGGGkkkkkGGGGG.",
            "kkkkkkkkkkkkkkkG",
            "GkkkkkkkkkkkkkG.",
            ".GGkkkkkkkkkGG..",
            "...GkkkkkkkG....",
            "...GkkkkkkkG....",
            "...GkkkkkkkG....",
            "..GkkkkkkkkkG...",
            "..GkkkGGGkkkG...",
            "..GkGG...GGkG...",
            "...G.......G....",
            "................",
        } },
        { "sword", new[] {
            "............###.",
            "...........#www#",
            "..........#wwww#",
            ".........#wwwww#",
            "........#wwwwg#.",
            ".......#wwwwg#..",
            "....#.#wwwwg#...",
            "...#y#wwwwg#....",
            "..#yyywwwg#.....",
            "...#yyywg#......",
            "...#ayyy#.......",
            "..#aaayyy#......",
            ".#aaa##yyy#.....",
            "#y#a#..#y#......",
            "#yy#....#.......",
            ".##.............",
        } },
        { "shield", new[] {
            "................",
            "..############..",
            ".#BBBBBBBBBBBu#.",
            ".#Bbbbbbbbbbbu#.",
            ".#Bbbbbwwbbbbu#.",
            ".#Bbbbbwwbbbbu#.",
            ".#Bbwwwwwwwwbu#.",
            ".#Bbwwwwwwwwbu#.",
            ".#ubbbbwwbbbbu#.",
            "..#ubbbwwbbbu#..",
            "...#ubbwwbbu#...",
            "....#Bbwwbu#....",
            "....#ubbbbu#....",
            ".....#ubbu#.....",
            "......#uu#......",
            ".......##.......",
        } },
        { "magic", new[] {
            ".......#........",
            "......#p#...#...",
            "......#p#..#P#..",
            ".....#ppp#.#PP#.",
            ".....#ppp#..##..",
            "...##ppppp##....",
            ".##pppPPPPpp###.",
            "#pppppPwwPppppp#",
            ".##pppPwwPpp###.",
            "...##pPPPP##....",
            "....#ppppp#.....",
            "..##.#ppp#......",
            ".#PP##ppp#......",
            "..#P#.#p#.......",
            "...#..#p#.......",
            ".......#........",
        } },
        { "arrow", new[] {
            "........######..",
            ".......#gggggg#.",
            "........#gggwwg#",
            ".........#ggggg#",
            ".........#agggg#",
            "........#aaaggg#",
            ".......#aaa##gg#",
            "......#aaa#..#g#",
            ".....#aaa#....#.",
            "....#aaa#.......",
            ".###aaa#........",
            "#rraaa#.........",
            "#raaa#..........",
            ".##ar#..........",
            "..#rr#..........",
            "...##...........",
        } },
        { "fist", new[] {
            "................",
            "................",
            "......######....",
            "...###AAAAAa#...",
            "..#AAAAAAAAa##..",
            "..#AAaAAaAAaAa#.",
            "..#AAaAAaAAaAa#.",
            "..#AAAAAAAAAAa#.",
            ".#AAAAAAAAAAAa#.",
            ".#AAaaaaaAAAa#..",
            ".#aAAAAAAAAAa#..",
            "..#AAAAAAAAAa#..",
            "..#aaaaaaaaaa#..",
            "...##aaaaaaa#...",
            "....#aaaaaaa#...",
            ".....#######....",
        } },
        { "blood", new[] {
            ".......##.......",
            "......#Re#......",
            "......#Re#......",
            ".....#Rrre#.....",
            ".....#Rrre#.....",
            "....#Rrrrre#....",
            "....#Rrrrre#....",
            "...#Rrrrrrre#...",
            "...#Rrwrrrre#...",
            "..#Rrwrrrrrre#..",
            "..#Rrwrrrrrre#..",
            "..#errrrrrrre#..",
            "...#errrrrre#...",
            "....#errrre#....",
            ".....#eeee#.....",
            "......####......",
        } },
        { "mana", new[] {
            ".......##.......",
            "......#Ct#......",
            "......#Ct#......",
            ".....#Ccct#.....",
            ".....#Ccct#.....",
            "....#Ccccct#....",
            "....#Ccccct#....",
            "...#Ccccccct#...",
            "...#Ccwcccct#...",
            "..#Ccwcccccct#..",
            "..#Ccwcccccct#..",
            "..#tcccccccct#..",
            "...#tcccccct#...",
            "....#tcccct#....",
            ".....#tttt#.....",
            "......####......",
        } },
        { "heart", new[] {
            "................",
            "...####..####...",
            "..#RRRe##RRRe#..",
            ".#RrrrrRRrrrre#.",
            "#Rrrwrrrrrrrrre#",
            "#Rrwrrrrrrrrrre#",
            "#Rrrrrrrrrrrrre#",
            "#errrrrrrrrrrre#",
            ".#errrrrrrrrre#.",
            "..#errrrrrrre#..",
            "...#Rrrrrrre#...",
            "...#errrrrre#...",
            "....#errrre#....",
            ".....#erre#.....",
            "......#ee#......",
            ".......##.......",
        } },
        { "hand", new[] {
            "......###.......",
            ".....#www#......",
            ".....#www#......",
            ".....#www#......",
            ".....#www##.....",
            ".....#wwwww##...",
            "....##wwwwwww#..",
            "..##wwwwwwwww#..",
            ".#wwwwwwwwwww#..",
            ".#wwwwwwwgwgw#..",
            ".#wwwwwwwwwww#..",
            ".#wwwwwwwwwww#..",
            "..##wwwwwwwwg#..",
            "...#wgggggggg#..",
            "....#ggggggg#...",
            ".....#######....",
        } },
        { "book", new[] {
            "................",
            "..############..",
            ".#uuBBBBBBBBBu#.",
            ".#uubbbbbbbbbu#.",
            ".#uubbbbbbbbbu#.",
            ".#uubbbyyyybbu#.",
            ".#uubbbyyyybbu#.",
            ".#uubbbyyyybbu#.",
            ".#uubbbyyyybbu#.",
            ".#uubbbbbbbbbu#.",
            ".#uubbbbbbbbbu#.",
            ".#uubbbbbbbbbu#.",
            ".#uuwwwwwwwwwu#.",
            ".#uuuuuuuuuuuu#.",
            "..############..",
            "................",
        } },
        { "bag", new[] {
            "................",
            "......####......",
            ".....#AAAz#.....",
            ".....#Aaaz#.....",
            ".....#Aaaz#.....",
            "....#yyyyyy#....",
            "...#AAaaaaAz#...",
            "..#Aaaaaaaaaz#..",
            ".#AaaaaYyaaaaz#.",
            ".#Aaaaayyaaaaz#.",
            ".#Aaaaayyaaaaz#.",
            ".#zaaaayyaaaaz#.",
            "..#zaaaaaaaaz#..",
            "...#zzaaaazz#...",
            "....##zzzz##....",
            "......####......",
        } },
        { "flag", new[] {
            "...##...........",
            "..#gg#..........",
            "..#ggR###.......",
            "..#ggRRRr##.....",
            "..#ggrrrrrr###..",
            "..#ggrrrrrrrrr#.",
            "..#ggrrrrrr###..",
            "..#ggrrrr##.....",
            "..#ggr###.......",
            "..#gg#..........",
            "..#gg#..........",
            "..#gg#..........",
            ".##gg###........",
            "#aaaaaaa#.......",
            "#aaaaaaa#.......",
            ".#######........",
        } },
        { "hammer", new[] {
            "................",
            "..#########.....",
            ".#wwwwwwwwG#....",
            ".#wgggggggG#....",
            ".#wgggggggG#....",
            ".#wgggggggG#....",
            ".#GGGGGGGGG#....",
            "..######a##.....",
            "......#aaa#.....",
            ".......#aaa#....",
            "........#aaa#...",
            ".........#aaa#..",
            "..........#aaa#.",
            "...........#aaz#",
            "............#z#.",
            ".............#..",
        } },
        { "crown", new[] {
            "................",
            ".......##.......",
            "......#Yy#......",
            ".#....#yy#....#.",
            "#Y#..#yYyy#..#Y#",
            "#yy#.#yyyy#.#yy#",
            "#yYy##yyyy##yyy#",
            "#yyyyyyyyyyyyyy#",
            "#yyyyyyyyyyyyyy#",
            "#yyyyyyyyyyyyyy#",
            "#yyyryyccyyryyy#",
            "#yyyyyyyyyyyyyy#",
            "#oooooooooooooo#",
            "#oooooooooooooo#",
            ".##############.",
            "................",
        } },
        { "chest", new[] {
            "................",
            "................",
            "..############..",
            ".#AAAAAAAAAAAA#.",
            "#AAAAAAAAAAAAAA#",
            "#AAAAAAAAAAAAAA#",
            "#AAAAAAyyAAAAAA#",
            "#zzzzzzyyzzzzzz#",
            "#aaaaaayyaaaaaa#",
            "#aaaaaayyaaaaaa#",
            "#aaaaaaaaaaaaaa#",
            "#aaaaaaaaaaaaaa#",
            "#zzzzzzzzzzzzzz#",
            "#zzzzzzzzzzzzzz#",
            ".##############.",
            "................",
        } },
        { "home", new[] {
            ".......##.......",
            "......#Rr#......",
            ".....#Rrrr#.....",
            "....#Rrrrrr#....",
            "...#Rrrrrrrr#...",
            "..#Rrrrrrrrrr#..",
            ".#Rrrrrrrrrrrr#.",
            "#rrrrrrrrrrrrrr#",
            "#rrwwwwwwwwwwrr#",
            ".##wwwwwwwwww##.",
            "..#wwwwaawwww#..",
            "..#wwwwaawwww#..",
            "..#wwwwaawwww#..",
            "..#wwwwaawwww#..",
            "..#wwwwaawwww#..",
            "...##########...",
        } },
        { "bolt", new[] {
            ".........#......",
            "........#Y#.....",
            ".......#Yy#.....",
            "......#Yyy#.....",
            ".....#Yyy#......",
            "....#Yyyy####...",
            "....#yyyyyyyy#..",
            "....#yyyyyyy#...",
            "...#yyyyyyy#....",
            "..#yyyyyyyy#....",
            "...####yyy#.....",
            "......#yy#......",
            ".....#yy#.......",
            ".....#yy#.......",
            ".....#y#........",
            "......#.........",
        } },
        { "skull", new[] {
            "......####......",
            "....##wwww##....",
            "...#wwwwwwww#...",
            "..#wwwwwwwwww#..",
            ".#wwwwwwwwwwww#.",
            ".#ww###ww###ww#.",
            ".#ww###ww###ww#.",
            ".#ww###ww###ww#.",
            ".#wwwwwwwwwwgw#.",
            "..#wwww##wwww#..",
            "...#wwwwwwwg#...",
            "....#wwwwww#....",
            "....#w#w#wg#....",
            "....#w#w#wg#....",
            ".....######.....",
            "................",
        } },
        { "ring", new[] {
            "......####......",
            ".....#CCcc#.....",
            ".....#Cccc#.....",
            ".....#ccct#.....",
            "....##ccct##....",
            "...#YYooooYo#...",
            "..#Yyo####oyo#..",
            ".#Yyo#....#oyo#.",
            ".#Yo#......#Yo#.",
            ".#Yo#......#Yo#.",
            ".#Yo#......#Yo#.",
            ".#oyo#....#Yyo#.",
            "..#oyo####Yyo#..",
            "...#ooYYYYoo#...",
            "....##oooo##....",
            "......####......",
        } },
        { "trophy", new[] {
            "................",
            "....########....",
            "..##yyyyyyyy##..",
            ".#yyyYYyyyyoyy#.",
            ".#y#yYyyyyyo#y#.",
            ".#y#yYyyyyyo#y#.",
            "..#yyyyyyyyoy#..",
            "...#yyyyyyyo#...",
            "...#yyyyyyoy#...",
            "....#yyyyyy#....",
            ".....##yy##.....",
            "....###yy###....",
            "...#oooooooo#...",
            "...#oooooooo#...",
            "....########....",
            "................",
        } },
        { "heal", new[] {
            "................",
            "......####......",
            ".....#NNNm#.....",
            ".....#Nnnm#.....",
            ".....#Nnnm#.....",
            "..####Nnnm####..",
            ".#NNNNnnnnNNNm#.",
            ".#Nnnnnnnnnnnm#.",
            ".#Nnnnnnnnnnnm#.",
            ".#mmmmnnnnmmmm#.",
            "..####Nnnm####..",
            ".....#Nnnm#.....",
            ".....#Nnnm#.....",
            ".....#mmmm#.....",
            "......####......",
            "................",
        } },
        { "potion", new[] {
            "......####......",
            ".....#aaaa#.....",
            ".....#aaaa#.....",
            ".....#gggg#.....",
            ".....#gggg#.....",
            ".....#gggg#.....",
            "....#Rgggge#....",
            "...#Rrrrrrre#...",
            "..#Rrrrrrrrre#..",
            ".#Rrrwrrrrrrre#.",
            ".#Rrrwrrrrrrre#.",
            ".#errrrrrrrrre#.",
            "..#errrrrrrre#..",
            "...#errrrrre#...",
            "....#eeeeee#....",
            ".....######.....",
        } },
        { "gear", new[] {
            ".......ww.......",
            ".......ww.......",
            "...w...ww...w...",
            "..www.wwww.www..",
            "...wwwwwwwwww...",
            "....wwwwwwww....",
            "...wwww..wwww...",
            "wwwwww....wwwwww",
            "wwwwww....wwwwww",
            "...wwww..wwww...",
            "....wwwwwwww....",
            "...wwwwwwwwww...",
            "..www.wwww.www..",
            "...w...ww...w...",
            ".......ww.......",
            ".......ww.......",
        } },
        { "close", new[] {
            "................",
            "................",
            "..w.........ww..",
            "...ww......www..",
            "...www....www...",
            "....www..www....",
            ".....wwwwww.....",
            "......wwww......",
            "......wwww......",
            ".....wwwwww.....",
            "....www..www....",
            "...www....www...",
            "...ww......www..",
            "..w.........ww..",
            "................",
            "................",
        } },
        { "check", new[] {
            "................",
            "................",
            "................",
            "................",
            "............w...",
            "...........www..",
            "..........www...",
            ".........www....",
            "...w.....ww.....",
            "..www...ww......",
            "...www.www......",
            "....wwwww.......",
            ".....www........",
            "......w.........",
            "................",
            "................",
        } },
        { "plus", new[] {
            "................",
            "................",
            "......wwww......",
            "......wwww......",
            "......wwww......",
            "......wwww......",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "......wwww......",
            "......wwww......",
            "......wwww......",
            "......wwww......",
            "................",
            "................",
        } },
        { "minus", new[] {
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
        } },
        { "left", new[] {
            "................",
            "..........w.....",
            ".........www....",
            "........wwwww...",
            ".......wwwww....",
            "......wwwww.....",
            ".....wwwww......",
            "....wwwww.......",
            "....wwww........",
            ".....wwww.......",
            "......wwww......",
            ".......wwwww....",
            "........wwwww...",
            ".........www....",
            "..........w.....",
            "................",
        } },
        { "right", new[] {
            "................",
            ".....w..........",
            "....www.........",
            "...wwwww........",
            "....wwwww.......",
            ".....wwwww......",
            "......wwwww.....",
            ".......wwwww....",
            "........wwww....",
            ".......wwww.....",
            "......wwww......",
            "....wwwww.......",
            "...wwwww........",
            "....www.........",
            ".....w..........",
            "................",
        } },
        { "down", new[] {
            "................",
            "................",
            "................",
            "...w........w...",
            "..www......www..",
            ".wwwww....wwwww.",
            "..wwwww...wwww..",
            "...wwwww.wwww...",
            "....wwwwwwww....",
            ".....wwwwww.....",
            "......wwww......",
            ".......ww.......",
            "................",
            "................",
            "................",
            "................",
        } },
        { "up", new[] {
            "................",
            "................",
            "................",
            "................",
            ".......ww.......",
            "......wwww......",
            ".....wwwwww.....",
            "....wwwwwwww....",
            "...wwwww.wwww...",
            "..wwwww...wwww..",
            ".wwwww....wwwww.",
            "..www......www..",
            "...w........w...",
            "................",
            "................",
            "................",
        } },
        { "pause", new[] {
            "................",
            "................",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "...wwww..wwww...",
            "................",
            "................",
        } },
        { "play", new[] {
            "................",
            "................",
            "....w...........",
            "....www.........",
            "....wwwww.......",
            "....wwwwww......",
            "....wwwwwwww....",
            "....wwwwwwwwww..",
            "....wwwwwwwwww..",
            "....wwwwwwww....",
            "....wwwwww......",
            "....wwwww.......",
            "....www.........",
            "....w...........",
            "................",
            "................",
        } },
        { "fast", new[] {
            "................",
            "................",
            "................",
            ".w......w.......",
            ".ww.....ww......",
            ".wwww...wwww....",
            ".wwwww..wwwww...",
            ".wwwwwwwwwwwwww.",
            ".wwwwwwwwwwwwww.",
            ".wwwww..wwwww...",
            ".wwww...wwww....",
            ".ww.....ww......",
            ".w......w.......",
            "................",
            "................",
            "................",
        } },
        { "trash", new[] {
            "................",
            "......wwww......",
            "......wwww......",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "................",
            "...wwwwwwwwww...",
            "...wwwwwwwwww...",
            "...ww.w..w.ww...",
            "...ww.w..w.ww...",
            "...ww.w..w.ww...",
            "...ww.w..w.ww...",
            "...ww.w..w.ww...",
            "...wwwwwwwwww...",
            "...wwwwwwwwww...",
            "................",
        } },
        { "filter", new[] {
            "................",
            "................",
            ".wwwwwwwwwwwwww.",
            "..wwwwwwwwwwww..",
            "...wwwwwwwwww...",
            "....wwwwwwww....",
            "....wwwwwwww....",
            ".....wwwwww.....",
            "......wwww......",
            "......wwww......",
            "......wwww......",
            "......wwww......",
            "........ww......",
            ".........w......",
            "................",
            "................",
        } },
        { "sort", new[] {
            "................",
            "................",
            "................",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "................",
            "................",
            "..wwwwwwwww.....",
            "..wwwwwwwww.....",
            "................",
            "................",
            "..wwwww.........",
            "..wwwww.........",
            "................",
            "................",
            "................",
        } },
        { "clock", new[] {
            "................",
            "......wwww......",
            "....wwwwwwww....",
            "...www....www...",
            "..www..ww..www..",
            "..ww...ww...ww..",
            ".ww....ww....ww.",
            ".ww....wwww..ww.",
            ".ww....wwww..ww.",
            ".ww..........ww.",
            "..ww........ww..",
            "..www......www..",
            "...www....www...",
            "....wwwwwwww....",
            "......wwww......",
            "................",
        } },
        { "hourglass", new[] {
            "................",
            "...wwwwwwwwww...",
            "...wwwwwwwwww...",
            "....wwwwwwww....",
            ".....wwwwww.....",
            "......wwww......",
            "......wwww......",
            ".......ww.......",
            ".......ww.......",
            "......wwww......",
            "......wwww......",
            ".....wwwwww.....",
            "....wwwwwwww....",
            "...wwwwwwwwww...",
            "...wwwwwwwwww...",
            "................",
        } },
        { "area", new[] {
            "................",
            "......wwww......",
            "....wwwwwwww....",
            "...www....www...",
            "..www......www..",
            "..ww........ww..",
            ".ww....ww....ww.",
            ".ww...wwww...ww.",
            ".ww...wwww...ww.",
            ".ww....ww....ww.",
            "..ww........ww..",
            "..www......www..",
            "...www....www...",
            "....wwwwwwww....",
            "......wwww......",
            "................",
        } },
        { "pierce", new[] {
            "................",
            "......gg........",
            "......gg........",
            "......gg........",
            "......gg..w.....",
            "......gg..ww....",
            "......gg..wwww..",
            ".wwwwwwwwwwwwww.",
            ".wwwwwwwwwwwwww.",
            "......gg..wwww..",
            "......gg..ww....",
            "......gg..w.....",
            "......gg........",
            "......gg........",
            "......gg........",
            "................",
        } },
        { "crit", new[] {
            ".......w........",
            ".......w........",
            "..w....w....w...",
            "...ww.www.ww....",
            "...wwwwwwwww....",
            "....wwwwwww.....",
            "....wwwwwww.....",
            "wwwwwwwwwwwwwwww",
            "....wwwwwww.....",
            "....wwwwwww.....",
            "...wwwwwwwww....",
            "...ww.www.ww....",
            "..w...www...w...",
            ".......w........",
            ".......w........",
            ".......w........",
        } },
        { "power", new[] {
            "................",
            ".......ww.......",
            "......wwww......",
            ".....wwwwww.....",
            "....wwwwwwww....",
            "...wwwwwwwwww...",
            "..wwwwwwwwwwww..",
            ".wwwwwwwwwwwwww.",
            ".....wwwwww.....",
            ".....wwwwww.....",
            ".....wwwwww.....",
            ".....wwwwww.....",
            ".....wwwwww.....",
            ".....wwwwww.....",
            ".....wwwwww.....",
            "................",
        } },
        { "target", new[] {
            ".......ww.......",
            ".......ww.......",
            "......wwww......",
            "....wwwwwwww....",
            "...www.ww.www...",
            "...ww......ww...",
            "..ww........ww..",
            "wwwww..ww..wwwww",
            "wwwww..ww..wwwww",
            "..ww........ww..",
            "...ww......ww...",
            "...www.ww.www...",
            "....wwwwwwww....",
            "......wwww......",
            ".......ww.......",
            ".......ww.......",
        } },
        { "auto", new[] {
            "................",
            ".....wwwwww..w..",
            "...wwwwwwwwwww..",
            "..www.....wwww..",
            ".www.....wwwww..",
            ".ww.............",
            ".ww.............",
            ".ww..........ww.",
            ".ww..........ww.",
            ".............ww.",
            ".............ww.",
            "..wwwww.....www.",
            "..wwww.....www..",
            "..wwwwwwwwwww...",
            "..w..wwwwww.....",
            "................",
        } },
        { "globe", new[] {
            "................",
            "......wwww......",
            "....wwwwwwww....",
            "...www.ww.www...",
            "..wwww.ww.wwww..",
            "..www..ww..www..",
            ".ww....ww....ww.",
            ".wwwwwwwwwwwwww.",
            ".wwwwwwwwwwwwww.",
            ".ww....ww....ww.",
            "..www..ww..www..",
            "..wwww.ww.wwww..",
            "...www.ww.www...",
            "....wwwwwwww....",
            "......wwww......",
            "................",
        } },
        { "dmg", new[] {
            "................",
            "............www.",
            "...........wwww.",
            "..........wwwww.",
            ".........wwwww..",
            "........wwwww...",
            ".......wwwww....",
            "....w.wwwww.....",
            "...wwwwwww......",
            "....wwwww.......",
            "....wwww........",
            "...wwwwww.......",
            "..www..www......",
            ".w.w....w.......",
            ".ww.............",
            "................",
        } },
        { "eye", new[] {
            "................",
            "................",
            "................",
            ".......ww.......",
            "....wwwwwwww....",
            "...wwww..wwww...",
            "..wwww....wwww..",
            ".wwww..ww..wwww.",
            ".wwww..ww..wwww.",
            "..wwww....wwww..",
            "...wwww..wwww...",
            "....wwwwwwww....",
            ".......ww.......",
            "................",
            "................",
            "................",
        } },
        { "socket", new[] {
            "................",
            "................",
            "......kkkk......",
            "....kkkkkkkk....",
            "...kkk....kkk...",
            "...kk......kk...",
            "..kk........kk..",
            "..kk........kk..",
            "..kk........kk..",
            "..kk........kk..",
            "...kk......kk...",
            "...kkk....kkk...",
            "....kkkkkkkk....",
            "......kkkk......",
            "................",
            "................",
        } },
        { "menu", new[] {
            "................",
            "................",
            "................",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "................",
            "................",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "................",
            "................",
            "..wwwwwwwwwwww..",
            "..wwwwwwwwwwww..",
            "................",
            "................",
            "................",
        } },
        { "map", new[] {
            "................",
            ".....w........w.",
            "...wwwww....www.",
            ".wwww.wwwwwwwww.",
            ".wwww.wwwwwwwww.",
            ".wwww.wwww.wwww.",
            ".wwww.wwww.wwww.",
            ".wwww.wwww.wwww.",
            ".wwww.wwww.wwww.",
            ".wwww.wwww.wwww.",
            ".wwww.wwww.wwww.",
            ".wwwwwwwww.wwww.",
            ".wwwwwwwww.wwww.",
            ".www....wwwww...",
            ".w........w.....",
            "................",
        } },
        { "info", new[] {
            "................",
            "......wwww......",
            "....wwwwwwww....",
            "...wwwwwwwwww...",
            "..wwwww..wwwww..",
            "..wwwww..wwwww..",
            ".wwwwwwwwwwwwww.",
            ".wwwwww..wwwwww.",
            ".wwwwww..wwwwww.",
            ".wwwwww..wwwwww.",
            "..wwwww..wwwww..",
            "..wwwww..wwwww..",
            "...wwwwwwwwww...",
            "....wwwwwwww....",
            "......wwww......",
            "................",
        } },
        { "swap", new[] {
            "................",
            "..........w.....",
            "..........ww....",
            "..........wwww..",
            "..wwwwwwwwwwwww.",
            "..wwwwwwwwwwwww.",
            "..........wwww..",
            ".....w....ww....",
            "....ww....w.....",
            "..wwww..........",
            ".wwwwwwwwwwwww..",
            ".wwwwwwwwwwwww..",
            "..wwww..........",
            "....ww..........",
            ".....w..........",
            "................",
        } },
    };
}
