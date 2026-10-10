using UnityEngine;

// 画面全体に奥行きオーバーレイを表示するスクリプト
// mainシーンの空オブジェクトにアタッチする
public class DepthOverlayController : MonoBehaviour
{
    [Header("=== Sorting設定 ===")]
    [Tooltip("敵やプレイヤーより手前、UIより奥に表示")]
    public string sortingLayerName = "Effect";
    public int sortingOrder = 10;

    void Start()
    {
        CreateOverlay();
    }

    void CreateOverlay()
    {
        GameObject overlayObj =
            new GameObject("DepthOverlay_Auto");
        overlayObj.transform.SetParent(transform);
        overlayObj.transform.localPosition =
            new Vector3(0, 0, 0);

        SpriteRenderer sr =
            overlayObj.AddComponent<SpriteRenderer>();
        sr.sprite = DepthOverlayGenerator.GetOverlaySprite();
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = sortingOrder;

        // ★ 大きさは毎フレーム FollowCamera が合わせる。
        //   以前はここで一度だけ計算していたため、
        //   武器の公転でカメラが引くと膜が足りなくなり、
        //   画面の端に膜の外側が見えていた。
        overlayObj.AddComponent<FollowCamera>();
    }
}

// カメラに追従し、大きさもカメラに合わせる
//
// 自動ズームで Orthographic Size が変わるので、
// 位置だけでなく大きさも毎フレーム合わせ直す。
public class FollowCamera : MonoBehaviour
{
    private Camera mainCam;
    private Vector2 spriteSize = new Vector2(0.04f, 2.56f);

    void Start()
    {
        mainCam = Camera.main;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
            spriteSize = sr.sprite.bounds.size;
    }

    void LateUpdate()
    {
        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null) return;
        }

        transform.position = new Vector3(
            mainCam.transform.position.x,
            mainCam.transform.position.y,
            transform.position.z);

        if (!mainCam.orthographic) return;
        if (spriteSize.x <= 0.0001f || spriteSize.y <= 0.0001f) return;

        float camHeight = mainCam.orthographicSize * 2f;
        float camWidth = camHeight * mainCam.aspect;

        // 画面を確実に覆うように少し余裕を持たせる
        transform.localScale = new Vector3(
            (camWidth / spriteSize.x) * 1.1f,
            (camHeight / spriteSize.y) * 1.1f,
            1f);
    }
}