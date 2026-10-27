using UnityEngine;

// 奪った物がプレイヤーに届いた時に広がる光の輪
public class CollectRing : MonoBehaviour
{
    SpriteRenderer sr;
    Color color;
    float time;
    const float Duration = 0.35f;

    public static void Play(Vector3 position, Color color)
    {
        GameObject obj = new GameObject("CollectRing");
        obj.transform.position = position;
        CollectRing ring = obj.AddComponent<CollectRing>();
        ring.color = color;
        ring.sr = obj.AddComponent<SpriteRenderer>();
        ring.sr.sprite = StolenLoot.GlowSprite();
        RenderLayers.Set(ring.sr, "Effect");
        ring.sr.sortingOrder = 29;
    }

    void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / Duration);
        float size = Mathf.Lerp(0.4f, 2.4f, 1f - (1f - t) * (1f - t));
        transform.localScale = new Vector3(size, size, 1f);
        sr.color = new Color(color.r, color.g, color.b, 0.9f * (1f - t));
        if (t >= 1f) Destroy(gameObject);
    }
}
