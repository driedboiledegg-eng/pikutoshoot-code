using System.Collections.Generic;
using System.Text;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 図鑑の名前の検索（2026-11-01）
//   ・ひらがなでカタカナも、カタカナでひらがなも当たる（どちらもひらがなにそろえて比べる）
//   ・ローマ字でも当たる（ローマ字をひらがなに直してから比べる。打ちかけの最後の子音は気にしない）
//   ・漢字の名前は、下の読みの辞書で読みを作って比べる（「いのしし」「inosisi」で「猪」が当たる）
//     読みは、名前を前から一番長く当てはまる語に分けてつなげる。辞書に無い漢字は読みに入らない（その名前は漢字かかなで探す）
//   ★ 新しい名前で読めない漢字があれば、Words に足す（全体の読みが特別なら Whole に足す）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class NameSearch
{
    // 名前全体の読み（語に分けると読みが変わる物）
    static readonly Dictionary<string, string> Whole = new Dictionary<string, string>
    {
        { "守り人", "まもりびと" }, { "矢雨", "やあめ" }, { "渡らずの縄", "わたらずのなわ" }, { "木こり", "きこり" }, { "名もなき民", "なもなきたみ" },
        { "居合切り", "いあいぎり" }, { "呼び声", "よびごえ" }, { "癒し手", "いやして" }, { "占い師", "うらないし" },
        { "呪い師", "のろいし" }, { "狩人", "かりゅうど" }, { "発破頭", "はっぱがしら" }, { "酒樽運び", "さかだるはこび" },
    };

    // 語の読み（長い語から当てる）
    const string Words =
        "不倒=ふとう 角=つの 不屈=ふくつ 酒=さけ 光矢=ひかりや 雨=あめ 分身=ぶんしん 化=ば 半魔=はんま 目覚=めざ " +
        "号令=ごうれい 地鳴=じな 坑夫=こうふ 灯=あかり 大樹=たいじゅ 怒=いか 大落盤=だいらくばん 落盤=らくばん 小=ちい " +
        "居合=いあい 切=ぎ 山=やま 守=まも 幻猪=げんちょ 突進=とっしん 急降下=きゅうこうか 攻撃=こうげき 速度=そくど " +
        "上昇=じょうしょう 星読=ほしよ 火=ひ 朝露=あさつゆ 祈=いの 森=もり 息吹=いぶき 恵=めぐ 駆=か 樹=き 帳=とばり " +
        "樹皮=じゅひ 構=かま 泡=あわ 焼=や 入=い 爆発=ばくはつ 獣=けもの 呼=よ 声=こえ 語=がた 生命=せいめい 種=たね " +
        "癒=いや 雫=しずく 総掛=そうが 羽隠=はがく 脱兎=だっと 自働=じどう 回復=かいふく 若葉=わかば 祝福=しゅくふく " +
        "荒熊=あらくま 葉=は 蔓縛=つるしば 螺旋槍=らせんそう 結界=けっかい 身代=みが 群=む 迎撃=げいげき 遠吠=とおぼ " +
        "鉄壁=てっぺき 鍛=きた 直=なお 頬袋=ほおぶくろ 風=かぜ 加護=かご 鷹=たか 目=め 黒羽=くろば 召喚=しょうかん " +
        "魔導書=まどうしょ 盾=たて 不壊=ふえ 世界樹=せかいじゅ 弓=ゆみ 両刃=りょうば 大斧=おおおの 光線=こうせん 銃=じゅう " +
        "反射=はんしゃ 咲=さ 大剣=たいけん 大地=だいち 砕=くだ 薙=な 大砲=たいほう 札=ふだ 宿木=やどりぎ 杖=つえ 対=つい " +
        "近衛=このえ 剣=けん 戦鎚=せんつい 手斧=ておの 敵=てき 護符=ごふ 星穿=ほしうが 長弓=ちょうきゅう 曙光=しょこう " +
        "王弓=おうきゅう 木=き 枝=えだ 村長=そんちょう 木剣=ぼっけん 梢=こずえ 短弓=たんきゅう 騎士=きし 長剣=ちょうけん " +
        "熊手=くまで 王=おう 王家=おうけ 戦旗=せんき 細剣=さいけん 発破=はっぱ 筒=づつ 短剣=たんけん 石=いし 石弓=いしゆみ " +
        "粗末=そまつ 槍=やり 細身=ほそみ 練習=れんしゅう 翠=みどり 若木=わかぎ 草刈=くさか 鎌=かま 障壁=しょうへき 葉刃=はば " +
        "葉守=はもり 葉擦=はず 蒼=あお 血=ち 見習=みなら 貫通=かんつう 跳弾=ちょうだん 追尾=ついび 鉄=てつ 大盾=おおたて " +
        "鍬=くわ 門番=もんばん 本=ほん ３=さん 3=さん " +
        "手袋=てぶくろ 呪符=じゅふ 葉冠=はかんむり 重=おも 腕輪=うでわ 鉱石=こうせき 指輪=ゆびわ 鎧=よろい 魔族=まぞく " +
        "短=みじか 鷹羽=たかば 矢筒=やづつ " +
        "番兵=ばんぺい 剣士=けんし 弓兵=きゅうへい 斥候=せっこう 槍衛士=そうえいし 王子=おうじ 手=て 盾持=たても 術士=じゅつし " +
        "番=ばん 魔導士=まどうし 魔弓手=まきゅうしゅ 魔術師=まじゅつし 鷹匠=たかじょう 師=し 石弓兵=いしゆみへい 鉱夫=こうふ " +
        "鍛冶屋=かじや 鍛冶=かじ 刻=きざ 占=うらな 古参=こさん 名=な 民=たみ 土竜=もぐら 坑道=こうどう 案内人=あんないにん " +
        "衛兵=えいへい 大鹿=おおじか 小鳥=ことり 岩=いわ 村=むら 巫女=みこ 浅瀬=あさせ 弓長=ゆみおさ 漁師=りょうし 炉=ろ " +
        "番人=ばんにん 熊=くま 牧夫=ぼくふ 狐=きつね 狼=おおかみ 猪=いのしし 盾兵=たてへい 突撃兵=とつげきへい " +
        "聖職者=せいしょくしゃ 娘=むすめ 蛙=かえる 見回=みまわ 長=おさ 兵=へい 農民=のうみん 重装兵=じゅうそうへい " +
        "遊撃兵=ゆうげきへい 酒場=さかば 用心棒=ようじんぼう 野=の 鉱山=こうざん 呪=のろ 親方=おやかた 名工=めいこう " +
        "自動=じどう 動物=どうぶつ 使=つか 鴉=からす 鹿=しか 脅威=きょうい 仮=かり 頭=あたま 人=ひと 運=はこ 樽=たる";

    static Dictionary<string, string> words;
    static int maxWord;
    static readonly Dictionary<string, string> readingCache = new Dictionary<string, string>();

    static void Init()
    {
        if (words != null) return;
        words = new Dictionary<string, string>();
        foreach (string pair in Words.Split(' '))
        {
            int eq = pair.IndexOf('=');
            if (eq <= 0) continue;
            string k = pair.Substring(0, eq);
            words[k] = pair.Substring(eq + 1);
            if (k.Length > maxWord) maxWord = k.Length;
        }
    }

    // 名前が検索の文字に当たるか（search は空でない前提）
    public static bool Matches(string name, string search)
    {
        if (string.IsNullOrEmpty(name)) return false;
        if (name.IndexOf(search, System.StringComparison.CurrentCultureIgnoreCase) >= 0) return true;

        string target = Normalize(name);
        string reading = Reading(name);
        foreach (string q in Queries(search))
        {
            if (q.Length == 0) continue;
            if (target.Contains(q) || reading.Contains(q)) return true;
        }
        return false;
    }

    // 検索の文字を、比べる形（ひらがな）にした物。ローマ字なら直す（最後の n は「ん」と、打ちかけの両方を試す）
    static IEnumerable<string> Queries(string search)
    {
        string s = search.Trim().ToLowerInvariant();
        yield return Normalize(s);
        if (HasLatin(s))
        {
            yield return Normalize(RomajiToKana(s, true));
            if (s.EndsWith("n") && !s.EndsWith("nn")) yield return Normalize(RomajiToKana(s.Substring(0, s.Length - 1), true));
        }
    }

    static bool HasLatin(string s)
    {
        foreach (char c in s) if (c >= 'a' && c <= 'z') return true;
        return false;
    }

    // ひらがなにそろえる：カタカナ→ひらがな、全角英数→半角、伸ばす棒は前の母音に（ブーメラン→ぶうめらん）、空白・中黒は消す
    public static string Normalize(string s)
    {
        StringBuilder b = new StringBuilder(s.Length);
        foreach (char ch in s)
        {
            char c = ch;
            if (c >= 'ァ' && c <= 'ヶ') c = (char)(c - 0x60);
            else if (c >= 'Ａ' && c <= 'Ｚ') c = (char)(c - 'Ａ' + 'a');
            else if (c >= 'ａ' && c <= 'ｚ') c = (char)(c - 'ａ' + 'a');
            else if (c >= 'A' && c <= 'Z') c = (char)(c - 'A' + 'a');
            if (c == ' ' || c == '　' || c == '・' || c == '_') continue;
            if (c == 'ー' || c == '-' || c == '～')
            {
                char v = b.Length > 0 ? VowelOf(b[b.Length - 1]) : '\0';
                if (v != '\0') b.Append(v);
                continue;
            }
            b.Append(c);
        }
        return b.ToString();
    }

    const string VowelRows =
        "あかさたなはまやらわがざだばぱぁゃ" + "|" + "いきしちにひみりぎじぢびぴぃ" + "|" + "うくすつぬふむゆるぐずづぶぷぅゅっ" + "|" +
        "えけせてねへめれげぜでべぺぇ" + "|" + "おこそとのほもよろをごぞどぼぽぉょ";

    static char VowelOf(char kana)
    {
        string[] rows = VowelRows.Split('|');
        string vowels = "あいうえお";
        for (int i = 0; i < rows.Length; i++) if (rows[i].IndexOf(kana) >= 0) return vowels[i];
        return '\0';
    }

    // 漢字まじりの名前の読み（ひらがな）。辞書に無い漢字は飛ばす
    public static string Reading(string name)
    {
        if (readingCache.TryGetValue(name, out string cached)) return cached;
        Init();
        StringBuilder b = new StringBuilder();
        int i = 0;
        while (i < name.Length)
        {
            bool hit = false;
            foreach (var kv in Whole)
                if (string.CompareOrdinal(name, i, kv.Key, 0, kv.Key.Length) == 0)
                {
                    b.Append(kv.Value); i += kv.Key.Length; hit = true; break;
                }
            if (hit) continue;
            for (int len = System.Math.Min(maxWord, name.Length - i); len >= 1; len--)
            {
                if (words.TryGetValue(name.Substring(i, len), out string r))
                {
                    b.Append(r); i += len; hit = true; break;
                }
            }
            if (hit) continue;
            char c = name[i];
            if (c < 0x4E00 || c > 0x9FFF) b.Append(c);   // かな・英数はそのまま、知らない漢字は飛ばす
            i++;
        }
        string result = Normalize(b.ToString());
        readingCache[name] = result;
        return result;
    }

    // ━━━ ローマ字 → ひらがな ━━━
    static readonly Dictionary<string, string> Roma = BuildRoma();

    static Dictionary<string, string> BuildRoma()
    {
        Dictionary<string, string> d = new Dictionary<string, string>();
        void Row(string c, string kana)
        {
            string[] k = kana.Split(',');
            string[] v = { "a", "i", "u", "e", "o" };
            for (int i = 0; i < 5; i++) if (k[i].Length > 0) d[c + v[i]] = k[i];
        }
        Row("", "あ,い,う,え,お"); Row("k", "か,き,く,け,こ"); Row("s", "さ,し,す,せ,そ"); Row("t", "た,ち,つ,て,と");
        Row("n", "な,に,ぬ,ね,の"); Row("h", "は,ひ,ふ,へ,ほ"); Row("m", "ま,み,む,め,も"); Row("y", "や,い,ゆ,いぇ,よ");
        Row("r", "ら,り,る,れ,ろ"); Row("l", "ぁ,ぃ,ぅ,ぇ,ぉ"); Row("x", "ぁ,ぃ,ぅ,ぇ,ぉ"); Row("w", "わ,うぃ,う,うぇ,を");
        Row("g", "が,ぎ,ぐ,げ,ご"); Row("z", "ざ,じ,ず,ぜ,ぞ"); Row("d", "だ,ぢ,づ,で,ど"); Row("b", "ば,び,ぶ,べ,ぼ");
        Row("p", "ぱ,ぴ,ぷ,ぺ,ぽ"); Row("f", "ふぁ,ふぃ,ふ,ふぇ,ふぉ"); Row("j", "じゃ,じ,じゅ,じぇ,じょ"); Row("v", "ゔぁ,ゔぃ,ゔ,ゔぇ,ゔぉ");
        Row("ky", "きゃ,きぃ,きゅ,きぇ,きょ"); Row("sy", "しゃ,しぃ,しゅ,しぇ,しょ"); Row("sh", "しゃ,し,しゅ,しぇ,しょ");
        Row("ty", "ちゃ,ちぃ,ちゅ,ちぇ,ちょ"); Row("ch", "ちゃ,ち,ちゅ,ちぇ,ちょ"); Row("cy", "ちゃ,ちぃ,ちゅ,ちぇ,ちょ");
        Row("ny", "にゃ,にぃ,にゅ,にぇ,にょ"); Row("hy", "ひゃ,ひぃ,ひゅ,ひぇ,ひょ"); Row("my", "みゃ,みぃ,みゅ,みぇ,みょ");
        Row("ry", "りゃ,りぃ,りゅ,りぇ,りょ"); Row("gy", "ぎゃ,ぎぃ,ぎゅ,ぎぇ,ぎょ"); Row("zy", "じゃ,じぃ,じゅ,じぇ,じょ");
        Row("jy", "じゃ,じぃ,じゅ,じぇ,じょ"); Row("dy", "ぢゃ,ぢぃ,ぢゅ,ぢぇ,ぢょ"); Row("by", "びゃ,びぃ,びゅ,びぇ,びょ");
        Row("py", "ぴゃ,ぴぃ,ぴゅ,ぴぇ,ぴょ"); Row("ts", "つぁ,つぃ,つ,つぇ,つぉ"); Row("dh", "でゃ,でぃ,でゅ,でぇ,でょ");
        Row("th", "てゃ,てぃ,てゅ,てぇ,てょ"); Row("xy", "ゃ,ぃ,ゅ,ぇ,ょ"); Row("ly", "ゃ,ぃ,ゅ,ぇ,ょ");
        d["si"] = "し"; d["ti"] = "ち"; d["tu"] = "つ"; d["hu"] = "ふ"; d["zi"] = "じ"; d["di"] = "ぢ"; d["du"] = "づ";
        d["xtu"] = "っ"; d["ltu"] = "っ"; d["nn"] = "ん"; d["n'"] = "ん"; d["xn"] = "ん";
        return d;
    }

    // ローマ字の部分だけをひらがなにする（かな・漢字はそのまま）。endN：最後の n を「ん」にする
    public static string RomajiToKana(string s, bool endN)
    {
        StringBuilder b = new StringBuilder();
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (c < 'a' || c > 'z')
            {
                b.Append(c == '-' ? 'ー' : c);
                i++;
                continue;
            }
            // 同じ子音が2つ続く（n 以外）→「っ」
            if (i + 1 < s.Length && s[i + 1] == c && c != 'n' && "aiueo".IndexOf(c) < 0)
            {
                b.Append('っ');
                i++;
                continue;
            }
            bool hit = false;
            for (int len = 3; len >= 1; len--)
            {
                if (i + len > s.Length) continue;
                if (Roma.TryGetValue(s.Substring(i, len), out string k))
                {
                    b.Append(k); i += len; hit = true; break;
                }
            }
            if (hit) continue;
            // n の後が母音・y でない →「ん」
            if (c == 'n')
            {
                bool last = i + 1 >= s.Length;
                if (!last || endN) b.Append('ん');
                i++;
                continue;
            }
            i++;   // 打ちかけの子音は捨てる
        }
        return b.ToString();
    }
}
