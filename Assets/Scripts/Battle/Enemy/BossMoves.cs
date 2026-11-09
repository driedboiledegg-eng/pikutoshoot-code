using UnityEngine;

// ★ どの敵にどのボス固有の動き（BossMovement）を付けるか（2026-11-09）
//   Prefab を触らずに付けられるよう、敵の名前で決める（EnemyController.Start が呼ぶ）。
//   Prefab に BossMovement が付いていれば、Inspector の値をそのまま使う（ここでは上書きしない）。
//   値を変えたい時はここを直すか、Prefab に BossMovement を付けて Inspector で決める。
public static class BossMoves
{
    public static void Attach(EnemyController e)
    {
        if (e == null || e.isObjective) return;
        BossMovement existing = e.GetComponent<BossMovement>();
        if (existing != null) { e.bossMove = existing; return; }

        string n = e.gameObject.name.Replace("(Clone)", "").Trim();
        switch (n)
        {
            case "村の門番":   // 1章 村の大門のボス：槍の間合いを保って横に歩き、時々踏み込んで突く
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.GateGuard;
                b.holdRange = 4.2f; b.holdSlack = 0.6f; b.strafeSpeed = 0.9f;
                b.lungeInterval = 7f; b.lungeWindup = 0.55f; b.lungeSpeedMul = 3.2f; b.lungeReach = 1.35f; b.lungeDamageRate = 1.6f;
                b.retreatSpeedMul = 1.9f;
                b.phase2Hp = 0.5f; b.phase2IntervalRate = 0.65f; b.phase2FireRate = 0.7f; b.phase2StrafeRate = 1.4f;
                b.phase2Text = "門番が構えを変えた";
                e.bossMove = b;
                break;
            }
        }
    }
}
