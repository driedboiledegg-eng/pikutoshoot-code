using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-21 足元の影（docs/BACKGROUND_READABILITY_PLAN.md 案 b）：敵・自機の足元に暗い楕円を敷いて、背景から浮かせる。
//   背景の色を変えずに「前に出す側を足す」作り。BackgroundCalm.ActorShadows の時だけ付く（試し撮り）
public class ActorShadow : MonoBehaviour
{
    public static readonly Color ShadowColor = new Color(0.03f, 0.02f, 0.05f, 0.6f);
    List<SpriteRenderer> bodies;
    SpriteRenderer shadow;
    float fitAt;

    public static void Attach(GameObject go, List<SpriteRenderer> bodies)
    {
        if (go == null || go.GetComponent<ActorShadow>() != null) return;
        ActorShadow a = go.AddComponent<ActorShadow>();
        a.bodies = bodies != null ? new List<SpriteRenderer>(bodies) : new List<SpriteRenderer>(go.GetComponentsInChildren<SpriteRenderer>());
        GameObject o = new GameObject("FootShadow");
        o.transform.SetParent(go.transform, false);
        a.shadow = o.AddComponent<SpriteRenderer>();
        a.shadow.sprite = StolenLoot.GlowSprite();
        a.shadow.color = ShadowColor;
        RenderLayers.Set(a.shadow, "Shadow");
        a.shadow.sortingOrder = 0;
        a.shadow.enabled = false;
        a.fitAt = Time.time + 0.15f;   // 部品が並んでから大きさを測る
    }

    void LateUpdate()
    {
        if (shadow == null) return;
        if (fitAt > 0f && Time.time >= fitAt) { fitAt = 0f; Fit(); }
        if (fitAt > 0f) return;
        bool any = false; float a = 0f;
        foreach (SpriteRenderer b in bodies)
            if (b != null && b.enabled && b.gameObject.activeInHierarchy) { any = true; a = Mathf.Max(a, b.color.a); }
        shadow.enabled = any;
        Color c = ShadowColor; c.a *= Mathf.Clamp01(a); shadow.color = c;
    }

    void Fit()
    {
        bool has = false; Bounds bb = default;
        foreach (SpriteRenderer b in bodies)
        {
            if (b == null || b.sprite == null || b == shadow) continue;
            if (!has) { bb = b.bounds; has = true; } else bb.Encapsulate(b.bounds);
        }
        if (!has) return;
        float glow = Mathf.Max(shadow.sprite.bounds.size.x, 0.01f);
        float w = Mathf.Clamp(bb.size.x * 0.9f, 0.4f, 3.5f);
        Vector3 ls = transform.lossyScale;
        shadow.transform.localScale = new Vector3(w / glow / Mathf.Max(0.01f, Mathf.Abs(ls.x)), w * 0.32f / glow / Mathf.Max(0.01f, Mathf.Abs(ls.y)), 1f);
        shadow.transform.position = new Vector3(bb.center.x, bb.min.y + w * 0.06f, transform.position.z);
        shadow.enabled = true;
    }
}
