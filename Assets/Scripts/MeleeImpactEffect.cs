using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 近接武器の当たりの演出（画像を使わず、コードで描く）
//
//   PlaySlash：敵を斬った時。細い斬り跡が一瞬走り、火花が斬った向きへ散る
//   PlayParry：弾を防いだ時。白い星形の閃きと小さな輪が弾け、火花が弾き返す向きへ扇状に散る
//
// 以前の斬撃エフェクト（大きな斬撃の絵）は目立ちすぎて見にくかったので、
// 小さく・短く（0.1〜0.3秒）した。強さは下の定数で調整する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class MeleeImpactEffect : MonoBehaviour
{
    const string SortingLayer = "Effect";
    const int SortingOrder = 40;

    // ─── 斬った時 ───
    const float SlashLength = 0.55f;          // 斬り跡の長さ（ユニット。敵の背丈は約1）
    const float SlashLife = 0.14f;
    const int SlashSparks = 6;
    const int CriticalSparks = 11;
    static readonly Color SparkHot = new Color(1f, 0.95f, 0.75f, 1f);    // 火花の芯
    static readonly Color SparkCool = new Color(1f, 0.55f, 0.2f, 1f);    // 消える前の色

    // ─── 防いだ時 ───
    const float ParryFlashSize = 0.38f;
    const float ParryLife = 0.18f;
    const int ParrySparks = 7;
    static readonly Color ParryColor = new Color(0.85f, 0.95f, 1f, 1f);  // 金属に当たった白

    // ━━━ 呼び出し口 ━━━

    // 敵を斬った：pos＝当たった場所、dir＝斬った向き（武器→敵）
    public static void PlaySlash(Vector3 pos, Vector2 dir, WeaponElement element, bool critical)
    {
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        dir.Normalize();
        float scale = critical ? 1.4f : 1f;
        MeleeImpactEffect fx = Create("SlashImpact", pos);

        // 斬り跡：斬った向きに対して斜めに走る細い線（属性の色を少しだけ混ぜる）
        Color tint = Color.Lerp(Color.white, ElementColor(element), 0.3f);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f + Random.Range(-25f, 25f);
        fx.AddPiece(StreakSprite(), Vector3.zero, angle, new Vector2(SlashLength * scale, 0.09f * scale),
            tint, SlashLife, Vector2.zero, 0f, grow: 0.5f);

        // 当たった瞬間の小さな光
        fx.AddPiece(DotSprite(), Vector3.zero, 0f, Vector2.one * 0.22f * scale,
            new Color(1f, 0.95f, 0.85f, 0.9f), 0.07f, Vector2.zero, 0f, grow: 0.3f);

        // 火花：斬った向きを中心に ±60度へ散る
        int count = critical ? CriticalSparks : SlashSparks;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Rotate(dir, Random.Range(-60f, 60f)) * Random.Range(3f, 6f) * (critical ? 1.2f : 1f);
            fx.AddSpark(v, Random.Range(0.18f, 0.3f), Random.Range(0.1f, 0.18f) * scale, SparkHot, SparkCool);
        }
    }

    // 弾を防いだ：pos＝弾の位置、awayDir＝弾き返す向き（武器→弾）
    public static void PlayParry(Vector3 pos, Vector2 awayDir)
    {
        if (awayDir.sqrMagnitude < 0.0001f) awayDir = Vector2.up;
        awayDir.Normalize();
        MeleeImpactEffect fx = Create("ParryImpact", pos);

        // 星形の閃き（少し回りながら消える）
        fx.AddPiece(StarSprite(), Vector3.zero, Random.Range(0f, 45f), Vector2.one * ParryFlashSize,
            ParryColor, 0.12f, Vector2.zero, 180f, grow: 0.4f);

        // 小さな輪が広がる
        fx.AddPiece(RingSprite(), Vector3.zero, 0f, Vector2.one * 0.2f,
            new Color(ParryColor.r, ParryColor.g, ParryColor.b, 0.8f), ParryLife, Vector2.zero, 0f, grow: 2.2f);

        // 火花：弾き返す向きへ扇状に（金属的な白〜黄）
        for (int i = 0; i < ParrySparks; i++)
        {
            Vector2 v = Rotate(awayDir, Random.Range(-50f, 50f)) * Random.Range(2.5f, 4.5f);
            fx.AddSpark(v, Random.Range(0.14f, 0.22f), Random.Range(0.08f, 0.14f),
                Color.white, new Color(1f, 0.85f, 0.45f, 1f));
        }
    }

    // ━━━ 中身 ━━━

    class Piece
    {
        public SpriteRenderer r;
        public float life, time;
        public Vector2 velocity;
        public float spin;
        public float grow;            // 寿命の間に大きくなる割合（0.5なら1.5倍まで）
        public Vector3 baseScale;
        public Color from, to;
        public bool isSpark;
        public float sparkLength;
    }

    readonly System.Collections.Generic.List<Piece> pieces = new System.Collections.Generic.List<Piece>();

    static MeleeImpactEffect Create(string name, Vector3 pos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.position = pos;
        return obj.AddComponent<MeleeImpactEffect>();
    }

    void AddPiece(Sprite sprite, Vector3 offset, float angle, Vector2 size, Color color,
                  float life, Vector2 velocity, float spin, float grow)
    {
        SpriteRenderer r = NewRenderer(sprite);
        r.transform.localPosition = offset;
        r.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        Vector3 s = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
        r.transform.localScale = s;
        r.color = color;
        pieces.Add(new Piece
        {
            r = r, life = life, velocity = velocity, spin = spin, grow = grow,
            baseScale = s, from = color, to = new Color(color.r, color.g, color.b, 0f)
        });
    }

    void AddSpark(Vector2 velocity, float life, float length, Color hot, Color cool)
    {
        SpriteRenderer r = NewRenderer(LineSprite());
        r.color = hot;
        Piece p = new Piece
        {
            r = r, life = life, velocity = velocity, isSpark = true, sparkLength = length,
            from = hot, to = new Color(cool.r, cool.g, cool.b, 0f)
        };
        pieces.Add(p);
        UpdateSpark(p, 0f);
    }

    SpriteRenderer NewRenderer(Sprite sprite)
    {
        GameObject obj = new GameObject("Piece");
        obj.transform.SetParent(transform, false);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = SortingLayer;
        r.sortingOrder = SortingOrder;
        return r;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool alive = false;
        foreach (Piece p in pieces)
        {
            if (p.r == null) continue;
            p.time += dt;
            float k = Mathf.Clamp01(p.time / p.life);
            if (k >= 1f)
            {
                Destroy(p.r.gameObject);
                p.r = null;
                continue;
            }
            alive = true;

            if (p.isSpark)
            {
                // 火花は速く飛び出して、すぐ減速する
                p.velocity *= Mathf.Pow(0.02f, dt);
                p.r.transform.localPosition += (Vector3)(p.velocity * dt);
                UpdateSpark(p, k);
            }
            else
            {
                p.r.transform.localPosition += (Vector3)(p.velocity * dt);
                p.r.transform.Rotate(0f, 0f, p.spin * dt);
                float g = 1f + p.grow * k;
                p.r.transform.localScale = new Vector3(p.baseScale.x * g, p.baseScale.y * g, 1f);
            }
            // 最初は明るく、最後にすっと消える
            p.r.color = Color.Lerp(p.from, p.to, k * k);
        }
        if (!alive) Destroy(gameObject);
    }

    // 火花：飛ぶ向きに細長く、速さに応じて短くなる
    static void UpdateSpark(Piece p, float k)
    {
        Vector2 v = p.velocity;
        float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        p.r.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        float length = p.sparkLength * Mathf.Lerp(1f, 0.3f, k);
        Vector2 size = p.r.sprite.bounds.size;
        p.r.transform.localScale = new Vector3(length / size.x, 0.03f / size.y, 1f);
    }

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    static Color ElementColor(WeaponElement element)
    {
        switch (element)
        {
            case WeaponElement.Magic: return new Color(0.55f, 0.6f, 1f);
            case WeaponElement.Blood: return new Color(1f, 0.35f, 0.3f);
            default: return new Color(0.6f, 1f, 0.6f);
        }
    }

    // ━━━ 形（白。色は使う側で付ける。最初に1回だけ作る）━━━
    static Sprite streak, dot, star, ring, line;

    // 斬り跡：中央が太く両端が細い、横長の線
    static Sprite StreakSprite() => streak != null ? streak : (streak = Make(64, 16, (x, y) =>
    {
        float u = Mathf.Abs(x * 2f - 1f);            // 0=中央, 1=端
        float half = Mathf.Lerp(0.45f, 0.05f, u);    // 太さ（端ほど細い）
        float d = Mathf.Abs(y * 2f - 1f);
        return Mathf.Clamp01((half - d) / 0.12f) * (1f - u * u * 0.5f);
    }));

    // 小さな光の点（やわらかい円）
    static Sprite DotSprite() => dot != null ? dot : (dot = Make(32, 32, (x, y) =>
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f)) * 2f;
        return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d);
    }));

    // 星形の閃き：縦横の細い光の筋＋中心の光
    static Sprite StarSprite() => star != null ? star : (star = Make(48, 48, (x, y) =>
    {
        float dx = Mathf.Abs(x - 0.5f) * 2f, dy = Mathf.Abs(y - 0.5f) * 2f;
        float h = Mathf.Clamp01(1f - dx) * Mathf.Clamp01(1f - dy * 9f);
        float v = Mathf.Clamp01(1f - dy) * Mathf.Clamp01(1f - dx * 9f);
        float c = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.5f);
        return Mathf.Clamp01(Mathf.Max(h, v) + c);
    }));

    // 細い輪
    static Sprite RingSprite() => ring != null ? ring : (ring = Make(64, 64, (x, y) =>
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f)) * 2f;
        return Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.1f);
    }));

    // 火花の線（横長。先端がやわらかい）
    static Sprite LineSprite() => line != null ? line : (line = Make(16, 4, (x, y) =>
    {
        float u = Mathf.Abs(x * 2f - 1f);
        return Mathf.Clamp01(1f - u * u);
    }));

    static Sprite Make(int w, int h, System.Func<float, float, float> alpha)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "MeleeImpact"
        };
        Color[] px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color(1f, 1f, 1f, alpha((x + 0.5f) / w, (y + 0.5f) / h));
        tex.SetPixels(px);
        tex.Apply();
        // 1ユニット＝横幅（大きさは使う側で合わせる）
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
    }
}
