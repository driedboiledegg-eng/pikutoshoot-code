using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 押した手ごたえ：押している間、少し沈む（小さくなる）（2026-11-26。docs/UI_REBUILD.md §3）
//
//   UITheme.StyleButton・HomeKit.Button などが自動で付ける。手で付けてもよい。
//   ・押せない時（interactable＝false）は動かない
//   ・ポーズ中・倍速でも同じ速さ
//   ※ 止まっている間も enabled のままにする（切ると、押した知らせが届かなくなる）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScale = 0.95f;

    // 押せない時に薄くする字（無ければ何もしない。縁だけの板のボタンで使う）
    public Graphic dimWhenOff;
    public float offAlpha = 0.42f;

    Selectable selectable;
    Vector3 rest = Vector3.one;
    float now = 1f, target = 1f;
    bool moving;
    bool shownOn = true;

    public static ButtonPress Add(GameObject go, float scale = 0.95f)
    {
        if (go == null) return null;
        ButtonPress p = go.GetComponent<ButtonPress>();
        if (p == null) p = go.AddComponent<ButtonPress>();
        p.pressedScale = scale;
        return p;
    }

    void Awake() => selectable = GetComponent<Selectable>();

    void OnEnable() { shownOn = true; SyncOff(true); }

    // 押せる・押せないが変わったら、字の濃さを合わせる
    void SyncOff(bool force)
    {
        if (dimWhenOff == null) return;
        if (selectable == null) selectable = GetComponent<Selectable>();
        bool on = selectable == null || selectable.IsInteractable();
        if (!force && on == shownOn) return;
        shownOn = on;
        dimWhenOff.CrossFadeAlpha(on ? 1f : offAlpha, 0f, true);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (selectable == null) selectable = GetComponent<Selectable>();
        if (selectable != null && !selectable.IsInteractable()) return;
        if (!moving) rest = transform.localScale;
        // 大きな札（一覧の行など）は少しだけ沈める（同じ割合だと動きすぎる）
        float size = 0f;
        if (transform is RectTransform rt) size = Mathf.Max(rt.rect.width, rt.rect.height);
        target = size > 1f ? Mathf.Max(pressedScale, 1f - 16f / size) : pressedScale;
        moving = true;
    }

    public void OnPointerUp(PointerEventData e) => Release();
    public void OnPointerExit(PointerEventData e) => Release();

    void Release()
    {
        if (!moving) return;
        target = 1f;
    }

    void OnDisable()
    {
        if (!moving) return;
        transform.localScale = rest;
        now = target = 1f;
        moving = false;
    }

    void Update()
    {
        SyncOff(false);
        if (!moving) return;
        now = Mathf.MoveTowards(now, target, Time.unscaledDeltaTime * (target < now ? 1.2f : 0.7f));
        transform.localScale = rest * now;
        if (Mathf.Approximately(now, 1f) && Mathf.Approximately(target, 1f)) { transform.localScale = rest; moving = false; }
    }
}
