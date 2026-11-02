using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵が狙う相手（2026-10-26）
//   近くにプレイヤーの分身（化かし）か、呼び出した動物（獣の呼び声）がいれば、プレイヤーより先にそちらを狙う。
//   向かう（EnemyController）・撃つ（EnemyWeapon）・斬る（EnemyMeleeWeapon）・ひっかく（EnemyNaturalAttack）で同じ決まり。
//   分身は攻撃を受けると消える（Lv5 は爆ぜる）。動物は HP が減る。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyTargets
{
    // 狙う相手：分身 → 動物 → プレイヤー
    public static Transform For(Vector3 pos, Transform player, float allyRadius = AllyBeast.AggroRadius)
    {
        Transform decoy = SkillDecoy.NearestFor(pos, forEnemySide: true);
        if (decoy != null) return decoy;
        Transform ghost = MirrorGhost.NearestFor(pos, forEnemySide: true);   // ★ 2026-11-02 4章 写し身の突撃（おとり）
        if (ghost != null) return ghost;
        return AllyBeast.TargetFor(pos, player, allyRadius);
    }

    // プレイヤーではない相手（分身・動物）か
    public static bool IsStandIn(Transform t) =>
        t != null && (t.GetComponent<SkillDecoy>() != null || t.GetComponent<AllyBeast>() != null || t.GetComponent<MirrorGhost>() != null);

    // まだいるか（消えた分身・倒れた動物は false）
    public static bool Alive(Transform t)
    {
        if (t == null) return false;
        AllyBeast b = t.GetComponent<AllyBeast>();
        if (b != null) return b.Alive;
        SkillDecoy d = t.GetComponent<SkillDecoy>();
        if (d != null) return d.Alive;
        return true;
    }

    // 分身・動物に攻撃を当てる。当てたら true（プレイヤーなら false を返し、呼び出し側がいつもどおり当てる）
    public static bool HitStandIn(Transform t, float damage)
    {
        if (t == null) return false;
        AllyBeast b = t.GetComponent<AllyBeast>();
        if (b != null) { b.TakeDamage(damage); return true; }
        SkillDecoy d = t.GetComponent<SkillDecoy>();
        if (d != null) { d.Absorb(); return true; }
        return false;
    }
}
