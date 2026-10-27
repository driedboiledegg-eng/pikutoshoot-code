using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアルで、注目してほしい敵を目立たせる（足元の光と、広がる輪）
//
// TutorialHighlight.On(敵) で付け、Off() で消す。敵が倒れたら自分で消える。
// 時間がゆっくりの間も見えるよう、時間の速さに関係なく動く。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class TutorialHighlight : MonoBehaviour
{
    static readonly Color GlowColor = new Color(1f, 0.85f, 0.45f, 1f);   // 暖かい金色（紫の敵の上で目立つ）

    Transform target;
    SpriteRenderer glow;
    SpriteRenderer ring;
    float time;

    public static TutorialHighlight On(Transform target)
    {
        if (target == null) return null;
        GameObject obj = new GameObject("TutorialHighlight");
        TutorialHighlight h = obj.AddComponent<TutorialHighlight>();
        h.target = target;

        h.glow = obj.AddComponent<SpriteRenderer>();
        h.glow.sprite = StolenLoot.GlowSprite();
        RenderLayers.Set(h.glow, "Effect");
        h.glow.sortingOrder = 1;

        GameObject ringObj = new GameObject("Ring");
        ringObj.transform.SetParent(obj.transform, false);
        h.ring = ringObj.AddComponent<SpriteRenderer>();
        h.ring.sprite = RingSprite();
        RenderLayers.Set(h.ring, "Effect");
        h.ring.sortingOrder = 2;
        h.Follow();
        return h;
    }

    public void Off()
    {
        if (this != null) Destroy(gameObject);
    }

    void LateUpdate()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }
        time += Time.unscaledDeltaTime;
        Follow();

        // 光：脈打つ。輪：0.9秒ごとに広がって消える
        float pulse = 0.45f + 0.25f * Mathf.Sin(time * 5f);
        glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, pulse);
        float k = (time % 0.9f) / 0.9f;
        ring.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.6f, k);
        ring.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, (1f - k) * 0.9f);
    }

    // 体の中心に置き、体より少し大きくする
    void Follow()
    {
        Bounds b = new Bounds(target.position, Vector3.one * 0.6f);
        bool found = false;
        foreach (SpriteRenderer sr in target.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr.sprite == null || sr.gameObject.name.StartsWith("HeldWeapon")) continue;
            if (!found) { b = sr.bounds; found = true; }
            else b.Encapsulate(sr.bounds);
        }
        transform.position = new Vector3(b.center.x, b.center.y, target.position.z);
        float size = Mathf.Max(b.size.x, b.size.y) * 1.6f;
        float glowSize = Mathf.Max(glow.sprite.bounds.size.x, 0.01f);
        transform.localScale = Vector3.one * (size / glowSize);
    }

    static Sprite ringSprite;
    static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[size * size];
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.08f));
            }
        tex.SetPixels(px);
        tex.Apply();
        // 光の絵（GlowSprite）と同じ大きさの比率になるよう、ユニットあたりのピクセルを合わせる
        Sprite glow = StolenLoot.GlowSprite();
        float ppu = size / Mathf.Max(glow.bounds.size.x, 0.01f);
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
        return ringSprite;
    }
}
