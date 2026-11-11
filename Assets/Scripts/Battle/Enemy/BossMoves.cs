using UnityEngine;

// ★ どの敵にどのボス固有の動き（BossMovement）を付けるか（2026-11-09）
//   Prefab を触らずに付けられるよう、敵の名前で決める（EnemyController.Start が呼ぶ）。
//   Prefab に BossMovement が付いていれば、Inspector の値をそのまま使う（ここでは上書きしない）。
//   値を変えたい時はここを直すか、Prefab に BossMovement を付けて Inspector で決める。
public static class BossMoves
{
    public const float BossSize = 1.15f;   // ボスの大きさ（プレハブの大きさに掛ける）

    // ★ 2026-11-10 名前でボスの型が付く敵か（EnemyWeaponFit が、型の付く敵の動きを変えないために使う。Start より前でも分かる）
    public static bool HasPattern(EnemyController e)
    {
        if (e == null) return false;
        string n = e.gameObject.name.Replace("(Clone)", "").Trim();
        return n == "村の門番" || n == "村長" || n == "魔族の動物使い";
    }

    public static void Attach(EnemyController e)
    {
        if (e == null || e.isObjective) return;
        BossMovement existing = e.GetComponent<BossMovement>();
        if (existing != null) { e.bossMove = existing; return; }

        string n = e.gameObject.name.Replace("(Clone)", "").Trim();
        if (n == "村の門番" || n == "村長" || n == "魔族の動物使い") e.transform.localScale *= BossSize;   // 1章のボスは少し大きく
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
                b.phase2Aura = new Color(1f, 0.45f, 0.2f, 0.45f);   // 構えを変えた後は赤い光をまとう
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
                b.phase2Aura = new Color(0.6f, 0.8f, 1f, 0.45f);    // 構え直した後は青白い光をまとう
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
                e.bossMove = b;
                break;
            }
        }
    }
}
