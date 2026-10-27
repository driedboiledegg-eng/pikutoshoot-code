using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘の速さ（倍速モード。2026-10-26）
//   止めた・スローにした後に「元の速さ」へ戻す時は、1 ではなく GameSpeed.Normal に戻す。
//   戦闘中（PauseManager がいる間）だけ GameSettings.BattleSpeed、それ以外（ホームなど）は 1。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GameSpeed
{
    public static bool InBattle;

    public static float Normal => InBattle ? GameSettings.BattleSpeed : 1f;

    // 今、止まっていない・スローでもない時だけ、元の速さを掛け直す（ボタンで速さを変えた時）
    public static void Reapply()
    {
        if (SlowMotion.IsActive) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
        if (Mathf.Approximately(Time.timeScale, 0f)) return;
        Time.timeScale = Normal;
    }
}
