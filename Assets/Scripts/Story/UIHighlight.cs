using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアルで、押してほしいUIの部品（スキルのカードなど）を金色の枠で囲んで脈打たせる
//
// UIHighlight.On(部品) で付け、Off() で消す。StoryUI のキャンバスの上に重ねて、部品の位置に合わせ続ける。
// タップは邪魔しない（当たり判定なし）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class UIHighlight : MonoBehaviour
{
    static readonly Color FrameColor = new Color(1f, 0.85f, 0.45f, 1f);

    RectTransform target;
    RectTransform[] corners;
    Image fill, glow;
    float time;
    bool round;

    // round：丸いボタン（ホーム・スキル）。外側に、灯りの色の輪
    public static UIHighlight On(RectTransform target, bool round = false)
    {
        if (target == null) return null;
        RectTransform root = UITheme.NewRect("UIHighlight", StoryUI.Ensure().Root);
        UIHighlight h = root.gameObject.AddComponent<UIHighlight>();
        h.target = target;
        if (round)
        {
            h.round = true;
            h.fill = BattleSkin.Picture(root, HomeSkin.Glow, "Ring");
            h.fill.rectTransform.sizeDelta = HomeSkin.Glow.rect.size * HomeSkin.Dot;
            h.Place();
            h.LateUpdate();
            return h;
        }

        // ★ 2026-12-07 中は塗らず、太い金の枠だけ（前は中まで黄色く塗って、ボタンの文字が読めなかった）
        h.fill = UITheme.NewPanel(root, FrameColor, "Frame");
        Pix.Apply(h.fill, Pix.Shape.OutlineThick, FrameColor);
        h.fill.raycastTarget = false;
        UITheme.Stretch(h.fill.rectTransform, -10f, -10f, -10f, -10f);
        h.glow = UITheme.NewPanel(root, FrameColor, "Glow");
        Pix.Apply(h.glow, Pix.Shape.OutlineThick, FrameColor);
        h.glow.raycastTarget = false;
        UITheme.Stretch(h.glow.rectTransform, -18f, -18f, -18f, -18f);
        // ★ 2026-10-23：四隅の光る角（UI/Tutorial/corner_*）
        if (UIArt.Get("Tutorial/corner_tl") != null)
        {
            h.glow.enabled = false;
            h.fill.color = new Color(0.75f, 0.45f, 1f, 0.12f);
            string[] names = { "corner_tl", "corner_tr", "corner_bl", "corner_br" };
            Vector2[] anchors = { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
            h.corners = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                Image c = UIArt.Icon(root, UIArt.Get("Tutorial/" + names[i]), names[i]);
                RectTransform cr = c.rectTransform;
                cr.anchorMin = cr.anchorMax = anchors[i];
                cr.pivot = anchors[i];
                cr.sizeDelta = new Vector2(70f, 70f);
                h.corners[i] = cr;
            }
        }
        h.Place();
        return h;
    }

    public void Off()
    {
        if (this != null) Destroy(gameObject);
    }

    void LateUpdate()
    {
        // ★ 2026-12-26 部品が見えている時だけ光る（ほかの画面の下・画面の外・一覧の窓の外では消す）
        bool seen = UISeen.Visible(target);
        fill.enabled = seen;
        if (glow != null) glow.enabled = seen && corners == null;
        if (corners != null) foreach (RectTransform c in corners) c.gameObject.SetActive(seen);
        if (!seen)
        {
            if (target == null) Destroy(gameObject);
            return;
        }
        time += Time.unscaledDeltaTime;
        Place();

        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
        if (round) { fill.color = new Color(1f, 1f, 1f, 0.7f + 0.3f * pulse); return; }
        if (corners != null)
        {
            // 角が外へ少し開いたり閉じたりして、そこを押せと示す
            fill.color = new Color(0.75f, 0.45f, 1f, 0.06f + 0.12f * pulse);
            float o = 14f + 10f * pulse;
            Vector2[] dirs = { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) };
            for (int i = 0; i < 4; i++) corners[i].anchoredPosition = dirs[i] * o;
            return;
        }
        fill.color = new Color(FrameColor.r, FrameColor.g, FrameColor.b, 0.75f + 0.25f * pulse);
        glow.color = new Color(FrameColor.r, FrameColor.g, FrameColor.b, 0.45f * pulse);
        transform.localScale = Vector3.one * (1f + 0.04f * pulse);
    }

    // 部品の四隅を画面の位置に直し、同じ大きさで重ねる
    void Place()
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);

        RectTransform rt = (RectTransform)transform;
        RectTransform parent = (RectTransform)rt.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, min, StoryUI.CamOf(parent), out Vector2 localMin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, max, StoryUI.CamOf(parent), out Vector2 localMax);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = (localMin + localMax) * 0.5f;
        rt.sizeDelta = localMax - localMin;
    }
}
