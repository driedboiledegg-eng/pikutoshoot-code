using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ステージの進行状況（解放済み・クリア済み）を管理するクラス
//
// 【なぜStageDataに直接書き込まないのか】
// 以前はResultManagerがStageData（ScriptableObject）の
// isUnlocked / isClearedを直接書き換えていたが、
// ScriptableObjectはアセットファイルそのものなので、
// Unity Editorでは実行中の変更が
//   ・アセットファイルに書き込まれて残ってしまう
//     （セーブデータを消してもチェックが入ったまま）
//   ・逆にPlay終了時に破棄されて巻き戻る
//     （クリアしたはずのステージがロックに戻る）
// といった具合に、タイミング次第で挙動が変わってしまっていた。
//
// そこで進行状況はこのクラスで一元管理し、
// StageDataのisUnlockedは「最初から解放されているか」という
// 初期値の指定だけに使う（実行中に書き換えない）。
// 保存・復元はSaveManagerがこのクラスを介して行う。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class StageProgress
{
    private static readonly HashSet<string> clearedStages = new HashSet<string>();
    private static readonly HashSet<string> unlockedStages = new HashSet<string>();

    public static bool IsCleared(StageData stage)
    {
        if (stage == null) return false;
        return clearedStages.Contains(stage.stageName);
    }

    public static bool IsUnlocked(StageData stage)
    {
        if (stage == null) return false;

        // ★ アセット側でisUnlocked=trueにしてあるステージ（最初のステージ）は
        //   セーブデータが無くても最初から挑戦できる
        return stage.isUnlocked || unlockedStages.Contains(stage.stageName);
    }

    public static void MarkCleared(StageData stage)
    {
        if (stage == null) return;
        clearedStages.Add(stage.stageName);
    }

    public static void MarkUnlocked(StageData stage)
    {
        if (stage == null) return;
        unlockedStages.Add(stage.stageName);
    }

    // ─── セーブ・ロード用 ───────────────────────

    public static List<string> GetClearedNames()
        => new List<string>(clearedStages);

    public static List<string> GetUnlockedNames()
        => new List<string>(unlockedStages);

    // セーブデータの内容を取り込む
    // ★ 消してから入れ直すのではなく追加していくことで、
    //   復元のタイミングがズレても進行状況が失われないようにする
    public static void Restore(
        List<string> cleared, List<string> unlocked)
    {
        if (cleared != null)
            foreach (string name in cleared)
                if (!string.IsNullOrEmpty(name))
                    clearedStages.Add(name);

        if (unlocked != null)
            foreach (string name in unlocked)
                if (!string.IsNullOrEmpty(name))
                    unlockedStages.Add(name);
    }

    // セーブデータ削除時など、完全に最初の状態へ戻す
    public static void ResetAll()
    {
        clearedStages.Clear();
        unlockedStages.Clear();
    }
}
