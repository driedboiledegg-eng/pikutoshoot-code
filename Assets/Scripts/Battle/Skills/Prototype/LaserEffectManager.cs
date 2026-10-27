using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ レーザースキルの演出をまとめて再生するクラス
//
// LaserSkillと同じGameObjectに付けて使う。
//
// 演出の流れ：
//   ・laserObject本体の見た目をビームテクスチャに差し替える（ApplyBeamVisual）
//   ・発射口のマズルフラッシュ（PlayMuzzleFlash）
//   ・命中した敵の位置に着弾スパーク（PlayHitSpark）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LaserEffectManager : MonoBehaviour
{
    [Header("=== 使用テクスチャ ===")]
    [Tooltip("ビーム本体のスプライト（横長・中心が明るいグラデーション推奨）")]
    public Sprite beamSprite;

    [Tooltip("発射口のフラッシュスプライト（爆発のグロー流用可）")]
    public Sprite flashSprite;

    [Tooltip("着弾スパークのスプライト（爆発のグロー流用可）")]
    public Sprite hitSprite;

    [Tooltip("発射口に出す魔法陣のスプライト")]
    public Sprite magicCircleSprite;

    [Header("=== 色設定 ===")]
    public Color beamColor = new Color(0.4f, 0.85f, 1f, 1f);
    public Color flashColor = new Color(0.8f, 0.95f, 1f, 1f);
    public Color hitColor = new Color(0.6f, 0.9f, 1f, 1f);
    public Color magicCircleColor = new Color(0.5f, 0.8f, 1f, 0.85f);

    [Header("=== タイミング設定（秒）===")]
    public float flashDuration = 0.1f;
    public float hitSparkLifetime = 0.25f;

    [Header("=== 発射口の魔法陣 ===")]
    [Tooltip("魔法陣を何枚重ねるか（回転方向を互い違いにして厚みを出す）")]
    public int magicCircleLayerCount = 2;

    [Tooltip("一番外側の魔法陣の直径")]
    public float magicCircleOuterSize = 1.82f;

    [Tooltip("内側にいくほどサイズをどれくらい小さくするか（0.7なら1枚ごとに70%）")]
    public float magicCircleLayerScaleStep = 0.7f;

    [Tooltip("ビームの進行方向にどれくらいつぶすか（1なら正円、0.4ならかなりつぶれた楕円）")]
    public float magicCircleSquish = 0.5f;

    [Tooltip("魔法陣の回転速度（度/秒）。1枚ごとに逆回転させる")]
    public float magicCircleRotateSpeed = 150f;

    [Tooltip("魔法陣が最大サイズのまま留まる時間")]
    public float magicCircleHoldDuration = 0.15f;

    [Tooltip("魔法陣が消えるまでのフェード時間")]
    public float magicCircleFadeOutDuration = 0.35f;

    // ─── laserObject本体の見た目をビームテクスチャに差し替える ───
    // LaserSkill.csのStart()から一度だけ呼ぶ想定
    //
    // ★ 向き補正について：
    // LaserSkill.csはlaserObject自身のY軸を「長さ」としてスケールし、
    // 発射方向に向けて回転させる仕組みになっている。
    // 一方beamSpriteは横長（テクスチャのX軸が長い方向）の画像を想定しているため、
    // そのままだと模様が90度ずれて表示されてしまう。
    // そこで見た目専用の子オブジェクトを作り、そちらを90度回転させて
    // テクスチャのX軸をlaserObjectのY軸（＝長さ方向）に合わせる。
    public void ApplyBeamVisual(GameObject laserObject)
    {
        if (laserObject == null || beamSprite == null) return;

        // 元々付いている仮スプライトは表示だけ止める（見た目は子側で描画する）
        SpriteRenderer baseRenderer = laserObject.GetComponent<SpriteRenderer>();
        if (baseRenderer != null)
            baseRenderer.enabled = false;

        Transform existing = laserObject.transform.Find("LaserVisual");
        GameObject visualObj = existing != null
            ? existing.gameObject
            : new GameObject("LaserVisual");

        visualObj.transform.SetParent(laserObject.transform);
        visualObj.transform.localPosition = Vector3.zero;
        visualObj.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        visualObj.transform.localScale = Vector3.one;

        SpriteRenderer sr = visualObj.GetComponent<SpriteRenderer>();
        if (sr == null) sr = visualObj.AddComponent<SpriteRenderer>();

        sr.sprite = beamSprite;
        sr.color = beamColor;
        if (baseRenderer != null) RenderLayers.Set(sr, RenderLayers.Get(baseRenderer));
        else RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = baseRenderer != null ? baseRenderer.sortingOrder : 1;
    }

    // ─── laserObjectに設定すべき正しいlocalScaleを計算する ───
    //
    // ★ なぜこれが必要か：
    // transform.localScaleはスプライトの元画像サイズ（ピクセル数÷
    // Pixels Per Unit）に対する倍率であって、実際のワールド単位の
    // 長さ・太さそのものではない。laserWidth/laserLengthを
    // そのままlocalScaleに入れると、ビーム画像が大きいほど
    // 意図よりずっと長く・太く表示されてしまう
    // （実際に、laserLength=10のつもりが実寸200ユニット以上になり、
    //  プレイヤーからのオフセットが誤差レベルになって
    //  「プレイヤーを貫通しているように見える」原因になっていた）。
    //
    // beamSpriteはApplyBeamVisual()で90度回転させて表示しているため、
    // テクスチャの横（長い方＝X軸）がlaserObjectの縦（Y軸＝長さ方向）に、
    // テクスチャの縦（短い方＝Y軸）がlaserObjectの横（X軸＝太さ方向）に
    // 対応する。よってwidth/heightを入れ替えて割る。
    public Vector2 GetBeamScale(float width, float length)
    {
        if (beamSprite == null) return new Vector2(width, length);

        Vector2 nativeSize = beamSprite.bounds.size; // x=長い方向, y=短い方向
        float scaleX = width / Mathf.Max(0.0001f, nativeSize.y);
        float scaleY = length / Mathf.Max(0.0001f, nativeSize.x);
        return new Vector2(scaleX, scaleY);
    }

    // ─── 発動前の力をためる演出（準備時間中に再生） ───
    // グローの粒を、プレイヤーの位置に向かって収束させる。
    // LaserSkill.csのOnPrepareStart()から呼ばれる想定。
    public void PlayCharge(Vector3 pos, float duration)
    {
        if (flashSprite == null || duration <= 0f) return;

        GameObject obj = new GameObject("LaserCharge_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.startLifetime = duration;
        main.startSpeed = 0f; // Velocity over Lifetimeで動きを作る
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = beamColor;
        main.maxParticles = 30;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 50f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.6f;

        // ★ x/y/z/radialは全て同じモード（定数）で揃えないと
        //   「Particle Velocity curves must all be in the same mode」エラーになる
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.radial = new ParticleSystem.MinMaxCurve(
            -0.6f / Mathf.Max(0.05f, duration));

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 0.4f);
        curve.AddKey(1f, 1f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(flashSprite);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 10;

        ps.Play();
        Destroy(obj, duration + 0.5f);
    }

    // ─── 発射口に浮かび上がる魔法陣（複数枚重ね）───
    // ビームの進行方向に合わせて少しつぶし、ビームを囲うように見せる。
    // LaserSkill.csのOnPrepareStart()から呼ばれる想定。
    public void PlayMuzzleCircles(Vector3 pos, Vector2 fireDirection, float duration)
    {
        if (magicCircleSprite == null) return;
        if (duration <= 0f) return;

        float rotateAngle =
            Mathf.Atan2(fireDirection.y, fireDirection.x) * Mathf.Rad2Deg - 90f;

        for (int i = 0; i < Mathf.Max(1, magicCircleLayerCount); i++)
        {
            float layerSize =
                magicCircleOuterSize * Mathf.Pow(magicCircleLayerScaleStep, i);
            float rotateSpeed =
                magicCircleRotateSpeed * (i % 2 == 0 ? 1f : -1f);

            MagicCircleEffectManager.Spawn(
                magicCircleSprite,
                pos,
                new Vector2(layerSize, layerSize * magicCircleSquish),
                rotateAngle: rotateAngle,
                rotateSpeed: rotateSpeed,
                color: magicCircleColor,
                growDuration: duration,
                holdDuration: magicCircleHoldDuration,
                fadeOutDuration: magicCircleFadeOutDuration,
                sortingOrder: 4 + i);
        }
    }

    // ─── 発射の瞬間、魔法陣が一気に解き放たれるバースト ───
    public void PlayMuzzleCircleBurst(Vector3 pos, Vector2 fireDirection)
    {
        if (magicCircleSprite == null) return;

        float rotateAngle =
            Mathf.Atan2(fireDirection.y, fireDirection.x) * Mathf.Rad2Deg - 90f;
        float size = magicCircleOuterSize * 1.5f;

        MagicCircleEffectManager.Spawn(
            magicCircleSprite,
            pos,
            new Vector2(size, size * magicCircleSquish),
            rotateAngle: rotateAngle,
            rotateSpeed: magicCircleRotateSpeed * 2f,
            color: magicCircleColor,
            growDuration: flashDuration * 0.8f,
            holdDuration: magicCircleHoldDuration,
            fadeOutDuration: magicCircleFadeOutDuration,
            sortingOrder: 8);
    }

    // ─── 発射口のマズルフラッシュ ─────────────────
    public void PlayMuzzleFlash(Vector3 pos)
    {
        if (flashSprite == null) return;

        GameObject obj = new GameObject("LaserMuzzleFlash_Auto");
        obj.transform.position = pos;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = flashSprite;
        sr.color = flashColor;
        sr.material = CreateAdditiveMaterial(flashSprite);
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = 12;

        StartCoroutine(AnimateScaleAndFade(obj.transform, sr, 0.1f, 0.6f, flashDuration));
        Destroy(obj, flashDuration + 0.3f);
    }

    // ─── 命中した敵の位置に着弾スパーク ───────────
    public void PlayHitSpark(Vector3 pos)
    {
        if (hitSprite == null) return;

        GameObject obj = new GameObject("LaserHitSpark_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = 0.3f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(
            hitSparkLifetime * 0.6f, hitSparkLifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
        main.startColor = hitColor;
        main.maxParticles = 15;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 6)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.05f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(hitSprite);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 11;

        ps.Play();
        Destroy(obj, hitSparkLifetime + 0.5f);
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
