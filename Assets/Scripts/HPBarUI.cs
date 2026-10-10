using UnityEngine;
using UnityEngine.UI;

public class HPBarUI : MonoBehaviour
{
    [Header("HPバーの画像")]
    public Image hpBarFill;

    [Header("MPバーの画像")]
    public Image mpBarFill;

    [Header("プレイヤー")]
    public PlayerController player;

    void Update()
    {
        if (player == null) return;

        // HPバー更新
        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = player.HPRatio;

            if (player.HPRatio > 0.5f)
                hpBarFill.color = Color.green;
            else if (player.HPRatio > 0.25f)
                hpBarFill.color = Color.yellow;
            else
                hpBarFill.color = Color.red;
        }

        // MPバー更新
        if (mpBarFill != null)
        {
            mpBarFill.fillAmount = player.MPRatio;
            mpBarFill.color = new Color(0.2f, 0.4f, 1f);
        }
    }
}