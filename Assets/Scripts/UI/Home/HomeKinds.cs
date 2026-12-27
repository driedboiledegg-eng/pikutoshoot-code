using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 新しいホームUIで使う「物の見方」（2026-11-04）
//   ・3つの印：武器＝属性・役目・間合い、スキル＝使い方・役目・消費、アクセサリ＝上げる物・効き方・開いた段
//   ・行に出す数字：武器＝理論火力（守りの武器は守り）、スキル＝コスト／MP、アクセサリ＝主な効き目
//   ・魔王の能力（人相書き）：体力・魔力・攻撃・守り・スキルコスト
//   見た目（色・絵）は HomeKit。ここは「何を出すか」だけ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class HomeKinds
{
    public struct Badge
    {
        public string ch; public Color color; public string tip;
        public Sprite icon;     // ★ 2026-11-26 絵で出す印（刻印の玉）。ある時は文字の代わりにこれを出す
        public string name;     // ★ 2026-11-26 刻印の名前（玉の横に出す時に使う）
        public Badge(string ch, Color color, string tip) { this.ch = ch; this.color = color; this.tip = tip; icon = null; name = null; }
        public Badge(string ch, Color color, string tip, Sprite icon, string name) { this.ch = ch; this.color = color; this.tip = tip; this.icon = icon; this.name = name; }
    }

    // ─── 武器：属性・役目・間合い ───
    public static Badge Element(WeaponElement e) =>
        e == WeaponElement.Magic ? new Badge("魔", HomeKit.Mag, "魔法")
        : e == WeaponElement.Blood ? new Badge("血", HomeKit.Blood, "血")
        : new Badge("物", HomeKit.Phy, "物理");
    public static Badge Role(WeaponType t) =>
        t == WeaponType.Defense ? new Badge("守", HomeKit.Def, "守り（敵の弾を防ぐ）") : new Badge("攻", HomeKit.Atk, "攻撃");
    public static Badge Reach(WeaponMoveType m) =>
        m == WeaponMoveType.Melee ? new Badge("近", HomeKit.Near, "近接")
        : m == WeaponMoveType.InstantLaser ? new Badge("光", HomeKit.Far, "光線")
        : new Badge("遠", HomeKit.Far, "遠距離");
    public static Badge[] Weapon(WeaponData d) =>
        d == null ? new Badge[0] : new[] { Element(d.element), Role(d.weaponType), Reach(d.moveType) };

    // ─── スキル：使い方・役目・消費 ───
    static SkillBase Body(SkillData d) => d != null && d.skillPrefab != null ? d.skillPrefab.GetComponent<SkillBase>() : null;

    public static string SkillUse(SkillData d)
    {
        SkillBase b = Body(d);
        return b != null && b.IsPassive ? "常時" : b != null && b.IsAuto ? "自動" : "選んで使う";
    }

    public static bool SkillIsHeal(SkillData d)
    {
        if (d == null) return false;
        SkillBase b = Body(d);
        SkillLevelData lv = d.GetLevelData(1);
        BlessingSkill bless = b as BlessingSkill;
        return (lv != null && lv.baseHeal > 0f) || (bless != null && (bless.instantHealRatio > 0f || bless.regen > 0f || bless.mpRestoreRatio > 0f)) || b is LifeSeedSkill;
    }

    public static string SkillRole(SkillData d)
    {
        if (d == null) return "補助";
        if (SkillIsHeal(d)) return "回復";
        SkillLevelData lv = d.GetLevelData(1);
        return lv != null && (lv.baseDamage > 0f || lv.attackReferenceRate > 0f) ? "攻撃" : "補助";
    }

    public static Badge[] Skill(SkillData d)
    {
        if (d == null) return new Badge[0];
        string use = SkillUse(d), role = SkillRole(d);
        Badge b1 = use == "常時" ? new Badge("常", HomeKit.Passive, "常時：いつも効いている")
                 : use == "自動" ? new Badge("自", HomeKit.Auto, "自動：条件がそろうと勝手に使う")
                 : new Badge("手", HomeKit.Atk, "選んで使う：カードを押す");
        Badge b2 = role == "回復" ? new Badge("回", HomeKit.Heal, "回復")
                 : role == "攻撃" ? new Badge("攻", HomeKit.Atk, "攻撃")
                 : new Badge("補", HomeKit.Sup, "補助（強化・弱体・呼び出し）");
        SkillBase sb = Body(d);
        Badge b3 = sb != null && sb.hpCostRatio > 0f ? new Badge("HP", HomeKit.HpCol, $"HPを {Mathf.RoundToInt(sb.hpCostRatio * 100f)}% 使う")
                 : use == "常時" ? new Badge("—", HomeKit.Phy, "MPを使わない")
                 : new Badge("MP", HomeKit.MpCol, $"MP {d.mpCost}");
        return new[] { b1, b2, b3 };
    }

    // ─── アクセサリ：上げる物・効き方・開いた段 ───
    public static string AccessoryGroup(AccessoryEffectType t)
    {
        switch (t)
        {
            case AccessoryEffectType.AttackUp: case AccessoryEffectType.AttackSpeedUp: case AccessoryEffectType.RangedAttackSpeedUp:
            case AccessoryEffectType.CriticalRateUp: case AccessoryEffectType.CriticalDamageUp: case AccessoryEffectType.WeaponSlowChance:
            case AccessoryEffectType.WeaponDefDownChance: case AccessoryEffectType.LifestealRate: case AccessoryEffectType.ExplosionOnHit:
            case AccessoryEffectType.FlameTrail:
                return "攻撃";
            case AccessoryEffectType.DefenseUp: case AccessoryEffectType.HPUp: case AccessoryEffectType.DamageNullifyChance:
            case AccessoryEffectType.HPRegenPerWave: case AccessoryEffectType.HealBoost:
                return "守り";
            case AccessoryEffectType.MaxMPUp: case AccessoryEffectType.MPRecoveryUp: case AccessoryEffectType.CooldownDown:
            case AccessoryEffectType.MPCostDown:
                return "スキル";
            default: return "その他";
        }
    }

    public static string AccessoryEffectName(AccessoryEffectType t)
    {
        switch (t)
        {
            case AccessoryEffectType.AttackUp: return "攻撃力";
            case AccessoryEffectType.DefenseUp: return "防御力";
            case AccessoryEffectType.HPUp: return "最大HP";
            case AccessoryEffectType.MaxMPUp: return "最大MP";
            case AccessoryEffectType.MPRecoveryUp: return "MPの回復";
            case AccessoryEffectType.AttackSpeedUp: return "攻撃の速さ";
            case AccessoryEffectType.CriticalRateUp: return "会心率";
            case AccessoryEffectType.CriticalDamageUp: return "会心の倍率";
            case AccessoryEffectType.GoldUp: return "ゴールド";
            case AccessoryEffectType.CooldownDown: return "スキルのCT";
            case AccessoryEffectType.MPCostDown: return "スキルのMP";
            case AccessoryEffectType.WeaponSlowChance: return "遅くする確率";
            case AccessoryEffectType.WeaponDefDownChance: return "防御を下げる確率";
            case AccessoryEffectType.DamageNullifyChance: return "ダメージを無くす確率";
            case AccessoryEffectType.LifestealRate: return "吸血";
            case AccessoryEffectType.HPRegenPerWave: return "Wave開始の回復";
            case AccessoryEffectType.ExplosionOnHit: return "当たると爆発";
            case AccessoryEffectType.FlameTrail: return "弾の通った所に炎";
            case AccessoryEffectType.RangedAttackSpeedUp: return "遠距離の攻撃の速さ";
            case AccessoryEffectType.HealBoost: return "受ける回復";
            default: return t.ToString();
        }
    }

    public static string AccessoryEffectValue(AccessoryEffectType t, float v)
    {
        switch (t)
        {
            case AccessoryEffectType.AttackUp: case AccessoryEffectType.DefenseUp: case AccessoryEffectType.HPUp:
            case AccessoryEffectType.MaxMPUp: case AccessoryEffectType.HPRegenPerWave:
                return $"+{v:0}";
            case AccessoryEffectType.MPRecoveryUp: return $"+{v:0.#}/秒";
            case AccessoryEffectType.CriticalDamageUp: return $"+{v:0.#}倍";
            case AccessoryEffectType.AttackSpeedUp: case AccessoryEffectType.RangedAttackSpeedUp:
            case AccessoryEffectType.CooldownDown: case AccessoryEffectType.MPCostDown:
                return $"-{v * 100f:0}%";
            case AccessoryEffectType.FlameTrail: return "";
            case AccessoryEffectType.CriticalRateUp: case AccessoryEffectType.GoldUp: case AccessoryEffectType.LifestealRate:
            case AccessoryEffectType.HealBoost:
                return $"+{v * 100f:0}%";
            default: return $"{v * 100f:0}%";
        }
    }

    // 効き方：数（+40）・割合（+8%）・確率（12%で…）
    public static string AccessoryHow(AccessoryEffectType t)
    {
        switch (t)
        {
            case AccessoryEffectType.AttackUp: case AccessoryEffectType.DefenseUp: case AccessoryEffectType.HPUp:
            case AccessoryEffectType.MaxMPUp: case AccessoryEffectType.HPRegenPerWave: case AccessoryEffectType.MPRecoveryUp:
            case AccessoryEffectType.CriticalDamageUp:
                return "数";
            case AccessoryEffectType.WeaponSlowChance: case AccessoryEffectType.WeaponDefDownChance:
            case AccessoryEffectType.DamageNullifyChance: case AccessoryEffectType.ExplosionOnHit:
                return "率";
            default: return "％";
        }
    }

    // 上げる物の1文字（体・魔・攻・守・会・速・技・癒・他）
    public static Badge AccessoryStat(AccessoryEffectType t)
    {
        switch (t)
        {
            case AccessoryEffectType.HPUp: case AccessoryEffectType.HPRegenPerWave: return new Badge("体", HomeKit.HpCol, "体力");
            case AccessoryEffectType.MaxMPUp: case AccessoryEffectType.MPRecoveryUp: return new Badge("魔", HomeKit.MpCol, "魔力");
            case AccessoryEffectType.AttackUp: return new Badge("攻", HomeKit.Atk, "攻撃力");
            case AccessoryEffectType.DefenseUp: case AccessoryEffectType.DamageNullifyChance: return new Badge("守", HomeKit.Def, "守り");
            case AccessoryEffectType.CriticalRateUp: case AccessoryEffectType.CriticalDamageUp: return new Badge("会", HomeKit.Blood, "会心");
            case AccessoryEffectType.AttackSpeedUp: case AccessoryEffectType.RangedAttackSpeedUp: return new Badge("速", HomeKit.Near, "攻撃の速さ");
            case AccessoryEffectType.CooldownDown: case AccessoryEffectType.MPCostDown: return new Badge("技", HomeKit.Sup, "スキル（MP・CT）");
            case AccessoryEffectType.LifestealRate: case AccessoryEffectType.HealBoost: return new Badge("癒", HomeKit.Heal, "回復・吸血");
            default: return new Badge("他", HomeKit.Phy, "その他");
        }
    }

    // いちばん主な効き目（レベル1で付いている最初の効き目。無ければ基礎の数値）
    public static (string label, string value, float number, AccessoryEffectType? type) AccessoryMain(AccessoryData a, int level)
    {
        if (a == null) return ("—", "", 0f, null);
        AccessoryLevelData lv = a.GetLevelData(Mathf.Max(1, level));
        if (lv != null)
        {
            if (lv.hpBonus > 0f) return ("最大HP", $"+{lv.hpBonus:0}", lv.hpBonus, AccessoryEffectType.HPUp);
            if (lv.attackBonus > 0f) return ("攻撃力", $"+{lv.attackBonus:0}", lv.attackBonus, AccessoryEffectType.AttackUp);
            if (lv.defenseBonus > 0f) return ("防御力", $"+{lv.defenseBonus:0}", lv.defenseBonus, AccessoryEffectType.DefenseUp);
        }
        List<AccessoryUniqueEffect> effects = a.GetAllEffects(Mathf.Max(1, level));
        if (effects != null && effects.Count > 0 && effects[0] != null)
        {
            AccessoryUniqueEffect e = effects[0];
            return (AccessoryEffectName(e.effectType), AccessoryEffectValue(e.effectType, e.effectValue), e.effectValue, e.effectType);
        }
        return ("効き目なし", "", 0f, null);
    }

    public static int AccessoryOpenStages(AccessoryData a, int level)
    {
        if (a == null || a.levelData == null) return 0;
        int n = 0;
        for (int i = 0; i < a.levelData.Length; i++)
            if (a.levelData[i] != null && a.levelData[i].unlockedEffects != null && a.levelData[i].unlockedEffects.Count > 0 && i + 1 <= level) n++;
        return n;
    }

    public static int AccessoryTotalStages(AccessoryData a)
    {
        if (a == null || a.levelData == null) return 0;
        int n = 0;
        for (int i = 0; i < a.levelData.Length; i++)
            if (a.levelData[i] != null && a.levelData[i].unlockedEffects != null && a.levelData[i].unlockedEffects.Count > 0) n++;
        return n;
    }

    public static Badge[] Accessory(AccessoryData a, int level)
    {
        if (a == null) return new Badge[0];
        var main = AccessoryMain(a, level);
        Badge b1 = main.type != null ? AccessoryStat(main.type.Value) : new Badge("他", HomeKit.Phy, "その他");
        string how = main.type != null ? AccessoryHow(main.type.Value) : "数";
        Badge b2 = new Badge(how, how == "数" ? HomeKit.Near : how == "率" ? HomeKit.Blood : HomeKit.Far,
            how == "数" ? "数で上がる" : how == "率" ? "確率で起きる" : "割合で上がる");
        int open = AccessoryOpenStages(a, level), total = AccessoryTotalStages(a);
        Badge b3 = new Badge($"{open}", total > 0 && open >= total ? HomeKit.Passive : HomeKit.Auto, $"突破で開く効果 {open}/{total}");
        return new[] { b1, b2, b3 };
    }

    // ─── 刻印の玉（行に出す。メイン→サブの順。空の枠は ch が空、開いていない枠は出さない）───
    public static Color GemColor(UniqueEffectType t) => PixIcons.FamilyColor(t);   // ★ 2026-11-26 玉の絵と同じ色（系統で決まる）

    public static Badge[] WeaponGems(InventoryItem w)
    {
        if (w == null || w.weaponData == null) return new Badge[0];
        List<Badge> list = new List<Badge>();
        for (int i = 0; i < Engravings.Slots; i++)
        {
            if (!Engravings.IsOpen(w, i))
            {
                // ★ 2026-11-12 メインはまだ開いていなくても、何が付くかを薄く見せる
                if (i == Engravings.MainSlot)
                {
                    UniqueEffectType pm = Engravings.PredictMain(w);
                    string pn = Engravings.Name(pm, w.weaponData);
                    Color pc = GemColor(pm); pc.a = 0.35f;
                    list.Add(new Badge(pn.Length > 0 ? pn.Substring(0, 1) : "？", pc, $"メイン（突破{Engravings.OpenLevel(w.weaponData.rarity, i) - 1}で開く）：{pn}が付く", UIArt.GemOf(pm), pn));
                }
                continue;
            }
            UniqueEffect e = Engravings.EffectiveAt(w, i);
            if (e == null) list.Add(new Badge("", new Color(0f, 0f, 0f, 0.12f), $"{Engravings.SlotName(i)}の枠：空き", UIArt.GemEmpty, ""));
            else
            {
                string n = Engravings.Name(e.effectType, w.weaponData);
                list.Add(new Badge(n.Length > 0 ? n.Substring(0, 1) : "？", GemColor(e.effectType), $"{Engravings.SlotName(i)}：" + Engravings.Label(e, w.weaponData), UIArt.GemOf(e.effectType), n));
            }
        }
        return list.ToArray();
    }

    // 攻撃の回数（1回の物は空）。近接＝斬撃の数、遠距離＝連射の数
    public static string WeaponHits(WeaponData d)
    {
        if (d == null) return "";
        if (d.moveType == WeaponMoveType.Melee) return d.slashCount > 1 ? $"×{d.slashCount}回" : "";
        if (d.burstGrow > 0) return $"×{Mathf.Max(1, d.burstCount)}〜{Mathf.Max(1, d.burstCount) + d.burstGrow}発";   // ★ 2026-12-27 手引書
        return d.burstCount > 1 ? $"×{d.burstCount}発" : "";
    }

    // 絞り込みの札（全画面で同じ）。tab：0 武器 1 スキル 2 アクセサリ
    public static readonly string[][] Filters =
    {
        new[] { "全部", "★", "物理", "魔法", "血", "攻撃", "守り", "近接", "遠距離" },
        new[] { "全部", "★", "選んで使う", "自動", "常時", "攻撃", "回復", "補助" },
        new[] { "全部", "★", "攻撃", "守り", "スキル", "その他" },
    };

    public static bool PassFilter(object o, string filter)
    {
        if (string.IsNullOrEmpty(filter) || filter == "全部") return true;
        if (filter == "★") return FavoriteOf(o);
        if (filter == "装備中") return EquippedOf(o);
        if (o is InventoryItem w && w.weaponData != null)
        {
            WeaponData d = w.weaponData;
            switch (filter)
            {
                case "物理": return d.element == WeaponElement.Physical;
                case "魔法": return d.element == WeaponElement.Magic;
                case "血": return d.element == WeaponElement.Blood;
                case "攻撃": return d.weaponType == WeaponType.Attack;
                case "守り": return d.weaponType == WeaponType.Defense;
                case "近接": return d.moveType == WeaponMoveType.Melee;
                case "遠距離": return d.moveType != WeaponMoveType.Melee;
            }
            return true;
        }
        if (o is SkillInventoryItem s && s.skillData != null) return filter == SkillUse(s.skillData) || filter == SkillRole(s.skillData);
        if (o is AccessoryInventoryItem a && a.accessoryData != null)
        {
            var main = AccessoryMain(a.accessoryData, a.level);
            return filter == (main.type != null ? AccessoryGroup(main.type.Value) : "その他");
        }
        return true;
    }

    // ─── 行に出す数字 ───
    // 武器の理論火力（攻撃力 × 攻撃参照率）。守りの武器は基礎防御力
    public static float WeaponFirePower(InventoryItem w, int level = -1)
    {
        if (w == null || w.weaponData == null) return 0f;
        WeaponLevelData lv = w.weaponData.GetLevelData(level > 0 ? level : w.level);
        if (lv == null) return 0f;
        return AttackPowerCalc.Total(w, level) * lv.attackReferenceRate;
    }

    public static float WeaponGuard(InventoryItem w, int level = -1)
    {
        if (w == null || w.weaponData == null) return 0f;
        WeaponLevelData lv = w.weaponData.GetLevelData(level > 0 ? level : w.level);
        return lv != null ? lv.defensePower : 0f;
    }

    public static bool IsMelee(InventoryItem w) => w != null && w.weaponData != null && w.weaponData.moveType == WeaponMoveType.Melee;
    public static bool IsGuard(InventoryItem w) => w != null && w.weaponData != null && w.weaponData.weaponType == WeaponType.Defense;

    // スキルの理論火力（今の攻撃力で）
    public static float SkillPower(SkillData d, int level)
    {
        if (d == null) return 0f;
        SkillLevelData lv = d.GetLevelData(Mathf.Max(1, level));
        if (lv == null || (lv.baseDamage <= 0f && lv.attackReferenceRate <= 0f)) return 0f;
        float attack = AttackPowerCalc.Total() * PlayerSkillCaster.SkillPowerScale;
        return lv.baseDamage + attack * lv.attackReferenceRate;
    }

    public static string SkillHealText(SkillLevelData lv)
    {
        if (lv == null || (lv.baseHeal <= 0f && lv.hpReferenceRate <= 0f)) return "";
        if (lv.hpReferenceRate <= 0f) return $"{lv.baseHeal:0.#}";
        if (lv.baseHeal <= 0f) return $"HP{lv.hpReferenceRate * 100f:0}%";
        return $"{lv.baseHeal:0.#}+HP{lv.hpReferenceRate * 100f:0}%";
    }

    // ─── どの種類の物でも同じに扱う ───
    public static string NameOf(object o) => Synthesis.Describe(o).name;
    public static int LevelOf(object o) => Synthesis.Describe(o).level;
    public static Sprite IconOf(object o) => Synthesis.Describe(o).icon;
    public static int RarityOf(object o) => Synthesis.Describe(o).rarity;
    // ★ 2026-12-07 データ（WeaponData・SkillData・AccessoryData）から、持っている物を 1 つ。
    //   付けていない物を先に、その中でレベルの高い物（無ければ付けている物）。持っていなければ null
    public static object OwnedOf(object data)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null || data == null) return null;
        System.Collections.Generic.List<object> found = new System.Collections.Generic.List<object>();
        if (data is WeaponData wd) { foreach (InventoryItem i in inv.WeaponInventory) if (i != null && i.weaponData == wd) found.Add(i); }
        else if (data is SkillData sd) { foreach (SkillInventoryItem i in inv.SkillInventory) if (i != null && i.skillData == sd) found.Add(i); }
        else if (data is AccessoryData ad) { foreach (AccessoryInventoryItem i in inv.AccessoryInventory) if (i != null && i.accessoryData == ad) found.Add(i); }
        object best = null; int bestScore = int.MinValue;
        foreach (object o in found)
        {
            int score = (EquippedOf(o) ? 0 : 1000) + LevelOf(o);
            if (score > bestScore) { bestScore = score; best = o; }
        }
        return best;
    }

    // ★ 2026-12-07 NEW（手に入れてから装備の画面でまだ見ていない）。付けている物は NEW にしない
    public static bool IsNew(object o) => !EquippedOf(o) && (o is InventoryItem w ? w.isNew : o is SkillInventoryItem s ? s.isNew : o is AccessoryInventoryItem a && a.isNew);
    public static void ClearNew(object o)
    {
        if (o is InventoryItem w) w.isNew = false;
        else if (o is SkillInventoryItem s) s.isNew = false;
        else if (o is AccessoryInventoryItem a) a.isNew = false;
    }
    public static int NewCount()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return 0;
        int n = 0;
        foreach (InventoryItem i in inv.WeaponInventory) if (i != null && i.weaponData != null && IsNew(i)) n++;
        foreach (SkillInventoryItem i in inv.SkillInventory) if (i != null && i.skillData != null && IsNew(i)) n++;
        foreach (AccessoryInventoryItem i in inv.AccessoryInventory) if (i != null && i.accessoryData != null && IsNew(i)) n++;
        return n;
    }

    public static bool EquippedOf(object o) => o is InventoryItem w ? w.isEquipped : o is SkillInventoryItem s ? s.isEquipped : o is AccessoryInventoryItem a && a.isEquipped;
    public static bool FavoriteOf(object o) => o is InventoryItem w ? w.isFavorite : o is SkillInventoryItem s ? s.isFavorite : o is AccessoryInventoryItem a && a.isFavorite;
    public static bool LockedOf(object o) => o is InventoryItem w ? w.isLocked : o is SkillInventoryItem s ? s.isLocked : o is AccessoryInventoryItem a && a.isLocked;
    public static string IdOf(object o) => o is InventoryItem w ? w.uniqueId : o is SkillInventoryItem s ? s.uniqueId : o is AccessoryInventoryItem a ? a.uniqueId : "";
    public static int CapOf(object o) => o is InventoryItem ? LevelCaps.Weapon : o is SkillInventoryItem ? LevelCaps.Skill : LevelCaps.Accessory;
    public static Object DataOf(object o) => o is InventoryItem w ? w.weaponData : o is SkillInventoryItem s ? (Object)s.skillData : o is AccessoryInventoryItem a ? a.accessoryData : null;
    public static Badge[] BadgesOf(object o) =>
        o is InventoryItem w ? Weapon(w.weaponData) : o is SkillInventoryItem s ? Skill(s.skillData) : o is AccessoryInventoryItem a ? Accessory(a.accessoryData, a.level) : new Badge[0];

    public static string Mark(object o)
    {
        string m = "";
        if (EquippedOf(o)) m += "装";
        if (FavoriteOf(o)) m += "★";
        if (LockedOf(o)) m += "鍵";
        return m;
    }

    // ─── 魔王の能力（人相書き）。戦闘の外で、持ち物から数える ───
    public const float BaseHp = 400f;    // main の Player と同じ【仮：Prefab の値】
    public const float BaseMp = 70f;     // 2026-12-08 100 → 70（main の Player に合わせた。11 月に下げた時のまま 100 だった）

    public static float AccessorySum(System.Func<AccessoryLevelData, float> pick)
    {
        float sum = 0f;
        if (InventoryManager.Instance == null) return 0f;
        foreach (AccessoryInventoryItem a in InventoryManager.Instance.AccessoryInventory)
        {
            if (a == null || !a.isEquipped || a.accessoryData == null) continue;
            AccessoryLevelData lv = a.accessoryData.GetLevelData(a.level);
            if (lv != null) sum += pick(lv);
        }
        return sum;
    }

    public static float AccessoryEffectSum(AccessoryEffectType t)
    {
        float sum = 0f;
        if (InventoryManager.Instance == null) return 0f;
        foreach (AccessoryInventoryItem a in InventoryManager.Instance.AccessoryInventory)
        {
            if (a == null || !a.isEquipped || a.accessoryData == null) continue;
            foreach (AccessoryUniqueEffect e in a.accessoryData.GetAllEffects(a.level))
                if (e != null && e.effectType == t) sum += e.effectValue;
        }
        return sum;
    }

    public static float PlayerMaxHp() => BaseHp + DeathShopManager.SumEffect(DeathShopItemData.EffectType.BaseHpUp) + ChapterClearBonus.Hp
                                        + AccessorySum(l => l.hpBonus) + AccessoryEffectSum(AccessoryEffectType.HPUp);
    public static float PlayerMaxMp() => BaseMp + DeathShopManager.SumEffect(DeathShopItemData.EffectType.BaseMpUp) + ChapterClearBonus.Mp
                                        + AccessoryEffectSum(AccessoryEffectType.MaxMPUp);
    public static float PlayerAttack() => AttackPowerCalc.Total();
    public static float PlayerDefense() => AccessorySum(l => l.defenseBonus) + AccessoryEffectSum(AccessoryEffectType.DefenseUp);
    // 「30（−23%）」の形
    public static string DefenseText(float def) => def <= 0f ? "0" : $"{def:0}（−{PlayerController.DefenseCut(def) * 100f:0}%）";
    public static float PlayerCrit() => 0.1f + AccessoryEffectSum(AccessoryEffectType.CriticalRateUp);
    public static int SkillCostUsed() => InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalEquippedSkillCost() : 0;
    public static int SkillCostMax() => GameManager.SkillCostLimit;
}
