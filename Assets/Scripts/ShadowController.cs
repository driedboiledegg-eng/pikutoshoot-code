using UnityEngine;

// キャラクターの足元に影を表示するスクリプト
// PlayerやEnemyにアタッチして使う
public class ShadowController : MonoBehaviour
{
    [Header("=== 影の設定 ===")]
    [Tooltip("キャラの足元からのオフセット（Y軸下方向にずらす量）")]
    public float offsetY = -0.4f;

    [Tooltip("影の横幅の倍率")]
    public float scaleX = 1f;

    [Tooltip("影の縦幅の倍率")]
    public float scaleY = 1f;

    private SpriteRenderer shadowRenderer;
    private GameObject shadowObj;

    void Start()
    {
        CreateShadow();
    }

    // 影専用のGameObjectを生成する
    void CreateShadow()
    {
        shadowObj = new GameObject("Shadow_Auto");
        shadowObj.transform.SetParent(transform);
        shadowObj.transform.localPosition =
            new Vector3(0, offsetY, 0);
        shadowObj.transform.localScale =
            new Vector3(scaleX, scaleY, 1f);

        shadowRenderer =
            shadowObj.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite =
            ShadowSpriteGenerator.GetShadowSprite();

        // Sorting Layerを設定（STEP1で作成したレイヤー）
        RenderLayers.Set(shadowRenderer, "Shadow");
        shadowRenderer.sortingOrder = 0;
    }
}