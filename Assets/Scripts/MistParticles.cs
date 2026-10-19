using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 黒い霧の粒（パーティクル）を作る
//
// ・足元の靄：生きている敵の足元から、薄い黒い煙がゆらゆら立ちのぼる（ループ）
// ・霧散：倒した瞬間、体の範囲から黒い霧が立ちのぼって散る（1回きり）
// 霧の粒の画像はコードで作る（8×8ドットの、縁がぼやけた丸）。色は使う側で付ける。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class MistParticles
{
    static Material material;

    // ─── 足元の靄（敵の子として付け、敵と一緒に動く。粒はワールドに残る）───
    public static ParticleSystem CreateFootMist(Transform parent, Vector3 localPosition, float width,
                                                Color color, float rate)
    {
        GameObject obj = new GameObject("FootMist");
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPosition;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startColor = color;
        main.maxParticles = 24;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width, 0.06f, 0.01f);

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ApplyCommonLook(ps, sizeGrow: 1.8f);
        SetupRenderer(ps, "Shadow", 6);

        ps.Play();
        return ps;
    }

    // ─── 霧散（その場に置き、終わったら自動で消える）───
    //   center/size：体の見た目の範囲（ワールド）
    public static void PlayBurst(Vector3 center, Vector2 size, Color color, int count)
    {
        GameObject obj = new GameObject("MistBurst");
        obj.transform.position = center;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        // 霧の色と、少し紫がかった色の間でばらつかせる
        Color purple = new Color(color.r + 0.12f, color.g + 0.04f, color.b + 0.18f, color.a);
        main.startColor = new ParticleSystem.MinMaxGradient(color, purple);
        main.maxParticles = Mathf.Max(count, 1);

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        // 体が崩れるのに合わせて、何回かに分けて湧かせる
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)(count * 0.4f)),
            new ParticleSystem.Burst(0.12f, (short)(count * 0.35f)),
            new ParticleSystem.Burst(0.25f, (short)(count * 0.25f)),
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(size.x * 0.8f, size.y * 0.8f, 0.01f);
        shape.randomDirectionAmount = 1f;

        // 全体として上へ昇っていく
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ApplyCommonLook(ps, sizeGrow: 2.2f);
        SetupRenderer(ps, "Effect", 3);

        ps.Play();
        Object.Destroy(obj, 0.3f + 1.2f + 0.2f);
    }

    // ふわっと現れ、膨らみながら薄れて消える。ゆらゆら揺れる
    static void ApplyCommonLook(ParticleSystem ps, float sizeGrow)
    {
        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.15f),
                new GradientAlphaKey(0.6f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, sizeGrow)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.25f;
        noise.frequency = 0.8f;
        noise.scrollSpeed = 0.4f;
    }

    static void SetupRenderer(ParticleSystem ps, string sortingLayer, int order)
    {
        ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = GetMaterial();
        RenderLayers.Set(renderer, sortingLayer);
        renderer.sortingOrder = order;
    }

    // 霧の粒の共通マテリアル（プレイヤーの靄でも使う）
    internal static Material Material => GetMaterial();

    static Material GetMaterial()
    {
        if (material != null) return material;

        // 8×8ドットの、縁がぼやけた丸（白）
        const int size = 8;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "MistPuffTexture"
        };
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                // ドット絵らしく、濃さを3段階に区切る
                float a = d < 2f ? 1f : d < 3f ? 0.6f : d < 3.9f ? 0.25f : 0f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        material = new Material(Shader.Find("Sprites/Default")) { name = "MistPuff (shared)", mainTexture = tex };
        return material;
    }
}
