using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

// ★ 装備の変更・クイック装備のカードを長押しすると、強化画面と同じ詳細を開く（2026-10-23）
//   ・押してから 0.45 秒、指がほとんど動かなければ開く（一覧を指で送っている時は開かない）
//   ・開いた時は、その押しでカードのタップ（装備する・外す）が起きないようにする
public class LongPressDetail : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    const float HoldSeconds = 0.45f;
    const float MoveLimit = 24f;   // UI の単位

    object item;
    float downTime = -1f;
    Vector2 downPos;
    bool fired;

    public static void Attach(GameObject card, object item)
    {
        if (card == null || item == null) return;
        LongPressDetail l = card.GetComponent<LongPressDetail>();
        if (l == null) l = card.AddComponent<LongPressDetail>();
        l.item = item;
    }

    public void OnPointerDown(PointerEventData e)
    {
        downTime = Time.unscaledTime;
        downPos = e.position;
        fired = false;
    }

    public void OnPointerUp(PointerEventData e)
    {
        downTime = -1f;
    }

    void Update()
    {
        if (downTime < 0f || fired) return;
        Canvas c = GetComponentInParent<Canvas>();
        float scale = c != null ? c.rootCanvas.scaleFactor : 1f;
        if (((Vector2)Input.mousePosition - downPos).magnitude > MoveLimit * scale) { downTime = -1f; return; }
        if (Time.unscaledTime - downTime < HoldSeconds) return;

        fired = true;
        downTime = -1f;
        StartCoroutine(SuppressClick());
        ItemDetailOverlay.Open(item, transform);
    }

    // 指を離した時のタップを消す（押せなくしておき、離した後に戻す）
    IEnumerator SuppressClick()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        bool[] was = new bool[buttons.Length];
        for (int i = 0; i < buttons.Length; i++) { was[i] = buttons[i].interactable; buttons[i].interactable = false; }
        while (Input.GetMouseButton(0) || Input.touchCount > 0) yield return null;
        yield return null;
        for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].interactable = was[i];
    }

    void OnDisable()
    {
        downTime = -1f;
    }
}
