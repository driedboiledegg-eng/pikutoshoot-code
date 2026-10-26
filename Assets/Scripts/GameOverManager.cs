using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    [Header("ゲームオーバーパネル")]
    public GameObject gameOverPanel;

    void Start()
    {
        // 最初はゲームオーバー画面を隠す
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    // PlayerControllerのOnDeathから呼ばれる
    public void OnGameOver()
{
    // ★ ステージクリア演出の最中は、ゲームオーバーにしない
    if (ResultManager.Instance != null &&
        ResultManager.Instance.IsClearSequenceRunning)
        return;

    // ★ ヒット音を再生する
        if (AudioManager.Instance != null)
            Sound.Play(Sound.JingleGameOver, 1f, AudioManager.Instance.gameOverSE);

    Debug.Log("ゲームオーバー画面を表示！");
    Time.timeScale = 0f;

    // ✅ 既存のゲームオーバーパネルの代わりに
    // リザルト画面を使う場合
    if (ResultManager.Instance != null)
    {
        ResultManager.Instance.ShowGameOverResult();
    }
    else
    {
        // ResultManagerがない場合は既存の処理
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }
}

    // リトライボタンから呼ばれる
    public void OnRetryButton()
    {
        // 時間を元に戻す
        Time.timeScale = 1f;

        // 現在のシーンを読み直す
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }
}