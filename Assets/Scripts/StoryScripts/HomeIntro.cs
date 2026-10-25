using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章を終えて、初めてホームに来た時の案内（1回だけ）
//
//   ① 「そうびを変える」ボタンを金色の枠で囲み「奪った物は、ステージの後に手に入る。ここから装備を変える」（タップで次へ）
//      （下のクイック装備の欄は、お気に入りと装備中の物だけなので、手に入れた物は装備画面から）
//   ② 出発ボタンに「出発」 → ステージ選択が開く
//   ③ 世界地図ボタンを囲み「世界地図で、向かう大陸を選ぶ」（タップで次へ）
//   ④ 最初のステージに「選ぶ」 → 詳細が開く
//   ⑤ 挑戦ボタンに「挑戦」
// 説明だけの場面（①③）は、画面を少し暗くして他のボタンを押せないようにし、タップで次へ進む。
// 見たら StoryProgress のフラグ（home_intro_seen）を立てる。確認用：StorySettings.debugPlayHomeIntro
// 文言は下の Text（【仮】）。文字の背景は、後で専用の素材に差し替える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeIntro : MonoBehaviour
{
    public const string SeenFlag = "home_intro_seen";

    static class Text
    {
        public const string EquipGuide = "奪った物は、ステージの後に手に入る。\nここから装備を変える";
        public const string MapGuide = "世界地図で、向かう大陸を選ぶ";
        public const string StageGuide = "向かう場所を選ぶ";
        public const string TapToNext = "タップで次へ";
        public const string Depart = "出発";
        public const string Select = "選ぶ";
        public const string Challenge = "挑戦";
    }

    GameObject blocker;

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
        if (home == null) yield break;
        TutorialInputBlock.Begin();   // ★ 2026-10-25：案内の間は、押してほしい所以外を押せなくする
        home.SwitchTab(HomeTab.Expedition);
        yield return null;

        // ① 装備：手に入れた物は「そうびを変える」から（クイック装備の欄には、お気に入りと装備中の物しか出ない）
        HomeExpeditionView view = FindObjectOfType<HomeExpeditionView>();
        Button change = view != null ? view.ChangeEquipButton : null;
        yield return InfoStep(Text.EquipGuide, change != null ? (RectTransform)change.transform : null);

        // ② 出発 → ステージ選択
        Button depart = view != null ? view.DepartButton : null;
        if (depart != null && (home.stageSelectPanel == null || !home.stageSelectPanel.activeInHierarchy))
        {
            TutorialInputBlock.Allow((RectTransform)depart.transform);
            HintHandle hint = StoryUI.ShowHintOnUI(Text.Depart, (RectTransform)depart.transform);
            UIHighlight frame = UIHighlight.On((RectTransform)depart.transform);
            while (home.stageSelectPanel != null && !home.stageSelectPanel.activeInHierarchy) yield return null;
            hint.Dismiss();
            if (frame != null) frame.Off();
            TutorialInputBlock.Begin();
            yield return new WaitForSecondsRealtime(0.4f);
        }

        // ③ 世界地図の案内は、1章の魔物使いを倒した後に初めて地図を開いた時へ移した（WorldMapTutorial、2026-10-25）

        // ④ ステージを選ぶ → 詳細
        StageSelectManager select = FindObjectOfType<StageSelectManager>();
        StageCardUI card = FindFirstStageCard();
        if (select != null && card != null && select.stageDetailPanel != null && !select.stageDetailPanel.activeInHierarchy)
        {
            GameObject guide = StoryUI.ShowGuide(Text.StageGuide);
            TutorialInputBlock.Allow((RectTransform)card.transform);
            HintHandle hint = StoryUI.ShowHintOnUI(Text.Select, (RectTransform)card.transform);
            UIHighlight frame = UIHighlight.On((RectTransform)card.transform);
            while (!select.stageDetailPanel.activeInHierarchy) yield return null;
            hint.Dismiss();
            StoryUI.HideGuide(guide);
            if (frame != null) frame.Off();
            TutorialInputBlock.Begin();
            yield return new WaitForSecondsRealtime(0.3f);
        }

        // ⑤ 挑戦（ここで見たことにする）
        StoryProgress.SetFlag(SeenFlag);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        // ★ 2026-10-23：詳細の画面の「挑戦する」ボタン（名前で探す）。以前は別のボタン（閉じる×）を指していた
        yield return new WaitForSecondsRealtime(0.4f);   // 裏返って広がり切るのを待つ
        Transform challengeT = select != null && select.stageDetailPanel != null ? select.stageDetailPanel.transform.Find("ChallengeButton") : null;
        if (challengeT == null && select != null && select.challengeButton != null) challengeT = select.challengeButton.transform;
        if (challengeT != null && challengeT.gameObject.activeInHierarchy)
        {
            RectTransform challenge = (RectTransform)challengeT;
            TutorialInputBlock.Allow(challenge);
            TutorialPointer pointer = TutorialPointer.OnUI(challenge, TutorialPointer.Mode.Tap);
            HintHandle hint = StoryUI.ShowHintOnUI(Text.Challenge, challenge, avoidPointer: true);
            UIHighlight frame = UIHighlight.On(challenge);
            // 詳細を閉じたり、挑戦したりしたら消す
            while (select != null && select.stageDetailPanel != null && select.stageDetailPanel.activeInHierarchy) yield return null;
            hint.Dismiss();
            if (frame != null) frame.Off();
            pointer.Off();
        }
        TutorialInputBlock.End();
        Destroy(gameObject);
    }

    // 説明だけの場面：対象を金色の枠で囲み、案内文を出す。画面を少し暗くして他を押せないようにし、タップで次へ
    IEnumerator InfoStep(string text, RectTransform target)
    {
        ShowBlocker(true);
        UIHighlight frame = target != null ? UIHighlight.On(target) : null;
        GameObject guide = StoryUI.ShowGuide(text + "\n<size=70%>" + Text.TapToNext + "</size>");
        // ★ 案内が出た後に押し直したタップでだけ次へ（出る前から押していた指を離しただけで進まないように）
        yield return new WaitForSecondsRealtime(0.5f);
        bool pressedAfterShown = false;
        while (true)
        {
            if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)) pressedAfterShown = true;
            if (pressedAfterShown && (Input.GetMouseButtonUp(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended))) break;
            yield return null;
        }
        StoryUI.HideGuide(guide);
        if (frame != null) frame.Off();
        ShowBlocker(false);
        yield return new WaitForSecondsRealtime(0.2f);
    }

    // 画面全体を覆う、押せない膜（ホームのボタンより上、案内の文字より下）
    void ShowBlocker(bool on)
    {
        if (on && blocker == null)
        {
            blocker = new GameObject("HomeIntroBlocker");
            Canvas canvas = blocker.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 399;   // StoryUI（400）の一つ下
            blocker.AddComponent<GraphicRaycaster>();
            Image dim = UITheme.NewPanel(blocker.transform, new Color(0f, 0f, 0f, 0.35f), "Dim", true);
            dim.sprite = null;
            dim.type = Image.Type.Simple;
            UITheme.Stretch(dim.rectTransform);
        }
        if (blocker != null) blocker.SetActive(on);
    }

    void OnDestroy()
    {
        if (blocker != null) Destroy(blocker);
        TutorialInputBlock.End();
    }

    // 最初に挑むステージ：解放済みで、まだクリアしていない最初のステージ（無ければ表示中の最初の1つ）
    //   ★ 地図の上の点（マーカー）も同じ StageCardUI なので、名前や絵のある「一覧のカード」だけを選ぶ
    static StageCardUI FindFirstStageCard()
    {
        StageCardUI fallback = null;
        foreach (StageCardUI c in FindObjectsOfType<StageCardUI>())
        {
            if (c.Stage == null || !c.gameObject.activeInHierarchy) continue;
            if (c.stageNameText == null && c.stageImage == null) continue;   // 地図の上の点
            if (fallback == null) fallback = c;
            if (StageProgress.IsUnlocked(c.Stage) && !StageProgress.IsCleared(c.Stage)) return c;
        }
        return fallback;
    }
}
