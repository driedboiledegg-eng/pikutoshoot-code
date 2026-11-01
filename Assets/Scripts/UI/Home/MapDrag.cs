using UnityEngine;
using UnityEngine.EventSystems;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ステージ選択の地図を、指で動かす（2026-11-01）
//   地図の窓（StageSelectManager.continentMapImage）に付ける。印の上から動かし始めても地図が動く（その時は印は押されない）
//   指を離した後も、少しだけ滑ってから止まる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class MapDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public StageSelectManager owner;
    Vector2 velocity;
    bool dragging;

    float Scale
    {
        get
        {
            Canvas c = GetComponentInParent<Canvas>();
            return c != null && c.rootCanvas.scaleFactor > 0f ? c.rootCanvas.scaleFactor : 1f;
        }
    }

    public void OnBeginDrag(PointerEventData e)
    {
        dragging = true;
        velocity = Vector2.zero;
    }

    public void OnDrag(PointerEventData e)
    {
        if (owner == null) return;
        Vector2 d = e.delta / Scale;
        owner.DragMap(d);
        float dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
        velocity = Vector2.Lerp(velocity, d / dt, 0.4f);
    }

    public void OnEndDrag(PointerEventData e) => dragging = false;

    void Update()
    {
        if (dragging || owner == null || velocity.sqrMagnitude < 4f) return;
        owner.DragMap(velocity * Time.unscaledDeltaTime);
        velocity *= Mathf.Pow(0.04f, Time.unscaledDeltaTime);   // 1秒でほぼ止まる
    }

    void OnDisable() { dragging = false; velocity = Vector2.zero; }

    // 自動で動かす時（印を押した・ステージを選んだ）は、滑りを止める
    public void Stop() => velocity = Vector2.zero;
}
