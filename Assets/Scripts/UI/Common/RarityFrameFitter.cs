using UnityEngine;

// ★ 枠の絵を、窓がカードの決まった所（RarityFrames.CardWindow）に来るように置く。カードの大きさが変わったら置き直す
public class RarityFrameFitter : MonoBehaviour
{
    public RarityFrames.Layout layout;
    Vector2 lastSize;

    void LateUpdate()
    {
        RectTransform parent = transform.parent as RectTransform;
        if (parent == null || layout == null) return;
        Vector2 card = parent.rect.size;
        if (card == lastSize) return;
        lastSize = card;

        Rect cw = RarityFrames.CardWindow;
        // 窓の横幅が合うように大きさを決め、窓の左下をそろえる
        float imgW = cw.width * card.x / Mathf.Max(0.001f, layout.window.width);
        float imgH = imgW / Mathf.Max(0.01f, layout.aspect);
        RectTransform rt = (RectTransform)transform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.sizeDelta = new Vector2(imgW, imgH);
        rt.anchoredPosition = new Vector2(cw.xMin * card.x - layout.window.xMin * imgW,
                                          cw.yMin * card.y - layout.window.yMin * imgH);
    }
}
