using UnityEngine;

// ★ 2026-11-14 画面を少し暗くする（docs/CHAPTER1_SKILL_REDESIGN.md §4-2 星降り）
//   背景と地面だけ暗くする（敵・武器・プレイヤーは暗くしない）：影の層のいちばん下に大きな色の板を置き、カメラに付いていく。
//   Request(key, 色, 濃さ) で濃くし、Release(key) で戻す。濃さは最大 0.5（2026-11-15 0.3 → 0.5。星降りをもっと暗く）
public class ScreenDim : MonoBehaviour
{
    static ScreenDim instance;
    SpriteRenderer sr;
    Color target = new Color(0.1f, 0.05f, 0.25f, 0f);
    readonly System.Collections.Generic.Dictionary<object, (Color c, float a)> requests = new System.Collections.Generic.Dictionary<object, (Color, float)>();

    public static void Request(object key, Color color, float alpha)
    {
        Get().requests[key] = (color, Mathf.Clamp(alpha, 0f, 0.5f));
    }
    public static void Release(object key)
    {
        if (instance == null) return;
        instance.requests.Remove(key);
    }

    static ScreenDim Get()
    {
        if (instance != null) return instance;
        GameObject g = new GameObject("ScreenDim");
        instance = g.AddComponent<ScreenDim>();
        instance.sr = g.AddComponent<SpriteRenderer>();
        instance.sr.sprite = SkillFx.Square;
        RenderLayers.Set(instance.sr, "Shadow");
        instance.sr.sortingOrder = -20;
        instance.sr.color = new Color(0f, 0f, 0f, 0f);
        return instance;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        float h = cam.orthographicSize * 2f + 1f, w = h * cam.aspect + 1f;
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        float native = Mathf.Max(0.001f, sr.sprite.bounds.size.x);
        transform.localScale = new Vector3(w / native, h / native, 1f);
        // いちばん濃い要求に合わせる（無ければ 0 へ）
        Color want = target; float a = 0f;
        foreach (var r in requests.Values) if (r.a > a) { a = r.a; want = r.c; }
        target = new Color(want.r, want.g, want.b, a);
        sr.color = Color.Lerp(sr.color, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
        if (requests.Count == 0 && sr.color.a < 0.005f) { Destroy(gameObject); instance = null; }
    }

    void OnDestroy() { if (instance == this) instance = null; }
}
