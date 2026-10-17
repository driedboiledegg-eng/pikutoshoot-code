using UnityEngine;

public class FireballProjectile : MonoBehaviour
{
    // FireballSkillから設定される
    [HideInInspector] public float damage = 40f;
    [HideInInspector] public float radius = 2f;
    [HideInInspector] public float speed = 8f;
    [HideInInspector] public float maxDistance = 15f;

    // ★ 敵のスキルから発射された場合はtrue
    [HideInInspector] public bool isEnemyProjectile = false;

    [Header("=== 通過後に残る煙・炎 ===")]
    [Tooltip("残留する煙のスプライト（爆発のSmoke流用可）")]
    public Sprite smokeSprite;

    [Tooltip("残留する炎のスプライト（爆発のFlame流用可）")]
    public Sprite flameSprite;

    [Tooltip("煙の色")]
    public Color smokeColor = new Color(0.08f, 0.08f, 0.08f, 1f);

    [Tooltip("炎の色")]
    public Color flameColor = new Color(1f, 0.35f, 0.05f, 1f);

    [Header("=== 見た目の大きさ ===")]
    [Tooltip("火の玉・煙・炎の軌跡の大きさの倍率（2026-10-17 一回り小さくした。以前は1）")]
    public float visualScale = 0.7f;

    [Header("=== 見た目の回転 ===")]
    [Tooltip("飛んでいる間、見た目がくるくる回転する速度（度/秒）")]
    public float visualRotateSpeed = 360f;

    // 飛んでいく方向
    private Vector2 moveDirection;

    // 飛んだ距離
    private float traveledDistance = 0f;

    // 出発位置
    private Vector3 startPosition;

    // 通過した後に残す煙・炎（爆発などで消えた後も、既に出た分は自然にフェードさせる）
    private ParticleSystem smokeTrailPS;
    private ParticleSystem flameTrailPS;

    void Start()
    {
        transform.localScale *= visualScale;
        smokeTrailPS = CreateSmokeTrail();
        flameTrailPS = CreateFlameTrail();
    }

    // 発動する（FireballSkillから呼ばれる）
    public void Launch(Vector2 direction)
    {
        moveDirection = direction.normalized;
        startPosition = transform.position;
    }

    void Update()
    {
        // 方向に向かって移動
        float step = speed * Time.deltaTime;
        transform.position += (Vector3)moveDirection * step;
        traveledDistance += step;

        // ★ 見た目をくるくる回転させる
        transform.Rotate(0f, 0f, visualRotateSpeed * Time.deltaTime);

        // 最大距離に達したら爆発
        if (traveledDistance >= maxDistance)
            Explode();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // ★ 敵のファイアボールはプレイヤーに当たったら爆発
        if (isEnemyProjectile && other.CompareTag("Player"))
        {
            Explode();
            return;
        }

        // ★ プレイヤーのファイアボールは敵に当たったら爆発
        if (!isEnemyProjectile && other.CompareTag("Enemy"))
        {
            Explode();
        }
    }

    // 爆発処理
    void Explode()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, radius);

        if (isEnemyProjectile)
        {
            // ★ 敵のファイアボール：プレイヤーにダメージ
            foreach (Collider2D hit in hits)
            {
                if (hit.CompareTag("Player"))
                {
                    PlayerController pc =
                        hit.GetComponent<PlayerController>();
                    if (pc != null)
                        pc.TakeDamage(damage);
                }
            }
        }
        else
        {
            // プレイヤーのファイアボール：敵にダメージ
            foreach (Collider2D hit in hits)
            {
                if (hit.CompareTag("Enemy"))
                {
                    EnemyController enemy =
                        hit.GetComponent<EnemyController>();
                    if (enemy != null)
                        enemy.TakeDamage(damage);
                }
            }
        }

        Debug.Log($"🔥 爆発！ 半径：{radius} " +
                  $"発射者：{(isEnemyProjectile ? "敵" : "プレイヤー")}");

        // ★ 通過後の煙・炎は、自分が消えても残り続けるように
        //   親から切り離してからそれぞれの寿命で自然に消す
        DetachTrail(smokeTrailPS, 2.5f);
        DetachTrail(flameTrailPS, 1.2f);

        Destroy(gameObject);
    }

    // ─── 通過した場所に薄く残る黒い煙 ─────────────
    ParticleSystem CreateSmokeTrail()
    {
        if (smokeSprite == null) return null;

        GameObject obj = new GameObject("FireballSmokeTrail_Auto");
        obj.transform.SetParent(transform);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
        main.startSpeed = 0f; // その場に置いていく＝軌跡になる
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f * visualScale, 0.45f * visualScale);
        main.startColor = smokeColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 12f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f * visualScale;

        // ★ x/y/zは全て同じモード（範囲指定）で揃える
        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 0.5f);
        sizeCurve.AddKey(1f, 1.5f);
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
                new GradientAlphaKey(0.5f, 0.3f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        // ★ 煙はAdditiveではなく通常のアルファブレンドにする
        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        Shader alphaShader = Shader.Find("Particles/Alpha Blended");
        if (alphaShader == null) alphaShader = Shader.Find("Sprites/Default");
        Material mat = new Material(alphaShader);
        mat.mainTexture = smokeSprite.texture;
        renderer.material = mat;
        renderer.sortingLayerName = "Effect";
        renderer.sortingOrder = 3;

        ps.Play();
        return ps;
    }

    // ─── 通過した場所に短く残る赤い炎 ─────────────
    ParticleSystem CreateFlameTrail()
    {
        if (flameSprite == null) return null;

        GameObject obj = new GameObject("FireballFlameTrail_Auto");
        obj.transform.SetParent(transform);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f * visualScale, 0.12f * visualScale);
        main.startColor = flameColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        var emission = ps.emission;
        emission.rateOverTime = 16f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.08f * visualScale;

        var velocityOverLifetime = ps.velocityOverLifetime;
        velocityOverLifetime.enabled = true;
        velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
        velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f, 0f);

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
                new GradientColorKey(flameColor, 0f),
                new GradientColorKey(new Color(0.3f, 0f, 0f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.8f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material mat = new Material(shader);
        mat.mainTexture = flameSprite.texture;
        renderer.material = mat;
        renderer.sortingLayerName = "Effect";
        renderer.sortingOrder = 4;

        ps.Play();
        return ps;
    }

    // 親（ファイヤーボール本体）から切り離して、既に出ている粒だけ自然に消す
    void DetachTrail(ParticleSystem ps, float destroyDelay)
    {
        if (ps == null) return;

        ps.transform.SetParent(null);

        var emission = ps.emission;
        emission.rateOverTime = 0f; // 新しい粒の発生を止める

        Destroy(ps.gameObject, destroyDelay);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
