using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ その部品が、今ほんとうに見えているか（2026-12-26 開発者「光るのはボタンが見えている時だけ」）
//   光（UIHighlight）・指（TutorialPointer）・札（HintHandle）は別の層のいちばん手前に描くので、
//   部品が「動いている」だけで出すと、ほかの画面の下に隠れたボタンの所まで光ってしまう。ここで全部まとめて見る：
//     ・消えている・透けている／画面の外／ほかの画面・紙が上に重なっている／一覧の窓からはみ出している
//   押せる部品は、真ん中を押した時にその部品に当たるかで見る（案内の層は数えない）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class UISeen
{
    static readonly List<RaycastResult> hits = new List<RaycastResult>();
    static readonly Vector3[] corners = new Vector3[4];
    static PointerEventData pointer;
    static EventSystem pointerOwner;

    public static bool Visible(RectTransform target)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return false;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null || !canvas.isActiveAndEnabled) return false;
        for (Transform t = target; t != null; t = t.parent)
            if (t.TryGetComponent(out CanvasGroup g))
            {
                if (g.alpha < 0.3f) return false;
                if (g.ignoreParentGroups) break;
            }

        canvas = canvas.rootCanvas;
        Camera cam = canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        target.GetWorldCorners(corners);
        Vector2 at = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[2]) * 0.5f);
        Rect screen = canvas.pixelRect;
        if (at.x < screen.xMin || at.x > screen.xMax || at.y < screen.yMin || at.y > screen.yMax) return false;

        EventSystem events = EventSystem.current;
        Selectable button = target.GetComponent<Selectable>();
        Graphic face = button != null && button.targetGraphic != null ? button.targetGraphic : target.GetComponent<Graphic>();
        if (events == null || face == null || !face.raycastTarget) return true;   // 押せない部品（戦闘の表示など）は、重なりを調べられない
        if (pointer == null || pointerOwner != events) { pointer = new PointerEventData(events); pointerOwner = events; }
        pointer.position = at;
        hits.Clear();
        events.RaycastAll(pointer, hits);
        foreach (RaycastResult h in hits)
        {
            Transform t = h.gameObject.transform;
            if (t.IsChildOf(target)) return true;
            if (t.GetComponentInParent<StoryUI>() != null || t.GetComponentInParent<TutorialInputBlock>() != null) continue;
            return false;
        }
        return false;
    }
}
