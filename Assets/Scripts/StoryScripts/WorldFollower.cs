using UnityEngine;

// ワールドの物（敵など）の頭上についていくUI。lifetime 秒で薄れて消える
public class WorldFollower : MonoBehaviour
{
    Transform target;
    Vector3 offset;
    float lifetime;
    float time;
    CanvasGroup group;
    Vector3 lastWorld;

    public void Init(Transform worldTarget, Vector3 worldOffset, float lifetime)
    {
        target = worldTarget;
        offset = worldOffset;
        this.lifetime = lifetime;
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        lastWorld = target.position;
        Place();
    }

    void LateUpdate()
    {
        time += Time.unscaledDeltaTime;
        if (target != null) lastWorld = target.position;   // 敵が倒れても、最後の位置に残る
        Place();

        group.alpha = Mathf.Clamp01(time / 0.12f) * (1f - Mathf.Clamp01((time - (lifetime - 0.3f)) / 0.3f));
        if (time >= lifetime) Destroy(gameObject);
    }

    void Place()
    {
        if (Camera.main == null) return;
        RectTransform rt = (RectTransform)transform;
        Vector2 screen = Camera.main.WorldToScreenPoint(lastWorld + offset);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rt.parent, screen, null, out Vector2 local))
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local;
        }
    }
}
