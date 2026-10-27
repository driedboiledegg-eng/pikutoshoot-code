using UnityEngine;
using System.Collections;

public class ExplosionSkill : DragSkillBase
{
    [Header("=== 爆発スキル設定 ===")]
    [Tooltip("爆発の範囲（半径）")]
    public float explosionRadius = 2f;

    [Tooltip("爆発のダメージ")]
    public float explosionDamage = 80f;

    [Tooltip("爆発エフェクトの表示時間（秒）")]
    public float explosionDuration = 0.4f;

    [Tooltip("爆発の予告円オブジェクト")]
    public GameObject indicatorObject;

    [Tooltip("爆発エフェクトオブジェクト")]
    public GameObject explosionObject;

    [Tooltip("①〜⑦の爆発演出（予兆・フラッシュ・炎・煙・ひび割れ・魔法陣ディゾルブ）を" +
             "まとめて再生するコンポーネント。このGameObjectに付けてここへ割り当てる")]
    public ExplosionEffectManager effectManager;

    // 爆発させる位置（ワールド座標）
    private Vector3 explosionWorldPos;

    protected override void Start()
    {
        base.Start();
        if (indicatorObject != null)
            indicatorObject.SetActive(false);
        if (explosionObject != null)
            explosionObject.SetActive(false);

        // ★ 狙い中ずっと表示される魔法陣の見た目・回転を設定
        if (effectManager != null)
            effectManager.SetupMagicCircleVisual(indicatorObject);
    }

    // ドラッグ開始：予告円（魔法陣）を表示
    protected override void OnDragStarted(Vector2 screenPos)
    {
        if (indicatorObject != null)
        {
            // ★ 前回のディゾルブで消えた状態のままにならないよう、
            //   魔法陣の見た目を元に戻してから表示する
            if (effectManager != null)
                effectManager.ResetMagicCircle(indicatorObject);

            indicatorObject.SetActive(true);
        }
    }

    // ドラッグ中：予告円を指の位置に移動
    protected override void OnDragging(Vector2 currentPos)
    {
        if (indicatorObject == null) return;

        // ✅ 修正したScreenToWorldを使う
        Vector3 worldPos = ScreenToWorld(currentPos);
        indicatorObject.transform.position = worldPos;

        SetIndicatorDiameter(explosionRadius * 2f);
    }

    // 予告円（魔法陣）の実際の見た目の直径をワールド単位で設定する。
    // ★ transform.localScaleはスプライトの元画像サイズに対する倍率なので、
    //   直径をそのまま入れると画像が大きいほど意図よりずっと巨大に
    //   表示されてしまう。sprite.bounds.size（実寸）で割って補正する。
    void SetIndicatorDiameter(float diameter)
    {
        if (indicatorObject == null) return;

        SpriteRenderer sr = indicatorObject.GetComponent<SpriteRenderer>();
        Vector2 nativeSize = (sr != null && sr.sprite != null)
            ? (Vector2)sr.sprite.bounds.size
            : Vector2.one;

        indicatorObject.transform.localScale = new Vector3(
            diameter / Mathf.Max(0.0001f, nativeSize.x),
            diameter / Mathf.Max(0.0001f, nativeSize.y),
            1f);
    }

    // ドラッグキャンセル：予告円を隠す
    protected override void OnDragCancelled()
    {
        if (indicatorObject != null)
            indicatorObject.SetActive(false);
    }

    // ドラッグ終了：爆発位置を記録
    protected override void OnDragEnded(Vector2 direction)
    {
        // 指を離した位置をワールド座標で記録
        explosionWorldPos = ScreenToWorld(dragEndPos);

        // ★ ここでは隠さない：魔法陣（indicatorObject）は爆発位置に
        //   残しておき、演出⑦（ディゾルブ）で消すのはExplode()内の
        //   effectManagerに任せる
        if (indicatorObject != null)
            indicatorObject.transform.position = explosionWorldPos;
    }

    // ★ 準備時間の開始時に呼ばれる（prepareDuration > 0のときだけ）
    // 力をためている予兆演出を、爆発位置に向けて再生する
    protected override void OnPrepareStart()
    {
        ApplyLevelData();

        if (effectManager != null)
        {
            effectManager.PlayCharge(
                explosionWorldPos, explosionRadius, prepareDuration);

            // ★ 発動地点に多重の魔法陣を浮かび上がらせる
            effectManager.PlayMagicCircles(
                explosionWorldPos, explosionRadius, prepareDuration);
        }
    }

    // スキル発動
    protected override void OnActivate()
    {
        // ★ OnPrepareStart()が呼ばれなかった場合（prepareDuration=0）に
        //   備えて、ここでも念のためレベルデータを反映する
        ApplyLevelData();
        StartCoroutine(Explode());
    }

    // レベルデータからダメージと範囲を計算する
    void ApplyLevelData()
    {
        if (skillData == null) return;

        SkillLevelData lvData = skillData.GetLevelData(currentLevel);
        if (lvData == null) return;

        explosionDamage = CalculateDamage(lvData);
        explosionRadius = 2f * lvData.rangeMultiplier;
    }
    // 爆発処理
    IEnumerator Explode()
    {
        // 爆発エフェクトを爆発位置に表示
        if (explosionObject != null)
        {
            explosionObject.SetActive(true);
            explosionObject.transform.position = explosionWorldPos;

            // 爆発範囲に合わせてサイズを変える
            float diameter = explosionRadius * 2f;
            explosionObject.transform.localScale =
                new Vector3(diameter, diameter, 1f);
        }

        Debug.Log($"💥 爆発！ 位置：{explosionWorldPos} 半径：{explosionRadius}");

        // 爆発範囲内の敵にダメージ（演出の長さに関係なく即時判定）
        HitEnemiesInExplosion();

        // ★ ①〜⑦の一連の演出（予兆〜魔法陣ディゾルブ）はダメージ判定とは
        //   切り離して並行再生する（yieldしない）。演出が数秒がかりでも
        //   ダメージや次のスキル使用のタイミングには影響させない。
        if (effectManager != null)
        {
            StartCoroutine(effectManager.PlaySequence(
                explosionWorldPos, explosionRadius, indicatorObject));
        }

        yield return new WaitForSeconds(explosionDuration);

        if (explosionObject != null)
            explosionObject.SetActive(false);
    }

    // 爆発範囲内の敵にダメージを与える
    void HitEnemiesInExplosion()
    {
        // OverlapCircleAll → 円の範囲内のすべてのColliderを取得
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            explosionWorldPos,  // 円の中心
            explosionRadius     // 半径
        );

        foreach (Collider2D hit in hits)
        {
            // ★ 使い手から見た相手（プレイヤーが使えば敵、敵が使えばプレイヤー）
            DamageOpponent(hit, explosionDamage);
        }
    }

    // ★ 敵（AI）が使う時：プレイヤーのいる場所を狙い、予告の魔法陣を出す
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction)
    {
        worldPos.z = 0f;
        explosionWorldPos = worldPos;
        OnDragStarted(Vector2.zero);
        if (indicatorObject != null)
        {
            indicatorObject.transform.position = worldPos;
            SetIndicatorDiameter(explosionRadius * 2f);
        }
    }

    Vector3 ScreenToWorld(Vector2 screenPos)
    {
        // ✅ カメラのZ位置を使って正確に変換する
        // Camera.main.nearClipPlane → カメラの最近接距離
        Vector3 screenPos3D = new Vector3(
           screenPos.x,
           screenPos.y,
           Mathf.Abs(Camera.main.transform.position.z) // ✅ 絶対値を使う
        );

        Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPos3D);

        // Z座標を0に固定（2Dゲームなので）
        worldPos.z = 0f;

        return worldPos;
    }
}