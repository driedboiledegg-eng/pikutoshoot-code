// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 結果の画面からホームへ戻る時の行き先（2026-11-19。docs/ADVICE_SESSION_FEEDBACK.md §6）
//   負けた画面の「装備」→ ホームのビルドの画面を直に開く（そこから「もう一度」で同じステージへ）。
//   「強化」→ 強化のタブ。勝った画面の「次へ」→ 次のステージの詳細【仮】。
//   ResultManager が入れて、HomeSceneManager.Start が 1 回だけ取り出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ResultReturn
{
    public enum Kind { None, Build, Strengthen, StageDetail, SlotLevel }   // ★ 2026-12-15 SlotLevel：負けた画面の「強くなるには」→ 装備の画面で枠のレベルアップを開く

    static Kind pending = Kind.None;
    static StageData stage;

    public static void Set(Kind kind, StageData target)
    {
        pending = kind;
        stage = target;
    }

    // ★ 2026-12-07 装備の画面で選んでおく物（WeaponData・SkillData・AccessoryData）と、下のボタンの字（無ければ「もう一度」）
    static object pick; static string goLabel;
    public static void SetPick(object data, string label) { pick = data; goLabel = label; }
    public static object TakePick(out string label) { object p = pick; label = goLabel; pick = null; goLabel = null; return p; }

    public static bool Take(out Kind kind, out StageData target)
    {
        kind = pending;
        target = stage;
        pending = Kind.None;
        stage = null;
        return kind != Kind.None;
    }
}
