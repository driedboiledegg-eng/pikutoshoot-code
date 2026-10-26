using UnityEngine;

// ★ 近接の攻撃を、近接の防御武器（盾など）で受け止める（2026-10-23。敵も味方も同じ決まり）
//   近接武器の一撃が当たる瞬間に、相手の近接の防御武器が動ける（待っている）なら、防御武器が受け止める。
//   打ち消す量は、飛んでくる攻撃を消す時と同じ：防御の一撃×5 が来たダメージ以上なら全部消す。足りなければ防御の一撃の分だけ減らす
public static class MeleeParry
{
    // 打ち消した後のダメージ
    // multiplier：防御武器ごとの防ぐ倍率（WeaponData.blockMultiplier。2026-10-26 以前はどれも 5）
    public static float Reduce(float incoming, float defensePower, float multiplier = 5f)
    {
        if (defensePower * multiplier >= incoming) return 0f;
        return Mathf.Max(0f, incoming - defensePower);
    }

    // 敵の近接の一撃 → プレイヤーの盾。戻り値：実際に受けるダメージ
    public static float DefendPlayer(Vector3 attackerPos, float damage)
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return damage;
        foreach (MeleeWeapon w in p.GetComponentsInChildren<MeleeWeapon>())
        {
            if (w == null || !w.CanParryMelee) continue;
            float left = Reduce(damage, w.ParryPower, w.BlockMultiplier);
            w.PlayParry(attackerPos);
            return left;
        }
        return damage;
    }

    // プレイヤーの近接の一撃 → 敵の盾。戻り値：実際に与えるダメージ
    public static float DefendEnemy(EnemyController enemy, Vector3 attackerPos, float damage)
    {
        if (enemy == null) return damage;
        foreach (EnemyMeleeWeapon w in enemy.GetComponentsInChildren<EnemyMeleeWeapon>())
            if (w != null && w.TryParryMelee(attackerPos, ref damage)) break;
        return damage;
    }
}
