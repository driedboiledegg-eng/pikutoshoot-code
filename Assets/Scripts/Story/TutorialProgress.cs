using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアルの進行状況
//
// 「どのチュートリアルを見終えたか」をIDで覚えておく。
// StageProgress・EncyclopediaProgressと同じく、
// ここで一元管理してSaveManagerがセーブ・ロードする。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class TutorialProgress
{
    private static readonly HashSet<string> completed = new HashSet<string>();

    public static bool IsCompleted(string id)
        => !string.IsNullOrEmpty(id) && completed.Contains(id);

    public static void MarkCompleted(string id)
    {
        if (!string.IsNullOrEmpty(id))
            completed.Add(id);
    }

    public static List<string> GetCompletedList() => new List<string>(completed);

    public static void Restore(List<string> list)
    {
        if (list == null) return;
        foreach (string id in list)
            MarkCompleted(id);
    }

    public static void ResetAll() => completed.Clear();
}
