using UnityEngine;
using UnityEngine.UI;

public class EnemyHPBar : MonoBehaviour
{
    [Header("=== HPバーのUI ===")]
    public Image hpBarFill;      // HPバーの中身（緑→赤）
    public Image hpBarBackground; // HPバーの背景（黒）

    [Header("=== 色設定 ===")]
    public Color highHPColor    = Color.green;              // HP多い：緑
    public Color middleHPColor  = Color.yellow;             // HP中：黄
    public Color lowHPColor     = Color.red;                // HP少ない：赤

    [Header("=== 設定 ===")]
    public float hideDelay = 3f; // ダメージ後に非表示になるまでの秒数

    private float hideTimer = 0f;
    private bool isVisible  = false;

    // ★ 2026-10-28：HPバーにタップの当たり判定を持たせない。
    //   バーは敵の上の UI（ワールドの Canvas）なので、当たり判定があると「UI の上を押した」扱いになり、
    //   敵をタップしても詳細が開かない・長押しが効かないことがあった
    void Awake()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform root = canvas != null && canvas.renderMode == RenderMode.WorldSpace ? canvas.transform : transform;
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        if (root == (canvas != null ? canvas.transform : null))
            foreach (GraphicRaycaster r in root.GetComponentsInChildren<GraphicRaycaster>(true)) r.enabled = false;
    }

    void Start()
    {
        // 最初は非表示
        SetVisible(false);
    }

    void Update()
    {
        if (!isVisible) return;

        // 一定時間後に非表示
        hideTimer += Time.deltaTime;
        if (hideTimer >= hideDelay)
            SetVisible(false);

        // HPバーは常にカメラの方向を向く（回転しない）
        transform.rotation = Quaternion.identity;
    }

    // HPバーを更新する（EnemyControllerから呼ぶ）
    public void UpdateHP(float current, float max)
    {
        if (hpBarFill == null) return;

        float ratio = Mathf.Clamp01(current / max);

        // バーの幅を変える
        hpBarFill.fillAmount = ratio;

        // HPに応じて色を変える
        if (ratio > 0.5f)
            hpBarFill.color = Color.Lerp(
                middleHPColor, highHPColor,
                (ratio - 0.5f) * 2f);
        else
            hpBarFill.color = Color.Lerp(
                lowHPColor, middleHPColor,
                ratio * 2f);

        // 表示してタイマーをリセット
        SetVisible(true);
        hideTimer = 0f;
    }

    // 表示/非表示を切り替える
    public void SetVisible(bool visible)
    {
        isVisible = visible;
        if (hpBarBackground != null)
            hpBarBackground.gameObject.SetActive(visible);
    }
}