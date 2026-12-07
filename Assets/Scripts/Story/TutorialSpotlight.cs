using UnityEngine;
using UnityEngine.UI;

// ★ チュートリアルの視線誘導（2026-10-23）：画面を暗くし、見てほしい所（UIの部品）だけ明るく残す。
//   4枚の暗い板で、対象の四角の周りを囲む（対象は暗くならない）。タップは邪魔しない
public class TutorialSpotlight : MonoBehaviour
{
    RectTransform target;
    readonly Image[] sides = new Image[4];
    float time;
    float darkness = 0.6f;
    const float Pad = 16f;

    public static TutorialSpotlight On(RectTransform target, float darkness = 0.6f)
    {
        if (target == null) return null;
        RectTransform root = UITheme.NewRect("TutorialSpotlight", StoryUI.Ensure().Root);
        UITheme.Stretch(root);
        root.SetAsFirstSibling();   // 案内の文・指より後ろ
        TutorialSpotlight s = root.gameObject.AddComponent<TutorialSpotlight>();
        s.target = target;
        s.darkness = darkness;
        for (int i = 0; i < 4; i++)
        {
            Image img = UITheme.NewPanel(root, new Color(0f, 0f, 0f, darkness), "Dark");
            img.sprite = null; img.type = Image.Type.Simple; img.raycastTarget = false;
            s.sides[i] = img;
        }
        s.LateUpdate();
        return s;
    }

    public void Off()
    {
        if (this != null) Destroy(gameObject);
    }

    void LateUpdate()
    {
        if (target == null) { Off(); return; }
        time += Time.unscaledDeltaTime;
        RectTransform root = (RectTransform)transform;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] c = new Vector3[4];
        target.GetWorldCorners(c);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(cam, c[0]), StoryUI.CamOf(root), out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(cam, c[2]), StoryUI.CamOf(root), out Vector2 max);
        min -= Vector2.one * Pad; max += Vector2.one * Pad;
        Rect r = root.rect;
        // 上・下・左・右
        Set(sides[0], new Vector2(r.xMin, max.y), new Vector2(r.xMax, r.yMax));
        Set(sides[1], new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, min.y));
        Set(sides[2], new Vector2(r.xMin, min.y), new Vector2(min.x, max.y));
        Set(sides[3], new Vector2(max.x, min.y), new Vector2(r.xMax, max.y));
        float a = Mathf.Clamp01(time / 0.3f);
        foreach (Image s in sides) { Color col = s.color; col.a = darkness * a; s.color = col; }
    }

    static void Set(Image img, Vector2 from, Vector2 to)
    {
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = from;
        rt.sizeDelta = new Vector2(Mathf.Max(0f, to.x - from.x), Mathf.Max(0f, to.y - from.y));
    }
}
