using UnityEngine;

// ★ 2026-11-16 3章 §0：今の一撃が「誰の・どの武器の・近接か弾か」を、受ける側（TakeDamage）へ伝える。
//   武器の当たりの呼び出しを Push と Pop で挟む。挟んでいない呼び出し（スキル・場の効果など）は Kind.Other。
//   使う所：鉄壁（近接だけ受け止める）・岩の鱗（弾だけ減らす）・焼き入れ（武器の当たりを数える／敵版：守りを通す）
public static class HitContext
{
    public enum Kind { Other, Melee, Projectile }

    public static Kind kind { get; private set; }
    public static Component attacker { get; private set; }   // 敵：EnemyController／プレイヤー：PlayerController（分からなければ null）
    public static WeaponBase weapon { get; private set; }    // プレイヤーの武器（敵の武器・分からない時は null）

    public static bool IsWeaponHit => kind != Kind.Other;

    // ★ 守りを通す（焼き入れの敵版）：攻める側に印が付いている間、その武器の攻撃はプレイヤーの軽減・シールド・鉄壁の構えを無視する
    public static bool PiercesGuards => IsWeaponHit && attacker != null && SkillStatus.GuardPiercing(attacker);

    public struct Saved { public Kind kind; public Component attacker; public WeaponBase weapon; }

    public static Saved Push(Kind k, Component by, WeaponBase w = null)
    {
        Saved s = new Saved { kind = kind, attacker = attacker, weapon = weapon };
        kind = k; attacker = by; weapon = w;
        return s;
    }

    public static void Pop(Saved s)
    {
        kind = s.kind; attacker = s.attacker; weapon = s.weapon;
    }
}
