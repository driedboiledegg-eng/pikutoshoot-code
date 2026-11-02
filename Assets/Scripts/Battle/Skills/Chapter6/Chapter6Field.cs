using UnityEngine;

// ★ 6章のスキルが場にかける効き目と、ゴールドの出し入れ（2026-11-02）
//   ・一攫千金：倒した敵のゴールドが増える（EnemyController.Die が ScaleGold を通す）
//   ・正義の執行：HPが半分以下の敵へのダメージ×2（EnemyController.TakeDamage が読む）。敵が使うとプレイヤーが半分以下で受けるダメージ×2
//   ・実力の証明など：敵が倒れた時の知らせ（NotifyEnemyDied）
public static class Chapter6Field
{
    static float goldMulUntil, goldMul = 1f;
    static float playerExecUntil, enemyExecUntil;

    public static event System.Action<EnemyController> EnemyDied;
    public static void NotifyEnemyDied(EnemyController e) => EnemyDied?.Invoke(e);

    public static void GoldBoost(float multiplier, float seconds) { goldMul = multiplier; goldMulUntil = Time.time + seconds; }
    public static int ScaleGold(int gold) => Time.time < goldMulUntil ? Mathf.RoundToInt(gold * goldMul) : gold;

    public static void Execution(bool enemySide, float seconds)
    {
        if (enemySide) enemyExecUntil = Time.time + seconds; else playerExecUntil = Time.time + seconds;
    }
    public static bool PlayerExecution => Time.time < playerExecUntil;
    public static bool EnemyExecution => Time.time < enemyExecUntil;

    // ゴールドを払う（足りなければ false）
    public static int Gold => GameManager.Instance != null ? GameManager.Instance.gold : 0;
    public static bool TrySpend(int amount)
    {
        if (GameManager.Instance == null || GameManager.Instance.gold < amount) return false;
        GameManager.Instance.gold -= amount;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { goldMulUntil = playerExecUntil = enemyExecUntil = 0f; goldMul = 1f; EnemyDied = null; }
}
