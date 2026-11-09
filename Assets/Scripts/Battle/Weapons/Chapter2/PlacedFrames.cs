using UnityEngine;

// ★ 2026-11-08 作り直しの絵：その場に残る絵（WeaponData.placedSprites）をコマ送りで見せて消す。
//   千年樹の大剣の若葉の環（広がる3コマ）など。大きさは「最後のコマの幅が radius*2 になる」ように合わせる
public class PlacedFrames : MonoBehaviour
{
    Sprite[] frames;
    float duration, age;
    SpriteRenderer sr;

    public static void Play(Vector3 pos, Sprite[] frames, float duration, float radius, Color tint, string layer = "Effect", int order = 3)
    {
        if (frames == null || frames.Length == 0) return;
        GameObject g = new GameObject("PlacedFrames");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        PlacedFrames p = g.AddComponent<PlacedFrames>();
        p.frames = frames; p.duration = Mathf.Max(0.05f, duration);
        p.sr = g.AddComponent<SpriteRenderer>();
        p.sr.sprite = frames[0];
        p.sr.color = tint;
        p.sr.sortingLayerName = layer;
        p.sr.sortingOrder = order;
        Sprite last = frames[frames.Length - 1];
        float w = Mathf.Max(0.01f, last.bounds.size.x);
        float k = radius * 2f / w;
        g.transform.localScale = new Vector3(k, k, 1f);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / duration);
        int frame = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(t * frames.Length));
        if (sr.sprite != frames[frame]) sr.sprite = frames[frame];
        Color c = sr.color; c.a = Mathf.Lerp(0.9f, 0f, Mathf.Clamp01((t - 0.6f) / 0.4f)); sr.color = c;
        if (age >= duration) Destroy(gameObject);
    }
}
