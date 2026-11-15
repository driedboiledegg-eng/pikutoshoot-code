using UnityEngine;
using System.Collections.Generic;

// ★ 合成によるレベル上げ（2026-10-22、docs/DESIGN.md「武器・スキル・アクセサリーの決まりごと」）
//   レベルを1つ上げるには「同じ物の重複」と「ゴールド」を使う。
//   ・必要な重複：Lv1→2：1個、2→3：2個、3→4：3個、4→5：4個（最大まで合計10個）
//     2026-10-26：武器・スキルは倍（2・4・6・8個、合計20個）。アクセサリはそのまま
//   ・材料にできるのは、同じ物で「装備中・ロック・お気に入り」でない物。どれを使うかはプレイヤーが選ぶ（SynthesisPicker）
//   ・重複が足りない分は、スキルのかけらで埋められる（1個分のかけらはレア度で決まる）
//   ・2026-10-26：同じ物が1つは必ず要る。かけらで埋める枠は、増えるほど高くなる
//     （C で4個要る時：同じ物1つ＋かけら 5・10・15。1枠目＝1個分、2枠目＝2個分…）
public static class Synthesis
{
    // 次のレベルに必要な重複の数
    public static int CopiesFor(int level) => Mathf.Clamp(level, 1, 4);
    public const int WeaponSkillCopyScale = 2;

    // 重複1個の代わりになる、スキルのかけらの数（C・R・SR・SSR・UR）【仮】
    static readonly int[] ShardsByRarity = { 5, 10, 20, 40, 80 };
    public static int ShardsPerCopy(int rarity) => ShardsByRarity[Mathf.Clamp(rarity, 0, 4)];

    // かけらで埋める k 枠目（1から）に要るかけら：1個分 × k
    public static int ShardsForSlot(int k, int rarity) => ShardsPerCopy(rarity) * Mathf.Max(1, k);
    // missing 枠をかけらで埋める合計（1個分 ×（1＋2＋…＋missing））
    public static int ShardCostFor(int missing, int rarity) => ShardsPerCopy(rarity) * missing * (missing + 1) / 2;

    // ★ 2026-11-15 限界突破のゴールド：物ごとのデータ（upgradeCost。100〜2,000 でばらばら・0 の物もあった）をやめて、ここで決める【仮】
    //   回数が 4 回しかないので 1 回を重くする。突破 1・2・3・4 回目 ＝ 2,000・5,000・12,000・30,000 G × レア度（C 1・R 1.5・SR 2・SSR 3・UR 4）
    //   C を最後まで：49,000 G、UR：196,000 G
    static readonly int[] GoldByBreak = { 2000, 5000, 12000, 30000 };
    static readonly float[] GoldRarityMul = { 1f, 1.5f, 2f, 3f, 4f };
    // level（今の段 1〜4）から次の段へ上げる費用
    public static int GoldFor(int level, int rarity)
    {
        if (level < 1 || level > GoldByBreak.Length) return 0;
        return Mathf.RoundToInt(GoldByBreak[level - 1] * GoldRarityMul[Mathf.Clamp(rarity, 0, 4)]);
    }

    public class Plan
    {
        public bool isMax;
        public bool capped;         // ★ 2026-10-28：上限（死神ショップで上げる）で止まっている。isMax も true
        public int cap;             // その時の上限のレベル
        public int need;            // 必要な重複
        public int have;            // 材料にできる重複（候補の数）
        public object target;       // 強化する物
        public List<object> candidates = new List<object>();   // 材料にできる物（レベルの低い順）
        public int missing;         // 足りない重複（かけらで埋める）
        public int shardCost;       // 埋めるのに要るかけら
        public int gold;            // 要るゴールド
        public bool enoughGold, enoughShards;
        public bool hasRequiredCopy;   // 同じ物を1つ以上選んでいる
        public bool CanUpgrade => !isMax && enoughGold && enoughShards && hasRequiredCopy;
        public List<object> materials = new List<object>();   // 選んだ材料

        // 選んだ材料に合わせて、足りない数・かけら・足りるかを計算し直す
        public void Recalc()
        {
            if (isMax) return;
            missing = Mathf.Max(0, need - materials.Count);
            shardCost = ShardCostFor(missing, rarity);
            hasRequiredCopy = materials.Count >= 1;
            enoughGold = Gold >= gold;
            enoughShards = Shards >= shardCost;
        }
        public int rarity;

        // 画面に出す説明（1行目：重複、2行目：ゴールド）
        public string CopiesLine =>
            capped ? (cap <= LevelCaps.Base ? "限界突破は2章から（1章のボスを倒すと使える）" : $"今は突破{cap - 1}まで。死神ショップで回数を増やすと、もっと突破できる")
            : isMax ? "限界突破は最大です"
            : $"同じ物　{need}個（1つは必ず同じ物。材料にできる物 {have}個。足りない分はかけらで、枠が増えるほど多く要る）";

        // 選んでいる時の説明
        public string ChosenLine =>
            materials.Count == 0 ? $"同じ物を1つ選んでください（{need}個のうち1つは必ず同じ物）"
            : missing <= 0 ? $"選んだ材料　{materials.Count}/{need}"
            : $"選んだ材料　{materials.Count}/{need}　足りない{missing}個はかけら{shardCost}（所持 {Shards}）";
    }

    static int Gold => GameManager.Instance != null ? GameManager.Instance.gold : 0;
    static int Shards => GameManager.Instance != null ? GameManager.Instance.skillPoints : 0;

    static Plan Make<T>(T item, int level, int rarity, int cost, IEnumerable<T> inventory,
                        System.Func<T, bool> sameKind, System.Func<T, bool> usable, System.Func<T, int> levelOf, int copyScale = 1, int cap = 5)
    {
        Plan p = new Plan();
        if (level >= 5) { p.isMax = true; return p; }
        if (level >= cap) { p.isMax = true; p.capped = true; p.cap = cap; return p; }   // ★ 上限（死神ショップで上げる）
        p.need = CopiesFor(level) * copyScale;
        List<T> pool = new List<T>();
        foreach (T other in inventory)
            if (!ReferenceEquals(other, item) && sameKind(other) && usable(other)) pool.Add(other);
        pool.Sort((a, b) => levelOf(a).CompareTo(levelOf(b)));
        p.have = pool.Count;
        p.target = item;
        foreach (T c in pool) p.candidates.Add(c);
        p.rarity = rarity;
        p.gold = cost;
        p.Recalc();   // まだ何も選んでいない（全部かけらで埋める計算）
        return p;
    }

    public static Plan ForWeapon(InventoryItem item)
    {
        if (item == null || item.weaponData == null || InventoryManager.Instance == null) return new Plan { isMax = true };
        WeaponLevelData next = item.level < 5 ? item.weaponData.GetLevelData(item.level + 1) : null;
        return Make(item, item.level, (int)item.weaponData.rarity, next != null ? GoldFor(item.level, (int)item.weaponData.rarity) : 0,
            InventoryManager.Instance.WeaponInventory,
            o => o.weaponData == item.weaponData, o => !o.isEquipped && !o.isLocked && !o.isFavorite, o => o.level, WeaponSkillCopyScale, LevelCaps.Weapon);
    }

    public static Plan ForSkill(SkillInventoryItem item)
    {
        if (item == null || item.skillData == null || InventoryManager.Instance == null) return new Plan { isMax = true };
        SkillLevelData next = item.level < 5 ? item.skillData.GetLevelData(item.level + 1) : null;
        return Make(item, item.level, item.skillData.rarity, next != null ? GoldFor(item.level, item.skillData.rarity) : 0,
            InventoryManager.Instance.SkillInventory,
            o => o.skillData == item.skillData, o => !o.isEquipped && !o.isLocked && !o.isFavorite, o => o.level, WeaponSkillCopyScale, LevelCaps.Skill);
    }

    public static Plan ForAccessory(AccessoryInventoryItem item)
    {
        if (item == null || item.accessoryData == null || InventoryManager.Instance == null) return new Plan { isMax = true };
        AccessoryLevelData next = item.level < 5 ? item.accessoryData.GetLevelData(item.level + 1) : null;
        return Make(item, item.level, item.accessoryData.rarity, next != null ? GoldFor(item.level, item.accessoryData.rarity) : 0,
            InventoryManager.Instance.AccessoryInventory,
            o => o.accessoryData == item.accessoryData, o => !o.isEquipped && !o.isLocked && !o.isFavorite, o => o.level, 1, LevelCaps.Accessory);
    }

    // ★ 選んだ材料・かけら・ゴールドを使って、レベルを1つ上げる
    public static bool Execute(Plan p)
    {
        if (p == null) return false;
        p.Recalc();
        if (!Pay(p)) return false;
        Sound.Play(Sound.UiUpgrade);   // ★ 2026-10-26
        if (p.target is InventoryItem w) { w.level++; Engravings.FillOpenSlots(w); }   // ★ 2026-11-01 開いた枠に刻印
        else if (p.target is SkillInventoryItem s) { s.level++; SkillEngravings.FillOpenSlots(s); }   // ★ 2026-11-13 開いた枠に紋
        else if (p.target is AccessoryInventoryItem a) a.level++;
        return true;
    }

    // 候補1つの表示用の情報（名前・レベル・アイコン・レア度）
    public static (string name, int level, Sprite icon, int rarity) Describe(object o)
    {
        if (o is InventoryItem w && w.weaponData != null)
            return (w.weaponData.weaponName, w.level, w.weaponData.iconSprite != null ? w.weaponData.iconSprite : w.weaponData.weaponSprite, (int)w.weaponData.rarity);
        if (o is SkillInventoryItem s && s.skillData != null)
            return (s.skillData.skillName, s.level, s.skillData.iconSprite, s.skillData.rarity);
        if (o is AccessoryInventoryItem a && a.accessoryData != null)
            return (a.accessoryData.accessoryName, a.level, a.accessoryData.iconSprite, a.accessoryData.rarity);
        return ("?", 1, null, 0);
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
            if (m is InventoryItem w) { inv.WeaponInventory.Remove(w); Engravings.Salvage(w); }   // ★ 2026-11-01 材料の刻印はカケラに
            else if (m is SkillInventoryItem s) { inv.SkillInventory.Remove(s); SkillEngravings.Salvage(s); }   // ★ 2026-11-13 材料の紋はカケラに
            else if (m is AccessoryInventoryItem a) inv.AccessoryInventory.Remove(a);
        }
        return true;
    }
}
