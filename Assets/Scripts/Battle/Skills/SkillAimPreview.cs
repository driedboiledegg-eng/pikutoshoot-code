using UnityEngine;

// ★ スキルの狙いの補助（2026-10-23）。スキルを選んでいる間だけ出す
//   ・Lane：使い手から、狙った向きへ、届く所までの帯＋先の矢じり（猪の突進・狐の化かしの向き）
//   ・Circle：効く範囲の円（祈りの灯・遠吠え・号令など）。地面にうっすら塗った円＋縁の輪
//   位置は毎フレーム使い手について行く
public class SkillAimPreview : MonoBehaviour
{
    SpriteRenderer laneBody, laneHead, disk, ring;
    Transform follow;
    Vector2 dir = Vector2.up;
    float length, width, radius;
    Color color;
    bool lane, circle, circleAtEnd;
    static Sprite square, triangle;

    public static SkillAimPreview Create(Transform owner, Color color)
    {
        GameObject g = new GameObject("SkillAimPreview");
        SkillAimPreview p = g.AddComponent<SkillAimPreview>();
        p.color = color;
        p.laneBody = p.MakeSr("Lane", Square(), 4);
        p.laneHead = p.MakeSr("Head", Triangle(), 4);
        p.disk = p.MakeSr("Disk", SkillFx.Glow ?? Square(), 3);
        p.ring = p.MakeSr("Ring", SkillFx.Ring ?? Square(), 4);
        p.Hide();
        return p;
    }

    SpriteRenderer MakeSr(string n, Sprite s, int order)
    {
        GameObject o = new GameObject(n);
        o.transform.SetParent(transform, false);
        SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = order;
        return sr;
    }

    // 帯を出す（向きはあとから SetDirection で変えられる）
    public void ShowLane(Transform from, Vector2 direction, float len, float w, bool endCircle = false, float endRadius = 0f)
    {
        follow = from; lane = true; circle = endCircle; circleAtEnd = endCircle;
        length = len; width = w; radius = endRadius;
        if (direction.sqrMagnitude > 0.0001f) dir = direction.normalized;
        gameObject.SetActive(true);
        Apply();
    }

    public void ShowCircle(Transform from, float r)
    {
        follow = from; lane = false; circle = true; circleAtEnd = false; radius = r;
        gameObject.SetActive(true);
        Apply();
    }

    public void SetDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.0001f) dir = direction.normalized;
        Apply();
    }

    public void Hide() => gameObject.SetActive(false);
    public Vector2 Direction => dir;                      // ★ 2026-10-31 光らせる相手を決めるため
    public bool Visible => gameObject.activeSelf;

    void LateUpdate() => Apply();

    void Apply()
    {
        if (follow == null) { Hide(); return; }
        Vector3 o = follow.position;
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);

        laneBody.gameObject.SetActive(lane);
        laneHead.gameObject.SetActive(lane);
        if (lane)
        {
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float bodyLen = Mathf.Max(0.1f, length - width);
            laneBody.transform.position = o + (Vector3)(dir * bodyLen * 0.5f);
            laneBody.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            laneBody.transform.localScale = new Vector3(bodyLen, width, 1f);
            laneBody.color = SkillFx.A(color, 0.28f * pulse);
            laneHead.transform.position = o + (Vector3)(dir * (bodyLen + width * 0.5f));
            laneHead.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
            laneHead.transform.localScale = new Vector3(width * 1.6f, width, 1f);
            laneHead.color = SkillFx.A(color, 0.6f * pulse);
        }

        disk.gameObject.SetActive(circle);
        ring.gameObject.SetActive(circle);
        if (circle)
        {
            Vector3 c = circleAtEnd ? o + (Vector3)(dir * length) : o;
            disk.transform.position = c;
            ring.transform.position = c;
            SkillFx.SetDiameter(disk, radius * 2.2f);
            SkillFx.SetDiameter(ring, radius * 2f);
            disk.color = SkillFx.A(color, 0.22f * pulse);
            ring.color = SkillFx.A(color, 0.8f * pulse);
        }
    }

    static Sprite Square()
    {
        if (square != null) return square;
        Texture2D t = new Texture2D(4, 4); t.filterMode = FilterMode.Point;
        Color[] px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white;
        t.SetPixels(px); t.Apply();
        return square = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    // 上向きの三角（矢じり）
    static Sprite Triangle()
    {
        if (triangle != null) return triangle;
        const int n = 32;
        Texture2D t = new Texture2D(n, n); t.filterMode = FilterMode.Point;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float half = (1f - (float)y / n) * n * 0.5f;
                t.SetPixel(x, y, Mathf.Abs(x - n * 0.5f) <= half ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        t.Apply();
        return triangle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
