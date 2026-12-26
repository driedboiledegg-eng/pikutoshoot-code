using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 奪った物（武器・能力）が、光に包まれて浮かび、プレイヤーへ吸い寄せられる演出
//
// 地面に落ちていた武器（EnemyDeathEffect が落とす）を引き継いで動かす。
//   ①集まる：紫の光の粒が周りから集まって武器を包み、武器が浮き上がる
//   ②変わる：紫の光が、ぱっとレア度の色に変わる（火花が散る）
//   ③吸い寄せられる：紫とレア度の色が混ざり合いながら、プレイヤーへ加速して飛ぶ
//   ④届いたら光の輪が広がり「奪い取った！」の帯（onCollected）
// レア度で光の強さを変える（C・Rはおとなしく、URは武器から光があふれ出す）。
// 入手の登録（ResultManager）は倒した瞬間に済ませてあり、ここは見せ方だけを受け持つ。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StolenLoot : MonoBehaviour
{
    const string SortingLayer = "Effect";
    const int SortingOrder = 30;

    // 奪う力（魔王側）の色
    public static readonly Color StealPurple = new Color(0.62f, 0.3f, 1f, 1f);

    // ─── レア度ごとの光の強さ（0=C … 4=UR）───
    struct Look
    {
        public float haloSize;     // 光の輪の大きさ（武器の大きさに対する倍率）
        public float haloAlpha;    // 光の輪の濃さ
        public int gatherCount;    // 集まってくる紫の粒の数
        public int sparkCount;     // 色が変わる瞬間に散る火花の数
        public int rayCount;       // 回る光の筋の数（0で無し）
        public float trailRate;    // 飛ぶ時に残す光の粒（1秒あたり）
        public bool overflow;      // 光があふれ続ける（UR）
    }

    static readonly Look[] Looks =
    {
        new Look { haloSize = 1.5f, haloAlpha = 0.45f, gatherCount = 8,  sparkCount = 0,  rayCount = 0, trailRate = 0f },
        new Look { haloSize = 1.8f, haloAlpha = 0.55f, gatherCount = 12, sparkCount = 5,  rayCount = 0, trailRate = 8f },
        new Look { haloSize = 2.1f, haloAlpha = 0.65f, gatherCount = 16, sparkCount = 9,  rayCount = 0, trailRate = 14f },
        new Look { haloSize = 2.5f, haloAlpha = 0.8f,  gatherCount = 22, sparkCount = 14, rayCount = 4, trailRate = 22f },
        new Look { haloSize = 3.0f, haloAlpha = 0.9f,  gatherCount = 30, sparkCount = 26, rayCount = 8, trailRate = 40f, overflow = true },
    };

    const float ChangeDuration = 0.22f;   // 紫 → レア度の色 に変わる時間

    SpriteRenderer itemRenderer;
    SpriteRenderer innerHalo;
    SpriteRenderer outerHalo;
    Transform rays;
    SpriteRenderer[] rayRenderers;
    ParticleSystem particles;

    Look look;
    Color rarityColor;
    bool rainbow;
    System.Action onCollected;
    // ★ 2026-12-26 届いたら輪に加わる武器（0 章）。自機の中心ではなく、輪の自分の場所へ飛ぶ。joinOff は入れ替わる武器
    WeaponData joinWeapon, joinOff;
    Transform player;
    EnemyVisualSettings settings;

    Vector3 startPosition;
    Vector3 baseScale;
    float itemSize;
    float time;
    float flySpeed;
    bool sparked;
    bool flying;
    float trailCarry;

    // ─── 既にある見た目（地面に落ちていた武器など）を、そのまま奪った物にする ───
    public static StolenLoot FromRenderer(SpriteRenderer renderer, int rarity, System.Action onCollected)
    {
        GameObject obj = new GameObject("StolenLoot");
        obj.transform.position = renderer.transform.position;

        renderer.transform.SetParent(obj.transform, true);
        StolenLoot loot = obj.AddComponent<StolenLoot>();
        loot.Init(renderer, rarity, onCollected);
        return loot;
    }

    public StolenLoot LandOnOrbit(WeaponData weapon, WeaponData off = null)
    {
        joinWeapon = weapon;
        joinOff = off;
        return this;
    }

    // ★ 2026-12-26 奪ったスキルが、自分のボタンの場所へ飛ぶ（0 章②）。where が場所を返すまで、その場で浮いて待つ
    System.Func<Vector3?> landing;
    public StolenLoot LandOnButton(System.Func<Vector3?> where) { landing = where; return this; }

    // 飛んでいく先
    Vector3 Destination()
    {
        if (landing != null) return landing() ?? transform.position;
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (joinWeapon == null || slots == null) return player.position;
        slots.PlanJoin(joinWeapon, joinOff);
        return slots.JoinPoint(joinWeapon);
    }

    // ─── 見た目が無い時（撃破演出が無い敵など）は、アイコンから作る ───
    public static StolenLoot FromIcon(Sprite icon, Vector3 position, float worldSize, int rarity,
                                      System.Action onCollected)
    {
        SpriteRenderer sr = CreateIconRenderer(icon, position, worldSize);
        return FromRenderer(sr, rarity, onCollected);
    }

    // アイコンの見た目を、指定の大きさ（ユニット）で作る
    public static SpriteRenderer CreateIconRenderer(Sprite icon, Vector3 position, float worldSize)
    {
        GameObject itemObj = new GameObject("Item");
        itemObj.transform.position = position;
        SpriteRenderer sr = itemObj.AddComponent<SpriteRenderer>();
        sr.sprite = icon;
        if (icon != null)
        {
            float size = Mathf.Max(icon.bounds.size.x, icon.bounds.size.y);
            float k = size > 0.0001f ? worldSize / size : 1f;
            itemObj.transform.localScale = new Vector3(k, k, 1f);
        }
        return sr;
    }

    void Init(SpriteRenderer renderer, int rarity, System.Action collected)
    {
        settings = EnemyVisualSettings.Instance;
        itemRenderer = renderer;
        onCollected = collected;
        rarity = Mathf.Clamp(rarity, 0, Looks.Length - 1);
        look = Looks[rarity];
        rainbow = look.overflow;
        rarityColor = ItemCardView.RarityColor(rarity);

        // 奪った物は一番手前に、元の色で見せる
        itemRenderer.color = Color.white;
        RenderLayers.Set(itemRenderer, SortingLayer);
        itemRenderer.sortingOrder = SortingOrder;

        itemSize = Mathf.Max(itemRenderer.bounds.size.x, itemRenderer.bounds.size.y, 0.3f);
        outerHalo = CreateSprite("OuterHalo", GlowSprite(), itemSize * look.haloSize * 1.4f, SortingOrder - 2);
        innerHalo = CreateSprite("InnerHalo", GlowSprite(), itemSize * look.haloSize * 0.8f, SortingOrder + 1);
        CreateRays();

        particles = CreateParticles();

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        startPosition = transform.position;
        baseScale = itemRenderer.transform.localScale;
        SetGlow(StealPurple, 0f);

        EmitGather();
    }

    SpriteRenderer CreateSprite(string name, Sprite sprite, float worldSize, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        RenderLayers.Set(sr, SortingLayer);
        sr.sortingOrder = order;
        float size = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        obj.transform.localScale = Vector3.one * (worldSize / size);
        return sr;
    }

    // SSR以上：武器の周りを回る光の筋
    void CreateRays()
    {
        if (look.rayCount <= 0) return;
        rays = new GameObject("Rays").transform;
        rays.SetParent(transform, false);
        rayRenderers = new SpriteRenderer[look.rayCount];
        float length = itemSize * look.haloSize * 0.9f;
        for (int i = 0; i < look.rayCount; i++)
        {
            GameObject obj = new GameObject("Ray");
            obj.transform.SetParent(rays, false);
            obj.transform.localRotation = Quaternion.Euler(0f, 0f, 360f * i / look.rayCount);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = RaySprite();
            RenderLayers.Set(sr, SortingLayer);
            sr.sortingOrder = SortingOrder - 1;
            Vector3 size = sr.sprite.bounds.size;
            obj.transform.localScale = new Vector3(itemSize * 0.35f / size.x, length / size.y, 1f);
            rayRenderers[i] = sr;
        }
    }

    void Update()
    {
        time += Time.deltaTime;
        float gather = Mathf.Max(settings.stealHoverTime, 0.05f);

        if (!flying)
        {
            // ① 紫の光に包まれながら浮き上がる
            float t = Mathf.Clamp01(time / gather);
            transform.position = startPosition + new Vector3(0f, Mathf.SmoothStep(0f, 0.45f, t), 0f);
            itemRenderer.transform.localScale = baseScale * Mathf.Lerp(1f, 1.2f, t)
                                                * (1f + Mathf.Sin(time * 14f) * 0.05f * t);

            // ② 包み終わったら、紫 → レア度の色 に変わる
            float change = Mathf.Clamp01((time - gather) / ChangeDuration);
            if (change > 0f && !sparked)
            {
                sparked = true;
                EmitSparks();
            }
            SetGlow(Color.Lerp(StealPurple, CurrentRarityColor(), change),
                    Mathf.Clamp01(t * 1.3f) * (1f + 0.6f * Mathf.Sin(change * Mathf.PI)));

            if (change >= 1f && (landing == null || landing() != null))
            {
                flying = true;
                flySpeed = settings.stealFlySpeed * 0.4f;
            }
            UpdateRays(change);
            UpdateOverflow();
            return;
        }

        // ③ 紫とレア度の色が混ざり合いながら、プレイヤーへ加速して飛ぶ
        if (player == null)
        {
            Collect();
            return;
        }

        flySpeed += settings.stealFlySpeed * 3f * Time.deltaTime;
        Vector3 goal = Destination();
        transform.position = Vector3.MoveTowards(transform.position, goal, flySpeed * Time.deltaTime);
        itemRenderer.transform.Rotate(0f, 0f, 540f * Time.deltaTime);

        float mix = 0.5f + 0.5f * Mathf.Sin(time * 9f);
        SetGlow(Color.Lerp(StealPurple, CurrentRarityColor(), mix), 1f);
        UpdateRays(1f);
        EmitTrail();
        UpdateOverflow();

        if (Vector3.Distance(transform.position, goal) < 0.2f)
            Collect();
    }

    Color CurrentRarityColor()
        => rainbow ? Color.HSVToRGB(Mathf.Repeat(time * 0.6f, 1f), 0.55f, 1f) : rarityColor;

    void SetGlow(Color c, float strength)
    {
        float pulse = 1f + 0.08f * Mathf.Sin(time * 10f);
        outerHalo.color = new Color(c.r, c.g, c.b, look.haloAlpha * 0.6f * strength);
        // 内側の光は武器の上に薄く重ね、「光に包まれている」ように見せる
        innerHalo.color = new Color(c.r, c.g, c.b, look.haloAlpha * 0.35f * strength);
        outerHalo.transform.localScale = Vector3.one * OuterScale() * pulse;
    }

    float outerScale = -1f;
    float OuterScale()
    {
        if (outerScale < 0f)
        {
            float size = Mathf.Max(outerHalo.sprite.bounds.size.x, outerHalo.sprite.bounds.size.y);
            outerScale = itemSize * look.haloSize * 1.4f / size;
        }
        return outerScale;
    }

    void UpdateRays(float appear)
    {
        if (rays == null) return;
        rays.Rotate(0f, 0f, (rainbow ? 120f : 70f) * Time.deltaTime);
        Color c = CurrentRarityColor();
        for (int i = 0; i < rayRenderers.Length; i++)
        {
            float flicker = 0.6f + 0.4f * Mathf.Sin(time * 7f + i * 1.7f);
            rayRenderers[i].color = new Color(c.r, c.g, c.b, 0.55f * appear * flicker);
        }
    }

    // ─── 光の粒 ───
    ParticleSystem CreateParticles()
    {
        GameObject obj = new GameObject("LootParticles");
        obj.transform.position = transform.position;
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.enabled = false;   // すべて Emit で出す

        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        color.color = g;

        ParticleSystemRenderer r = obj.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ParticleMaterial();
        RenderLayers.Set(r, SortingLayer);
        r.sortingOrder = SortingOrder + 2;

        ps.Play();
        return ps;
    }

    // ① 周りから紫の粒が集まってくる（中心へ向かって飛び、届く頃に消える）
    void EmitGather()
    {
        float duration = Mathf.Max(settings.stealHoverTime, 0.1f);
        float radius = itemSize * (1.2f + look.haloSize * 0.3f);
        for (int i = 0; i < look.gatherCount; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            Vector3 offset = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius * Random.Range(0.7f, 1.1f);
            float life = duration * Random.Range(0.6f, 1f);
            // 浮き上がる分も見込んで、少し上を目指す
            Vector3 target = transform.position + new Vector3(0f, 0.3f, 0f);
            Emit(transform.position + offset, (target - (transform.position + offset)) / life,
                 StealPurple, itemSize * Random.Range(0.15f, 0.3f), life);
        }
    }

    // ② 色が変わる瞬間に、レア度の色の火花が散る
    void EmitSparks()
    {
        for (int i = 0; i < look.sparkCount; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Emit(transform.position, (Vector3)(dir * Random.Range(1.2f, 2.6f)),
                 CurrentRarityColor(), itemSize * Random.Range(0.12f, 0.25f), Random.Range(0.3f, 0.6f));
        }
    }

    // ③ 飛ぶ時の光の尾（紫とレア度の色が混ざる）
    void EmitTrail()
    {
        trailCarry += look.trailRate * Time.deltaTime;
        while (trailCarry >= 1f)
        {
            trailCarry -= 1f;
            Color c = Color.Lerp(StealPurple, CurrentRarityColor(), Random.value);
            Emit(transform.position + (Vector3)(Random.insideUnitCircle * itemSize * 0.3f), Vector3.zero,
                 c, itemSize * Random.Range(0.15f, 0.3f), Random.Range(0.25f, 0.45f));
        }
    }

    // UR：武器から光があふれ続ける
    float overflowCarry;
    void UpdateOverflow()
    {
        if (!look.overflow || !sparked) return;
        overflowCarry += 45f * Time.deltaTime;
        while (overflowCarry >= 1f)
        {
            overflowCarry -= 1f;
            Vector2 dir = Random.insideUnitCircle.normalized;
            Color c = Color.Lerp(CurrentRarityColor(), Color.white, Random.Range(0f, 0.5f));
            Emit(transform.position + (Vector3)(dir * itemSize * 0.3f), (Vector3)(dir * Random.Range(0.6f, 1.6f)),
                 c, itemSize * Random.Range(0.1f, 0.22f), Random.Range(0.3f, 0.6f));
        }
    }

    void Emit(Vector3 position, Vector3 velocity, Color color, float size, float life)
    {
        if (particles == null) return;
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startColor = color,
            startSize = size,
            startLifetime = life,
            applyShapeToPosition = false
        };
        particles.Emit(p, 1);
    }

    // ④ 届いた：光の輪を広げて、帯を出す
    void Collect()
    {
        Vector3 at = player != null ? Destination() : transform.position;
        CollectRing.Play(at, Color.Lerp(StealPurple, CurrentRarityColor(), 0.6f));

        // 粒は自然に消えるまで残してから片付ける（粒の入れ物は最初から独立している）
        if (particles != null)
            Destroy(particles.gameObject, 1f);

        onCollected?.Invoke();
        Destroy(gameObject);
    }

    // ─── 光の画像（コードで作る。白。色は使う側で付ける）───
    static Sprite glowSprite;
    static Sprite raySprite;
    static Material particleMaterial;

    // 中心が明るく、外へ柔らかく消える丸
    public static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        const int size = 64;
        Texture2D tex = NewTexture(size, size, "LootGlow");
        Color[] pixels = new Color[size * size];
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float a = Mathf.Clamp01(1f - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        return glowSprite;
    }

    // 中心から外へ細くなって消える光の筋（ピボットは根元）
    static Sprite RaySprite()
    {
        if (raySprite != null) return raySprite;
        const int w = 16, h = 64;
        Texture2D tex = NewTexture(w, h, "LootRay");
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float along = y / (float)(h - 1);
            float halfWidth = Mathf.Lerp(0.5f, 0.05f, along);
            for (int x = 0; x < w; x++)
            {
                float side = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                float a = Mathf.Clamp01((halfWidth * 2f - side) * 4f) * (1f - along);
                pixels[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        raySprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
        return raySprite;
    }

    static Material ParticleMaterial()
    {
        if (particleMaterial == null)
            particleMaterial = new Material(Shader.Find("Sprites/Default"))
            {
                name = "LootParticle (shared)",
                mainTexture = GlowSprite().texture
            };
        return particleMaterial;
    }

    static Texture2D NewTexture(int w, int h, string name)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };
    }
}
