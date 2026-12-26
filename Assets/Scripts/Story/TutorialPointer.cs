using UnityEngine;
using UnityEngine.UI;

// ★ チュートリアルの指（2026-10-23。★ 2026-12-26 コードで描いた手 PixIcons "hand"。11/26 の UI の作り直しから絵が出ていなかった）。押してほしい所を、指が押す動きで示す
//   ・Tap：トン、トンと押す（指が上がる→押す、をくり返す）。押した所に波紋
//   ・Hold：押したまま、波紋が広がり続ける（長押し）
//   対象：UIの部品／ワールドの物（敵・プレイヤー）／画面上の位置。上に矢印をはずませることもできる
public class TutorialPointer : MonoBehaviour
{
    public enum Mode { Tap, Hold, Drag }

    RectTransform uiTarget;
    Transform worldTarget;
    Vector2 viewport;
    Mode mode;
    Image hand, ripple, arrow;
    float time;
    bool fromAbove;
    public static readonly Vector2 HandTip = new Vector2(0.47f, 1f);   // 手の絵の中の指先

    public static TutorialPointer OnUI(RectTransform target, Mode mode = Mode.Tap, bool withArrow = false)
        => Create(target, null, new Vector2(0.5f, 0.5f), mode, withArrow);
    public static TutorialPointer OnWorld(Transform target, Mode mode = Mode.Tap, bool withArrow = false)
        => Create(null, target, new Vector2(0.5f, 0.5f), mode, withArrow);
    public static TutorialPointer AtViewport(Vector2 viewportPos, Mode mode = Mode.Tap)
        => Create(null, null, viewportPos, mode, false);

    // ★ 2026-12-26 ホームの案内：部品の下の端を、下から押す（ボタンの文字を隠さない）。round：丸いボタンは右下（下に名前があるので）
    Vector2 spot = new Vector2(0.5f, 0.5f);
    public static TutorialPointer Below(RectTransform target, bool round)
    {
        TutorialPointer p = Create(target, null, new Vector2(0.5f, 0.5f), Mode.Tap, false);
        p.fromAbove = false;
        p.spot = round ? new Vector2(0.9f, 0.28f) : new Vector2(0.5f, 0.06f);
        p.ripple.color = Color.clear;
        p.Place();
        p.LateUpdate();
        return p;
    }

    // ★ 2026-12-26 押す → すべらせる → 離す（スキルの狙い）。slide：すべらせる向きと長さ（画面の点）
    System.Func<Vector2> slide;
    public static TutorialPointer Drag(RectTransform target, System.Func<Vector2> slide)
    {
        TutorialPointer p = Create(target, null, new Vector2(0.5f, 0.5f), Mode.Drag, false);
        p.fromAbove = false;
        p.slide = slide;
        return p;
    }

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
        hr.pivot = HandTip;                      // 指先が対象に来る
        hr.sizeDelta = new Vector2(128f, 128f);
        // 部品・敵を指す時は上から（札や部品に手が隠れない）、画面の所を指す時は下から（指で押す時の向き）
        p.fromAbove = ui != null || world != null;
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
        if (uiTarget != null && !UISeen.Visible(uiTarget)) { SetVisible(false); return; }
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
            hand.rectTransform.anchoredPosition = new Vector2(0f, down ? 0f : fromAbove ? 26f : -26f);
            Press(down);
            float r = down ? (c - 0.5f) / 0.5f : 0f;
            ripple.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(40f, 150f, r);
            ripple.color = new Color(0.8f, 0.55f, 1f, down ? 0.8f * (1f - r) : 0f);
        }
        else if (mode == Mode.Drag)
        {
            // 2.2 秒ごとに：近づく → 押す → すべる → 止まる → 離す
            float c = Mathf.Repeat(time, 2.2f);
            bool down = c > 0.35f && c < 1.75f;
            float go = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((c - 0.7f) / 0.65f));
            Vector2 way = (slide != null ? slide() : Vector2.zero) / Mathf.Max(0.01f, GetComponentInParent<Canvas>().rootCanvas.scaleFactor);
            hand.sprite = down && press != null ? press : up;
            hand.rectTransform.anchoredPosition = way * go + new Vector2(0f, down ? 0f : -26f);
            hand.color = new Color(1f, 1f, 1f, Mathf.Clamp01(c / 0.2f) * (1f - Mathf.Clamp01((c - 2f) / 0.2f)));
            Press(down);
            float r = Mathf.Repeat(c, 0.7f) / 0.7f;
            ripple.rectTransform.anchoredPosition = way * go;
            ripple.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(50f, 170f, r);
            ripple.color = new Color(1f, 1f, 1f, down ? 0.75f * (1f - r) : 0f);
        }
        else
        {
            // 押したまま。波紋が何重にも広がる
            hand.sprite = press != null ? press : up;
            hand.rectTransform.anchoredPosition = Vector2.zero;
            Press(true);
            float r = Mathf.Repeat(time, 0.9f) / 0.9f;
            ripple.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(50f, 220f, r);
            ripple.color = new Color(1f, 1f, 1f, 0.75f * (1f - r));   // ★ 2026-12-26 白＝溜め中（輪の色とそろえる）
        }
        if (arrow != null)
            arrow.rectTransform.anchoredPosition = new Vector2(0f, 120f + Mathf.Abs(Mathf.Sin(time * 4f)) * 24f);
    }

    void Press(bool down)
    {
        float s = down ? 0.9f : 1f;
        hand.rectTransform.localScale = new Vector3(s, fromAbove ? -s : s, 1f);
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
            screen = RectTransformUtility.WorldToScreenPoint(cam, Vector3.Lerp(Vector3.Lerp(c[0], c[3], spot.x), Vector3.Lerp(c[1], c[2], spot.x), spot.y));
        }
        else if (worldTarget != null && Camera.main != null)
            screen = Camera.main.WorldToScreenPoint(worldTarget.position);
        else
        {
            rt.anchorMin = rt.anchorMax = viewport;   // 画面の割合で置く
            rt.anchoredPosition = Vector2.zero;
            return;
        }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, StoryUI.CamOf(parent), out Vector2 local);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = local;
    }
}
