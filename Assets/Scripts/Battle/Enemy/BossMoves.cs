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
            case "村長":   // 1章 村長の家の前のボス：中距離を保って横に歩き、切り込みと居合をくり返す（近接の木剣）
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Swordsman;
                b.holdRange = 2.4f; b.holdSlack = 0.4f; b.strafeSpeed = 0.7f; b.strafeFlip = new Vector2(1.5f, 2.8f);   // 2.0〜2.8（周回する武器のすぐ外）
                b.lungeInterval = 3.2f; b.lungeWindup = 0.3f; b.lungeSpeedMul = 3.5f; b.lungeMaxSeconds = 1.2f; b.lungeDamageRate = 1f;   // 3秒ちょっとごとに切り込む（HP半分で約2.2秒）
                b.retreatSpeedMul = 2.4f;
                b.iaiEvery = 2; b.iaiWindup = 0.9f; b.iaiSpeedMul = 5.5f; b.iaiDamageRate = 2f;
                b.phase2Hp = 0.5f; b.phase2IntervalRate = 0.7f; b.phase2StrafeRate = 1.3f; b.phase2FireRate = 1f;
                b.phase2Text = "村長が剣を構え直した";
                e.bossMove = b;
                break;
            }
            case "魔族の動物使い":   // 1章 獣のねぐらのボス：間合いを保って手引書で撃ち、スキル（笛・羽隠れ）を使った瞬間にさっと後退して取り直す
            {
                BossMovement b = e.gameObject.AddComponent<BossMovement>();
                b.pattern = BossMovement.Pattern.Tamer;
                b.holdRange = 3.4f; b.holdSlack = 0.4f; b.strafeSpeed = 0.6f; b.strafeFlip = new Vector2(2f, 3.5f);   // 手引書の射程 4.5 の内側（3.0〜3.8）
                b.lungeInterval = 0f;   // 踏み込まない
                b.backstepOnSkill = true; b.skillBackstep = 1.2f; b.skillBackstepSpeedMul = 3.5f;   // 控えめに下がる
                b.phase2Hp = 0f;        // HP半分の変化は、半魔の目覚め（スキル）が担う
                b.phase2Text = "";
                e.bossMove = b;
                break;
            }
        }
    }
}
