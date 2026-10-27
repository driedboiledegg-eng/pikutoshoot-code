using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤー（魔王）の見た目：コアと、それを包んで燃える魂（2026-10-26、開発者のラフをもとに作り直し）
//
// ・弾：真ん中に、怪しく光る弾（紫の芯・青い輪・水色の光）。光はゆらぐ。
// ・赤いスライム：弾を囲んで浮かぶ、変幻自在の赤い物体。
//       あちこちに穴が開いたりふさがったりする（ノイズで決める。穴からは奥の暗い赤や、真ん中の弾が見える）。
//       縁はうねり、ちぎれた粒が離れてはまたくっつく。心臓のように2回ずつ脈打ち、動くと伸び、攻撃を受けると大きく乱れる。
// ・魂：水色の炎。コアの後ろから強く燃え上がり、コアの下側と横からも手前にあふれ出す。
//       炎は上へ流れ、いくつもの舌に分かれて揺れる。動くと後ろへなびく。火の粉が昇り、足元を水色に照らす。
// 絵はコードでドット絵として描く（1ドット＝1/32ユニット。ドット絵らしく12コマ/秒で描き直す）。
// 付けると、元の1枚絵（同じ GameObject の SpriteRenderer）は隠す。PlayerController が自動で付ける。
// 絵を描く子の名前は "SlimeVisual"（PlayerDeathFx が探して消す）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PlayerSlimeVisual : MonoBehaviour
{
    const int W = 56, H = 68;         // 絵の範囲（ドット）
    const float CX = 28f, CY = 22f;   // コアの中心（左下から）
    const float PixelsPerUnit = 32f;

    [Header("=== コア ===")]
    [Tooltip("赤いスライムの半径（ドット）")]
    public float coreRadius = 11f;
    [Tooltip("真ん中の弾の半径（ドット）")]
    public float bulletRadius = 3.2f;
    [Tooltip("穴の開きやすさ（0＝ほとんど開かない、1＝よく開く）")]
    [Range(0f, 1f)] public float holeAmount = 0.5f;
    [Tooltip("穴が開いたりふさがったりする速さ（倍率）")]
    public float holeSpeed = 1f;
    [Tooltip("ちぎれて離れる粒の数")]
    [Range(0, 6)] public int dropCount = 4;
    [Tooltip("1秒に描き直す回数（ドット絵らしく、少なめ）")]
    public float framesPerSecond = 12f;
    [Tooltip("動いた時に伸びる強さ")]
    public float moveStretch = 0.2f;

    [Header("=== 魂（水色の炎）===")]
    [Tooltip("炎の高さ（コアの中心から、ドット）")]
    public float flameHeight = 34f;
    [Tooltip("炎の幅（コアの縁から外へ、ドット）")]
    public float flameWidth = 9f;
    [Tooltip("炎が上へ流れる速さ")]
    public float flameSpeed = 2.6f;
    [Tooltip("動いた時に炎が後ろへなびく強さ")]
    public float flameLean = 2f;
    [Tooltip("火の粉の数（1秒に）")]
    public float sparkRate = 6f;
    [Tooltip("炎が足元を照らす光の濃さ")]
    [Range(0f, 1f)] public float groundLight = 0.25f;

    // 色
    static readonly Color32[] Red =
    {
        new Color32(0x4a, 0x04, 0x08, 0xff), new Color32(0x7a, 0x08, 0x08, 0xff), new Color32(0xb8, 0x0e, 0x06, 0xff),
        new Color32(0xd8, 0x1a, 0x0a, 0xff), new Color32(0xf0, 0x44, 0x28, 0xff),
    };
    static readonly Color32 Inner = new Color32(0x6a, 0x06, 0x06, 0xff);     // 穴の奥（裏側の暗い赤）・穴の縁
    static readonly Color32 Outline = new Color32(0x2a, 0x02, 0x06, 0xff);
    static readonly Color32 Violet = new Color32(0xb0, 0x60, 0xff, 0xff);
    static readonly Color32 VioletHi = new Color32(0xe0, 0xb8, 0xff, 0xff);
    static readonly Color32 Blue = new Color32(0x0a, 0x50, 0xe0, 0xff);
    static readonly Color32 Halo = new Color32(0x9c, 0xfc, 0xff, 0xff);
    static readonly Color32 HaloDim = new Color32(0x5c, 0xe8, 0xff, 0xff);
    static readonly Color32 FlameOut = new Color32(0x3c, 0xf8, 0xff, 90);
    static readonly Color32 FlameMid = new Color32(0x3c, 0xf8, 0xff, 170);
    static readonly Color32 FlameBody = new Color32(0x46, 0xfa, 0xff, 215);
    static readonly Color32 FlameHot = new Color32(0xc8, 0xff, 0xff, 235);
    static readonly Color32 FlameDark = new Color32(0x00, 0xa8, 0xb0, 230);
    static readonly Color32 FlameDeep = new Color32(0x00, 0x8a, 0x94, 240);
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    SpriteRenderer original;
    SpriteRenderer bodyRenderer;
    SpriteRenderer lightRenderer;
    Transform visual;
    Texture2D texture;
    Color32[] pixels;
    readonly bool[] solid = new bool[W * H];       // 赤いスライムのある所
    readonly bool[] hole = new bool[W * H];        // 手前の面に穴が開いている所
    readonly float[] radiusAt = new float[W * H];  // その向きのスライムの縁までの距離
    readonly float[] coreX = new float[W * H], coreY = new float[W * H];   // 伸びを戻したコアの座標
    readonly float[] rowSway = new float[H], rowSide = new float[H];
    readonly float[] colLine = new float[W];
    const int AngleSteps = 64;
    readonly float[] edgeNoise = new float[AngleSteps];
    readonly Vector3[] drops = new Vector3[6];      // ちぎれた粒：x, y（ドット）, 半径
    ParticleSystem sparks;

    float time, redrawTimer;
    float hitWobble;                 // 攻撃を受けた時の乱れ（1→0）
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

        texture = new Texture2D(W, H, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "PlayerCore"
        };
        pixels = new Color32[W * H];
        bodyRenderer.sprite = Sprite.Create(texture, new Rect(0, 0, W, H), new Vector2(CX / W, CY / H), PixelsPerUnit);

        CreateGroundLight();
        sparks = CreateSparks();

        player = GetComponent<PlayerController>();
        if (player != null) player.OnDamaged += OnDamaged;

        lastPosition = transform.position;
        Redraw();
    }

    void OnDestroy()
    {
        if (player != null) player.OnDamaged -= OnDamaged;
        if (original != null) original.enabled = true;
        if (visual != null) Destroy(visual.gameObject);
        if (sparks != null) Destroy(sparks.gameObject);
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
        hitWobble = Mathf.MoveTowards(hitWobble, 0f, dt * 2f);

        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        smoothVelocity = Vector2.Lerp(smoothVelocity, (Vector2)delta / dt, 1f - Mathf.Exp(-8f * dt));

        // 元の絵に色を付ける処理（点滅・透明になるなど）があれば引き継ぐ
        if (original != null)
        {
            bodyRenderer.color = original.color;
            if (lightRenderer != null)
                lightRenderer.color = new Color(0.3f, 0.95f, 1f, groundLight * original.color.a * (0.85f + 0.15f * Mathf.Sin(time * 9f)));
        }

        redrawTimer -= dt;
        if (redrawTimer <= 0f)
        {
            redrawTimer = 1f / Mathf.Max(framesPerSecond, 1f);
            Redraw();
        }
    }

    // ━━━ 描く ━━━
    void Redraw()
    {
        float t = time;
        float R0 = coreRadius;
        float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5.5f)), 6f)
                   + 0.6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5.5f - 0.9f)), 6f);
        float th = t * holeSpeed;

        // 動く方へ伸びる（体積は保つ）
        float speed = smoothVelocity.magnitude;
        Vector2 dir = speed > 0.01f ? smoothVelocity / speed : Vector2.up;
        float elong = 1f + moveStretch * Mathf.Clamp01(speed / 4f);
        float sq = Mathf.Sqrt(elong);

        // 縁のうねり（向きごと）。攻撃を受けると大きく
        float wobble = 0.16f + hitWobble * 0.25f;
        for (int a = 0; a < AngleSteps; a++)
        {
            float ang = a * Mathf.PI * 2f / AngleSteps;
            edgeNoise[a] = 1f + wobble * (Noise3(Mathf.Cos(ang) * 1.3f + 5f, Mathf.Sin(ang) * 1.3f, t * 0.7f) - 0.5f);
        }
        float coreScale = 1f + 0.04f * beat;

        // ちぎれた粒：コアの周りを巡り、ときどき離れては戻る（離れると小さくなる）
        int dropN = Mathf.Clamp(dropCount, 0, drops.Length);
        for (int k = 0; k < dropN; k++)
        {
            float a = t * (k % 2 == 1 ? 0.5f : -0.4f) + k * 1.7f + Noise1(t * 0.3f + k * 7f) * 3f;
            float o = Mathf.Clamp01((Noise1(t * 0.55f + k * 13f + 2f) - 0.45f) / 0.35f + hitWobble * 0.6f);
            float outAmount = o * o * (3f - 2f * o);
            float dist = R0 * (0.7f + 0.75f * outAmount);
            drops[k] = new Vector3(Mathf.Cos(a) * dist, Mathf.Sin(a) * dist, 2f + 0.9f * (1f - outAmount));
        }

        // ① 赤いスライムの形と、手前の面の穴
        float holeBase = 0.72f - 0.24f * Mathf.Clamp01(holeAmount) - hitWobble * 0.12f;
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float dx = x + 0.5f - CX, dy = y + 0.5f - CY;
                float along = dx * dir.x + dy * dir.y;
                float px = dx - dir.x * along, py = dy - dir.y * along;
                along /= elong;
                dx = px * sq + dir.x * along;
                dy = py * sq + dir.y * along;
                coreX[i] = dx; coreY[i] = dy;

                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                int ai = ((int)Mathf.Round(ang / (Mathf.PI * 2f) * AngleSteps) % AngleSteps + AngleSteps) % AngleSteps;
                float reff = R0 * coreScale * edgeNoise[ai];
                radiusAt[i] = reff;

                // 玉をなめらかにくっつける（メタボール）。本体の縁はちょうど reff になる
                float field = Blob(dx, dy, reff / 0.672f);
                for (int k = 0; k < dropN; k++)
                    field += Blob(dx - drops[k].x, dy - drops[k].y, drops[k].z / 0.672f);
                solid[i] = field > 0.3f;

                // 真ん中ほど開きやすい（弾がのぞく）
                float bias = Mathf.Max(0f, 1f - r / (R0 * 0.7f));
                hole[i] = r < reff - 1.2f && Noise3(dx * 0.3f, dy * 0.3f, th * 0.5f) > holeBase - 0.16f * bias;
            }
        }

        // ② 炎の、行ごと・列ごとに決まる値
        float flameH = flameHeight * (0.8f + 0.35f * Noise1(t * 1.3f + 5f)) * (1f + 0.25f * hitWobble);
        for (int y = 0; y < H; y++)
        {
            float fy = y + 0.5f - CY;
            rowSway[y] = (Noise3(fy * 0.08f, t * 0.9f, 3f) - 0.5f) * 7f;
            rowSide[y] = 3f * (Noise3(fy * 0.2f, t * 1.6f, 21f) - 0.5f);
        }
        for (int x = 0; x < W; x++)
            colLine[x] = 6f * (Noise3((x + 0.5f - CX) * 0.3f, t * 1.6f, 9f) - 0.5f);
        float lean = -smoothVelocity.x * flameLean;
        float tonguePhase = Noise1(t * 0.6f) * 6f;
        float halo = 5.4f + 0.6f * Mathf.Sin(t * 7f);
        bool haloBright = Mathf.Sin(t * 13f) > -0.3f;   // 怪しく、ちらつく

        // ③ 1ドットずつ色を決める：後ろの炎 → コア → 手前の炎
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float fx = x + 0.5f - CX, fy = y + 0.5f - CY;
                float hn;
                float I = FlameIntensity(fx, fy, t, flameH, lean, rowSway[y], tonguePhase, out hn);
                Color32 back = FlameColor(I, fy);
                Color32 col = back;

                bool isSolid = solid[i];
                if (isSolid)
                {
                    float dx = coreX[i], dy = coreY[i];
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (!Solid(x + 1, y) || !Solid(x - 1, y) || !Solid(x, y + 1) || !Solid(x, y - 1))
                        col = Outline;
                    else if (hole[i])
                    {
                        // 穴の向こう：真ん中の弾、その周りの光、奥の暗い赤。奥にも穴があれば後ろの炎が見える
                        if (r < bulletRadius) col = (dx < -0.5f && dy > 0.5f && r < bulletRadius - 1f) ? VioletHi : Violet;
                        else if (r < bulletRadius + 1.1f) col = Blue;
                        else if (r < halo) col = haloBright ? Halo : HaloDim;
                        else if (Noise3(dx * 0.2f + 40f, dy * 0.2f, th * 0.45f) > 0.72f) col = back;
                        else col = Inner;
                    }
                    else if (Hole(x + 1, y) || Hole(x - 1, y) || Hole(x, y + 1) || Hole(x, y - 1))
                        col = Inner;   // 穴の縁は厚みが見えて暗い
                    else
                    {
                        // 左上が明るい球
                        float rn = Mathf.Min(1f, r / Mathf.Max(radiusAt[i], 0.1f));
                        float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - rn * rn));
                        float v = 1.2f + nz * 1.6f + (-dx * 0.55f + dy * 0.65f) / R0 * 1.3f;
                        if (beat > 0.6f) v += 0.5f;   // 脈打つ時、一瞬明るく
                        col = Red[Mathf.Clamp((int)v, 0, Red.Length - 1)];
                    }
                }

                // 手前の炎：下の器と、横から立ちのぼる舌
                if (I > 0f)
                {
                    float line = -R0 * 0.62f + colLine[x] + 2f * (Mathf.Abs(fx) / R0);
                    bool below = fy < line;
                    bool side = Mathf.Abs(fx) > R0 * 0.62f + rowSide[y] && fy < R0 * 0.2f;
                    if (below || side)
                    {
                        Color32 fc = FlameColor(I, fy);
                        if (fc.a > 0)
                        {
                            if (fc.Equals(FlameHot)) fc = FlameBody;
                            if (isSolid)
                            {
                                // コアの上は、半透明にすると灰色に濁るので、濃い所だけ不透明で重ねる
                                if (I > (below ? 0.2f : 0.5f)) { fc.a = 255; col = fc; }
                            }
                            else col = Over(col, fc);
                        }
                    }
                }
                pixels[i] = col;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    // 炎の濃さ（0以下は炎の外）。コアの後ろから上へ燃え上がり、いくつもの舌に分かれる
    float FlameIntensity(float fx, float fy, float t, float flameH, float lean, float sway, float tonguePhase, out float hn)
    {
        float R0 = coreRadius;
        float wb = R0 + flameWidth;
        float width;
        if (fy >= 0f)
        {
            hn = fy / flameH;
            if (hn >= 1f) return -1f;
            width = wb * Mathf.Pow(1f - hn, 0.55f);
        }
        else
        {
            hn = 0f;
            float q = 1f - Sq(fy / (R0 + 4.5f));
            if (q <= 0f) return -1f;
            width = wb * Mathf.Sqrt(q);
        }
        float center = sway * hn + lean * hn * hn;
        float d = Mathf.Abs(fx - center) / Mathf.Max(width, 0.01f);
        if (d > 1.05f) return -1f;
        float tn = Noise3(fx * 0.2f, fy * 0.13f - t * flameSpeed, t * 0.5f);
        float I = (1f - d) - tn * (0.25f + 0.75f * hn);
        if (hn > 0f)
        {
            float ph = (fx - center * 0.6f) * (Mathf.PI * 2f / 6.5f) + tonguePhase + Mathf.Sin(fy * 0.25f - t * 4f) * 0.8f;
            float tongue = 0.5f + 0.5f * Mathf.Cos(ph);
            I -= (1f - tongue) * 0.6f * Mathf.Min(1f, hn * 1.6f);
        }
        return I;
    }

    Color32 FlameColor(float I, float fy)
    {
        if (I <= 0f) return Clear;
        float R0 = coreRadius;
        if (fy < -R0 * 0.55f && I > 0.18f) return fy < -R0 * 0.85f && I > 0.3f ? FlameDeep : FlameDark;
        if (I > 0.55f) return FlameHot;
        if (I > 0.32f) return FlameBody;
        if (I > 0.14f) return FlameMid;
        return FlameOut;
    }

    static Color32 Over(Color32 dst, Color32 src)
    {
        if (src.a == 0) return dst;
        if (dst.a == 0) return src;
        float sa = src.a / 255f, da = dst.a / 255f;
        float oa = sa + da * (1f - sa);
        float k = da * (1f - sa);
        return new Color32(
            (byte)((src.r * sa + dst.r * k) / oa), (byte)((src.g * sa + dst.g * k) / oa),
            (byte)((src.b * sa + dst.b * k) / oa), (byte)(oa * 255f));
    }

    bool Solid(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && solid[y * W + x];
    bool Hole(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && solid[y * W + x] && hole[y * W + x];

    // 玉1つ分の濃さ（中心で1、半径で0。外は0）
    static float Blob(float dx, float dy, float r)
    {
        float q = 1f - (dx * dx + dy * dy) / (r * r);
        return q > 0f ? q * q : 0f;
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

    static float Hash3(int x, int y, int z)
    {
        unchecked { return Hash(x * 73856093 ^ y * 19349663 ^ z * 83492791); }
    }

    // なめらかな1次元のノイズ（0〜1）
    static float Noise1(float x)
    {
        int i = Mathf.FloorToInt(x);
        float f = x - i;
        f = f * f * (3f - 2f * f);
        return Mathf.Lerp(Hash(i), Hash(i + 1), f);
    }

    // なめらかな3次元のノイズ（0〜1）。3つ目は時間に使い、形がなめらかに移り変わる
    static float Noise3(float x, float y, float z)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y), zi = Mathf.FloorToInt(z);
        float fx = x - xi, fy = y - yi, fz = z - zi;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        fz = fz * fz * (3f - 2f * fz);
        float a0 = Mathf.Lerp(Mathf.Lerp(Hash3(xi, yi, zi), Hash3(xi + 1, yi, zi), fx),
                              Mathf.Lerp(Hash3(xi, yi + 1, zi), Hash3(xi + 1, yi + 1, zi), fx), fy);
        float a1 = Mathf.Lerp(Mathf.Lerp(Hash3(xi, yi, zi + 1), Hash3(xi + 1, yi, zi + 1), fx),
                              Mathf.Lerp(Hash3(xi, yi + 1, zi + 1), Hash3(xi + 1, yi + 1, zi + 1), fx), fy);
        return Mathf.Lerp(a0, a1, fz);
    }

    // ━━━ 足元を照らす水色の光 ━━━
    static Sprite lightSprite;

    void CreateGroundLight()
    {
        if (lightSprite == null)
        {
            // 縁がぼやけた横長の丸（白。色は使う側で付ける）。ドット絵らしく4段階
            const int L = 32;
            Texture2D tex = new Texture2D(L, L, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "SoulLight"
            };
            Color32[] lp = new Color32[L * L];
            for (int y = 0; y < L; y++)
            {
                for (int x = 0; x < L; x++)
                {
                    float d = Mathf.Sqrt(Sq(x + 0.5f - L / 2f) + Sq((y + 0.5f - L / 2f) * 1.8f)) / (L / 2f);
                    byte a = (byte)(d < 0.35f ? 255 : d < 0.6f ? 160 : d < 0.82f ? 80 : d < 1f ? 30 : 0);
                    lp[y * L + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(lp);
            tex.Apply(false);
            lightSprite = Sprite.Create(tex, new Rect(0, 0, L, L), new Vector2(0.5f, 0.5f), PixelsPerUnit * 0.6f);
        }
        lightRenderer = new GameObject("SoulLight").AddComponent<SpriteRenderer>();
        lightRenderer.transform.SetParent(visual, false);
        lightRenderer.transform.localPosition = new Vector3(0f, -(coreRadius + 3f) / PixelsPerUnit, 0f);
        lightRenderer.sprite = lightSprite;
        RenderLayers.Set(lightRenderer, "Shadow");
        lightRenderer.sortingOrder = 8;
        lightRenderer.color = new Color(0.3f, 0.95f, 1f, groundLight);
    }

    // ━━━ 火の粉：炎の上から水色の粒が昇り、ゆらいで消える（動くと後ろに残る）━━━
    ParticleSystem CreateSparks()
    {
        GameObject obj = new GameObject("SoulSparks");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 1f, 1f, 1f), new Color(0.25f, 0.95f, 1f, 0.9f));
        main.maxParticles = 24;

        var emission = ps.emission;
        emission.rateOverTime = sparkRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = new Vector3(0f, (coreRadius + 2f) / PixelsPerUnit, 0f);
        shape.scale = new Vector3((coreRadius + flameWidth) * 1.4f / PixelsPerUnit, 0.3f, 0.01f);

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        var sizeOver = ps.sizeOverLifetime;
        sizeOver.enabled = true;
        sizeOver.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.4f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 1.2f;
        noise.scrollSpeed = 0.6f;

        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = MistParticles.Material;
        RenderLayers.Set(renderer, "Player");
        renderer.sortingOrder = bodyRenderer.sortingOrder + 1;

        ps.Play();
        return ps;
    }
}
