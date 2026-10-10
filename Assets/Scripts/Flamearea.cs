using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// 火の呪符が作る「炎の持続ダメージエリア」
// 弾の軌跡に自動で生成される
// 3秒間その場にとどまり、触れた敵に継続ダメージを与える
public class FlameArea : MonoBehaviour
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 外から設定される値（WeaponProjectileから渡される）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    [HideInInspector] public float damage   = 10f;
    [HideInInspector] public float duration = 3f;
    [HideInInspector] public float tickRate = 0.5f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 内部変数
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    private List<EnemyController> enemiesInArea =
        new List<EnemyController>();

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 起動時の処理
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Start()
    {
        CreateFlameParticle();
        Destroy(gameObject, duration);
        StartCoroutine(DamageTick());
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // tickRateごとに範囲内の敵にダメージを与える
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator DamageTick()
    {
        while (true)
        {
            yield return new WaitForSeconds(tickRate);

            enemiesInArea.RemoveAll(e => e == null);

            List<EnemyController> snapshot =
                new List<EnemyController>(enemiesInArea);

            foreach (EnemyController enemy in snapshot)
            {
                if (enemy == null) continue;
                enemy.TakeDamage(damage);
                HitEffectManager.PlayNormalHit(
                    enemy.transform.position);
            }

            if (enemiesInArea.Count > 0)
                Debug.Log($"🔥 炎エリア：{enemiesInArea.Count}体に" +
                          $"ダメージ {damage}！");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 敵がエリアに入ってきたとき
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;

        EnemyController enemy =
            other.GetComponent<EnemyController>();

        if (enemy != null && !enemiesInArea.Contains(enemy))
        {
            enemiesInArea.Add(enemy);
            Debug.Log($"🔥 敵がエリアに入った：{other.name}");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 敵がエリアから出ていったとき
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;

        EnemyController enemy =
            other.GetComponent<EnemyController>();

        if (enemy != null)
        {
            enemiesInArea.Remove(enemy);
            Debug.Log($"🔥 敵がエリアを出た：{other.name}");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 炎パーティクルをコードで生成する
    //
    // 修正のポイント：
    //   ① 粒を小さく・半透明にする
    //   ② 横には広がらず上に向かって燃え上がる
    //   ③ ゆらゆら揺れる（noiseモジュール）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void CreateFlameParticle()
    {
        // ─── ベースの炎（赤オレンジ）───────────────────
        CreateFlameLayer(
            layerName:     "FlameBase",
            rateOverTime:  25f,
            startSizeMin:  0.04f,  // ★ 小さくした
            startSizeMax:  0.08f,  // ★ 小さくした
            startSpeedMin: 0.5f,
            startSpeedMax: 1.0f,
            startLifetime: 0.5f,
            startColor:    new Color(1f, 0.3f, 0f, 0.7f), // ★ 半透明
            endColor:      new Color(1f, 0.7f, 0f, 0f),
            shapeRadius:   0.25f,  // ★ 広がりを抑える
            sortingOrder:  10
        );

        // ─── 炎の芯（明るい黄色）────────────────────────
        CreateFlameLayer(
            layerName:     "FlameCore",
            rateOverTime:  15f,
            startSizeMin:  0.02f,  // ★ さらに小さく
            startSizeMax:  0.05f,
            startSpeedMin: 0.8f,
            startSpeedMax: 1.5f,
            startLifetime: 0.35f,
            startColor:    new Color(1f, 0.9f, 0.2f, 0.8f), // ★ 半透明
            endColor:      new Color(1f, 1f,   0.5f, 0f),
            shapeRadius:   0.1f,   // ★ 中心付近のみ
            sortingOrder:  11
        );

        // ─── 煙・余熱（暗いオレンジ）───────────────────
        CreateFlameLayer(
            layerName:     "FlameSpark",
            rateOverTime:  8f,
            startSizeMin:  0.03f,
            startSizeMax:  0.06f,
            startSpeedMin: 0.2f,
            startSpeedMax: 0.5f,
            startLifetime: 0.8f,
            startColor:    new Color(0.8f, 0.2f, 0f, 0.4f), // ★ 薄め
            endColor:      new Color(0.2f, 0.1f, 0f, 0f),
            shapeRadius:   0.3f,
            sortingOrder:  9
        );
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 炎パーティクルを1層作るヘルパーメソッド
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void CreateFlameLayer(
        string layerName,
        float  rateOverTime,
        float  startSizeMin,
        float  startSizeMax,
        float  startSpeedMin,
        float  startSpeedMax,
        float  startLifetime,
        Color  startColor,
        Color  endColor,
        float  shapeRadius,
        int    sortingOrder)
    {
        // ① 子オブジェクトを作る
        GameObject obj = new GameObject(layerName);
        obj.transform.SetParent(transform);
        obj.transform.localPosition = Vector3.zero;

        // ② ParticleSystemを追加する
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        // ③ 基本設定
        var main = ps.main;
        main.loop         = true;
        main.maxParticles = 200;

        // 粒が残る時間（ランダムにすると自然な炎に見える）
        main.startLifetime =
            new ParticleSystem.MinMaxCurve(
                startLifetime * 0.8f,
                startLifetime * 1.2f);

        // 粒の速さ（ランダムにするとゆらゆら感が出る）
        main.startSpeed =
            new ParticleSystem.MinMaxCurve(
                startSpeedMin,
                startSpeedMax);

        // 粒のサイズ（ランダムにすると自然に見える）
        main.startSize =
            new ParticleSystem.MinMaxCurve(
                startSizeMin,
                startSizeMax);

        // ★ 最初から半透明の色を設定する
        main.startColor = startColor;

        // ワールド座標で動かす（炎が一定の場所に残るようにする）
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        // 回転をランダムにしてゆらゆら感を出す
        main.startRotation =
            new ParticleSystem.MinMaxCurve(
                -20f * Mathf.Deg2Rad,
                 20f * Mathf.Deg2Rad);

        // ④ 粒の出る量
        var emission = ps.emission;
        emission.rateOverTime = rateOverTime;

        // ⑤ 粒が出る形の設定
        // ★ Cone（上方向に向かって広がる円錐形）を使う
        // → 横には広がらず、上に向かって燃え上がる形になる
        var shape = ps.shape;
        shape.enabled   = true;
        shape.shapeType = ParticleSystemShapeType.Cone;

        // ★ Coneの角度を小さくすると細く上に伸びる
        // 30度にして「地面から上に向かって燃える」形にする
        shape.angle  = 30f;
        shape.radius = shapeRadius;

        // ★ 上方向（Y軸上）に粒を飛ばす
        // このゲームは縦スクロールなので、上 = 画面上方向
        // Euler(-90, 0, 0) でパーティクルが上に向かう
        obj.transform.localRotation =
            Quaternion.Euler(-90f, 0f, 0f);

        // ⑥ 粒がだんだん大きくなってから消える（炎らしさの核心）
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f,   0.2f); // 最初は小さく
        sizeCurve.AddKey(0.4f, 1.0f); // 膨らんで最大に
        sizeCurve.AddKey(1f,   0f);   // 消える
        sizeOverLifetime.size =
            new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // ⑦ 粒の色と透明度が時間とともに変化する
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(startColor, 0f),
                new GradientColorKey(endColor,   0.7f),
                new GradientColorKey(endColor,   1f)
            },
            new GradientAlphaKey[]
            {
                // ★ 最初から半透明で始まり、最後は消える
                new GradientAlphaKey(0f,   0f),   // フェードイン
                new GradientAlphaKey(0.6f, 0.1f), // すぐ見える
                new GradientAlphaKey(0.5f, 0.5f), // 中間で少し薄く
                new GradientAlphaKey(0f,   1f)    // 消える
            }
        );
        colorOverLifetime.color =
            new ParticleSystem.MinMaxGradient(gradient);

        // ⑧ 粒がゆらゆら揺れる設定（炎のゆらぎ）
        var noise = ps.noise;
        noise.enabled     = true;
        noise.strength    = 0.15f; // ★ 揺れを小さくした
        noise.frequency   = 1.5f;
        noise.scrollSpeed = 0.5f;

        // ⑨ レンダラーの設定
        var pRenderer = ps.GetComponent<ParticleSystemRenderer>();
        pRenderer.material = new Material(
            Shader.Find("Hidden/Internal-Colored"));
        pRenderer.sortingLayerName = "Effect";
        pRenderer.sortingOrder     = sortingOrder;

        // ⑩ 再生開始
        ps.Play();
    }
}