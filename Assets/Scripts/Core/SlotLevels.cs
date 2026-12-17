using System.Collections.Generic;
using UnityEngine;
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の枠のレベル（2026-11-09。docs/DESIGN.md「強化の分け直し」）
//   ゴールドは武器ではなく「装備の枠」に注ぐ。枠に入れた物が、枠のレベル分だけ強くなる。
//   ★ 2026-12-08 枠のレベルは種類ごとに 1 つ（武器・スキル・アクセサリ）。付けている物の全部に同じ倍率が効く。
//     前は枠 1 つずつにレベルがあり（12〜20 個）、押す回数が多く、どの物がどの枠に入るか（持ち物の並び）も分かりにくかった。
//     その代わり 1 回の値段を 5 倍にした（前は枠ごとに払っていた分を、1 回でまとめて払う形）。
//     武器　　　：付けている武器の基礎攻撃力 ×（1＋0.03×(Lv−1)）【仮】
//     スキル　　：威力・回復 ×（1＋0.03×(Lv−1)）【仮】
//     アクセサリ：攻撃・防御・HPの加算 ×（1＋0.05×(Lv−1)）【仮】（特殊効果は変えない）
//   費用：1000×1.07^(Lv−1) G（10単位）【仮】（2026-12-16 1500→1000。以下は 1500 の時の値：Lv1→2 で 1,500 G、Lv1→10 で 約 1.8 万 G、Lv46→47 で 約 3.2 万 G。武器だけで前の全部の武器の枠と同じくらい、スキル・アクセサリはそれぞれ別に払う）
//   上限：4×(クリアした章＋1)＋2、最大 Lv50【仮】（1 章 Lv6 … 12 章 Lv50。docs/GROWTH_REVERSE_CALC.md §7）
//   セーブ：SaveData.slotLevelsWeapon / Skill / Accessory（1 つだけ入った列。前の枠ごとの列は、一番高いレベルを引き継ぐ）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SlotLevels
{
    public enum Kind { Weapon, Skill, Accessory }
    public const int MaxLevel = 50;
    public const int LevelsPerChapter = 4;   // 章を 1 つクリアするごとに上限が上がる数
    public const int CapMargin = 2;          // 1 章の上限＝4＋2＝6（目標 Lv2 に 4 の余裕）
    static readonly float[] RatePerLevel = { 0.03f, 0.03f, 0.05f };   // Weapon, Skill, Accessory
    static readonly int[] levels = { 1, 1, 1 };

    public static string Name(Kind k) => k == Kind.Weapon ? "武器" : k == Kind.Skill ? "スキル" : "アクセサリ";

    // 種類のレベル（1〜）
    public static int Get(Kind k) => Mathf.Max(1, levels[(int)k]);
    public static void Set(Kind k, int level) => levels[(int)k] = Mathf.Clamp(level, 1, MaxLevel);

    // 枠のレベルによる倍率（付けている物の全部に同じ）
    public static float Mul(Kind k) => MulOf(k, Get(k));
    public static float MulOf(Kind k, int level) => 1f + RatePerLevel[(int)k] * Mathf.Max(0, level - 1);
    public static float Rate(Kind k) => RatePerLevel[(int)k];

    // 今の上限（クリアした章で上がる）
    public static int Cap => Mathf.Min(MaxLevel, LevelsPerChapter * (StoryProgress.ClearedChapters + 1) + CapMargin);

    // 次のレベルに上げる費用（level → level+1）
    public const float CostGrowth = 1.07f;   // ★ 2026-12-08 1.05 → 1.07（全部の武器の枠を上げていた前の費用とほぼ同じ合計に）
    public const float BaseCost = 1000f;   // ★ 2026-12-08 300 → 1500（種類ごとに 1 つにした代わりに高く）。2026-12-16 1500 → 1000（開発者「武器の突破を考えるとかなり足りない」）
    public static int Cost(int level)
    {
        float c = BaseCost * Mathf.Pow(CostGrowth, Mathf.Max(0, level - 1));
        return Mathf.Max(10, Mathf.RoundToInt(c / 10f) * 10);
    }
    public static int CostOf(Kind k) => Cost(Get(k));

    public static bool CanLevelUp(Kind k, out string why)
    {
        why = null;
        int lv = Get(k);
        if (lv >= Cap) { why = lv >= MaxLevel ? "最大レベル" : $"上限 Lv{Cap}（次の章で上がる）"; return false; }
        int gold = GameManager.Instance != null ? GameManager.Instance.gold : 0;
        if (gold < Cost(lv)) { why = "ゴールドが足りない"; return false; }
        return true;
    }

    // 今のゴールドで上げられるか（「枠」の赤い印）
    public static bool AnyCanLevelUp(Kind k) => CanLevelUp(k, out _);

    // ゴールドを払ってレベルを1つ上げる
    public static bool LevelUp(Kind k)
    {
        if (!CanLevelUp(k, out _)) return false;
        if (GameManager.Instance == null || !GameManager.Instance.SpendGold(CostOf(k))) return false;
        Set(k, Get(k) + 1);
        Sound.Play(Sound.UiUpgrade);
        return true;
    }

    // 付けている物（画面用。効く物の絵を並べる）
    public static List<object> Equipped(Kind k)
    {
        List<object> list = new List<object>();
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return list;
        if (k == Kind.Weapon) { foreach (InventoryItem w in inv.WeaponInventory) if (w != null && w.isEquipped && w.weaponData != null) list.Add(w); }
        else if (k == Kind.Skill)
        {
            List<SkillInventoryItem> sk = inv.SkillInventory.FindAll(x => x != null && x.isEquipped && x.skillData != null);
            sk.Sort((a, b) => a.equipOrder.CompareTo(b.equipOrder));
            foreach (SkillInventoryItem x in sk) list.Add(x);
        }
        else { foreach (AccessoryInventoryItem a in inv.AccessoryInventory) if (a != null && a.isEquipped && a.accessoryData != null) list.Add(a); }
        return list;
    }

    // ─── セーブ ───
    public static void GetLists(out List<int> weapon, out List<int> skill, out List<int> accessory)
    {
        weapon = new List<int> { Get(Kind.Weapon) }; skill = new List<int> { Get(Kind.Skill) }; accessory = new List<int> { Get(Kind.Accessory) };
    }

    // 前の枠ごとの列（いくつも入っている）は、一番高いレベルを引き継ぐ
    public static void Restore(List<int> weapon, List<int> skill, List<int> accessory)
    {
        levels[0] = Highest(weapon); levels[1] = Highest(skill); levels[2] = Highest(accessory);
    }

    static int Highest(List<int> l)
    {
        int best = 1;
        if (l != null) foreach (int v in l) best = Mathf.Max(best, v);
        return Mathf.Clamp(best, 1, MaxLevel);
    }

    public static void Clear() { for (int i = 0; i < levels.Length; i++) levels[i] = 1; }
}
