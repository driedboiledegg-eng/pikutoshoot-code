using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-08 森枝の杖：枝が絡みついた敵は、しばらく当たり判定（Collider2D）が大きくなる。
//   他の武器の弾が当たりやすくなる。見た目は枝の絵（WeaponData.placedSprites[0]）を敵に重ねる。
//   もう一度当たると時間が延びる（大きさは重ねない）
public class HitboxGrow : MonoBehaviour
{
    float until, scale;
    readonly List<(CircleCollider2D c, float r)> circles = new List<(CircleCollider2D, float)>();
    readonly List<(BoxCollider2D b, Vector2 s)> boxes = new List<(BoxCollider2D, Vector2)>();
    readonly List<(CapsuleCollider2D c, Vector2 s)> capsules = new List<(CapsuleCollider2D, Vector2)>();
    SpriteRenderer overlay;

    public static void Apply(EnemyController enemy, float scale, float seconds, Sprite overlaySprite)
    {
        if (enemy == null) return;
        HitboxGrow g = enemy.GetComponent<HitboxGrow>();
        if (g == null)
        {
            g = enemy.gameObject.AddComponent<HitboxGrow>();
            g.scale = scale;
            g.Grow();
            g.MakeOverlay(enemy, overlaySprite);
        }
        g.until = Time.time + seconds;
    }

    void Grow()
    {
        foreach (CircleCollider2D c in GetComponents<CircleCollider2D>()) { circles.Add((c, c.radius)); c.radius *= scale; }
        foreach (BoxCollider2D b in GetComponents<BoxCollider2D>()) { boxes.Add((b, b.size)); b.size *= scale; }
        foreach (CapsuleCollider2D c in GetComponents<CapsuleCollider2D>()) { capsules.Add((c, c.size)); c.size *= scale; }
    }

    void MakeOverlay(EnemyController enemy, Sprite sprite)
    {
        if (sprite == null) return;
        SpriteRenderer body = enemy.GetComponentInChildren<SpriteRenderer>();
        GameObject o = new GameObject("BranchOverlay");
        o.transform.SetParent(enemy.transform, false);
        o.transform.localPosition = Vector3.zero;
        overlay = o.AddComponent<SpriteRenderer>();
        overlay.sprite = sprite;
        overlay.color = new Color(1f, 1f, 1f, 0.85f);
        if (body != null)
        {
            RenderLayers.Set(overlay, RenderLayers.Get(body));
            overlay.sortingOrder = body.sortingOrder + 3;
            // 敵の大きさに合わせる（絵の高さを体の高さの1.3倍に）
            float bodyH = body.bounds.size.y;
            float spriteH = sprite.bounds.size.y * Mathf.Abs(enemy.transform.lossyScale.y);
            if (spriteH > 0.001f) { float k = bodyH * 1.3f / spriteH; o.transform.localScale = new Vector3(k, k, 1f); }
        }
    }

    void Update()
    {
        if (overlay != null) overlay.color = new Color(1f, 1f, 1f, 0.7f + 0.15f * Mathf.Sin(Time.time * 8f));
        if (Time.time >= until) Destroy(this);
    }

    void OnDestroy()
    {
        foreach (var (c, r) in circles) if (c != null) c.radius = r;
        foreach (var (b, s) in boxes) if (b != null) b.size = s;
        foreach (var (c, s) in capsules) if (c != null) c.size = s;
        if (overlay != null) Destroy(overlay.gameObject);
    }
}
