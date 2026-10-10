using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EnemyInfoUI : MonoBehaviour
{
    [Header("=== UI要素 ===")]
    public Image enemyIcon;
    public TextMeshProUGUI enemyNameText;
    public TextMeshProUGUI enemyCountText;

    public void Setup(EnemyAppearInfo info)
    {
        // 解放済みかどうかで表示を変える
        if (info.isUnlocked)
        {
            // 解放済み：名前とアイコンを表示
            if (enemyNameText != null)
                enemyNameText.text = info.enemyName;

            if (enemyIcon != null && info.enemyIcon != null)
                enemyIcon.sprite = info.enemyIcon;
        }
        else
        {
            // 未解放：「???」で表示
            if (enemyNameText != null)
                enemyNameText.text = "???";

            if (enemyIcon != null)
                enemyIcon.color = Color.black; // アイコンを黒く
        }

        // 出現数（未解放でも表示するか？→今は非表示）
        if (enemyCountText != null)
            enemyCountText.text = info.isUnlocked
                ? $"×{info.count}" : "???";
    }
}