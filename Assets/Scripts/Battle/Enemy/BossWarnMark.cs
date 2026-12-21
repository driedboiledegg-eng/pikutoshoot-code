using UnityEngine;

// ★ 2026-12-20 ボスの技の予告の共通の形（開発者「ボスの攻撃がわかりにくい」→ docs/BOSS_READABILITY_PLAN.md 案 E）。
//   地面に赤いドットの形を出す。外の縁（点線）で届く所、中身が根元から先へ windup 秒で満ちる。
//   点滅はだんだん速く、満ちた瞬間に白く光る。技を放つ所で Close（決まり「予告は発動で消える」）。来なければ満ちてから 0.6 秒で閉じる
//   形：Line（ボスから相手への線。太さ＝当たる幅）・Fan（扇。薙ぎ払い）。輪は SkillRangeMark.SpawnWarn を赤で使う（BossTell.Ring）
//   線・扇は持ち主（from）と相手（to）について行く。Lock を呼ぶとそこで向きが止まる
public class BossWarnMark : MonoBehaviour
{
    public static readonly Color Red = new Color(1f, 0.24f, 0.16f, 1f);
    const int PPU = 16;
    const float Open = 0.15f, CloseTime = 0.18f;

    enum Shape { Line, Fan }
    Shape shape;
    SpriteRenderer edge, fill;
    Transform from, to;
    Vector3 fixedDir = Vector3.right;
    float length, width, angle, windup, t, closeAt = -1f, flashAt = -1f;
    bool locked, flashed;
    Color color;

    // ボスから相手への線（長さはその時の距離＋extra。maxLength で止める）
    public static BossWarnMark Line(Transform from, Transform to, float width, float windup, float extra = 0.6f, float maxLength = 12f, Color? color = null)
    {
        if (from == null) return null;
        float len = to != null ? Mathf.Min(maxLength, Vector2.Distance(from.position, to.position) + extra) : maxLength;
        BossWarnMark m = Build(Shape.Line, from, to, len, width, 0f, windup, color ?? Red);
        return m;
    }

    // 扇（根元＝from、半径 radius、開き angleDeg）
    public static BossWarnMark Fan(Transform from, Transform to, float radius, float angleDeg, float windup, Color? color = null)
        => from == null ? null : Build(Shape.Fan, from, to, radius, 0f, angleDeg, windup, color ?? Red);

    static BossWarnMark Build(Shape s, Transform from, Transform to, float length, float width, float angle, float windup, Color color)
    {
        GameObject g = new GameObject(s == Shape.Line ? "BossWarnLine" : "BossWarnFan");
        BossWarnMark m = g.AddComponent<BossWarnMark>();
        m.shape = s; m.from = from; m.to = to; m.length = length; m.width = width; m.angle = angle;
        m.windup = Mathf.Max(0.1f, windup); m.color = color;
        Texture2D edgeTex, fillTex;
        if (s == Shape.Line) { edgeTex = LineTex(length, width, true); fillTex = LineTex(length, width, false); }
        else { edgeTex = FanTex(length, angle, true); fillTex = FanTex(length, angle, false); }
        // 根元が絵の左の真ん中（線）・扇の要（扇）。どちらも右向きに描く
        Vector2 pivot = s == Shape.Line ? new Vector2(0f, 0.5f) : new Vector2(0f, 0.5f);
        m.fill = MakeSr(g.transform, "Fill", Sprite.Create(fillTex, new Rect(0, 0, fillTex.width, fillTex.height), pivot, PPU), 1);
        m.edge = MakeSr(g.transform, "Edge", Sprite.Create(edgeTex, new Rect(0, 0, edgeTex.width, edgeTex.height), pivot, PPU), 2);
        m.Place();
        m.Apply(0f);
        return m;
    }

    static SpriteRenderer MakeSr(Transform parent, string name, Sprite sprite, int order)
    {
        GameObject o = new GameObject(name);
        o.transform.SetParent(parent, false);
        SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        RenderLayers.Set(sr, "Shadow");
        sr.sortingOrder = order;
        return sr;
    }

    public void Lock() { if (!locked) { locked = true; fixedDir = Dir(); } }
    public void Close() { if (closeAt < 0f) closeAt = t; }

    Vector3 Dir()
    {
        if (locked) return fixedDir;
        if (from == null || to == null) return fixedDir;
        Vector3 d = to.position - from.position; d.z = 0f;
        if (d.sqrMagnitude < 0.0001f) return fixedDir;
        return fixedDir = d.normalized;
    }

    void Place()
    {
        if (from == null) return;
        Vector3 p = from.position; p.z = 0f;
        transform.position = p;
        Vector3 d = Dir();
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    void LateUpdate()
    {
        t += Time.deltaTime;
        if (from == null && closeAt < 0f) Close();
        if (closeAt < 0f && t > windup + 0.6f) Close();
        Place();
        Apply(Mathf.Clamp01(t / windup));
        if (closeAt >= 0f && t - closeAt >= CloseTime) Destroy(gameObject);
    }

    void Apply(float k)
    {
        float open = Mathf.Clamp01(t / Open);
        float close = closeAt >= 0f ? 1f - Mathf.Clamp01((t - closeAt) / CloseTime) : 1f;
        float a = open * close;
        // 点滅：だんだん速く
        float rate = Mathf.Lerp(3f, 12f, k);
        float blink = 0.75f + 0.25f * Mathf.Sin(t * rate * Mathf.PI * 2f);
        if (k >= 1f && !flashed) { flashed = true; flashAt = t; }
        float white = flashAt >= 0f ? Mathf.Clamp01(1f - (t - flashAt) / 0.2f) : 0f;
        Color e = Color.Lerp(color, Color.white, 0.25f + 0.5f * white); e.a = 0.95f * a * blink;
        edge.color = e;
        Color f = Color.Lerp(color, Color.white, 0.6f * white); f.a = (0.22f + 0.28f * k) * a;
        fill.color = f;
        // 中身が根元から先へ満ちる
        float grow = Mathf.SmoothStep(0f, 1f, k);
        fill.transform.localScale = shape == Shape.Line ? new Vector3(Mathf.Max(0.02f, grow), 1f, 1f) : Vector3.one * Mathf.Max(0.02f, grow);
    }

    // ─── 絵（ドット）───
    static Texture2D NewTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Color32[] clear = new Color32[w * h];
        tex.SetPixels32(clear);
        return tex;
    }

    // 線：縁＝上下の点線と先の縁・中身＝まばらなドット（2 マスおき）
    static Texture2D LineTex(float length, float width, bool edge)
    {
        int w = Mathf.Max(4, Mathf.RoundToInt(length * PPU)), h = Mathf.Max(4, Mathf.RoundToInt(width * PPU));
        Texture2D tex = NewTex(w, h);
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                bool on;
                if (edge)
                {
                    bool side = y == 0 || y == h - 1;
                    bool tip = x >= w - 2;
                    on = (side && (x / 3) % 2 == 0) || (tip && (y / 2) % 2 == 0);
                }
                else on = (x + y) % 3 == 0 || (y > 0 && y < h - 1 && x % 2 == 0 && y % 2 == 0);
                if (on) tex.SetPixel(x, y, Color.white);
            }
        tex.Apply();
        return tex;
    }

    // 扇：右向き、要が左の真ん中。縁＝弧の点線と両端の線・中身＝まばらなドット
    static Texture2D FanTex(float radius, float angleDeg, bool edge)
    {
        int r = Mathf.Max(4, Mathf.RoundToInt(radius * PPU));
        int w = r + 1, h = 2 * r + 1;
        Texture2D tex = NewTex(w, h);
        float half = angleDeg * 0.5f * Mathf.Deg2Rad;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                float dx = x, dy = y - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > r) continue;
                float a = Mathf.Atan2(dy, dx);
                if (Mathf.Abs(a) > half) continue;
                bool on;
                if (edge)
                {
                    bool arc = d > r - 1.5f;
                    bool rim = Mathf.Abs(Mathf.Abs(a) - half) * d < 1.2f;
                    on = (arc && ((int)(a * r) / 3) % 2 == 0) || (rim && ((int)d / 3) % 2 == 0);
                }
                else on = (x + y) % 3 == 0;
                if (on) tex.SetPixel(x, y, Color.white);
            }
        tex.Apply();
        return tex;
    }
}
