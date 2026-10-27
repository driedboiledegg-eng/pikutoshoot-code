using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤー（魔王）の見た目：回る紫の結晶と、それを包む水色の魂の火（2026-10-26、開発者のラフをもとに作り直し）
//
// ・結晶：二等辺三角形でできた縦長の8面体。縦の軸を中心に、くるくる回る。ふわりと上下に揺れる。
//         面ごとに光の当たり方で明るさが変わり（左上から光）、面の境目は明るい紫の線。
// ・魂の火：結晶を包んで燃える水色の炎。上へ流れ、細い舌に分かれて揺れる。手前にも半透明の筋が重なる。
//         動くと後ろへなびく。攻撃を受けると燃え上がり、結晶が白く光る。火の粉が昇り、足元を水色に照らす。
// 絵はコードでドット絵として描く（1ドット＝1/32ユニット。ドット絵らしく12コマ/秒で描き直す）。
// 付けると、元の1枚絵（同じ GameObject の SpriteRenderer）は隠す。PlayerController が自動で付ける。
// 絵を描く子の名前は "SlimeVisual"（PlayerDeathFx が探して消す）。クラス名は前の見た目（スライム）のまま。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PlayerSlimeVisual : MonoBehaviour
{
    const int W = 36, H = 50;         // 絵の範囲（ドット）
    const float CX = 18f, CY = 16f;   // 結晶の中心（左下から）
    const float PixelsPerUnit = 32f;

    [Header("=== 結晶（8面体）===")]
    [Tooltip("結晶の半分の高さ（ドット）")]
    public float crystalHalfHeight = 9f;
    [Tooltip("結晶の横の半径（ドット）")]
    public float crystalRadius = 5.5f;
    [Tooltip("回る速さ（1秒に何度・ラジアン）")]
    public float spinSpeed = 2.2f;
    [Tooltip("上下に揺れる幅（ドット）")]
    public float bobAmount = 1f;
    [Tooltip("1秒に描き直す回数（ドット絵らしく、少なめ）")]
    public float framesPerSecond = 12f;

    [Header("=== 魂の火 ===")]
    [Tooltip("炎の高さ（結晶の中心から、ドット）")]
    public float flameHeight = 24f;
    [Tooltip("炎の幅（結晶の縁から外へ、ドット）")]
    public float flameWidth = 5f;
    [Tooltip("炎が上へ流れる速さ")]
    public float flameSpeed = 2.4f;
    [Tooltip("動いた時に炎が後ろへなびく強さ")]
    public float flameLean = 2f;
    [Tooltip("火の粉の数（1秒に）")]
    public float sparkRate = 4f;
    [Tooltip("炎が足元を照らす光の濃さ")]
    [Range(0f, 1f)] public float groundLight = 0.22f;

    // 色
    static readonly Color32[] Facet =
    {
        new Color32(0x2a, 0x0c, 0x5a, 0xff), new Color32(0x4a, 0x18, 0x90, 0xff), new Color32(0x7a, 0x3a, 0xd8, 0xff),
        new Color32(0xa8, 0x78, 0xf0, 0xff), new Color32(0xdc, 0xc8, 0xfc, 0xff),
    };
    static readonly Color32 Edge = new Color32(0xb8, 0x84, 0xff, 0xff);
    static readonly Color32 Outline = new Color32(0x1a, 0x06, 0x38, 0xff);
    static readonly Color32 Flash = new Color32(0xf4, 0xee, 0xff, 0xff);
    static readonly Color32 FlameOut = new Color32(0x20, 0xe8, 0xff, 80);
    static readonly Color32 FlameMid = new Color32(0x20, 0xe8, 0xff, 150);
    static readonly Color32 FlameBody = new Color32(0x30, 0xee, 0xff, 205);
    static readonly Color32 FlameHot = new Color32(0xb8, 0xfc, 0xff, 230);
    static readonly Color32 FlameDark = new Color32(0x00, 0xb4, 0xd0, 220);
    static readonly Color32 Streak = new Color32(0x40, 0xf4, 0xff, 120);
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    SpriteRenderer original;
    SpriteRenderer bodyRenderer;
    SpriteRenderer lightRenderer;
    Transform visual;
    Texture2D texture;
    Color32[] pixels;
    readonly int[] owner = new int[W * H];   // そのドットに見えている結晶の面（-1＝無し）

    // 見えている面（多くて4つ）：画面上の3つの頂点と明るさ
    readonly Vector2[] faceA = new Vector2[8], faceB = new Vector2[8], faceC = new Vector2[8];
    readonly float[] faceLight = new float[8];
    int faceCount;
    readonly Vector3[] equator = new Vector3[4];

    ParticleSystem sparks;
    float time, redrawTimer;
    float hitFlash;                  // 攻撃を受けた時（1→0）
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
            name = "PlayerCrystal"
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

    void OnDamaged() => hitFlash = 1f;

    void LateUpdate()
    {
        // 親の大きさ（プレイヤーは0.7倍など）を打ち消して、1ドット＝1/32ユニットにそろえる
        float parentScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), 0.0001f);
        visual.localScale = Vector3.one / parentScale;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 止まっている間は動かさない
        time += dt;
        hitFlash = Mathf.MoveTowards(hitFlash, 0f, dt * 2.5f);

        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        smoothVelocity = Vector2.Lerp(smoothVelocity, (Vector2)delta / dt, 1f - Mathf.Exp(-8f * dt));

        // 元の絵に色を付ける処理（点滅・透明になるなど）があれば引き継ぐ
        float alpha = 1f;
        if (original != null)
        {
            bodyRenderer.color = original.color;
            alpha = original.color.a;
        }
        if (lightRenderer != null)
            lightRenderer.color = new Color(0.3f, 0.95f, 1f, groundLight * alpha * (0.85f + 0.15f * Mathf.Sin(time * 9f)));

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
        BuildFaces(t * spinSpeed, Mathf.Round(Mathf.Sin(t * 2.5f) * bobAmount));

        // 結晶：ドットごとに、見えている面を探す
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - CX, y + 0.5f - CY);
                int found = -1;
                for (int f = 0; f < faceCount; f++)
                    if (InTriangle(p, faceA[f], faceB[f], faceC[f])) { found = f; break; }
                owner[y * W + x] = found;
            }

        // 炎の、時間で決まる値
        float flameH = flameHeight * (0.85f + 0.3f * Noise1(t * 1.3f + 5f)) * (1f + 0.35f * hitFlash);
        float lean = -smoothVelocity.x * flameLean;
        float tonguePhase = Noise1(t * 0.6f) * 6f;

        for (int y = 0; y < H; y++)
        {
            float fy = y + 0.5f - CY;
            float sway = (Noise3(fy * 0.1f, t * 0.9f, 3f) - 0.5f) * 5f;
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float fx = x + 0.5f - CX;
                float I = FlameIntensity(fx, fy, t, flameH, lean, sway, tonguePhase);
                Color32 col = FlameColor(I, fy);

                int f = owner[i];
                if (f >= 0)
                {
                    if (Owner(x + 1, y) < 0 || Owner(x - 1, y) < 0 || Owner(x, y + 1) < 0 || Owner(x, y - 1) < 0)
                        col = Outline;
                    else if (Owner(x + 1, y) != f || Owner(x, y + 1) != f)
                        col = Edge;   // 面の境目
                    else
                        col = Facet[Mathf.Clamp((int)(faceLight[f] * 4.2f), 0, Facet.Length - 1)];
                    if (hitFlash > 0.5f && col.r > 0x60) col = Flash;   // 攻撃を受けた直後、白く光る

                    // 手前に重なる炎の筋（半透明）
                    if (I > 0.25f && Noise3(fx * 0.5f, fy * 0.08f - t * flameSpeed, 7f) > 0.62f)
                        col = Over(col, Streak);
                }
                pixels[i] = col;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    // 8面体の、こちらを向いている面を求める（縦の軸で angle だけ回す。見る人は z の負の側）
    void BuildFaces(float angle, float bob)
    {
        float hh = crystalHalfHeight, rr = crystalRadius;
        Vector3 top = new Vector3(0f, hh + bob, 0f), bottom = new Vector3(0f, -hh + bob, 0f);
        for (int k = 0; k < 4; k++)
        {
            float a = angle + k * Mathf.PI * 0.5f;
            equator[k] = new Vector3(rr * Mathf.Cos(a), bob, rr * Mathf.Sin(a));
        }
        Vector3 light = new Vector3(-0.5f, 0.55f, -0.67f).normalized;   // 左上・手前から
        faceCount = 0;
        for (int k = 0; k < 4; k++)
        {
            Vector3 a = equator[k], b = equator[(k + 1) % 4];
            for (int s = 0; s < 2; s++)
            {
                Vector3 apex = s == 0 ? top : bottom;
                Vector3 n = Vector3.Cross(a - apex, b - apex).normalized;
                Vector3 center = (apex + a + b) / 3f - new Vector3(0f, bob, 0f);
                if (Vector3.Dot(n, center) < 0f) n = -n;   // 外向きにそろえる
                if (n.z >= 0f) continue;                    // 向こう側の面
                faceA[faceCount] = apex; faceB[faceCount] = a; faceC[faceCount] = b;
                faceLight[faceCount] = 0.12f + Mathf.Max(0f, Vector3.Dot(n, light));
                faceCount++;
            }
        }
    }

    static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Side(p, a, b), d2 = Side(p, b, c), d3 = Side(p, c, a);
        bool neg = d1 < 0f || d2 < 0f || d3 < 0f, pos = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(neg && pos);
    }

    static float Side(Vector2 p1, Vector2 p2, Vector2 p3) => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);

    int Owner(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? owner[y * W + x] : -1;

    // 炎の濃さ（0以下は炎の外）。結晶を包み、上へ細い舌に分かれて燃える
    float FlameIntensity(float fx, float fy, float t, float flameH, float lean, float sway, float tonguePhase)
    {
        float wb = crystalRadius + flameWidth;
        float width, hn;
        if (fy >= 0f)
        {
            hn = fy / flameH;
            if (hn >= 1f) return -1f;
            width = wb * Mathf.Pow(1f - hn, 0.6f);
        }
        else
        {
            hn = 0f;
            float q = 1f - Sq(fy / (crystalHalfHeight + 2.5f));
            if (q <= 0f) return -1f;
            width = wb * Mathf.Sqrt(q);
        }
        float center = sway * hn + lean * hn * hn;
        float d = Mathf.Abs(fx - center) / Mathf.Max(width, 0.01f);
        if (d > 1.05f) return -1f;
        float tn = Noise3(fx * 0.35f, fy * 0.1f - t * flameSpeed, t * 0.5f);
        float I = (1f - d) - tn * (0.3f + 0.6f * hn);
        float ph = (fx - center * 0.6f) * (Mathf.PI * 2f / 4.5f) + tonguePhase + Mathf.Sin(fy * 0.25f - t * 4f) * 0.6f;
        float tongue = 0.5f + 0.5f * Mathf.Cos(ph);
        I -= (1f - tongue) * 0.45f * Mathf.Min(1f, 0.4f + hn * 1.4f);
        return I;
    }

    Color32 FlameColor(float I, float fy)
    {
        if (I <= 0f) return Clear;
        if (fy < -crystalHalfHeight * 0.7f && I > 0.2f) return FlameDark;
        if (I > 0.55f) return FlameHot;
        if (I > 0.3f) return FlameBody;
        if (I > 0.12f) return FlameMid;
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
            const int L = 24;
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
            lightSprite = Sprite.Create(tex, new Rect(0, 0, L, L), new Vector2(0.5f, 0.5f), PixelsPerUnit * 0.75f);
        }
        lightRenderer = new GameObject("SoulLight").AddComponent<SpriteRenderer>();
        lightRenderer.transform.SetParent(visual, false);
        lightRenderer.transform.localPosition = new Vector3(0f, -(crystalHalfHeight + 3f) / PixelsPerUnit, 0f);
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
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 1f, 1f, 1f), new Color(0.25f, 0.95f, 1f, 0.9f));
        main.maxParticles = 16;

        var emission = ps.emission;
        emission.rateOverTime = sparkRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = new Vector3(0f, crystalHalfHeight / PixelsPerUnit, 0f);
        shape.scale = new Vector3((crystalRadius + flameWidth) * 1.2f / PixelsPerUnit, 0.2f, 0.01f);

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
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
        noise.strength = 0.3f;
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
