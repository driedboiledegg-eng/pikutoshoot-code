using UnityEngine;
using System.Collections;

// 斬撃エフェクトのアニメーションを管理するスクリプト
// SlashEffect Prefab にアタッチして使う
public class SlashEffect : MonoBehaviour
{
    [Tooltip("表示時間（秒）")]
    public float lifetime = 0.2f;

    [Tooltip("最大スケール（大きくなる倍率）")]
    public float maxScale = 1.2f;

    [Tooltip("回転角度のランダム幅（度）\n" +
             "例：30 → -30〜30度の範囲でランダムに傾く")]
    public float randomRotationRange = 30f;

    [Tooltip("光の粒の色")]
    public Color particleColor = new Color(1f, 0.95f, 0.7f);

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer =
            GetComponent<SpriteRenderer>();

        // ★ ランダムに少し傾ける（毎回違う角度になる）
        float randomAngle =
            Random.Range(
                -randomRotationRange,
                randomRotationRange);
        transform.rotation =
            Quaternion.Euler(0f, 0f, randomAngle);

        // ★ 光の粒エフェクトを出す
        SpawnParticles();

        // ★ アニメーションを開始する
        StartCoroutine(PlayAnimation());
    }

    // スケールと透明度のアニメーション
    IEnumerator PlayAnimation()
    {
        float timer = 0f;
        Vector3 originalScale = transform.localScale;

        while (timer < lifetime)
        {
            timer += Time.deltaTime;

            // 0〜1 に正規化した時間（t）
            float t = timer / lifetime;

            // ① 前半（0〜0.3）：パッと大きくなる
            // ② 後半（0.3〜1）：縮みながら消える
            float scaleMultiplier;
            if (t < 0.3f)
            {
                // 0→maxScale に素早く拡大
                scaleMultiplier =
                    Mathf.Lerp(0f, maxScale, t / 0.3f);
            }
            else
            {
                // maxScale→0 にゆっくり縮小
                scaleMultiplier =
                    Mathf.Lerp(maxScale, 0f,
                        (t - 0.3f) / 0.7f);
            }

            transform.localScale =
                originalScale * scaleMultiplier;

            // 後半からフェードアウト
            if (spriteRenderer != null && t > 0.4f)
            {
                float alpha =
                    Mathf.Lerp(1f, 0f, (t - 0.4f) / 0.6f);
                Color c = spriteRenderer.color;
                c.a = alpha;
                spriteRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    // 光の粒（パーティクル）を出す
    void SpawnParticles()
    {
        GameObject particleObj =
            new GameObject("SlashParticle_Auto");

        // 斬撃エフェクトと同じ位置に出す
        particleObj.transform.position =
            transform.position;

        ParticleSystem ps =
            particleObj.AddComponent<ParticleSystem>();
        ps.Stop();

        // メイン設定
        var main = ps.main;
        main.duration = 0.2f;
        main.loop = false;
        main.startLifetime = 0.2f;
        main.startSpeed = 1.5f;
        main.startSize = 0.08f;
        main.startColor = particleColor;
        main.maxParticles = 8;
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        // 一度にまとめて出す
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(
            new ParticleSystem.Burst[]
            {
                new ParticleSystem.Burst(0f, 8)
            });

        // 斬撃の向きに沿って散らばる
        var shape = ps.shape;
        shape.shapeType =
            ParticleSystemShapeType.Rectangle;
        shape.scale = new Vector3(
            transform.localScale.x * 0.5f,
            transform.localScale.y * 0.1f,
            1f);
        shape.rotation = new Vector3(
            0f, 0f,
            transform.eulerAngles.z);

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

        // 自動削除
        Destroy(particleObj, 0.5f);
    }
}