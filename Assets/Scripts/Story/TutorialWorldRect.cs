using UnityEngine;

// ★ 2026-11-15 ワールドの物（自分・敵）の周りを囲む、見えない四角（UI）。
//   暗幕（TutorialSpotlight）は UI の四角しか明るくできないので、これを作って渡す。
//   対象についていく。対象が消えたら自分も消える（暗幕も一緒に消える）。
public class TutorialWorldRect : MonoBehaviour
{
    Transform target;
    Vector3 offset;
    Vector2 worldSize;

    // worldSize：明るく残す大きさ（マス）。offset：中心をずらす量（マス）
    public static RectTransform On(Transform target, Vector2 worldSize, Vector3 offset = default)
    {
        if (target == null) return null;
        RectTransform rt = UITheme.NewRect("TutorialWorldRect", StoryUI.Ensure().Root);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        TutorialWorldRect w = rt.gameObject.AddComponent<TutorialWorldRect>();
        w.target = target; w.worldSize = worldSize; w.offset = offset;
        w.Place();
        return rt;
    }

    public static void Off(RectTransform rt)
    {
        if (rt != null) Destroy(rt.gameObject);
    }

    void LateUpdate()
    {
        if (target == null) { Destroy(gameObject); return; }
        Place();
    }

    void Place()
    {
        Camera cam = Camera.main;
        RectTransform rt = (RectTransform)transform;
        RectTransform parent = (RectTransform)rt.parent;
        if (cam == null || parent == null) return;
        Vector3 center = target.position + offset;
        Vector2 a = cam.WorldToScreenPoint(center - (Vector3)worldSize * 0.5f);
        Vector2 b = cam.WorldToScreenPoint(center + (Vector3)worldSize * 0.5f);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, a, StoryUI.CamOf(parent), out Vector2 la)) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, b, StoryUI.CamOf(parent), out Vector2 lb)) return;
        rt.anchoredPosition = (la + lb) * 0.5f;
        rt.sizeDelta = new Vector2(Mathf.Abs(lb.x - la.x), Mathf.Abs(lb.y - la.y));
    }
}
