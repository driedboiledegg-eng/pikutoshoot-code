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

    // ★ 枠の絵を、生成AIの部品に差し替える（2026-10-22）
    void Start()
    {
        BattleHUDArt.Apply(this);
    }

    void Update()
    {
        if (player == null) return;

        // HPバー更新
        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = player.HPRatio;

            // 枠（木と真鍮）に合う、少し落ち着いた色
            if (player.HPRatio > 0.5f)
                hpBarFill.color = new Color(0.36f, 0.78f, 0.3f);
            else if (player.HPRatio > 0.25f)
                hpBarFill.color = new Color(0.95f, 0.75f, 0.2f);
            else
                hpBarFill.color = new Color(0.85f, 0.2f, 0.15f);
        }

        // MPバー更新
        if (mpBarFill != null)
        {
            mpBarFill.fillAmount = player.MPRatio;
            mpBarFill.color = new Color(0.3f, 0.5f, 1f);
        }
    }
}