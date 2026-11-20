using System.Collections.Generic;
using UnityEngine;

// ★ 装備を変える前と後の数字を比べる（2026-11-19）。ビルドの画面で付け外しした時に、変わった数字だけを札で出すために使う
//   数字の出し方は HomeKinds（装備の画面の上の数字と同じ入口）。火力・守りは装備中の武器の理論値の合計
public struct StatSnapshot
{
    public float hp, mp, attack, defense, crit, fire, guard;

    public struct Change
    {
        public string text;   // 「攻撃力 +12」
        public bool good;
    }

    public static StatSnapshot Take()
    {
        StatSnapshot s = new StatSnapshot
        {
            hp = HomeKinds.PlayerMaxHp(),
            mp = HomeKinds.PlayerMaxMp(),
            attack = HomeKinds.PlayerAttack(),
            defense = HomeKinds.PlayerDefense(),
            crit = HomeKinds.PlayerCrit() * 100f,
        };
        InventoryManager inv = InventoryManager.Instance;
        if (inv != null)
            foreach (InventoryItem w in inv.GetEquippedWeapons())
            {
                if (w == null || w.weaponData == null) continue;
                if (HomeKinds.IsGuard(w)) s.guard += HomeKinds.WeaponGuard(w);
                else s.fire += HomeKinds.WeaponFirePower(w);
            }
        return s;
    }

    // 変わった数字だけ（表示で同じになる物は出さない）
    public static List<Change> Diff(StatSnapshot a, StatSnapshot b)
    {
        List<Change> list = new List<Change>();
        Add(list, "火力", a.fire, b.fire, "");
        Add(list, "守り", a.guard, b.guard, "");
        Add(list, "攻撃力", a.attack, b.attack, "");
        Add(list, "防御", a.defense, b.defense, "");
        Add(list, "体力", a.hp, b.hp, "");
        Add(list, "魔力", a.mp, b.mp, "");
        Add(list, "会心", a.crit, b.crit, "%");
        return list;
    }

    static void Add(List<Change> list, string label, float a, float b, string unit)
    {
        int d = Mathf.RoundToInt(b) - Mathf.RoundToInt(a);
        if (d == 0) return;
        list.Add(new Change { text = $"{label} {(d > 0 ? "+" : "−")}{Mathf.Abs(d)}{unit}", good = d > 0 });
    }
}
