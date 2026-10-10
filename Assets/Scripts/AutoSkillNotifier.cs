using UnityEngine;
using TMPro;
using System.Collections;

public class AutoSkillNotifier : MonoBehaviour
{
    // シングルトン（どこからでも呼べる）
    public static AutoSkillNotifier Instance;

    [Header("通知テキスト")]
    public TextMeshProUGUI notifyText;

    [Tooltip("テキストの表示時間（秒）")]
    public float displayDuration = 2f;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        if (notifyText != null)
            notifyText.gameObject.SetActive(false);
    }

    // 外から呼ぶ関数
    //
    // ★ 表示はSkillBannerUIに任せる。
    //   昔の素っ気ない文字表示は使わない（二重に出てしまうため）。
    public void Show(string message)
    {
        SkillBannerUI.ShowMessage(message);
    }
}
