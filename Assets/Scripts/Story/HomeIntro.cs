using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章を終えて、初めてホームに来た時の案内（1回だけ）。2026-11-15 作り直し
//   「出発」→ ステージ選択 →「選ぶ」→「挑戦」に、順に指を出す。ヒントはボタンの名前だけ。
//   （以前の、金の枠と「奪った物は、ステージの後に手に入る…」の文はやめた）
// 見たら StoryProgress のフラグ（home_intro_seen）を立てる。確認用：StorySettings.debugPlayHomeIntro
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeIntro : MonoBehaviour
{
    public const string SeenFlag = "home_intro_seen";

    static class Text
    {
        public const string Depart = "出発";
        public const string Select = "選ぶ";
        public const string Challenge = "挑戦";
    }

    public static void StartIfNeeded()
    {
        bool force = StorySettings.Instance.debugPlayHomeIntro;
        if (!force && StoryProgress.HasFlag(SeenFlag)) return;
        if (!StoryProgress.TutorialDone && !force) return;
        if (FindObjectOfType<HomeIntro>() != null) return;
        new GameObject("HomeIntro").AddComponent<HomeIntro>();
    }

    IEnumerator Start()
    {
        StoryUI.Ensure();
        HomeSceneManager home = FindObjectOfType<HomeSceneManager>();
        if (home == null) { Destroy(gameObject); yield break; }
        TutorialInputBlock.Begin();   // 案内の間は、押してほしい所以外を押せなくする
        home.SwitchTab(HomeTab.Expedition);
        yield return null;

        // 出発 → ステージ選択
        if (!HomeUI.StagesOpen)
            yield return HomeTutorial.GuideOn(Text.Depart, () => HomeUI.StageButton != null ? (RectTransform)HomeUI.StageButton.transform : null, () => HomeUI.StagesOpen);
        yield return new WaitForSecondsRealtime(0.3f);

        // ステージを選ぶ → 詳細
        if (HomeUI.StagesOpen && !HomeUI.StageSheetOpen)
            yield return HomeTutorial.GuideOn(Text.Select, () => HomeUI.FirstStageRow, () => HomeUI.StageSheetOpen || !HomeUI.StagesOpen);

        // 挑戦（ここで見たことにする）
        StoryProgress.SetFlag(SeenFlag);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        yield return new WaitForSecondsRealtime(0.3f);
        if (HomeUI.StageSheetOpen)
            yield return HomeTutorial.GuideOn(Text.Challenge,
                () => { RectTransform r = HomeUI.ChallengeButton; return r != null && r.gameObject.activeInHierarchy ? r : null; },
                () => !HomeUI.StageSheetOpen);
        TutorialInputBlock.End();
        Destroy(gameObject);
    }

    void OnDestroy() => TutorialInputBlock.End();
}
