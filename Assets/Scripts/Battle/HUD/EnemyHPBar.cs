using UnityEngine;
using UnityEngine.UI;

public class EnemyHPBar : MonoBehaviour
{
    [Header("=== HPバーのUI ===")]
    public Image hpBarFill;      // HPバーの中身（赤）
    public Image hpBarBackground; // HPバーの背景（黒）

    [Header("=== 設定 ===")]
    public float hideDelay = 3f; // ダメージ後に非表示になるまでの秒数

    private float hideTimer = 0f;
    private bool isVisible  = false;
    private EnemyController owner;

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

        // ★ 2026-12-26 敵の HP は赤（自分は緑）。減るほど暗い赤へ
        hpBarFill.color = Color.Lerp(new Color(0.6f, 0.13f, 0.14f), new Color(0.84f, 0.27f, 0.2f), ratio);

        // 表示してタイマーをリセット。上の板に出ているボスは、板だけで見せる
        if (owner == null) owner = GetComponentInParent<EnemyController>();
        SetVisible(!BossHealthHUD.IsShowing(owner));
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