using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 5章（学問の大陸）のスキル10個を作り、敵に持たせる（2026-11-02。数値はすべて【仮】）
//   「Tools/スキル/5章のスキルを作って敵に持たせる」（5章を作成のメニューからも呼ぶ）
//   仕組み（Battle/Skills/Chapter5/）：沈黙・消散・氷結の詠唱＝AreaDebuffSkill、連唱・詠唱連鎖・魔力の泉＝ChantSkills、
//   魔力反射＝ManaReflectSkill、剣術一斉攻撃・一斉射撃＝WeaponVolleySkill、満ち欠け＝WaxingWaningSkill
//   2章から移した物：小さな灯（使い魔の梟）・葉の守り（反射の研究者）
public static class Chapter5SkillsMenu
{
    static readonly Color Violet = new Color(0.65f, 0.45f, 0.9f, 0.9f);

    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.Silence, file = "Silence", name = "沈黙", component = typeof(AreaDebuffSkill),
            description = "狙った所の範囲の敵は、6秒スキルを使えない（敵が使うと、こちらが6秒スキルを使えない。詠唱の間に倒す）",
            setup = s => { AreaDebuffSkill a = (AreaDebuffSkill)s; a.kind = AreaDebuffSkill.Kind.Silence; a.radius = 2.2f; a.distance = 4f; a.seconds = 6f; },
            rarity = 1, cost = 10, cooldown = Same(20), mp = Mp(25), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "沈黙の司書" }, enemyCooldown = 13, firstUse = 3, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.Dispel, file = "Dispel", name = "消散", component = typeof(AreaDebuffSkill),
            description = "狙った所の範囲の敵の強化・結界・シールドを消す（敵が使うと、こちらの強化・シールドが消える）",
            setup = s => { AreaDebuffSkill a = (AreaDebuffSkill)s; a.kind = AreaDebuffSkill.Kind.Dispel; a.radius = 2.4f; a.distance = 4f; },
            rarity = 1, cost = 10, cooldown = Same(16), mp = Mp(20), range = Up(1, 1.2f),
            enemies = new[] { "解呪師" }, enemyCooldown = 12, firstUse = 3, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.FreezingChant, file = "FreezingChant", name = "氷結の詠唱", component = typeof(AreaDebuffSkill),
            description = "狙った所の範囲の敵を2秒凍らせる（凍った敵は動かず攻撃もしない。ボスは遅くなるだけ）。敵が使うと、ゆっくり飛ぶ詠唱の弾が届いた所で武器が2秒凍る。魔法の守りで弾を消す",
            setup = s => { AreaDebuffSkill a = (AreaDebuffSkill)s; a.kind = AreaDebuffSkill.Kind.Freeze; a.radius = 2.0f; a.distance = 4f; a.freezeSeconds = 2f; a.boltSpeed = 4f; },
            rarity = 2, cost = 14, cooldown = Same(22), mp = Mp(35), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "氷結の術士" }, enemyCooldown = 14, firstUse = 4, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.DoubleChant, file = "DoubleChant", name = "連唱", component = typeof(DoubleChantSkill),
            description = "次に使うスキルが2回続けて出る（MPは1回分）。12秒の間に使う（敵が使うと、次のスキルが2回来る。沈黙・消散で止める）",
            setup = s => { ((DoubleChantSkill)s).seconds = 12f; },
            rarity = 2, cost = 14, cooldown = Same(30), mp = Mp(30), duration = Up(1, 1.3f),
            enemies = new[] { "詠唱の研究者" }, enemyCooldown = 16, firstUse = 2 },
        new Def { type = SkillType.ChantChain, file = "ChantChain", name = "詠唱連鎖", component = typeof(ChantChainSkill),
            description = "常時：スキルを使うたびに、ほかのスキルの待ち時間が2秒縮む（敵が持つと、周りの仲間のスキルが早く回る。先に倒す）",
            setup = s => { ChantChainSkill c = (ChantChainSkill)s; c.reduce = 2f; c.allyRadius = 4f; },
            rarity = 2, cost = 12, cooldown = Same(0), mp = Mp(0),
            enemies = new[] { "詠唱の研究者" }, enemyCooldown = 10, firstUse = 1 },
        new Def { type = SkillType.ManaSpring, file = "ManaSpring", name = "魔力の泉", component = typeof(ManaSpringSkill),
            description = "常時：MPが満タンの間、攻撃 ×1.15（敵が持つと、周りの仲間がいつも少し強い）",
            setup = s => { ManaSpringSkill m = (ManaSpringSkill)s; m.power = 1.15f; m.allyRadius = 4f; },
            rarity = 1, cost = 10, cooldown = Same(0), mp = Mp(0),
            enemies = new[] { "魔力の研究者" }, enemyCooldown = 10, firstUse = 1 },
        new Def { type = SkillType.ManaReflect, file = "ManaReflect", name = "魔力反射", component = typeof(ManaReflectSkill),
            description = "自動：近づく敵の魔法の弾を1発跳ね返す（敵が使うと、こちらの魔法の弾が1発返ってくる。物理で攻める）",
            setup = s => { ((ManaReflectSkill)s).watchRadius = 2.2f; },
            rarity = 1, cost = 10, cooldown = Same(12), mp = Mp(0),
            enemies = new[] { "反射の研究者" }, enemyCooldown = 9, firstUse = 2 },
        new Def { type = SkillType.SwordVolley, file = "SwordVolley", name = "剣術一斉攻撃", component = typeof(WeaponVolleySkill),
            description = "自動：近くに敵が3体以上いる時、近接の武器が射程・間隔を無視して一斉に1回攻撃（敵が使うと、周りの近接の敵が一斉に斬る。守りの武器で受ける）",
            setup = s => { WeaponVolleySkill v = (WeaponVolleySkill)s; v.mode = WeaponVolleySkill.Mode.Melee; v.count = 3; v.nearRadius = 3f; v.allyRadius = 5f; },
            rarity = 1, cost = 12, cooldown = Same(14), mp = Mp(15),
            enemies = new[] { "剣術の門下生" }, enemyCooldown = 11, firstUse = 3 },
        new Def { type = SkillType.GunVolley, file = "GunVolley", name = "一斉射撃", component = typeof(WeaponVolleySkill),
            description = "自動：奥に敵が3体以上いる時、遠距離の武器が一斉に1回撃つ（敵が使うと、周りの遠距離の敵が一斉に撃つ。守りの武器で受ける）",
            setup = s => { WeaponVolleySkill v = (WeaponVolleySkill)s; v.mode = WeaponVolleySkill.Mode.Ranged; v.count = 3; v.farFrom = 4f; v.allyRadius = 5f; },
            rarity = 1, cost = 12, cooldown = Same(14), mp = Mp(15),
            enemies = new[] { "射撃の門下生" }, enemyCooldown = 11, firstUse = 3 },
        new Def { type = SkillType.WaxingWaning, file = "WaxingWaning", name = "満ち欠け", component = typeof(WaxingWaningSkill),
            description = "使うたびに「満月」（8秒、攻撃×1.4）と「新月」（8秒、受けるダメージ−40%）が入れ替わる",
            setup = s => { WaxingWaningSkill w = (WaxingWaningSkill)s; w.seconds = 8f; w.power = 1.4f; w.taken = 0.6f; w.moonSprite = k.Fx("crescent_emblem"); },
            rarity = 3, cost = 16, cooldown = Same(20), mp = Mp(30), duration = Up(1, 1.3f),
            enemies = new[] { "人工精霊の少女", "人工精霊の少女（第2段階）" }, enemyCooldown = 14, firstUse = 4, steal = 0.1f },
    };

    static readonly string[] Enemies =
    {
        "王国の兵（剣）", "王国の兵（槍）", "王国の兵（盾）", "王国の兵（弓）", "学院の学生（炎）", "学院の学生（氷）", "学院の研究者", "上級の学生", "学院の守衛",
        "騎士", "僧侶の冒険者", "重装の冒険者", "沈黙の司書", "解呪師", "氷結の術士", "詠唱の研究者", "魔力の研究者", "反射の研究者", "剣術の門下生", "射撃の門下生",
        "使い魔の梟", "冒険者の剣士", "冒険者の魔法使い", "冒険者の僧侶", "冒険者の重装", "騎士団長", "人工精霊の少女", "人工精霊の少女（第2段階）",
    };

    [MenuItem("Tools/スキル/5章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(5);
        k.Build(Defs(k), Enemies,
            ("使い魔の梟", "Assets/Resources/SkillData/Chapter2/LittleLight_Data.asset", 0.12f, 10f, 1f),
            ("反射の研究者", "Assets/Resources/SkillData/Chapter2/LeafGuard_Data.asset", 0.12f, 14f, 2f));
    }
}
