using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章を終えて、初めてホームに来た時の案内（1回だけ）。2026-11-15 作り直し
//   2026-12-07：「出発」に指と金の枠を出すだけ（止めない）。前は「出発」→ ステージ選択 →「選ぶ」→「挑戦」に順に指を出していた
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

    // ★ 2026-12-07 押させる 3 段（出発 → ステージを選ぶ → 挑戦）はやめた（docs/TUTORIAL_REVIEW.md §3-3）。
    //   「出発」に指と金の枠を出すだけ（止めない。押すか 6 秒で消える）。出発は次のステージの詳細へ直行する
    IEnumerator Start()
    {
        StoryUI.Ensure();
        HomeSceneManager home = FindObjectOfType<HomeSceneManager>();
        if (home == null) { Destroy(gameObject); yield break; }
        StoryProgress.SetFlag(SeenFlag);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        home.SwitchTab(HomeTab.Expedition);
        yield return new WaitForSecondsRealtime(0.4f);
        if (!HomeUI.StagesOpen)
            yield return HomeTutorial.PointOn(Text.Depart, () => HomeUI.StageButton != null ? (RectTransform)HomeUI.StageButton.transform : null,
                () => HomeUI.StagesOpen || HomeUI.StageSheetOpen, 6f);
        Destroy(gameObject);
    }

    void OnDestroy() => TutorialInputBlock.End();
}
