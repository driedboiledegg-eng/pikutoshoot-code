using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 左のはしから右へなぞると「戻る」（2026-12-08。docs/UI_USABILITY_STUDY.md §5）
//   「戻る」は左上にあって、片手だと一番届きにくい。iPhone と同じく、左のはしから指を右へ滑らせると戻る。
//   Android の戻るボタン（と PC の Esc）も同じ。ホームの画面だけ（戦闘は一時停止があるので触らない）。
//   押すのは「今いちばん手前に見えている 戻る／閉じる／× のボタン」：ボタンの真ん中を調べて、ほかの物に隠れていない物だけ。
//   案内（チュートリアル）の間は何もしない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EdgeBack : MonoBehaviour
{
    const float EdgeFrac = 0.05f;     // はしから画面の幅の 5% の所で触り始めた時だけ
    const float SwipeFrac = 0.16f;    // 右へ画面の幅の 16% 動いたら戻る
    const float MaxTime = 0.7f;       // ゆっくり過ぎるのは、なぞりではない

    static readonly HashSet<string> Names = new HashSet<string> { "BackButton", "CloseButton", "CloseDetailButton", "CloseBottom", "Close" };
    static readonly HashSet<string> Labels = new HashSet<string> { "戻る", "閉じる", "×" };

    bool tracking;
    Vector2 start;
    float startTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        GameObject go = new GameObject("EdgeBack");
        DontDestroyOnLoad(go);
        go.AddComponent<EdgeBack>();
    }

    static bool Allowed => HomeSceneManager.Instance != null && !TutorialInputBlock.IsActive && !TutorialGate.Guiding;

    void Update()
    {
        if (!Allowed) { tracking = false; return; }
        if (Input.GetKeyDown(KeyCode.Escape)) { TryBack(); return; }

        bool began, held;
        Vector2 pos;
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            began = t.phase == TouchPhase.Began;
            held = t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
            pos = t.position;
        }
        else
        {
            began = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
            pos = Input.mousePosition;
        }

        if (began)
        {
            tracking = pos.x <= Screen.width * EdgeFrac;
            start = pos; startTime = Time.unscaledTime;
            return;
        }
        if (!tracking) return;
        if (!held || Time.unscaledTime - startTime > MaxTime) { tracking = false; return; }
        Vector2 d = pos - start;
        if (d.x >= Screen.width * SwipeFrac && Mathf.Abs(d.y) < d.x * 0.6f)
        {
            tracking = false;
            TryBack();
        }
    }

    // いちばん手前に見えている 戻る／閉じる／× を押す。無ければ何もしない
    public static bool TryBack()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return false;
        Button best = null;
        int bestOrder = int.MinValue, bestDepth = int.MinValue;
        List<RaycastResult> hits = new List<RaycastResult>();
        Vector3[] c = new Vector3[4];
        foreach (Button b in Object.FindObjectsOfType<Button>())
        {
            if (!b.isActiveAndEnabled || !b.interactable || !IsBack(b)) continue;
            RectTransform rt = (RectTransform)b.transform;
            rt.GetWorldCorners(c);
            Canvas canvas = b.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) * 0.5f);
            hits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = p }, hits);
            if (hits.Count == 0 || hits[0].gameObject == null || !hits[0].gameObject.transform.IsChildOf(b.transform)) continue;   // ほかの物に隠れている
            int order = hits[0].sortingOrder, depth = hits[0].depth;
            if (best == null || order > bestOrder || (order == bestOrder && depth > bestDepth)) { best = b; bestOrder = order; bestDepth = depth; }
        }
        if (best == null) return false;
        best.onClick.Invoke();
        return true;
    }

    static bool IsBack(Button b)
    {
        if (Names.Contains(b.name)) return true;
        TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
        return t != null && Labels.Contains(t.text.Trim());
    }
}
