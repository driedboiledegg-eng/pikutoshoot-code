using UnityEngine;
using System.Collections.Generic;

// ★ スキルを「誰が使ったか」（2026-10-21：プレイヤーと敵のスキルを一つの仕組みにまとめた）
//   スキル（SkillBase を継承したもの）は、プレイヤーにも敵にも同じ Prefab を使う。
//   違いはこの「使い手」だけで、位置・攻撃力・回復・守り・狙う相手をここから受け取る。
public interface ISkillCaster
{
    bool IsAlive { get; }
    bool IsEnemySide { get; }          // 敵が使ったか（相手と味方が入れ替わる）
    Transform Transform { get; }
    Vector3 Position { get; }
    float AttackPower { get; }         // ダメージ計算の「攻撃力」
    float MaxHP { get; }
    float HPRatio { get; }
    bool ConsumeMP(int amount);        // 敵はMPを使わない（いつも true）
    void Heal(float amount);
    void SetGuard(bool on);            // バリア：プレイヤーは無敵、敵はシールド
    void BoostAttackSpeed(float speedMultiplier, float duration, MonoBehaviour runner);
}

// プレイヤーが使う
public class PlayerSkillCaster : ISkillCaster
{
    readonly PlayerController p;
    public PlayerSkillCaster(PlayerController player) { p = player; }

    public PlayerController Player => p;
    public bool IsAlive => p != null;
    public bool IsEnemySide => false;
    public Transform Transform => p != null ? p.transform : null;
    public Vector3 Position => p != null ? p.transform.position : Vector3.zero;
    public float MaxHP => p != null ? p.MaxHP : 100f;
    public float HPRatio => p != null ? p.HPRatio : 1f;

    // 持っている武器の攻撃力の平均（以前と同じ）
    public float AttackPower
    {
        get
        {
            WeaponBase[] weapons = Object.FindObjectsOfType<WeaponBase>();
            if (weapons == null || weapons.Length == 0) return 0f;
            float total = 0f;
            foreach (WeaponBase w in weapons) total += w.attackPower;
            return total / weapons.Length;
        }
    }

    public bool ConsumeMP(int amount) => amount <= 0 || (p != null && p.ConsumeMP(amount));
    public void Heal(float amount) { if (p != null) p.Heal(amount); }
    public void SetGuard(bool on) { if (p != null) p.SetInvincible(on); }

    // 全武器の溜め時間を縮める（以前の攻撃速度アップと同じ）
    public void BoostAttackSpeed(float speedMultiplier, float duration, MonoBehaviour runner)
    {
        runner.StartCoroutine(Boost(speedMultiplier, duration));
    }

    System.Collections.IEnumerator Boost(float m, float duration)
    {
        WeaponBase[] weapons = Object.FindObjectsOfType<WeaponBase>();
        float[] original = new float[weapons.Length];
        for (int i = 0; i < weapons.Length; i++)
        {
            original[i] = weapons[i].chargingDuration;
            weapons[i].chargingDuration *= m;
        }
        yield return new WaitForSeconds(duration);
        for (int i = 0; i < weapons.Length; i++)
            if (weapons[i] != null) weapons[i].chargingDuration = original[i];
    }
}

// 敵が使う
public class EnemySkillCaster : ISkillCaster
{
    readonly EnemyController e;
    public EnemySkillCaster(EnemyController enemy) { e = enemy; }

    public EnemyController Enemy => e;
    public bool IsAlive => e != null;
    public bool IsEnemySide => true;
    public Transform Transform => e != null ? e.transform : null;
    public Vector3 Position => e != null ? e.transform.position : Vector3.zero;
    public float AttackPower => e != null ? e.BasePower : 0f;
    public float MaxHP => e != null ? e.maxHP : 100f;
    public float HPRatio => e != null ? e.HPRatio : 1f;

    public bool ConsumeMP(int amount) => true;
    public void Heal(float amount) { if (e != null) e.HealHP(amount); }
    public void SetGuard(bool on) { if (e != null) e.SetShield(on); }

    // 敵には武器の溜め時間が無いので、速さと攻撃力を上げる（溜め時間が半分＝2倍）
    public void BoostAttackSpeed(float speedMultiplier, float duration, MonoBehaviour runner)
    {
        if (e == null) return;
        float m = 1f / Mathf.Max(0.1f, speedMultiplier);
        e.StartCoroutine(e.ApplyBuff(Mathf.Min(m, 2f), duration));
    }
}

// ★ 相手・味方の見分け（使い手が敵なら入れ替わる）
public static class SkillTargeting
{
    // 当たったものが、使い手から見た「相手」か
    public static bool IsOpponent(ISkillCaster caster, Collider2D hit)
    {
        if (hit == null) return false;
        return caster != null && caster.IsEnemySide ? IsPlayer(hit) : hit.CompareTag("Enemy");
    }

    static bool IsPlayer(Collider2D hit) =>
        hit.CompareTag("Player") || hit.GetComponentInParent<PlayerController>() != null;

    // 相手にダメージを与える（与えられたら true）
    public static bool DamageOpponent(ISkillCaster caster, Collider2D hit, float damage)
    {
        if (!IsOpponent(caster, hit)) return false;
        if (caster != null && caster.IsEnemySide)
        {
            PlayerController p = hit.GetComponentInParent<PlayerController>();
            if (p == null) return false;
            p.TakeDamage(damage);
            return true;
        }
        EnemyController enemy = hit.GetComponent<EnemyController>();
        if (enemy == null) return false;
        enemy.TakeDamage(damage);
        return true;
    }

    // 相手の弾か（居合斬りで斬り落とすなど）
    public static bool IsOpponentProjectile(ISkillCaster caster, Collider2D hit)
    {
        if (hit == null) return false;
        WeaponProjectile proj = hit.GetComponent<WeaponProjectile>();
        if (proj == null) return false;
        return caster != null && caster.IsEnemySide ? !proj.isEnemyProjectile : proj.isEnemyProjectile;
    }

    // いちばん近い相手（いなければ null）
    public static Transform NearestOpponent(ISkillCaster caster, Vector3 from, float maxRange = float.MaxValue)
    {
        if (caster != null && caster.IsEnemySide)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return null;
            return Vector2.Distance(from, p.transform.position) <= maxRange ? p.transform : null;
        }

        Transform nearest = null;
        float best = maxRange;
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            float d = Vector2.Distance(from, enemy.transform.position);
            if (d < best) { best = d; nearest = enemy.transform; }
        }
        return nearest;
    }

    // 回復・守りなどを受ける味方。プレイヤーは自分だけ。
    // 敵は「誰に使うか」（EnemySkillSlot.targetType）で変わる
    public static List<ISkillCaster> Supported(ISkillCaster caster, SkillTargetType target, float radius)
    {
        List<ISkillCaster> result = new List<ISkillCaster>();
        if (caster == null || !caster.IsAlive) return result;

        if (!(caster is EnemySkillCaster ec) || target == SkillTargetType.Self || target == SkillTargetType.PlayerPosition)
        {
            result.Add(caster);
            return result;
        }

        switch (target)
        {
            case SkillTargetType.AllAllies:
                foreach (EnemyController e in Object.FindObjectsOfType<EnemyController>())
                    result.Add(new EnemySkillCaster(e));
                break;
            case SkillTargetType.NearestAlly:
                EnemyController nearest = null;
                float best = float.MaxValue;
                foreach (EnemyController e in Object.FindObjectsOfType<EnemyController>())
                {
                    if (e == ec.Enemy) continue;
                    float d = Vector2.Distance(caster.Position, e.transform.position);
                    if (d < best) { best = d; nearest = e; }
                }
                result.Add(nearest != null ? new EnemySkillCaster(nearest) : caster);
                break;
            case SkillTargetType.SmallArea:
            case SkillTargetType.LargeArea:
                float r = target == SkillTargetType.LargeArea ? radius * 3f : radius;
                foreach (Collider2D hit in Physics2D.OverlapCircleAll(caster.Position, r))
                {
                    EnemyController e = hit.GetComponent<EnemyController>();
                    if (e != null) result.Add(new EnemySkillCaster(e));
                }
                if (result.Count == 0) result.Add(caster);
                break;
        }
        return result;
    }
}
