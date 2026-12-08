using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の画面の札を指で運ぶ（2026-12-08。一覧 → 上の枠で装備、枠 → 一覧で外す、スキルの枠どうしで並べ替え）
//   送り（スクロール）と取り違えないように、持ち上げる条件を決めている：
//     ・押したまま 0.2 秒ほとんど動かさない → 札が浮く（音と、少し大きくなる）。浮いてから動かすと運べる
//     ・枠の段（liftOnVertical）だけは、縦に動かし始めたらすぐ浮く（段は横に送るので、縦は送りとぶつからない）
//     ・それ以外の動かし方は、今まで通り後ろの送り（ScrollRect）に渡す
//   浮かせて動かさずに離す → 詳細（前の長押しと同じ）。普通のタップは今まで通り（ボタン）
//   運んでいる間は札の写しが指に付いてくる。置き場所の判定と付け外しは持ち主（BuildScreen）が onHover / onDrop で行う
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EquipDrag : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    const float HoldSeconds = 0.2f;   // ★ 2026-12-08 0.35 → 0.2（もっと早く浮くように）
    const float MoveLimit = 24f;

    public object item;
    public bool liftOnVertical;
    public System.Action<object, Vector2> onHover;            // 運んでいる間（画面の点）
    public System.Action<object, Vector2, Vector3> onDrop;    // 離した時（画面の点・写しの場所）
    public System.Action onCancel;                            // 置かずに終わった（光を消す）
    public System.Action<object> onDetail;                    // 浮かせて動かさずに離した

    ScrollRect scroll;
    bool down, lifted, dragging, scrolling;
    float downTime;
    Vector2 downPos;
    RectTransform ghost;
    CanvasGroup selfGroup;

    public static EquipDrag Attach(GameObject go, object item)
    {
        EquipDrag d = go.GetComponent<EquipDrag>();
        if (d == null) d = go.AddComponent<EquipDrag>();
        d.item = item;
        return d;
    }

    void Awake() { scroll = transform.parent != null ? transform.parent.GetComponentInParent<ScrollRect>() : null; }

    float Scale { get { Canvas c = GetComponentInParent<Canvas>(); return c != null ? c.rootCanvas.scaleFactor : 1f; } }

    public void OnPointerDown(PointerEventData e)
    {
        down = true; lifted = false; dragging = false; scrolling = false;
        downTime = Time.unscaledTime; downPos = e.position;
    }

    public void OnPointerUp(PointerEventData e)
    {
        down = false;
        if (lifted && !dragging)
        {
            e.eligibleForClick = false;   // 浮かせた後はタップにしない
            Drop(false);
            onDetail?.Invoke(item);
        }
    }

    void Update()
    {
        if (!down || lifted || dragging || scrolling) return;
        if (TutorialInputBlock.IsActive) return;   // 案内の間は運ばない
        if (((Vector2)Input.mousePosition - downPos).magnitude > MoveLimit * Scale) { down = false; return; }
        if (Time.unscaledTime - downTime >= HoldSeconds) Lift();
    }

    void Lift()
    {
        lifted = true;
        Sound.Play(Sound.UiTab, 0.6f);
        // 写し：札をそのまま複製して、いちばん手前に（押せない・動かない）
        Canvas root = GetComponentInParent<Canvas>().rootCanvas;
        RectTransform rt = (RectTransform)transform;
        GameObject g = Instantiate(gameObject, root.transform);
        foreach (EquipDrag d in g.GetComponentsInChildren<EquipDrag>(true)) Destroy(d);
        foreach (Selectable s in g.GetComponentsInChildren<Selectable>(true)) s.enabled = false;
        foreach (LayoutElement le in g.GetComponents<LayoutElement>()) le.ignoreLayout = true;
        CanvasGroup cg = g.GetComponent<CanvasGroup>(); if (cg == null) cg = g.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false; cg.alpha = 0.92f;
        ghost = (RectTransform)g.transform;
        ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
        ghost.sizeDelta = rt.rect.size;
        Vector3[] c = new Vector3[4]; rt.GetWorldCorners(c);
        ghost.position = (c[0] + c[2]) * 0.5f;
        ghost.SetAsLastSibling();
        ghost.localScale = Vector3.one * 1.08f;
        selfGroup = GetComponent<CanvasGroup>(); if (selfGroup == null) selfGroup = gameObject.AddComponent<CanvasGroup>();
        selfGroup.alpha = 0.35f;   // 元の札は薄く（どこから持ち上げたか分かる）
    }

    public void OnInitializePotentialDrag(PointerEventData e) { if (scroll != null) scroll.OnInitializePotentialDrag(e); }

    public void OnBeginDrag(PointerEventData e)
    {
        if (!lifted && liftOnVertical && !TutorialInputBlock.IsActive && IsVertical(e.position - e.pressPosition)) Lift();
        if (lifted)
        {
            dragging = true;
            e.eligibleForClick = false;   // 運んだ後に押した事にしない（ボタンと同じ物に付いているため）
            Follow(e);
            return;
        }
        scrolling = true; down = false;
        e.eligibleForClick = false;
        if (scroll != null) scroll.OnBeginDrag(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (dragging) { Follow(e); onHover?.Invoke(item, e.position); return; }
        if (scrolling && scroll != null) scroll.OnDrag(e);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (dragging)
        {
            Vector3 at = ghost != null ? ghost.position : transform.position;
            Drop(false);
            onDrop?.Invoke(item, e.position, at);
            return;
        }
        if (scrolling && scroll != null) scroll.OnEndDrag(e);
        scrolling = false;
    }

    static bool IsVertical(Vector2 d) => Mathf.Abs(d.y) > Mathf.Abs(d.x) * 1.2f;

    void Follow(PointerEventData e)
    {
        if (ghost == null) return;
        RectTransform parent = (RectTransform)ghost.parent;
        Canvas c = ghost.GetComponentInParent<Canvas>();
        Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, e.position, cam, out Vector3 w))
            ghost.position = w;
    }

    // 写しを消して元に戻す
    void Drop(bool cancel)
    {
        if (ghost != null) Destroy(ghost.gameObject);
        ghost = null;
        if (selfGroup != null) selfGroup.alpha = 1f;
        bool was = lifted;
        lifted = false; dragging = false; down = false;
        if (cancel && was) onCancel?.Invoke();
    }

    void OnDisable() { Drop(true); }
}
