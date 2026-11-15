using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ まとめて強化（2026-10-29。強化タブの「まとめて強化」）
//   かけらを使わず、「同じ物の重複」と「ゴールド」だけで上げられる物を、上げられるだけ上げる。
//   ・同じ物の中で、強化する物（上げる側）は 装備中 → お気に入り・ロック → レベルの高い順 に選ぶ
//   ・材料にするのは、装備中・お気に入り・ロックでない物の、レベルの低い順（Synthesis と同じ決まり）
//   ・要る重複の数・上限（死神ショップ）・ゴールドは Synthesis・LevelCaps と同じ
//   Plan() で一覧を作って画面に出し、Execute() でまとめて実行する
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BulkUpgrade
{
    public class Step
    {
        public object target;
        public string name;
        public Sprite icon;
        public int rarity;
        public int fromLevel, toLevel;
        public int gold;
        public List<object> materials = new List<object>();

        // 材料の説明：「同じ物 6個（Lv1×5・Lv2×1）」
        public string MaterialsLine
        {
            get
            {
                SortedDictionary<int, int> byLevel = new SortedDictionary<int, int>();
                foreach (object m in materials)
                {
                    int lv = Synthesis.Describe(m).level;
                    byLevel[lv] = byLevel.TryGetValue(lv, out int n) ? n + 1 : 1;
                }
                List<string> parts = new List<string>();
                foreach (var kv in byLevel) parts.Add($"{LevelCaps.BreakLabel(kv.Key)}×{kv.Value}");
                return $"同じ物 {materials.Count}個（{string.Join("・", parts)}）";
            }
        }
    }

    // limitByGold：false なら、今のゴールドに関係なく上げられるだけ並べる（選ぶ画面で、選んだ分の合計を見る。2026-10-29）
    // kind：0＝武器だけ、1＝スキルだけ、2＝アクセサリだけ、-1＝全部（2026-11-01 強化のタブに合わせる）
    public static List<Step> Plan(bool limitByGold = true, int kind = -1)
    {
        List<Step> steps = new List<Step>();
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null || GameManager.Instance == null) return steps;
        int gold = limitByGold ? GameManager.Instance.gold : int.MaxValue;

        if (kind < 0 || kind == 0)
        PlanKind(inv.WeaponInventory, i => i.weaponData, i => i.level,
            i => i.isEquipped, i => i.isFavorite || i.isLocked,
            (i, lv) => { WeaponLevelData d = i.weaponData.GetLevelData(lv + 1); return d != null ? Synthesis.GoldFor(lv, (int)i.weaponData.rarity) : 0; },
            Synthesis.WeaponSkillCopyScale, LevelCaps.Weapon, ref gold, steps);
        if (kind < 0 || kind == 1)
        PlanKind(inv.SkillInventory, i => i.skillData, i => i.level,
            i => i.isEquipped, i => i.isFavorite || i.isLocked,
            (i, lv) => { SkillLevelData d = i.skillData.GetLevelData(lv + 1); return d != null ? Synthesis.GoldFor(lv, i.skillData.rarity) : 0; },
            Synthesis.WeaponSkillCopyScale, LevelCaps.Skill, ref gold, steps);
        if (kind < 0 || kind == 2)
        PlanKind(inv.AccessoryInventory, i => i.accessoryData, i => i.level,
            i => i.isEquipped, i => i.isFavorite || i.isLocked,
            (i, lv) => { AccessoryLevelData d = i.accessoryData.GetLevelData(lv + 1); return d != null ? Synthesis.GoldFor(lv, i.accessoryData.rarity) : 0; },
            1, LevelCaps.Accessory, ref gold, steps);
        return steps;
    }

    static void PlanKind<T>(List<T> inventory, System.Func<T, Object> kindOf, System.Func<T, int> levelOf,
                            System.Func<T, bool> equipped, System.Func<T, bool> kept,
                            System.Func<T, int, int> costForNext, int copyScale, int cap, ref int gold, List<Step> steps)
        where T : class
    {
        // 同じ物ごとに分ける（並びは手持ちの順）
        List<Object> order = new List<Object>();
        Dictionary<Object, List<T>> groups = new Dictionary<Object, List<T>>();
        foreach (T item in inventory)
        {
            Object kind = item != null ? kindOf(item) : null;
            if (kind == null) continue;
            if (!groups.TryGetValue(kind, out List<T> g)) { g = new List<T>(); groups[kind] = g; order.Add(kind); }
            g.Add(item);
        }

        int maxLevel = Mathf.Min(5, cap);
        foreach (Object kind in order)
        {
            List<T> group = groups[kind];
            if (group.Count < 2) continue;

            // 上げる側の順番：装備中 → お気に入り・ロック → レベルの高い順
            List<T> targets = new List<T>(group);
            targets.Sort((a, b) =>
            {
                int c = equipped(b).CompareTo(equipped(a));
                if (c != 0) return c;
                c = kept(b).CompareTo(kept(a));
                if (c != 0) return c;
                return levelOf(b).CompareTo(levelOf(a));
            });

            HashSet<T> used = new HashSet<T>();   // 材料にした物・上げた物（もう材料にしない）
            foreach (T target in targets)
            {
                if (used.Contains(target)) continue;
                int from = levelOf(target), lv = from, spent = 0;
                List<object> mats = new List<object>();
                while (lv < maxLevel)
                {
                    int need = Synthesis.CopiesFor(lv) * copyScale;
                    List<T> pool = new List<T>();
                    foreach (T o in group)
                        if (!ReferenceEquals(o, target) && !used.Contains(o) && !equipped(o) && !kept(o)) pool.Add(o);
                    if (pool.Count < need) break;
                    int cost = costForNext(target, lv);
                    if (gold < cost) break;
                    pool.Sort((a, b) => levelOf(a).CompareTo(levelOf(b)));
                    for (int i = 0; i < need; i++) { used.Add(pool[i]); mats.Add(pool[i]); }
                    gold -= cost;
                    spent += cost;
                    lv++;
                }
                if (lv == from) continue;
                used.Add(target);
                var d = Synthesis.Describe(target);
                steps.Add(new Step
                {
                    target = target, name = d.name, icon = d.icon, rarity = d.rarity,
                    fromLevel = from, toLevel = lv, gold = spent, materials = mats,
                });
            }
        }
    }

    public static int TotalGold(List<Step> steps)
    {
        int g = 0;
        foreach (Step s in steps) g += s.gold;
        return g;
    }

    // 一覧のとおりに強化する。上げられた数を返す
    public static int Execute(List<Step> steps)
    {
        InventoryManager inv = InventoryManager.Instance;
        GameManager gm = GameManager.Instance;
        if (inv == null || gm == null || steps == null) return 0;
        int done = 0;
        foreach (Step s in steps)
        {
            if (gm.gold < s.gold) continue;
            bool ok = true;
            foreach (object m in s.materials) if (!Has(inv, m)) { ok = false; break; }
            if (!ok || !Has(inv, s.target)) continue;
            gm.SpendGold(s.gold);
            foreach (object m in s.materials) Remove(inv, m);
            if (s.target is InventoryItem w) { w.level = s.toLevel; Engravings.FillOpenSlots(w); }   // ★ 2026-11-01
            else if (s.target is SkillInventoryItem sk) { sk.level = s.toLevel; SkillEngravings.FillOpenSlots(sk); }   // ★ 2026-11-13
            else if (s.target is AccessoryInventoryItem a) a.level = s.toLevel;
            done++;
        }
        if (done > 0)
        {
            Sound.Play(Sound.UiUpgrade);
            gm.onCurrencyChanged?.Invoke();
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
        }
        return done;
    }

    static bool Has(InventoryManager inv, object o)
    {
        if (o is InventoryItem w) return inv.WeaponInventory.Contains(w);
        if (o is SkillInventoryItem s) return inv.SkillInventory.Contains(s);
        if (o is AccessoryInventoryItem a) return inv.AccessoryInventory.Contains(a);
        return false;
    }

    static void Remove(InventoryManager inv, object o)
    {
        if (o is InventoryItem w) { inv.WeaponInventory.Remove(w); Engravings.Salvage(w); }   // ★ 2026-11-15 武器の材料の刻印もカケラに（抜けていた）
        else if (o is SkillInventoryItem s) { inv.SkillInventory.Remove(s); SkillEngravings.Salvage(s); }   // ★ 2026-11-13
        else if (o is AccessoryInventoryItem a) inv.AccessoryInventory.Remove(a);
    }
}
