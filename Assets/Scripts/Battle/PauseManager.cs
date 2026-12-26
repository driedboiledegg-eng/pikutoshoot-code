using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance;

    [Header("=== ポーズパネル ===")]
    public GameObject pausePanel;   // ポーズ中に表示するパネル

    [Header("=== ボタン ===")]
    public Button pauseButton;      // ポーズボタン（戦闘画面）
    public Button resumeButton;     // 再開ボタン（ポーズパネル）
    public Button homeButton;       // ホームに戻るボタン

    // 現在ポーズ中かどうか
    public bool IsPaused { get; private set; } = false;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        // 最初はポーズパネルを非表示
        if (pausePanel != null)
            pausePanel.SetActive(false);

        // ★ 2026-10-28：0章（チュートリアル）の間は、ポーズボタンを出さない
        // ★ 2026-11-18：スキップできる間（0章をまだ終えていない）は出す。ポーズの画面に「チュートリアルをスキップ」がある
        if (pauseButton != null && StoryProgress.IsTutorialStage && !TutorialSkip.Available)
            pauseButton.gameObject.SetActive(false);

        // ★ 2026-11-27：ポーズのボタンはコードの板と「‖」の印（昔の絵を使わない）
        if (pauseButton != null)
        {
            Image pi = pauseButton.GetComponent<Image>();
            if (pi != null) { pi.gameObject.AddComponent<PaperSkinned>(); pi.sprite = BattleSkin.Pill(21); pi.type = Image.Type.Simple; pi.color = Color.white; }
            foreach (Transform c in pauseButton.transform) c.gameObject.SetActive(false);
            Image glyph = UIArt.Icon(pauseButton.transform, PixIcons.Get("pause"), "Glyph");
            glyph.color = BattleSkin.Text;
            HomeKit.Center(glyph.rectTransform, 48f, 48f);
            ButtonPress.Add(pauseButton.gameObject);
            HitPad.Add((RectTransform)pauseButton.transform, 30f, 30f, 14f, 14f);   // ★ 2026-12-07 押せる所を左下へ広げる（右上の角なので外側は画面の外）
        }

        // ★ 2026-10-26：戦闘の速さ（倍速）で始める
        GameSpeed.InBattle = true;
        Time.timeScale = GameSpeed.Normal;
    }

    // ポーズボタンが押された時
    public void OnPauseButton()
    {
        Pause();
    }

    // 再開ボタンが押された時
    public void OnResumeButton()
    {
        Resume();
    }

    // ホームボタンが押された時
    public void OnHomeButton()
    {
        // TimeScaleを必ず戻してからシーン移動
        Time.timeScale = 1f;
        IsPaused = false;

        SceneLoader sceneLoader =
            FindObjectOfType<SceneLoader>();
        if (sceneLoader != null)
            sceneLoader.LoadHome();
        else
            UnityEngine.SceneManagement.SceneManager
                .LoadScene("Home");
    }

    // ★ 2026-12-07 やり直す：同じステージを最初から（途中で奪った物は、ホームへ戻る時と同じで持ち帰らない）
    public void OnRetryButton()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    // ポーズする
    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f; // ゲームを止める

        if (pausePanel != null)
        {
            EnsureBackdrop();
            if (backdrop != null) backdrop.SetActive(true);
            pausePanel.SetActive(true);
            BuildMenu();
            if (menu != null) UiFx.Pop(menu.transform, 0.92f, 0.14f);
        }

        Debug.Log("ポーズ！");
    }

    // 再開する
    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = GameSpeed.Normal; // ゲームを再開（倍速なら倍速で）
        SlowMotion.Reapply();              // ★ 2026-11-18 続いているスロー（0章の説明など）を掛け直す

        if (pausePanel != null)
            pausePanel.SetActive(false);
        if (backdrop != null) backdrop.SetActive(false);

        Debug.Log("再開！");
    }

    // ★ 2026-11-27：ポーズの紙はコードで作る。上から「再開」（いちばん目立つ色）→「設定」「遊び方」→「やり直す」（2026-12-07）→「ホームへ戻る」。
    //   0章の間は「設定」の所に「チュートリアルをスキップ」（スキップできる間だけ）
    GameObject menu;
    void BuildMenu()
    {
        if (menu != null || pausePanel == null) return;
        foreach (Transform c in pausePanel.transform) c.gameObject.SetActive(false);   // シーンに残った昔の部品は出さない
        Image old = pausePanel.GetComponent<Image>();
        if (old != null) { old.sprite = null; old.color = new Color(0f, 0f, 0f, 0f); old.raycastTarget = false; }
        RectTransform pr = (RectTransform)pausePanel.transform;
        UITheme.Stretch(pr);

        Image card = HomeKit.Plate(pr, Pix.Shape.Frame, UITheme.Panel, "PauseMenu", true);
        HomeKit.Center(card.rectTransform, 720f, 760f);
        TextMeshProUGUI title = HomeKit.Text(card.transform, "PAUSE", 52f, UITheme.SubText, TextAlignmentOptions.Center, "TitleText", true);
        HomeKit.Top(title.rectTransform, 40f, 70f, 24f, 24f);

        Button resume = HomeKit.Button(card.transform, "再開", HomeKit.Btn.Primary, Resume, 50f, "ResumeButton");
        HomeKit.Top((RectTransform)resume.transform, 150f, 160f, 48f, 48f);

        bool tutorial = StoryProgress.IsTutorialStage;
        // ★ 2026-12-07 遊び方（長押し・溜め撃ち・スキル・奪取の動き。HowToPlayView）
        Button howTo = HomeKit.Button(card.transform, "遊び方", HomeKit.Btn.Normal, () => HowToPlayView.Open(pausePanel.transform.parent), 40f, "HowToPlayButton");
        if (!tutorial)
        {
            // ★ 2026-12-07 「設定」「遊び方」を 1 段に並べ、空いた段に「やり直す」（同じステージを最初から。ホーム → 出発 → 挑戦 の 3 回が 1 回になる）
            Button settings = HomeKit.Button(card.transform, "設定", HomeKit.Btn.Normal, SettingsPanel.Open, 40f, "SettingsButton");
            HomeKit.Top((RectTransform)settings.transform, 340f, 110f, 48f, 368f);
            HomeKit.Top((RectTransform)howTo.transform, 340f, 110f, 368f, 48f);
            Button retry = HomeKit.Button(card.transform, "やり直す", HomeKit.Btn.Normal, OnRetryButton, 40f, "RetryButton");
            HomeKit.Top((RectTransform)retry.transform, 470f, 110f, 48f, 48f);
        }
        else
        {
            if (TutorialSkip.Available)
            {
                Button skip = HomeKit.Button(card.transform, TutorialSkip.ButtonLabel, HomeKit.Btn.Normal, TutorialSkip.Confirm, 34f, "TutorialSkipButton");
                HomeKit.Top((RectTransform)skip.transform, 340f, 110f, 48f, 48f);
            }
            HomeKit.Top((RectTransform)howTo.transform, 470f, 110f, 48f, 48f);
        }

        Button home = HomeKit.Button(card.transform, "ホームへ戻る", HomeKit.Btn.Ghost, OnHomeButton, 34f, "HomeButton");
        HomeKit.Top((RectTransform)home.transform, 610f, 100f, 48f, 48f);
        menu = card.gameObject;
    }

    // ★ 2026-11-02 ポーズ画面の外（透明な全画面）を押すと再開する。パネルのすぐ後ろに置くので、パネルの中の押し物が先に受ける
    GameObject backdrop;
    void EnsureBackdrop()
    {
        if (backdrop != null || pausePanel == null || pausePanel.transform.parent == null) return;
        RectTransform rt = UITheme.NewRect("PauseBackdrop", pausePanel.transform.parent);
        rt.SetSiblingIndex(pausePanel.transform.GetSiblingIndex());
        UITheme.Stretch(rt);
        UnityEngine.UI.Image img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        img.color = new Color(0.02f, 0.03f, 0.07f, 0.6f);   // ★ 2026-11-27 後ろを暗くして、紙へ目を集める
        img.raycastTarget = true;
        Button b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => { if (IsPaused) Resume(); });
        backdrop = rt.gameObject;
    }

    // シーンが終わる時にTimeScaleを戻す（安全対策）
    void OnDestroy()
    {
        GameSpeed.InBattle = false;
        Time.timeScale = 1f;
    }
}