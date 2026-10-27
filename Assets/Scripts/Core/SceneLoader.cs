using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    // ステージ開始ボタンから呼ばれる
    public void LoadMainScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("main");
    }

    // ホームに戻るボタンから呼ばれる
    public void LoadHome()
{
    Time.timeScale = 1f; // 念のため
    SceneManager.LoadScene("Home");
}
}