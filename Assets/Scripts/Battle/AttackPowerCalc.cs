using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 攻撃力と理論火力（2026-10-25）
//   攻撃力 ＝（本体の基礎攻撃力 ＋ アクセサリの攻撃力 ＋ 装備している武器の基礎攻撃力の合計）× 章をクリアするごとの強化（2026-10-31）
//   理論火力（武器1本の1回のダメージ）＝ 攻撃力 × その武器の攻撃参照率（敵の防御・クリティカル・スキルの強化は入れない）
//   戦闘中は PlayerController.TotalAttackPower が同じ計算をする。ここは装備・強化の画面用（持ち物から数える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class AttackPowerCalc
{
    // item をレベル level で数えた攻撃力。item を装備していなければ、装備した時の値（足して数える）
    // ★ 2026-12-08 武器の枠が埋まっていれば、外れる武器（SwapOut）の代わりに入れた時の値。枠の並びは持ち物の順（ApplyEquipmentToSlots と同じ）
    public static float Total(InventoryItem item = null, int level = -1)
    {
        float total = PlayerController.LastBasePower;
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return (total + WeaponBasePower(item, level)) * ChapterClearBonus.AttackMultiplier;

        int ai = 0;
        foreach (AccessoryInventoryItem a in inv.AccessoryInventory)
        {
            if (a == null || !a.isEquipped || a.accessoryData == null) continue;
            AccessoryLevelData lv = a.accessoryData.GetLevelData(a.level);
            if (lv != null) total += lv.attackBonus * SlotLevels.Mul(SlotLevels.Kind.Accessory, ai);   // ★ 2026-11-09 枠のレベル
            ai++;
        }

        bool counted = false;
        int wi = 0;
        InventoryItem off = SwapOut(item);
        foreach (InventoryItem w in inv.WeaponInventory)
        {
            if (w == null || w.weaponData == null) continue;
            if (w != item && (!w.isEquipped || w == off)) continue;
            float mul = SlotLevels.Mul(SlotLevels.Kind.Weapon, wi);   // ★ 2026-11-09 枠のレベル
            wi++;
            if (w == item) { total += WeaponBasePower(item, level) * mul; counted = true; continue; }
            WeaponLevelData lv = w.weaponData.GetLevelData(w.level);
            if (lv != null) total += lv.attackPower * mul;
        }
        if (!counted) total += WeaponBasePower(item, level) * SlotLevels.Mul(SlotLevels.Kind.Weapon, wi);   // 持ち物に無い物（店など）は次の枠に入れて数える
        return total * ChapterClearBonus.AttackMultiplier;   // ★ 章をクリアするごとの強化
    }

    // ★ 2026-11-25 ホームの「攻撃力 +n%」：章クリアと枠のレベルによる上乗せの合計（上乗せが無い時の攻撃力に対する割合）
    public static float BonusRate()
    {
        float raw = PlayerController.LastBasePower;
        InventoryManager inv = InventoryManager.Instance;
        if (inv != null)
        {
            foreach (AccessoryInventoryItem a in inv.AccessoryInventory)
            {
                if (a == null || !a.isEquipped || a.accessoryData == null) continue;
                AccessoryLevelData lv = a.accessoryData.GetLevelData(a.level);
                if (lv != null) raw += lv.attackBonus;
            }
            foreach (InventoryItem w in inv.WeaponInventory)
            {
                if (w == null || !w.isEquipped || w.weaponData == null) continue;
                WeaponLevelData lv = w.weaponData.GetLevelData(w.level);
                if (lv != null) raw += lv.attackPower;
            }
        }
        return raw > 0f ? Mathf.Max(0f, Total() / raw - 1f) : ChapterClearBonus.AttackMultiplier - 1f;
    }

    public static bool IsEquipped(InventoryItem item) => item != null && item.isEquipped;

    // ★ 2026-12-08 付けていない武器 item を付けた時に外れる武器。武器の枠に空きがあれば null（足して数える）
    //   装備の画面で基準（金の枠）が武器ならそれ（押すとその武器と入れ替わる）。ほかの画面では、同じ役（攻め／守り）で付けている一番弱い物
    //   （同じ役が無ければ攻めの一番弱い物）
    public static InventoryItem SwapOut(InventoryItem item)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (item == null || item.isEquipped || item.weaponData == null || inv == null) return null;
        int n = 0;
        foreach (InventoryItem w in inv.WeaponInventory) if (w != null && w.isEquipped && w.weaponData != null) n++;
        if (n == 0 || n < GameManager.WeaponEquipSlots) return null;
        BuildScreen bs = BuildScreen.Current;
        InventoryItem b = bs != null ? bs.SwapBase : null;
        if (b != null && b.isEquipped) return b;
        bool guard = item.weaponData.weaponType == WeaponType.Defense;
        return Weakest(inv, guard) ?? Weakest(inv, false) ?? Weakest(inv, true);
    }

    // 付けている役 guard の武器で一番弱い物（攻め＝火力、守り＝守り）
    static InventoryItem Weakest(InventoryManager inv, bool guard)
    {
        InventoryItem weakest = null; float low = float.MaxValue;
        foreach (InventoryItem w in inv.WeaponInventory)
        {
            if (w == null || !w.isEquipped || w.weaponData == null || (w.weaponData.weaponType == WeaponType.Defense) != guard) continue;
            WeaponLevelData lv = w.weaponData.GetLevelData(w.level);
            if (lv == null) continue;
            float v = guard ? lv.defensePower : Total(w) * lv.attackReferenceRate;   // w は付けているので、ここで外れる物は探さない
            if (v < low) { weakest = w; low = v; }
        }
        return weakest;
    }

    static float WeaponBasePower(InventoryItem item, int level)
    {
        if (item == null || item.weaponData == null) return 0f;
        WeaponLevelData lv = item.weaponData.GetLevelData(level > 0 ? level : item.level);
        return lv != null ? lv.attackPower : 0f;
    }
}
