using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 8章（教皇国の岩場）のスキル7個を作り、敵に持たせる（2026-11-02。値は【仮】）
//   血の契約・血の刃・武神の降臨・不眠の行・救済＝BloodSkills、吸血の霧・武神の試練＝7章の FieldSkill（FieldZone の Vampiric・Trial）
//   中ボス：修練院の長は3章の鍛え直し、枢機卿は3章の鉄壁を使い回す
public static class Chapter8SkillsMenu
{
    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.BloodPact, file = "BloodPact", name = "血の契約", component = typeof(BloodPactSkill),
            description = "最大HPの15%を払い、最大MPの40%を回復する（司祭が使うと、周りの仲間のスキルがすぐ使える。司祭を先に倒す）",
            setup = s => { BloodPactSkill b = (BloodPactSkill)s; b.hpCostRatio = 0.15f; b.mpRatio = 0.4f; b.allyRadius = 4f; },
            rarity = 1, cost = 10, cooldown = Same(20), mp = Mp(0),
            enemies = new[] { "血の司祭" }, enemyCooldown = 14, firstUse = 3, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.BloodBlade, file = "BloodBlade", name = "血の刃", component = typeof(BloodBladeSkill),
            description = "最大HPの10%を払い、8秒、全部の攻撃に出血（防御を無視する持続ダメージ）が付く（祈り手が使うと、周りの仲間の攻撃に出血が付く）",
            setup = s => { BloodBladeSkill b = (BloodBladeSkill)s; b.hpCostRatio = 0.1f; b.seconds = 8f; },
            rarity = 2, cost = 12, cooldown = Same(22), mp = Mp(0), duration = Up(1, 1.3f),
            enemies = new[] { "血の祈り手" }, enemyCooldown = 14, firstUse = 3 },
        new Def { type = SkillType.VampiricMist, file = "VampiricMist", name = "吸血の霧", component = typeof(FieldSkill),
            description = "6秒、狙った所の範囲の敵から吸い取り、与えたダメージの30%を回復する（司教が使うと、霧の中の武器で受けたダメージの分、司教が回復する）",
            setup = s => { FieldSkill f = (FieldSkill)s; f.kind = FieldZone.Kind.Vampiric; f.radius = 2.2f; f.distance = 4f; f.seconds = 6f; f.tickRate = 0.2f;
                           f.color = new Color(0.9f, 0.2f, 0.3f, 0.9f); f.look = k.Fx("effect_b"); },
            rarity = 2, cost = 12, cooldown = Same(18), mp = Mp(30), baseDamage = Up(10, 18), attackRef = Up(0.35f, 0.6f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "血の司教" }, enemyCooldown = 13, firstUse = 3, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.DescentOfWarGod, file = "DescentOfWarGod", name = "武神の降臨", component = typeof(DescentOfWarGodSkill),
            description = "10秒、全部の武器の一撃に最大HPの3%が足される（体で撃つ。巫女が使うと周りの仲間の一撃が重くなる）",
            setup = s => { DescentOfWarGodSkill d = (DescentOfWarGodSkill)s; d.seconds = 10f; d.rate = 0.03f; d.fistSprite = k.Fx("effect_c"); },
            rarity = 2, cost = 14, cooldown = Same(30), mp = Mp(30), duration = Up(1, 1.3f),
            enemies = new[] { "武神の巫女" }, enemyCooldown = 15, firstUse = 4 },
        new Def { type = SkillType.SleeplessVigil, file = "SleeplessVigil", name = "不眠の行", component = typeof(SleeplessVigilSkill),
            description = "常時：戦いが長いほど攻撃が上がる（60秒で+15%が最大）。長引くほど行者が強い。早めに倒す",
            setup = s => { SleeplessVigilSkill v = (SleeplessVigilSkill)s; v.maxBonus = 0.15f; v.fullAt = 60f; },
            rarity = 1, cost = 10, cooldown = Same(0), mp = Mp(0),
            enemies = new[] { "不眠の行者" }, enemyCooldown = 10, firstUse = 1 },
        new Def { type = SkillType.Salvation, file = "Salvation", name = "救済", component = typeof(SalvationSkill),
            description = "HPが少ないほど多く回復する（HP30%以下なら40%、70%以上なら10%）。尼僧が使うと、いちばん傷ついた仲間を回復する",
            setup = s => { SalvationSkill sa = (SalvationSkill)s; sa.lowHeal = 0.4f; sa.highHeal = 0.1f; sa.allyRadius = 5f; },
            rarity = 1, cost = 10, cooldown = Same(16), mp = Mp(25),
            enemies = new[] { "救済の尼僧" }, enemyCooldown = 12, firstUse = 3, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.TrialOfWarGod, file = "TrialOfWarGod", name = "武神の試練", component = typeof(FieldSkill),
            description = "8秒、領域の中では回復が効かず、与えたダメージの20%だけ回復する。教皇が使うと、こちらの回復のスキル・常時の回復が止まる",
            setup = s => { FieldSkill f = (FieldSkill)s; f.kind = FieldZone.Kind.Trial; f.radius = 3.2f; f.distance = 2f; f.seconds = 8f; f.tickRate = 0f;
                           f.color = new Color(1f, 0.6f, 0.2f, 0.9f); f.look = null; },
            rarity = 3, cost = 16, cooldown = Same(35), mp = Mp(40), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "教皇" }, enemyCooldown = 18, firstUse = 5, steal = 0.1f, target = SkillTargetType.PlayerPosition },
    };

    static readonly string[] Enemies =
    {
        "修行僧", "守護僧", "戦司祭", "修練院の鍛冶", "巡回兵", "砂漠の狩人", "町の人（人間）", "町の人（ドワーフ）", "血の司祭", "血の司教", "血の祈り手",
        "武神の巫女", "不眠の行者", "救済の尼僧", "修練院の長", "枢機卿", "教皇",
    };

    [MenuItem("Tools/スキル/8章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(8);
        k.Build(Defs(k), Enemies,
            ("修練院の長", "Assets/Resources/SkillData/Chapter3/Reforge_Data.asset", 0.1f, 14f, 4f),
            ("枢機卿", "Assets/Resources/SkillData/Chapter3/IronWall_Data.asset", 0.1f, 14f, 3f));
    }
}
