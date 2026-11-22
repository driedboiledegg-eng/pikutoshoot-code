using UnityEngine;
using UnityEngine.UI;

// ★ まだ持っていない物の印（2026-11-22。ステージ詳細の「手に入るもの」）
//   文字は使わない。札の後ろの金の光がゆっくり脈を打ち、角で星がきらめく
public class NewItemMark : MonoBehaviour
{
    static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

    Image glow, star, star2;
    float seed;

    public static void Attach(GameObject card)
    {
        if (card == null || card.GetComponent<NewItemMark>() != null) return;
        NewItemMark m = card.AddComponent<NewItemMark>();
        RectTransform rt = (RectTransform)card.transform;

        m.glow = UIArt.Icon(rt, GeneratedSprites.RadialGlow, "NewGlow");
        m.glow.preserveAspect = false; m.glow.raycastTarget = false;
        UITheme.Stretch(m.glow.rectTransform, -16f, -16f, -16f, -16f);
        m.glow.transform.SetAsFirstSibling();

        m.star = Star(rt, new Vector2(0f, 1f), new Vector2(12f, -50f), 46f);   // 左上の角は「+n%」の札が使うので、その下
        m.star2 = Star(rt, new Vector2(1f, 0f), new Vector2(-16f, 30f), 28f);
        m.seed = Random.value * 10f;
        m.Tick();
    }

    static Image Star(RectTransform parent, Vector2 anchor, Vector2 pos, float size)
    {
        Image s = UIArt.Icon(parent, GeneratedSprites.Sparkle, "NewStar");
        s.raycastTarget = false; s.color = Color.white;
        RectTransform r = s.rectTransform;
        r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos; r.sizeDelta = new Vector2(size, size);
        s.transform.SetAsLastSibling();
        return s;
    }

    void Update() => Tick();

    void Tick()
    {
        float t = Time.unscaledTime + seed;
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.6f);
        if (glow != null) glow.color = new Color(Gold.r, Gold.g, Gold.b, 0.4f + 0.4f * pulse);
        Twinkle(star, t * 1.7f, 1f);
        Twinkle(star2, t * 2.3f + 1.4f, 0.8f);
    }

    static void Twinkle(Image s, float t, float strength)
    {
        if (s == null) return;
        // 短く強く光って、長く静かにする
        float k = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t)), 3f);
        s.color = new Color(1f, 0.95f, 0.7f, (0.35f + 0.65f * k) * strength);
        s.rectTransform.localScale = Vector3.one * (0.7f + 0.5f * k);
        s.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 20f);
    }
}
