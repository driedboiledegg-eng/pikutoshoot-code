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

    // ★ 2026-12-26 指を 1 本ずつ見る：片手でスキルのボタンを押したまま、もう片方の手で長押しできるように。
    //   UI の上で押し始めた指は、離すまで長押しにしない（スキルのボタンから戦場へすべらせても、武器は動かない）
    readonly System.Collections.Generic.HashSet<int> uiFingers = new System.Collections.Generic.HashSet<int>();
    static readonly System.Collections.Generic.List<RaycastResult> hits = new System.Collections.Generic.List<RaycastResult>();
    const int Mouse = -1;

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
        bool holding = false;
        IsPressed = false;
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                holding |= Finger(t.fingerId, t.position, t.phase == TouchPhase.Began, ended);
            }
        }
        else
        {
            if (!Input.GetMouseButton(0)) uiFingers.Clear();
            if (Input.GetMouseButton(0)) holding = Finger(Mouse, Input.mousePosition, Input.GetMouseButtonDown(0), false);
        }

        if (holding && !IsHolding) OnHoldStart?.Invoke();
        if (!holding && IsHolding) OnHoldEnd?.Invoke();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (logHold && holding != IsHolding) Debug.Log(holding ? "[長押し] 開始" : $"[長押し] 終了（{HoldDuration:0.00}秒）");
#endif

        IsHolding = holding;
        HoldDuration = holding ? HoldDuration + Time.deltaTime : 0f;
    }

    // この指が、長押しの指か
    bool Finger(int id, Vector2 position, bool began, bool ended)
    {
        if (began) uiFingers.Remove(id);
        if (began && ignorePressStartedOnUI && OverUI(position))
        {
            uiFingers.Add(id);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // ★ 確認用：どの UI が受け取ったか
            if (logHold) Debug.Log($"[長押し] UIの上で押したので長押しにしない：{hits[0].gameObject.name}", hits[0].gameObject);
#endif
        }
        if (ended) { uiFingers.Remove(id); return false; }
        IsPressed = true;
        return !uiFingers.Contains(id) && !OverUI(position);
    }

    static bool OverUI(Vector2 position)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;
        hits.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, hits);
        return hits.Count > 0;
    }
}
