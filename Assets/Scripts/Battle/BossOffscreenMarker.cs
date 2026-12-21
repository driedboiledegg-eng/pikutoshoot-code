using UnityEngine;
using System.Collections.Generic;

// ★ 2026-12-20 ボスが画面の外にいる時、画面の縁のボスの方向に赤い印（文字なし）を出す
//   （開発者「ボスの攻撃がわかりにくい」→ docs/BOSS_READABILITY_PLAN.md 案 A）。
//   カメラはボスが写るまで引く（CameraAutoZoom）が、引ける上限を越えた時や「近い」の見え方の時に使う。
//   CameraAutoZoom.Start が付ける。印はコードで描く（ドットの三角・暗い縁）
public class BossOffscreenMarker : MonoBehaviour
{
    const float SideInset = 0.45f, TopInset = 1.7f, BottomInset = 0.5f;   // 上はボスの板の分あける
    static readonly Color Red = new Color(1f, 0.28f, 0.2f, 1f);

    Camera cam;
    Sprite arrow;
    readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();

    public static void Ensure(Camera camera)
    {
        if (camera == null || camera.GetComponent<BossOffscreenMarker>() != null) return;
        camera.gameObject.AddComponent<BossOffscreenMarker>().cam = camera;
    }

    void LateUpdate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null || !cam.orthographic) return;
        float h = cam.orthographicSize, w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        float hud = HPBarUI.Instance != null ? HPBarUI.BarTopFraction : 0f;
        float minX = c.x - w + SideInset, maxX = c.x + w - SideInset;
        float minY = c.y - h + 2f * h * hud + BottomInset, maxY = c.y + h - TopInset;

        int n = 0;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || !e.hasEntrance || e.IsDeadNow) continue;
            Vector3 p = e.transform.position;
            if (p.x > c.x - w && p.x < c.x + w && p.y > c.y - h && p.y < c.y + h) continue;   // 写っている
            SpriteRenderer sr = Get(n++);
            Vector3 dir = p - c; dir.z = 0f;
            // 画面の真ん中からボスへの線が、内側の枠に当たる所
            float tx = Mathf.Abs(dir.x) > 0.001f ? ((dir.x > 0f ? maxX : minX) - c.x) / dir.x : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 0.001f ? ((dir.y > 0f ? maxY : minY) - c.y) / dir.y : float.MaxValue;
            float t = Mathf.Max(0f, Mathf.Min(tx, ty));
            Vector3 at = c + dir * t;
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
            sr.transform.position = new Vector3(at.x, at.y, 0f) + dir.normalized * 0.08f * beat;   // ボスの方へ小さく突く
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            sr.transform.localScale = Vector3.one * (h / 6.2f);   // 引いても同じ大きさに見える
            Color col = Red; col.a = 0.7f + 0.3f * beat;
            sr.color = col;
            sr.enabled = true;
        }
        for (int i = n; i < pool.Count; i++) pool[i].enabled = false;
    }

    SpriteRenderer Get(int i)
    {
        while (pool.Count <= i)
        {
            GameObject o = new GameObject("BossOffscreenMarker");
            SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
            sr.sprite = Arrow();
            RenderLayers.Set(sr, "UI");
            sr.sortingOrder = 50;
            pool.Add(sr);
        }
        return pool[i];
    }

    // 右向きのドットの三角（白い中身・暗い縁）。色は SpriteRenderer.color で付ける
    Sprite Arrow()
    {
        if (arrow != null) return arrow;
        const int W = 12, H = 13;
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Color clear = new Color(0f, 0f, 0f, 0f), edge = new Color(0.12f, 0.04f, 0.04f, 1f);
        bool In(int x, int y) { int half = (W - 1 - x) / 2; return x >= 1 && x <= W - 2 && Mathf.Abs(y - H / 2) <= half && Mathf.Abs(y - H / 2) <= 5; }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool inside = In(x, y);
                bool border = !inside && (In(x - 1, y) || In(x + 1, y) || In(x, y - 1) || In(x, y + 1));
                tex.SetPixel(x, y, inside ? Color.white : border ? edge : clear);
            }
        tex.Apply();
        arrow = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.75f, 0.5f), 16f);
        return arrow;
    }
}
