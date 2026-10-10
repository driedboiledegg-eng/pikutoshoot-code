using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ バリアスキルの演出をまとめて再生するクラス
//
// BarrierSkillと同じGameObjectに付けて使う。
// ExplosionEffectManagerと同じく、Prefabを使わず
// コードでパーティクル・スプライトを生成する方式。
//
// 演出の流れ：
//   ① 展開：光のリングが広がる＋光の粒が弾ける（PlayDeploy）
//   ② 持続中：シールド膜が呼吸するように明滅する（PlayShieldPulse）
//   ③ 終了：バリアが弾けて消える（PlayBreak）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BarrierEffectManager : MonoBehaviour
{
    [Header("=== 使用テクスチャ ===")]
    [Tooltip("展開時に広がるリングのスプライト（爆発の衝撃波リング流用可）")]
    public Sprite ringSprite;

    [Tooltip("展開・消滅時に弾ける光の粒のスプライト（爆発のグロー流用可）")]
    public Sprite sparkSprite;

    [Header("=== 色設定 ===")]
    public Color ringColor = new Color(0.4f, 0.75f, 1f, 1f);
    public Color sparkColor = new Color(0.6f, 0.85f, 1f, 1f);

    [Header("=== タイミング設定（秒）===")]
    [Tooltip("①展開リングが広がりきるまでの長さ")]
    public float ringDuration = 0.3f;

    [Tooltip("①②③の光の粒が消えるまでの寿命")]
    public float sparkLifetime = 0.4f;

    [Tooltip("②シールドの明滅の速さ（大きいほど速く点滅）")]
    public float pulseSpeed = 1.5f;

    [Tooltip("②シールドの最低アルファ値")]
    public float pulseMinAlpha = 0.25f;

    [Tooltip("②シールドの最高アルファ値")]
    public float pulseMaxAlpha = 0.55f;

    [Tooltip("③終了時、弾ける粒の数")]
    public int breakSparkCount = 10;

    // ─── ① 展開演出 ───────────────────────────────
    public void PlayDeploy(Vector3 pos, float radius)
    {
        PlayRing(pos, radius);
        PlaySparkBurst(pos, radius, 8);
    }

    // ─── ② 持続中：シールド膜を明滅させる ─────────
    // barrierObject自体のSpriteRendererを直接明滅させる。
    // BarrierSkill.csのActivateBarrier()から、展開と同時に呼ぶ想定。
    public Coroutine PlayShieldPulse(SpriteRenderer shieldRenderer, float duration)
    {
        if (shieldRenderer == null) return null;
        return StartCoroutine(ShieldPulseRoutine(shieldRenderer, duration));
    }

    IEnumerator ShieldPulseRoutine(SpriteRenderer sr, float duration)
    {
        Color baseColor = sr.color;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float wave = (Mathf.Sin(t * pulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(pulseMinAlpha, pulseMaxAlpha, wave);

            if (sr == null) yield break;
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            yield return null;
        }
    }

    // ─── ③ 終了演出：弾けて消える ─────────────────
    public void PlayBreak(Vector3 pos)
    {
        PlaySparkBurst(pos, 0.5f, breakSparkCount);
    }

    // ─── 内部ヘルパー：広がるリング ───────────────
    void PlayRing(Vector3 pos, float radius)
    {
        if (ringSprite == null) return;

        GameObject obj = new GameObject("BarrierRing_Auto");
        obj.transform.position = pos;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = ringSprite;
        sr.color = ringColor;
        sr.material = CreateAdditiveMaterial(ringSprite);
        sr.sortingLayerName = "Effect";
        sr.sortingOrder = 9;

        // ★ localScaleは元画像サイズに対する倍率なので、
        //   欲しい直径をスプライトの実寸で割って正しい倍率に変換する
        Vector2 nativeSize = ringSprite.bounds.size;
        float nativeMax = Mathf.Max(nativeSize.x, nativeSize.y);
        float endScale = Mathf.Max(0.3f, radius * 2.2f) / Mathf.Max(0.0001f, nativeMax);
        float startScale = endScale * 0.05f;

        StartCoroutine(AnimateScaleAndFade(
            obj.transform, sr, startScale, endScale, ringDuration));

        Destroy(obj, ringDuration + 0.3f);
    }

    // ─── 内部ヘルパー：光の粒バースト ─────────────
    void PlaySparkBurst(Vector3 pos, float radius, int count)
    {
        if (sparkSprite == null) return;

        GameObject obj = new GameObject("BarrierSpark_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(
            sparkLifetime * 0.6f, sparkLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(
            Mathf.Max(1f, radius * 1.5f), Mathf.Max(2f, radius * 3f));
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = sparkColor;
        main.maxParticles = 30;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)count)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.1f, radius * 0.9f);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(sparkColor, 0f),
                new GradientColorKey(sparkColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(sparkSprite);
        renderer.sortingLayerName = "Effect";
        renderer.sortingOrder = 10;

        ps.Play();
        Destroy(obj, sparkLifetime + 0.5f);
    }

    IEnumerator AnimateScaleAndFade(
        Transform t, SpriteRenderer sr, float startScale, float endScale, float duration)
    {
        float elapsed = 0f;
        Color startColor = sr.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float ratio = Mathf.Clamp01(elapsed / duration);

            float scale = Mathf.Lerp(startScale, endScale, ratio);
            t.localScale = new Vector3(scale, scale, 1f);

            float alpha = Mathf.Lerp(startColor.a, 0f, ratio);
            sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);

            yield return null;
        }
    }

    Material CreateAdditiveMaterial(Sprite sprite)
    {
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        if (sprite != null)
            mat.mainTexture = sprite.texture;
        return mat;
    }
}
