using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 8章（教皇国の岩場）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER8_PLAN.md。値は【仮】）
//   武器9：鍛錬の拳甲・救いの大盾・巨獣骨の大槌・不寝番の投槍・砂嵐の戦輪・誓いの鎖・巨獣骨の大槌・真・救いの大盾・真・武神の拳（全部が血の武器）
//   仕組み（Battle/Skills/Chapter8/Chapter8Field.cs）：体で撃つ（hpPowerRate）・返す拳（counterRate）。血の代償は5章の bloodCost
//   【仮】救いの大盾の「HPが半分を切ると広がる」、砂嵐の戦輪の「砂の帯」、真の大盾の「盾ごと突進」は無い
//   敵17：雑魚14（町の人2を含む）・修練院の長・枢機卿・教皇。1ステージで守護僧を初めて倒すと救いの大盾が必ず手に入る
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

        WeaponData knuckles = k.Weapon("TrainingKnuckles", "training_knuckles", "鍛錬の拳甲", "修行僧の拳甲。血の武器。続けて当てるほど速く重くなる（6重ねまで）。1発ごとに最大HPの1%を払う。", WeaponRarity.C, B, Mt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.1f, 0.65f, 120f, 170f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.5f, 0.04f, 0.4f, 0.6f);
            Power(w, 12f, 0.25f, 0.1f); Hits(w, 3); w.slashRadius = 0.7f; Targets(w, 1); w.rampPerHit = 0.15f; w.bloodCost = 0.01f;
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData salvation = k.Weapon("GreatShieldOfSalvation", "great_shield_of_salvation", "救いの大盾", "守護僧の大盾。血の守り。血・物理・魔法の弾を全部消す。消すたびに最大HPの1%を払う。", WeaponRarity.C, B, Dt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.0f, 0.7f, 80f, 110f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.06f, 0.7f, 1.0f);
            Power(w, 14f, 0.35f, 0.1f); Hits(w, 1); w.blockMultiplier = 8f; w.slashRadius = 1.0f; w.hitKnockback = 2f; w.bloodCost = 0.01f; w.tauntPull = true; w.rodPullRadius = 2.0f;
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData boneHammer = k.Weapon("GiantBeastBoneHammer", "giant_beast_bone_hammer", "巨獣骨の大槌", "戦司祭の大槌。血の武器。溜めて地面を打ち、周りに衝撃。威力は最大HPで決まる（体で撃つ）。1振りで最大HPの3%を払う。", WeaponRarity.C, B, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Smash, WeaponType.Attack); Orbit(w, 1.5f, 0.8f, 55f, 95f, 0.35f); Shape(w, 0.9f, 4f); Timing(w, 2.2f, 0.12f, 1.8f, 2.2f);
            Power(w, 10f, 0.2f, 0.3f); Hits(w, 1); w.slashRadius = 1.3f; Targets(w, 5); w.hitKnockback = 2.5f; w.hpPowerRate = 0.25f; w.bloodCost = 0.03f; w.releaseShockwave = 2.2f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData javelin = k.Weapon("VigilJavelin", "vigil_javelin", "不寝番の投槍", "巡回兵の投槍。血の武器。休まずに投げ続ける。1本ずつは軽く、1本ごとに最大HPの0.5%を払う。", WeaponRarity.C, B, ThrowTemplate, LongScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.3f, 85f, 60f, 0.3f); Timing(w, 6.0f, 0.08f, 0.15f, 0.6f);
            Power(w, 10f, 0.22f, 0.1f); Shot(w, 15f, 0f, 1, 0.5f); w.bloodCost = 0.005f;
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.TripleShot, 1f, 0f));
        });
        WeaponData chakram = k.Weapon("SandstormChakram", "sandstorm_chakram", "砂嵐の戦輪", "砂漠の狩人の戦輪。血の武器。弧を描いて飛び、戻ってくる（砂の帯は作る途中）。1投ごとに最大HPの1%を払う。", WeaponRarity.C, B, ThrowTemplate, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 75f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 1.4f, 1.8f);
            Power(w, 18f, 0.4f, 0.1f); Shot(w, 11f, 900f, 1, 0.8f); w.bloodCost = 0.01f;
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Boomerang, 1f, 0f);
        });
        WeaponData oathChain = k.Weapon("ChainOfOaths", "chain_of_oaths", "誓いの鎖", "修練院の鍛冶の鎖。血の守り。周りに鎖を巡らせ、触れた弾を消し、近づいた敵を2秒絡め取って止める。絡め取るたびに最大HPの1%を払う。", WeaponRarity.C, B, Dt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Sweep, WeaponType.Defense); Orbit(w, 1.2f, 0.75f, 80f, 115f, 0.25f); Shape(w, 1f, 0f); Timing(w, 1.9f, 0.08f, 0.9f, 1.2f);
            Power(w, 14f, 0.3f, 0.1f); Hits(w, 1); w.blockMultiplier = 6f; w.slashRadius = 1.3f; Targets(w, 3); w.pinSeconds = 2f; w.bloodCost = 0.01f;
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData trueHammer = k.Weapon("TrueBoneHammer", "true_bone_hammer", "巨獣骨の大槌・真", "修練院の長の大槌。打つたびに地面が割れ、割れ目が3秒残って上の敵を削り続ける。威力は最大HPで決まる。", WeaponRarity.R, B, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Smash, WeaponType.Attack); Orbit(w, 1.6f, 0.85f, 50f, 90f, 0.4f); Shape(w, 0.85f, 8f); Timing(w, 2.4f, 0.14f, 2.0f, 2.4f);
            Power(w, 14f, 0.25f, 0.4f); Hits(w, 1); w.slashRadius = 1.5f; Targets(w, 6); w.hitKnockback = 2.5f; w.hpPowerRate = 0.35f; w.bloodCost = 0.03f; w.releaseShockwave = 2.4f;
            w.fissureSeconds = 3f; w.fissureRadius = 1.0f; w.fissureDamageRate = 0.2f; w.fissureSprite = k.Fx("effect_a");
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData trueShield = k.Weapon("TrueGreatShield", "true_great_shield", "救いの大盾・真", "枢機卿の大盾。弾を消すたびに力をため、次の体当たりが強くなる（盾ごと突進する動きは作る途中）。", WeaponRarity.R, B, Dt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.1f, 0.75f, 75f, 105f, 0.25f); Shape(w, 1f, 0f); Timing(w, 1.9f, 0.08f, 0.8f, 1.1f);
            Power(w, 20f, 0.45f, 0.2f); Hits(w, 1); w.blockMultiplier = 10f; w.slashRadius = 1.2f; w.hitKnockback = 2.5f; w.bloodCost = 0.01f; w.tauntPull = true; w.rodPullRadius = 2.8f; w.blockStackBonus = 0.3f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Reflect, 1f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f));
        });
        WeaponData fist = k.Weapon("FistOfWarGod", "fist_of_war_god", "武神の拳", "教皇の拳。血の武器。受けたダメージを体にため、次の一撃で返す（ためた分がそのまま足される）。", WeaponRarity.SR, B, Mt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 90f, 130f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.08f, 1.0f, 1.4f);
            Power(w, 30f, 0.6f, 0.3f); Hits(w, 2); w.slashRadius = 0.9f; Targets(w, 2); w.hitKnockback = 2.5f; w.counterRate = 1f; w.bloodCost = 0.02f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        k.Thrown(javelin, "Projectile_VigilJavelin", 0.9f); k.Thrown(chakram, "Projectile_SandstormChakram", 0.8f);

        WeaponData eKnuckles = k.EnemyCopy(knuckles), eSalvation = k.EnemyCopy(salvation), eBone = k.EnemyCopy(boneHammer), eJavelin = k.EnemyCopy(javelin),
            eChakram = k.EnemyCopy(chakram), eOath = k.EnemyCopy(oathChain), eTrueHammer = k.EnemyCopy(trueHammer), eTrueShield = k.EnemyCopy(trueShield), eFist = k.EnemyCopy(fist);
        WeaponData eSword = Load("Assets/Resources/WeaponData/Chapter2/E2_SlenderSword.asset");
        WeaponData eWarHammer = Load("Assets/Resources/WeaponData/Chapter3/E3_WarHammer.asset");

        AccessoryData chalice = k.Accessory("BloodChalice_Data", "blood_chalice", "血の聖杯", "枢機卿の聖杯。会心で回復する【仮：与えたダメージで少し回復する効果は後で】", 2, AccessoryEffectType.CriticalRateUp, new[] { 0.05f, 0.01f, 0.01f, 0.01f, 0.03f });
        AccessoryData beads = k.Accessory("WarGodBeads_Data", "war_god_beads", "武神の数珠", "教皇の数珠。会心の倍率が上がる【仮：会心で回復する効果は後で】", 2, AccessoryEffectType.CriticalDamageUp, new[] { 0.2f, 0.05f, 0.05f, 0.05f, 0.15f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        GameObject monk = k.Enemy("修行僧", "c8_monk", "Profile_C8Monk", EnemyClass.C, 200f, 0.75f, 16f, 34, 5f, Ch, null, eKnuckles);
        GameObject guardian = k.Enemy("守護僧", "c8_guardian_monk", "Profile_C8GuardianMonk", EnemyClass.C, 240f, 0.55f, 13f, 34, 9f, St, null, eSalvation, FirstDrop);
        GameObject warPriest = k.Enemy("戦司祭", "c8_war_priest", "Profile_C8WarPriest", EnemyClass.C, 260f, 0.55f, 18f, 36, 8f, St, null, eBone);
        GameObject smith = k.Enemy("修練院の鍛冶", "c8_temple_smith", "Profile_C8TempleSmith", EnemyClass.C, 230f, 0.55f, 14f, 34, 8f, St, null, eOath);
        GameObject patrol = k.Enemy("巡回兵", "c8_patrol", "Profile_C8Patrol", EnemyClass.C, 150f, 0.6f, 15f, 32, 4f, Kd, eJavelin, null);
        GameObject hunter = k.Enemy("砂漠の狩人", "c8_desert_hunter", "Profile_C8DesertHunter", EnemyClass.C, 150f, 0.6f, 16f, 32, 4f, Kd, eChakram, null);
        GameObject townsman = k.Enemy("町の人（人間）", "c8_townsman", "Profile_C8Townsman", EnemyClass.C, 180f, 0.7f, 15f, 30, 5f, St, null, eSword);
        GameObject townDwarf = k.Enemy("町の人（ドワーフ）", "c8_town_dwarf", "Profile_C8TownDwarf", EnemyClass.C, 220f, 0.6f, 16f, 30, 8f, St, null, eWarHammer);
        GameObject bloodPriest = k.Enemy("血の司祭", "c8_blood_priest", "Profile_C8BloodPriest", EnemyClass.C, 160f, 0.5f, 14f, 36, 4f, Kd, null, null);
        GameObject bloodBishop = k.Enemy("血の司教", "c8_blood_bishop", "Profile_C8BloodBishop", EnemyClass.C, 200f, 0.5f, 15f, 40, 5f, Kd, null, null);
        GameObject supplicant = k.Enemy("血の祈り手", "c8_blood_supplicant", "Profile_C8BloodSupplicant", EnemyClass.C, 180f, 0.55f, 14f, 36, 5f, Kd, null, null);
        GameObject maiden = k.Enemy("武神の巫女", "c8_war_shrine_maiden", "Profile_C8WarShrineMaiden", EnemyClass.C, 170f, 0.55f, 13f, 38, 4f, Kd, null, null);
        GameObject ascetic = k.Enemy("不眠の行者", "c8_sleepless_ascetic", "Profile_C8SleeplessAscetic", EnemyClass.C, 190f, 0.6f, 15f, 34, 5f, St, null, eKnuckles);
        GameObject nun = k.Enemy("救済の尼僧", "c8_salvation_nun", "Profile_C8SalvationNun", EnemyClass.C, 160f, 0.5f, 12f, 36, 4f, Kd, null, null);
        GameObject trainingHead = k.Enemy("修練院の長", "c8_training_head", "Profile_C8TrainingHead", EnemyClass.B, 900f, 0.55f, 24f, 120, 14f, St, null, eTrueHammer, o => Big(o, 0.44f));
        GameObject cardinal = k.Enemy("枢機卿", "c8_cardinal", "Profile_C8Cardinal", EnemyClass.B, 1000f, 0.5f, 22f, 130, 16f, St, null, eTrueShield, o => { Big(o, 0.44f); Hold(o, chalice); });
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
