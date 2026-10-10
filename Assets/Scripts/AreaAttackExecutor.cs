using UnityEngine;
using System.Collections;

// 範囲攻撃を誰が使ったか
public enum AreaAttackCaster
{
    Player,
    Enemy
}

// 範囲攻撃の「発動処理」を共通化した静的クラス
// プレイヤー用武器・敵用スクリプトの両方から呼び出せる
public static class AreaAttackExecutor
{
    // MonoBehaviourではないのでコルーチンは
    // 呼び出し元のMonoBehaviourを借りて実行する
    public static void Execute(
        MonoBehaviour runner,
        Vector3 targetPosition,
        float radius,
        float warningDuration,
        float damage,
        float defenseBreakRate,
        AreaAttackCaster caster,
        GameObject warningPrefab,
        GameObject effectPrefab)
    {
        runner.StartCoroutine(
            ExecuteCoroutine(
                targetPosition, radius, warningDuration,
                damage, defenseBreakRate, caster,
                warningPrefab, effectPrefab));
    }

    private static IEnumerator ExecuteCoroutine(
        Vector3 targetPosition,
        float radius,
        float warningDuration,
        float damage,
        float defenseBreakRate,
        AreaAttackCaster caster,
        GameObject warningPrefab,
        GameObject effectPrefab)
    {
        // ① 予告エフェクトを表示
        GameObject warningObj = null;
        if (warningPrefab != null)
        {
            warningObj = Object.Instantiate(
                warningPrefab, targetPosition,
                Quaternion.identity);

            float scale = radius * 2f;
            warningObj.transform.localScale =
                new Vector3(scale, scale, 1f);
        }

        // ② 予告時間だけ待つ
        yield return new WaitForSeconds(warningDuration);

        if (warningObj != null)
            Object.Destroy(warningObj);

        // ③ 攻撃エフェクトを表示
        if (effectPrefab != null)
        {
            GameObject effect = Object.Instantiate(
                effectPrefab, targetPosition,
                Quaternion.identity);

            float scale = radius * 2f;
            effect.transform.localScale =
                new Vector3(scale, scale, 1f);

            Object.Destroy(effect, 0.5f);
        }

        // ④ ダメージ判定（攻撃者によって対象を変える）
        if (caster == AreaAttackCaster.Enemy)
        {
            DamagePlayerInRange(
                targetPosition, radius, damage);
        }
        else
        {
            DamageEnemiesInRange(
                targetPosition, radius,
                damage, defenseBreakRate);
        }
    }

    // 範囲内のプレイヤーにダメージを与える（敵が使った場合）
    private static void DamagePlayerInRange(
        Vector3 center, float radius, float damage)
    {
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null) return;

        float dist = Vector2.Distance(
            center, playerObj.transform.position);

        if (dist <= radius)
        {
            PlayerController pc =
                playerObj.GetComponent<PlayerController>();
            if (pc != null)
                pc.TakeDamage(damage);
        }
    }

    // 範囲内の敵全員にダメージを与える（プレイヤーが使った場合）
    private static void DamageEnemiesInRange(
        Vector3 center, float radius,
        float damage, float defenseBreakRate)
    {
        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag("Enemy");

        foreach (GameObject enemy in enemies)
        {
            float dist = Vector2.Distance(
                center, enemy.transform.position);

            if (dist <= radius)
            {
                EnemyController ec =
                    enemy.GetComponent<EnemyController>();
                if (ec != null)
                    ec.TakeDamage(damage, defenseBreakRate);
            }
        }
    }
}