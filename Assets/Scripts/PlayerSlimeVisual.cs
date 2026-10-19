using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤー（魔王）の見た目：なんにでもなれるスライム（2026-10-19、開発者のラフをもとに）
//
// ・コア：明るい赤の丸い核に、濃い赤の斑点。心臓のように2回ずつ脈打つ。
// ・体：紫のスライムが3つの塊になって、コアにうねうねとへばりつく。内側（コア側）の縁は明るい紫に光り、
//       先はコアの上へ巻き込む。ゆっくり回りながら、太さ・長さがうねる。動くと伸び、攻撃を受けると大きく波打つ。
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
    [Tooltip("スライムの塊の太さ（ドット）")]
    public float lobeThickness = 9f;
    [Tooltip("スライムが回る速さ（ラジアン/秒）")]
    public float lobeSpin = 0.25f;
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
    static readonly Color32[] Spot = { new Color32(0x6a, 0x04, 0x12, 0xff), new Color32(0x82, 0x08, 0x18, 0xff) };
    static readonly Color32 Outline = new Color32(0x0e, 0x00, 0x22, 0xff);
    static readonly Color32[] LobeColors =
    {
        new Color32(0x1a, 0x02, 0x3c, 0xff), new Color32(0x24, 0x04, 0x50, 0xff), new Color32(0x30, 0x0a, 0x64, 0xff),
    };
    static readonly Color32[] Rim = { new Color32(0x6a, 0x18, 0xe6, 0xff), new Color32(0x8c, 0x3a, 0xff, 0xff) };
    static readonly Color32[] FlameColors =
    {
        new Color32(0x10, 0x6c, 0x9a, 200), new Color32(0x22, 0xb8, 0xe0, 235),
        new Color32(0x6c, 0xf2, 0xff, 0xff), new Color32(0xd8, 0xff, 0xff, 0xff),
    };
    static readonly Color32 Clear = new Color32(0, 0, 0, 0);

    // スライムの塊：始まりの向き（度）・長さ（度）・太さの倍率
    static readonly Vector3[] Lobes = { new Vector3(100f, 150f, 1f), new Vector3(215f, 130f, 1.05f), new Vector3(335f, 120f, 0.95f) };

    SpriteRenderer original;
    SpriteRenderer bodyRenderer;
    Transform visual;
    Texture2D texture;
    Color32[] pixels;
    readonly sbyte[] lobeId = new sbyte[Size * Size];   // -1：塊の外、0〜：どの塊か
    readonly bool[] coreMask = new bool[Size * Size];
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

        UpdateFlames(dt);

        redrawTimer -= dt;
        if (redrawTimer <= 0f)
        {
            redrawTimer = 1f / Mathf.Max(framesPerSecond, 1f);
            Redraw();
        }
    }

    // ━━━ 体とコアを描く ━━━
    void Redraw()
    {
        float t = time;
        float c = Size / 2f;
        float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5.5f)), 6f)
                   + 0.6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5.5f - 0.9f)), 6f);
        float rc = coreRadius * (1f + 0.05f * beat);
        float rot = t * lobeSpin;
        float wobble = 1f + hitWobble * 2f;

        // 動く方へ伸びる（体積は保つ）
        float speed = smoothVelocity.magnitude;
        Vector2 dir = speed > 0.01f ? smoothVelocity / speed : Vector2.up;
        float elong = 1f + moveStretch * Mathf.Clamp01(speed / 4f);
        float sq = Mathf.Sqrt(elong);

        // どの塊の中か・コアの中か
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                float along = dx * dir.x + dy * dir.y;
                float px = dx - dir.x * along, py = dy - dir.y * along;
                along /= elong;
                dx = px * sq + dir.x * along;
                dy = py * sq + dir.y * along;

                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float th = Mathf.Atan2(dy, dx);
                coreMask[i] = r < rc;
                lobeId[i] = -1;

                for (int li = 0; li < Lobes.Length; li++)
                {
                    Vector3 lobe = Lobes[li];
                    float start = lobe.x * Mathf.Deg2Rad + rot + 0.15f * Mathf.Sin(t * 1.3f + li * 2f);
                    float span = lobe.y * Mathf.Deg2Rad * (1f + 0.08f * Mathf.Sin(t * 1.7f + li));
                    float d = Mathf.Repeat(th - start, Mathf.PI * 2f);
                    float s = d / span;
                    if (s > 1f) continue;
                    // 根元から先へ太く→細く。太さがうねる
                    float w = lobeThickness * lobe.z * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, s * 1.15f)), 0.55f)
                            * (1f + 0.18f * wobble * (ValueNoise(s * 4f + t * 1.5f + li * 9f) - 0.5f));
                    // 先はコアの上へ巻き込む
                    float center = rc + 2.2f - 6.5f * Sq(Mathf.Max(0f, (s - 0.62f) / 0.38f))
                                 + wobble * Mathf.Sin(s * 7f - t * 2.5f + li);
                    if (Mathf.Abs(r - center) < w * 0.5f)
                    {
                        lobeId[i] = (sbyte)li;
                        break;
                    }
                }
            }
        }

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                int li = lobeId[i];
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                if (li >= 0)
                {
                    // 塊の縁：コア側は明るい紫、外側は濃い輪郭。コア側の2ドット目も紫
                    if (!SameLobe(x + 1, y, li) || !SameLobe(x - 1, y, li) || !SameLobe(x, y + 1, li) || !SameLobe(x, y - 1, li))
                        pixels[i] = InnerSide(x, y, 1, li, r) ? Rim[1] : Outline;
                    else if (InnerSide(x, y, 2, li, r))
                        pixels[i] = Rim[0];
                    else
                    {
                        float shade = ValueNoise(x * 0.4f + t + li * 5f) + dy / 12f * 0.6f;
                        pixels[i] = LobeColors[Mathf.Clamp((int)(shade * 2f), 0, LobeColors.Length - 1)];
                    }
                    continue;
                }

                if (!coreMask[i]) { pixels[i] = Clear; continue; }

                // コア：左上が明るい丸い玉。縁は濃く
                float l = 1f - r / rc;
                float highlight = (-dx * 0.6f + dy * 0.8f) / rc;
                Color32 col = CoreColors[Mathf.Clamp((int)(1.6f + highlight * 1.6f + l * 0.8f), 0, CoreColors.Length - 1)];
                if (r > rc - 1f) col = CoreColors[0];
                // 濃い赤の斑点が、ゆっくり中を巡る
                for (int k = 0; k < 2; k++)
                {
                    float sa = t * 0.4f + k * 2.6f;
                    float sr = 3.6f + 0.8f * Mathf.Sin(t * 0.7f + k);
                    float ex = dx - Mathf.Cos(sa) * sr, ey = dy - Mathf.Sin(sa) * sr;
                    float rr = 2.2f + 0.4f * Mathf.Sin(t * 1.9f + k);
                    if (ex * ex / (rr * rr) + ey * ey / Sq(rr * 1.4f) < 1f) col = Spot[k];
                }
                // 脈打つ時、一瞬明るく
                if (beat > 0.6f && l > 0.55f && col.r > 0xc0) col = CoreColors[4];
                pixels[i] = col;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
    }

    bool SameLobe(int x, int y, int li) =>
        x >= 0 && y >= 0 && x < Size && y < Size && lobeId[y * Size + x] == li;

    // (x,y) から上下左右に step ドット先が「塊の外で、より中心に近い」なら、コア側の縁
    bool InnerSide(int x, int y, int step, int li, float r)
    {
        float c = Size / 2f;
        for (int k = 0; k < 4; k++)
        {
            int nx = x + (k == 0 ? step : k == 1 ? -step : 0);
            int ny = y + (k == 2 ? step : k == 3 ? -step : 0);
            if (SameLobe(nx, ny, li)) continue;
            float nr = Mathf.Sqrt(Sq(nx + 0.5f - c) + Sq(ny + 0.5f - c));
            if (nr < r) return true;
        }
        return false;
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
