using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 刻印（武器の固有効果）の仕組み（2026-11-01 ランダム化 → 2026-11-12 作り直し。docs/ENGRAVING_PLAN.md「刻印の作り直し」）
//   ・武器1本ずつに、ランダムで付く。枠は役割で3つ：
//       メイン（弾・振りの働きを変える）1 ／ 便利（使い勝手）1 ／ サブ（数値・条件の補佐）1〜3
//     サブの数はレアリティで決まる（C・R 1／SR・SSR 2／UR 3）。限界突破のたびにレアリティが1段上がる（EffectiveRarity）ので、
//     低レアの武器も育てれば同じ枠数になる
//   ・枠が開く段（level＝限界突破の段。1＝突破0）：OpenLevel
//   ・候補は4分類（遠攻・近攻・遠防・近防）で分ける。血の武器には血だけの刻印が足される。武器の個性と重なる物は付かない（Excluded）
//   ・メインの枠は、開く前から「何が付くか」が決まっていて薄く見える（PredictMain。武器の uniqueId から決める）
//   ・付け替え（カケラ）は2章の刻印の案内から（SwapUnlocked）。同じ物のカケラ5個で付け替え
//   ・共鳴：メイン×便利、メイン×サブの決まった組み合わせで効き目が増す（Resonances）
//   ・前のセーブ（メイン1＋サブ3の並び）は Migrate で新しい並びに移す。無くなった刻印は近い物のカケラにして返す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Engravings
{
    public const int Slots = 5;             // メイン1 ＋ 便利1 ＋ サブ3
    public const int MainSlot = 0, UtilSlot = 1, SubFirst = 2, SubMax = 3;
    public const int SaveVersion = 2;       // InventoryItem.engraveVer（1＝メイン1＋サブ3の並び、2＝今の並び）
    public const float SubRate = 0.6f;      // サブの枠の効き目
    public const float FavoriteRate = 1.5f; // 得意な刻印をメインに付けた時
    // ★ 2026-11-15 カケラは共通の素材（種類ごとではない）。付け替えに要る数は枠で違う。付けられるのは一度でも手に入れた事のある刻印だけ
    public const int MainCost = 30, UtilCost = 15, SubCost = 10;
    public static int CostFor(int slot) => slot == MainSlot ? MainCost : slot == UtilSlot ? UtilCost : SubCost;

    public enum SlotKind { Main, Utility, Sub }
    public static SlotKind KindOf(int slot) => slot == MainSlot ? SlotKind.Main : slot == UtilSlot ? SlotKind.Utility : SlotKind.Sub;
    public static string SlotName(int slot) => slot == MainSlot ? "メイン" : slot == UtilSlot ? "便利" : $"サブ{slot - SubFirst + 1}";
    public static string KindName(SlotKind k) => k == SlotKind.Main ? "メイン" : k == SlotKind.Utility ? "便利" : "サブ";

    // ━━━ 4分類 ━━━
    public enum Category { RangedAttack, MeleeAttack, RangedDefense, MeleeDefense }
    public static Category CategoryOf(WeaponData w)
    {
        bool melee = w != null && w.moveType == WeaponMoveType.Melee;
        bool defense = w != null && w.weaponType == WeaponType.Defense;
        return melee ? (defense ? Category.MeleeDefense : Category.MeleeAttack) : (defense ? Category.RangedDefense : Category.RangedAttack);
    }
    public static bool IsBlood(WeaponData w) => w != null && w.element == WeaponElement.Blood;

    // ━━━ レアリティと枠 ━━━
    // 限界突破のたびにレアリティが1段上がる（C→R→SR→SSR→UR）。URより上は無い
    public static WeaponRarity EffectiveRarity(WeaponData w, int level)
    {
        if (w == null) return WeaponRarity.C;
        int r = (int)w.rarity + Mathf.Max(0, level - 1);
        return (WeaponRarity)Mathf.Min(r, (int)WeaponRarity.UR);
    }
    public static WeaponRarity EffectiveRarity(InventoryItem item) => item != null ? EffectiveRarity(item.weaponData, item.level) : WeaponRarity.C;

    // サブの枠の数（レアリティで決まる）
    public static int SubCount(WeaponRarity r) => r >= WeaponRarity.UR ? 3 : r >= WeaponRarity.SR ? 2 : 1;

    // 枠が開く段（元のレアリティで）。便利は最初から。
    //   メイン：C・R は突破1（段2）、SR 以上は最初から
    //   サブ1：UR は段2、ほかは段3　サブ2：UR は段4、ほかは段5　サブ3：段5（誰でも段5で UR 相当）
    public static int OpenLevel(WeaponRarity baseRarity, int slot)
    {
        switch (slot)
        {
            case UtilSlot: return 1;
            case MainSlot: return baseRarity >= WeaponRarity.SR ? 1 : 2;
            case SubFirst: return baseRarity >= WeaponRarity.UR ? 2 : 3;
            case SubFirst + 1: return baseRarity >= WeaponRarity.UR ? 4 : 5;
            default: return 5;
        }
    }

    // その枠がその武器に「ある」か（サブはレアリティの数まで）
    public static bool SlotExists(WeaponData w, int level, int slot)
    {
        if (slot < 0 || slot >= Slots) return false;
        if (slot < SubFirst) return true;
        return slot - SubFirst < SubCount(EffectiveRarity(w, level));
    }
    public static bool SlotExists(InventoryItem item, int slot) => item != null && SlotExists(item.weaponData, item.level, slot);

    // ━━━ 付け替えが使えるか（2026-11-01）━━━
    public const string TutorialId = "ch2_engrave_guide";
    public static bool SwapUnlocked => TutorialProgress.IsCompleted(TutorialId) || StoryProgress.ClearedChapters >= 2;
    public const string LockedMessage = "刻印の付け替えは、2章を進めると使えるようになる";

    // 中身の無い刻印（effectType が None）は null にそろえる
    static void Normalize(InventoryItem item)
    {
        if (item == null) return;
        if (item.engravings == null || item.engravings.Length != Slots) item.engravings = Resize(item.engravings);
        for (int i = 0; i < Slots; i++)
            if (item.engravings[i] != null && item.engravings[i].effectType == UniqueEffectType.None) item.engravings[i] = null;
        // ★ 2026-11-13 追い撃ちを3割→5割に変えた。前のセーブの値を上げる
        for (int i = 0; i < Slots; i++)
            if (item.engravings[i] != null && item.engravings[i].effectType == UniqueEffectType.FollowShot && item.engravings[i].effectValue < 0.5f) item.engravings[i].effectValue = 0.5f;
    }

    public static bool IsOpen(InventoryItem item, int slot)
    {
        if (item == null || item.weaponData == null || slot < 0 || slot >= Slots) return false;
        Normalize(item);
        if (item.engravings[slot] != null) return true;   // 付いていれば開いている（引き継ぎ・前のセーブ）
        if (!SlotExists(item, slot)) return false;
        return OpenLevel(item.weaponData.rarity, slot) <= item.level;
    }

    // 開いている枠の数
    public static int OpenSlots(InventoryItem item)
    {
        int n = 0;
        for (int i = 0; i < Slots; i++) if (IsOpen(item, i)) n++;
        return n;
    }

    // ━━━ 種類の分け方 ━━━
    public static bool IsMain(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.Penetrate: case UniqueEffectType.Chain: case UniqueEffectType.FollowShot: case UniqueEffectType.SideShot:
            case UniqueEffectType.Retarget: case UniqueEffectType.ShieldBreak: case UniqueEffectType.Stock: case UniqueEffectType.QuickDraw:
            case UniqueEffectType.Overkill: case UniqueEffectType.SlashWave: case UniqueEffectType.ExtraSlash: case UniqueEffectType.MissRecover:
            case UniqueEffectType.Focus: case UniqueEffectType.Stance: case UniqueEffectType.Devour: case UniqueEffectType.DoubleGuard:
            case UniqueEffectType.Riposte: case UniqueEffectType.ChainBlock:
            case UniqueEffectType.Retribution: case UniqueEffectType.BloodPact: case UniqueEffectType.BloodFrenzy: case UniqueEffectType.BloodContract:
                return true;
        }
        return false;
    }
    public static bool IsUtility(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.ReverseOrbit: case UniqueEffectType.WideOrbit: case UniqueEffectType.FastOrbit: case UniqueEffectType.RangeUp:
            case UniqueEffectType.StepIn: case UniqueEffectType.RapidFire: case UniqueEffectType.Intercept: case UniqueEffectType.AimFar:
            case UniqueEffectType.AimWeak: case UniqueEffectType.AimBig: case UniqueEffectType.AimShooter: case UniqueEffectType.PreferBigBullet:
            case UniqueEffectType.PreferNearBullet:
                return true;
        }
        return false;
    }
    public static bool IsAim(UniqueEffectType t) =>
        t == UniqueEffectType.AimFar || t == UniqueEffectType.AimWeak || t == UniqueEffectType.AimBig || t == UniqueEffectType.AimShooter;
    public static bool IsBloodOnly(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.Retribution: case UniqueEffectType.BloodPact: case UniqueEffectType.BloodFrenzy: case UniqueEffectType.BloodContract:
            case UniqueEffectType.BloodThrift: case UniqueEffectType.BloodReturn: case UniqueEffectType.BloodRecover: case UniqueEffectType.BloodHaste:
                return true;
        }
        return false;
    }
    // 刻印から引退した物（敵の武器のデータには残る。プレイヤーの武器には付かない）
    public static bool IsRetired(UniqueEffectType t) =>
        t == UniqueEffectType.TripleShot || t == UniqueEffectType.Bounce || t == UniqueEffectType.Reflect || t == UniqueEffectType.Boomerang || t == UniqueEffectType.MultiLock;
    // 引退した刻印のカケラ・付いていた物を、近い物に替える
    public static UniqueEffectType Replacement(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.TripleShot: return UniqueEffectType.SideShot;
            case UniqueEffectType.Bounce: return UniqueEffectType.Chain;
            case UniqueEffectType.Reflect: return UniqueEffectType.Riposte;
            case UniqueEffectType.Boomerang: return UniqueEffectType.Retarget;
            case UniqueEffectType.MultiLock: return UniqueEffectType.DoubleGuard;
            default: return t;
        }
    }
    public static SlotKind KindOfType(UniqueEffectType t) => IsMain(t) ? SlotKind.Main : IsUtility(t) ? SlotKind.Utility : SlotKind.Sub;

    // ━━━ 候補（4分類 × 枠）━━━
    static readonly UniqueEffectType[] MainRA = { UniqueEffectType.Penetrate, UniqueEffectType.Chain, UniqueEffectType.FollowShot, UniqueEffectType.SideShot, UniqueEffectType.Retarget, UniqueEffectType.ShieldBreak, UniqueEffectType.Stock, UniqueEffectType.QuickDraw };
    static readonly UniqueEffectType[] MainMA = { UniqueEffectType.Overkill, UniqueEffectType.Chain, UniqueEffectType.SlashWave, UniqueEffectType.ExtraSlash, UniqueEffectType.MissRecover, UniqueEffectType.ShieldBreak, UniqueEffectType.Focus, UniqueEffectType.Stance };
    static readonly UniqueEffectType[] MainRD = { UniqueEffectType.Chain, UniqueEffectType.Devour, UniqueEffectType.DoubleGuard, UniqueEffectType.Retarget, UniqueEffectType.Riposte };
    static readonly UniqueEffectType[] MainMD = { UniqueEffectType.Overkill, UniqueEffectType.ChainBlock, UniqueEffectType.ExtraSlash, UniqueEffectType.MissRecover, UniqueEffectType.Riposte, UniqueEffectType.Stance };
    static readonly UniqueEffectType[] UtilAll = { UniqueEffectType.ReverseOrbit, UniqueEffectType.WideOrbit, UniqueEffectType.FastOrbit };
    static readonly UniqueEffectType[] UtilRanged = { UniqueEffectType.RangeUp };
    static readonly UniqueEffectType[] UtilMelee = { UniqueEffectType.StepIn };
    static readonly UniqueEffectType[] UtilAttack = { UniqueEffectType.RapidFire, UniqueEffectType.AimFar, UniqueEffectType.AimWeak, UniqueEffectType.AimBig, UniqueEffectType.AimShooter };
    static readonly UniqueEffectType[] UtilDefense = { UniqueEffectType.Intercept, UniqueEffectType.PreferBigBullet, UniqueEffectType.PreferNearBullet };
    static readonly UniqueEffectType[] SubAll = { UniqueEffectType.Desperation, UniqueEffectType.CastSpeed, UniqueEffectType.Sync };
    static readonly UniqueEffectType[] SubAttack = { UniqueEffectType.Lifesteal, UniqueEffectType.SlowEnemy, UniqueEffectType.DefenseDown, UniqueEffectType.CritUp, UniqueEffectType.FirstStrike, UniqueEffectType.Finisher, UniqueEffectType.AntiShooter, UniqueEffectType.ManaOnHit, UniqueEffectType.GoldOnHit };
    static readonly UniqueEffectType[] SubRangedAttack = { UniqueEffectType.Explosion, UniqueEffectType.BulletSizeUp, UniqueEffectType.Homing };
    static readonly UniqueEffectType[] SubRangedDefense = { UniqueEffectType.BulletSizeUp, UniqueEffectType.Homing, UniqueEffectType.Persist, UniqueEffectType.Tenacity };
    static readonly UniqueEffectType[] SubDefense = { UniqueEffectType.Bulwark, UniqueEffectType.HealGuard, UniqueEffectType.BlockStack, UniqueEffectType.Stasis, UniqueEffectType.Repel, UniqueEffectType.ManaOnBlock };
    static readonly UniqueEffectType[] BloodMainAttack = { UniqueEffectType.BloodFrenzy, UniqueEffectType.BloodContract };
    static readonly UniqueEffectType[] BloodMainDefense = { UniqueEffectType.Retribution, UniqueEffectType.BloodPact, UniqueEffectType.BloodContract };
    static readonly UniqueEffectType[] BloodSubAll = { UniqueEffectType.BloodThrift, UniqueEffectType.BloodReturn, UniqueEffectType.BloodHaste };
    static readonly UniqueEffectType[] BloodSubAttack = { UniqueEffectType.BloodRecover };

    // その武器のその枠に付けられる刻印（付かない物は外した後）
    public static List<UniqueEffectType> PoolFor(WeaponData w, int slot) => PoolFor(w, KindOf(slot));
    public static List<UniqueEffectType> PoolFor(WeaponData w, SlotKind kind)
    {
        List<UniqueEffectType> list = new List<UniqueEffectType>();
        if (w == null) return list;
        Category c = CategoryOf(w);
        bool ranged = c == Category.RangedAttack || c == Category.RangedDefense;
        bool attack = c == Category.RangedAttack || c == Category.MeleeAttack;
        bool blood = IsBlood(w);
        switch (kind)
        {
            case SlotKind.Main:
                list.AddRange(c == Category.RangedAttack ? MainRA : c == Category.MeleeAttack ? MainMA : c == Category.RangedDefense ? MainRD : MainMD);
                if (blood) list.AddRange(attack ? BloodMainAttack : BloodMainDefense);
                break;
            case SlotKind.Utility:
                list.AddRange(UtilAll);
                list.AddRange(ranged ? UtilRanged : UtilMelee);
                list.AddRange(attack ? UtilAttack : UtilDefense);
                break;
            default:
                list.AddRange(SubAll);
                if (attack) { list.AddRange(SubAttack); if (ranged) list.AddRange(SubRangedAttack); }
                else { list.AddRange(SubDefense); if (ranged) list.AddRange(SubRangedDefense); }
                if (blood) { list.AddRange(BloodSubAll); if (attack) list.AddRange(BloodSubAttack); }
                break;
        }
        list.RemoveAll(t => Excluded(w, t));
        return list;
    }

    // 付かない刻印：武器の仕組みの欄から自動で外す物 ＋ WeaponData.excludedEngravings ＋ 名前の表（docs/WEAPON_128_TALLY.md）
    public static bool Excluded(WeaponData w, UniqueEffectType t)
    {
        if (w == null) return false;
        if (w.excludedEngravings != null && w.excludedEngravings.Contains(t)) return true;
        if (ByName.TryGetValue(w.weaponName ?? "", out UniqueEffectType[] arr) && System.Array.IndexOf(arr, t) >= 0) return true;
        bool multiShot = w.spreadCount > 1 || w.burstCount > 1 || w.bigShotEvery > 0 || w.twinTargetShot || w.everyThirdShot;
        bool placed = w.placeGuardSeconds > 0f || w.laneGuardSeconds > 0f || w.barrierPanels > 0 || w.chainWall || w.laneFlow || w.placeGuardTrap;
        bool surround = w.ringGuardCount > 0 || w.orbitLapGuard || w.twinOrbitGuard || w.floatingOrb || w.grindOrbitRadius > 0f;
        bool wideSweep = w.spinRounds > 0 || w.allAroundStrike || w.lineSweep > 0f;
        int targets = w.levelData != null && w.levelData.Length > 0 && w.levelData[0] != null ? w.levelData[0].maxTargetCount : 0;
        switch (t)
        {
            case UniqueEffectType.Penetrate: return w.alwaysPierce;
            case UniqueEffectType.Chain: return w.windJumps > 0 || w.lightningJumps > 0 || w.linkCount > 0 || (w.weaponType == WeaponType.Defense && (placed || wideSweep || w.burstGuardRadius > 0f || w.splitGuardCount > 0));
            case UniqueEffectType.FollowShot: case UniqueEffectType.SideShot: return multiShot || w.pincerShot || w.fragmentCount > 0;
            case UniqueEffectType.Retarget: return w.boomerangFlight || w.spreadCount > 1 || w.fragmentCount > 0 || w.fallFromAbove || w.skyBoltRadius > 0f || w.missPlaceSeconds > 0f || (w.weaponType == WeaponType.Defense && (placed || surround));
            case UniqueEffectType.Stock: case UniqueEffectType.QuickDraw: case UniqueEffectType.RapidFire: return w.idleChargeMax > 1f || w.growHits > 0;
            case UniqueEffectType.ShieldBreak: return w.fallFromAbove || w.ignoreGuard;
            case UniqueEffectType.Overkill: return wideSweep || targets >= 6;
            case UniqueEffectType.SlashWave: return w.lineSweep > 0f || w.impactShockRadius > 0f || w.releaseShockwave > 0f;
            case UniqueEffectType.MissRecover: return w.chargeToStrike > 0 || (w.weaponType == WeaponType.Defense && (placed || surround));
            case UniqueEffectType.Focus: return wideSweep || w.twinStrike || w.mirrorTwin || targets >= 4;
            case UniqueEffectType.Stance: return w.rampPerHit > 0f || w.grindSeconds > 0f;
            case UniqueEffectType.Devour: return surround;
            case UniqueEffectType.DoubleGuard: return placed || surround || w.burstGuardRadius > 0f;
            case UniqueEffectType.Homing: return w.strongHoming > 0f || w.fallFromAbove || w.skyBoltRadius > 0f;
            case UniqueEffectType.AimFar: case UniqueEffectType.AimWeak: case UniqueEffectType.AimBig: case UniqueEffectType.AimShooter:
                return w.targetPriority != TargetPriority.Nearest || w.targetStrongest || w.skyBoltRadius > 0f || w.starfallAll;
            case UniqueEffectType.Persist: return !(placed || surround || w.spinGuardSeconds > 0f);   // 置く・巡る守りにだけ
            case UniqueEffectType.Tenacity: return placed;
        }
        return false;
    }

    // 名前の表（docs/WEAPON_128_TALLY.md「付かない刻印」の欄。仕組みの欄から自動で外せない物）
    static readonly Dictionary<string, UniqueEffectType[]> ByName = new Dictionary<string, UniqueEffectType[]>
    {
        ["結晶の杖"] = new[] { UniqueEffectType.RapidFire, UniqueEffectType.QuickDraw, UniqueEffectType.Stock },
        ["魔導書"] = new[] { UniqueEffectType.Retarget },
        ["神樹穿ち"] = new[] { UniqueEffectType.Retarget, UniqueEffectType.Homing },
        ["鉱石の杖"] = new[] { UniqueEffectType.Retarget },
        ["影双刃"] = new[] { UniqueEffectType.SideShot },
        ["雷鹿の角杖"] = new[] { UniqueEffectType.AimFar, UniqueEffectType.AimWeak, UniqueEffectType.AimBig, UniqueEffectType.AimShooter, UniqueEffectType.Retarget, UniqueEffectType.Homing },
        ["流星の魔導書"] = new[] { UniqueEffectType.ShieldBreak },
        ["星光の魔杖"] = new[] { UniqueEffectType.AimFar, UniqueEffectType.AimWeak, UniqueEffectType.AimBig, UniqueEffectType.AimShooter, UniqueEffectType.Retarget, UniqueEffectType.Homing, UniqueEffectType.SideShot },
        ["千年樹の大剣"] = new[] { UniqueEffectType.Focus },
        ["両刃投げ斧"] = new[] { UniqueEffectType.Retarget },
        ["大鷲の羽矢"] = new[] { UniqueEffectType.Homing },
    };

    public static bool Allowed(WeaponData w, int slot, UniqueEffectType t) => PoolFor(w, slot).Contains(t);

    // 武器の得意な刻印：元のデータで最初のレベルに付いていた物（最大2つ。今の候補にある物だけ）
    public static List<UniqueEffectType> Favorites(WeaponData w)
    {
        List<UniqueEffectType> f = new List<UniqueEffectType>();
        if (w == null || w.levelData == null) return f;
        foreach (WeaponLevelData l in w.levelData)
        {
            if (l == null || l.uniqueEffects == null) continue;
            foreach (UniqueEffect e in l.uniqueEffects)
            {
                if (e == null || e.effectType == UniqueEffectType.None) continue;
                UniqueEffectType t = Replacement(e.effectType);
                if (!f.Contains(t) && f.Count < 2 && !Excluded(w, t)) f.Add(t);
            }
            if (f.Count > 0) break;
        }
        return f;
    }

    public static bool IsFavorite(WeaponData w, UniqueEffectType t) => Favorites(w).Contains(t);

    // ━━━ 刻印の決まった強さ（付け替え・ランダムで付く時の値）━━━
    //   effectValue の意味は種類ごと（Label を見る）。duration は秒
    public static UniqueEffect Default(UniqueEffectType t)
    {
        UniqueEffect e = new UniqueEffect { effectType = t, effectValue = 1f, duration = 3f };
        switch (t)
        {
            case UniqueEffectType.Explosion: e.effectValue = 1.3f; break;
            case UniqueEffectType.Lifesteal: e.effectValue = 0.1f; break;
            case UniqueEffectType.SlowEnemy: e.effectValue = 0.6f; e.duration = 2f; break;
            case UniqueEffectType.DefenseDown: e.effectValue = 0.35f; e.duration = 3f; break;
            case UniqueEffectType.BulletSizeUp: e.effectValue = 1.4f; break;
            case UniqueEffectType.ExtraSlash: e.effectValue = 1f; break;
            case UniqueEffectType.Chain: e.effectValue = 1f; e.duration = 0.5f; break;        // 1回・5割
            case UniqueEffectType.Homing: e.effectValue = 3f; break;
            case UniqueEffectType.FollowShot: e.effectValue = 0.5f; break;
            case UniqueEffectType.SideShot: e.effectValue = 0.3f; break;
            case UniqueEffectType.Retarget: e.effectValue = 1f; break;
            case UniqueEffectType.ShieldBreak: e.effectValue = 2f; break;
            case UniqueEffectType.Stock: e.effectValue = 3f; e.duration = 1.5f; break;        // 上限3発・1.5倍の時間
            case UniqueEffectType.QuickDraw: e.effectValue = 0.5f; break;                      // 短縮の上限
            case UniqueEffectType.Overkill: e.effectValue = 1f; break;
            case UniqueEffectType.SlashWave: e.effectValue = 0.3f; break;
            case UniqueEffectType.MissRecover: e.effectValue = 1f; break;
            case UniqueEffectType.Focus: e.effectValue = 1.3f; break;
            case UniqueEffectType.Stance: e.effectValue = 1.5f; break;
            case UniqueEffectType.Devour: e.effectValue = 0.3f; break;
            case UniqueEffectType.DoubleGuard: e.effectValue = 0.5f; break;
            case UniqueEffectType.Riposte: e.effectValue = 0.2f; e.duration = 3f; break;      // +2割・上限3重ね
            case UniqueEffectType.ChainBlock: e.effectValue = 1f; break;
            case UniqueEffectType.ReverseOrbit: e.effectValue = 1f; break;
            case UniqueEffectType.WideOrbit: e.effectValue = 1.25f; break;
            case UniqueEffectType.FastOrbit: e.effectValue = 1.25f; break;
            case UniqueEffectType.RangeUp: e.effectValue = 1.2f; break;
            case UniqueEffectType.StepIn: e.effectValue = 1.3f; break;
            case UniqueEffectType.RapidFire: e.effectValue = 0.85f; break;                      // 間隔の倍率
            case UniqueEffectType.Intercept: e.effectValue = 1.3f; break;
            case UniqueEffectType.CritUp: e.effectValue = 0.05f; break;
            case UniqueEffectType.FirstStrike: e.effectValue = 0.2f; break;
            case UniqueEffectType.Finisher: e.effectValue = 0.25f; break;
            case UniqueEffectType.AntiShooter: e.effectValue = 0.2f; break;
            case UniqueEffectType.ManaOnHit: e.effectValue = 1f; break;                         // MP
            case UniqueEffectType.GoldOnHit: e.effectValue = 2f; break;                         // ゴールド（当たるたび 1/4）
            case UniqueEffectType.Desperation: e.effectValue = 0.3f; break;                     // HP0で+3割
            case UniqueEffectType.CastSpeed: e.effectValue = 0.08f; break;
            case UniqueEffectType.Sync: e.effectValue = 0.1f; break;
            case UniqueEffectType.Bulwark: e.effectValue = 1f; break;                           // 倍率 +1
            case UniqueEffectType.HealGuard: e.effectValue = 0.02f; break;                      // 最大HPの2%
            case UniqueEffectType.Persist: e.effectValue = 1.3f; break;
            case UniqueEffectType.BlockStack: e.effectValue = 0.08f; e.duration = 3f; break;   // 1重ね+8%・3秒で戻る
            case UniqueEffectType.Tenacity: e.effectValue = 0.3f; break;
            case UniqueEffectType.Stasis: e.effectValue = 0.5f; e.duration = 1.2f; break;
            case UniqueEffectType.Repel: e.effectValue = 1.5f; break;
            case UniqueEffectType.ManaOnBlock: e.effectValue = 1f; break;
            case UniqueEffectType.Retribution: e.effectValue = 1f; break;
            case UniqueEffectType.BloodPact: e.effectValue = 0.3f; break;
            case UniqueEffectType.BloodFrenzy: e.effectValue = 0.1f; e.duration = 6f; break;
            case UniqueEffectType.BloodContract: e.effectValue = 1.5f; break;
            case UniqueEffectType.BloodThrift: e.effectValue = 0.3f; break;
            case UniqueEffectType.BloodReturn: e.effectValue = 0.3f; break;
            case UniqueEffectType.BloodRecover: e.effectValue = 0.5f; break;
            case UniqueEffectType.BloodHaste: e.effectValue = 0.3f; e.duration = 2f; break;
            // 引退した物（敵のデータ用）
            case UniqueEffectType.Bounce: e.effectValue = 3f; break;
            case UniqueEffectType.Boomerang: e.effectValue = 8f; break;
        }
        return e;
    }

    static UniqueEffect Copy(UniqueEffect e) => e == null ? null : new UniqueEffect { effectType = e.effectType, effectValue = e.effectValue, duration = e.duration };

    // ━━━ ランダムで付ける ━━━
    // 開いているのに空の枠を埋める（手に入れた時・強化で枠が開いた時）。何個付けたかを返す
    public static int FillOpenSlots(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return 0;
        Normalize(item);
        int added = 0;
        for (int i = 0; i < Slots; i++)
        {
            if (item.engravings[i] != null || !IsOpen(item, i)) continue;
            UniqueEffectType t = Roll(item, i);
            if (t == UniqueEffectType.None) continue;
            item.engravings[i] = Default(t);
            added++;
        }
        item.engraveInit = true;
        item.engraveVer = SaveVersion;
        return added;
    }

    static UniqueEffect[] Resize(UniqueEffect[] src)
    {
        UniqueEffect[] a = new UniqueEffect[Slots];
        if (src != null) for (int i = 0; i < src.Length && i < Slots; i++) a[i] = src[i];
        return a;
    }

    // その枠に付ける物をくじで決める。得意な物は3倍出やすい。同じ武器にもう付いている物は避ける（全部付いていれば避けない）
    //   メインの枠は、武器の uniqueId から決まる（開く前から「何が付くか」を薄く見せるため。PredictMain と同じ物が付く）
    static UniqueEffectType Roll(InventoryItem item, int slot)
    {
        List<UniqueEffectType> pool = PoolFor(item.weaponData, slot);
        if (pool.Count == 0) return UniqueEffectType.None;
        List<UniqueEffectType> fav = Favorites(item.weaponData);
        List<UniqueEffectType> cand = pool.FindAll(t => !Has(item, t));
        if (cand.Count == 0) cand = pool;
        float total = 0f;
        foreach (UniqueEffectType t in cand) total += Weight(t, fav, item.weaponData);
        float r = (slot == MainSlot ? Seeded01(item.uniqueId) : Random.value) * total;
        foreach (UniqueEffectType t in cand)
        {
            r -= Weight(t, fav, item.weaponData);
            if (r <= 0f) return t;
        }
        return cand[cand.Count - 1];
    }

    // 得意は3倍、血の武器の血だけの刻印は2倍
    static float Weight(UniqueEffectType t, List<UniqueEffectType> fav, WeaponData w) => fav.Contains(t) ? 3f : (IsBloodOnly(t) ? 2f : 1f);

    static float Seeded01(string id)
    {
        if (string.IsNullOrEmpty(id)) return Random.value;
        int h = 17;
        foreach (char c in id) h = unchecked(h * 31 + c);
        return new System.Random(h).Next(0, 10000) / 10000f;
    }

    // まだ開いていないメインの枠に、開いた時に付く刻印（薄く見せる用）。もう付いていればそれ
    public static UniqueEffectType PredictMain(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return UniqueEffectType.None;
        Normalize(item);
        if (item.engravings[MainSlot] != null) return item.engravings[MainSlot].effectType;
        return Roll(item, MainSlot);
    }

    public static bool Has(InventoryItem item, UniqueEffectType t)
    {
        if (item?.engravings == null) return false;
        foreach (UniqueEffect e in item.engravings) if (e != null && e.effectType == t) return true;
        return false;
    }

    // 前のセーブ（刻印の保存が無い武器）：その時に付いていた刻印を、役割の合う枠へ引き継ぐ
    public static void Inherit(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return;
        item.engravings = new UniqueEffect[Slots];
        WeaponLevelData lv = item.weaponData.GetLevelData(item.level);
        if (lv != null && lv.uniqueEffects != null)
            foreach (UniqueEffect e in lv.uniqueEffects)
            {
                if (e == null || e.effectType == UniqueEffectType.None) continue;
                Place(item, Copy(e));
            }
        FillOpenSlots(item);
    }

    // 刻印を役割の合う空き枠へ置く（引退した物は近い物に替える。候補に無い物は置かない）
    static bool Place(InventoryItem item, UniqueEffect e)
    {
        if (e == null) return false;
        e.effectType = Replacement(e.effectType);
        if (Has(item, e.effectType)) return false;
        SlotKind k = KindOfType(e.effectType);
        if (!PoolFor(item.weaponData, k).Contains(e.effectType)) return false;
        if (k == SlotKind.Main) { if (item.engravings[MainSlot] == null) { item.engravings[MainSlot] = Default(e.effectType); return true; } return false; }
        if (k == SlotKind.Utility) { if (item.engravings[UtilSlot] == null) { item.engravings[UtilSlot] = Default(e.effectType); return true; } return false; }
        for (int i = SubFirst; i < Slots; i++)
            if (item.engravings[i] == null) { item.engravings[i] = e; return true; }
        return false;
    }

    // ★ 2026-11-12 前の並び（メイン1＋サブ3、engraveVer 1）を今の並び（メイン・便利・サブ3）に移す。
    //   無くなった刻印は近い物のカケラ1個にして返す。付いていた枠が今の枠の数より多ければ、余った分もカケラに
    public static void Migrate(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return;
        if (item.engraveVer >= SaveVersion) { Normalize(item); return; }
        UniqueEffect[] old = item.engravings ?? new UniqueEffect[0];
        item.engravings = new UniqueEffect[Slots];
        for (int i = 0; i < old.Length; i++)
        {
            UniqueEffect e = old[i];
            if (e == null || e.effectType == UniqueEffectType.None) continue;
            UniqueEffectType t = Replacement(e.effectType);
            UniqueEffect c = IsRetired(e.effectType) ? Default(t) : Copy(e);
            if (!Place(item, c)) { Learn(t); AddShards(1); }
        }
        item.engraveVer = SaveVersion;
        FillOpenSlots(item);
    }

    // 手に入れた時・読み込んだ時に呼ぶ（まだ刻印を決めていなければランダムで付ける。古い並びなら移す）
    public static void EnsureRolled(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return;
        if (!item.engraveInit) FillOpenSlots(item);
        else if (item.engraveVer < SaveVersion) Migrate(item);
        else if (OpenSlots(item) > Filled(item)) FillOpenSlots(item);   // 強化で枠が開いた
    }

    static int Filled(InventoryItem item)
    {
        int n = 0;
        if (item.engravings != null) foreach (UniqueEffect e in item.engravings) if (e != null) n++;
        return n;
    }

    // ━━━ カケラ ━━━
    // ★ 2026-11-15 共通の素材にした（前は刻印の種類ごとに数えていて、サブの刻印がほとんど集まらなかった）。
    //   ・分解・材料：付いていた刻印 1 つにつき 1 個（種類は関係ない）
    //   ・付け替え：サブ 10・便利 15・メイン 30 個。前に付いていた刻印は 1 個になって戻る
    //   ・付けられるのは「手に入れた事のある刻印」だけ（持っている武器に付いている物・付いていた物。known）
    static int shards;
    static readonly HashSet<UniqueEffectType> known = new HashSet<UniqueEffectType>();
    public static System.Action OnFragmentsChanged;

    public static int Shards => shards;
    public static int TotalFragments => shards;

    public static void AddShards(int n)
    {
        if (n == 0) return;
        shards = Mathf.Max(0, shards + n);
        OnFragmentsChanged?.Invoke();
    }

    public static void Learn(UniqueEffectType t)
    {
        t = Replacement(t);
        if (t != UniqueEffectType.None) known.Add(t);
    }

    public static void Learn(InventoryItem item)
    {
        if (item?.engravings == null) return;
        foreach (UniqueEffect e in item.engravings) if (e != null) Learn(e.effectType);
    }

    // 今持っている武器に付いている刻印を「手に入れた事がある」に入れる（付け替えの一覧を出す前に呼ぶ）
    public static void LearnOwned()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return;
        foreach (InventoryItem i in inv.WeaponInventory) Learn(i);
    }

    public static bool IsKnown(UniqueEffectType t) => known.Contains(Replacement(t));

    // 武器を分解・材料にした時：付いている刻印1つにつきカケラ1個。もらった数を返す（種類ごと。今は合計だけ使う）
    public static Dictionary<UniqueEffectType, int> Salvage(InventoryItem item)
    {
        Dictionary<UniqueEffectType, int> got = new Dictionary<UniqueEffectType, int>();
        if (item?.engravings == null) return got;
        foreach (UniqueEffect e in item.engravings)
        {
            if (e == null || e.effectType == UniqueEffectType.None) continue;
            UniqueEffectType t = Replacement(e.effectType);
            got[t] = (got.TryGetValue(t, out int n) ? n : 0) + 1;
            Learn(t);
            AddShards(1);
        }
        return got;
    }

    public static string SalvageText(Dictionary<UniqueEffectType, int> got)
    {
        if (got == null || got.Count == 0) return "";
        int total = 0;
        foreach (var kv in got) total += kv.Value;
        return $"刻印のカケラ +{total}";
    }

    // カケラで付け替える。前に付いていた刻印はカケラ1個になって戻る
    public static bool SetFromFragments(InventoryItem item, int slot, UniqueEffectType t)
    {
        if (!SwapUnlocked) return false;
        if (item == null || !IsOpen(item, slot) || !Allowed(item.weaponData, slot, t)) return false;
        Learn(item);
        if (!IsKnown(t) || shards < CostFor(slot)) return false;
        AddShards(-CostFor(slot));
        UniqueEffect old = item.engravings[slot];
        if (old != null && old.effectType != UniqueEffectType.None) AddShards(1);
        item.engravings[slot] = Default(t);
        Sound.Play(Sound.UiUpgrade);
        return true;
    }

    // セーブ：共通のカケラの数と、手に入れた事のある刻印。前の「種類ごとのカケラ」の欄は空にする
    public static void WriteSave(SaveData data)
    {
        data.engraveShards = shards;
        data.engraveKnown = new List<int>();
        foreach (UniqueEffectType t in known) data.engraveKnown.Add((int)t);
        data.engraveFragTypes = new List<int>();
        data.engraveFragCounts = new List<int>();
    }

    // 読み込み：前のセーブの種類ごとのカケラは、合計の数をそのまま共通のカケラにして、その種類は「手に入れた事がある」に入れる
    public static void ReadSave(SaveData data)
    {
        shards = 0; known.Clear();
        if (data != null)
        {
            shards = Mathf.Max(0, data.engraveShards);
            if (data.engraveKnown != null) foreach (int t in data.engraveKnown) Learn((UniqueEffectType)t);
            if (data.engraveFragTypes != null && data.engraveFragCounts != null)
                for (int i = 0; i < data.engraveFragTypes.Count && i < data.engraveFragCounts.Count; i++)
                {
                    if (data.engraveFragCounts[i] <= 0) continue;
                    shards += data.engraveFragCounts[i];
                    Learn((UniqueEffectType)data.engraveFragTypes[i]);
                }
        }
        OnFragmentsChanged?.Invoke();
    }

    public static void ClearFragments() { shards = 0; known.Clear(); OnFragmentsChanged?.Invoke(); }

    // ━━━ 共鳴（メイン × 便利、メイン × サブ）━━━
    public class Resonance
    {
        public UniqueEffectType main, sub;
        public string name, desc;
        public System.Action<UniqueEffect, UniqueEffect> apply;   // (メインの効き目, 相手の効き目) を書き換える
    }

    public static readonly Resonance[] Resonances =
    {
        new Resonance { main = UniqueEffectType.Chain, sub = UniqueEffectType.Explosion, name = "連鎖する火", desc = "連鎖した先でも爆発する",
            apply = (m, s) => m.carry = true },
        new Resonance { main = UniqueEffectType.Chain, sub = UniqueEffectType.Lifesteal, name = "巡る血", desc = "連鎖した先でも吸血する",
            apply = (m, s) => m.carry = true },
        new Resonance { main = UniqueEffectType.Penetrate, sub = UniqueEffectType.DefenseDown, name = "鎧通し", desc = "防御ダウンが1.5倍",
            apply = (m, s) => s.effectValue = Mathf.Min(0.9f, s.effectValue * 1.5f) },
        new Resonance { main = UniqueEffectType.Retarget, sub = UniqueEffectType.Homing, name = "迷わぬ矢", desc = "追尾が1.5倍強く",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.FollowShot, sub = UniqueEffectType.Finisher, name = "追い討ち", desc = "止めの威力+が1.5倍",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.SideShot, sub = UniqueEffectType.BulletSizeUp, name = "三つの大弾", desc = "弾がさらに大きく（+50%）",
            apply = (m, s) => s.effectValue = 1f + (s.effectValue - 1f) * 1.5f + 0.5f },
        new Resonance { main = UniqueEffectType.QuickDraw, sub = UniqueEffectType.AimWeak, name = "狙い澄まし", desc = "早撃ちの短縮の上限が6割に",
            apply = (m, s) => m.effectValue = Mathf.Max(m.effectValue, 0.6f) },
        new Resonance { main = UniqueEffectType.Stock, sub = UniqueEffectType.RangeUp, name = "遠い備え", desc = "ストックの上限 +1",
            apply = (m, s) => m.effectValue += 1f },
        new Resonance { main = UniqueEffectType.ShieldBreak, sub = UniqueEffectType.AntiShooter, name = "盾も弾も", desc = "対弾の威力+が1.5倍",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.Overkill, sub = UniqueEffectType.Finisher, name = "余さず斬る", desc = "止めの威力+が1.5倍",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.SlashWave, sub = UniqueEffectType.StepIn, name = "踏み込む波", desc = "斬撃波の威力が1.5倍",
            apply = (m, s) => m.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.Focus, sub = UniqueEffectType.CritUp, name = "一点の会心", desc = "会心率+が2倍",
            apply = (m, s) => s.effectValue *= 2f },
        new Resonance { main = UniqueEffectType.Stance, sub = UniqueEffectType.WideOrbit, name = "構えの間合い", desc = "構えの上限が1.8倍に",
            apply = (m, s) => m.effectValue = Mathf.Max(m.effectValue, 1.8f) },
        new Resonance { main = UniqueEffectType.ExtraSlash, sub = UniqueEffectType.Lifesteal, name = "斬って吸う", desc = "吸血が1.5倍",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.ExtraSlash, sub = UniqueEffectType.DefenseDown, name = "削り斬り", desc = "防御ダウンの時間が2倍",
            apply = (m, s) => s.duration *= 2f },
        new Resonance { main = UniqueEffectType.Devour, sub = UniqueEffectType.Tenacity, name = "喰らって粘る", desc = "粘りで残るHPが5割に",
            apply = (m, s) => s.effectValue = Mathf.Max(s.effectValue, 0.5f) },
        new Resonance { main = UniqueEffectType.DoubleGuard, sub = UniqueEffectType.PreferBigBullet, name = "大弾二重", desc = "二重の1発がHP6割ずつに",
            apply = (m, s) => m.effectValue = Mathf.Max(m.effectValue, 0.6f) },
        new Resonance { main = UniqueEffectType.Riposte, sub = UniqueEffectType.FastOrbit, name = "返礼の舞", desc = "返礼の上乗せが+3割に",
            apply = (m, s) => m.effectValue = Mathf.Max(m.effectValue, 0.3f) },
        new Resonance { main = UniqueEffectType.ChainBlock, sub = UniqueEffectType.Stasis, name = "続け止め", desc = "静止の時間が2倍",
            apply = (m, s) => s.duration *= 2f },
        new Resonance { main = UniqueEffectType.MissRecover, sub = UniqueEffectType.Intercept, name = "取り逃がさず", desc = "払い直しが2回まで",
            apply = (m, s) => m.effectValue = Mathf.Max(m.effectValue, 2f) },
        new Resonance { main = UniqueEffectType.Retribution, sub = UniqueEffectType.Bulwark, name = "堅き報復", desc = "報復のダメージが1.5倍",
            apply = (m, s) => m.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.BloodFrenzy, sub = UniqueEffectType.BloodRecover, name = "血に酔う", desc = "血の回収が8割に",
            apply = (m, s) => s.effectValue = Mathf.Max(s.effectValue, 0.8f) },
        new Resonance { main = UniqueEffectType.BloodContract, sub = UniqueEffectType.BloodThrift, name = "契約の節約", desc = "血の節約が4割に",
            apply = (m, s) => s.effectValue = Mathf.Max(s.effectValue, 0.4f) },
    };

    public static Resonance Find(UniqueEffectType main, UniqueEffectType sub)
    {
        foreach (Resonance r in Resonances) if (r.main == main && r.sub == sub) return r;
        return null;
    }

    // 今の武器で効いている共鳴（便利・サブの枠ごとに1つまで）
    public static List<(Resonance r, int subSlot)> ActiveResonances(InventoryItem item)
    {
        List<(Resonance, int)> list = new List<(Resonance, int)>();
        if (item?.engravings == null || item.engravings.Length < Slots || item.engravings[MainSlot] == null) return list;
        for (int i = 1; i < Slots; i++)
        {
            if (item.engravings[i] == null) continue;
            Resonance r = Find(item.engravings[MainSlot].effectType, item.engravings[i].effectType);
            if (r != null) list.Add((r, i));
        }
        return list;
    }

    // ━━━ 戦闘で使う効き目 ━━━
    //   サブは60%（種類ごとに意味が違うので、それぞれの数え方で弱める）。便利は100%。メインの得意な物は1.5倍。共鳴を掛ける
    public static List<UniqueEffect> Effective(InventoryItem item)
    {
        List<UniqueEffect> list = new List<UniqueEffect>();
        if (item?.engravings == null) return list;
        Normalize(item);
        UniqueEffect main = null;
        for (int i = 0; i < Slots; i++)
        {
            UniqueEffect src = item.engravings[i];
            if (src == null || src.effectType == UniqueEffectType.None) continue;
            UniqueEffect e = Copy(src);
            if (i == MainSlot)
            {
                if (IsFavorite(item.weaponData, e.effectType)) Scale(e, FavoriteRate);
                main = e;
            }
            else if (i >= SubFirst) Scale(e, SubRate);
            list.Add(e);
        }
        if (main != null)
            foreach (var (r, slot) in ActiveResonances(item))
            {
                UniqueEffect sub = list.Find(x => x.effectType == item.engravings[slot].effectType && x != main);
                if (sub != null) r.apply(main, sub);
            }
        return list;
    }

    // 効き目を rate 倍にする（1より大きければ強く、小さければ弱く）。意味が種類で違うので分ける
    public static void Scale(UniqueEffect e, float rate)
    {
        if (e == null || Mathf.Approximately(rate, 1f)) return;
        switch (e.effectType)
        {
            // 「割合・量」をそのまま倍にする物
            case UniqueEffectType.Lifesteal: case UniqueEffectType.DefenseDown: case UniqueEffectType.Explosion:
            case UniqueEffectType.FollowShot: case UniqueEffectType.SideShot: case UniqueEffectType.SlashWave: case UniqueEffectType.Devour:
            case UniqueEffectType.Riposte: case UniqueEffectType.CritUp: case UniqueEffectType.FirstStrike: case UniqueEffectType.Finisher:
            case UniqueEffectType.AntiShooter: case UniqueEffectType.ManaOnHit: case UniqueEffectType.GoldOnHit: case UniqueEffectType.Desperation:
            case UniqueEffectType.CastSpeed: case UniqueEffectType.Sync: case UniqueEffectType.Bulwark: case UniqueEffectType.HealGuard:
            case UniqueEffectType.BlockStack: case UniqueEffectType.Tenacity: case UniqueEffectType.ManaOnBlock: case UniqueEffectType.Retribution:
            case UniqueEffectType.BloodPact: case UniqueEffectType.BloodFrenzy: case UniqueEffectType.BloodThrift: case UniqueEffectType.BloodReturn:
            case UniqueEffectType.BloodRecover: case UniqueEffectType.BloodHaste: case UniqueEffectType.Repel:
                e.effectValue *= rate; break;
            // 「1からの伸び」を倍にする物
            case UniqueEffectType.BulletSizeUp: case UniqueEffectType.Focus: case UniqueEffectType.Stance: case UniqueEffectType.Persist:
            case UniqueEffectType.WideOrbit: case UniqueEffectType.FastOrbit: case UniqueEffectType.RangeUp: case UniqueEffectType.StepIn:
            case UniqueEffectType.Intercept: case UniqueEffectType.ShieldBreak: case UniqueEffectType.BloodContract:
                e.effectValue = 1f + Mathf.Max(0f, e.effectValue - 1f) * rate; break;
            // 「遅くする分」「短くする分」を倍にする物
            case UniqueEffectType.SlowEnemy: case UniqueEffectType.Stasis:
                e.effectValue = 1f - Mathf.Clamp01((1f - e.effectValue) * rate); break;
            case UniqueEffectType.RapidFire:
                e.effectValue = 1f - Mathf.Clamp01((1f - e.effectValue) * rate); break;
            case UniqueEffectType.QuickDraw:
                e.effectValue = Mathf.Clamp(e.effectValue * rate, 0f, 0.8f); break;
            // 回数の物
            case UniqueEffectType.Chain: case UniqueEffectType.Bounce: case UniqueEffectType.Homing: case UniqueEffectType.ExtraSlash:
            case UniqueEffectType.Stock: case UniqueEffectType.MissRecover: case UniqueEffectType.DoubleGuard:
                if (e.effectType == UniqueEffectType.DoubleGuard) break;
                e.effectValue = Mathf.Max(1f, Mathf.Round(e.effectValue * rate)); break;
            // ON/OFF の物（貫通・狙い直し・余力・逆回り・狙い…）は変えない
        }
    }

    // 連鎖した弾に渡す刻印（共鳴「連鎖する火」など：連鎖そのもの以外を引き継ぐ。無ければ何も付けない）
    public static List<UniqueEffect> ForChain(List<UniqueEffect> effects)
    {
        List<UniqueEffect> list = new List<UniqueEffect>();
        if (effects == null) return list;
        bool carry = false;
        foreach (UniqueEffect e in effects) if (e != null && e.effectType == UniqueEffectType.Chain && e.carry) carry = true;
        if (!carry) return list;
        foreach (UniqueEffect e in effects) if (e != null && e.effectType != UniqueEffectType.Chain) list.Add(e);
        return list;
    }

    // ━━━ 名前・説明 ━━━
    //   連鎖・返礼・構え・盾砕き・余力・狙い直し・空振り返し・斬撃+1 は分類で呼び名が変わる（Name(t, w)）
    public static string Name(UniqueEffectType t) => Name(t, null);
    public static string Name(UniqueEffectType t, WeaponData w)
    {
        Category c = w != null ? CategoryOf(w) : Category.RangedAttack;
        bool defense = c == Category.RangedDefense || c == Category.MeleeDefense;
        bool melee = c == Category.MeleeAttack || c == Category.MeleeDefense;
        switch (t)
        {
            case UniqueEffectType.TripleShot: return "3連射";
            case UniqueEffectType.Penetrate: return "貫通";
            case UniqueEffectType.Explosion: return "爆発";
            case UniqueEffectType.Lifesteal: return "吸血";
            case UniqueEffectType.SlowEnemy: return "鈍足";
            case UniqueEffectType.DefenseDown: return "防御ダウン";
            case UniqueEffectType.BulletSizeUp: return "弾サイズ";
            case UniqueEffectType.ExtraSlash: return defense ? "二枚払い" : "斬撃+1";
            case UniqueEffectType.Chain: return "連鎖";
            case UniqueEffectType.Homing: return "追尾";
            case UniqueEffectType.Bounce: return "跳弾";
            case UniqueEffectType.Reflect: return "反射";
            case UniqueEffectType.Boomerang: return "ブーメラン";
            case UniqueEffectType.MultiLock: return "複数ロック";
            case UniqueEffectType.FollowShot: return "追い撃ち";
            case UniqueEffectType.SideShot: return "副弾";
            case UniqueEffectType.Retarget: return defense ? "追い消し" : "狙い直し";
            case UniqueEffectType.ShieldBreak: return melee ? "盾割り" : "盾砕き";
            case UniqueEffectType.Stock: return "ストック";
            case UniqueEffectType.QuickDraw: return "早撃ち";
            case UniqueEffectType.Overkill: return defense ? "余力払い" : "余力斬り";
            case UniqueEffectType.SlashWave: return "斬撃波";
            case UniqueEffectType.MissRecover: return defense ? "払い直し" : "空振り返し";
            case UniqueEffectType.Focus: return "一点集中";
            case UniqueEffectType.Stance: return "構え";
            case UniqueEffectType.Devour: return "喰らい";
            case UniqueEffectType.DoubleGuard: return "二重";
            case UniqueEffectType.Riposte: return "返礼";
            case UniqueEffectType.ChainBlock: return "続け払い";
            case UniqueEffectType.ReverseOrbit: return "逆回り";
            case UniqueEffectType.WideOrbit: return "広い軌道";
            case UniqueEffectType.FastOrbit: return "速い公転";
            case UniqueEffectType.RangeUp: return "射程アップ";
            case UniqueEffectType.StepIn: return "踏み込み";
            case UniqueEffectType.RapidFire: return "連射アップ";
            case UniqueEffectType.Intercept: return "先回り";
            case UniqueEffectType.AimFar: return "遠狙い";
            case UniqueEffectType.AimWeak: return "弱狙い";
            case UniqueEffectType.AimBig: return "大狙い";
            case UniqueEffectType.AimShooter: return "弾狙い";
            case UniqueEffectType.PreferBigBullet: return "大弾優先";
            case UniqueEffectType.PreferNearBullet: return "近弾優先";
            case UniqueEffectType.CritUp: return "会心";
            case UniqueEffectType.FirstStrike: return "初撃";
            case UniqueEffectType.Finisher: return "止め";
            case UniqueEffectType.AntiShooter: return "対弾";
            case UniqueEffectType.ManaOnHit: return "魔力の吸収";
            case UniqueEffectType.GoldOnHit: return "金運";
            case UniqueEffectType.Desperation: return "背水";
            case UniqueEffectType.CastSpeed: return "詠唱の加速";
            case UniqueEffectType.Sync: return "同調";
            case UniqueEffectType.Bulwark: return "堅守";
            case UniqueEffectType.HealGuard: return "癒しの守り";
            case UniqueEffectType.Persist: return "持続";
            case UniqueEffectType.BlockStack: return "連防";
            case UniqueEffectType.Tenacity: return "粘り";
            case UniqueEffectType.Stasis: return "静止";
            case UniqueEffectType.Repel: return "反発";
            case UniqueEffectType.ManaOnBlock: return "守りの吸収";
            case UniqueEffectType.Retribution: return "報復";
            case UniqueEffectType.BloodPact: return "血の盟約";
            case UniqueEffectType.BloodFrenzy: return "血の昂り";
            case UniqueEffectType.BloodContract: return "血の契約";
            case UniqueEffectType.BloodThrift: return "血の節約";
            case UniqueEffectType.BloodReturn: return "血の還元";
            case UniqueEffectType.BloodRecover: return "血の回収";
            case UniqueEffectType.BloodHaste: return "血の加速";
            default: return "なし";
        }
    }

    public static string Desc(UniqueEffectType t) => Desc(t, null);
    public static string Desc(UniqueEffectType t, WeaponData w)
    {
        Category c = w != null ? CategoryOf(w) : Category.RangedAttack;
        bool defense = c == Category.RangedDefense || c == Category.MeleeDefense;
        bool melee = c == Category.MeleeAttack || c == Category.MeleeDefense;
        switch (t)
        {
            case UniqueEffectType.TripleShot: return "一度に3発撃つ";
            case UniqueEffectType.Penetrate: return "敵を倒した時、余った攻撃力を弾に持ち越して貫き続ける。倒せなければ止まる";
            case UniqueEffectType.Explosion: return "当たった所で爆発し、まわりの敵にもダメージ";
            case UniqueEffectType.Lifesteal: return "与えたダメージの一部だけHPが回復する";
            case UniqueEffectType.SlowEnemy: return "当てた敵の動きを遅くする";
            case UniqueEffectType.DefenseDown: return "当てた敵の防御を下げる";
            case UniqueEffectType.BulletSizeUp: return defense ? "守りの弾が大きくなり、消せる範囲が広がる" : "弾が大きくなり、当てやすくなる";
            case UniqueEffectType.ExtraSlash: return defense ? "払う回数が1回増える。増えた一振りは防ぐ力7割" : "振る回数が1回増える。増えた一振りは威力7割";
            case UniqueEffectType.Chain: return defense ? "敵の弾を消した時、守りの弾が残りのHPで近くの別の弾へ跳び、もう1つ消しに行く" : melee ? "当てた時、近くの敵1体へ5割の威力の斬撃が飛ぶ" : "当てた時、近くの敵1体へ5割の威力で1回跳ぶ";
            case UniqueEffectType.Homing: return defense ? "守りの弾がわずかに弾を追う" : "弾がわずかに曲がって敵を追う";
            case UniqueEffectType.Bounce: return "弾が敵に当たってはね返り、次の敵に当たる";
            case UniqueEffectType.Reflect: return "敵の弾をはね返す";
            case UniqueEffectType.Boomerang: return "弾が手元に戻ってきて、帰りも当たる";
            case UniqueEffectType.MultiLock: return "何体もの敵を同時に狙う";
            case UniqueEffectType.FollowShot: return "撃った少し後に、5割の威力の弾をもう1発同じ敵へ";
            case UniqueEffectType.SideShot: return "撃つたびに、3割の威力の弾を左右斜めに1発ずつ同時に出す";
            case UniqueEffectType.Retarget: return defense ? "狙った弾を外した守りの弾が、1回だけ近くの別の弾へ向き直る" : "外した弾が射程の終わりで1回だけ、いちばん近い敵へ向き直る";
            case UniqueEffectType.ShieldBreak: return melee ? "相手の盾に受け止められた時、盾に対して攻撃力2倍で削り、抜けた分は半分で当たる" : "敵の守りの弾と相殺する時だけ、弾の力を2倍で削り合う。抜けた分は半分で当たる";
            case UniqueEffectType.Stock: return "敵がいない間、1.5倍の時間をかけて弾をためる（上限3発）。ためた弾はすぐ続けて撃てる";
            case UniqueEffectType.QuickDraw: return "同じ敵を狙い続けるほど次の発射が早くなる（短縮は上限5割）。敵が変わると戻る";
            case UniqueEffectType.Overkill: return defense ? "一振りで弾を消して防ぐ力が余った時、届く範囲の別の弾も消す" : "一振りで敵を倒した時、余った攻撃力を届く範囲の次の敵に渡す";
            case UniqueEffectType.SlashWave: return "振るたびに3割の威力の斬撃波が前方へ飛ぶ。届かない敵にも当たる";
            case UniqueEffectType.MissRecover: return defense ? "迎えに行った弾を取り逃がした時、1回だけ次の弾へ向き直る" : "空振りした直後、待ちなしでもう一度振る（1回だけ）";
            case UniqueEffectType.Focus: return "一振りで当たる敵を1体に絞り、そのかわり威力1.3倍";
            case UniqueEffectType.Stance: return defense ? "弾を払わない間、届く範囲が徐々に広がる（上限1.5倍）。払うと戻る" : "攻撃しない間、届く距離が徐々に広がる（上限1.5倍）。攻撃すると戻る";
            case UniqueEffectType.Devour: return "相殺に勝った時、消した弾のHPの3割を守りの弾のHPに足す。消すほど長持ち";
            case UniqueEffectType.DoubleGuard: return "守りの弾を一度に2発出す。HPは半分ずつで、別々の弾を狙う";
            case UniqueEffectType.Riposte: return "敵の弾を消すたびに「返礼」が1重ね（全部の攻撃武器で共有、上限3）。攻撃武器が1発撃つたびに1重ね消費し、その1発が+2割";
            case UniqueEffectType.ChainBlock: return "弾を消した一振りの直後、余った防ぐ力で近くの別の弾へもう一振り";
            case UniqueEffectType.ReverseOrbit: return "この武器だけ逆向きに回る（同じ武器を2本持つと交差して死角が減る）";
            case UniqueEffectType.WideOrbit: return "公転の半径が広がる";
            case UniqueEffectType.FastOrbit: return "公転が速くなる";
            case UniqueEffectType.RangeUp: return "弾の届く距離が伸びる";
            case UniqueEffectType.StepIn: return "感知した敵（弾）へ飛んでいける距離が伸びる";
            case UniqueEffectType.RapidFire: return "発射（振り）の間隔が短くなる";
            case UniqueEffectType.Intercept: return "弾を迎えに行く速さが上がる";
            case UniqueEffectType.AimFar: return "いちばん遠い敵を狙う";
            case UniqueEffectType.AimWeak: return "HPがいちばん低い敵を狙う";
            case UniqueEffectType.AimBig: return "HPがいちばん多い（大きい）敵を狙う";
            case UniqueEffectType.AimShooter: return "弾を撃ってくる敵を先に狙う";
            case UniqueEffectType.PreferBigBullet: return "いちばん強い（攻撃力の高い）敵の弾から消す";
            case UniqueEffectType.PreferNearBullet: return "自分にいちばん近い敵の弾から消す";
            case UniqueEffectType.CritUp: return "会心が出やすくなる";
            case UniqueEffectType.FirstStrike: return "HPが満タンの敵に威力+";
            case UniqueEffectType.Finisher: return "HPが3割以下の敵に威力+";
            case UniqueEffectType.AntiShooter: return "弾を撃つ敵に威力+";
            case UniqueEffectType.ManaOnHit: return "当てるとMPが少し回復";
            case UniqueEffectType.GoldOnHit: return "当てるとゴールドが手に入ることがある";
            case UniqueEffectType.Desperation: return defense ? "自分のHPが低いほど防ぐ力+" : "自分のHPが低いほど威力+";
            case UniqueEffectType.CastSpeed: return "スキルのクールタイムが短くなる";
            case UniqueEffectType.Sync: return defense ? "同じ属性の武器を他に持っていると防ぐ力+" : "同じ属性の武器を他に持っていると威力+";
            case UniqueEffectType.Bulwark: return "守りの倍率+";
            case UniqueEffectType.HealGuard: return "弾を消すと少し回復";
            case UniqueEffectType.Persist: return "置く・巡る守りが残る時間が伸びる";
            case UniqueEffectType.BlockStack: return "続けて弾を消すほど防ぐ力が上がる（重ね上限5。しばらく消さないと戻る）";
            case UniqueEffectType.Tenacity: return "守りの弾がHPを使い切る時、1回だけHP3割で持ちこたえる";
            case UniqueEffectType.Stasis: return "弾を消した時、その周りの敵の弾が短い間遅くなる";
            case UniqueEffectType.Repel: return "弾を消した時、近くの敵を少し押し返す";
            case UniqueEffectType.ManaOnBlock: return "弾を消すたびにMPが少し回復";
            case UniqueEffectType.Retribution: return "消した攻撃弾のHP（攻撃力）の分のダメージを、撃った敵に直接与える";
            case UniqueEffectType.BloodPact: return "弾を消した時、消した弾のHPの3割を自分のHPに戻す";
            case UniqueEffectType.BloodFrenzy: return "敵を倒すたびに威力が1割上がる（上限5）。6秒倒せないと重ねが全部消える";
            case UniqueEffectType.BloodContract: return defense ? "払うHPが2倍になるかわりに防ぐ力1.5倍" : "払うHPが2倍になるかわりに威力1.5倍";
            case UniqueEffectType.BloodThrift: return "払うHPが減る";
            case UniqueEffectType.BloodReturn: return "払ったHPの一部がMPになる";
            case UniqueEffectType.BloodRecover: return "倒した時、その一撃で払ったHPの一部が戻る";
            case UniqueEffectType.BloodHaste: return "HPを払った直後、公転と発射（振り）が短い間速くなる";
            default: return "";
        }
    }

    // 数値つきの短い説明（効き目を計算した後の値で）
    public static string Label(UniqueEffect e) => Label(e, null);
    public static string Label(UniqueEffect e, WeaponData w)
    {
        if (e == null) return "";
        string n = Name(e.effectType, w);
        float v = e.effectValue;
        switch (e.effectType)
        {
            case UniqueEffectType.Explosion: return $"{n}　半径 {v:0.#}";
            case UniqueEffectType.Lifesteal: return $"{n}　ダメージの {v * 100:0}%";
            case UniqueEffectType.SlowEnemy: return $"{n}　速さ -{(1f - v) * 100:0}% / {e.duration:0.#}秒";
            case UniqueEffectType.DefenseDown: return $"{n}　{v * 100:0}% / {e.duration:0.#}秒";
            case UniqueEffectType.BulletSizeUp: return $"{n}　{v:0.#}倍";
            case UniqueEffectType.ExtraSlash: return $"{n}　+{v:0}回（7割）";
            case UniqueEffectType.Chain: return $"{n}　{v:0}回・{e.duration * 100:0}%";
            case UniqueEffectType.Homing: return $"{n}　強さ {v:0.#}";
            case UniqueEffectType.Bounce: return $"{n}　{v:0}回";
            case UniqueEffectType.FollowShot: case UniqueEffectType.SideShot: case UniqueEffectType.SlashWave: return $"{n}　威力 {v * 100:0}%";
            case UniqueEffectType.ShieldBreak: return $"{n}　{v:0.#}倍で削る";
            case UniqueEffectType.Stock: return $"{n}　上限 {v:0}発";
            case UniqueEffectType.QuickDraw: return $"{n}　最大 -{v * 100:0}%";
            case UniqueEffectType.Focus: return $"{n}　威力 {v:0.##}倍";
            case UniqueEffectType.Stance: return $"{n}　上限 {v:0.##}倍";
            case UniqueEffectType.Devour: return $"{n}　{v * 100:0}%";
            case UniqueEffectType.DoubleGuard: return $"{n}　HP {v * 100:0}%ずつ";
            case UniqueEffectType.Riposte: return $"{n}　+{v * 100:0}% / 重ね {e.duration:0}";
            case UniqueEffectType.MissRecover: return $"{n}　{v:0}回";
            case UniqueEffectType.WideOrbit: case UniqueEffectType.FastOrbit: case UniqueEffectType.RangeUp: case UniqueEffectType.StepIn:
            case UniqueEffectType.Intercept: case UniqueEffectType.Persist: case UniqueEffectType.BloodContract: return $"{n}　{v:0.##}倍";
            case UniqueEffectType.RapidFire: return $"{n}　間隔 -{(1f - v) * 100:0}%";
            case UniqueEffectType.CritUp: return $"{n}　+{v * 100:0}%";
            case UniqueEffectType.FirstStrike: case UniqueEffectType.Finisher: case UniqueEffectType.AntiShooter: case UniqueEffectType.Sync: return $"{n}　威力 +{v * 100:0}%";
            case UniqueEffectType.Desperation: return $"{n}　最大 +{v * 100:0}%";
            case UniqueEffectType.ManaOnHit: case UniqueEffectType.ManaOnBlock: return $"{n}　MP +{v:0.#}";
            case UniqueEffectType.GoldOnHit: return $"{n}　+{v:0} G";
            case UniqueEffectType.CastSpeed: return $"{n}　-{v * 100:0}%";
            case UniqueEffectType.Bulwark: return $"{n}　倍率 +{v:0.#}";
            case UniqueEffectType.HealGuard: return $"{n}　最大HPの {v * 100:0.#}%";
            case UniqueEffectType.BlockStack: return $"{n}　1重ね +{v * 100:0}%";
            case UniqueEffectType.Tenacity: return $"{n}　HP {v * 100:0}%で残る";
            case UniqueEffectType.Stasis: return $"{n}　速さ -{(1f - v) * 100:0}% / {e.duration:0.#}秒";
            case UniqueEffectType.Repel: return $"{n}　強さ {v:0.#}";
            case UniqueEffectType.Retribution: return $"{n}　弾HPの {v * 100:0}%";
            case UniqueEffectType.BloodPact: case UniqueEffectType.BloodThrift: case UniqueEffectType.BloodReturn: case UniqueEffectType.BloodRecover: return $"{n}　{v * 100:0}%";
            case UniqueEffectType.BloodFrenzy: return $"{n}　1重ね +{v * 100:0}% / {e.duration:0}秒";
            case UniqueEffectType.BloodHaste: return $"{n}　+{v * 100:0}% / {e.duration:0.#}秒";
            default: return n;
        }
    }

    // その枠の効き目（表示用。共鳴も掛けた値）
    public static UniqueEffect EffectiveAt(InventoryItem item, int slot)
    {
        if (item?.engravings == null || slot < 0 || slot >= Slots || item.engravings[slot] == null) return null;
        List<UniqueEffect> all = Effective(item);
        int k = 0;
        for (int i = 0; i < slot; i++) if (item.engravings[i] != null && item.engravings[i].effectType == item.engravings[slot].effectType) k++;
        foreach (UniqueEffect e in all)
            if (e.effectType == item.engravings[slot].effectType && k-- == 0) return e;
        return null;
    }

    // 枠の説明（画面用）
    public static string SlotCaption(int slot) => slot == MainSlot ? "メイン（100%）" : slot == UtilSlot ? "便利（100%）" : $"サブ{slot - SubFirst + 1}（{SubRate * 100f:0}%）";
}
