using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 近接武器の当たりの演出（画像を使わず、コードで描く）
//
//   PlaySlash：斬った時・斬られた時。小さなドットのかけらが、斬った向きへ散って落ちる
//     ★ 2026-12-26 光る斬り跡の線と丸い光はやめた（開発者「昔作った斬撃エフェクトを使用しないで」）。
//       当たったことは、白く光る・押される（敵）と、HP の弧（自機）で分かる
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
    const int Chips = 5, CriticalChips = 9;
    const float Dot = 1f / 48f;               // コードで描く敵（CodeFigureView）と同じ細かさ
    static readonly Color[] ChipColors = { new Color(0.93f, 0.89f, 0.78f, 1f), new Color(0.78f, 0.68f, 0.52f, 1f), new Color(0.52f, 0.42f, 0.34f, 1f) };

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
        MeleeImpactEffect fx = Create("HitChips", pos);
        int count = critical ? CriticalChips : Chips;
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Rotate(dir, Random.Range(-65f, 65f)) * Random.Range(1.4f, 3.2f) * (critical ? 1.25f : 1f) + Vector2.up * 0.8f;
            fx.AddChip(v, Random.Range(0.18f, 0.32f), i % 3 == 0 ? 3 : 2, ChipColors[i % ChipColors.Length]);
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
        public bool isChip; public Vector2 at;   // かけら：本当の位置（見た目はドットにそろえる）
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

    // かけら：四角いドット。にじませず、消える時もうすくしない
    void AddChip(Vector2 velocity, float life, int dots, Color color)
    {
        SpriteRenderer r = NewRenderer(ChipSprite());
        r.color = color;
        r.transform.localScale = new Vector3(dots * Dot, dots * Dot, 1f);
        pieces.Add(new Piece { r = r, life = life, velocity = velocity, isChip = true, from = color, to = color });
    }

    SpriteRenderer NewRenderer(Sprite sprite)
    {
        GameObject obj = new GameObject("Piece");
        obj.transform.SetParent(transform, false);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        RenderLayers.Set(r, SortingLayer);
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

            if (p.isChip)
            {
                p.velocity += Vector2.down * 9f * dt;
                p.at += p.velocity * dt;
                Vector3 w = transform.position + (Vector3)p.at;
                p.r.transform.position = new Vector3(Mathf.Round(w.x / Dot) * Dot, Mathf.Round(w.y / Dot) * Dot, w.z);
            }
            else if (p.isSpark)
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

    // ━━━ 形（白。色は使う側で付ける。最初に1回だけ作る）━━━
    static Sprite chip, star, ring, line;

    static Sprite ChipSprite() => chip != null ? chip : (chip = Make(1, 1, (x, y) => 1f));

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
