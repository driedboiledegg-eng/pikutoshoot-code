using UnityEngine;
using UnityEngine.UI;

// ★ 2026-11-21 効き目の見分け：札（スキルの札・自動の印）の縁が 0.2 秒だけ光る。
//   札の上に枠と薄い面を 1 枚ずつ重ねて、消えていくだけ（札の大きさ・並びは動かさない）
public class CardFlash : MonoBehaviour
{
    const float Seconds = 0.2f;
    static readonly Color Edge = new Color(1f, 0.96f, 0.78f, 1f);
    static readonly Color Face = new Color(1f, 0.9f, 0.55f, 0.35f);

    Image edge, face;
    float t = Seconds;

    public static void Play(RectTransform card)
    {
        if (card == null || !card.gameObject.activeInHierarchy) return;
        Transform found = card.Find("HitFlash");
        CardFlash f = found != null ? found.GetComponent<CardFlash>() : null;
        if (f == null)
        {
            GameObject g = new GameObject("HitFlash", typeof(RectTransform));
            RectTransform rt = (RectTransform)g.transform;
            rt.SetParent(card, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-6f, -6f); rt.offsetMax = new Vector2(6f, 6f);
            f = g.AddComponent<CardFlash>();
            bool round = card.GetComponent<SkillButtonUI>() != null;
            f.face = NewImage(rt, "Face", round ? BattleSkin.WhiteDisc : GeneratedSprites.RoundedRect);
            f.edge = NewImage(rt, "Edge", round ? Pix.OrbitRing(48, 0) : GeneratedSprites.RoundedRectOutline);
            if (round) f.face.type = f.edge.type = Image.Type.Simple;
        }
        f.transform.SetAsLastSibling();
        f.t = 0f;
        f.gameObject.SetActive(true);
        f.Apply();
    }

    static Image NewImage(RectTransform parent, string name, Sprite sprite)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        RectTransform rt = (RectTransform)g.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        Image img = g.AddComponent<Image>();
        img.sprite = sprite; img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        return img;
    }

    void Apply()
    {
        float k = 1f - Mathf.Clamp01(t / Seconds);
        if (edge != null) { Color c = Edge; c.a *= k; edge.color = c; }
        if (face != null) { Color c = Face; c.a *= k; face.color = c; }
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        Apply();
        if (t >= Seconds) gameObject.SetActive(false);
    }
}
