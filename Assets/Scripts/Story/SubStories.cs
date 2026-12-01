using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ サブストーリー（2026-12-01。ユニークの実績のごほうび。docs/ACHIEVEMENT_PLAN.md §3）
//   1 章に 1 つの話を 4 話に分ける。その章のユニークの実績を 1 つ受け取るごとに 1 話開く
//   （どの実績から取っても、話は 1 話目から順に開く）。
//   話の元は、その章のボスたちの持ち物（日誌・手紙・祈りの文など）。
//   文の中の [n:…] は、9 章の転換点（知覚が崩れる）までは黒塗り、その後は読める（StoryText.ItemText）。
//   9 章より前は魔物の話としても読めるように書き、人だと分かる言葉に [n:…] を付ける。
//   ★ 今の文は【仮】。ストーリーの専用チャットで書いた物を Parts に入れる（docs/SUBSTORY_CHAT_PROMPT.md）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SubStories
{
    public const int PartsPerChapter = 4;

    public class Part
    {
        public int chapter;
        public int index;       // 0〜3
        public string title;    // 話の題（持ち物の名前など）
        public string text;     // 本文（[n:…] の印つき）
    }

    // 章ごとの話の名前【仮】
    static readonly Dictionary<int, string> StoryTitles = new Dictionary<int, string>
    {
        { 1, "【仮】1章の物語" },
        { 2, "【仮】2章の物語" },
        { 3, "【仮】3章の物語" },
    };

    static readonly Part[] Parts =
    {
        P(1, 0, "【仮】門の番の日誌", "【仮】門番の持ち物。持ち主は[n:ホルスト]。\n文はストーリーの専用チャットで書く。"),
        P(1, 1, "【仮】礼拝堂の手紙", "【仮】村長と聖職者の持ち物。[n:ガレス]と[n:ルチア]。\n文はストーリーの専用チャットで書く。"),
        P(1, 2, "【仮】第3話", "【仮】文はストーリーの専用チャットで書く。"),
        P(1, 3, "【仮】笛の手引き", "【仮】半魔族の獣使いの持ち物。持ち主は[n:クルト]。\n文はストーリーの専用チャットで書く。"),
        P(2, 0, "【仮】第1話", "【仮】浅瀬の弓長の持ち物。\n文はストーリーの専用チャットで書く。"),
        P(2, 1, "【仮】第2話", "【仮】守り人の持ち物。\n文はストーリーの専用チャットで書く。"),
        P(2, 2, "【仮】第3話", "【仮】樹の巫女の持ち物。\n文はストーリーの専用チャットで書く。"),
        P(2, 3, "【仮】第4話", "【仮】エルフの王子の分身の持ち物。\n文はストーリーの専用チャットで書く。"),
        P(3, 0, "【仮】第1話", "【仮】鉱山の親方の持ち物。\n文はストーリーの専用チャットで書く。"),
        P(3, 1, "【仮】第2話", "【仮】鍛冶の名工の持ち物。\n文はストーリーの専用チャットで書く。"),
        P(3, 2, "【仮】第3話", "【仮】ドワーフの王の持ち物。\n文はストーリーの専用チャットで書く。"),
        P(3, 3, "【仮】第4話", "【仮】ドワーフの王の持ち物。\n文はストーリーの専用チャットで書く。"),
    };

    static Part P(int chapter, int index, string title, string text)
        => new Part { chapter = chapter, index = index, title = title, text = text };

    public static bool HasChapter(int chapter)
    {
        foreach (Part p in Parts) if (p.chapter == chapter) return true;
        return false;
    }

    public static string StoryTitle(int chapter)
        => StoryTitles.TryGetValue(chapter, out string t) ? t : chapter + "章の物語";

    public static Part Get(int chapter, int index)
    {
        foreach (Part p in Parts) if (p.chapter == chapter && p.index == index) return p;
        return null;
    }

    // 開いている話の数：その章のユニークの実績を受け取った数（4 まで）
    public static int Opened(int chapter)
    {
        int n = 0;
        foreach (Achievements.Def d in Achievements.All)
            if (d.kind == Achievements.Kind.Unique && d.chapter == chapter && Achievements.IsClaimed(d)) n++;
        return System.Math.Min(n, PartsPerChapter);
    }

    public static bool IsOpen(Part p) => p != null && p.index < Opened(p.chapter);

    // 紙の題：「題　第n話」
    public static string Heading(Part p) => p == null ? "" : $"{p.title}　第{p.index + 1}話";

    // 読む（黒塗りは知覚の状態で変わる）。読んだ印を付ける
    public static void Open(Part p, System.Action onClosed = null)
    {
        if (p == null) { onClosed?.Invoke(); return; }
        StoryProgress.SetFlag(ReadFlag(p));
        InfoPanel.Open(Heading(p), Body(p.text), onClosed);
    }

    // 本文：知覚が崩れた後は全部読める。その前は [n:…] を黒い帯にする（文字は透明にして読めないように）。[e:…] はそのまま
    static string Body(string marked)
    {
        if (string.IsNullOrEmpty(marked)) return "";
        if (StoryProgress.IsBroken) return StoryText.Strip(marked);
        string black = "#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(StorySettings.Instance.blackoutColor);
        var sb = new System.Text.StringBuilder();
        int i = 0;
        while (i < marked.Length)
        {
            if (marked[i] == '[' && i + 2 < marked.Length && marked[i + 2] == ':' && (marked[i + 1] == 'n' || marked[i + 1] == 'e'))
            {
                int close = marked.IndexOf(']', i + 3);
                if (close > 0)
                {
                    string word = marked.Substring(i + 3, close - i - 3);
                    if (marked[i + 1] == 'n') sb.Append("<mark=").Append(black).Append("><alpha=#00>").Append(word).Append("<alpha=#FF></mark>");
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

    public static bool IsRead(Part p) => p != null && StoryProgress.HasFlag(ReadFlag(p));
    static string ReadFlag(Part p) => $"substory_read_c{p.chapter}_{p.index}";
}
