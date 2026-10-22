using UnityEngine;

// ★ 自動で発動するスキル（ボタンを作らない）
//   2026-10-21：SkillBase の一種にした。条件（CheckCondition）を満たしたら、クールタイムが空き次第自分で使う。
//   敵が使う時は自分では発動せず、EnemySkillController が決めたタイミングで使う
public abstract class AutoSkillBase : SkillBase
{
    public override bool IsAuto => true;

    // 通知メッセージ（子クラスで上書き可能。今は使っていない）
    protected virtual string GetNotifyMessage()
        => skillName + " 発動！";

    // ダメージ計算（以前の名前のまま残す）
    protected float CalculateDamageFromLevel(SkillLevelData lvData)
        => CalculateDamage(lvData);
}
