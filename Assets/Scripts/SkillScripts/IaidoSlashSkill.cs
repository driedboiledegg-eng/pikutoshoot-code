using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// 居合斬りスキル
// AutoSkillBase（自動発動）を継承している
//
// 動きの流れ：
// ① 毎フレーム、射程内に敵・敵弾がいるかチェックする
// ② 入ってきたら → 扇形の薙ぎ払いを発動！
// ③ 扇形内の敵・敵弾すべてにダメージを与える
// ④ エフェクトを表示する
// ⑤ クールタイム開始
public class IaidoSlashSkill : AutoSkillBase
{
    [Header("=== 居合斬り 設定 ===")]

    [Tooltip("感知する射程（この距離に入ったら発動）\n" +
             "デフォルト：4.0")]
    public float detectionRange = 4.0f;

    [Tooltip("扇形の角度（左右合計）\n" +
             "例：120 → 左60度〜右60度の範囲\n" +
             "デフォルト：120")]
    public float slashAngle = 120f;

    [Tooltip("扇形の半径（実際の攻撃が届く距離）\n" +
             "detectionRangeと同じかやや大きめにするとよい\n" +
             "デフォルト：4.0")]
    public float slashRadius = 4.0f;

    [Tooltip("エフェクトの表示時間（秒）\n" +
             "デフォルト：0.3")]
    public float effectDuration = 0.3f;

    [Tooltip("扇形エフェクトの色\n" +
             "デフォルト：白")]
    public Color slashColor = Color.white;

    [Tooltip("扇形が0度から全開まで振り抜かれる時間（秒）\n" +
             "短いほど「一瞬で斬った」感が出る\nデフォルト：0.08")]
    public float sweepDuration = 0.08f;

    [Tooltip("閃光が光ってから、実際に斬る（ダメージ・衝撃波・斬撃エフェクト）までの間（秒）")]
    public float slashDelay = 0.15f;

    [Header("=== 予兆のフラッシュ（攻撃目標位置に発生） ===")]
    [Tooltip("攻撃目標位置に光るフラッシュのスプライト（横長の閃光テクスチャ推奨）")]
    public Sprite flashSprite;

    [Tooltip("フラッシュの色")]
    public Color flashColor = new Color(1f, 1f, 0.9f, 0.9f);

    [Tooltip("フラッシュの長さ")]
    public float flashSize = 2.6f;

    [Tooltip("フラッシュを進行方向にどれくらいつぶすか（1なら正円）")]
    public float flashSquish = 0.4f;

    [Header("=== 衝撃波リング（プレイヤー位置から拡大） ===")]
    [Tooltip("衝撃波リングのスプライト（Common/ShockwaveRing流用可）")]
    public Sprite shockwaveRingSprite;

    [Tooltip("衝撃波リングの色")]
    public Color shockwaveColor = new Color(1f, 1f, 1f, 0.8f);

    [Tooltip("衝撃波リングが広がりきるまでの時間（短いほど速く広がる）")]
    public float shockwaveDuration = 0.15f;

    [Tooltip("衝撃波リングの最大直径（攻撃範囲=slashRadius*2 に対する倍率）")]
    public float shockwaveSizeMultiplier = 1.6f;

    [Header("=== 斬撃エフェクト（攻撃範囲に表示） ===")]
    [Tooltip("攻撃範囲に表示する斬撃エフェクトのスプライト（横長の斬撃テクスチャ推奨）")]
    public Sprite slashArcSprite;

    [Tooltip("斬撃エフェクトの色")]
    public Color slashArcColor = new Color(1f, 1f, 1f, 0.9f);

    [Tooltip("斬撃エフェクトの長さ（slashRadiusに対する倍率）")]
    public float slashArcLengthMultiplier = 0.7f;

    [Tooltip("斬撃エフェクトを進行方向と垂直にどれくらいつぶすか")]
    public float slashArcSquish = 0.5f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 発動条件チェック（AutoSkillBaseから毎フレーム呼ばれる）
    // 「trueを返すと発動する」という決まり
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override bool CheckCondition()
    {
        // 射程内に「敵キャラ」または「敵の弾」がいるか調べる
        return IsAnyThreatInRange();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // スキル発動！（AutoSkillBaseから呼ばれる）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override void OnActivate()
    {
        // ① ダメージを計算する（レベルに応じた値）
        float damage = 50f; // デフォルト値

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);

            if (lvData != null)
            {
                // ★ 統一ダメージ計算式（基礎ダメージ + 攻撃力×参照率）
                damage = CalculateDamageFromLevel(lvData);

                // レベルが上がると扇形が広がる
                slashRadius = detectionRange * lvData.rangeMultiplier;
            }
        }

        // ② 攻撃目標位置に予兆のフラッシュを出す
        //    （まだ斬ってはいない：ここではダメージ判定を行わない）
        Vector2 facingDir = GetFacingDirection();
        Vector3 targetPos = GetTargetPosition(facingDir);
        PlaySlashFlash(facingDir, targetPos);

        // ③ slashDelay秒後に実際に斬る（ダメージ・衝撃波・斬撃エフェクト）
        StartCoroutine(DelayedSlash(damage));
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 予兆フラッシュの後、少し間を置いてから実際に斬る
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator DelayedSlash(float damage)
    {
        yield return new WaitForSeconds(slashDelay);

        // ★ 遅延の間に敵が動いている可能性があるので、狙う方向はここで取り直す
        Vector2 facingDir = GetFacingDirection();

        // ① 扇形内の全対象を攻撃する（居合斬りは斬った瞬間に判定が決まる）
        SlashInFanShape(damage);

        // ② エフェクトを表示する（判定は既に終わっているので、こちらは残像扱い）
        PlayShockwaveRing();
        PlaySlashArc(facingDir);
        StartCoroutine(ShowSlashEffect());

        Debug.Log($"⚔️ 居合斬り発動！ ダメージ:{damage} " +
                  $"範囲:{slashRadius} 角度:{slashAngle}度");
    }

    // 攻撃目標位置を決める：一番近い敵がいればその位置、
    // いなければ正面方向にslashRadius分だけ進んだ位置
    Vector3 GetTargetPosition(Vector2 fallbackDir)
    {
        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        GameObject nearest = null;
        float minDist = float.MaxValue;

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue;
            float dist = Vector2.Distance(
                transform.position, enemy.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy;
            }
        }

        if (nearest != null)
            return nearest.transform.position;

        return transform.position +
            (Vector3)(fallbackDir.normalized * slashRadius);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 射程内に脅威（敵・敵弾）がいるかチェックする
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    bool IsAnyThreatInRange()
    {
        // 自分の周囲 detectionRange の円の中にある全Colliderを取得する
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, detectionRange);

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;

            // 敵キャラが範囲内にいる？
            if (hit.CompareTag("Enemy"))
                return true;

            // 敵の弾が範囲内にある？
            WeaponProjectile proj =
                hit.GetComponent<WeaponProjectile>();
            if (proj != null && proj.isEnemyProjectile)
                return true;
        }

        return false; // 何もいなかった
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 扇形内の敵・敵弾をまとめて攻撃する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void SlashInFanShape(float damage)
    {
        // 扇形の「正面方向」を決める
        // → プレイヤーから一番近い敵の方向を正面にする
        Vector2 facingDir = GetFacingDirection();

        // slashRadius の円内にある全Colliderを取得する
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position, slashRadius);

        int hitCount = 0;

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;

            // 扇形の角度内にいるかチェックする
            if (!IsInFanShape(hit.transform.position, facingDir))
                continue;

            // ① 敵キャラへのダメージ
            if (hit.CompareTag("Enemy"))
            {
                EnemyController enemy =
                    hit.GetComponent<EnemyController>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage);
                    HitEffectManager.PlayNormalHit(
                        hit.transform.position);
                    hitCount++;
                }
            }
            // ② 敵弾を消す
            else
            {
                WeaponProjectile proj =
                    hit.GetComponent<WeaponProjectile>();
                if (proj != null && proj.isEnemyProjectile)
                {
                    HitEffectManager.PlayNormalHit(
                        hit.transform.position);
                    Destroy(hit.gameObject);
                    hitCount++;
                }
            }
        }

        Debug.Log($"⚔️ 居合斬り：{hitCount}体/弾にヒット！");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 扇形の「正面方向」を決める
    // → 一番近い敵の方向を正面にする
    // 敵がいない場合はプレイヤーの上方向（画面上）を使う
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    Vector2 GetFacingDirection()
    {
        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        GameObject nearest  = null;
        float      minDist  = float.MaxValue;

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue;
            float dist = Vector2.Distance(
                transform.position, enemy.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = enemy;
            }
        }

        if (nearest != null)
        {
            // 一番近い敵の方向を正面にする
            return (nearest.transform.position
                    - transform.position).normalized;
        }

        // 敵がいない場合は上方向（画面の上）を向く
        return Vector2.up;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 指定した位置が扇形の中にあるかチェックする
    //
    // 仕組み：
    // ① 自分から対象への方向ベクトルを計算する
    // ② 正面方向との「角度の差」を計算する
    // ③ 角度の差が slashAngle/2 以内なら「扇形の中」
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    bool IsInFanShape(Vector3 targetPos, Vector2 facingDir)
    {
        // 自分から対象への方向を計算する
        Vector2 toTarget =
            (targetPos - transform.position).normalized;

        // 正面方向と対象方向の角度の差を計算する
        // Vector2.Angle は 0〜180度の値を返す
        float angle = Vector2.Angle(facingDir, toTarget);

        // 角度の差が 扇形の半分（slashAngle/2）以内なら範囲内
        return angle <= slashAngle / 2f;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 予兆のフラッシュ
    // 攻撃目標位置（pos）で、横長の閃光テクスチャを進行方向へ向けて一瞬光らせる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void PlaySlashFlash(Vector2 direction, Vector3 pos)
    {
        if (flashSprite == null) return;

        // ★ -90度の補正について：MagicCircleEffectManager経由で表示する
        //   横長テクスチャは、テクスチャの上方向（ローカルY軸）が
        //   進行方向に対応する向きでインポートされているため、
        //   atan2の角度からさらに90度引いて補正する
        //   （Laser・SpiralLanceの魔法陣と同じ補正）
        float rotateAngle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        MagicCircleEffectManager.Spawn(
            flashSprite,
            pos,
            new Vector2(flashSize, flashSize * flashSquish),
            rotateAngle: rotateAngle,
            rotateSpeed: 0f,
            color: flashColor,
            growDuration: 0.04f,
            holdDuration: 0.03f,
            fadeOutDuration: 0.18f,
            sortingOrder: 9);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 衝撃波リング：プレイヤーの位置から円形に広がる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void PlayShockwaveRing()
    {
        if (shockwaveRingSprite == null) return;

        GameObject obj = new GameObject("IaidoShockwave_Auto");
        obj.transform.position = transform.position;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = shockwaveRingSprite;
        sr.color = shockwaveColor;

        Shader shader = Shader.Find("Particles/Additive");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material mat = new Material(shader);
        mat.mainTexture = shockwaveRingSprite.texture;
        sr.material = mat;

        sr.sortingLayerName = "Effect";
        sr.sortingOrder = 7;

        StartCoroutine(AnimateShockwaveRing(obj.transform, sr));
    }

    IEnumerator AnimateShockwaveRing(Transform t, SpriteRenderer sr)
    {
        // ★ localScaleは元画像サイズに対する倍率なので、
        //   欲しい直径（slashRadius*2）をスプライトの実寸で割って補正する
        Vector2 nativeSize = sr.sprite.bounds.size;
        float targetDiameter = slashRadius * 2f * shockwaveSizeMultiplier;
        float endScale = targetDiameter /
            Mathf.Max(0.0001f, Mathf.Max(nativeSize.x, nativeSize.y));
        float startScale = endScale * 0.05f;

        Color startColor = sr.color;
        float elapsed = 0f;

        while (elapsed < shockwaveDuration)
        {
            elapsed += Time.deltaTime;
            float ratio = Mathf.Clamp01(elapsed / shockwaveDuration);

            float scale = Mathf.Lerp(startScale, endScale, ratio);
            t.localScale = new Vector3(scale, scale, 1f);

            float alpha = Mathf.Lerp(startColor.a, 0f, ratio);
            sr.color = new Color(
                startColor.r, startColor.g, startColor.b, alpha);

            yield return null;
        }

        Destroy(t.gameObject);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 斬撃エフェクト：攻撃範囲（扇形）の中に、進行方向へ向けて表示する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void PlaySlashArc(Vector2 direction)
    {
        if (slashArcSprite == null) return;

        // ★ 向き補正（+90度）。以前の-90度からさらに180度回した値
        float rotateAngle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f;

        // 扇形の中ほど（半径の半分あたり）に表示する
        Vector3 pos = transform.position +
            (Vector3)(direction.normalized * slashRadius * 0.5f);

        float length = slashRadius * slashArcLengthMultiplier;

        MagicCircleEffectManager.Spawn(
            slashArcSprite,
            pos,
            new Vector2(length, length * slashArcSquish),
            rotateAngle: rotateAngle,
            rotateSpeed: 0f,
            color: slashArcColor,
            growDuration: 0.05f,
            holdDuration: 0.05f,
            fadeOutDuration: 0.2f,
            sortingOrder: 9);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 扇形エフェクトをコードで描画する
    // LineRenderer を使って扇形の輪郭を線で表示する。
    // ★ 0度から全開まで一気に振り抜き、その後フェードアウトさせることで
    //   「一瞬で斬った残像」らしい動きにする
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator ShowSlashEffect()
    {
        Vector2 facingDir = GetFacingDirection();
        float centerAngleRad =
            Mathf.Atan2(facingDir.y, facingDir.x);
        Vector3 origin = transform.position;
        float halfAngle = slashAngle / 2f;
        int segments = 20; // 分割数（多いほど滑らかな扇形になる）

        // エフェクト用のGameObjectを作る
        GameObject effectObj =
            new GameObject("IaidoSlashEffect");

        LineRenderer lr =
            effectObj.AddComponent<LineRenderer>();

        lr.material = new Material(
            Shader.Find("Hidden/Internal-Colored"));
        lr.useWorldSpace  = true;
        lr.startWidth     = 0.12f;
        lr.endWidth       = 0.06f;
        lr.sortingLayerName = "Effect";
        lr.sortingOrder   = 10;
        lr.positionCount  = segments + 3;

        // ★ ①振り抜き：0度から全開のslashAngleまで一気に広がる
        float sweepTimer = 0f;
        while (sweepTimer < sweepDuration)
        {
            sweepTimer += Time.deltaTime;
            float sweepRatio =
                Mathf.Clamp01(sweepTimer / Mathf.Max(0.001f, sweepDuration));
            DrawFan(lr, origin, centerAngleRad,
                halfAngle * sweepRatio, segments, slashColor);
            yield return null;
        }

        // 振り抜き切った状態を描いておく
        DrawFan(lr, origin, centerAngleRad, halfAngle, segments, slashColor);

        // ★ ②残像：残りの時間でゆっくりフェードアウト
        float fadeDuration =
            Mathf.Max(0.05f, effectDuration - sweepDuration);
        float fadeTimer = 0f;

        while (fadeTimer < fadeDuration)
        {
            fadeTimer += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, fadeTimer / fadeDuration);
            lr.startColor = new Color(
                slashColor.r, slashColor.g, slashColor.b, alpha);
            lr.endColor = new Color(
                slashColor.r, slashColor.g, slashColor.b, 0f);
            yield return null;
        }

        Destroy(effectObj);
    }

    // 扇形の輪郭をLineRendererに描き込むヘルパー
    // origin：中心点／centerAngleRad：正面方向／halfAngle：扇の半分の角度
    void DrawFan(
        LineRenderer lr, Vector3 origin, float centerAngleRad,
        float halfAngle, int segments, Color color)
    {
        lr.startColor = color;
        lr.endColor = new Color(color.r, color.g, color.b, 0f);

        // ① 始点：中心（プレイヤーの位置）
        lr.SetPosition(0, origin);

        // ② 弧の部分を描く
        for (int i = 0; i <= segments; i++)
        {
            float t   = (float)i / segments; // 0.0〜1.0
            float deg = Mathf.Lerp(-halfAngle, halfAngle, t);
            float rad = centerAngleRad + deg * Mathf.Deg2Rad;

            Vector3 point = origin + new Vector3(
                Mathf.Cos(rad) * slashRadius,
                Mathf.Sin(rad) * slashRadius,
                0f);

            lr.SetPosition(i + 1, point);
        }

        // ③ 終点：中心に戻る（扇形を閉じる）
        lr.SetPosition(segments + 2, origin);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // AutoSkillBaseの通知メッセージ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    protected override string GetNotifyMessage()
        => $"⚔️ 居合斬り！（Lv{currentLevel}）";

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // Scene画面（開発中）でデバッグ用の円を表示する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnDrawGizmosSelected()
    {
        // 感知範囲（青い円）
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // 攻撃範囲（赤い円）
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, slashRadius);
    }
}