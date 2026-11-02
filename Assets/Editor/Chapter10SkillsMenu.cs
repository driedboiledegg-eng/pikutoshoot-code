using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 10章（魔力の大陸）のスキル10個を作り、敵に持たせる（2026-11-02。値は【仮】）
//   魔剣の一閃・流星落とし・衛星爆破・魔力暴走・精霊の呼び出し・血魔変換・潮の満ち引き・正午の陽光＝SpiritSkills、魔弾の豪雨・重力井戸＝7章の FieldSkill（Rain・Gravity）
//   前の章から：森の息吹（癒しの精霊。2章）。この章から雑魚も武器とスキルを両方持つ
public static class Chapter10SkillsMenu
{
    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.MagicSwordFlash, file = "MagicSwordFlash", name = "魔剣の一閃", component = typeof(MagicSwordFlashSkill),
            description = "光の剣が狙った向きの直線に斬り抜けて戻る（往復で2回当たる）。最大HPの5%を払う（精霊兵が使うと直線に2回斬られる。守りの武器で受ける）",
            setup = s => { MagicSwordFlashSkill m = (MagicSwordFlashSkill)s; m.length = 7f; m.hpCostRatio = 0.05f; },
            rarity = 1, cost = 10, cooldown = Same(6), mp = Mp(0), baseDamage = Up(20, 36), attackRef = Up(0.6f, 1.0f), range = Up(1, 1.2f),
            enemies = new[] { "剣の精霊兵" }, enemyCooldown = 8, firstUse = 3 },
        new Def { type = SkillType.MagicBulletDownpour, file = "MagicBulletDownpour", name = "魔弾の豪雨", component = typeof(FieldSkill),
            description = "5秒、狙った所の範囲に魔法の弾が降り続ける（術の精霊が使うと、範囲の武器に弾が当たり続ける。魔法の守りで受ける）",
            setup = s => { FieldSkill f = (FieldSkill)s; f.kind = FieldZone.Kind.Rain; f.radius = 2.2f; f.distance = 4f; f.seconds = 5f; f.tickRate = 0.25f; f.color = new Color(0.6f, 0.7f, 1f, 0.9f); f.look = null; },
            rarity = 2, cost = 12, cooldown = Same(20), mp = Mp(35), baseDamage = Up(14, 26), attackRef = Up(0.45f, 0.75f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "術の精霊" }, enemyCooldown = 13, firstUse = 3, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.MeteorDrop, file = "MeteorDrop", name = "流星落とし", component = typeof(MeteorDropSkill),
            description = "なぞった向きの線に沿って、流れ星が端から順に5つ落ちる（彗星の精霊が使うと、こちらへ向かう線に順に落ちる。線が出てから落ちるまでに守りの武器で受ける）",
            setup = s => { MeteorDropSkill m = (MeteorDropSkill)s; m.count = 5; m.length = 7f; m.radius = 1.0f; m.warn = 0.6f; },
            rarity = 2, cost = 14, cooldown = Same(24), mp = Mp(40), baseDamage = Up(24, 44), attackRef = Up(0.7f, 1.2f), range = Up(1, 1.2f),
            enemies = new[] { "彗星の精霊" }, enemyCooldown = 14, firstUse = 4 },
        new Def { type = SkillType.SatelliteBurst, file = "SatelliteBurst", name = "衛星爆破", component = typeof(SatelliteBurstSkill),
            description = "8秒、自分の周りに珠を3つ回し、触れた敵の所で爆発する（衛星の精霊の珠に近接の武器が触れると爆発。遠距離で攻める）",
            setup = s => { SatelliteBurstSkill b = (SatelliteBurstSkill)s; b.seconds = 8f; b.orbit = 1.4f; b.blast = 1.1f; b.orbs = 3; b.orbSprite = k.Fx("effect_d"); },
            rarity = 1, cost = 12, cooldown = Same(18), mp = Mp(25), baseDamage = Up(22, 40), attackRef = Up(0.6f, 1.0f), duration = Up(1, 1.2f),
            enemies = new[] { "衛星の精霊" }, enemyCooldown = 12, firstUse = 2 },
        new Def { type = SkillType.ManaOverload, file = "ManaOverload", name = "魔力暴走", component = typeof(ManaOverloadSkill),
            description = "MPを全部使い、狙った所で爆発する。使ったMPが多いほど範囲もダメージも大きい（MP100で画面の半分）。研究員が使うと大きな爆発。範囲が出てから受けるか、沈黙で止める",
            setup = s => { ManaOverloadSkill m = (ManaOverloadSkill)s; m.distance = 4f; m.radiusAt100 = 4.5f; m.enemyMp = 60f; },
            rarity = 3, cost = 16, cooldown = Same(40), mp = Mp(0), baseDamage = Up(50, 90), attackRef = Up(1.4f, 2.2f), range = Up(1, 1.2f),
            enemies = new[] { "暴走の研究員" }, enemyCooldown = 20, firstUse = 6, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.SpiritSummon, file = "SpiritSummon", name = "精霊の呼び出し", component = typeof(SpiritSummonSkill),
            description = "火の精霊を15秒呼び、近くの敵を攻めさせる。HPを10%払うと2体（呼び手が使うと精霊が増える。呼び手を先に倒す）",
            setup = s => { SpiritSummonSkill sp = (SpiritSummonSkill)s; sp.life = 15f; sp.maxAlive = 3; sp.spiritPrefab = ChapterKit.LoadEnemy("術の精霊"); },
            rarity = 2, cost = 14, cooldown = Same(30), mp = Mp(0), baseDamage = Up(14, 26), attackRef = Up(0.5f, 0.8f), duration = Up(1, 1.3f),
            enemies = new[] { "精霊の呼び手" }, enemyCooldown = 16, firstUse = 3 },
        new Def { type = SkillType.BloodToMana, file = "BloodToMana", name = "血魔変換", component = typeof(BloodToManaSkill),
            description = "常時：HPを払った時、その20%をMPとして得る（血の武器・HPを払うスキルと組む）",
            setup = s => { },
            rarity = 2, cost = 12, cooldown = Same(0), mp = Mp(0),
            enemies = new[] { "血の術の精霊" }, enemyCooldown = 10, firstUse = 1 },
        new Def { type = SkillType.EbbAndFlow, file = "EbbAndFlow", name = "潮の満ち引き", component = typeof(EbbAndFlowSkill),
            description = "HPとMPの割合を入れ替える（HP30%・MP90%なら、HP90%・MP30%に）。海王星・天王星が使うと、HPが少ない時に半分まで立て直す",
            setup = s => { },
            rarity = 3, cost = 16, cooldown = Same(45), mp = Mp(0),
            enemies = new[] { "海王星の精霊", "天王星の精霊" }, enemyCooldown = 25, firstUse = 6, steal = 0.1f },
        new Def { type = SkillType.GravityWell, file = "GravityWell", name = "重力井戸", component = typeof(FieldSkill),
            description = "4秒、狙った所の範囲の敵と弾を中心へ引き寄せる（土星が使うと、こちらの回る武器が引っ張られて遅くなる）",
            setup = s => { FieldSkill f = (FieldSkill)s; f.kind = FieldZone.Kind.Gravity; f.radius = 2.6f; f.distance = 4f; f.seconds = 4f; f.tickRate = 0f; f.color = new Color(0.5f, 0.3f, 0.7f, 0.9f); f.look = k.Fx("effect_b"); },
            rarity = 2, cost = 14, cooldown = Same(25), mp = Mp(35), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "土星の精霊" }, enemyCooldown = 14, firstUse = 4, steal = 0.1f, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.NoonSunlight, file = "NoonSunlight", name = "正午の陽光", component = typeof(NoonSunlightSkill),
            description = "8秒、画面の全部の敵が燃え続け、自分の攻撃×1.3（太陽が使うと正午の大きな炎。合図の後、血の守りで受ける）",
            setup = s => { NoonSunlightSkill n = (NoonSunlightSkill)s; n.seconds = 8f; n.power = 1.3f; },
            rarity = 3, cost = 18, cooldown = Same(45), mp = Mp(50), baseDamage = Up(30, 55), attackRef = Up(0.9f, 1.5f), duration = Up(1, 1.2f),
            enemies = new[] { "太陽の精霊" }, enemyCooldown = 20, firstUse = 6, steal = 0.1f },
    };

    static readonly string[] Enemies =
    {
        "剣の精霊兵", "術の精霊", "彗星の精霊", "衛星の精霊", "血の術の精霊", "癒しの精霊", "暴走の研究員", "精霊の呼び手",
        "海王星の精霊", "天王星の精霊", "土星の精霊", "太陽の精霊",
    };

    [MenuItem("Tools/スキル/10章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(10);
        k.Build(Defs(k), Enemies,
            ("癒しの精霊", "Assets/Resources/SkillData/Chapter2/ForestBreath_Data.asset", 0.12f, 10f, 1f));
    }
}
