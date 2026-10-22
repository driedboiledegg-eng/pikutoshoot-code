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

        // 念のためTimeScaleを1にする
        Time.timeScale = 1f;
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

    // ポーズする
    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f; // ゲームを止める

        if (pausePanel != null)
        {
            pausePanel.SetActive(true);
            PaperSkin.Apply(pausePanel);   // ★ 古い紙の見た目（2026-10-22）
        }

        Debug.Log("ポーズ！");
    }

    // 再開する
    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f; // ゲームを再開

        if (pausePanel != null)
            pausePanel.SetActive(false);

        Debug.Log("再開！");
    }

    // シーンが終わる時にTimeScaleを戻す（安全対策）
    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}