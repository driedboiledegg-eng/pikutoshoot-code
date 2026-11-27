using UnityEngine;
using TMPro;

public class GoldTextUI : MonoBehaviour
{
    [Header("=== 通貨テキスト ===")]
    public TextMeshProUGUI goldText;       // ゴールド表示
    public TextMeshProUGUI skillPointText; // かけら表示
    public TextMeshProUGUI deathCoinText;  // 死神コイン表示

    // ★ 2026-11-27 拠点の持ち帰りの演出（HomeHaulShow）：まだ見せていない分。引いて出す（コインが飛んで来るたびに減る）
    public static int HiddenGold, HiddenMedals;

    void Update()
    {
        if (GameManager.Instance == null) return;

        // ゴールド
        if (goldText != null)
            goldText.text = Format(Mathf.Max(0, GameManager.Instance.gold - HiddenGold));

        // かけら
        if (skillPointText != null)
            skillPointText.text = Format(GameManager.Instance.skillPoints);

        // 死神コイン
        if (deathCoinText != null)
            deathCoinText.text = Format(Mathf.Max(0, GameManager.Instance.deathCoins - HiddenMedals));
    }

    // 数字を見やすく変換する
    // 例：1100 → 1.1k、2100000 → 2.1M
    public static string Format(int num)
    {
        if (num >= 1000000)
            return $"{num / 1000000f:F1}M";
        if (num >= 1000)
            return $"{num / 1000f:F1}k";
        return num.ToString();
    }
}