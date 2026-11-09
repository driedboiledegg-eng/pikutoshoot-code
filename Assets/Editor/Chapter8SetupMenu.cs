using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 8章（教皇国の岩場）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER8_PLAN.md。値は【仮】）
//   武器11（2026-11-09 作り直し）：拳闘帯・岩穿ちの投槍・砂礫の弓・砕岩の投石器・祈石の杖・岩壁の護符・闘気の手甲・血祷の聖槍・血脈の数珠・血誓の腕輪・武神の血拳（血は5本）。枢機卿・司祭・司教は武器なし
//   仕組み（Battle/Skills/Chapter8/Chapter8Field.cs）：体で撃つ（hpPowerRate）・返す拳（counterRate）。血の代償は5章の bloodCost
//   【仮】救いの大盾の「HPが半分を切ると広がる」、砂嵐の戦輪の「砂の帯」、真の大盾の「盾ごと突進」は無い
//   敵17：雑魚14（町の人2を含む）・修練院の長・枢機卿・教皇。1ステージで守護僧を初めて倒すと砕岩の投石器が必ず手に入る
public static class Chapter8SetupMenu
{
    [MenuItem("Tools/ストーリー/8章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);
    [MenuItem("Tools/ストーリー/8章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("8章を作成", "8章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(8) { rebuildWaves = rebuild, goldReward = 800, deathCoinReward = 12 };
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;
        WeaponElement B = WeaponElement.Blood;

        // ━━━ 武器（2026-11-09 作り直し。docs/WEAPON_128_TALLY.md の8章。直す3・足す7・8章の岩壁の護符は5章の結界の魔導書の代わり。やめた物（救いの大盾・巨獣骨の大槌・砂嵐の戦輪・誓いの鎖・巨獣骨の大槌・真・救いの大盾・真）はもう作らない）━━━
        // 絵は Assets/assets/weapons/v2/ch8_*.png。血の武器は待機（固まった血）と攻撃（広がる血）の2枚
        Vector2 L = new Vector2(0.4f, 0.4f), M = new Vector2(0.55f, 0.55f), S = new Vector2(0.5f, 0.5f);
        WeaponData wraps = k.Weapon("TrainingKnuckles", "v2:ch8_pugilist_wraps_idle", "拳闘帯", "戦司祭の拳闘帯。1体に素早く4発。4発目だけ重い（締めの一撃）。", WeaponRarity.C, WeaponElement.Physical, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.1f, 0.65f, 120f, 170f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.5f, 0.04f, 0.5f, 0.7f);
            Power(w, 12f, 0.25f, 0.1f); Hits(w, 4); w.slashRadius = 0.7f; Targets(w, 1); w.finisherPower = 2f;
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.7f, 1f));
        });
        WeaponData javelin = k.Weapon("VigilJavelin", "v2:ch8_rock_piercer_javelin_idle", "岩穿ちの投槍", "修行僧の投槍。同じ敵に当て続けるとひびが入り、4回目で大ダメージ。硬い敵向け。", WeaponRarity.C, WeaponElement.Physical, ThrowTemplate, L, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.3f, 85f, 60f, 0.3f); Timing(w, 6.0f, 0.08f, 0.9f, 1.2f);
            Power(w, 16f, 0.35f, 0.2f); Shot(w, 15f, 0f, 1, 0.5f); w.crackHits = 4; w.bloodCost = 0f;
            Art(w, bullet: "ch8_rock_piercer_javelin_idle", bulletScale: 0.5f);
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f));
        });
        WeaponData gravelBow = k.Weapon("GravelBow", "v2:ch8_gravel_bow_idle", "砂礫の弓", "砂漠の狩人の弓。小石のような弾を散弾でばらまく。近いほど全部当たって強い。", WeaponRarity.C, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Draw, WeaponType.Attack); Orbit(w, 1.2f, 2.2f, 80f, 55f, 0.3f); Timing(w, 5.0f, 0.1f, 1.2f, 1.6f);
            Power(w, 7f, 0.16f, 0f); Shot(w, 13f, 0f, 1, 0.3f); w.spreadCount = 6; w.spreadAngle = 9f;
            Art(w, bullet: "ch8_gravel_bow_bullet_pebble", bulletScale: 1.0f);
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.04f, 0f));
        });
        WeaponData rockBreaker = k.Weapon("RockBreakerSlingStaff", "v2:ch8_rock_breaker_sling_staff_idle", "砕岩の投石器", "守護僧の投石器。大きな岩を1発撃つ。1発の防ぐ力がとても大きく（一撃×12）、同格の大弾なら1発で砕ける。とても遅い。", WeaponRarity.R, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Defense); Orbit(w, 1.2f, 2.4f, 60f, 40f, 0.35f); Timing(w, 5.5f, 0.2f, 1.6f, 2.6f);
            Power(w, 20f, 0.45f, 0.1f); Shot(w, 8f, 200f, 1, 1.5f); w.blockMultiplier = 12f;
            Art(w, bullet: "ch8_rock_breaker_sling_staff_bullet_boulder", bulletScale: 1.0f);
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData prayerStaff = k.Weapon("PrayerStoneStaff", "v2:ch8_prayer_stone_staff_idle", "祈石の杖", "武神の巫女の杖。魔法の武器。当てた敵の攻撃力を3秒間3割下げる。敵の弾が弱くなるので守りの武器で消しやすくなる。", WeaponRarity.C, WeaponElement.Magic, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 1.3f, 1.7f);
            Power(w, 14f, 0.32f, 0f); Shot(w, 11f, 0f, 1, 0.5f); w.attackDownRate = 0.3f; w.attackDownSeconds = 3f;
            Art(w, bullet: "ch8_prayer_stone_staff_bullet_light", bulletScale: 0.8f);
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.2f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f));
        });
        WeaponData rockWall = k.Weapon("RockWallTalisman", "v2:ch8_rock_wall_talisman_idle", "岩壁の護符", "聖職者の護符。魔法の守り。魔法の弾が来る方へ光る岩の壁を1枚張る。壁はHP（一撃×10）を持ち、当たった弾のHP分だけ削れる。削り切られたら次を張るまで間がある。", WeaponRarity.C, WeaponElement.Magic, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.0f, 70f, 50f, 0.3f); Timing(w, 4.5f, 0.1f, 1.5f, 2.5f);
            Power(w, 10f, 0.25f, 0f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 10f;
            w.barrierPanels = 1; w.barrierHits = 1; w.barrierSeconds = 8f; w.barrierPooled = true;
            Art(w, placed: new[] { "ch8_rock_wall_talisman_wall_1", "ch8_rock_wall_talisman_wall_2", "ch8_rock_wall_talisman_wall_3" });
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData spiritGauntlet = k.Weapon("FightingSpiritGauntlet", "v2:ch8_fighting_spirit_gauntlet_idle", "闘気の手甲", "不眠の行者の手甲。魔法の武器。殴った敵の攻撃力が高いほど威力が上がる（敵の闘気を返す）。", WeaponRarity.R, WeaponElement.Magic, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.1f, 0.65f, 100f, 150f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.6f, 0.06f, 0.6f, 0.9f);
            Power(w, 16f, 0.35f, 0.1f); Hits(w, 2); w.slashRadius = 0.75f; Targets(w, 1); w.enemyAttackPowerRate = 0.02f;
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.7f, 1f));
        });
        WeaponData holySpear = k.Weapon("BloodPrayerHolySpear", "v2:ch8_blood_prayer_holy_spear_idle", "血祷の聖槍", "大司教の聖槍。血の武器。自分の残りHPが満タンに近いほど威力が高い（満タンで1.5倍、半分で1倍、それ以下は下がる）。1投で最大HPの2%を払う。", WeaponRarity.SR, WeaponElement.Blood, ThrowTemplate, L, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.3f, 2.5f, 65f, 45f, 0.3f); Timing(w, 6.5f, 0.1f, 1.4f, 1.8f);
            Power(w, 30f, 0.6f, 0.3f); Shot(w, 14f, 0f, 1, 1.2f); w.bloodCost = 0.02f; w.fullHpPower = 1.5f; w.lowHpPower = 0.6f;
            Art(w, attack: "ch8_blood_prayer_holy_spear_attack", bullet: "ch8_blood_prayer_holy_spear_attack", bulletScale: 0.5f);
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
        });
        WeaponData bloodBeads = k.Weapon("BloodlinePrayerBeads", "v2:ch8_bloodline_prayer_beads_idle", "血脈の数珠", "血の祈り手の数珠。血の武器。数珠の珠を1つずつ飛ばす。HPは撃つ時ではなく珠が敵に当たった時に払う（外した分は払わない）。1発1%。", WeaponRarity.C, WeaponElement.Blood, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.1f, 2.3f, 80f, 55f, 0.3f); Timing(w, 5.5f, 0.08f, 0.7f, 1.0f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 12f, 0f, 1, 0.4f); w.bloodCost = 0.01f; w.bloodCostOnHit = true;
            Art(w, attack: "ch8_bloodline_prayer_beads_attack", bullet: "ch7_blood_sand_prayer_beads_bullet_bead", bulletScale: 0.9f);
            Engrave(w, (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f));
        });
        WeaponData oathBracelet = k.Weapon("BloodOathBracelet", "v2:ch8_blood_oath_bracelet_idle", "血誓の腕輪", "救済の尼僧の腕輪。血の守り。弾を消すたび、消した弾のHP分の「誓い」がたまり、次に自分が受けるダメージをたまった分だけ肩代わりする（上限 一撃×5）。消すたび最大HPの1%を払う。", WeaponRarity.R, WeaponElement.Blood, Dt, S, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Defense); Orbit(w, 1.1f, 0.7f, 90f, 130f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.9f, 0.06f, 0.8f, 1.1f);
            Power(w, 16f, 0.35f, 0.1f); Hits(w, 1); w.slashRadius = 0.9f; w.blockMultiplier = 3f; w.bloodCost = 0.01f; w.oathShieldMax = 5f;
            Art(w, attack: "ch8_blood_oath_bracelet_shield");
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData fist = k.Weapon("FistOfWarGod", "v2:ch8_war_god_blood_fist_idle", "武神の血拳", "教皇の拳。血の武器。受けたダメージを体にため、次の一撃にためた分を全部乗せて返す（被弾が火力になる）。1撃で最大HPの2%を払う。", WeaponRarity.SR, WeaponElement.Blood, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 90f, 130f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.08f, 1.0f, 1.4f);
            Power(w, 30f, 0.6f, 0.3f); Hits(w, 2); w.slashRadius = 0.9f; Targets(w, 2); w.hitKnockback = 2.5f; w.counterRate = 1f; w.bloodCost = 0.02f;
            Art(w, attack: "ch8_war_god_blood_fist_attack");
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });

        WeaponData eWraps = k.EnemyCopy(wraps), eJavelin = k.EnemyCopy(javelin), eGravel = k.EnemyCopy(gravelBow), eRockBreaker = k.EnemyCopy(rockBreaker),
            ePrayer = k.EnemyCopy(prayerStaff), eRockWall = k.EnemyCopy(rockWall), eSpiritGauntlet = k.EnemyCopy(spiritGauntlet), eHolySpear = k.EnemyCopy(holySpear),
            eBloodBeads = k.EnemyCopy(bloodBeads), eOath = k.EnemyCopy(oathBracelet), eFist = k.EnemyCopy(fist);
        WeaponData eSword = Load("Assets/Resources/WeaponData/Chapter2/E2_ForestKnightSword.asset");   // 森葉の剣（町の人）
        WeaponData eWarHammer = Load("Assets/Resources/WeaponData/Chapter3/E3_WarHammer.asset");      // 鉄槌（町の人・修練院の鍛冶）

        AccessoryData chalice = k.Accessory("BloodChalice_Data", "blood_chalice", "血の聖杯", "枢機卿の聖杯。会心で回復する【仮：与えたダメージで少し回復する効果は後で】", 2, AccessoryEffectType.CriticalRateUp, new[] { 0.05f, 0.01f, 0.01f, 0.01f, 0.03f });
        AccessoryData beads = k.Accessory("WarGodBeads_Data", "war_god_beads", "武神の数珠", "教皇の数珠。会心の倍率が上がる【仮：会心で回復する効果は後で】", 2, AccessoryEffectType.CriticalDamageUp, new[] { 0.2f, 0.05f, 0.05f, 0.05f, 0.15f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        GameObject monk = k.Enemy("修行僧", "c8_monk", "Profile_C8Monk", EnemyClass.C, 200f, 0.75f, 16f, 34, 5f, Kd, eJavelin, null);
        GameObject guardian = k.Enemy("守護僧", "c8_guardian_monk", "Profile_C8GuardianMonk", EnemyClass.C, 240f, 0.55f, 13f, 34, 9f, Kd, eRockBreaker, null, FirstDrop);
        GameObject warPriest = k.Enemy("戦司祭", "c8_war_priest", "Profile_C8WarPriest", EnemyClass.C, 260f, 0.55f, 18f, 36, 8f, Ch, null, eWraps);
        GameObject smith = k.Enemy("修練院の鍛冶", "c8_temple_smith", "Profile_C8TempleSmith", EnemyClass.C, 230f, 0.55f, 14f, 34, 8f, St, null, eWarHammer);
        GameObject patrol = k.Enemy("巡回兵", "c8_patrol", "Profile_C8Patrol", EnemyClass.C, 150f, 0.6f, 15f, 32, 4f, Kd, eJavelin, null);
        GameObject hunter = k.Enemy("砂漠の狩人", "c8_desert_hunter", "Profile_C8DesertHunter", EnemyClass.C, 150f, 0.6f, 16f, 32, 4f, Kd, eGravel, null);
        GameObject townsman = k.Enemy("町の人（人間）", "c8_townsman", "Profile_C8Townsman", EnemyClass.C, 180f, 0.7f, 15f, 30, 5f, St, null, eSword);
        GameObject townDwarf = k.Enemy("町の人（ドワーフ）", "c8_town_dwarf", "Profile_C8TownDwarf", EnemyClass.C, 220f, 0.6f, 16f, 30, 8f, St, null, eWarHammer);
        GameObject bloodPriest = k.Enemy("血の司祭", "c8_blood_priest", "Profile_C8BloodPriest", EnemyClass.C, 160f, 0.5f, 14f, 36, 4f, Kd, eRockWall, null);
        GameObject bloodBishop = k.Enemy("血の司教", "c8_blood_bishop", "Profile_C8BloodBishop", EnemyClass.C, 200f, 0.5f, 15f, 40, 5f, Kd, null, null);
        GameObject supplicant = k.Enemy("血の祈り手", "c8_blood_supplicant", "Profile_C8BloodSupplicant", EnemyClass.C, 180f, 0.55f, 14f, 36, 5f, Kd, eBloodBeads, null);
        GameObject maiden = k.Enemy("武神の巫女", "c8_war_shrine_maiden", "Profile_C8WarShrineMaiden", EnemyClass.C, 170f, 0.55f, 13f, 38, 4f, Kd, ePrayer, null);
        GameObject ascetic = k.Enemy("不眠の行者", "c8_sleepless_ascetic", "Profile_C8SleeplessAscetic", EnemyClass.C, 190f, 0.6f, 15f, 34, 5f, Ch, null, eSpiritGauntlet);
        GameObject nun = k.Enemy("救済の尼僧", "c8_salvation_nun", "Profile_C8SalvationNun", EnemyClass.C, 160f, 0.5f, 12f, 36, 4f, St, null, eOath);
        GameObject trainingHead = k.Enemy("修練院の長", "c8_training_head", "Profile_C8TrainingHead", EnemyClass.B, 900f, 0.55f, 24f, 120, 14f, Kd, eHolySpear, null, o => Big(o, 0.44f));
        GameObject cardinal = k.Enemy("枢機卿", "c8_cardinal", "Profile_C8Cardinal", EnemyClass.B, 1000f, 0.5f, 22f, 130, 16f, St, null, null, o => { Big(o, 0.44f); Hold(o, chalice); });
        GameObject pope = k.Enemy("教皇", "c8_pope", "Profile_C8Pope", EnemyClass.A, 1500f, 0.7f, 30f, 240, 14f, Ch, null, eFist, o => { Big(o, 0.46f); Hold(o, beads); });
        k.Portrait("Profile_C8Pope", "pope");
        foreach (string p in new[] { "Profile_C8TrainingHead", "Profile_C8Cardinal", "Profile_C8Pope" }) Entrance(p);

        Chapter8SkillsMenu.Build();

        ContinentData continent = k.Continent();
        if (continent == null) return;
        GroundLayerSet gSand = k.Layers("Sand", 1801, "ground_sand"), gRocks = k.Layers("Rocks", 1802, "ground_rocks"), gWaste = k.Layers("Wasteland", 1803, "ground_wasteland"),
            gTown = k.Layers("Town", 1804, "ground_c8_town"), gCathedral = k.Layers("Cathedral", 1805, "ground_cathedral");
        GroundObjectSet oSand = k.Objects("Sand", 2801, 0.16f, "sand"), oRocks = k.Objects("Rocks", 2802, 0.18f, "rocks"), oWaste = k.Objects("Wasteland", 2803, 0.16f, "wasteland"),
            oTown = k.Objects("Town", 2804, 0.18f, "c8_town"), oCathedral = k.Objects("Cathedral", 2805, 0.16f, "cathedral");
        k.Tune(oSand, "sand", "border_gate", 0.5f, 2.6f, 0.3f); k.Tune(oRocks, "rocks", "rock_spire", 0.8f, 2.4f, 0.3f);
        k.Tune(oWaste, "wasteland", "rib_cage", 0.6f, 2.6f, 0.3f); k.Tune(oTown, "c8_town", "brick_house", 1f, 2.4f, 0.3f);
        k.Tune(oCathedral, "cathedral", "war_god_statue", 0.5f, 2.8f, 0.3f);

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "砂の関門", "岩山を削った国境の門。守護僧の救いの大盾と巡回兵の投槍。守護僧を初めて倒すと救いの大盾が必ず手に入る。", "sand_gate", gSand, oSand, new Vector2(0.50f, 0.15f), 10.5f, 3.8f, st =>
            {
                Wave(st, "関門", 2.8f, 0.45f, 1, F(guardian, 1, Fr), F(patrol, 2, Bk));
                Wave(st, "門の衛兵", 2.6f, 0.5f, 1, F(guardian, 2, Fr), F(patrol, 2, Bk), F(monk, 1, Fr));
                Wave(st, "国境", 2.6f, 0.5f, 2, F(guardian, 2, Fr), F(monk, 2, Fr), F(patrol, 2, Bk));
            }, st => k.Piece(st, "sand", "border_gate", 0f, 7.5f)),
            k.Stage(2, "乾いた峡谷", "赤茶の岩の谷道。修行僧の拳甲と砂漠の狩人の戦輪。", "dry_canyon", gRocks, oRocks, new Vector2(0.20f, 0.38f), 10.6f, 3.82f, st =>
            {
                Wave(st, "谷道", 2.8f, 0.45f, 1, F(monk, 2, Fr), F(hunter, 2, Bk));
                Wave(st, "岩の影", 2.6f, 0.5f, 1, F(monk, 2, Fr), F(guardian, 1, Fr), F(hunter, 2, Bk));
                Wave(st, "谷の奥", 2.6f, 0.5f, 2, F(monk, 3, Fr), F(hunter, 2, Bk), F(patrol, 1, Bk));
            }),
            k.Stage(3, "巡礼の道", "石の道標が続く荒野の道。不眠の行者が長引くほど強くなる。砂嵐の中を45秒しのげ。", "pilgrim_road", gWaste, oWaste, new Vector2(0.25f, 0.22f), 10.7f, 3.85f, st =>
            {
                Wave(st, "道標", 2.8f, 0.45f, 1, F(ascetic, 2, Fr), F(hunter, 1, Bk));
                WaveData w = Wave(st, "砂嵐", 2.2f, 0.3f, 1, F(ascetic, 1, N0), F(monk, 1, N0), F(patrol, 1, N0), F(hunter, 1, N0));
                Survive(w, 45f);
                Wave(st, "砂嵐の後", 2.6f, 0.5f, 2, F(ascetic, 2, Fr), F(guardian, 1, Fr), F(hunter, 2, Bk));
            }),
            k.Stage(4, "修練院", "岩山に建つ修行の院。修練院の長の大槌が地面を割る。", "training_temple", gRocks, oRocks, new Vector2(0.14f, 0.70f), 10.8f, 3.87f, st =>
            {
                Wave(st, "院の門", 2.8f, 0.45f, 1, F(monk, 2, Fr), F(guardian, 1, Fr), F(patrol, 1, Bk));
                WaveData boss = Wave(st, "修練院の長", 2.8f, 0.4f, 1, F(trainingHead, 1, Fr), F(monk, 2, Fr));
                Reinforce(boss, 10f, 3, 8f, Nameless, monk, guardian);
            }),
            k.Stage(5, "岩場の町", "日干しレンガの町。町の人も全員が強い。救済の尼僧が傷ついた仲間を回復する。", "rock_town", gTown, oTown, new Vector2(0.48f, 0.50f), 10.9f, 3.9f, st =>
            {
                Wave(st, "町の入口", 2.8f, 0.45f, 1, F(townsman, 2, Fr), F(townDwarf, 1, Fr), F(nun, 1, Mi));
                Wave(st, "市場", 2.6f, 0.5f, 1, F(townsman, 2, Fr), F(townDwarf, 2, Fr), F(nun, 1, Mi), F(hunter, 1, Bk));
                Wave(st, "広場", 2.6f, 0.5f, 2, F(townDwarf, 2, Fr), F(townsman, 2, Fr), F(nun, 2, Mi), F(patrol, 1, Bk));
            }, st => k.Piece(st, "c8_town", "brick_house", -2.6f, 6.0f)),
            k.Stage(6, "鍛冶の修練場", "炉と金床の並ぶ修練場。鍛冶の誓いの鎖と、戦司祭の巨獣骨の大槌。", "forge_grounds", gTown, oTown, new Vector2(0.55f, 0.42f), 11.0f, 3.92f, st =>
            {
                Wave(st, "炉の前", 2.8f, 0.45f, 1, F(smith, 2, Fr), F(warPriest, 1, Fr), F(patrol, 1, Bk));
                Wave(st, "金床", 2.6f, 0.5f, 1, F(warPriest, 2, Fr), F(smith, 1, Fr), F(nun, 1, Mi), F(hunter, 1, Bk));
                Wave(st, "修練", 2.6f, 0.5f, 2, F(smith, 2, Fr), F(warPriest, 2, Fr), F(monk, 1, Fr), F(patrol, 2, Bk));
            }),
            k.Stage(7, "巨獣の骨の谷", "巨大な骨が並ぶ聖なる谷。血の祈り手の血の刃。警鐘を2つ壊せ。鳴っている間、増援が出続ける。", "bone_valley", gWaste, oWaste, new Vector2(0.78f, 0.52f), 11.1f, 3.95f, st =>
            {
                Wave(st, "骨の谷", 2.8f, 0.45f, 1, F(supplicant, 1, Mi), F(monk, 2, Fr), F(hunter, 1, Bk));
                WaveData w = Wave(st, "警鐘", 3.0f, 0.4f, 1, F(supplicant, 2, Mi), F(guardian, 1, Fr), F(patrol, 1, Bk));
                Destroy(w, "警鐘", true, k.Target("warning_bell", "warning_bell_broken", -2.0f, 4.4f, 500f, 10f, 0f, 0f, 1.2f), k.Target("warning_bell", "warning_bell_broken", 2.0f, 4.4f, 500f, 10f, 0f, 0f, 1.2f));
            }, st => k.Piece(st, "wasteland", "rib_cage", 0f, 7.5f)),
            k.Stage(8, "大聖堂の前庭", "白い石の広い前庭。枢機卿が守護僧の陣形を率いる。", "cathedral_court", gCathedral, oCathedral, new Vector2(0.50f, 0.72f), 11.2f, 3.97f, st =>
            {
                Wave(st, "前庭", 2.8f, 0.45f, 1, F(guardian, 2, Fr), F(patrol, 2, Bk), F(nun, 1, Mi));
                WaveData boss = Wave(st, "枢機卿", 2.8f, 0.4f, 1, F(cardinal, 1, Fr), F(guardian, 2, Fr), F(patrol, 1, Bk));
                Reinforce(boss, 10f, 3, 8f, Nameless, guardian, patrol);
            }),
            k.Stage(9, "血の泉", "赤い泉の湧く岩の洞。血の司祭の血の契約と、血の司教の吸血の霧。", "blood_spring", gRocks, oRocks, new Vector2(0.80f, 0.82f), 11.3f, 4.0f, st =>
            {
                Wave(st, "泉のほとり", 2.8f, 0.45f, 1, F(bloodPriest, 1, Bk), F(bloodBishop, 1, Bk), F(monk, 2, Fr));
                Wave(st, "赤い泉", 2.6f, 0.5f, 1, F(bloodPriest, 2, Bk), F(supplicant, 1, Mi), F(warPriest, 1, Fr), F(guardian, 1, Fr));
                Wave(st, "泉の奥", 2.6f, 0.5f, 2, F(bloodBishop, 2, Bk), F(bloodPriest, 1, Bk), F(smith, 1, Fr), F(monk, 2, Fr));
            }, st => k.Piece(st, "rocks", "red_spring", 0f, 7.0f)),
            k.Stage(10, "聖杯の間", "聖杯の台が並ぶ洞の奥。聖杯の台を3つ壊せ。壊すまで血の司祭が出続ける。", "chalice_hall", gCathedral, oCathedral, new Vector2(0.82f, 0.72f), 11.4f, 4.02f, st =>
            {
                Wave(st, "洞の奥", 2.8f, 0.45f, 1, F(bloodPriest, 1, Bk), F(guardian, 1, Fr), F(monk, 1, Fr));
                WaveData w = Wave(st, "聖杯の台", 3.0f, 0.4f, 1, F(bloodPriest, 2, Bk), F(bloodBishop, 1, Bk), F(guardian, 1, Fr));
                Destroy(w, "聖杯の台", true,
                    k.Target("chalice_altar", "chalice_altar_broken", -2.2f, 4.2f, 420f, 8f, 0f, 0f, 1.1f), k.Target("chalice_altar", "chalice_altar_broken", 0f, 4.8f, 420f, 8f, 0f, 0f, 1.1f), k.Target("chalice_altar", "chalice_altar_broken", 2.2f, 4.2f, 420f, 8f, 0f, 0f, 1.1f));
            }),
            k.Stage(11, "大聖堂の回廊", "武神の像が並ぶ回廊。武神の巫女の降臨と、全部の種類。", "cathedral_corridor", gCathedral, oCathedral, new Vector2(0.44f, 0.82f), 11.5f, 4.05f, st =>
            {
                Wave(st, "回廊", 2.8f, 0.45f, 1, F(maiden, 1, Mi), F(guardian, 2, Fr), F(patrol, 1, Bk));
                Wave(st, "武神の像", 2.6f, 0.5f, 2, F(maiden, 1, Mi), F(warPriest, 1, Fr), F(smith, 1, Fr), F(hunter, 1, Bk), F(supplicant, 1, Mi), F(nun, 1, Mi));
                Wave(st, "大聖堂へ", 2.6f, 0.5f, 2, F(maiden, 2, Mi), F(monk, 2, Fr), F(guardian, 1, Fr), F(bloodPriest, 1, Bk), F(ascetic, 1, Fr));
            }, st => k.Piece(st, "cathedral", "war_god_statue", -2.6f, 7.0f)),
            k.Stage(12, "武神の間", "巨大な武神の像の前の広間。教皇の拳は受けたダメージをためて一撃で返す。", "war_god_hall", gCathedral, oCathedral, new Vector2(0.50f, 0.90f), 11.6f, 4.0f, st =>
            {
                Wave(st, "武神の間", 2.8f, 0.45f, 1, F(guardian, 2, Fr), F(maiden, 1, Mi), F(patrol, 1, Bk), F(nun, 1, Mi));
                WaveData boss = Wave(st, "教皇", 2.8f, 0.4f, 1, F(pope, 1, N0), F(guardian, 2, N0), F(monk, 1, N0));
                Reinforce(boss, 10f, 4, 8f, Nameless, guardian, monk, maiden);
            }, st => k.Piece(st, "cathedral", "war_god_statue", 0f, 8.0f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("8章を作成しました（C8_Stage01〜12）");
    }
}
