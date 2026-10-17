using UnityEngine;
using System.Collections;

// 攻撃が当たった位置に出る斬撃エフェクト
// SlashEffectより大きく・色が違う・余韻が長い
public class HitSlashEffect : MonoBehaviour
{
    [Tooltip("表示時間（秒）")]
    public float lifetime = 0.35f;

    [Tooltip("最大スケール（大きくなる倍率）")]
    public float maxScale = 1.8f;

    [Tooltip("回転角度のランダム幅（度）")]
    public float randomRotationRange = 45f;

    [Tooltip("ヒット時の色（黄色〜オレンジ系がおすすめ）")]
    public Color hitColor = new Color(1f, 0.8f, 0.2f);

    [Tooltip("光の粒の数")]
    public int particleCount = 12;

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        // ★ 色を変える（黄色〜オレンジ）
        if (spriteRenderer != null)
            spriteRenderer.color = hitColor;

        // ★ ランダムに傾ける
        float randomAngle =
            Random.Range(
                -randomRotationRange,
                randomRotationRange);
        transform.rotation =
            Quaternion.Euler(0f, 0f, randomAngle);

        // ★ 光の粒を出す
        SpawnParticles();

        // ★ アニメーションを開始する
        StartCoroutine(PlayAnimation());
    }

    IEnumerator PlayAnimation()
    {
        float timer = 0f;
        Vector3 originalScale = transform.localScale;

        while (timer < lifetime)
        {
            timer += Time.deltaTime;
            float t = timer / lifetime;

            // ① 前半（0〜0.2）：パッと大きくなる
            // ② 後半（0.2〜1）：ゆっくり縮んで消える
            //    ※ SlashEffectより余韻が長い
            float scaleMultiplier;
            if (t < 0.2f)
            {
                // 素早く拡大
                scaleMultiplier =
                    Mathf.Lerp(0f, maxScale, t / 0.2f);
            }
            else
            {
                // ゆっくり縮小（余韻を長くする）
                scaleMultiplier =
                    Mathf.Lerp(maxScale, 0f,
                        (t - 0.2f) / 0.8f);
            }

            transform.localScale =
                originalScale * scaleMultiplier;

            // 後半からフェードアウト（SlashEffectより遅め）
            if (spriteRenderer != null && t > 0.5f)
            {
                float alpha =
                    Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
                Color c = spriteRenderer.color;
                c.a = alpha;
                spriteRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    void SpawnParticles()
    {
        GameObject particleObj =
            new GameObject("HitSlashParticle_Auto");

        particleObj.transform.position =
            transform.position;

        ParticleSystem ps =
            particleObj.AddComponent<ParticleSystem>();
        ps.Stop();

        // メイン設定（SlashEffectより大きく・多く・長く）
        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = 0.4f;
        main.startSpeed = 2.5f;      // ★ 速く広がる
        main.startSize = 0.15f;      // ★ 大きめ
        main.startColor = hitColor;  // ★ 黄色〜オレンジ
        main.maxParticles = particleCount;
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        // 一度にまとめて出す
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(
            new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(
                    0f, (short)particleCount)
            });

        // 円形に広がる（SlashEffectより広い範囲）
        var shape = ps.shape;
        shape.shapeType =
            ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        // だんだん小さくなって消える
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, curve);

        // 描画順を設定
        var renderer =
            particleObj.GetComponent<ParticleSystemRenderer>();
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 6;

        Material mat = new Material(
            Shader.Find("Particles/Standard Unlit"));
        renderer.material = mat;

        ps.Play();

        Destroy(particleObj, 0.8f);
    }
}