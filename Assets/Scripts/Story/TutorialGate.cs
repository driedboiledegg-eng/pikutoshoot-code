using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアルで、操作を説明の後まで使えなくする・案内中はほかの操作を止める（2026-10-28）
//   ・長押し：説明が出るまで使えない。近接（引き寄せ・押し出し）と遠距離（溜め撃ち）は別々に解放する
//     → WeaponBase.IsHoldInput が見る
//   ・タップの案内中（Guide）：案内している物（UI の札・敵）だけ押せる。長押しもできない
//     → スキルの札（SkillButtonUI）・自動スキルの印（AutoSkillBadge）・自動／倍速（BattleControls）・敵のタップ（EnemyTapDetail）が見る
//   使う側：Chapter0Tutorial。チュートリアルが終わる（消える）時に ResetAll で全部戻す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class TutorialGate
{
    // 長押し：まだ説明していない
    public static bool MeleeHoldLocked;
    public static bool RangedHoldLocked;

    // ★ 2026-11-16 スキル自動モードを待たせる（0 章②：回復と幻猪の突進の案内が済むまで。自動で使われると案内が出せない）
    //   → BattleControls が見る
    public static bool AutoSkillsHeld;

    // ★ 2026-11-18 遠距離武器の普通の攻撃を止める（0 章③：溜め撃ちの案内の間。溜め撃ちだけ撃てる）
    //   → WeaponBase.UpdateReady が見る
    public static bool RangedNormalLocked;

    // タップの案内中
    public static bool Guiding { get; private set; }
    static Transform targetUI;
    static EnemyController targetEnemy;

    // 案内を始める（ui：押してほしい UI、enemy：タップしてほしい敵。どちらも無い＝何もない所のタップだけ）
    public static void Guide(Component ui = null, EnemyController enemy = null)
    {
        Guiding = true;
        targetUI = ui != null ? ui.transform : null;
        targetEnemy = enemy;
    }

    public static void EndGuide()
    {
        Guiding = false;
        targetUI = null;
        targetEnemy = null;
    }

    public static void ResetAll()
    {
        MeleeHoldLocked = RangedHoldLocked = false;
        AutoSkillsHeld = false;
        RangedNormalLocked = false;
        EndGuide();
    }

    // この武器で長押しを使えるか
    public static bool HoldAllowed(bool melee)
        => !Guiding && !(melee ? MeleeHoldLocked : RangedHoldLocked);

    // この UI を押せるか（案内中は、案内している物とその中だけ）
    public static bool AllowsUI(Transform t)
        => !Guiding || (t != null && targetUI != null && (t == targetUI || t.IsChildOf(targetUI)));

    // この敵の詳細を開けるか（案内中は、案内している敵だけ）
    public static bool AllowsEnemy(EnemyController e)
        => !Guiding || (e != null && e == targetEnemy);
}
