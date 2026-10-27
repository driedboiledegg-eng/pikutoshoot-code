using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 回復系スキルの演出をまとめて再生する共通ヘルパー
//
// HealSkill・AutoHealSkillの両方から呼ばれる想定。
// MagicCircleEffectManagerを流用して、光の膨らみ・
// 回復の波紋（リング）を出し、上昇する光の粒は
// ここで直接ParticleSystemを組み立てて再生する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class HealEffectHelper
{
    public static void PlayHealBurst(
        Vector3 pos,
        Sprite glowSprite,
        Sprite ringSprite,
        Sprite sparkleSprite,
        Color color,
        float glowSize,
        float ringSize)
    {
        // ① 光の膨らみ
        if (glowSprite != null)
        {
            MagicCircleEffectManager.Spawn(
                glowSprite,
                pos,
                new Vector2(glowSize, glowSize),
                rotateAngle: 0f,
                rotateSpeed: 30f,
                color: color,
                growDuration: 0.15f,
                holdDuration: 0.15f,
                fadeOutDuration: 0.35f,
                sortingOrder: 6);
        }

        // ② 回復の波紋（リング）
        if (ringSprite != null)
        {
            MagicCircleEffectManager.Spawn(
                ringSprite,
                pos,
                new Vector2(ringSize, ringSize),
                rotateAngle: 0f,
                rotateSpeed: 0f,
                color: color,
                growDuration: 0.3f,
                holdDuration: 0f,
                fadeOutDuration: 0.25f,
                sortingOrder: 5);
        }

        // ③ 上昇する光の粒
        if (sparkleSprite != null)
            PlaySparkles(pos, sparkleSprite, color);
    }

    static void PlaySparkles(Vector3 pos, Sprite sparkleSprite, Color color)
    {
        GameObject obj = new GameObject("HealSparkle_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = 0.8f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
        main.startSpeed = 0f; // velocityOverLifetimeで動きを作る
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
        main.startColor = color;
        main.maxParticles = 30;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 18)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;

        // ★ x/y/zは全て同じモード（範囲指定）で揃えないと
        //   「Particle Velocity curves must all be in the same mode」エラーになる
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f, 0f);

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

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0.2f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material mat = new Material(shader);
        mat.mainTexture = sparkleSprite.texture;
        renderer.material = mat;
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 6;

        ps.Play();
        Object.Destroy(obj, 1.2f);
    }
}
