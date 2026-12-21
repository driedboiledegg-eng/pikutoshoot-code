using UnityEngine;

// ★ 背景の幕（2026-12-01。BackgroundCalm）：カメラに映る範囲をいつも覆う、薄い暗い板。
//   地面のタイル・床の置物の上、地割れ・目印・飾り・敵の下（MidBackground の 21）
public class BackgroundVeil : MonoBehaviour
{
    SpriteRenderer sr;
    Camera cam;
    Color baseColor;
    float boss;

    public void Init(Color color)
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        Texture2D tex = Texture2D.whiteTexture;
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        sr.color = color;
        baseColor = color;
        RenderLayers.Set(sr, BackgroundCalm.VeilLayer);
        sr.sortingOrder = BackgroundCalm.VeilOrder;
        Follow();
    }

    void LateUpdate()
    {
        Follow();
        BackgroundCalm.UpdateArea();   // ★ 2026-12-21 遊ぶ所の円（試し撮り）
        // ボス戦の間は少し濃く（1.5 秒かけて）
        boss = Mathf.MoveTowards(boss, BossHealthHUD.Visible ? 1f : 0f, Time.deltaTime / 1.5f);
        if (sr != null) { Color c = baseColor; c.a = Mathf.Clamp01(c.a + BackgroundCalm.BossVeilAdd * boss); sr.color = c; }
    }

    // カメラの位置と大きさに合わせる（自動ズームで引いても隙間が出ないよう少し大きめ）
    void Follow()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || sr == null) return;
        float h = cam.orthographic ? cam.orthographicSize * 2f : 20f;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        transform.position = new Vector3(c.x, c.y, transform.position.z);
        transform.localScale = new Vector3(w * 1.2f + 2f, h * 1.2f + 2f, 1f);
    }
}
