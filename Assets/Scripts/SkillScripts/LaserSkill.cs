using UnityEngine;
using System.Collections;

public class LaserSkill : DragSkillBase
{
    [Header("=== レーザー設定 ===")]
    [Tooltip("レーザーの長さ")]
    public float laserLength = 10f;

    [Tooltip("レーザーの持続時間（秒）")]
    public float laserDuration = 0.5f;

    [Tooltip("レーザーのダメージ")]
    public float laserDamage = 50f;

    [Tooltip("レーザーの幅")]  // ✅ 追加
    public float laserWidth = 0.2f;

    [Tooltip("レーザーオブジェクト")]
    public GameObject laserObject;

    [Tooltip("方向矢印オブジェクト")]
    public GameObject arrowObject;

    [Tooltip("ビーム見た目の差し替え・発射フラッシュ・着弾スパークを" +
             "再生するコンポーネント。このGameObjectに付けてここへ割り当てる")]
    public LaserEffectManager effectManager;

    // プレイヤーの位置
    private Transform playerTransform;

    void Start()
    {
        // Playerを探す
        GameObject player =
            GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerTransform = player.transform;

        // 最初は非表示
        if (laserObject != null)
            laserObject.SetActive(false);
        if (arrowObject != null)
            arrowObject.SetActive(false);

        // ★ ビーム本体の見た目を専用テクスチャに差し替える
        if (effectManager != null)
            effectManager.ApplyBeamVisual(laserObject);
    }

    // ドラッグ開始：矢印を表示
    protected override void OnDragStarted(Vector2 screenPos)
    {
        if (arrowObject != null)
            arrowObject.SetActive(true);
    }

    // ドラッグ中：矢印の向きを更新
    protected override void OnDragging(Vector2 currentPos)
    {
        if (arrowObject == null || playerTransform == null) return;

        Vector2 dir = (currentPos - dragStartPos).normalized;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        arrowObject.transform.rotation =
            Quaternion.Euler(0, 0, angle - 90f);

        // ✅ 矢印の位置をプレイヤーから少しずらす
        float arrowLength = 5f; // 矢印の長さ
        Vector3 offset = new Vector3(dir.x, dir.y, 0) * arrowLength * 0.5f;
        arrowObject.transform.position =
            playerTransform.position + offset;
    }

    // ドラッグキャンセル：矢印を隠す
    protected override void OnDragCancelled()
{
    if (arrowObject != null)
    {
        arrowObject.transform.localScale =
            new Vector3(0.3f, 1.5f, 1f);
        arrowObject.SetActive(false);
    }
}

    // ★ 準備時間の開始時に呼ばれる（prepareDuration > 0のときだけ）
    // プレイヤーの位置に力をためる演出を再生する
    protected override void OnPrepareStart()
    {
        if (effectManager != null && playerTransform != null)
        {
            effectManager.PlayCharge(playerTransform.position, prepareDuration);

            // ★ 発射口に多重の魔法陣を浮かび上がらせる
            effectManager.PlayMuzzleCircles(
                playerTransform.position, fireDirection, prepareDuration);
        }
    }

    // スキル発動（SkillBaseのOnActivate）
    protected override void OnActivate()
{
    // ✅ Scaleをリセットしてから非表示
    if (arrowObject != null)
    {
        arrowObject.transform.localScale =
            new Vector3(0.3f, 1.5f, 1f);
        arrowObject.SetActive(false);
    }

    StartCoroutine(FireLaser());
}

    // レーザーを発射する
    IEnumerator FireLaser()
    {
        if (laserObject == null || playerTransform == null)
            yield break;

        laserObject.SetActive(true);

        Vector3 playerPos = playerTransform.position;

        float angle = Mathf.Atan2(fireDirection.y, fireDirection.x)
                      * Mathf.Rad2Deg;

        // レーザーの向きを設定
        laserObject.transform.rotation =
            Quaternion.Euler(0, 0, angle - 90f);

        // ✅ プレイヤーの位置からレーザーの半分ずらして配置
        // レーザーの根元がプレイヤーの位置になる
        Vector3 offset = (Vector3)(fireDirection.normalized * laserLength * 0.5f);
        laserObject.transform.position = playerPos + offset;

        // ★ ビーム画像の元サイズを考慮した正しいスケールを設定する
        //   （effectManagerが無い場合は従来通りの計算にフォールバック）
        Vector2 beamScale = effectManager != null
            ? effectManager.GetBeamScale(laserWidth, laserLength)
            : new Vector2(laserWidth, laserLength);
        laserObject.transform.localScale =
            new Vector3(beamScale.x, beamScale.y, 1f);

        // ★ 発射口にマズルフラッシュ ＋ 魔法陣が一気に解き放たれるバースト
        if (effectManager != null)
        {
            effectManager.PlayMuzzleFlash(playerPos);
            effectManager.PlayMuzzleCircleBurst(playerPos, fireDirection);
        }

        Debug.Log($"⚡ レーザー発射！ 方向：{fireDirection}");

        // レベルデータからダメージを計算
        float damage = laserDamage; // デフォルト値

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);
            if (lvData != null)
            {
                damage = CalculateDamage(lvData);
                // 範囲と持続時間もレベルで変化
                laserWidth = 0.2f * lvData.rangeMultiplier;
                laserDuration = 0.5f * lvData.durationMultiplier;
            }
        }

        HitEnemiesWithLaser(playerPos, fireDirection, damage);

        yield return new WaitForSeconds(laserDuration);

        laserObject.SetActive(false);
    }

    // レーザーの軌道上の敵にダメージを与える
    void HitEnemiesWithLaser(
        Vector3 origin, Vector2 direction, float damage)
    {
        // レーザーの中心座標を計算
        Vector3 center = origin + 
            (Vector3)(direction.normalized * laserLength * 0.5f);

        // レーザーの角度を計算
        float angle = Mathf.Atan2(direction.y, direction.x) 
                     * Mathf.Rad2Deg - 90f;

        // ✅ OverlapBoxAll → 指定した箱の範囲内のColliderを全取得
        // laserWidthが幅、laserLengthが長さ
        Collider2D[] hits = Physics2D.OverlapBoxAll(
            center,                              // 箱の中心
            new Vector2(laserWidth, laserLength),// 箱のサイズ
            angle                                // 箱の角度
        );

        foreach (Collider2D hit in hits)
        {
            if (hit != null && hit.CompareTag("Enemy"))
            {
                EnemyController enemy =
                    hit.GetComponent<EnemyController>();
                if (enemy != null)
               {
                    enemy.TakeDamage(damage);

                    // ★ 命中位置に着弾スパーク
                    if (effectManager != null)
                        effectManager.PlayHitSpark(hit.transform.position);

                    Debug.Log($"⚡ レーザーヒット！ {hit.name}");
                }
           }
        }
    }
}