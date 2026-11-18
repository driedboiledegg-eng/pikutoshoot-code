using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の枠のレベル（2026-11-09。docs/DESIGN.md「強化の分け直し」）
//   ゴールドは武器ではなく「装備の枠」に注ぐ。枠に入れた物が、枠のレベル分だけ強くなる。
//   武器を入れ替えても育てた力はそのまま使えるので、ビルドを気楽に試せる。
//     武器の枠　　：その枠の武器の基礎攻撃力 ×（1＋0.03×(Lv−1)）【仮】（★ 2026-11-17 0.05 → 0.03。Lv50 まで使う代わりに 1 レベルを軽くした）
//     スキルの枠　：威力・回復 ×（1＋0.03×(Lv−1)）【仮】
//     アクセサリ　：攻撃・防御・HPの加算 ×（1＋0.05×(Lv−1)）【仮】（特殊効果は変えない）
//   費用：300×1.05^(Lv−1) G（10単位）【仮】（★ 2026-11-15 ゴールドが余るので 100 → 300。★ 2026-11-17 伸び 1.2 → 1.05：Lv50 まで使うので。Lv1→10 で 1 枠 約 3,300 G、Lv46→47 で 2,700 G）。
//   上限：4×(クリアした章＋1)＋2、最大 Lv50【仮】（★ 2026-11-17 1 章 Lv6 … 12 章 Lv50。章の目標 4×章−2 に 4 の余裕。docs/GROWTH_REVERSE_CALC.md §7）
//         前の決まり（10×）で上限より上まで上げていた枠は、そのレベルのまま使える（それ以上は上がらない）
//   枠の順番＝装備の並び（武器は持ち物の並びで装備中の物、スキルは装備した順、アクセサリは持ち物の並び）
//   セーブ：SaveData.slotLevelsWeapon / Skill / Accessory（SaveManager が GetLists / Restore を呼ぶ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SlotLevels
{
    public enum Kind { Weapon, Skill, Accessory }

    public const int MaxLevel = 50;
    public const int LevelsPerChapter = 4;   // 章を 1 つクリアするごとに上限が上がる数
    public const int CapMargin = 2;          // 1 章の上限＝4＋2＝6（目標 Lv2 に 4 の余裕）
    // ★ 2026-11-15 枠の数の上限を 5 から外した（武器は亡者の市で 12 まで増える。6 つ目からが上げられなかった）
    public const int MaxSlots = 12;        // 武器・アクセサリの枠の上限（WeaponSlotManager の枠の数と同じ）
    public const int MinSkillSlots = 5;    // スキルの枠は、少なくともこの数だけ見せる
    const int HardLimit = 32;              // セーブの列が壊れて伸びすぎないための止め

    static readonly float[] RatePerLevel = { 0.03f, 0.03f, 0.05f };   // Weapon, Skill, Accessory（★ 2026-11-17 武器 0.05 → 0.03）
    static readonly List<int>[] levels = { new List<int>(), new List<int>(), new List<int>() };

    public static string Name(Kind k) => k == Kind.Weapon ? "武器" : k == Kind.Skill ? "スキル" : "アクセサリ";

    // 枠 i（0から）のレベル（1〜）
    public static int Get(Kind k, int slot)
    {
        List<int> l = levels[(int)k];
        return slot >= 0 && slot < l.Count ? Mathf.Max(1, l[slot]) : 1;
    }

    public static void Set(Kind k, int slot, int level)
    {
        if (slot < 0 || slot >= HardLimit) return;
        List<int> l = levels[(int)k];
        while (l.Count <= slot) l.Add(1);
        l[slot] = Mathf.Clamp(level, 1, MaxLevel);
    }

    // 枠のレベルによる倍率
    public static float Mul(Kind k, int slot) => MulOf(k, Get(k, slot));
    public static float MulOf(Kind k, int level) => 1f + RatePerLevel[(int)k] * Mathf.Max(0, level - 1);
    public static float Rate(Kind k) => RatePerLevel[(int)k];

    // 今の上限（クリアした章で上がる）
    public static int Cap => Mathf.Min(MaxLevel, LevelsPerChapter * (StoryProgress.ClearedChapters + 1) + CapMargin);

    // 次のレベルに上げる費用（level → level+1）
    public const float CostGrowth = 1.05f;   // ★ 2026-11-17 1.2 → 1.05（Lv50 まで払える伸びに）
    public const float BaseCost = 300f;   // ★ 2026-11-15 100 → 300（ゴールドがかなり余っていた）
    public static int Cost(int level)
    {
        float c = BaseCost * Mathf.Pow(CostGrowth, Mathf.Max(0, level - 1));
        return Mathf.Max(10, Mathf.RoundToInt(c / 10f) * 10);
    }
    public static int CostOf(Kind k, int slot) => Cost(Get(k, slot));

    // 使える枠の数（死神ショップで増える）
    public static int SlotCount(Kind k)
    {
        switch (k)
        {
            case Kind.Weapon: return Mathf.Clamp(GameManager.WeaponEquipSlots, 1, MaxSlots);
            case Kind.Accessory: return Mathf.Clamp(GameManager.Instance != null ? GameManager.Instance.maxAccessorySlots : 3, 1, MaxSlots);
            default:
            {
                // スキルは数でなくコストで制限される。5つは必ず見せ、それより多く装備していればその数まで
                int equipped = 0;
                InventoryManager inv = InventoryManager.Instance;
                if (inv != null) foreach (SkillInventoryItem s in inv.SkillInventory) if (s != null && s.isEquipped) equipped++;
                return Mathf.Clamp(Mathf.Max(MinSkillSlots, equipped), 1, HardLimit);
            }
        }
    }

    public static bool CanLevelUp(Kind k, int slot, out string why)
    {
        why = null;
        int lv = Get(k, slot);
        if (lv >= Cap) { why = lv >= MaxLevel ? "最大レベル" : $"今の上限は Lv{Cap}。次の章をクリアすると上がる"; return false; }
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        if (gold < Cost(lv)) { why = "ゴールドが足りない"; return false; }
        return true;
    }

    // ゴールドを払ってレベルを1つ上げる
    public static bool LevelUp(Kind k, int slot)
    {
        if (!CanLevelUp(k, slot, out _)) return false;
        if (GameManager.Instance == null || !GameManager.Instance.SpendGold(CostOf(k, slot))) return false;
        Set(k, slot, Get(k, slot) + 1);
        Sound.Play(Sound.UiUpgrade);
        return true;
    }

    // ─── 装備している物が何番目の枠か ───
    public static int WeaponSlotOf(InventoryItem item)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null || item == null) return -1;
        int i = 0;
        foreach (InventoryItem w in inv.WeaponInventory)
        {
            if (w == null || !w.isEquipped) continue;
            if (w == item) return i;
            i++;
        }
        return -1;
    }

    public static int SkillSlotOf(SkillInventoryItem item)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null || item == null) return -1;
        List<SkillInventoryItem> eq = inv.SkillInventory.FindAll(s => s != null && s.isEquipped);
        eq.Sort((a, b) => a.equipOrder.CompareTo(b.equipOrder));
        return eq.IndexOf(item);
    }

    public static int AccessorySlotOf(AccessoryInventoryItem item)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null || item == null) return -1;
        int i = 0;
        foreach (AccessoryInventoryItem a in inv.AccessoryInventory)
        {
            if (a == null || !a.isEquipped) continue;
            if (a == item) return i;
            i++;
        }
        return -1;
    }

    // 枠に入っている物（画面用）
    public static object ItemIn(Kind k, int slot)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return null;
        if (k == Kind.Weapon) { foreach (InventoryItem w in inv.WeaponInventory) if (w != null && w.isEquipped && WeaponSlotOf(w) == slot) return w; }
        else if (k == Kind.Skill) { foreach (SkillInventoryItem s in inv.SkillInventory) if (s != null && s.isEquipped && SkillSlotOf(s) == slot) return s; }
        else { foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a != null && a.isEquipped && AccessorySlotOf(a) == slot) return a; }
        return null;
    }

    // ─── セーブ ───
    public static void GetLists(out List<int> weapon, out List<int> skill, out List<int> accessory)
    {
        weapon = new List<int>(levels[0]); skill = new List<int>(levels[1]); accessory = new List<int>(levels[2]);
    }

    public static void Restore(List<int> weapon, List<int> skill, List<int> accessory)
    {
        levels[0] = weapon != null ? new List<int>(weapon) : new List<int>();
        levels[1] = skill != null ? new List<int>(skill) : new List<int>();
        levels[2] = accessory != null ? new List<int>(accessory) : new List<int>();
    }

    // 今のゴールドで上げられる枠があるか（強化タブの「上げられる」の印）
    public static bool AnyCanLevelUp(Kind k)
    {
        int n = SlotCount(k);
        for (int i = 0; i < n; i++) if (CanLevelUp(k, i, out _)) return true;
        return false;
    }

    // いちばん安く上げられる枠の費用（全部が上限なら -1）
    public static int CheapestCost(Kind k)
    {
        int best = -1, n = SlotCount(k);
        for (int i = 0; i < n; i++)
        {
            int lv = Get(k, i);
            if (lv >= Cap) continue;
            int c = Cost(lv);
            if (best < 0 || c < best) best = c;
        }
        return best;
    }

    public static void Clear() { foreach (List<int> l in levels) l.Clear(); }
}
