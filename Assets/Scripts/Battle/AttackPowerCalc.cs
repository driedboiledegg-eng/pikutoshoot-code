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
        foreach (InventoryItem w in inv.WeaponInventory)
        {
            if (w == null || !w.isEquipped || w.weaponData == null) continue;
            float mul = SlotLevels.Mul(SlotLevels.Kind.Weapon, wi);   // ★ 2026-11-09 枠のレベル
            wi++;
            if (w == item) { total += WeaponBasePower(item, level) * mul; counted = true; continue; }
            WeaponLevelData lv = w.weaponData.GetLevelData(w.level);
            if (lv != null) total += lv.attackPower * mul;
        }
        if (!counted) total += WeaponBasePower(item, level) * SlotLevels.Mul(SlotLevels.Kind.Weapon, wi);   // 装備したら次の枠に入る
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

    static float WeaponBasePower(InventoryItem item, int level)
    {
        if (item == null || item.weaponData == null) return 0f;
        WeaponLevelData lv = item.weaponData.GetLevelData(level > 0 ? level : item.level);
        return lv != null ? lv.attackPower : 0f;
    }
}
