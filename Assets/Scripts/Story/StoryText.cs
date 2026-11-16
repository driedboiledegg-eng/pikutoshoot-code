using UnityEngine;
using System.Text;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ストーリーの表示ルール（docs/STORY_IMPL.md §2・§3）
//
// ・呼び名：「脅威C 狩人」。Dクラスは「脅威D」→ 崩壊後「名もなき民」。崩壊後かつ図鑑Lv4 なら固有名
// ・図鑑Lv：撃破数から計算し、崩壊前は上限（既定 Lv2）で頭打ち
// ・文字化け・黒塗り：全文を用意し、表示する時に置き換えて隠す（固定シードで、開くたびに変わらない）
//     固有名詞 [n:…]：最後まで黒塗り（読める割合が 1 になった時だけ見える）
//     感情語   [e:…]：黒塗りを優先（emotionRevealAt 以上で見える）
//     それ以外：読める割合に応じて、文字単位で文字化け
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class StoryText
{
    public const int MaxLevel = 4;

    // ━━━ 呼び名 ━━━
    //   fallback：EnemyProfile が無い時や、職業名が空の時に使う名前（従来の図鑑の名前）
    public static string GetDisplayName(EnemyProfile profile, string fallback, int kills)
    {
        if (profile == null) return fallback;

        bool broken = StoryProgress.IsBroken;
        if (profile.IsNameless) return broken ? "名もなき民" : "脅威D";

        if (broken && GetLevel(profile, kills) >= 4 && !string.IsNullOrEmpty(profile.trueName))
            return profile.trueName;

        string job = string.IsNullOrEmpty(profile.jobName) ? fallback : profile.jobName;
        return $"脅威{profile.enemyClass} {job}";
    }

    // 撃破数の表記。崩壊後の名もなき民は「◯◯人」
    public static string GetKillsLabel(EnemyProfile profile, int kills)
    {
        if (profile != null && profile.IsNameless && StoryProgress.IsBroken) return $"{kills}人";
        return $"撃破数 {kills}";
    }

    // ━━━ 図鑑Lv ━━━
    // 撃破数だけで決まるLv（1〜4）。遭遇していれば最低Lv1
    public static int GetRawLevel(EnemyProfile profile, int kills)
    {
        if (profile == null) return 1;
        Vector3Int k = profile.GetLevelKills();
        if (kills >= k.z) return 4;
        if (kills >= k.y) return 3;
        if (kills >= k.x) return 2;
        return 1;
    }

    // 表示するLv。崩壊前は上限で頭打ち（撃破数は貯め続けていて、崩壊した瞬間に一気に反映される）
    public static int GetLevel(EnemyProfile profile, int kills)
    {
        int raw = GetRawLevel(profile, kills);
        return StoryProgress.IsBroken ? raw : Mathf.Min(raw, StorySettings.Instance.levelCapBeforeBroken);
    }

    // 指定のLvに必要な撃破数（2〜4）
    public static int GetKillsForLevel(EnemyProfile profile, int level)
    {
        if (profile == null || level <= 1) return 0;
        Vector3Int k = profile.GetLevelKills();
        return level == 2 ? k.x : level == 3 ? k.y : k.z;
    }

    // ━━━ 魔物化の強さ（図鑑のアイコン・戦闘中の敵の共通ルール）━━━
    // 基本は戦闘中と同じ「紫の濃淡」（形は読めるが、正体の色は見えない）。
    // 色が戻るのは崩壊後だけで、図鑑Lvで段階的に戻る（Lv1〜2：0.7、Lv3：0.4、Lv4：元の色）。
    //   戻り値：0＝元の色 〜 1＝紫の濃淡。物語データが無い敵は -1（魔物化しない）
    public static float GetMonsterTone(EnemyProfile profile, int kills)
        => GetMonsterTone(profile, kills, StoryProgress.Perception);

    // 見え方を指定する版（戦闘中は「今いるステージの章」での見え方を渡す）
    public static float GetMonsterTone(EnemyProfile profile, int kills, PerceptionState perception)
    {
        if (profile == null) return -1f;
        if (perception != PerceptionState.Broken) return 1f;

        int level = GetLevel(profile, kills);
        return level >= 4 ? 0f : level == 3 ? 0.4f : 0.7f;
    }

    // ━━━ 文字化け・黒塗りの読める割合 ━━━
    public static float GetRevealRatio(EnemyProfile profile, int kills)
    {
        StorySettings s = StorySettings.Instance;
        switch (StoryProgress.Perception)
        {
            case PerceptionState.Intact: return s.revealIntact;
            case PerceptionState.Unstable: return s.revealUnstable;
            default:
                int level = GetLevel(profile, kills);
                return level >= 4 ? s.revealBroken.z : level == 3 ? s.revealBroken.y : s.revealBroken.x;
        }
    }

    // ★ 2026-11-13 タップ詳細の言葉の読める割合：知覚が崩れる前は、初めて会った時はほとんど化け、倒すたびに少し読める
    //   （会っただけ 0.25 → 1回倒した 0.45 → 図鑑Lv2 0.6）。崩れた後は今まで通り（図鑑Lv で 0.8〜1.0）
    public static float GetLineReveal(EnemyProfile profile, int kills)
    {
        if (StoryProgress.Perception == PerceptionState.Broken) return GetRevealRatio(profile, kills);
        int level = GetLevel(profile, kills);
        float r = kills <= 0 ? 0.25f : level >= 2 ? 0.6f : 0.45f;
        return Mathf.Min(r, GetRevealRatio(profile, kills));
    }

    // ━━━ 文字化け・黒塗り ━━━
    //   marked：[n:…] [e:…] の印を付けた全文
    //   reveal：読める割合（0〜1）
    //   seed  ：隠す場所を決める種（SeedFor で作る。同じ種なら毎回同じ場所が隠れる）
    //   戻り値：TextMeshPro にそのまま渡せる文字列（黒塗りは <mark>）
    public static string Redact(string marked, float reveal, uint seed)
    {
        if (string.IsNullOrEmpty(marked)) return "";
        StorySettings s = StorySettings.Instance;
        string blackColor = "#" + ColorUtility.ToHtmlStringRGBA(s.blackoutColor);
        string garble = string.IsNullOrEmpty(s.garbleChars) ? "？" : s.garbleChars;

        StringBuilder sb = new StringBuilder();
        int i = 0, index = 0;
        while (i < marked.Length)
        {
            // [n:…] [e:…]
            if (marked[i] == '[' && i + 2 < marked.Length && marked[i + 2] == ':' &&
                (marked[i + 1] == 'n' || marked[i + 1] == 'e'))
            {
                int close = marked.IndexOf(']', i + 3);
                if (close > 0)
                {
                    string word = Escape(marked.Substring(i + 3, close - i - 3));
                    bool isName = marked[i + 1] == 'n';
                    bool visible = isName ? reveal >= 1f : reveal >= s.emotionRevealAt;
                    if (visible) sb.Append(word);
                    else sb.Append("<mark=").Append(blackColor).Append('>').Append(word).Append("</mark>");
                    index += word.Length;
                    i = close + 1;
                    continue;
                }
            }

            char ch = marked[i];
            if (IsKept(ch) || Hash01(seed, index) < reveal)
                sb.Append(Escape(ch.ToString()));
            else
                sb.Append(garble[(int)(Hash(seed, index + 7919) % (uint)garble.Length)]);

            index++;
            i++;
        }
        return sb.ToString();
    }

    // ★ 2026-11-15 武器・スキルの説明の中の印：[n:…]（名前）は知覚が崩れるまで黒塗り、[e:…] はそのまま読める。
    //   ほかの文字は化けさせない（効果の文が読めなくなるため）。印が無い文はそのまま返す
    public static string ItemText(string marked)
    {
        if (string.IsNullOrEmpty(marked) || marked.IndexOf('[') < 0) return marked ?? "";
        if (StoryProgress.Perception == PerceptionState.Broken) return Strip(marked);
        string blackColor = "#" + ColorUtility.ToHtmlStringRGBA(StorySettings.Instance.blackoutColor);
        StringBuilder sb = new StringBuilder();
        int i = 0;
        while (i < marked.Length)
        {
            if (marked[i] == '[' && i + 2 < marked.Length && marked[i + 2] == ':' &&
                (marked[i + 1] == 'n' || marked[i + 1] == 'e'))
            {
                int close = marked.IndexOf(']', i + 3);
                if (close > 0)
                {
                    string word = marked.Substring(i + 3, close - i - 3);
                    if (marked[i + 1] == 'n') sb.Append("<mark=").Append(blackColor).Append('>').Append(word).Append("</mark>");
                    else sb.Append(word);
                    i = close + 1;
                    continue;
                }
            }
            sb.Append(marked[i]);
            i++;
        }
        return sb.ToString();
    }

    // 印を外した全文（すべて読める時）
    public static string Strip(string marked)
    {
        if (string.IsNullOrEmpty(marked)) return "";
        StringBuilder sb = new StringBuilder();
        int i = 0;
        while (i < marked.Length)
        {
            if (marked[i] == '[' && i + 2 < marked.Length && marked[i + 2] == ':' &&
                (marked[i + 1] == 'n' || marked[i + 1] == 'e'))
            {
                int close = marked.IndexOf(']', i + 3);
                if (close > 0)
                {
                    sb.Append(marked, i + 3, close - i - 3);
                    i = close + 1;
                    continue;
                }
            }
            sb.Append(marked[i]);
            i++;
        }
        return Escape(sb.ToString());
    }

    // 隠す場所を決める種：敵ID＋項目名から作る（どの端末でも同じ値になる計算）
    public static uint SeedFor(string enemyId, string key)
    {
        unchecked
        {
            uint h = 2166136261u;
            foreach (char c in (enemyId ?? "") + "/" + (key ?? ""))
            {
                h ^= c;
                h *= 16777619u;
            }
            return h;
        }
    }

    // 空白・句読点・括弧・コロンは文字化けさせない（「所属：」のような文の形は残す）
    static bool IsKept(char c)
        => char.IsWhiteSpace(c) || "、。，．・「」『』（）()！？!?ー―－　：:；;".IndexOf(c) >= 0;

    // TextMeshPro のタグとして読まれないように
    static string Escape(string text) => text.Replace("<", "＜").Replace(">", "＞");

    static uint Hash(uint seed, int index)
    {
        unchecked
        {
            uint h = seed ^ ((uint)index * 2654435761u);
            h ^= h >> 15; h *= 2246822519u;
            h ^= h >> 13; h *= 3266489917u;
            return h ^ (h >> 16);
        }
    }

    static float Hash01(uint seed, int index) => (Hash(seed, index) & 0xFFFFFF) / (float)0x1000000;
}
