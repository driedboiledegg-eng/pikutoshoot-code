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
        group.alpha = alpha;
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
            // ★ 2026-10-25：押す所を指す指（手は上に伸びる）がある時は、吹き出しを部品の下に（下に余裕が無ければ左に）出して重ねない
            if (avoidPointer)
            {
                Vector2 bottom = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[3]) * 0.5f);
                screen = bottom - new Vector2(0f, 60f * Screen.height / 1920f);
                if (screen.y < Screen.height * 0.07f)
                {
                    Vector2 left = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[1]) * 0.5f);
                    screen = left - new Vector2(170f * Screen.height / 1920f, 0f);
                }
            }
        }
        else if (target != null && Camera.main != null)
            screen = Camera.main.WorldToScreenPoint(target.position + new Vector3(0f, 1.1f, 0f));
        else
            screen = new Vector2(viewportPos.x * Screen.width, viewportPos.y * Screen.height);

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 local))
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local;
        }
    }
}
