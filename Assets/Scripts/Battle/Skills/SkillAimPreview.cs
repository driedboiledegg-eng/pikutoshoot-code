using UnityEngine;

// ★ スキルの狙いの補助（2026-10-23）。スキルを選んでいる間だけ出す
//   ・Lane：使い手から、狙った向きへ、届く所までの帯＋先の矢じり（猪の突進・狐の化かしの向き）
//   ・Circle：効く範囲の円（祈りの灯・遠吠え・号令など）。地面にうっすら塗った円＋縁の輪
//   位置は毎フレーム使い手について行く
public class SkillAimPreview : MonoBehaviour
{
    // ★ 2026-11-13 帯は何本も出せる（化かしの分身の数・Lv3 の2頭の猪）。1本目が基準の向き、ほかは angleOffsets の分だけ回した向き
    class Lane { public SpriteRenderer body, head, disk, ring; }
    readonly System.Collections.Generic.List<Lane> lanes = new System.Collections.Generic.List<Lane>();
    float[] offsets = { 0f };
    Vector3[] origins;          // ★ 2026-11-14 帯ごとの出どころ（使い手からのずれ。null なら使い手の位置）
    bool toTarget;              // ★ 帯ごとに、出どころから target へ向ける（幻猪：魔法陣から指の所へ）
    Vector3 target;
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
        p.EnsureLanes(1);
        p.Hide();
        return p;
    }

    void EnsureLanes(int n)
    {
        while (lanes.Count < n)
        {
            Lane l = new Lane();
            l.body = MakeSr("Lane", Square(), 4);
            l.head = MakeSr("Head", Triangle(), 4);
            l.disk = MakeSr("Disk", SkillFx.Glow ?? Square(), 3);
            l.ring = MakeSr("Ring", SkillFx.Ring ?? Square(), 4);
            lanes.Add(l);
        }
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
    //   angleOffsets：帯を何本も出す時の、基準の向きからの角度（度）。null なら1本
    public void ShowLane(Transform from, Vector2 direction, float len, float w, bool endCircle = false, float endRadius = 0f, float[] angleOffsets = null)
    {
        follow = from; lane = true; circle = endCircle; circleAtEnd = endCircle;
        length = len; width = w; radius = endRadius;
        offsets = angleOffsets != null && angleOffsets.Length > 0 ? angleOffsets : new[] { 0f };
        origins = null; toTarget = false;
        EnsureLanes(offsets.Length);
        if (direction.sqrMagnitude > 0.0001f) dir = direction.normalized;
        gameObject.SetActive(true);
        Apply();
    }

    public void ShowCircle(Transform from, float r)
    {
        follow = from; lane = false; circle = true; circleAtEnd = false; radius = r;
        offsets = new[] { 0f }; origins = null; toTarget = false;
        gameObject.SetActive(true);
        Apply();
    }

    // ★ 2026-11-14 出どころをずらした帯を何本も出し、それぞれ狙った所（ワールド）へ向ける（幻猪：後ろの魔法陣から指の所へ）
    public void ShowLanesTo(Transform from, Vector3[] originOffsets, Vector3 worldTarget, float len, float w)
    {
        follow = from; lane = true; circle = false; circleAtEnd = false;
        length = len; width = w;
        origins = originOffsets != null && originOffsets.Length > 0 ? originOffsets : new[] { Vector3.zero };
        offsets = new float[origins.Length];
        toTarget = true; target = worldTarget;
        EnsureLanes(origins.Length);
        gameObject.SetActive(true);
        Apply();
    }
    public void SetTarget(Vector3 worldTarget) { target = worldTarget; toTarget = true; Apply(); }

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
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);

        for (int i = 0; i < lanes.Count; i++)
        {
            Lane l = lanes[i];
            bool on = i < offsets.Length;
            Vector3 o = follow.position + (origins != null && i < origins.Length ? origins[i] : Vector3.zero);
            Vector2 d = on ? Rotate(dir, offsets[i]) : dir;
            if (toTarget) { Vector2 td = target - o; if (td.sqrMagnitude > 0.0001f) d = td.normalized; }
            bool showLane = on && lane;
            // 円は、帯の先なら帯ごと、使い手の周りなら1本目だけ
            bool showCircle = on && circle && (circleAtEnd || i == 0);

            l.body.gameObject.SetActive(showLane);
            l.head.gameObject.SetActive(showLane);
            if (showLane)
            {
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                float bodyLen = Mathf.Max(0.1f, length - width);
                l.body.transform.position = o + (Vector3)(d * bodyLen * 0.5f);
                l.body.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                l.body.transform.localScale = new Vector3(bodyLen, width, 1f);
                l.body.color = SkillFx.A(color, 0.28f * pulse);
                l.head.transform.position = o + (Vector3)(d * (bodyLen + width * 0.5f));
                l.head.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
                l.head.transform.localScale = new Vector3(width * 1.6f, width, 1f);
                l.head.color = SkillFx.A(color, 0.6f * pulse);
            }

            l.disk.gameObject.SetActive(showCircle);
            l.ring.gameObject.SetActive(showCircle);
            if (showCircle)
            {
                Vector3 c = circleAtEnd ? o + (Vector3)(d * length) : o;
                l.disk.transform.position = c;
                l.ring.transform.position = c;
                SkillFx.SetDiameter(l.disk, radius * 2.2f);
                SkillFx.SetDiameter(l.ring, radius * 2f / PixelRing.LineAt);   // ★ 2026-12-09 ドットの輪の線が、ちょうど届く範囲に来るように
                l.disk.color = SkillFx.A(color, 0.22f * pulse);
                l.ring.color = SkillFx.A(color, 0.8f * pulse);
            }
        }
    }

    public static Vector2 Rotate(Vector2 v, float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        return new Vector2(v.x * Mathf.Cos(r) - v.y * Mathf.Sin(r), v.x * Mathf.Sin(r) + v.y * Mathf.Cos(r));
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
