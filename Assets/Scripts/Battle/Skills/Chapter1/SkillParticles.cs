using UnityEngine;

// ★ スキルの光の粒（2026-10-22）。共通の光（Glow）を、足し合わせて光る粒として飛ばす
public static class SkillParticles
{
    static Material additive;
    static Material Additive
    {
        get
        {
            if (additive != null) return additive;
            Shader sh = Shader.Find("Particles/Additive");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            additive = new Material(sh);
            if (SkillFx.Glow != null) additive.mainTexture = SkillFx.Glow.texture;
            return additive;
        }
    }

    static ParticleSystem Make(string name, Vector3 pos, Transform parent, string layer, int order)
    {
        GameObject obj = new GameObject(name);
        if (parent != null) obj.transform.SetParent(parent, false);
        obj.transform.position = new Vector3(pos.x, pos.y, 0f);
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer r = obj.GetComponent<ParticleSystemRenderer>();
        r.material = Additive;
        RenderLayers.Set(r, layer);
        r.sortingOrder = order;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;
        return ps;
    }

    static void FadeOut(ParticleSystem ps, float startSize = 1f, float endSize = 0f)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, startSize, 1f, endSize));
    }

    // 魔力が集まる：周りから中心へ吸い込まれる光の粒（duration 秒）
    public static void Gather(Vector3 pos, Color color, float radius, float duration, Transform follow = null)
    {
        ParticleSystem ps = Make("SkillGather_Auto", pos, follow, "Effect", 9);
        var main = ps.main;
        main.duration = Mathf.Max(0.1f, duration);
        main.loop = false;
        main.startLifetime = Mathf.Min(0.6f, duration);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = color;
        main.maxParticles = 120;
        main.simulationSpace = follow != null ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 70f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.radiusThickness = 0.2f;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f);
        vel.y = new ParticleSystem.MinMaxCurve(0f);
        vel.z = new ParticleSystem.MinMaxCurve(0f);
        vel.radial = new ParticleSystem.MinMaxCurve(-radius / Mathf.Max(0.1f, main.startLifetime.constant));
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(2f);
        FadeOut(ps, 0.6f, 1.2f);
        ps.Play();
        Object.Destroy(ps.gameObject, duration + 1f);
    }

    // はじける：中心から外へ飛び散る光の粒
    public static void Burst(Vector3 pos, Color color, int count, float speed, float lifetime = 0.6f,
                             float size = 0.15f, float gravity = 0f)
    {
        // ★ 2026-11-14 プールの物を使い回す（SkillFxPool。同時に出す数に上限）
        ParticleSystem ps = SkillFxPool.GetParticles("SkillSpark_Auto");
        ps.transform.position = new Vector3(pos.x, pos.y, 0f);
        ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.material = Additive;
        RenderLayers.Set(pr, "Effect");
        pr.sortingOrder = 9;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;
        main.duration = 0.1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.maxParticles = count;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.dampen = 0.15f;
        limit.limit = 0f;
        FadeOut(ps, 1f, 0.2f);
        ps.Play();
        ps.GetComponent<PooledFx>().ReturnAfter(lifetime + 0.3f);
    }

    // 立ちのぼる：ずっと出続ける光の粒（強化中のオーラなど）。止める時は emission を切る
    public static ParticleSystem Rising(Transform parent, Color color, float radius, float rate, float speed = 0.8f,
                                        float size = 0.12f, string layer = "Effect", int order = 9)
    {
        ParticleSystem ps = Make("SkillAura_Auto", parent.position, parent, layer, order);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.maxParticles = 80;
        var em = ps.emission;
        em.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        vel.y = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        FadeOut(ps, 1f, 0.3f);
        ps.Play();
        return ps;
    }
}
