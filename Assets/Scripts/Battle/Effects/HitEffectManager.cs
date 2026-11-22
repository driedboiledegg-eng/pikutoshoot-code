using UnityEngine;

// ヒット・クリティカル・キル・弾相殺エフェクトを一元管理する静的クラス
// Prefabを使わず、コードでパーティクルを生成する
//
// ★ Common/Glow・Common/ShockwaveRing（Assets/Resources/Effects/Common/）を
//   CommonEffectSprites経由で読み込み、加算合成の光の粒＋衝撃波リングで
//   演出する。以前は無地のシェーダーで四角い粒がそのまま出るだけの
//   仮実装だったため、見た目をここでまとめて底上げする。
public static class HitEffectManager
{
    // Inspectorから設定できるPrefab（未設定ならコード生成にフォールバック）
    public static GameObject normalHitPrefab;
    public static GameObject criticalHitPrefab;
    public static GameObject killEffectPrefab;
    public static GameObject clashEffectPrefab;

    // === 通常ヒットエフェクト ===
    public static void PlayNormalHit(Vector3 position)
    {
        if (normalHitPrefab != null)
        {
            GameObject obj = Object.Instantiate(
                normalHitPrefab, position, Quaternion.identity);
            Object.Destroy(obj, 1f);
            return;
        }

        Color color = new Color(1f, 1f, 0.7f, 1f);
        PlayFlashBurst(position, color, 0.35f, 0.12f, sortingOrder: 6);
        PlaySparkBurst(
            position, color,
            size: new Vector2(0.08f, 0.14f),
            count: 6,
            speed: new Vector2(1.5f, 2.5f),
            lifetime: new Vector2(0.2f, 0.3f),
            sortingOrder: 5);
    }

    // === ★ 2026-11-22 強化した武器の当たりの光（Lv2 から。レベルが高いほど大きく・粒が多く・輪が付く）===
    //   見た目だけ（性能は変えない）。ふつうの当たりの光に重ねて出す。武器の属性の色に寄せる
    static float lastLevelHitTime = -1f;
    public static float LevelGlow(int level) => Mathf.Clamp01((level - 1) / 4f);
    public static void PlayLevelHit(Vector3 position, Color element, int level)
    {
        if (level <= 1) return;
        float now = Time.unscaledTime;
        if (now - lastLevelHitTime < 0.04f) return;   // 連射で重なり過ぎないように
        lastLevelHitTime = now;

        float k = LevelGlow(level);
        Color c = Color.Lerp(new Color(1f, 1f, 0.8f, 1f), element, 0.55f);
        c.a = 1f;
        PlayFlashBurst(position, c, 0.3f + 0.4f * k, 0.12f + 0.06f * k, sortingOrder: 6);
        PlaySparkBurst(
            position, c,
            size: new Vector2(0.07f, 0.12f + 0.05f * k),
            count: 2 + Mathf.RoundToInt(8f * k),
            speed: new Vector2(1.8f, 2.8f + 1.6f * k),
            lifetime: new Vector2(0.2f, 0.3f + 0.12f * k),
            sortingOrder: 5);
        if (level >= 3)
            PlayRingPulse(position, new Color(c.r, c.g, c.b, 0.4f + 0.3f * k), 0.45f + 0.45f * k, 0.1f, 0.16f, 1.35f);
        if (level >= 5)
            PlayRingPulse(position, new Color(1f, 1f, 1f, 0.55f), 0.55f, 0.07f, 0.22f, 1.9f);
    }

    // === クリティカルヒットエフェクト ===
    public static void PlayCriticalHit(Vector3 position)
    {
        if (criticalHitPrefab != null)
        {
            GameObject obj = Object.Instantiate(
                criticalHitPrefab, position, Quaternion.identity);
            Object.Destroy(obj, 1f);
            return;
        }

        Color color = new Color(1f, 0.55f, 0.15f, 1f);
        PlayFlashBurst(position, color, 0.5f, 0.15f, sortingOrder: 6);
        PlaySparkBurst(
            position, color,
            size: new Vector2(0.1f, 0.18f),
            count: 10,
            speed: new Vector2(2f, 3.5f),
            lifetime: new Vector2(0.25f, 0.4f),
            sortingOrder: 5);
        PlayRingPulse(
            position,
            color: new Color(1f, 0.6f, 0.2f, 0.8f),
            scale: 0.8f,
            growDuration: 0.12f,
            fadeOutDuration: 0.18f,
            expandMultiplier: 1.4f);
    }

    // === キルエフェクト ===
    public static void PlayKillEffect(Vector3 position)
    {
        if (killEffectPrefab != null)
        {
            GameObject obj = Object.Instantiate(
                killEffectPrefab, position, Quaternion.identity);
            Object.Destroy(obj, 1f);
            return;
        }

        Color color = new Color(1f, 0.95f, 0.75f, 1f);
        PlayFlashBurst(position, color, 0.7f, 0.2f, sortingOrder: 6);
        PlaySparkBurst(
            position, color,
            size: new Vector2(0.12f, 0.22f),
            count: 14,
            speed: new Vector2(2f, 4f),
            lifetime: new Vector2(0.3f, 0.5f),
            sortingOrder: 5);
        PlayRingPulse(
            position,
            color: new Color(1f, 0.85f, 0.5f, 0.85f),
            scale: 1.2f,
            growDuration: 0.15f,
            fadeOutDuration: 0.25f,
            expandMultiplier: 1.5f);
    }

    // === 弾同士の相殺・反射エフェクト ===
    // 通常ヒットより鋭く・速く弾けるようにして「カチッ」と弾き合う感じを出す
    public static void PlayClashEffect(Vector3 position)
    {
        if (clashEffectPrefab != null)
        {
            GameObject obj = Object.Instantiate(
                clashEffectPrefab, position, Quaternion.identity);
            Object.Destroy(obj, 1f);
            return;
        }

        Color color = new Color(0.8f, 0.9f, 1f, 1f);
        PlayFlashBurst(position, color, 0.4f, 0.1f, sortingOrder: 6);
        PlaySparkBurst(
            position, color,
            size: new Vector2(0.08f, 0.15f),
            count: 8,
            speed: new Vector2(3f, 5f),
            lifetime: new Vector2(0.15f, 0.25f),
            sortingOrder: 5);
        PlayRingPulse(
            position,
            color: new Color(0.85f, 0.92f, 1f, 0.8f),
            scale: 0.7f,
            growDuration: 0.08f,
            fadeOutDuration: 0.12f,
            expandMultiplier: 1.3f);
    }

    // ─── 中心が一瞬だけパッと光るフラッシュ（1粒バースト）───
    private static void PlayFlashBurst(
        Vector3 position, Color color,
        float startSize, float lifetime, int sortingOrder)
    {
        GameObject obj = new GameObject("HitFlash_Auto");
        obj.transform.position = position;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = lifetime;
        main.loop = false;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = startSize;
        main.startColor = color;
        main.maxParticles = 2;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 1)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.01f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 1f);
        sizeCurve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(CommonEffectSprites.Glow);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = sortingOrder;

        ps.Play();
        Object.Destroy(obj, lifetime + 0.3f);
    }

    // ─── 中心から光の粒が飛び散るバースト ───
    private static void PlaySparkBurst(
        Vector3 position, Color color,
        Vector2 size, int count, Vector2 speed, Vector2 lifetime,
        int sortingOrder)
    {
        GameObject obj = new GameObject("HitSpark_Auto");
        obj.transform.position = position;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        float maxLifetime = lifetime.y;

        var main = ps.main;
        main.duration = maxLifetime;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = color;
        main.maxParticles = count + 5;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)count)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 1f);
        sizeCurve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(color, 0f),
                new GradientColorKey(color, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(CommonEffectSprites.Glow);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = sortingOrder;

        ps.Play();
        Object.Destroy(obj, maxLifetime + 0.3f);
    }

    // ─── 一瞬だけ広がって消える衝撃波リング（クリティカル・キル・相殺用）───
    private static void PlayRingPulse(
        Vector3 position, Color color, float scale,
        float growDuration, float fadeOutDuration, float expandMultiplier)
    {
        MagicCircleEffectManager.Spawn(
            CommonEffectSprites.ShockwaveRing,
            position,
            new Vector2(scale, scale),
            rotateAngle: 0f,
            rotateSpeed: 0f,
            color: color,
            growDuration: growDuration,
            holdDuration: 0f,
            fadeOutDuration: fadeOutDuration,
            sortingOrder: 4,
            fadeOutExpandMultiplier: expandMultiplier);
    }

    // 加算合成（発光して見える）マテリアルを作る
    // Resourcesからの読み込みに失敗した場合はテクスチャなしの
    // 加算シェーダーにフォールバックする（真っ白な丸としてでも表示はされる）
    private static Material CreateAdditiveMaterial(Sprite sprite)
    {
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        if (sprite != null)
            mat.mainTexture = sprite.texture;
        return mat;
    }
}
