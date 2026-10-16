using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアルで、押してほしいUIの部品（スキルのカードなど）を金色の枠で囲んで脈打たせる
//
// UIHighlight.On(部品) で付け、Off() で消す。StoryUI のキャンバスの上に重ねて、部品の位置に合わせ続ける。
// タップは邪魔しない（当たり判定なし）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class UIHighlight : MonoBehaviour
{
    static readonly Color FrameColor = new Color(1f, 0.85f, 0.45f, 1f);

    RectTransform target;
    Image fill;
    Outline outline;
    float time;

    public static UIHighlight On(RectTransform target)
    {
        if (target == null) return null;
        RectTransform root = UITheme.NewRect("UIHighlight", StoryUI.Ensure().Root);
        UIHighlight h = root.gameObject.AddComponent<UIHighlight>();
        h.target = target;

        h.fill = UITheme.NewPanel(root, new Color(FrameColor.r, FrameColor.g, FrameColor.b, 0.15f), "Frame");
        UITheme.Stretch(h.fill.rectTransform, -10f, -10f, -10f, -10f);
        h.outline = h.fill.gameObject.AddComponent<Outline>();
        h.outline.effectColor = FrameColor;
        h.outline.effectDistance = new Vector2(4f, -4f);
        h.Place();
        return h;
    }

    public void Off()
    {
        if (this != null) Destroy(gameObject);
    }

    void LateUpdate()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            fill.enabled = false;
            if (target == null) Destroy(gameObject);
            return;
        }
        fill.enabled = true;
        time += Time.unscaledDeltaTime;
        Place();

        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
        fill.color = new Color(FrameColor.r, FrameColor.g, FrameColor.b, 0.08f + 0.15f * pulse);
        outline.effectColor = new Color(FrameColor.r, FrameColor.g, FrameColor.b, 0.55f + 0.45f * pulse);
        transform.localScale = Vector3.one * (1f + 0.04f * pulse);
    }

    // 部品の四隅を画面の位置に直し、同じ大きさで重ねる
    void Place()
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);

        RectTransform rt = (RectTransform)transform;
        RectTransform parent = (RectTransform)rt.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, min, null, out Vector2 localMin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, max, null, out Vector2 localMax);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = (localMin + localMax) * 0.5f;
        rt.sizeDelta = localMax - localMin;
    }
}
