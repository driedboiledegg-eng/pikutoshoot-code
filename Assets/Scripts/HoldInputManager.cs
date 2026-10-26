using UnityEngine;
using UnityEngine.EventSystems;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 画面の長押しを1か所で判定する
//
// 以前は武器ごとにタッチ入力を読んでいたため、武器・カメラ・地面の生成範囲が
// それぞれ別々に「長押し中か」を判断していた。ここで1回だけ判定し、
// 全員が同じ状態（IsHolding）を参照する。
//
// シーンに置かなくても、最初に Instance を参照した時に自動で作られる。
// 他のスクリプトの Update より先に判定するよう、実行順を早めている。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(-100)]
public class HoldInputManager : MonoBehaviour
{
    static HoldInputManager instance;

    public static HoldInputManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<HoldInputManager>();
                if (instance == null)
                    instance = new GameObject("HoldInputManager").AddComponent<HoldInputManager>();
            }
            return instance;
        }
    }

    [Header("=== 判定 ===")]
    [Tooltip("UI（ボタンなど）の上で押し始めたタッチは長押しとみなさない")]
    public bool ignorePressStartedOnUI = true;

    [Tooltip("（確認用）長押しの開始・終了と、UIに取られた時に Console に出す。エディタと開発ビルドだけ")]
    public bool logHold = false;

    // 画面が押されているか（UIの上かどうかは問わない）
    public bool IsPressed { get; private set; }

    // ゲーム操作としての長押し中か（UIの上で押し始めた・UIの上にある場合は除く）
    public bool IsHolding { get; private set; }

    // 長押しが続いている時間（秒）
    public float HoldDuration { get; private set; }

    public event System.Action OnHoldStart;
    public event System.Action OnHoldEnd;

    bool pressStartedOnUI;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }
        instance = this;
    }

    void Update()
    {
        bool began, ended;
        ReadPointer(out bool pressed, out began, out ended);

        if (began)
        {
            pressStartedOnUI = ignorePressStartedOnUI && IsPointerOverUI();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (pressStartedOnUI && logHold) LogBlockingUI();
#endif
        }
        if (ended)
            pressStartedOnUI = false;

        IsPressed = pressed;

        bool holding = pressed && !pressStartedOnUI && !IsPointerOverUI()
            && !CameraPan.Panning;   // ★ 2026-10-26：2本の指でカメラを動かしている間は長押しにしない

        if (holding && !IsHolding) OnHoldStart?.Invoke();
        if (!holding && IsHolding) OnHoldEnd?.Invoke();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (logHold && holding != IsHolding) Debug.Log(holding ? "[長押し] 開始" : $"[長押し] 終了（{HoldDuration:0.00}秒）");
#endif

        IsHolding = holding;
        HoldDuration = holding ? HoldDuration + Time.deltaTime : 0f;
    }

    // タッチ（スマホ）とマウス（エディタ）の両方を同じ形で読む
    static void ReadPointer(out bool pressed, out bool began, out bool ended)
    {
        if (Input.touchCount > 0)
        {
            TouchPhase phase = Input.GetTouch(0).phase;
            began = phase == TouchPhase.Began;
            ended = phase == TouchPhase.Ended || phase == TouchPhase.Canceled;
            pressed = !ended;
            return;
        }

        began = Input.GetMouseButtonDown(0);
        ended = Input.GetMouseButtonUp(0);
        pressed = Input.GetMouseButton(0);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // ★ 確認用：UIの上で押し始めたため長押しにならなかった時、どのUIが受け取ったかを Console に出す
    static readonly System.Collections.Generic.List<RaycastResult> raycastResults =
        new System.Collections.Generic.List<RaycastResult>();

    static void LogBlockingUI()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;
        Vector2 position = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        PointerEventData data = new PointerEventData(eventSystem) { position = position };
        raycastResults.Clear();
        eventSystem.RaycastAll(data, raycastResults);
        if (raycastResults.Count == 0) return;
        GameObject hit = raycastResults[0].gameObject;
        string path = hit.name;
        for (Transform t = hit.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
        Debug.Log($"[長押し] UIの上で押したので長押しにしない：{path}", hit);
    }
#endif

    static bool IsPointerOverUI()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        if (Input.touchCount > 0)
            return eventSystem.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
        return eventSystem.IsPointerOverGameObject();
    }
}
