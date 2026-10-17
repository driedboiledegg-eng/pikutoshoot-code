using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 爆発魔法の演出（①〜⑦）をまとめて再生するクラス
//
// ExplosionSkillと同じGameObjectに付けて使う。
// HitEffectManager.csと同じく、Prefabを使わずコードで
// パーティクル・スプライトを都度生成する方式にしている。
//
// 演出の流れ：
//   ① 光が集まる予兆（PlayCharge）
//   ② 白いフラッシュ（PlayFlash）
//   ③ 衝撃波・火花（PlayShockwave / PlayFlameSparks）
//   ④ 赤い炎の残留（PlayFlameResidue）
//   ⑤ 黒い煙（PlaySmoke）
//   ⑥ 地面のひび割れ（PlayCrack）
//   ⑦ 魔法陣（indicatorObject）のディゾルブ消滅（DissolveAndHide）
//
// 色は属性色（WeaponElement）とは独立させ、爆発らしい赤橙系で固定。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ExplosionEffectManager : MonoBehaviour
{
    [Header("=== 使用テクスチャ ===")]
    [Tooltip("①予兆・②フラッシュに使う丸い光のスプライト")]
    public Sprite glowSprite;

    [Tooltip("③衝撃波リングのスプライト")]
    public Sprite shockwaveSprite;

    [Tooltip("③火花・④炎の残留に使う炎のスプライト")]
    public Sprite flameSprite;

    [Tooltip("⑤煙のスプライト")]
    public Sprite smokeSprite;

    [Tooltip("⑥地面のひび割れのスプライト")]
    public Sprite crackSprite;

    [Tooltip("⑦魔法陣のディゾルブに使うノイズスプライト")]
    public Sprite dissolveNoiseSprite;

    [Tooltip("①予兆で発動地点に浮かび上がる魔法陣のスプライト")]
    public Sprite magicCircleSprite;

    [Header("=== 色設定（属性色とは独立、爆発らしい赤橙系）===")]
    public Color flashColor = new Color(1f, 0.95f, 0.8f, 1f);
    public Color shockwaveColor = new Color(1f, 0.8f, 0.5f, 1f);
    public Color flameSparkColor = new Color(1f, 0.55f, 0.1f, 1f);
    public Color flameResidueColor = new Color(1f, 0.3f, 0.05f, 1f);
    public Color smokeColor = new Color(0.06f, 0.06f, 0.06f, 1f);
    public Color crackColor = new Color(0.15f, 0.05f, 0.05f, 1f);
    public Color dissolveEdgeColor = new Color(1f, 0.45f, 0.1f, 1f);
    public Color magicCircleColor = new Color(1f, 0.5f, 0.15f, 0.85f);

    [Header("=== タイミング設定（秒）===")]
    [Tooltip("①光が集まる予兆の長さ")]
    public float chargeDuration = 0.25f;

    [Tooltip("②フラッシュの長さ")]
    public float flashDuration = 0.12f;

    [Tooltip("③衝撃波リングが広がりきるまでの長さ")]
    public float shockwaveDuration = 0.35f;

    [Tooltip("④炎の残留がどれくらい残るか")]
    public float flameResidueDuration = 2.2f;

    [Tooltip("⑤煙がどれくらい残るか")]
    public float smokeDuration = 3f;

    [Tooltip("⑥ひび割れがフェードインする長さ")]
    public float crackFadeInDuration = 0.15f;

    [Tooltip("⑥ひび割れの大きさ（爆発半径に対する倍率）")]
    public float crackSizeMultiplier = 0.4f;

    [Tooltip("⑥ひび割れを演出終了後も爆発跡として残し続けるか")]
    public bool crackPersists = false;

    [Tooltip("⑥crackPersists=falseのとき、ひび割れが消え始めるまでの長さ")]
    public float crackLifetime = 2f;

    [Tooltip("⑥crackPersists=falseのとき、ひび割れが消えるまでのフェード時間")]
    public float crackFadeOutDuration = 1.2f;

    [Tooltip("⑦魔法陣がディゾルブして消えるまでの長さ")]
    public float dissolveDuration = 0.8f;

    [Header("=== ①予兆で浮かび上がる魔法陣（発動地点）===")]
    [Tooltip("発動地点に出す魔法陣を何枚重ねるか（回転方向を互い違いにして厚みを出す）")]
    public int magicCircleLayerCount = 2;

    [Tooltip("外側の魔法陣が最終的に何倍のサイズになるか（爆発半径に対する倍率）")]
    public float magicCircleOuterScale = 1.6f;

    [Tooltip("内側にいくほどサイズをどれくらい小さくするか（0.7なら1枚ごとに70%）")]
    public float magicCircleLayerScaleStep = 0.7f;

    [Tooltip("一番外側の魔法陣の回転速度（度/秒）。1枚ごとに逆回転させる")]
    public float magicCircleRotateSpeed = 120f;

    // ⑦で使うディゾルブ用マテリアル（一度作ったら使い回す）
    private Material magicCircleMaterial;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 演出②〜⑦をまとめて再生する
    //
    // ①の予兆（光が集まる演出）は、ExplosionSkill.csの準備時間
    // （prepareDuration）中にPlayCharge()で別途再生される。
    // ここではその後の②〜⑦のみを担当する。
    //
    // ExplosionSkill.csのExplode()から、ダメージ判定とは
    // 別にStartCoroutineで（yieldせず）呼び出す想定。
    // こうすることで、演出の長さがダメージ発生や次のスキル
    // 使用のタイミングに影響しない。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public IEnumerator PlaySequence(Vector3 pos, float radius, GameObject magicCircle)
    {
        // ② フラッシュ ＋ 魔法陣が一気に解き放たれるバースト ＋ ③ 衝撃波・火花・ひび割れ
        PlayFlash(pos, radius);
        PlayReleaseBurst(pos, radius);
        PlayShockwave(pos, radius);
        PlayFlameSparks(pos, radius);
        PlayCrack(pos, radius);
        yield return new WaitForSeconds(flashDuration);

        // ④ 炎の残留 ＋ ⑤ 煙
        PlayFlameResidue(pos);
        PlaySmoke(pos);

        // 炎と煙が見え切る手前まで待ってから魔法陣を消し始める
        yield return new WaitForSeconds(Mathf.Max(0f, smokeDuration * 0.5f));

        // ⑦ 魔法陣のディゾルブ
        if (magicCircle != null)
            yield return StartCoroutine(DissolveAndHide(magicCircle));
    }

    // 次回使用に備えて魔法陣を元の見た目（消える前の状態）に戻す
    // ExplosionSkill.csのOnDragStarted()から呼ぶ想定
    public void ResetMagicCircle(GameObject magicCircle)
    {
        if (magicCircle == null || magicCircleMaterial == null) return;
        magicCircleMaterial.SetFloat("_DissolveAmount", 0f);
    }

    // indicatorObject（狙い中〜発動までずっと表示される魔法陣）の
    // 見た目をmagicCircleSpriteに差し替え、常時ゆっくり回転させる。
    // ExplosionSkill.csのStart()から一度だけ呼ぶ想定
    public void SetupMagicCircleVisual(GameObject magicCircle)
    {
        if (magicCircle == null || magicCircleSprite == null) return;

        SpriteRenderer sr = magicCircle.GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.sprite = magicCircleSprite;

        if (magicCircle.GetComponent<MagicCircleSpinner>() == null)
        {
            MagicCircleSpinner spinner = magicCircle.AddComponent<MagicCircleSpinner>();
            spinner.rotateSpeed = magicCircleRotateSpeed * 0.4f;
        }
    }

    // ─── ① 光が集まる予兆 ─────────────────────────
    // グローの粒を、爆心地に向かって収束させる。
    // ExplosionSkill.csの準備時間（prepareDuration）中に、
    // OnPrepareStart()から呼ばれる想定。
    // duration省略時はchargeDurationフィールドの値を使う。
    public void PlayCharge(Vector3 pos, float radius, float duration = -1f)
    {
        if (glowSprite == null) return;
        if (duration <= 0f) duration = chargeDuration;

        GameObject obj = new GameObject("ExplosionCharge_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.startLifetime = duration;
        main.startSpeed = 0f; // Velocity over Lifetimeで動きを作る
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = flashColor;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 60f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.1f, radius);

        // ★ 粒を爆心地へ収束させる：Radial速度をマイナスにする
        // ★ x/y/z/radialは全て同じモード（定数）で揃えないと
        //   「Particle Velocity curves must all be in the same mode」エラーになる
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.radial = new ParticleSystem.MinMaxCurve(
            -Mathf.Max(1f, radius) / Mathf.Max(0.05f, duration));

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0.4f);
        sizeCurve.AddKey(1f, 1f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(glowSprite);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 10;

        ps.Play();
        Destroy(obj, duration + 0.5f);
    }

    // ─── ① 発動地点に浮かび上がる魔法陣（複数枚重ね）───
    // 回転方向を1枚ごとに逆にして、多重に回る魔法陣らしい厚みを出す。
    // duration経過（＝発動の瞬間）で、そのままパッと解き放たれるように
    // 一瞬だけ大きくフラッシュしてから消える。
    public void PlayMagicCircles(Vector3 pos, float radius, float duration)
    {
        if (magicCircleSprite == null) return;
        if (duration <= 0f) duration = chargeDuration;

        float scale = Mathf.Max(0.3f, radius * 2f * magicCircleOuterScale);

        for (int i = 0; i < Mathf.Max(1, magicCircleLayerCount); i++)
        {
            float layerScale = scale * Mathf.Pow(magicCircleLayerScaleStep, i);
            float rotateSpeed = magicCircleRotateSpeed * (i % 2 == 0 ? 1f : -1f);

            MagicCircleEffectManager.Spawn(
                magicCircleSprite,
                pos,
                new Vector2(layerScale, layerScale),
                rotateAngle: 0f,
                rotateSpeed: rotateSpeed,
                color: magicCircleColor,
                growDuration: duration,
                holdDuration: 0f,
                fadeOutDuration: 0.15f,
                sortingOrder: 4 + i);
        }
    }

    // ─── ② 魔法陣が一気に解き放たれるバースト ─────
    // ①でため込んだ魔法陣が、発動の瞬間に大きく広がって消える。
    // 「力を一気に解き放つ」感を出す一発演出。
    void PlayReleaseBurst(Vector3 pos, float radius)
    {
        if (magicCircleSprite == null) return;

        float scale = Mathf.Max(0.5f, radius * 2f * magicCircleOuterScale * 1.4f);

        MagicCircleEffectManager.Spawn(
            magicCircleSprite,
            pos,
            new Vector2(scale, scale),
            rotateAngle: 0f,
            rotateSpeed: magicCircleRotateSpeed * 2f,
            color: magicCircleColor,
            growDuration: flashDuration * 0.8f,
            holdDuration: 0f,
            fadeOutDuration: flashDuration,
            sortingOrder: 8);
    }

    // ─── ② 白いフラッシュ ─────────────────────────
    // 一瞬で拡大しながら白飛びし、急速に消える
    void PlayFlash(Vector3 pos, float radius)
    {
        if (glowSprite == null) return;

        GameObject obj = new GameObject("ExplosionFlash_Auto");
        obj.transform.position = pos;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = glowSprite;
        sr.color = flashColor;
        sr.material = CreateAdditiveMaterial(glowSprite);
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = 12;

        StartCoroutine(AnimateScaleAndFade(
            obj.transform, sr,
            startScale: Mathf.Max(0.1f, radius * 0.3f),
            endScale: Mathf.Max(0.2f, radius * 1.6f),
            duration: flashDuration));

        Destroy(obj, flashDuration + 0.3f);
    }

    // ─── ③ 衝撃波リング ───────────────────────────
    void PlayShockwave(Vector3 pos, float radius)
    {
        if (shockwaveSprite == null) return;

        GameObject obj = new GameObject("ExplosionShockwave_Auto");
        obj.transform.position = pos;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = shockwaveSprite;
        sr.color = shockwaveColor;
        sr.material = CreateAdditiveMaterial(shockwaveSprite);
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = 9;

        StartCoroutine(AnimateScaleAndFade(
            obj.transform, sr,
            startScale: 0.1f,
            endScale: Mathf.Max(0.5f, radius * 2.2f),
            duration: shockwaveDuration));

        Destroy(obj, shockwaveDuration + 0.3f);
    }

    // ─── ③ 火花・炎の飛散 ─────────────────────────
    void PlayFlameSparks(Vector3 pos, float radius)
    {
        if (flameSprite == null) return;

        GameObject obj = new GameObject("ExplosionFlameSparks_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(
            Mathf.Max(1f, radius * 2f), Mathf.Max(2f, radius * 5f));
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = flameSparkColor;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        int count = Mathf.RoundToInt(Mathf.Clamp(radius * 8f, 10, 40));
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)count)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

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
                new GradientColorKey(flameSparkColor, 0f),
                new GradientColorKey(new Color(0.4f, 0f, 0f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(flameSprite);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 11;

        ps.Play();
        Destroy(obj, 1.5f);
    }

    // ─── ④ 赤い炎が跡に残る ───────────────────────
    void PlayFlameResidue(Vector3 pos)
    {
        if (flameSprite == null) return;

        GameObject obj = new GameObject("ExplosionFlameResidue_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = flameResidueDuration;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startColor = flameResidueColor;
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 20f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.3f;

        // 炎がゆらゆらと弱く立ち上る
        // ★ x/y/zは全て同じモード（範囲指定）で揃える
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(flameResidueColor, 0f),
                new GradientColorKey(new Color(0.2f, 0f, 0f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.9f, 0f),
                new GradientAlphaKey(0.5f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAdditiveMaterial(flameSprite);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 6;

        // 演出の長さ分だけ発生させ、その後は残った粒が消えるのを待って破棄
        StartCoroutine(StopEmissionAfter(ps, flameResidueDuration));
        ps.Play();
        Destroy(obj, flameResidueDuration + 1.5f);
    }

    // ─── ⑤ 黒い煙 ─────────────────────────────────
    void PlaySmoke(Vector3 pos)
    {
        if (smokeSprite == null) return;

        GameObject obj = new GameObject("ExplosionSmoke_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = smokeDuration;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startColor = smokeColor;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 8f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.25f;

        // ★ x/y/zは全て同じモード（範囲指定）で揃える
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        // ★ 煙が広がっていくように、時間とともに大きくする
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0.5f);
        sizeCurve.AddKey(1f, 2f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(smokeColor, 0f),
                new GradientColorKey(smokeColor, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.6f, 0.3f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        // ★ 煙はAdditiveではなく通常のアルファブレンドにする
        //   Additiveだと黒い煙が光ってしまい黒く見えなくなる
        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.material = CreateAlphaBlendedMaterial(smokeSprite);
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 7;

        StartCoroutine(StopEmissionAfter(ps, smokeDuration));
        ps.Play();
        Destroy(obj, smokeDuration + 3f);
    }

    // ─── ⑥ 地面のひび割れ ─────────────────────────
    void PlayCrack(Vector3 pos, float radius)
    {
        if (crackSprite == null) return;

        GameObject obj = new GameObject("ExplosionCrack_Auto");
        obj.transform.position = pos;
        float crackScale = radius * crackSizeMultiplier;
        obj.transform.localScale = new Vector3(crackScale, crackScale, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = crackSprite;
        sr.color = new Color(crackColor.r, crackColor.g, crackColor.b, 0f);
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = 1; // 地面に張り付くよう低めのorderにする

        StartCoroutine(FadeIn(sr, crackColor, crackFadeInDuration));

        // crackPersists=trueの場合はここではDestroyしない（爆発跡として残す）
        if (!crackPersists)
            StartCoroutine(FadeOutAndDestroy(obj, sr, crackLifetime, crackFadeOutDuration));
    }

    // ─── ⑦ 魔法陣のディゾルブ ─────────────────────
    IEnumerator DissolveAndHide(GameObject magicCircle)
    {
        SpriteRenderer sr = magicCircle.GetComponent<SpriteRenderer>();
        if (sr == null) yield break;

        if (magicCircleMaterial == null)
        {
            Shader dissolveShader = Shader.Find("Custom/MagicCircleDissolve");
            if (dissolveShader == null)
            {
                Debug.LogWarning(
                    "MagicCircleDissolveシェーダーが見つかりません。" +
                    "Assets/Effects/Explosion/Shaders/MagicCircleDissolve.shader " +
                    "がプロジェクトに存在するか確認してください。");
                magicCircle.SetActive(false);
                yield break;
            }

            magicCircleMaterial = new Material(dissolveShader);
            if (dissolveNoiseSprite != null)
                magicCircleMaterial.SetTexture("_DissolveTex", dissolveNoiseSprite.texture);
            magicCircleMaterial.SetColor("_EdgeColor", dissolveEdgeColor);
            magicCircleMaterial.SetFloat("_DissolveAmount", 0f);
        }

        sr.material = magicCircleMaterial;

        float t = 0f;
        while (t < dissolveDuration)
        {
            t += Time.deltaTime;
            float amount = Mathf.Clamp01(t / dissolveDuration);
            magicCircleMaterial.SetFloat("_DissolveAmount", amount);
            yield return null;
        }

        magicCircleMaterial.SetFloat("_DissolveAmount", 1f);
        magicCircle.SetActive(false);
    }

    // ─── 共通ヘルパー ─────────────────────────────

    // スケールを拡大させながらアルファをフェードアウトさせる
    // （②フラッシュ・③衝撃波で共用）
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

    IEnumerator FadeIn(SpriteRenderer sr, Color targetColor, float duration)
    {
        float elapsed = 0f;
        Color from = new Color(targetColor.r, targetColor.g, targetColor.b, 0f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float ratio = Mathf.Clamp01(elapsed / duration);
            sr.color = Color.Lerp(from, targetColor, ratio);
            yield return null;
        }
        sr.color = targetColor;
    }

    IEnumerator FadeOutAndDestroy(
        GameObject obj, SpriteRenderer sr, float delay, float fadeDuration)
    {
        yield return new WaitForSeconds(delay);

        Color startColor = sr.color;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / fadeDuration);
            sr.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
            yield return null;
        }
        Destroy(obj);
    }

    IEnumerator StopEmissionAfter(ParticleSystem ps, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (ps != null)
        {
            var emission = ps.emission;
            emission.rateOverTime = 0f;
        }
    }

    // 炎・グロー・火花用：加算合成（発光して見える）
    Material CreateAdditiveMaterial(Sprite sprite)
    {
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        if (sprite != null)
            mat.mainTexture = sprite.texture;
        return mat;
    }

    // 煙用：通常のアルファブレンド（発光させない）
    Material CreateAlphaBlendedMaterial(Sprite sprite)
    {
        Shader shader = Shader.Find("Particles/Alpha Blended");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        if (sprite != null)
            mat.mainTexture = sprite.texture;
        return mat;
    }
}
