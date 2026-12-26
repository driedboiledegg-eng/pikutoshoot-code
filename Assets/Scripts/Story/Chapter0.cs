using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章（封印跡・チュートリアル）の入口（docs/STORY_IMPL.md §7）
//
// 0章の大陸データは Resources/Chapter0 に置く（Resources/StageData には置かない）。
// そのため世界地図・ステージ選択・大陸の解放の順番には入らない。
//   0章は3ステージ：①軌道・奪取 ②遠近の違いとスキル ③防御（属性は2章で教える）
//   ・0章を終えていなければ、ホーム画面に来るたびに、まだクリアしていない0章のステージへ進む
//   ・最後のステージをクリアすると「0章を終えた」（StoryProgress.MarkTutorialDone）
//   ・②・③の前は、奪った物を自動で付けて進む（HomeTutorial.Prepare。2026-12-07 ホームでの装備の案内はやめた）
//   ・結果の画面の「次へ」で、ホームを通さず次のステージへ（LoadNextStage）
//   ・再入場（Q13 決定）：終えた後は入れない。9章の後にもう一度入れるようにする（S6で実装）
// 確認用：StorySettings.debugPlayChapter0 をONにすると、起動のたびに1ステージ目から順に遊べる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter0
{
    public const string ContinentResourcePath = "Chapter0/Continent_00_Data";

    static ContinentData continent;
    static bool loaded;
    static int debugNextIndex = -1;   // 確認用：このプレイ中に次に遊ぶステージ

    public static ContinentData Continent
    {
        get
        {
            if (!loaded)
            {
                continent = Resources.Load<ContinentData>(ContinentResourcePath);
                loaded = true;
            }
            return continent;
        }
    }

    public static StageData FirstStage =>
        Continent != null && Continent.stages.Count > 0 ? Continent.stages[0] : null;

    // このステージは0章のものか
    // ★ 今、0章のステージを遊んでいるか（2026-10-23：落とす物の決まりに使う）
    public static bool IsPlaying =>
        GameManager.Instance != null && Contains(GameManager.Instance.currentStageData);

    public static bool Contains(StageData stage) =>
        stage != null && Continent != null && Continent.stages.Contains(stage);

    // 次に遊ぶ0章のステージ。無ければ null（0章を終えている）
    public static StageData NextStage()
    {
        if (Continent == null || Continent.stages.Count == 0) return null;

        if (StorySettings.Instance.debugPlayChapter0)
        {
            if (debugNextIndex < 0) debugNextIndex = 0;
            return debugNextIndex < Continent.stages.Count ? Continent.stages[debugNextIndex] : null;
        }

        if (StoryProgress.TutorialDone) return null;
        foreach (StageData stage in Continent.stages)
            if (stage != null && !StageProgress.IsCleared(stage)) return stage;
        return null;
    }

    // 0章のステージをクリアした（ResultManager から）
    public static void OnStageCleared(StageData stage)
    {
        if (Continent == null) return;
        int index = Continent.stages.IndexOf(stage);
        if (index < 0) return;

        if (StorySettings.Instance.debugPlayChapter0) debugNextIndex = index + 1;
        if (index == Continent.stages.Count - 1)
        {
            StoryProgress.MarkTutorialDone();
            Debug.Log("0章を終えました");
        }
    }

    // ホーム画面の最初に呼ぶ。0章の続きがあれば、そのステージへ進む
    //   セーブの読み込み（InventoryManager.Start）を待つため、1フレーム後に判定する
    public static void EnterIfNeeded(MonoBehaviour host)
    {
        if (host == null) return;
        host.StartCoroutine(EnterNextFrame());
    }

    static IEnumerator EnterNextFrame()
    {
        yield return null;

        StageData stage = NextStage();
        if (stage == null)
        {
            HomeGuide.StartIfNeeded();              // ★ 2026-12-26 ホームを使う案内（出発・装備の付け替え・枠・新しいボタン）
            Chapter2HomeTutorial.StartIfNeeded();   // ★ 2026-10-29 2章：葉守りの短剣を手に入れた後、魔法の守りの説明（1回だけ）
            FeatureGuide.StartIfNeeded();           // ★ 2026-10-29 機能が開いた時の案内・初めて負けた時・苦戦の助け
            EngraveTutorial.StartIfNeeded();        // ★ 2026-11-01 2章：刻印の説明（FeatureGuide の後に出る）
            yield break;
        }

        LoadNextStage();
    }

    // ★ 2026-12-07 0章の次のステージへ進む（結果の画面の「次へ」／ホームに来た時）。奪った物を付けてから
    public static bool LoadNextStage()
    {
        StageData stage = NextStage();
        if (stage == null) return false;
        HomeTutorial.Prepare(stage);
        if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
        Debug.Log($"0章へ進みます：{stage.stageName}" +
                  (StorySettings.Instance.debugPlayChapter0 ? "（確認用の設定がON）" : ""));
        SceneManager.LoadScene(stage.sceneName);
        return true;
    }
}
