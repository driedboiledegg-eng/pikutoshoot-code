// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 結果の画面からホームへ戻る時の行き先（2026-11-19。docs/ADVICE_SESSION_FEEDBACK.md §6）
//   負けた画面の「装備」→ ホームのビルドの画面を直に開く（そこから「もう一度」で同じステージへ）。
//   「強化」→ 強化のタブ。勝った画面の「次へ」→ 次のステージの詳細【仮】。
//   ResultManager が入れて、HomeSceneManager.Start が 1 回だけ取り出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ResultReturn
{
    public enum Kind { None, Build, Strengthen, StageDetail }

    static Kind pending = Kind.None;
    static StageData stage;

    public static void Set(Kind kind, StageData target)
    {
        pending = kind;
        stage = target;
    }

    public static bool Take(out Kind kind, out StageData target)
    {
        kind = pending;
        target = stage;
        pending = Kind.None;
        stage = null;
        return kind != Kind.None;
    }
}
