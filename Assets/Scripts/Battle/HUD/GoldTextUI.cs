using UnityEngine;
using TMPro;

public class GoldTextUI : MonoBehaviour
{
    [Header("=== 通貨テキスト ===")]
    public TextMeshProUGUI goldText;       // ゴールド表示
    public TextMeshProUGUI skillPointText; // かけら表示
    public TextMeshProUGUI deathCoinText;  // 死神コイン表示

    void Update()
    {
        if (GameManager.Instance == null) return;

        // ゴールド
        if (goldText != null)
            goldText.text = FormatNumber(GameManager.Instance.gold);

        // かけら
        if (skillPointText != null)
            skillPointText.text = FormatNumber(GameManager.Instance.skillPoints);

        // 死神コイン
        if (deathCoinText != null)
            deathCoinText.text = FormatNumber(GameManager.Instance.deathCoins);
    }

    // 数字を見やすく変換する
    // 例：1100 → 1.1k、2100000 → 2.1M
    string FormatNumber(int num)
    {
        if (num >= 1000000)
            return $"{num / 1000000f:F1}M";
        if (num >= 1000)
            return $"{num / 1000f:F1}k";
        return num.ToString();
    }
}