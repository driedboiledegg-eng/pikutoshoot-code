using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 6章（商人の大陸）のスキル8個を作り、敵に持たせる（2026-11-02。値は【仮】）
//   傭兵を雇う・金の盾・一攫千金・大盤振る舞い＝GoldSkills、実力の証明・影縫い・正義の執行・少数精鋭＝LeaderSkills
//   前の章から：風の加護（鼓手。2章）・群猟（番犬。1章。遠吠えを 2026-11-18 に作り直した）・黒羽の群れ（かもめ。1章）
public static class Chapter6SkillsMenu
{
    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.HireMercenaries, file = "HireMercenaries", name = "傭兵を雇う", component = typeof(HireMercenariesSkill),
            description = "ゴールドを払い、傭兵2人を15秒呼ぶ（敵が使うと傭兵団の団員が増える。勧誘係を先に倒す）",
            setup = s => { HireMercenariesSkill h = (HireMercenariesSkill)s; h.gold = 300; h.life = 15f; h.maxAlive = 4;
                           h.mercenaries = new[] { ChapterKit.LoadEnemy("実力主義の双剣の団員"), ChapterKit.LoadEnemy("隠密の掏摸") }; },
            rarity = 2, cost = 14, cooldown = Same(30), mp = Mp(0), baseDamage = Up(12, 22), attackRef = Up(0.5f, 0.8f), duration = Up(1, 1.3f),
            enemies = new[] { "実力主義の勧誘係" }, enemyCooldown = 15, firstUse = 3 },
        new Def { type = SkillType.GoldenShield, file = "GoldenShield", name = "金の盾", component = typeof(GoldenShieldSkill),
            description = "8秒の間、受けるダメージをゴールドで払う（1ダメージ＝1ゴールド。持っていないと効かない）。金庫番が使うと倒れにくくなる",
            setup = s => { GoldenShieldSkill g = (GoldenShieldSkill)s; g.seconds = 8f; g.goldPerDamage = 1f; },
            rarity = 1, cost = 10, cooldown = Same(20), mp = Mp(0), duration = Up(1, 1.3f),
            enemies = new[] { "正義の金庫番" }, enemyCooldown = 14, firstUse = 2 },
        new Def { type = SkillType.Jackpot, file = "Jackpot", name = "一攫千金", component = typeof(JackpotSkill),
            description = "10秒の間、倒した敵のゴールドが2倍。その間、受けるダメージ×1.2（博徒が使うと、受けるダメージが増える10秒を狙う）",
            setup = s => { JackpotSkill j = (JackpotSkill)s; j.seconds = 10f; j.goldMultiplier = 2f; j.taken = 1.2f; },
            rarity = 1, cost = 10, cooldown = Same(30), mp = Mp(20), duration = Up(1, 1.3f),
            enemies = new[] { "実力主義の博徒" }, enemyCooldown = 14, firstUse = 3 },
        new Def { type = SkillType.ProofOfStrength, file = "ProofOfStrength", name = "実力の証明", component = typeof(ProofOfStrengthSkill),
            description = "10秒の間、敵を倒すたびに攻撃+5%（最大10回）。団長が使うと、その間に倒れた仲間の数だけ強くなる",
            setup = s => { ProofOfStrengthSkill p = (ProofOfStrengthSkill)s; p.seconds = 10f; p.perKill = 0.05f; p.maxStacks = 10; },
            rarity = 2, cost = 14, cooldown = Same(25), mp = Mp(25), duration = Up(1, 1.3f),
            enemies = new[] { "実力主義の団長" }, enemyCooldown = 14, firstUse = 3, steal = 0.1f },
        new Def { type = SkillType.ShadowStitch, file = "ShadowStitch", name = "影縫い", component = typeof(ShadowStitchSkill),
            description = "狙った所の範囲の敵を3秒その場に縫い止める（動けないが攻撃はする）。団長が使うと、武器が遅くなる",
            setup = s => { ShadowStitchSkill sh = (ShadowStitchSkill)s; sh.radius = 2.2f; sh.distance = 4f; sh.seconds = 3f; },
            rarity = 2, cost = 12, cooldown = Same(12), mp = Mp(20), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "隠密の団長" }, enemyCooldown = 10, firstUse = 3, steal = 0.1f, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.ExecutionOfJustice, file = "ExecutionOfJustice", name = "正義の執行", component = typeof(ExecutionOfJusticeSkill),
            description = "8秒の間、HPが半分以下の敵へのダメージ×2（歪んだ正義。団長が使うと、HPが半分以下の間に受けるダメージ×2）",
            setup = s => { ((ExecutionOfJusticeSkill)s).seconds = 8f; },
            rarity = 2, cost = 14, cooldown = Same(24), mp = Mp(25), duration = Up(1, 1.3f),
            enemies = new[] { "正義の団長" }, enemyCooldown = 13, firstUse = 4, steal = 0.1f },
        new Def { type = SkillType.EliteFew, file = "EliteFew", name = "少数精鋭", component = typeof(EliteFewSkill),
            description = "常時：装備している武器が3本以下なら攻撃×1.2",
            setup = s => { EliteFewSkill e = (EliteFewSkill)s; e.power = 1.2f; e.maxWeapons = 3; },
            rarity = 2, cost = 12, cooldown = Same(0), mp = Mp(0),
            enemies = new[] { "少数精鋭の団長" }, enemyCooldown = 10, firstUse = 1, steal = 0.1f },
        new Def { type = SkillType.LavishFeast, file = "LavishFeast", name = "大盤振る舞い", component = typeof(LavishFeastSkill),
            description = "ゴールドを払い、20秒の間、攻撃×1.3・速さ×1.2・受けるダメージ−20%（会長は攻撃せず、これで団長を強くする）",
            setup = s => { LavishFeastSkill l = (LavishFeastSkill)s; l.gold = 600; l.seconds = 20f; l.allyRadius = 9f; },
            rarity = 3, cost = 16, cooldown = Same(60), mp = Mp(0), duration = Up(1, 1.3f),
            enemies = new[] { "商会の会長" }, enemyCooldown = 22, firstUse = 3, steal = 0.1f, target = SkillTargetType.LargeArea },
    };

    static readonly string[] Enemies =
    {
        "実力主義の双剣の団員", "実力主義の博徒", "実力主義の勧誘係", "少数精鋭の居合の団員", "少数精鋭の魔法剣士", "隠密の掏摸", "隠密の短剣使い",
        "正義の盾の団員", "正義の金庫番", "正義の鼓手", "港の番犬", "かもめ", "実力主義の幹部", "少数精鋭の幹部", "隠密の幹部", "正義の幹部",
        "実力主義の団長", "隠密の団長", "正義の団長", "少数精鋭の団長", "商会の会長",
    };

    [MenuItem("Tools/スキル/6章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(6);
        k.Build(Defs(k), Enemies,
            ("正義の鼓手", "Assets/Resources/SkillData/Chapter2/WindBlessing_Data.asset", 0.12f, 10f, 1f),
            ("港の番犬", "Assets/Resources/SkillData/Chapter1/Howl_Data.asset", 0.12f, 15f, 2f),
            ("かもめ", "Assets/Resources/SkillData/Chapter1/CrowFlock_Data.asset", 0.12f, 12f, 2f));
    }
}
