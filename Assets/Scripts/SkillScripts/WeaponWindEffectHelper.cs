using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 回転武器・突撃武器に「風を切っている」演出を付ける共通ヘルパー
//
// ・AddRotationOverlay：回転専用テクスチャ（RotationEffect等）を武器に
//   重ねて子オブジェクトとして付ける。子は親のTransformを継承するので、
//   親（武器）が回転すれば自動的に一緒に回る（毎フレームの処理は不要）
// ・AddSpinWind：その場で回転している武器の周りに、風の軌跡のリングを出し続ける
//   （WeaponBase.AttachElementParticle()の公転軌跡と同じ考え方：
//    ワールド座標・ほぼ速度ゼロで粒を置いていき、円周上の軌跡に見せる）
// ・AddDashWind：まっすぐ突撃する武器の後ろに、風の流線（速度線）を流す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class WeaponWindEffectHelper
{
    // ─── 回転中：専用テクスチャを武器に重ねて一緒に回す ───
    public static SpriteRenderer AddRotationOverlay(
        GameObject weaponObj,
        Sprite rotationSprite,
        float size,
        Color tint,
        string sortingLayer = "Effect",
        int sortingOrder = 2)
    {
        if (rotationSprite == null) return null;

        GameObject overlayObj = new GameObject("RotationOverlay_Auto");
        overlayObj.transform.SetParent(weaponObj.transform);
        overlayObj.transform.localPosition = Vector3.zero;
        overlayObj.transform.localRotation = Quaternion.identity;

        SpriteRenderer sr = overlayObj.AddComponent<SpriteRenderer>();
        sr.sprite = rotationSprite;
        sr.color = tint;
        sr.material = CreateAdditiveMaterial();
        sr.material.mainTexture = rotationSprite.texture;
        RenderLayers.Set(sr, sortingLayer);
        sr.sortingOrder = sortingOrder;

        // ★ localScaleは元画像サイズに対する倍率なので、
        //   size（欲しい直径）をスプライトの実寸で割って正しい倍率に変換する
        Vector2 nativeSize = rotationSprite.bounds.size;
        overlayObj.transform.localScale = new Vector3(
            size / Mathf.Max(0.0001f, nativeSize.x),
            size / Mathf.Max(0.0001f, nativeSize.y),
            1f);

        return sr;
    }

    // ─── 回転中：武器の周りに風の軌跡のリングを出し続ける ───
    public static ParticleSystem AddSpinWind(
        GameObject weaponObj,
        float radius,
        Color color,
        float emissionRate = 45f,
        float particleLifetime = 0.25f,
        float particleSize = 0.15f)
    {
        GameObject windObj = new GameObject("SpinWind_Auto");
        windObj.transform.SetParent(weaponObj.transform);
        windObj.transform.localPosition = Vector3.zero;
        windObj.transform.localRotation = Quaternion.identity;

        ParticleSystem ps = windObj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = particleLifetime;
        main.startSpeed = 0f; // 速度ゼロでその場に置いていく＝軌跡になる
        main.startSize = new ParticleSystem.MinMaxCurve(particleSize * 0.6f, particleSize);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = emissionRate;

        // ★ 武器の半径ぎりぎりの円周上から粒を出す＝刃が通った軌跡に見える
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.05f, radius);
        shape.radiusThickness = 0f;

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
                new GradientAlphaKey(color.a, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = windObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial();
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 2;

        ps.Play();
        return ps;
    }

    // ─── 突撃中：進行方向と逆向きに風の流線（速度線）を流す ───
    public static ParticleSystem AddDashWind(
        GameObject obj,
        Vector2 direction,
        Color color,
        float speed = 5f,
        float lifetime = 0.2f,
        float emissionRate = 60f)
    {
        GameObject windObj = new GameObject("DashWind_Auto");
        windObj.transform.SetParent(obj.transform);
        windObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = windObj.AddComponent<ParticleSystem>();
        ps.Stop();

        Vector2 backDir = -direction.normalized;

        var main = ps.main;
        main.loop = true;
        main.startLifetime = lifetime;
        main.startSpeed = 0f; // velocityOverLifetimeで制御する
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;

        var emission = ps.emission;
        emission.rateOverTime = emissionRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        // ★ x/y/zは全て同じモード（定数）で揃えないと
        //   「Particle Velocity curves must all be in the same mode」エラーになる
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(backDir.x * speed);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(backDir.y * speed);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);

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
                new GradientAlphaKey(color.a, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = windObj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial();
        // ★ Stretchレンダーモード：速度方向に粒が伸びて「速度線」に見える
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 4f;
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 2;

        ps.Play();
        return ps;
    }

    static Material CreateAdditiveMaterial()
    {
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        return new Material(shader);
    }
}
