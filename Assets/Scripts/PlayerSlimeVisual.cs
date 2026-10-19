using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤー（魔王）の見た目：なんにでもなれるスライム（2026-10-19、開発者のラフをもとに）
//
// ・コア：明るい赤の丸い球に、濃い赤のワンポイント。心臓のように2回ずつ脈打つ。
// ・体：スライムがコアを覆おうとして、頑張って動き回る。コアはよくのぞく。
//       スライムはコア全体に広がるが、あちこちに穴が開いて（3つ、場所はさまよう）赤いコアが見える。
//       ねばっとした体の頭は、いちばん開いている穴へ向かって這い、覆いに行く（覆うと、また別の所が開く）。
//       頭がコアの上をあちこちへ動き、体がそれを追う（つながった玉をなめらかにくっつけて、1つの形にする）。
//       ときどきコアの縁からはみ出し、触手のように伸びては戻る。全体が息をするように伸び縮みし、動くと伸び、
//       攻撃を受けると大きく波打つ。コアとの境目は明るい青紫に光り、体には濃い斑点がある。
// ・靄：紫の靄が立ちのぼり（動くと後ろに残る）、足元に薄く広がる。
// ・炎：神秘的な水色の炎（鬼火）がいくつか周りを漂い、足元を水色に照らす。
// 絵はコードでドット絵として描く（1ドット＝1/32ユニット。ドット絵らしく12コマ/秒で描き直す）。
// 付けると、元の1枚絵（同じ GameObject の SpriteRenderer）は隠す。PlayerController が自動で付ける。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PlayerSlimeVisual : MonoBehaviour
{
    const int Size = 48;              // 体を描く範囲（ドット）
    const float PixelsPerUnit = 32f;

    [Header("=== 体 ===")]
    [Tooltip("コアの半径（ドット）")]
    public float coreRadius = 9f;
    [Tooltip("スライムの太さ（倍率）")]
    public float slimeThickness = 1f;
    [Tooltip("スライムが這い回る速さ（倍率）")]
    public float crawlSpeed = 1f;
    [Tooltip("息をするように縦横に伸び縮みする強さ")]
    public float breatheAmount = 0.07f;
    [Tooltip("触手のように伸びる長さ（ドット）と、その間隔（秒）")]
    public float podLength = 8f;
    public float podInterval = 2.4f;
    [Tooltip("コアがのぞく穴の開きやすさ（0＝開かない、1＝いつも開く）")]
    [Range(0f, 1f)] public float coreReveal = 0.55f;
    [Tooltip("1秒に描き直す回数（ドット絵らしく、少なめ）")]
    public float framesPerSecond = 12f;
    [Tooltip("動いた時に伸びる強さ")]
    public float moveStretch = 0.2f;

    [Header("=== 靄 ===")]
    public Color mistColor = new Color(0.24f, 0.07f, 0.38f, 0.5f);
    public float mistRate = 7f;

    [Header("=== 水色の炎 ===")]
    [Min(0)] public int flameCount = 4;
    [Tooltip("体の中心から炎までの距離（ユニット）")]
    public Vector2 flameDistance = new Vector2(0.6f, 0.95f);
    [Tooltip("炎が足元を照らす光の濃さ")]
    [Range(0f, 1f)] public float flameLight = 0.22f;

    // 色
    static readonly Color32[] CoreColors =
    {
        new Color32(0x8a, 0x08, 0x10, 0xff), new Color32(0xd8, 0x14, 0x1c, 0xff), new Color32(0xff, 0x30, 0x2a, 0xff),
        new Color32(0xff, 0x6a, 0x50, 0xff), new Color32(0xff, 0xb0, 0x90, 0xff),
    };
    static readonly Color32 Spot = new Color32(0x80, 0x06, 0x14, 0xff);
    static readonly Color32 Outline = new Color32(0x06, 0x02, 0x2a, 0xff);
    static readonly Color32[] SlimeColors =
    {
        new Color32(0x0a, 0x05, 0x48, 0xff), new Color32(0x12, 0x0a, 0x6e, 0xff),
        new Color32(0x1a, 0x10, 0x8c, 0xff), new Color32(0x26, 0x1a, 0xa8, 0xff),
    };
    static readonly Color32[] Rim = { new Color32(0x46, 0x3a, 0xe0, 0xff), new Color32(0x62, 0x56, 0xff, 0xff) };
    static readonly Color32[] FlameColors =
    {
        new Color32(0x10, 0x6c, 0x9a, 200), new Color32(0x22, 0xb8, 0xe0, 235),
        new Color32(0x6c, 0xf2, 0xff, 0xff), new Color32(0xd8, 0xff, 0xff, 0xff),
    };
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    // スライムの体：頭から尾へつながる玉（半径はドット）。間隔を保って頭を追いかける
    static readonly float[] NodeRadii = { 4.6f, 6.0f, 6.6f, 6.4f, 5.6f, 4.6f };
    const float NodeSpacing = 4f;

    SpriteRenderer original;
    SpriteRenderer bodyRenderer;
    Transform visual;
    Texture2D texture;
    Color32[] pixels;
    readonly bool[] slimeMask = new bool[Size * Size];
    readonly float[] thickness = new float[Size * Size];   // 体（玉）の濃さ。厚い所ほど明るく塗る
    const int HoleCount = 3;
    readonly Vector3[] holes = new Vector3[HoleCount];      // 穴：x, y（ドット）, 開き具合（0〜1）
    readonly bool[] coreMask = new bool[Size * Size];
    readonly Vector2[] nodes = new Vector2[6];   // 体の玉の位置（コアの中心から、ドット）
    float headAngle, headAngularSpeed;
    ParticleSystem mist, haze;

    float time, redrawTimer;
    float hitWobble;                 // 攻撃を受けた時の波打ち（1→0）
    Vector3 lastPosition;
    Vector2 smoothVelocity;
    PlayerController player;

    void Awake()
    {
        original = GetComponent<SpriteRenderer>();
        if (original != null) original.enabled = false;

        visual = new GameObject("SlimeVisual").transform;
        visual.SetParent(transform, false);
        bodyRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
        RenderLayers.Set(bodyRenderer, "Player");
        bodyRenderer.sortingOrder = original != null ? original.sortingOrder : 1;

        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "PlayerSlime"
        };
        pixels = new Color32[Size * Size];
        bodyRenderer.sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), PixelsPerUnit);

        mist = CreateMist(false);
        haze = CreateMist(true);
        CreateFlames();

        player = GetComponent<PlayerController>();
        if (player != null) player.OnDamaged += OnDamaged;

        lastPosition = transform.position;
        InitSlime();
        Redraw();
    }

    void OnDestroy()
    {
        if (player != null) player.OnDamaged -= OnDamaged;
        if (original != null) original.enabled = true;
        if (visual != null) Destroy(visual.gameObject);
        if (texture != null) Destroy(texture);
    }

    void OnDamaged() => hitWobble = 1f;

    void LateUpdate()
    {
        // 親の大きさ（プレイヤーは0.7倍など）を打ち消して、1ドット＝1/32ユニットにそろえる
        float parentScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), 0.0001f);
        visual.localScale = Vector3.one / parentScale;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 止まっている間は動かさない
        time += dt;
        hitWobble = Mathf.MoveTowards(hitWobble, 0f, dt * 2.5f);

        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        smoothVelocity = Vector2.Lerp(smoothVelocity, (Vector2)delta / dt, 1f - Mathf.Exp(-8f * dt));

        if (original != null) bodyRenderer.color = original.color;   // 元の絵に色を付ける処理（点滅など）があれば引き継ぐ

        StepSlime(dt);
        UpdateFlames(dt);

        redrawTimer -= dt;
        if (redrawTimer <= 0f)
        {
            redrawTimer = 1f / Mathf.Max(framesPerSecond, 1f);
            Redraw();
        }
    }

    // ━━━ スライムを這わせる ━━━
    //   頭：向きの速さがなめらかに変わり（ときどき逆へ）、コアの中心からの距離も変わる → コアの上をあちこちへ
    //   体：前の玉から一定の間隔を保つ所へ、ねばっと遅れて付いていく。コアから離れすぎない（まとわりつく）
    void StepSlime(float dt)
    {
        float t = time * crawlSpeed;
        UpdateHoles(time);

        // 頭は、いちばん開いている穴へ向かう（覆いに行く）。開いている穴が無ければ、気ままに這う
        Vector3 best = holes[0];
        for (int h = 1; h < HoleCount; h++) if (holes[h].z > best.z) best = holes[h];
        float target;
        if (best.z > 0.2f)
        {
            float diff = Mathf.DeltaAngle(headAngle * Mathf.Rad2Deg, Mathf.Atan2(best.y, best.x) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            target = Mathf.Clamp(diff * 3f, -3.5f, 3.5f);
        }
        else
            target = (ValueNoise(t * 0.35f + 3f) - 0.5f) * 3.2f;
        headAngularSpeed += (target - headAngularSpeed) * Mathf.Min(1f, dt * 2.5f);
        headAngle += headAngularSpeed * crawlSpeed * dt;
        float headDistance = coreRadius * (0.5f + 0.5f * ValueNoise(t * 0.27f + 11f));
        nodes[0] = new Vector2(Mathf.Cos(headAngle), Mathf.Sin(headAngle)) * headDistance;

        float follow = Mathf.Min(1f, dt * 6f * crawlSpeed);
        float limit = coreRadius * 1.2f;
        for (int i = 1; i < nodes.Length; i++)
        {
            Vector2 away = nodes[i] - nodes[i - 1];
            if (away.sqrMagnitude < 0.0001f) away = -nodes[i - 1].normalized;
            Vector2 goal = nodes[i - 1] + away.normalized * NodeSpacing;
            nodes[i] = Vector2.Lerp(nodes[i], goal, follow);
            if (nodes[i].magnitude > limit) nodes[i] = nodes[i].normalized * limit;
        }
    }

    // 穴：それぞれ、ゆっくり変わるノイズで開いたり閉じたりし、場所はコアの上をさまよう
    void UpdateHoles(float t)
    {
        float start = 1f - Mathf.Clamp01(coreReveal) * 1.4f;
        for (int h = 0; h < HoleCount; h++)
        {
            float open = coreReveal <= 0f ? 0f
                : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((ValueNoise(t * 0.45f + 50f + h * 17.3f) - start) / 0.2f));
            float angle = t * 0.3f * (h % 2 == 0 ? -1f : 1f) + ValueNoise(t * 0.2f + 70f + h * 9f) * 6f + h * 2.1f;
            float distance = coreRadius * (0.25f + 0.35f * ValueNoise(t * 0.15f + 90f + h));
            holes[h] = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, open);
        }
    }

    void InitSlime()
    {
        for (int i = 0; i < nodes.Length; i++)
            nodes[i] = new Vector2(Mathf.Cos(-i * 0.5f), Mathf.Sin(-i * 0.5f)) * coreRadius * 0.6f;
    }

    // ━━━ 体とコアを描く ━━━
    void Redraw()
    {
        float t = time;
        float c = Size / 2f;
        float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5.5f)), 6f)
                   + 0.6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5.5f - 0.9f)), 6f);
        float rc = coreRadius * (1f + 0.04f * beat);

        // 息をするように伸び縮み。攻撃を受けた直後は大きく
        float breathe = Mathf.Sin(t * 2f) * (1f + hitWobble * 1.5f);
        float sx = 1f + breatheAmount * breathe, sy = 1f - breatheAmount * breathe;

        // 動く方へ伸びる（体積は保つ）
        float speed = smoothVelocity.magnitude;
        Vector2 dir = speed > 0.01f ? smoothVelocity / speed : Vector2.up;
        float elong = 1f + moveStretch * Mathf.Clamp01(speed / 4f);
        float sq = Mathf.Sqrt(elong);

        // 触手：一定の間隔で、頭か尾がコアの外へ伸びて戻る
        float cycle = t / Mathf.Max(podInterval, 0.1f);
        int k = Mathf.FloorToInt(cycle);
        float phase = cycle - k;
        float podAmp = phase < 0.8f ? Sq(Mathf.Sin(phase / 0.8f * Mathf.PI)) : 0f;
        Vector2 podBase = Hash(k) < 0.5f ? nodes[nodes.Length - 1] : nodes[0];
        Vector2 podDir = podBase.sqrMagnitude > 0.01f ? podBase.normalized : Vector2.up;
        Vector2 podTip = podBase + podDir * podLength * podAmp;
        Vector2 podMid = podBase + podDir * podLength * 0.5f * podAmp;
        float podTipR = 3.2f * (0.3f + 0.7f * podAmp), podMidR = 4f * (0.3f + 0.7f * podAmp);

        float coverR = coreRadius * 1.22f;   // コア全体に広がる部分（コアより一回り大きく）

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                float along = dx * dir.x + dy * dir.y;
                float px = dx - dir.x * along, py = dy - dir.y * along;
                along /= elong;
                dx = (px * sq + dir.x * along) / sx;
                dy = (py * sq + dir.y * along) / sy;

                coreMask[i] = dx * dx + dy * dy < rc * rc;

                // つながった玉をなめらかにくっつける（メタボール）。縁はでこぼこ
                float field = 0f;
                for (int n = 0; n < nodes.Length; n++)
                {
                    float rr = NodeRadii[n] * slimeThickness * (1f + 0.12f * Mathf.Sin(t * 2.1f + n * 1.3f));
                    field += Blob(dx - nodes[n].x, dy - nodes[n].y, rr);
                }
                if (podAmp > 0f)
                {
                    field += Blob(dx - podTip.x, dy - podTip.y, podTipR * slimeThickness);
                    field += Blob(dx - podMid.x, dy - podMid.y, podMidR * slimeThickness);
                }
                thickness[i] = field;

                // コア全体に広がる部分を足し、穴の所は引く
                float c2 = (dx * dx + dy * dy) / (coverR * coverR);
                if (c2 < 1f) field += (1f - c2 * c2 * c2) * 0.9f;
                for (int h = 0; h < HoleCount; h++)
                    if (holes[h].z > 0f)
                        field -= Blob(dx - holes[h].x, dy - holes[h].y, coreRadius * (0.35f + 0.35f * holes[h].z)) * 2.4f * holes[h].z;

                float threshold = 0.3f + (0.22f + hitWobble * 0.25f) * (ValueNoise2(x * 0.6f + t * 0.8f, y * 0.6f - t * 0.5f) - 0.5f);
                slimeMask[i] = field > threshold;
            }
        }

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                if (!Solid(x, y)) { pixels[i] = Clear; continue; }
                if (!Solid(x + 1, y) || !Solid(x - 1, y) || !Solid(x, y + 1) || !Solid(x, y - 1)) { pixels[i] = Outline; continue; }

                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                if (slimeMask[i])
                {
                    // コアとの境目（穴の縁）は明るい青紫（2ドット）。外側の縁は輪郭のまま
                    if (BordersCore(x, y, 1)) { pixels[i] = Rim[1]; continue; }
                    if (BordersCore(x, y, 2)) { pixels[i] = Rim[0]; continue; }
                    // 体（玉）の厚い所ほど明るく、盛り上がって見える。左上が明るい。濃い斑点がゆっくり流れる
                    float v = 1f + Mathf.Min(1.2f, thickness[i] * 1.4f) + (-dx * 0.5f + dy * 0.7f) / coreRadius * 0.7f;
                    Color32 col = SlimeColors[Mathf.Clamp((int)v, 0, SlimeColors.Length - 1)];
                    float n = ValueNoise2(x * 0.45f + t * 0.3f, y * 0.45f - t * 0.2f);
                    if (n > 0.7f) col = n > 0.82f ? Outline : SlimeColors[0];
                    pixels[i] = col;
                    continue;
                }

                // コア：左上が明るい赤い球。縁は濃い。濃い赤のワンポイントがゆっくり巡る
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float l = 1f - r / rc;
                float highlight = (-dx * 0.6f + dy * 0.8f) / rc;
                Color32 core = CoreColors[Mathf.Clamp((int)(1.7f + highlight * 1.6f + l * 0.8f), 0, CoreColors.Length - 1)];
                if (r > rc - 1f) core = CoreColors[0];
                float sa = t * 0.3f;
                float ex = dx - Mathf.Cos(sa) * 4f, ey = dy - Mathf.Sin(sa) * 4f;
                if (ex * ex / 4f + ey * ey / 6f < 1f) core = Spot;
                if (beat > 0.6f && l > 0.55f && core.r > 0xc0) core = CoreColors[4];   // 脈打つ時、一瞬明るく
                pixels[i] = core;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    // 玉1つ分の濃さ（中心で1、半径で0。外は0）
    static float Blob(float dx, float dy, float r)
    {
        float q = 1f - (dx * dx + dy * dy) / (r * r);
        return q > 0f ? q * q : 0f;
    }

    bool IsSlime(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size && slimeMask[y * Size + x];
    bool Solid(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size && (slimeMask[y * Size + x] || coreMask[y * Size + x]);

    // step ドット先の上下左右に、スライムでないコアがあるか（穴の縁）
    bool BordersCore(int x, int y, int step) =>
        (!IsSlime(x + step, y) && Solid(x + step, y)) || (!IsSlime(x - step, y) && Solid(x - step, y)) ||
        (!IsSlime(x, y + step) && Solid(x, y + step)) || (!IsSlime(x, y - step) && Solid(x, y - step));

    // なめらかな2次元のノイズ（0〜1）
    static float ValueNoise2(float x, float y)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(xi * 73856093 ^ yi * 19349663), b = Hash((xi + 1) * 73856093 ^ yi * 19349663);
        float c = Hash(xi * 73856093 ^ (yi + 1) * 19349663), d = Hash((xi + 1) * 73856093 ^ (yi + 1) * 19349663);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Sq(float v) => v * v;

    static float Hash(int i)
    {
        unchecked
        {
            uint h = (uint)i * 374761393u + 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }
    }

    // なめらかな1次元のノイズ（0〜1）
    static float ValueNoise(float x)
    {
        int i = Mathf.FloorToInt(x);
        float f = x - i;
        f = f * f * (3f - 2f * f);
        return Mathf.Lerp(Hash(i), Hash(i + 1), f);
    }

    // ━━━ 水色の炎（鬼火）━━━
    // 丸い火の玉から、ゆらぐ炎の舌が上へ伸びる（8コマ）。周りを漂い、現れては消える。足元を水色に照らす
    const int FlameW = 9, FlameH = 14, FlameFrames = 8;
    static Sprite[] flameSprites;
    static Sprite lightSprite;

    class Flame
    {
        public SpriteRenderer sprite, light;
        public float angle, distance, life, age, frameOffset, bob;
    }
    readonly List<Flame> flames = new List<Flame>();

    void CreateFlames()
    {
        EnsureFlameSprites();
        for (int i = 0; i < flameCount; i++)
        {
            Flame f = new Flame();
            f.sprite = new GameObject("BlueFlame").AddComponent<SpriteRenderer>();
            f.sprite.transform.SetParent(visual, false);
            f.sprite.sprite = flameSprites[0];
            RenderLayers.Set(f.sprite, "Player");

            f.light = new GameObject("BlueFlameLight").AddComponent<SpriteRenderer>();
            f.light.transform.SetParent(visual, false);
            f.light.sprite = lightSprite;
            RenderLayers.Set(f.light, "Shadow");
            f.light.sortingOrder = 8;

            Respawn(f, i);
            f.age = f.life * i / Mathf.Max(flameCount, 1);   // 最初から、ばらばらの時期にしておく
            flames.Add(f);
        }
    }

    void Respawn(Flame f, int seed)
    {
        f.angle = Random.Range(0f, Mathf.PI * 2f);
        f.distance = Random.Range(flameDistance.x, flameDistance.y);
        f.life = Random.Range(2.6f, 4.2f);
        f.age = 0f;
        f.frameOffset = Random.Range(0f, FlameFrames);
        f.bob = Random.Range(0f, Mathf.PI * 2f);
    }

    void UpdateFlames(float dt)
    {
        for (int i = 0; i < flames.Count; i++)
        {
            Flame f = flames[i];
            f.age += dt;
            if (f.age >= f.life) Respawn(f, i);

            float u = f.age / f.life;
            float fade = Mathf.Clamp01(Mathf.Min(u / 0.25f, (1f - u) / 0.3f));   // ふわっと現れ、ふっと消える
            f.angle += dt * 0.35f;                                               // ゆっくり周りを巡る
            float rise = u * 0.35f;                                              // 少しずつ昇る
            Vector2 pos = new Vector2(Mathf.Cos(f.angle) * f.distance,
                                      Mathf.Sin(f.angle) * f.distance * 0.75f + rise + 0.08f * Mathf.Sin(time * 2.2f + f.bob));
            // ドットの位置をそろえる
            pos.x = Mathf.Round(pos.x * PixelsPerUnit) / PixelsPerUnit;
            pos.y = Mathf.Round(pos.y * PixelsPerUnit) / PixelsPerUnit;

            f.sprite.transform.localPosition = pos;
            f.sprite.sprite = flameSprites[(int)(time * 8f + f.frameOffset) % FlameFrames];
            f.sprite.color = new Color(1f, 1f, 1f, fade);
            // 体より下（手前）にある炎は体の前、上（奥）にある炎は体の後ろ
            f.sprite.sortingOrder = bodyRenderer.sortingOrder + (pos.y < 0f ? 2 : -2);

            f.light.transform.localPosition = new Vector3(pos.x, pos.y - 0.15f, 0f);
            float flicker = 0.85f + 0.15f * Mathf.Sin(time * 11f + f.bob * 3f);
            f.light.color = new Color(0.35f, 0.9f, 1f, flameLight * fade * flicker);
        }
    }

    static void EnsureFlameSprites()
    {
        if (flameSprites != null && flameSprites[0] != null) return;

        flameSprites = new Sprite[FlameFrames];
        for (int frame = 0; frame < FlameFrames; frame++)
        {
            float t = frame / 8f;
            Texture2D tex = NewTexture(FlameW, FlameH, "BlueFlame");
            Color32[] px = new Color32[FlameW * FlameH];
            float bx = FlameW / 2f, by = 4.2f, br = 3.3f + 0.25f * Mathf.Sin(t * 7f);
            float top = FlameH - 1f;
            for (int y = 0; y < FlameH; y++)
            {
                for (int x = 0; x < FlameW; x++)
                {
                    float X = x + 0.5f, Y = y + 0.5f;
                    float q = Mathf.Sqrt(Sq(X - bx) + Sq(Y - by)) / br;   // 丸い火の玉
                    float h = (Y - by) / (top - by);                      // 炎の舌：0（玉の中心）〜1（先）
                    float tq = 9f;
                    if (h >= 0f && h <= 1f)
                    {
                        float sway = (ValueNoise(t * 2.5f + h * 2f + 40f) - 0.5f) * 3f * h * h + Mathf.Sin(t * 6f + h * 5f) * 0.6f * h;
                        float w = br * Mathf.Pow(1f - h, 1.3f);
                        if (w > 0.2f) tq = Mathf.Abs(X - (bx + sway)) / w;
                    }
                    float v = Mathf.Min(q, tq);
                    px[y * FlameW + x] = v >= 1f ? Clear
                        : FlameColors[v < 0.35f ? 3 : v < 0.62f ? 2 : v < 0.86f ? 1 : 0];
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            flameSprites[frame] = Sprite.Create(tex, new Rect(0, 0, FlameW, FlameH), new Vector2(0.5f, 0.3f), PixelsPerUnit);
        }

        // 照らす光：縁がぼやけた丸（白。色は使う側で付ける）。ドット絵らしく4段階
        const int L = 24;
        Texture2D light = NewTexture(L, L, "BlueFlameLight");
        Color32[] lp = new Color32[L * L];
        for (int y = 0; y < L; y++)
        {
            for (int x = 0; x < L; x++)
            {
                float d = Mathf.Sqrt(Sq(x + 0.5f - L / 2f) + Sq((y + 0.5f - L / 2f) * 1.6f)) / (L / 2f);   // 地面に落ちる光なので横長
                byte a = (byte)(d < 0.35f ? 255 : d < 0.6f ? 160 : d < 0.82f ? 80 : d < 1f ? 30 : 0);
                lp[y * L + x] = new Color32(255, 255, 255, a);
            }
        }
        light.SetPixels32(lp);
        light.Apply(false);
        lightSprite = Sprite.Create(light, new Rect(0, 0, L, L), new Vector2(0.5f, 0.5f), PixelsPerUnit * 0.75f);
    }

    static Texture2D NewTexture(int w, int h, string name) =>
        new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };

    // ━━━ 靄 ━━━
    //   ground=false：体から立ちのぼる黒紫の靄 / true：足元に薄く広がる靄
    ParticleSystem CreateMist(bool ground)
    {
        GameObject obj = new GameObject(ground ? "SlimeHaze" : "SlimeMist");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   // 動くと靄が後ろに残る
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = ground ? new ParticleSystem.MinMaxCurve(1.4f, 2.2f) : new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
        main.startSpeed = 0f;
        main.startSize = ground ? new ParticleSystem.MinMaxCurve(0.35f, 0.6f) : new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        Color c = mistColor;
        Color purple = new Color(c.r + 0.10f, c.g + 0.02f, c.b + 0.16f, c.a);
        main.startColor = ground
            ? new ParticleSystem.MinMaxGradient(new Color(c.r, c.g, c.b, c.a * 0.5f), new Color(purple.r, purple.g, purple.b, c.a * 0.4f))
            : new ParticleSystem.MinMaxGradient(c, purple);
        main.maxParticles = ground ? 16 : 30;

        var emission = ps.emission;
        emission.rateOverTime = ground ? mistRate * 0.6f : mistRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = ground ? 0.35f : 0.3f;
        shape.position = ground ? new Vector3(0f, -0.3f, 0f) : Vector3.zero;
        shape.radiusThickness = 1f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = ground ? new ParticleSystem.MinMaxCurve(-0.25f, 0.25f) : new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
        velocity.y = ground ? new ParticleSystem.MinMaxCurve(-0.03f, 0.05f) : new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.5f, 0.65f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, ground ? 2.4f : 2f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = ground ? 0.15f : 0.3f;
        noise.frequency = 0.7f;
        noise.scrollSpeed = 0.35f;

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = MistParticles.Material;
        // 立ちのぼる靄は体の後ろ、足元の靄は影の層（地面の上・キャラの下）
        RenderLayers.Set(renderer, ground ? "Shadow" : "Player");
        renderer.sortingOrder = ground ? 7 : (bodyRenderer.sortingOrder - 1);

        ps.Play();
        return ps;
    }
}
