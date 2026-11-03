using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備中のスキルの札をドラッグして、別の札と場所を入れ替える（2026-11-03）
//   ステージのカードの並び（equipOrder）を、よく使う物を左に置くなど自分で決められるようにする。
//   指で持ち上げると札が浮いて指に付いてくる。別の札の上で離すと入れ替え（onSwap）。それ以外で離すと元の場所へ。
//   少し動かすまでは普通のタップ（外す）・長押し（詳細）のまま
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillCardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public string itemId;
    public System.Action<string, string> onSwap;   // (持ち上げた札, 置いた先の札)

    RectTransform rt;
    Transform homeParent;
    int homeIndex;
    Vector2 homePos;
    Canvas canvas;
    CanvasGroup group;
    SkillCardDrag over;

    public static SkillCardDrag Attach(GameObject card, string itemId, System.Action<string, string> onSwap)
    {
        if (card == null) return null;
        SkillCardDrag d = card.GetComponent<SkillCardDrag>();
        if (d == null) d = card.AddComponent<SkillCardDrag>();
        d.itemId = itemId; d.onSwap = onSwap;
        return d;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        rt = (RectTransform)transform;
        canvas = GetComponentInParent<Canvas>();
        homeParent = rt.parent; homeIndex = rt.GetSiblingIndex(); homePos = rt.anchoredPosition;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;   // 下の札を拾えるように
        // いちばん手前（Canvas の直下）へ出して、大きさはそのまま
        Vector2 size = rt.rect.size;
        rt.SetParent(canvas != null ? canvas.transform : homeParent, true);
        rt.sizeDelta = size;
        rt.localScale = Vector3.one * 1.08f;
        Sound.Play(Sound.UiTab, 0.6f);
    }

    public void OnDrag(PointerEventData e)
    {
        if (rt == null) return;
        RectTransform parent = (RectTransform)rt.parent;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out Vector2 local))
            rt.localPosition = local;
        SkillCardDrag now = Under(e);
        if (now != over)
        {
            if (over != null) over.transform.localScale = Vector3.one;
            over = now;
            if (over != null) over.transform.localScale = Vector3.one * 0.92f;
        }
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (rt == null) return;
        SkillCardDrag target = Under(e);
        if (over != null) over.transform.localScale = Vector3.one;
        over = null;
        // 元の場所へ戻す（入れ替えた時は、持ち主が一覧を作り直す）
        rt.SetParent(homeParent, false);
        rt.SetSiblingIndex(homeIndex);
        rt.anchoredPosition = homePos;
        rt.localScale = Vector3.one;
        group.blocksRaycasts = true;
        if (target != null && target != this && target.itemId != itemId) onSwap?.Invoke(itemId, target.itemId);
    }

    SkillCardDrag Under(PointerEventData e)
    {
        if (e.pointerCurrentRaycast.gameObject != null)
        {
            SkillCardDrag d = e.pointerCurrentRaycast.gameObject.GetComponentInParent<SkillCardDrag>();
            if (d != null && d != this) return d;
        }
        // ドラッグ中は指の下の物が更新されないことがあるので、自分で調べる
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(e, results);
        foreach (RaycastResult r in results)
        {
            SkillCardDrag d = r.gameObject.GetComponentInParent<SkillCardDrag>();
            if (d != null && d != this) return d;
        }
        return null;
    }
}
