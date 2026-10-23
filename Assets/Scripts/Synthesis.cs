using UnityEngine;
using System.Collections.Generic;

// ★ 合成によるレベル上げ（2026-10-22、docs/DESIGN.md「武器・スキル・アクセサリーの決まりごと」）
//   レベルを1つ上げるには「同じ物の重複」と「ゴールド」を使う。
//   ・必要な重複：Lv1→2：1個、2→3：2個、3→4：3個、4→5：4個（最大まで合計10個）
//   ・材料にするのは、同じ物で「装備中・ロック・お気に入り」でない物（レベルの低い物から使う）
//   ・重複が足りない分は、スキルのかけらで埋められる（1個分のかけらはレア度で決まる）
public static class Synthesis
{
    // 次のレベルに必要な重複の数
    public static int CopiesFor(int level) => Mathf.Clamp(level, 1, 4);

    // 重複1個の代わりになる、スキルのかけらの数（C・R・SR・SSR・UR）【仮】
    static readonly int[] ShardsByRarity = { 5, 10, 20, 40, 80 };
    public static int ShardsPerCopy(int rarity) => ShardsByRarity[Mathf.Clamp(rarity, 0, 4)];

    public class Plan
    {
        public bool isMax;
        public int need;            // 必要な重複
        public int have;            // 材料にできる重複
        public int missing;         // 足りない重複（かけらで埋める）
        public int shardCost;       // 埋めるのに要るかけら
        public int gold;            // 要るゴールド
        public bool enoughGold, enoughShards;
        public bool CanUpgrade => !isMax && enoughGold && enoughShards;
        public List<object> materials = new List<object>();   // 使う材料（必要な数だけ）

        // 画面に出す説明（1行目：重複、2行目：ゴールド）
        public string CopiesLine =>
            isMax ? "最大レベルです"
            : missing <= 0 ? $"同じ物　{need}個（所持 {have}）"
            : $"同じ物　{need}個（所持 {have}・足りない{missing}個はかけら{shardCost}で）";
    }

    static int Gold => GameManager.Instance != null ? GameManager.Instance.gold : 0;
    static int Shards => GameManager.Instance != null ? GameManager.Instance.skillPoints : 0;

    static Plan Make<T>(T item, int level, int rarity, int cost, IEnumerable<T> inventory,
                        System.Func<T, bool> sameKind, System.Func<T, bool> usable, System.Func<T, int> levelOf)
    {
        Plan p = new Plan();
        if (level >= 5) { p.isMax = true; return p; }
        p.need = CopiesFor(level);
        List<T> pool = new List<T>();
        foreach (T other in inventory)
            if (!ReferenceEquals(other, item) && sameKind(other) && usable(other)) pool.Add(other);
        pool.Sort((a, b) => levelOf(a).CompareTo(levelOf(b)));
        p.have = pool.Count;
        for (int i = 0; i < Mathf.Min(p.need, pool.Count); i++) p.materials.Add(pool[i]);
        p.missing = Mathf.Max(0, p.need - pool.Count);
        p.shardCost = p.missing * ShardsPerCopy(rarity);
        p.gold = cost;
        p.enoughGold = Gold >= cost;
        p.enoughShards = Shards >= p.shardCost;
        return p;
    }

    public static Plan ForWeapon(InventoryItem item)
    {
        if (item == null || item.weaponData == null || InventoryManager.Instance == null) return new Plan { isMax = true };
        WeaponLevelData next = item.level < 5 ? item.weaponData.GetLevelData(item.level + 1) : null;
        return Make(item, item.level, (int)item.weaponData.rarity, next != null ? next.upgradeCost : 0,
            InventoryManager.Instance.WeaponInventory,
            o => o.weaponData == item.weaponData, o => !o.isEquipped && !o.isLocked && !o.isFavorite, o => o.level);
    }

    public static Plan ForSkill(SkillInventoryItem item)
    {
        if (item == null || item.skillData == null || InventoryManager.Instance == null) return new Plan { isMax = true };
        SkillLevelData next = item.level < 5 ? item.skillData.GetLevelData(item.level + 1) : null;
        return Make(item, item.level, item.skillData.rarity, next != null ? next.upgradeCost : 0,
            InventoryManager.Instance.SkillInventory,
            o => o.skillData == item.skillData, o => !o.isEquipped && !o.isLocked && !o.isFavorite, o => o.level);
    }

    public static Plan ForAccessory(AccessoryInventoryItem item)
    {
        if (item == null || item.accessoryData == null || InventoryManager.Instance == null) return new Plan { isMax = true };
        AccessoryLevelData next = item.level < 5 ? item.accessoryData.GetLevelData(item.level + 1) : null;
        return Make(item, item.level, item.accessoryData.rarity, next != null ? next.upgradeCost : 0,
            InventoryManager.Instance.AccessoryInventory,
            o => o.accessoryData == item.accessoryData, o => !o.isEquipped && !o.isLocked && !o.isFavorite, o => o.level);
    }

    // 計画どおりに材料・かけら・ゴールドを使う（足りなければ何もしないで false）
    public static bool Pay(Plan p)
    {
        if (p == null || !p.CanUpgrade || GameManager.Instance == null) return false;
        if (!GameManager.Instance.SpendGold(p.gold)) return false;
        GameManager.Instance.skillPoints -= p.shardCost;
        InventoryManager inv = InventoryManager.Instance;
        foreach (object m in p.materials)
        {
            if (m is InventoryItem w) inv.WeaponInventory.Remove(w);
            else if (m is SkillInventoryItem s) inv.SkillInventory.Remove(s);
            else if (m is AccessoryInventoryItem a) inv.AccessoryInventory.Remove(a);
        }
        return true;
    }
}
