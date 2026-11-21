using UnityEngine;

// ★ 2026-11-16 3章 §0：今の一撃が「誰の・どの武器の・近接か弾か」を、受ける側（TakeDamage）へ伝える。
//   武器の当たりの呼び出しを Push と Pop で挟む。挟んでいない呼び出し（スキル・場の効果など）は Kind.Other。
//   使う所：鉄壁（近接だけ受け止める）・岩の鱗（弾だけ減らす）・焼き入れ（武器の当たりを数える／敵版：守りを通す）
// ★ 2026-11-21 効き目の見分け（docs/ADVICE_SESSION_FEEDBACK.md §9）：数字の色と光る元のために、
//   「スキルの当たりか（isSkill・skill）」「条件の合った刻印・紋の数（marks）」「追い打ちか（followUp）」も伝える。見た目だけに使う（性能は変えない）
public static class HitContext
{
    public enum Kind { Other, Melee, Projectile }

    public static Kind kind { get; private set; }
    public static Component attacker { get; private set; }   // 敵：EnemyController／プレイヤー：PlayerController（分からなければ null）
    public static WeaponBase weapon { get; private set; }    // プレイヤーの武器（敵の武器・分からない時は null）

    public static bool isSkill { get; private set; }         // スキルの当たり（SkillEffects.Damage を通った）
    public static SkillBase skill { get; private set; }      // どのスキルか（分からなければ null）
    public static int marks { get; private set; }            // この一撃に乗った「条件の合った刻印・紋」の数
    public static bool followUp { get; private set; }        // 効き目が生んだ追加の当たり（残響・報復）

    public static bool IsWeaponHit => kind != Kind.Other;

    // ★ 守りを通す（焼き入れの敵版）：攻める側に印が付いている間、その武器の攻撃はプレイヤーの軽減・シールド・鉄壁の構えを無視する
    public static bool PiercesGuards => IsWeaponHit && attacker != null && SkillStatus.GuardPiercing(attacker);

    public struct Saved
    {
        public Kind kind; public Component attacker; public WeaponBase weapon;
        public bool isSkill; public SkillBase skill; public int marks; public bool followUp;
    }

    static Saved Save() => new Saved
    {
        kind = kind, attacker = attacker, weapon = weapon,
        isSkill = isSkill, skill = skill, marks = marks, followUp = followUp,
    };

    // ★ 当てる直前に数えた「条件の合った刻印」の数（EngraveRuntime.HitMul が入れる。次の Push が受け取る）
    static int pendingMarks;
    public static void SetPendingMarks(int n) => pendingMarks = n;

    public static Saved Push(Kind k, Component by, WeaponBase w = null)
    {
        Saved s = Save();
        kind = k; attacker = by; weapon = w;
        isSkill = false; skill = null; followUp = false;
        marks = w != null ? pendingMarks + w.engraveAttackMarks : 0;
        pendingMarks = 0;
        return s;
    }

    // スキルの当たり。武器の当たりの中から呼ばれた時（武器の効果がスキルの入口を借りた時）は武器のままにする
    public static Saved PushSkill(SkillBase by, int skillMarks = 0, bool follow = false)
    {
        Saved s = Save();
        if (kind != Kind.Other) return s;
        isSkill = true; skill = by; marks = skillMarks; followUp = follow;
        return s;
    }

    // 刻印が生んだ追加の当たり（報復）
    public static Saved PushEngraveFollow()
    {
        Saved s = Save();
        kind = Kind.Other; attacker = null; weapon = null;
        isSkill = false; skill = null; marks = 1; followUp = true;
        return s;
    }

    public static void Pop(Saved s)
    {
        kind = s.kind; attacker = s.attacker; weapon = s.weapon;
        isSkill = s.isSkill; skill = s.skill; marks = s.marks; followUp = s.followUp;
    }
}
