using System.Collections.Generic;
using UnityEngine;

// ★ 7章のスキルが場にかける効き目（2026-11-02）
//   ・擬態：その敵はしばらく狙われない（WeaponBase.FindNearestEnemy が読む）
//   ・対等の卓（リーダーが置いた）：プレイヤーの武器は2本だけ攻撃できる（WeaponBase.SuppressTargeting）
//   ・対等の卓（プレイヤーが置いた）：卓の中の敵は1体ずつしか攻撃できない（EnemyWeapon・EnemyMeleeWeapon が読む）
public static class Chapter7Field
{
    static readonly Dictionary<Transform, float> hidden = new Dictionary<Transform, float>();

    public static void Hide(Component c, float seconds) { if (c != null) hidden[c.transform] = Time.time + seconds; }
    public static bool IsHidden(Component c) => c != null && hidden.TryGetValue(c.transform, out float t) && Time.time < t;

    // プレイヤーの武器：リーダーの卓の中では、最初の allowed 本だけ攻撃できる
    public const int TableWeapons = 2;
    public static bool WeaponAllowed(WeaponBase w)
    {
        if (FieldZone.all.Count == 0 || w == null) return true;
        FieldZone z = FieldZone.TableAt(w.transform.position, true);
        if (z == null) return true;
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) return true;
        int n = 0;
        foreach (WeaponBase o in slots.ActiveWeapons)
        {
            if (o == null || !o.gameObject.activeInHierarchy) continue;
            if (o == w) return n < TableWeapons;
            n++;
        }
        return true;
    }

    // 敵：プレイヤーの卓の中では、プレイヤーにいちばん近い1体だけ攻撃できる
    public static bool EnemyMayAttack(EnemyController e)
    {
        if (FieldZone.all.Count == 0 || e == null) return true;
        FieldZone z = FieldZone.TableAt(e.transform.position, false);
        if (z == null) return true;
        Vector3 center = PlayerController.Current != null ? PlayerController.Current.transform.position : z.transform.position;
        EnemyController best = null; float bd = float.MaxValue;
        foreach (EnemyController o in EnemyController.Active)
        {
            if (o == null || o.IsDeadNow || !z.Contains(o.transform.position)) continue;
            float d = Vector2.Distance(center, o.transform.position);
            if (d < bd) { bd = d; best = o; }
        }
        return best == e;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { hidden.Clear(); FieldZone.all.Clear(); }
}
