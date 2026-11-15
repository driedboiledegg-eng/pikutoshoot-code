using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 自動分解・一括分解の条件（2026-11-15）
//   ・自動分解：ステージから持ち帰った「今回の分」だけを、条件に合えばその場で分解する（前から持っている物には触らない）
//   ・一括分解：強化の画面の分解で「条件でまとめて選ぶ」→ 同じ条件に合う物に印が付く（外してから分解できる）
//   条件（プレイヤーが決める）：種類ごとのレア度（ここまでを分解）、限界突破の材料を残すか、残す刻印（武器）・残す紋（スキル）
//   いつも残す物：装備中・お気に入り・ロック中、突破した物（段 2 以上）、その種類の最後の 1 つ、
//                 まだ手に入れた事のない刻印・紋が付いた物（初めての物は必ず手元に来る）
//   設定は端末に覚える（PlayerPrefs。GameSettings と同じ）。データを消す時は Reset で消す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class AutoDecompose
{
    public enum Kind { Weapon, Skill, Accessory }
    public const int Off = -1;              // 分解しない
    public const int MaxRarityChoice = 3;   // SSR まで選べる（UR は分解の条件にしない）
    public static readonly string[] RarityNames = { "しない", "C", "R以下", "SR以下", "SSR以下" };

    const string KeyOn = "autoDecompose.on";
    const string KeyRarity = "autoDecompose.rarity.";
    const string KeyMaterials = "autoDecompose.keepMaterials";
    const string KeyEngr = "autoDecompose.keepEngravings";
    const string KeySeal = "autoDecompose.keepSeals";

    static HashSet<int> keepEngr, keepSeal;

    // 持ち帰った時に自動で分解するか
    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(KeyOn, 0) == 1;
        set { PlayerPrefs.SetInt(KeyOn, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // 種類ごと：このレア度までを分解する（Off＝その種類は分解しない）
    public static int MaxRarity(Kind k) => Mathf.Clamp(PlayerPrefs.GetInt(KeyRarity + k, Off), Off, MaxRarityChoice);
    public static void SetMaxRarity(Kind k, int r)
    {
        PlayerPrefs.SetInt(KeyRarity + k, Mathf.Clamp(r, Off, MaxRarityChoice)); PlayerPrefs.Save();
    }

    // 限界突破の材料になる分は残す
    public static bool KeepMaterials
    {
        get => PlayerPrefs.GetInt(KeyMaterials, 1) == 1;
        set { PlayerPrefs.SetInt(KeyMaterials, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // 条件が 1 つも決まっていない（どの種類も「しない」）
    public static bool NothingChosen => MaxRarity(Kind.Weapon) == Off && MaxRarity(Kind.Skill) == Off && MaxRarity(Kind.Accessory) == Off;

    // ━━━ 残す刻印・紋 ━━━
    static HashSet<int> Load(string key)
    {
        HashSet<int> set = new HashSet<int>();
        foreach (string p in PlayerPrefs.GetString(key, "").Split(','))
            if (int.TryParse(p, out int v)) set.Add(v);
        return set;
    }
    static void Store(string key, HashSet<int> set)
    {
        PlayerPrefs.SetString(key, string.Join(",", set)); PlayerPrefs.Save();
    }
    static HashSet<int> Engr => keepEngr ??= Load(KeyEngr);
    static HashSet<int> Seal => keepSeal ??= Load(KeySeal);

    public static bool Keeps(UniqueEffectType t) => Engr.Contains((int)Engravings.Replacement(t));
    public static void SetKeep(UniqueEffectType t, bool on)
    {
        int v = (int)Engravings.Replacement(t);
        if (on) Engr.Add(v); else Engr.Remove(v);
        Store(KeyEngr, Engr);
    }
    public static bool Keeps(SkillEngraveType t) => Seal.Contains((int)t);
    public static void SetKeep(SkillEngraveType t, bool on)
    {
        if (on) Seal.Add((int)t); else Seal.Remove((int)t);
        Store(KeySeal, Seal);
    }
    public static int KeepEngravingCount => Engr.Count;
    public static int KeepSealCount => Seal.Count;

    // プレイヤーの武器に付く刻印の全部（メイン → 便利 → サブの順）
    static List<UniqueEffectType> allEngravings;
    public static List<UniqueEffectType> AllEngravings
    {
        get
        {
            if (allEngravings != null) return allEngravings;
            allEngravings = new List<UniqueEffectType>();
            foreach (UniqueEffectType t in System.Enum.GetValues(typeof(UniqueEffectType)))
            {
                if (t == UniqueEffectType.None || Engravings.IsRetired(t)) continue;
                if (string.IsNullOrEmpty(Engravings.Name(t))) continue;
                allEngravings.Add(t);
            }
            allEngravings.Sort((a, b) => ((int)Engravings.KindOfType(a)).CompareTo((int)Engravings.KindOfType(b)));
            return allEngravings;
        }
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(KeyOn); PlayerPrefs.DeleteKey(KeyMaterials);
        PlayerPrefs.DeleteKey(KeyEngr); PlayerPrefs.DeleteKey(KeySeal);
        foreach (Kind k in System.Enum.GetValues(typeof(Kind))) PlayerPrefs.DeleteKey(KeyRarity + k);
        PlayerPrefs.Save();
        keepEngr = keepSeal = null;
    }

    // ━━━ 条件に合う物を探す ━━━
    // scope＝対象にしてよい物（null なら持ち物の全部）。scope の外の物は「残っている物」として数えるだけ
    public static List<object> Plan(ICollection<object> scope)
    {
        List<object> result = new List<object>();
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return result;

        PlanKind(inv.WeaponInventory, Kind.Weapon, scope, result,
            i => i.weaponData, i => i.weaponData != null ? (int)i.weaponData.rarity : 99, i => i.level,
            i => i.isEquipped || i.isFavorite || i.isLocked || KeptByEngraving(i),
            Synthesis.WeaponSkillCopyScale, LevelCaps.Weapon);
        PlanKind(inv.SkillInventory, Kind.Skill, scope, result,
            i => i.skillData, i => i.skillData != null ? i.skillData.rarity : 99, i => i.level,
            i => i.isEquipped || i.isFavorite || i.isLocked || KeptByEngraving(i),
            Synthesis.WeaponSkillCopyScale, LevelCaps.Skill);
        PlanKind(inv.AccessoryInventory, Kind.Accessory, scope, result,
            i => i.accessoryData, i => i.accessoryData != null ? i.accessoryData.rarity : 99, i => i.level,
            i => i.isEquipped || i.isFavorite || i.isLocked,
            1, LevelCaps.Accessory);
        return result;
    }

    static void PlanKind<T>(List<T> items, Kind kind, ICollection<object> scope, List<object> result,
        System.Func<T, Object> dataOf, System.Func<T, int> rarityOf, System.Func<T, int> levelOf, System.Func<T, bool> keptOf,
        int copyScale, int cap) where T : class
    {
        int max = MaxRarity(kind);
        if (max == Off) return;
        Dictionary<Object, List<T>> groups = new Dictionary<Object, List<T>>();
        foreach (T i in items)
        {
            Object d = dataOf(i);
            if (d == null) continue;
            if (!groups.TryGetValue(d, out List<T> g)) groups[d] = g = new List<T>();
            g.Add(i);
        }
        foreach (List<T> g in groups.Values)
        {
            if (rarityOf(g[0]) > max) continue;
            int best = 1;
            foreach (T i in g) best = Mathf.Max(best, levelOf(i));
            // 残す数：いちばん育った 1 つ ＋（材料を残すなら）それを今の上限まで突破するのに要る数
            int quota = 1;
            if (KeepMaterials)
                for (int lv = best; lv < Mathf.Min(cap, LevelCaps.Max); lv++) quota += Synthesis.CopiesFor(lv) * copyScale;

            List<T> can = new List<T>();
            int staying = 0;
            foreach (T i in g)
            {
                bool inScope = scope == null || scope.Contains(i);
                if (!inScope || levelOf(i) > 1 || keptOf(i)) staying++;
                else can.Add(i);
            }
            int keep = Mathf.Clamp(quota - staying, 0, can.Count);
            for (int n = keep; n < can.Count; n++) result.Add(can[n]);
        }
    }

    // 残す刻印が付いている／まだ手に入れた事のない刻印が付いている
    static bool KeptByEngraving(InventoryItem i)
    {
        if (i.engravings == null) return false;
        foreach (UniqueEffect e in i.engravings)
        {
            if (e == null || e.effectType == UniqueEffectType.None) continue;
            if (Keeps(e.effectType) || !Engravings.IsKnown(e.effectType)) return true;
        }
        return false;
    }
    static bool KeptByEngraving(SkillInventoryItem i)
    {
        if (i.engravings == null) return false;
        foreach (int e in i.engravings)
        {
            if (e == 0) continue;
            SkillEngraveType t = (SkillEngraveType)e;
            if (Keeps(t) || !SkillEngravings.IsKnown(t)) return true;
        }
        return false;
    }

    // ━━━ 分解でもらえる物（段ごと）━━━
    public static int GoldFor(int level) => level switch { 1 => 50, 2 => 120, 3 => 250, 4 => 450, 5 => 700, _ => 50 };
    public static int ShardsFor(int level) => level switch { 1 => 1, 2 => 3, 3 => 6, 4 => 10, 5 => 15, _ => 1 };

    public class Result
    {
        public int count, gold, shards, engraveShards, sealShards;
        public List<string> names = new List<string>();
        public string Line => $"ゴールド +{gold:N0}　かけら +{shards}"
            + (engraveShards > 0 ? $"　刻印のカケラ +{engraveShards}" : "") + (sealShards > 0 ? $"　紋のカケラ +{sealShards}" : "");
    }

    // 今回 持ち帰った物（newItems）に自動分解をかける。切ってある・条件が無い時は何もしない（null）
    public static Result ApplyToLoot(List<object> newItems)
    {
        if (!Enabled || NothingChosen || newItems == null || newItems.Count == 0) return null;
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return null;
        HashSet<object> scope = new HashSet<object>(newItems);
        // 前から持っている物の刻印・紋は「手に入れた事がある」に入れてから比べる（初めての物だけを残すため）
        foreach (InventoryItem i in inv.WeaponInventory) if (!scope.Contains(i)) Engravings.Learn(i);
        foreach (SkillInventoryItem i in inv.SkillInventory) if (!scope.Contains(i)) SkillEngravings.Learn(i);
        List<object> targets = Plan(scope);
        Result r = new Result();
        foreach (object o in targets)
        {
            var d = Synthesis.Describe(o);
            bool done = false;
            if (o is InventoryItem w && inv.WeaponInventory.Remove(w))
            {
                done = true;
                foreach (var kv in Engravings.Salvage(w)) r.engraveShards += kv.Value;
            }
            else if (o is SkillInventoryItem s && inv.SkillInventory.Remove(s))
            {
                done = true;
                foreach (var kv in SkillEngravings.Salvage(s)) r.sealShards += kv.Value;
            }
            else if (o is AccessoryInventoryItem a && inv.AccessoryInventory.Remove(a)) done = true;
            if (!done) continue;
            r.count++;
            r.gold += GoldFor(d.level);
            r.shards += ShardsFor(d.level);
            r.names.Add(d.name);
        }
        // 残した物の刻印・紋は「手に入れた事がある」に入れる（次に同じ物が出たら条件どおりに分解される）
        Engravings.LearnOwned();
        SkillEngravings.LearnOwned();
        if (r.count == 0) return null;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.gold += r.gold;
            GameManager.Instance.skillPoints += r.shards;
        }
        return r;
    }
}
