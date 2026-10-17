using UnityEngine;
using System.Collections;

public class FireballSkill : AutoSkillBase
{
    [Header("=== ファイヤーボール設定 ===")]
    [Tooltip("飛翔速度")]
    public float projectileSpeed = 8f;

    [Tooltip("最大飛距離")]
    public float maxDistance = 15f;

    [Tooltip("ファイヤーボールのPrefab")]
    public GameObject fireballPrefab;

    [Header("=== 発動前の演出 ===")]
    [Tooltip("発動（発射）までにかかる時間。この間に光が集まり魔法陣が展開する")]
    public float chargeDuration = 1f;

    [Tooltip("魔法陣・集まる光の大きさの倍率（2026-10-17 一回り小さくした。以前は1）")]
    public float visualScale = 0.7f;
    float CircleSize => magicCircleSize * visualScale;

    [Tooltip("光を集める演出に使うスプライト（Common/Glow流用可）")]
    public Sprite chargeGlowSprite;

    [Tooltip("光を集める演出の色")]
    public Color chargeGlowColor = new Color(1f, 0.6f, 0.2f, 1f);

    [Header("=== 魔法陣（レーザーと同じ方式） ===")]
    [Tooltip("魔法陣のスプライト")]
    public Sprite magicCircleSprite;

    [Tooltip("魔法陣の色（爆発と同系の赤橙）")]
    public Color magicCircleColor = new Color(1f, 0.5f, 0.15f, 0.85f);

    [Tooltip("魔法陣を何枚重ねるか")]
    public int magicCircleLayerCount = 2;

    [Tooltip("一番外側の魔法陣の直径")]
    public float magicCircleSize = 1.4f;

    [Tooltip("内側にいくほどサイズをどれくらい小さくするか")]
    public float magicCircleLayerScaleStep = 0.7f;

    [Tooltip("魔法陣の回転速度（度/秒）。外側が反時計回り、内側が時計回りになる")]
    public float magicCircleRotateSpeed = 160f;

    [Tooltip("発動後、魔法陣が消えるまでにさらに何倍まで拡大するか")]
    public float releaseFadeOutExpandMultiplier = 1.6f;

    // 発動条件：クールタイムが終わったら常に発動
    protected override bool CheckCondition() => true;

    protected override void OnActivate()
    {
        GameObject target = FindNearestEnemy();
        if (target == null || fireballPrefab == null)
        {
            Debug.Log("ファイヤーボール：敵またはPrefabがありません");
            return;
        }

        // レベルデータからダメージを計算
        float damage = 40f; // デフォルト値
        float radius = 2f;

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);
            if (lvData != null)
            {
                damage = CalculateDamageFromLevel(lvData);
                radius = 2f * lvData.rangeMultiplier;
            }
        }

        // プレイヤーの位置を基準にする
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        Vector3 spawnPos = playerObj != null
            ? playerObj.transform.position
            : transform.position;

        // ★ chargeDuration秒かけて、光を集めながら魔法陣を展開し、
        //   その後に実際にファイヤーボールを発射する
        StartCoroutine(ChargeAndLaunch(spawnPos, damage, radius));
    }

    IEnumerator ChargeAndLaunch(Vector3 spawnPos, float damage, float radius)
    {
        // ① 発動前に光を集める演出（爆発の予兆と同じ考え方）
        PlayGatherLight(spawnPos);

        // ② 魔法陣2枚を、回転させながら拡大して出現させる
        PlayChargeCircles(spawnPos);

        yield return new WaitForSeconds(chargeDuration);

        // ★ チャージ中に敵が動いている可能性があるので、狙いはここで取り直す
        GameObject target = FindNearestEnemy();
        Vector2 direction = target != null
            ? (target.transform.position - spawnPos).normalized
            : Vector2.up;

        // ③ 発射口の魔法陣：拡大しながらフェードアウトして消える
        PlayMuzzleCircleBurst(spawnPos, direction);

        // ④ ファイヤーボールを発射する
        GameObject fireball = Instantiate(
            fireballPrefab, spawnPos, Quaternion.identity);

        FireballProjectile proj =
            fireball.GetComponent<FireballProjectile>();

        if (proj != null)
        {
            proj.damage = damage;
            proj.radius = radius;
            proj.speed = projectileSpeed;
            proj.maxDistance = maxDistance;
            proj.Launch(direction);
        }
    }

    // ─── ① 光が集まる予兆：爆発と同じく、グローの粒を中心へ収束させる ───
    public void PlayGatherLight(Vector3 pos)
    {
        if (chargeGlowSprite == null) return;

        GameObject obj = new GameObject("FireballGatherLight_Auto");
        obj.transform.position = pos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.duration = chargeDuration;
        main.loop = false;
        main.startLifetime = chargeDuration;
        main.startSpeed = 0f; // Velocity over Lifetimeで動きを作る
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f * visualScale, 0.12f * visualScale);
        main.startColor = chargeGlowColor;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 40f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.3f, CircleSize * 0.6f);

        // ★ x/y/z/radialは全て同じモード（定数）で揃えないと
        //   「Particle Velocity curves must all be in the same mode」エラーになる
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.space = ParticleSystemSimulationSpace.World;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);
        velocityOverLifetime.radial = new ParticleSystem.MinMaxCurve(
            -Mathf.Max(1f, CircleSize) / Mathf.Max(0.05f, chargeDuration));

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0.4f);
        sizeCurve.AddKey(1f, 1f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material mat = new Material(shader);
        mat.mainTexture = chargeGlowSprite.texture;
        renderer.material = mat;
        RenderLayers.Set(renderer, "Effect");
        renderer.sortingOrder = 4;

        ps.Play();
        Destroy(obj, chargeDuration + 0.5f);
    }

    // ─── ② 魔法陣2枚が回転しながら拡大して出現する ───
    // 外側（1枚目）＝反時計回り、内側（2枚目）＝時計回り
    public void PlayChargeCircles(Vector3 pos)
    {
        if (magicCircleSprite == null) return;

        for (int i = 0; i < Mathf.Max(1, magicCircleLayerCount); i++)
        {
            float layerSize =
                CircleSize * Mathf.Pow(magicCircleLayerScaleStep, i);
            float layerRotateSpeed =
                magicCircleRotateSpeed * (i % 2 == 0 ? 1f : -1f);

            MagicCircleEffectManager.Spawn(
                magicCircleSprite,
                pos,
                new Vector2(layerSize, layerSize),
                rotateAngle: 0f,
                rotateSpeed: layerRotateSpeed,
                color: magicCircleColor,
                growDuration: chargeDuration,
                holdDuration: 0f,
                fadeOutDuration: 0.15f,
                sortingOrder: 4 + i);
        }
    }

    // ─── ③ 発射口の魔法陣バースト：拡大しながらフェードアウトして消える ───
    public void PlayMuzzleCircleBurst(Vector3 pos, Vector2 direction)
    {
        if (magicCircleSprite == null) return;

        float rotateAngle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        for (int i = 0; i < Mathf.Max(1, magicCircleLayerCount); i++)
        {
            float layerSize =
                CircleSize * Mathf.Pow(magicCircleLayerScaleStep, i);
            float rotateSpeed =
                magicCircleRotateSpeed * (i % 2 == 0 ? 1f : -1f);

            MagicCircleEffectManager.Spawn(
                magicCircleSprite,
                pos,
                new Vector2(layerSize, layerSize),
                rotateAngle: rotateAngle,
                rotateSpeed: rotateSpeed,
                color: magicCircleColor,
                growDuration: 0.1f,
                holdDuration: 0.05f,
                fadeOutDuration: 0.3f,
                sortingOrder: 8 + i,
                fadeOutExpandMultiplier: releaseFadeOutExpandMultiplier);
        }
    }

    protected override string GetNotifyMessage()
        => $"🔥 ファイヤーボール！（Lv{currentLevel}）";

    GameObject FindNearestEnemy()
    {
        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");
        GameObject nearest = null;
        float minDist = float.MaxValue;

        foreach (GameObject enemy in enemies)
        {
            float dist = Vector2.Distance(
                transform.position,
                enemy.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy;
            }
        }
        return nearest;
    }
}
