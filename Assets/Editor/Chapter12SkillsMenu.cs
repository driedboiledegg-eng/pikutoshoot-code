using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 12章（空島）のスキル1個（封印の一閃）を作り、敵に持たせる（2026-11-02。値は【仮】）
//   前の章から：朝露の祈り（精霊の守り手。2章）、号令（勇者の子孫。1章）
public static class Chapter12SkillsMenu
{
    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.SealingFlash, file = "SealingFlash", name = "封印の一閃", component = typeof(SealingFlashSkill),
            description = "なぞった向きへ大きな一閃。当たった敵を鎖の光で封じ、2.5秒動けなくする（勇者の子孫は第2形態になってから使う。合図の後に横へ避けるか、守りの武器で受ける）",
            setup = s => { SealingFlashSkill f = (SealingFlashSkill)s; f.length = 7f; f.width = 1.3f; f.sealSeconds = 2.5f; },
            rarity = 3, cost = 20, cooldown = Same(30), mp = Mp(45), baseDamage = Up(60, 110), attackRef = Up(1.5f, 2.4f), range = Up(1, 1.2f), duration = Up(1, 1.3f),
            enemies = new[] { "勇者の子孫" }, enemyCooldown = 14, firstUse = 2, steal = 1f },
    };

    static readonly string[] Enemies = { "勇者の村の見張り役（槍）", "勇者の村の見張り役（弓）", "精霊の守り手", "精霊", "勇者の子孫" };

    [MenuItem("Tools/スキル/12章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(12);
        k.Build(Defs(k), Enemies,
            ("精霊の守り手", "Assets/Resources/SkillData/Chapter2/MorningDew_Data.asset", 0.1f, 16f, 5f),
            ("勇者の子孫", "Assets/Resources/SkillData/Chapter1/Rally_Data.asset", 0.1f, 16f, 4f));
    }
}
