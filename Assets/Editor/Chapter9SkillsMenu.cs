using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 9章（巨大生物の大陸）のスキル10個を作り、敵に持たせる（2026-11-02。値は【仮】）
//   咆哮・脱皮・巨獣の足踏み・巨獣の加護・山崩し・嵐・竜の叡智＝BeastSkills、竜の息・竜の大息・巨獣の行進＝DragonSkills
public static class Chapter9SkillsMenu
{
    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.Roar, file = "Roar", name = "咆哮", component = typeof(RoarSkill),
            description = "周りの敵の弾を全部消し、近くの敵を1秒すくませる（牙猪が使うと、こちらの弾が消える。咆哮の後に撃つ）",
            setup = s => { RoarSkill r = (RoarSkill)s; r.radius = 4f; r.stun = 1f; },
            rarity = 1, cost = 12, cooldown = Same(25), mp = Mp(30), range = Up(1, 1.2f),
            enemies = new[] { "牙猪" }, enemyCooldown = 14, firstUse = 3 },
        new Def { type = SkillType.Molt, file = "Molt", name = "脱皮", component = typeof(MoltSkill),
            description = "最大HPの15%を回復し、自分にかかった弱体（遅い・燃える・毒・印）を全部消す（大とかげの毒・出血が消える。重ねるより一気に削る）",
            setup = s => { ((MoltSkill)s).healRatio = 0.15f; },
            rarity = 1, cost = 10, cooldown = Same(20), mp = Mp(20),
            enemies = new[] { "大とかげ" }, enemyCooldown = 14, firstUse = 4 },
        new Def { type = SkillType.GiantStomp, file = "GiantStomp", name = "巨獣の足踏み", component = typeof(GiantStompSkill),
            description = "画面全体の敵を3秒遅くし、少し傷つける（弾は遅くならない）。岩角の巨獣が使うと、回る武器が3秒遅くなる",
            setup = s => { GiantStompSkill g = (GiantStompSkill)s; g.seconds = 3f; g.slow = 0.5f; g.rippleSprite = k.Fx("effect_b"); },
            rarity = 2, cost = 14, cooldown = Same(28), mp = Mp(30), baseDamage = Up(12, 22), attackRef = Up(0.4f, 0.7f), duration = Up(1, 1.3f),
            enemies = new[] { "岩角の巨獣" }, enemyCooldown = 15, firstUse = 4, steal = 0.1f },
        new Def { type = SkillType.DragonBreath, file = "DragonBreath", name = "竜の息", component = typeof(DragonBreathSkill),
            description = "狙った向きの扇に炎。当たった敵は燃え、大きい敵ほど長く燃える（巨大生物は3倍）。竜の巫女が使うと、扇の炎。魔法の守りで受ける",
            setup = s => { DragonBreathSkill d = (DragonBreathSkill)s; d.range = 5f; d.halfAngle = 35f; d.burnSeconds = 3f; d.coneSprite = k.Fx("effect_a"); },
            rarity = 2, cost = 14, cooldown = Same(18), mp = Mp(30), baseDamage = Up(26, 48), attackRef = Up(0.8f, 1.3f), range = Up(1, 1.2f),
            enemies = new[] { "竜の巫女" }, enemyCooldown = 12, firstUse = 3 },
        new Def { type = SkillType.GiantSlayerBlessing, file = "GiantSlayerBlessing", name = "巨獣の加護", component = typeof(GiantSlayerBlessingSkill),
            description = "常時：大きい敵（巨大生物・中ボス・ボス）へのダメージ+15%（鷲が持つと、こちらの呼び出し・置物に強い）",
            setup = s => { ((GiantSlayerBlessingSkill)s).bonus = 0.15f; },
            rarity = 1, cost = 10, cooldown = Same(0), mp = Mp(0),
            enemies = new[] { "狩猟の鷲" }, enemyCooldown = 10, firstUse = 1 },
        new Def { type = SkillType.MarchOfGiants, file = "MarchOfGiants", name = "巨獣の行進", component = typeof(MarchOfGiantsSkill),
            description = "巨大生物の影が画面をゆっくり横切り、通った敵全部に大ダメージ（大猿が使うと、影がこちらへ横切る。守りの武器で受けるか、合図の間に倒す）",
            setup = s => { MarchOfGiantsSkill m = (MarchOfGiantsSkill)s; m.speed = 2.2f; m.width = 2.2f; m.shadowSprite = ChapterKit.LoadEnemy("岩角の巨獣")?.GetComponentInChildren<SpriteRenderer>()?.sprite; },
            rarity = 3, cost = 16, cooldown = Same(45), mp = Mp(50), baseDamage = Up(60, 110), attackRef = Up(1.5f, 2.4f),
            enemies = new[] { "群れの長の大猿" }, enemyCooldown = 18, firstUse = 5, steal = 0.1f },
        new Def { type = SkillType.MountainCollapse, file = "MountainCollapse", name = "山崩し", component = typeof(MountainCollapseSkill),
            description = "画面全体の敵に衝撃と1秒の気絶。大亀が使うと、画面全体に衝撃（古亀の甲羅でだけ受けられる）",
            setup = s => { ((MountainCollapseSkill)s).stun = 1f; },
            rarity = 3, cost = 16, cooldown = Same(35), mp = Mp(45), baseDamage = Up(40, 75), attackRef = Up(1.0f, 1.6f),
            enemies = new[] { "山のような大亀" }, enemyCooldown = 18, firstUse = 6, steal = 0.1f },
        new Def { type = SkillType.Storm, file = "Storm", name = "嵐", component = typeof(StormSkill),
            description = "10秒、画面に横風。弾が横へ流される（敵味方とも）。横から来る敵の弾がそれる",
            setup = s => { StormSkill st = (StormSkill)s; st.seconds = 10f; st.windSpeed = 2.5f; },
            rarity = 2, cost = 14, cooldown = Same(30), mp = Mp(35), duration = Up(1, 1.2f),
            enemies = new[] { "嵐を呼ぶ大鷲" }, enemyCooldown = 16, firstUse = 4, steal = 0.1f },
        new Def { type = SkillType.GreatDragonBreath, file = "GreatDragonBreath", name = "竜の大息", component = typeof(DragonBreathSkill),
            description = "竜の息の上位。画面の半分を焼き、燃やす",
            setup = s => { DragonBreathSkill d = (DragonBreathSkill)s; d.range = 9f; d.halfAngle = 60f; d.burnSeconds = 4f; d.coneSprite = k.Fx("effect_a"); },
            rarity = 3, cost = 18, cooldown = Same(30), mp = Mp(50), baseDamage = Up(50, 90), attackRef = Up(1.4f, 2.2f), range = Up(1, 1.2f),
            enemies = new[] { "ドラゴン" }, enemyCooldown = 16, firstUse = 5, steal = 0.1f },
        new Def { type = SkillType.DragonsWisdom, file = "DragonsWisdom", name = "竜の叡智", component = typeof(DragonsWisdomSkill),
            description = "10秒、全部の武器が強くなる（攻撃×1.3・速さ×1.1）。ドラゴンが使うと、周りの竜に仕える民が強くなる",
            setup = s => { DragonsWisdomSkill w = (DragonsWisdomSkill)s; w.seconds = 10f; w.power = 1.3f; w.allyRadius = 8f; },
            rarity = 3, cost = 18, cooldown = Same(45), mp = Mp(50), duration = Up(1, 1.3f),
            enemies = new[] { "ドラゴン" }, enemyCooldown = 22, firstUse = 8, steal = 0.1f, target = SkillTargetType.LargeArea },
    };

    static readonly string[] Enemies =
    {
        "牙猪", "大とかげ", "狩猟の鷲", "岩角の巨獣", "雷を呼ぶ大鹿", "群れの長の大猿", "竜の民の戦士", "竜の民の射手", "竜の民の守り手", "竜の巫女",
        "山のような大亀", "嵐を呼ぶ大鷲", "ドラゴン",
    };

    [MenuItem("Tools/スキル/9章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(9);
        k.Build(Defs(k), Enemies);
    }
}
