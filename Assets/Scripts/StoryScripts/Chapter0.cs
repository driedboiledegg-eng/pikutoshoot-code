using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章（封印跡・チュートリアル）の入口（docs/STORY_IMPL.md §7）
//
// 0章の大陸データは Resources/Chapter0 に置く（Resources/StageData には置かない）。
// そのため世界地図・ステージ選択・大陸の解放の順番には入らない。
//   ・ゲームを始めて最初にホーム画面へ来た時、0章を終えていなければ、そのまま0章のステージへ進む
//   ・0章のステージをクリアすると「0章を終えた」になる（StoryProgress.MarkTutorialDone）
//   ・クリア後にもう一度入れるかは未決（Q13）。今は初回だけ
// 確認用：StorySettings.debugPlayChapter0 をONにすると、起動のたびに0章へ進む
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter0
{
    public const string ContinentResourcePath = "Chapter0/Continent_00_Data";

    static ContinentData continent;
    static bool loaded;
    static bool bootChecked;   // このプレイ中に、起動時の判定を済ませたか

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
    public static bool Contains(StageData stage) =>
        stage != null && Continent != null && Continent.stages.Contains(stage);

    // ホーム画面の最初に呼ぶ。0章へ進むなら true（ホーム画面の処理は続けなくてよい）
    //   セーブの読み込み（InventoryManager.Start）を待つため、1フレーム後に判定する
    public static void EnterOnBootIfNeeded(MonoBehaviour host)
    {
        if (bootChecked || host == null) return;
        bootChecked = true;
        host.StartCoroutine(EnterNextFrame());
    }

    static IEnumerator EnterNextFrame()
    {
        yield return null;

        StageData stage = FirstStage;
        if (stage == null) yield break;

        bool force = StorySettings.Instance.debugPlayChapter0;
        if (StoryProgress.TutorialDone && !force) yield break;

        if (GameManager.Instance != null) GameManager.Instance.currentStageData = stage;
        Debug.Log($"0章へ進みます：{stage.stageName}{(force ? "（確認用の設定がON）" : "")}");
        SceneManager.LoadScene(stage.sceneName);
    }
}
