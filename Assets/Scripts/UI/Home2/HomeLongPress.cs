using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// ★ 長押し（2026-11-04）。0.45秒、指がほとんど動かなければ onLongPress。一覧を指で送っている時は起きない。
//   起きた時は、その押しのタップ（ボタン）を消す
public class HomeLongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    const float HoldSeconds = 0.45f;
    const float MoveLimit = 24f;

    public System.Action onLongPress;
    float downTime = -1f;
    Vector2 downPos;
    bool fired;

    public void OnPointerDown(PointerEventData e) { downTime = Time.unscaledTime; downPos = e.position; fired = false; }
    public void OnPointerUp(PointerEventData e) { downTime = -1f; }

    void Update()
    {
        if (downTime < 0f || fired) return;
        Canvas c = GetComponentInParent<Canvas>();
        float scale = c != null ? c.rootCanvas.scaleFactor : 1f;
        if (((Vector2)Input.mousePosition - downPos).magnitude > MoveLimit * scale) { downTime = -1f; return; }
        if (Time.unscaledTime - downTime < HoldSeconds) return;
        fired = true; downTime = -1f;
        StartCoroutine(SuppressClick());
        onLongPress?.Invoke();
    }

    IEnumerator SuppressClick()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        bool[] was = new bool[buttons.Length];
        for (int i = 0; i < buttons.Length; i++) { was[i] = buttons[i].interactable; buttons[i].interactable = false; }
        while (Input.GetMouseButton(0) || Input.touchCount > 0) yield return null;
        yield return null;
        for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].interactable = was[i];
    }
}
