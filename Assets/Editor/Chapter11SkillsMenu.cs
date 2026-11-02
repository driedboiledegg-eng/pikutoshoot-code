using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 11章（大戦跡地）のスキル6個を作り、敵に持たせる（2026-11-02。値は【仮】）
//   死者の兵・呪い・衰弱・鎮魂の鐘・英霊の加護・死者の行軍＝DeadSkills
//   前の章から（古い型）：号令（槍兵・将軍・勇者。1章）、祈りの灯（聖騎士。1章）、矢雨（弓兵。2章）、鉄壁（重装兵。3章）、沈黙・連唱（魔術師・大魔導士。5章）、
//   総掛かりの号令（豪傑のドワーフ。3章）、朝露の祈り（英傑のエルフ。2章）。この章も雑魚が武器とスキルを両方持つ
public static class Chapter11SkillsMenu
{
    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.SoldiersOfTheDead, file = "SoldiersOfTheDead", name = "死者の兵", component = typeof(SoldiersOfTheDeadSkill),
            description = "10秒の間に倒した敵が骸骨の兵として起き上がり、5秒こちらの味方として戦う（墓守が使うと、倒れた英霊が骸骨になって襲う。鎮魂の鐘で消せる）",
            setup = s => { SoldiersOfTheDeadSkill d = (SoldiersOfTheDeadSkill)s; d.seconds = 10f; d.life = 5f; d.maxAlive = 6; d.skeletonPrefab = ChapterKit.LoadEnemy("骸骨の兵"); },
            rarity = 2, cost = 12, cooldown = Same(24), mp = Mp(30), baseDamage = Up(14, 26), attackRef = Up(0.5f, 0.8f), duration = Up(1, 1.3f),
            enemies = new[] { "墓守の英霊" }, enemyCooldown = 14, firstUse = 3 },
        new Def { type = SkillType.Curse, file = "Curse", name = "呪い", component = typeof(CurseSkill),
            description = "狙った1体を20秒呪い、受けるダメージ+30%。呪われた敵が倒れると近くの敵へ移る（呪術の亡霊が使うと受けるダメージが増える。消散で消せる）",
            setup = s => { CurseSkill c = (CurseSkill)s; c.seconds = 20f; c.taken = 1.3f; c.range = 7f; },
            rarity = 1, cost = 10, cooldown = Same(18), mp = Mp(20), duration = Up(1, 1.3f),
            enemies = new[] { "呪術の亡霊" }, enemyCooldown = 12, firstUse = 2, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.Weakness, file = "Weakness", name = "衰弱", component = typeof(WeaknessSkill),
            description = "狙った所の範囲の敵の攻撃を8秒−30%（怨霊が使うとこちらの攻撃が下がる。消散で消せる）",
            setup = s => { WeaknessSkill w = (WeaknessSkill)s; w.radius = 2.4f; w.distance = 4f; w.seconds = 8f; w.power = 0.7f; },
            rarity = 1, cost = 10, cooldown = Same(16), mp = Mp(20), range = Up(1, 1.2f), duration = Up(1, 1.3f),
            enemies = new[] { "怨霊" }, enemyCooldown = 11, firstUse = 2, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.RequiemBell, file = "RequiemBell", name = "鎮魂の鐘", component = typeof(RequiemBellSkill),
            description = "周りの魂を全部砕き、骸骨・分身・呼び出された物を消し、敵を少し傷つける（鐘撞きが使うと、こちらの呼び出し・おとりが消える）",
            setup = s => { RequiemBellSkill b = (RequiemBellSkill)s; b.radius = 5f; b.bellSprite = k.Fx("effect_a"); },
            rarity = 2, cost = 12, cooldown = Same(22), mp = Mp(30), baseDamage = Up(20, 36), attackRef = Up(0.5f, 0.9f), range = Up(1, 1.2f),
            enemies = new[] { "鐘撞きの英霊" }, enemyCooldown = 14, firstUse = 4 },
        new Def { type = SkillType.BlessingOfHeroicSpirits, file = "BlessingOfHeroicSpirits", name = "英霊の加護", component = typeof(BlessingOfHeroicSpiritsSkill),
            description = "常時（戦いで1回）：倒れた後に霊になり、10秒戦い続ける。その間に敵を5体倒せばHP30%で起き上がる。倒せなければ負け（祈り手が使うと倒れても10秒戦う）",
            setup = s => { BlessingOfHeroicSpiritsSkill b = (BlessingOfHeroicSpiritsSkill)s; b.ghostSeconds = 10f; b.killsToRevive = 5; b.reviveRatio = 0.3f; },
            rarity = 3, cost = 16, cooldown = Same(0), mp = Mp(0), duration = Up(1, 1.2f),
            enemies = new[] { "英霊の祈り手" }, enemyCooldown = 60, firstUse = 1 },
        new Def { type = SkillType.MarchOfTheDead, file = "MarchOfTheDead", name = "死者の行軍", component = typeof(MarchOfTheDeadSkill),
            description = "この戦いで倒れた敵の数だけ骸骨の兵を起こし、12秒戦わせる（最大10体）。宰相が使うと骸骨の群れが襲う。鎮魂の鐘で消せる",
            setup = s => { MarchOfTheDeadSkill m = (MarchOfTheDeadSkill)s; m.life = 12f; m.max = 10; m.skeletonPrefab = ChapterKit.LoadEnemy("骸骨の兵"); },
            rarity = 3, cost = 18, cooldown = Same(45), mp = Mp(50), baseDamage = Up(18, 32), attackRef = Up(0.5f, 0.9f), duration = Up(1, 1.3f),
            enemies = new[] { "半魔族の宰相" }, enemyCooldown = 22, firstUse = 5, steal = 0.1f },
    };

    static readonly string[] Enemies =
    {
        "英霊の槍兵", "英霊の聖騎士", "英霊の弓兵", "英霊の重装兵", "英霊の魔術師", "墓守の英霊", "呪術の亡霊", "怨霊", "鐘撞きの英霊", "英霊の祈り手",
        "英霊の将軍", "英霊の旗手", "大戦の大魔導士", "半魔族の宰相", "勇者の英霊", "豪傑のドワーフ", "英傑のエルフ",
    };

    [MenuItem("Tools/スキル/11章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(11);
        k.Build(Defs(k), Enemies,
            ("英霊の槍兵", "Assets/Resources/SkillData/Chapter1/Rally_Data.asset", 0.1f, 12f, 3f),
            ("英霊の聖騎士", "Assets/Resources/SkillData/Chapter1/PrayerLight_Data.asset", 0.1f, 12f, 3f),
            ("英霊の弓兵", "Assets/Resources/SkillData/Chapter2/ArrowRain_Data.asset", 0.1f, 12f, 3f),
            ("英霊の重装兵", "Assets/Resources/SkillData/Chapter3/IronWall_Data.asset", 0.1f, 14f, 3f),
            ("英霊の魔術師", "Assets/Resources/SkillData/Chapter5/Silence_Data.asset", 0.1f, 14f, 4f),
            ("英霊の将軍", "Assets/Resources/SkillData/Chapter1/Rally_Data.asset", 0.1f, 14f, 3f),
            ("大戦の大魔導士", "Assets/Resources/SkillData/Chapter5/Silence_Data.asset", 0.1f, 16f, 4f),
            ("大戦の大魔導士", "Assets/Resources/SkillData/Chapter5/DoubleChant_Data.asset", 0.1f, 20f, 6f),
            ("勇者の英霊", "Assets/Resources/SkillData/Chapter1/Rally_Data.asset", 0.1f, 14f, 3f),
            ("豪傑のドワーフ", "Assets/Resources/SkillData/Chapter3/AllOutCharge_Data.asset", 0.1f, 16f, 4f),
            ("英傑のエルフ", "Assets/Resources/SkillData/Chapter2/MorningDew_Data.asset", 0.1f, 16f, 5f));
    }
}
