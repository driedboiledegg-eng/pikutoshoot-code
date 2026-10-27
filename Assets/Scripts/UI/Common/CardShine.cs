using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ★ レア度の高い枠の光（2026-10-22。絵には光を入れず、コードで足す）
//   SSR：紫の光の粒が、枠からときどき立ちのぼる
//   UR ：光の帯がゆっくり枠を横切り、上の宝石と光輪の周りがきらめく
//   選んだ時の光（白っぽい縁全体の脈）とは、色と動きで分ける
public class CardShine : MonoBehaviour
{
    int rarity;
    RectTransform frame;
    Image band;
    readonly List<(Image img, float t, float life, Vector2 from, Vector2 to)> motes = new List<(Image, float, float, Vector2, Vector2)>();
    float nextMote, bandTimer;

    static readonly Color SSRColor = new Color(0.8f, 0.5f, 1f, 1f);
    static readonly Color URColor = new Color(1f, 0.95f, 0.75f, 1f);

    public static void Attach(RectTransform frame, int rarity)
    {
        if (frame == null || rarity < 3) return;
        CardShine s = frame.gameObject.AddComponent<CardShine>();
        s.frame = frame;
        s.rarity = rarity;
        if (rarity >= 4)
        {
            // 枠の形で切り抜いて、光の帯を通す
            Mask mask = frame.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            GameObject b = new GameObject("ShineBand", typeof(RectTransform));
            b.transform.SetParent(frame, false);
            s.band = b.AddComponent<Image>();
            s.band.sprite = GeneratedSprites.SoftBand;
            s.band.color = new Color(1f, 1f, 0.9f, 0f);
            s.band.raycastTarget = false;
            RectTransform br = s.band.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
            br.localRotation = Quaternion.Euler(0f, 0f, -25f);
        }
    }

    void Update()
    {
        if (frame == null) return;
        Vector2 size = frame.rect.size;

        // UR：光の帯が3.5秒ごとに左から右へ
        if (band != null)
        {
            bandTimer += Time.unscaledDeltaTime;
            float t = (bandTimer % 3.5f) / 0.9f;
            RectTransform br = band.rectTransform;
            br.sizeDelta = new Vector2(size.x * 0.22f, size.y * 1.6f);
            br.anchoredPosition = new Vector2(Mathf.Lerp(-size.x, size.x, Mathf.Clamp01(t)), 0f);
            band.color = new Color(1f, 1f, 0.9f, t < 1f ? 0.45f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) : 0f);
            band.transform.SetAsLastSibling();
        }

        // 光の粒
        nextMote -= Time.unscaledDeltaTime;
        if (nextMote <= 0f)
        {
            nextMote = rarity >= 4 ? Random.Range(0.25f, 0.5f) : Random.Range(0.5f, 1f);
            SpawnMote(size);
        }
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            var m = motes[i];
            m.t += Time.unscaledDeltaTime;
            float k = m.t / m.life;
            if (k >= 1f || m.img == null) { if (m.img != null) Destroy(m.img.gameObject); motes.RemoveAt(i); continue; }
            m.img.rectTransform.anchoredPosition = Vector2.Lerp(m.from, m.to, k);
            Color c = m.img.color; c.a = Mathf.Sin(k * Mathf.PI); m.img.color = c;
            float s = rarity >= 4 ? Mathf.Lerp(0.6f, 1.2f, Mathf.Sin(k * Mathf.PI)) : 1f;
            m.img.rectTransform.localScale = Vector3.one * s;
            motes[i] = m;
        }
    }

    void SpawnMote(Vector2 size)
    {
        GameObject o = new GameObject("Mote", typeof(RectTransform));
        o.transform.SetParent(frame.parent, false);   // 枠の外にも出られるように、カードに付ける
        Image img = o.AddComponent<Image>();
        img.raycastTarget = false;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        RectTransform card = (RectTransform)frame.parent;
        Vector2 cs = card.rect.size;
        Vector2 from, to;
        float life;
        if (rarity >= 4)
        {
            // UR：上の宝石・光輪のあたりがきらめく
            img.sprite = GeneratedSprites.Sparkle;
            img.color = new Color(URColor.r, URColor.g, URColor.b, 0f);
            rt.sizeDelta = Vector2.one * cs.x * 0.14f;
            from = new Vector2(Random.Range(-0.3f, 0.3f) * cs.x, Random.Range(0.38f, 0.56f) * cs.y);
            to = from + new Vector2(0f, cs.y * 0.03f);
            life = 0.7f;
        }
        else
        {
            // SSR：紫の粒が枠のふちから立ちのぼる
            img.sprite = GeneratedSprites.RadialGlow;
            img.color = new Color(SSRColor.r, SSRColor.g, SSRColor.b, 0f);
            rt.sizeDelta = Vector2.one * cs.x * 0.07f;
            float side = Random.value < 0.5f ? -0.46f : 0.46f;
            from = new Vector2(side * cs.x, Random.Range(-0.35f, 0.2f) * cs.y);
            to = from + new Vector2(Random.Range(-0.03f, 0.03f) * cs.x, cs.y * 0.28f);
            life = 1.4f;
        }
        rt.anchoredPosition = from;
        motes.Add((img, 0f, life, from, to));
    }

    void OnDestroy()
    {
        foreach (var m in motes) if (m.img != null) Destroy(m.img.gameObject);
    }
}
