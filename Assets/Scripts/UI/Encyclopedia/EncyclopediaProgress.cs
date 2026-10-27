using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 図鑑の進行状況（敵との遭遇・撃破数・読んだストーリー数）
//
// StageProgressと同じく、ScriptableObjectやPrefabには書き込まず
// ここで一元管理し、SaveManagerがセーブ・ロードする。
// 敵はPrefab名（EncyclopediaDatabase.GetEnemyId）で識別する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EncyclopediaProgress
{
    private static readonly HashSet<string> encountered = new HashSet<string>();
    private static readonly Dictionary<string, int> kills = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> readStories = new Dictionary<string, int>();

    // ─── 遭遇 ───
    public static void MarkEncountered(string enemyId)
    {
        if (!string.IsNullOrEmpty(enemyId))
            encountered.Add(enemyId);
    }

    public static bool IsEncountered(string enemyId)
        => !string.IsNullOrEmpty(enemyId) && encountered.Contains(enemyId);

    // ─── 撃破数 ───
    public static void AddKill(string enemyId)
    {
        if (string.IsNullOrEmpty(enemyId)) return;
        kills[enemyId] = GetKills(enemyId) + 1;
    }

    // ★ これまでに倒した敵の合計（ホームの手配書の懸賞金に使う）
    public static int TotalKills()
    {
        GetKillLists(out _, out List<int> counts);
        int total = 0;
        foreach (int c in counts) total += c;
        return total;
    }

    public static int GetKills(string enemyId)
        => enemyId != null && kills.TryGetValue(enemyId, out int n) ? n : 0;

    // ─── 読んだストーリーの数（新着表示用） ───
    public static int GetReadStoryCount(string enemyId)
        => enemyId != null && readStories.TryGetValue(enemyId, out int n) ? n : 0;

    public static void MarkStoriesRead(string enemyId, int count)
    {
        if (string.IsNullOrEmpty(enemyId)) return;
        if (count > GetReadStoryCount(enemyId))
            readStories[enemyId] = count;
    }

    // ─── セーブ・ロード用 ───
    public static List<string> GetEncounteredList() => new List<string>(encountered);

    public static void GetKillLists(out List<string> names, out List<int> counts)
        => ToLists(kills, out names, out counts);

    public static void GetReadStoryLists(out List<string> names, out List<int> counts)
        => ToLists(readStories, out names, out counts);

    // セーブデータを取り込む（数値は大きい方を残し、進行状況が減らないようにする）
    public static void Restore(
        List<string> encounteredList,
        List<string> killNames, List<int> killCounts,
        List<string> readNames, List<int> readCounts)
    {
        if (encounteredList != null)
            foreach (string id in encounteredList)
                MarkEncountered(id);

        MergeMax(kills, killNames, killCounts);
        MergeMax(readStories, readNames, readCounts);
    }

    public static void ResetAll()
    {
        encountered.Clear();
        kills.Clear();
        readStories.Clear();
    }

    static void ToLists(Dictionary<string, int> dict,
                        out List<string> names, out List<int> counts)
    {
        names = new List<string>();
        counts = new List<int>();
        foreach (var pair in dict)
        {
            names.Add(pair.Key);
            counts.Add(pair.Value);
        }
    }

    static void MergeMax(Dictionary<string, int> dict,
                         List<string> names, List<int> counts)
    {
        if (names == null || counts == null) return;

        int n = System.Math.Min(names.Count, counts.Count);
        for (int i = 0; i < n; i++)
        {
            if (string.IsNullOrEmpty(names[i])) continue;
            if (!dict.TryGetValue(names[i], out int current) || counts[i] > current)
                dict[names[i]] = counts[i];
        }
    }
}
