using UnityEngine;
using UnityEngine.UI;

// ★ チュートリアルの指（2026-10-23、UI/Tutorial/hand_up・hand_press）。押してほしい所を、指が押す動きで示す
//   ・Tap：トン、トンと押す（指が上がる→押す、をくり返す）。押した所に波紋
//   ・Hold：押したまま、波紋が広がり続ける（長押し）
//   対象：UIの部品／ワールドの物（敵・プレイヤー）／画面上の位置。上に矢印をはずませることもできる
public class TutorialPointer : MonoBehaviour
{
    public enum Mode { Tap, Hold }

    RectTransform uiTarget;
    Transform worldTarget;
    Vector2 viewport;
    Mode mode;
    Image hand, ripple, arrow;
    float time;

    public static TutorialPointer OnUI(RectTransform target, Mode mode = Mode.Tap, bool withArrow = false)
        => Create(target, null, new Vector2(0.5f, 0.5f), mode, withArrow);
    public static TutorialPointer OnWorld(Transform target, Mode mode = Mode.Tap, bool withArrow = false)
        => Create(null, target, new Vector2(0.5f, 0.5f), mode, withArrow);
    public static TutorialPointer AtViewport(Vector2 viewportPos, Mode mode = Mode.Tap)
        => Create(null, null, viewportPos, mode, false);

    static TutorialPointer Create(RectTransform ui, Transform world, Vector2 vp, Mode mode, bool withArrow)
    {
        RectTransform root = UITheme.NewRect("TutorialPointer", StoryUI.Ensure().Root);
        root.sizeDelta = new Vector2(10f, 10f);
        TutorialPointer p = root.gameObject.AddComponent<TutorialPointer>();
        p.uiTarget = ui; p.worldTarget = world; p.viewport = vp; p.mode = mode;

        p.ripple = UIArt.Icon(root, SkillFx.SoftRing != null ? SkillFx.SoftRing : StolenLoot.GlowSprite(), "Ripple");
        p.ripple.color = new Color(0.8f, 0.55f, 1f, 0f);
        p.ripple.rectTransform.sizeDelta = new Vector2(120f, 120f);

        Sprite up = UIArt.Get("Tutorial/hand_up");
        p.hand = UIArt.Icon(root, up, "Hand");
        RectTransform hr = p.hand.rectTransform;
        hr.pivot = new Vector2(0.62f, 0.02f);   // 指先が対象に来る
        hr.sizeDelta = new Vector2(110f, 190f);
        p.hand.enabled = up != null;

        if (withArrow && UIArt.Get("Tutorial/arrow") != null)
        {
            p.arrow = UIArt.Icon(root, UIArt.Get("Tutorial/arrow"), "Arrow");
            p.arrow.rectTransform.pivot = new Vector2(0.5f, 0f);
            p.arrow.rectTransform.sizeDelta = new Vector2(60f, 118f);
        }
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        p.Place();
        return p;
    }

    public void Off()
    {
        if (this != null) Destroy(gameObject);
    }

    void LateUpdate()
    {
        if ((uiTarget == null && worldTarget == null && viewport == Vector2.zero)) { Off(); return; }
        if (uiTarget != null && !uiTarget.gameObject.activeInHierarchy) { SetVisible(false); return; }
        SetVisible(true);
        time += Time.unscaledDeltaTime;
        Place();

        Sprite up = UIArt.Get("Tutorial/hand_up"), press = UIArt.Get("Tutorial/hand_press");
        if (mode == Mode.Tap)
        {
            // 1.0秒ごとに：上がって（0.5秒）→押す（0.5秒）
            float c = Mathf.Repeat(time, 1f);
            bool down = c > 0.5f;
            hand.sprite = down && press != null ? press : up;
            hand.rectTransform.anchoredPosition = new Vector2(0f, down ? 0f : 26f);
            float r = down ? (c - 0.5f) / 0.5f : 0f;
            ripple.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(40f, 150f, r);
            ripple.color = new Color(0.8f, 0.55f, 1f, down ? 0.8f * (1f - r) : 0f);
        }
        else
        {
            // 押したまま。波紋が何重にも広がる
            hand.sprite = press != null ? press : up;
            hand.rectTransform.anchoredPosition = Vector2.zero;
            float r = Mathf.Repeat(time, 0.9f) / 0.9f;
            ripple.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(50f, 220f, r);
            ripple.color = new Color(0.8f, 0.55f, 1f, 0.75f * (1f - r));
        }
        if (arrow != null)
            arrow.rectTransform.anchoredPosition = new Vector2(0f, 120f + Mathf.Abs(Mathf.Sin(time * 4f)) * 24f);
    }

    void SetVisible(bool on)
    {
        if (hand != null) hand.enabled = on && hand.sprite != null;
        if (ripple != null) ripple.enabled = on;
        if (arrow != null) arrow.enabled = on;
    }

    void Place()
    {
        RectTransform rt = (RectTransform)transform;
        RectTransform parent = (RectTransform)rt.parent;
        Vector2 screen;
        if (uiTarget != null)
        {
            Canvas canvas = uiTarget.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector3[] c = new Vector3[4];
            uiTarget.GetWorldCorners(c);
            screen = RectTransformUtility.WorldToScreenPoint(cam, (c[0] + c[2]) * 0.5f);
        }
        else if (worldTarget != null && Camera.main != null)
            screen = Camera.main.WorldToScreenPoint(worldTarget.position);
        else
            screen = new Vector2(viewport.x * Screen.width, viewport.y * Screen.height);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, StoryUI.CamOf(parent), out Vector2 local);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = local;
    }
}
