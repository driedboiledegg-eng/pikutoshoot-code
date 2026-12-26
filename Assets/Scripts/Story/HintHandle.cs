using UnityEngine;
using UnityEngine.UI;

// 操作ヒント1つ分。成功したら Dismiss() で消す
public class HintHandle : MonoBehaviour
{
    Transform target;
    RectTransform uiTarget;      // UIの部品の上に出す時（ホームの装備カード・スキルのカードなど）
    Vector2 viewportPos;
    Image glow;
    float time;
    bool dismissing;
    float dismissTime;
    CanvasGroup group;

    public void Init(Transform worldTarget, Vector2 viewport, Image glowImage)
    {
        target = worldTarget;
        viewportPos = viewport;
        glow = glowImage;
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        Place();
    }

    // UIの部品の上に出す
    public bool avoidPointer;   // 指の印と重ならない所に出す

    public void InitOnUI(RectTransform ui)
    {
        uiTarget = ui;
        Place();
    }

    public void Dismiss()
    {
        if (dismissing) return;
        dismissing = true;
        dismissTime = 0f;
    }

    void Update()
    {
        time += Time.unscaledDeltaTime;
        Place();

        // 出た時に一度だけ脈動する（大きく光ってから落ち着く）。そのあとは淡く光り続ける
        float pulse = time < 0.6f ? Mathf.Sin(time / 0.6f * Mathf.PI) : 0f;
        transform.localScale = Vector3.one * (1f + 0.12f * pulse);
        if (glow != null)
        {
            Color c = glow.color;
            c.a = 0.25f + 0.35f * pulse + 0.08f * Mathf.Sin(time * 3f);
            glow.color = c;
        }

        float alpha = Mathf.Clamp01(time / 0.2f);
        if (dismissing)
        {
            dismissTime += Time.unscaledDeltaTime;
            alpha *= 1f - Mathf.Clamp01(dismissTime / 0.2f);
            if (dismissTime >= 0.2f) Destroy(gameObject);
        }
        if (uiTarget != null && !UISeen.Visible(uiTarget)) alpha = 0f;   // ★ 2026-12-26 指す部品が隠れている間は出さない
        group.alpha = alpha;
    }

    // 札の画面の上での大きさ（光の分は入れない）
    static Vector2 HintScreenSize(RectTransform rt)
    {
        Canvas c = rt.GetComponentInParent<Canvas>();
        float scale = c != null ? c.rootCanvas.scaleFactor : 1f;
        return rt.rect.size * scale;
    }

    // 対象の少し上（対象が無ければ画面上の位置）に置く
    void Place()
    {
        RectTransform rt = (RectTransform)transform;
        RectTransform parent = (RectTransform)rt.parent;
        Vector2 screen;
        if (uiTarget != null)
        {
            // 部品の上の端のすぐ上
            Canvas canvas = uiTarget.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector3[] corners = new Vector3[4];
            uiTarget.GetWorldCorners(corners);
            Vector2 top = RectTransformUtility.WorldToScreenPoint(cam, (corners[1] + corners[2]) * 0.5f);
            screen = top + new Vector2(0f, 50f * Screen.height / 1920f);
            // ★ 2026-10-25：押す所を指す指（手は上に伸びる）がある時は、吹き出しを部品に重ねない
            // ★ 2026-12-07 札の大きさを見て置く（前は「タップ」の短さで決め打ちで、長い札が画面の外へ切れたり、ボタンに重なったりした）。
            //   下 → 上 → 左 → 右 の順に、画面に収まる所。最後に画面の中へ寄せる
            if (avoidPointer)
            {
                Vector2 lo = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
                Vector2 hi = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                Vector2 size = HintScreenSize(rt);
                Canvas own = rt.GetComponentInParent<Canvas>();
                Rect px = own != null ? own.rootCanvas.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);   // 描く先の大きさ（ふつうは画面）
                float W = px.width, H = px.height;
                float gap = 40f * H / 1920f, margin = 16f * H / 1920f;
                float cx = (lo.x + hi.x) * 0.5f, cy = (lo.y + hi.y) * 0.5f;
                if (lo.y - gap - size.y >= H * 0.05f) screen = new Vector2(cx, lo.y - gap - size.y * 0.5f);
                else if (hi.y + gap + size.y <= H - margin) screen = new Vector2(cx, hi.y + gap + size.y * 0.5f);
                else if (lo.x - gap - size.x >= margin) screen = new Vector2(lo.x - gap - size.x * 0.5f, cy);
                else screen = new Vector2(hi.x + gap + size.x * 0.5f, cy);
                screen.x = Mathf.Clamp(screen.x, margin + size.x * 0.5f, W - margin - size.x * 0.5f);
                screen.y = Mathf.Clamp(screen.y, margin + size.y * 0.5f, H - margin - size.y * 0.5f);
            }
        }
        else if (target != null && Camera.main != null)
            screen = Camera.main.WorldToScreenPoint(target.position + new Vector3(0f, 1.1f, 0f));
        else
        {
            rt.anchorMin = rt.anchorMax = viewportPos;   // 画面の割合で置く
            rt.anchoredPosition = Vector2.zero;
            return;
        }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, StoryUI.CamOf(parent), out Vector2 local))
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local;
        }
    }
}
