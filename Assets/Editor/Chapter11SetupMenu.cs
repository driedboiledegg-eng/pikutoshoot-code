using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 11章（大戦跡地）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER11_PLAN.md。値は【仮】）
//   武器6：不屈の霊槍・英霊の聖盾・宰相の王笏・勇者の円盾・封印の石柱・英傑の葉弓
//   仕組み（Battle/Skills/Chapter11/Chapter11Field.cs）：起き上がる（RisesAgain → 魂 Soul → 一度だけ起き上がる）。魂はこちらの武器・弾で砕ける。宰相の王笏は近くの魂を吸う（soulDrain）
//   【仮】不屈の霊槍の「倒れても一度起き上がる」は2連の突き、英霊の聖盾の「受けた回数で強くなる」は受け流しの重ね、勇者の円盾は不動の大盾の型で代用
//   英霊（雑魚・中ボス・三英傑）は前の章の敵の武器を「古い型」としてそのまま持つ（上位版はステージの倍率で）
//   3ステージ：灯籠を3つ壊す（壊すまで湧く）。6ステージ：60秒しのぐ。10ステージ：呪いの鐘2つを壊す（鐘がある間は魂がすぐ起き上がる）。12ステージ：宰相 → 三英傑
public static class Chapter11SetupMenu
{
    [MenuItem("Tools/ストーリー/11章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);
    [MenuItem("Tools/ストーリー/11章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("11章を作成", "11章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(11) { rebuildWaves = rebuild, goldReward = 1100, deathCoinReward = 15 };
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;
        WeaponElement H = WeaponElement.Physical, M = WeaponElement.Magic, P = WeaponElement.Physical;   // 「聖」は物理で代用（要素は物理・魔法・血の3つ）

        WeaponData spiritSpear = k.Weapon("UnyieldingSpiritSpear", "unyielding_spirit_spear", "不屈の霊槍", "英霊の槍兵の槍。聖の武器。2連で突く。【仮：倒れても一度起き上がる力は後で】", WeaponRarity.C, H, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.3f, 0.8f, 75f, 110f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.08f, 0.9f, 1.3f);
            Power(w, 22f, 0.45f, 0.2f); Hits(w, 2); w.slashRadius = 1.3f; Targets(w, 2); w.hitKnockback = 1.5f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData holyShield = k.Weapon("HeroicSpiritHolyShield", "heroic_spirit_holy_shield", "英霊の聖盾", "英霊の聖騎士の盾。聖の守り。受けるたびに次の受けが強くなる（重なる）。", WeaponRarity.C, H, Dt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.1f, 0.75f, 80f, 110f, 0.25f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.08f, 0.8f, 1.1f);
            Power(w, 14f, 0.3f, 0.1f); Hits(w, 1); w.blockMultiplier = 8f; w.blockStackBonus = 0.15f; w.slashRadius = 1.1f; w.hitKnockback = 2f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData scepter = k.Weapon("ChancellorsScepter", "chancellors_scepter", "宰相の王笏", "半魔族の宰相の王笏。魔の武器。当てた時、近くの魂を吸って魂1つにつきダメージが+50%（吸われた魂は起き上がらない）。", WeaponRarity.SR, M, Rt, LongScale, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.3f, 2.5f, 70f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 1.4f, 1.8f);
            Power(w, 34f, 0.7f, 0.3f); Shot(w, 12f, 0f, 1, 1f); w.soulDrain = true;
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.Chain, 3f, 0f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.Explosion, 1.3f, 0f));
        });
        WeaponData roundShield = k.Weapon("HerosRoundShield", "heros_round_shield", "勇者の円盾", "大戦の勇者の円盾。聖の守り。受けた弾を聖の光にして返す。", WeaponRarity.SR, H, Dt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.2f, 0.8f, 80f, 110f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.08f, 0.8f, 1.1f);
            Power(w, 24f, 0.5f, 0.2f); Hits(w, 1); w.blockMultiplier = 12f; w.slashRadius = 1.2f; w.hitKnockback = 2.5f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Reflect, 1f, 0f);
        });
        WeaponData stonePillar = k.Weapon("SealingStonePillar", "sealing_stone_pillar", "封印の石柱", "豪傑のドワーフの石柱。物理の武器。叩きつけて地面を割り、割れ目の敵を気絶させる。", WeaponRarity.SR, P, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Smash, WeaponType.Attack); Orbit(w, 1.5f, 0.85f, 60f, 100f, 0.3f); Shape(w, 1f, 0f); Timing(w, 2.6f, 0.12f, 1.5f, 2.0f);
            Power(w, 50f, 0.9f, 0.4f); Hits(w, 1); w.slashRadius = 1.6f; Targets(w, 5); w.hitKnockback = 3f; w.fissureSeconds = 1.5f; w.stunOnHit = 1.2f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.5f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Explosion, 1.4f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData leafBow = k.Weapon("HeroicElfLeafBow", "heroic_elf_leaf_bow", "英傑の葉弓", "英傑のエルフの弓。聖の武器。葉の矢を3本、扇に放ち、敵を貫く。", WeaponRarity.SR, H, Rt, LongScale, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.3f, 2.6f, 70f, 45f, 0.3f); Timing(w, 7.0f, 0.1f, 1.2f, 1.6f);
            Power(w, 26f, 0.55f, 0.2f); Shot(w, 14f, 0f, 1, 0.8f);
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.TripleShot, 1f, 0f); WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Penetrate, 1f, 0f);
        });

        WeaponData eSpear = k.EnemyCopy(spiritSpear), eHolyShield = k.EnemyCopy(holyShield), eScepter = k.EnemyCopy(scepter), eRound = k.EnemyCopy(roundShield),
            ePillar = k.EnemyCopy(stonePillar), eLeafBow = k.EnemyCopy(leafBow);
        // 前の章の武器（古い型）
        WeaponData eBow = Load("Assets/Resources/WeaponData/Chapter2/E2_Longbow.asset"), eIronShield = Load("Assets/Resources/WeaponData/Chapter3/E3_IronGreatShield.asset"),
            eFireStaff = Load("Assets/Resources/WeaponData/Chapter5/E5_FireStaff.asset"), eHammer = Load("Assets/Resources/WeaponData/Chapter3/E3_WarHammer.asset"),
            eIceStaff = Load("Assets/Resources/WeaponData/Chapter5/E5_IceStaff.asset"), eDagger = Load("Assets/Resources/WeaponData/Chapter2/E2_LeafRustleDagger.asset"),
            eHoe = Load("Assets/Resources/WeaponData/Chapter1/E_Hoe.asset"), eRinged = Load("Assets/Resources/WeaponData/Chapter5/E5_RingedStaff.asset"),
            eTwinGreat = Load("Assets/Resources/WeaponData/Chapter6/E6_TwinConquerorGreatswords.asset"), eBanner = Load("Assets/Resources/WeaponData/Chapter3/E3_RoyalWarBanner.asset"),
            eStarBook = Load("Assets/Resources/WeaponData/Chapter5/E5_StarReadingGrimoire.asset"), eWooden = Load("Assets/Resources/WeaponData/Chapter1/E_WoodenSword.asset");
        if (eFireStaff == null || eTwinGreat == null) Debug.LogWarning("11章：5章・6章の敵の武器が見つかりません。先に5章・6章を作成してください（英霊の武器が空になります）");

        AccessoryData medal = k.Accessory("HeroicSpiritMedal_Data", "heroic_spirit_medal", "英霊の勲章", "英霊の将軍の勲章。攻撃が上がる【仮：倒した数だけ上がる効果は後で】", 3, AccessoryEffectType.AttackUp, new[] { 8f, 2f, 2f, 2f, 4f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        Sprite soul = k.Fx("soul_bright");
        GameObject skeleton = k.Enemy("骸骨の兵", "c11_skeleton_soldier", "Profile_C11Skeleton", EnemyClass.C, 120f, 0.7f, 14f, 0, 0f, Ch, null, eWooden);
        System.Action<GameObject> rises = o => Rises(o, soul);
        GameObject spearman = k.Enemy("英霊の槍兵", "c11_spirit_spearman", "Profile_C11Spearman", EnemyClass.C, 340f, 0.7f, 26f, 44, 8f, St, null, eSpear, o => { FirstDrop(o); rises(o); });
        GameObject paladin = k.Enemy("英霊の聖騎士", "c11_spirit_paladin", "Profile_C11Paladin", EnemyClass.C, 420f, 0.55f, 22f, 46, 14f, St, null, eHolyShield, rises);
        GameObject archer = k.Enemy("英霊の弓兵", "c11_spirit_archer", "Profile_C11Archer", EnemyClass.C, 240f, 0.6f, 26f, 44, 4f, Kd, eBow, null, rises);
        GameObject heavy = k.Enemy("英霊の重装兵", "c11_spirit_heavy", "Profile_C11Heavy", EnemyClass.C, 520f, 0.4f, 24f, 48, 18f, St, null, eIronShield, rises);
        GameObject mage = k.Enemy("英霊の魔術師", "c11_spirit_mage", "Profile_C11Mage", EnemyClass.C, 230f, 0.5f, 28f, 46, 4f, Kd, eFireStaff, null, rises);
        GameObject gravekeeper = k.Enemy("墓守の英霊", "c11_spirit_gravekeeper", "Profile_C11Gravekeeper", EnemyClass.C, 400f, 0.5f, 28f, 48, 10f, St, null, eHammer, rises);
        GameObject hexer = k.Enemy("呪術の亡霊", "c11_spirit_hexer", "Profile_C11Hexer", EnemyClass.C, 230f, 0.5f, 24f, 46, 4f, Kd, eIceStaff, null, rises);
        GameObject wraith = k.Enemy("怨霊", "c11_spirit_wraith", "Profile_C11Wraith", EnemyClass.C, 260f, 0.85f, 24f, 44, 4f, Ch, null, eDagger, rises);
        GameObject bellringer = k.Enemy("鐘撞きの英霊", "c11_spirit_bellringer", "Profile_C11Bellringer", EnemyClass.C, 320f, 0.55f, 24f, 46, 8f, St, null, eHoe, rises);
        GameObject prayer = k.Enemy("英霊の祈り手", "c11_spirit_prayer", "Profile_C11Prayer", EnemyClass.C, 240f, 0.5f, 20f, 48, 4f, Kd, eRinged, null, rises);
        GameObject general = k.Enemy("英霊の将軍", "c11_spirit_general", "Profile_C11General", EnemyClass.B, 1500f, 0.6f, 34f, 170, 14f, Ch, null, eTwinGreat, o => { Big(o, 0.46f); Hold(o, medal); rises(o); });
        GameObject bannerman = k.Enemy("英霊の旗手", "c11_spirit_bannerman", "Profile_C11Bannerman", EnemyClass.B, 900f, 0.5f, 22f, 120, 10f, St, null, eBanner, o => { Big(o, 0.45f); rises(o); });
        GameObject archmage = k.Enemy("大戦の大魔導士", "c11_spirit_archmage", "Profile_C11Archmage", EnemyClass.B, 1600f, 0.45f, 36f, 190, 10f, Kd, eStarBook, null, o => { Big(o, 0.46f); rises(o); });
        GameObject chancellor = k.Enemy("半魔族の宰相", "c11_chancellor", "Profile_C11Chancellor", EnemyClass.A, 2800f, 0.6f, 40f, 300, 16f, Kd, eScepter, null, o => Big(o, 0.5f));
        GameObject hero = k.Enemy("勇者の英霊", "c11_spirit_hero", "Profile_C11Hero", EnemyClass.A, 2000f, 0.7f, 38f, 200, 16f, Ch, null, eRound, o => { Big(o, 0.46f); SoulPowered(o); });
        GameObject dwarfHero = k.Enemy("豪傑のドワーフ", "c11_spirit_dwarf_hero", "Profile_C11DwarfHero", EnemyClass.A, 2400f, 0.45f, 44f, 200, 20f, St, null, ePillar, o => { Big(o, 0.5f); SoulPowered(o); });
        GameObject elfHero = k.Enemy("英傑のエルフ", "c11_spirit_elf_hero", "Profile_C11ElfHero", EnemyClass.A, 1700f, 0.65f, 36f, 200, 10f, Kd, eLeafBow, null, o => { Big(o, 0.46f); SoulPowered(o); });
        k.Portrait("Profile_C11Chancellor", "chancellor"); k.Portrait("Profile_C11Hero", "ancient_hero");
        foreach (string p in new[] { "Profile_C11General", "Profile_C11Archmage", "Profile_C11Chancellor", "Profile_C11Hero" }) Entrance(p);

        Chapter11SkillsMenu.Build();

        ContinentData continent = k.Continent();
        if (continent == null) return;
        GroundLayerSet gField = k.Layers("Battlefield", 12001, "ground_battlefield"), gFort = k.Layers("Fort", 12002, "ground_fort"), gGrave = k.Layers("Graveyard", 12003, "ground_graveyard"),
            gRuins = k.Layers("Ruins", 12004, "ground_ruins"), gAltar = k.Layers("Altar", 12005, "ground_c11_altar");
        GroundObjectSet oField = k.Objects("Battlefield", 22001, 0.18f, "battlefield"), oFort = k.Objects("Fort", 22002, 0.18f, "fort"), oGrave = k.Objects("Graveyard", 22003, 0.18f, "graveyard"),
            oRuins = k.Objects("Ruins", 22004, 0.16f, "ruins"), oAltar = k.Objects("Altar", 22005, 0.14f, "c11_altar");
        k.Tune(oField, "battlefield", "broken_catapult", 0.6f, 2.6f, 0.3f); k.Tune(oFort, "fort", "collapsed_tower", 0.6f, 2.8f, 0.3f);
        k.Tune(oGrave, "graveyard", "bell_tower", 0.5f, 2.8f, 0.3f); k.Tune(oRuins, "ruins", "collapsed_house", 0.7f, 2.4f, 0.3f); k.Tune(oAltar, "c11_altar", "hero_statue", 0.5f, 2.8f, 0.3f);

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "錆びた剣の野", "錆びた剣と鎧が散らばる野。英霊は倒れても魂が残り、数秒後に起き上がる。魂に武器を当てて砕け。初めて倒すと不屈の霊槍が手に入る。", "rusted_field", gField, oField, new Vector2(0.50f, 0.15f), 15.5f, 5.2f, st =>
            {
                Wave(st, "野", 2.8f, 0.45f, 1, F(spearman, 2, N0));
                Wave(st, "錆びた剣", 2.6f, 0.5f, 1, F(spearman, 2, Fr), F(archer, 1, Bk));
                Wave(st, "野の奥", 2.6f, 0.5f, 2, F(spearman, 3, Fr), F(archer, 2, Bk));
            }, st => k.Piece(st, "battlefield", "rusted_greatsword", 2.4f, 6.0f)),
            k.Stage(2, "骨の原", "白い骨が埋まった原。弓兵と重装兵、そして怨霊の衰弱。", "bone_plain", gField, oField, new Vector2(0.30f, 0.22f), 15.7f, 5.25f, st =>
            {
                Wave(st, "骨の原", 2.8f, 0.45f, 1, F(heavy, 1, Fr), F(archer, 2, Bk));
                Wave(st, "骨の山", 2.6f, 0.5f, 1, F(wraith, 2, Fr), F(heavy, 1, Fr), F(archer, 1, Bk));
                Wave(st, "原の奥", 2.6f, 0.5f, 2, F(spearman, 2, Fr), F(wraith, 1, Fr), F(heavy, 1, Fr), F(archer, 2, Bk));
            }),
            k.Stage(3, "崩れた砦", "半分崩れた石の砦。死者を呼ぶ灯籠を3つ壊せ。壊すまで英霊が湧き続ける。", "ruined_fort", gFort, oFort, new Vector2(0.15f, 0.68f), 15.9f, 5.3f, st =>
            {
                Wave(st, "砦の門", 2.8f, 0.45f, 1, F(gravekeeper, 1, Fr), F(spearman, 2, Fr));
                WaveData w = Wave(st, "死者を呼ぶ灯籠", 3.0f, 0.4f, 1, F(gravekeeper, 2, Fr), F(spearman, 1, Fr), F(archer, 1, Bk));
                Destroy(w, "死者を呼ぶ灯籠", true,
                    k.Target("calling_lantern", "calling_lantern_broken", -2.2f, 4.2f, 540f, 8f, 0f, 0f, 1.2f), k.Target("calling_lantern", "calling_lantern_broken", 0f, 4.8f, 540f, 8f, 0f, 0f, 1.2f), k.Target("calling_lantern", "calling_lantern_broken", 2.2f, 4.2f, 540f, 8f, 0f, 0f, 1.2f));
            }, st => k.Piece(st, "fort", "collapsed_tower", -2.6f, 6.0f)),
            k.Stage(4, "将軍の陣跡", "破れた天幕と旗の陣跡。英霊の将軍と旗手。旗手が将軍を守るので、旗手から倒せ。", "general_camp", gFort, oFort, new Vector2(0.15f, 0.50f), 16.1f, 5.35f, st =>
            {
                Wave(st, "陣跡", 2.8f, 0.45f, 1, F(spearman, 2, Fr), F(heavy, 1, Fr), F(archer, 1, Bk));
                WaveData boss = Wave(st, "英霊の将軍", 2.8f, 0.4f, 1, F(general, 1, N0), F(bannerman, 1, N0));
                Reinforce(boss, 12f, 2, 10f, spearman, archer);
            }, st => k.Piece(st, "fort", "command_tent", 2.4f, 6.5f)),
            k.Stage(5, "塹壕の跡", "土の塹壕と木の杭。聖騎士の聖盾と、呪術の亡霊の呪い。", "old_trenches", gFort, oFort, new Vector2(0.25f, 0.45f), 16.3f, 5.4f, st =>
            {
                Wave(st, "塹壕", 2.8f, 0.45f, 1, F(paladin, 2, Fr), F(hexer, 1, Bk));
                Wave(st, "杭の列", 2.6f, 0.5f, 2, F(paladin, 2, Fr), F(spearman, 1, Fr), F(hexer, 2, Bk));
                Wave(st, "塹壕の奥", 2.6f, 0.5f, 2, F(paladin, 2, Fr), F(heavy, 1, Fr), F(hexer, 1, Bk), F(archer, 1, Bk));
            }),
            k.Stage(6, "霧の墓地", "霧の立つ墓地。祈り手の英霊の加護。霧の中を60秒しのげ。", "misty_graveyard", gGrave, oGrave, new Vector2(0.45f, 0.60f), 16.5f, 5.45f, st =>
            {
                Wave(st, "墓地", 2.8f, 0.45f, 1, F(prayer, 1, Bk), F(wraith, 2, Fr));
                WaveData w = Wave(st, "霧", 2.2f, 0.3f, 1, F(wraith, 1, N0), F(spearman, 1, N0), F(prayer, 1, N0), F(hexer, 1, N0));
                Survive(w, 60f);
                Wave(st, "墓地の奥", 2.6f, 0.5f, 2, F(prayer, 2, Bk), F(paladin, 1, Fr), F(wraith, 1, Fr));
            }, st => k.Piece(st, "graveyard", "angel_statue", 0f, 7.0f)),
            k.Stage(7, "廃墟の村", "焼け落ちた村。魔術師の炎と、鐘撞きの鎮魂の鐘。", "ruined_village", gRuins, oRuins, new Vector2(0.45f, 0.45f), 16.7f, 5.5f, st =>
            {
                Wave(st, "村の入口", 2.8f, 0.45f, 1, F(mage, 1, Bk), F(bellringer, 1, Mi), F(spearman, 1, Fr));
                Wave(st, "焼けた家", 2.6f, 0.5f, 2, F(mage, 2, Bk), F(bellringer, 1, Mi), F(paladin, 1, Fr), F(wraith, 1, Fr));
                Wave(st, "村の奥", 2.6f, 0.5f, 2, F(mage, 2, Bk), F(bellringer, 2, Mi), F(heavy, 1, Fr), F(archer, 1, Bk));
            }, st => k.Piece(st, "ruins", "collapsed_house", -2.4f, 6.0f)),
            k.Stage(8, "魔導士の塔跡", "崩れた魔導の塔。大戦の大魔導士は結界の柱を3本立てる。柱を壊してから本人を倒せ。", "mage_tower_ruins", gRuins, oRuins, new Vector2(0.88f, 0.75f), 16.9f, 5.55f, st =>
            {
                Wave(st, "塔の跡", 2.8f, 0.45f, 1, F(mage, 2, Bk), F(paladin, 1, Fr));
                WaveData w = Wave(st, "結界の柱", 3.0f, 0.4f, 1, F(mage, 1, Bk), F(hexer, 1, Bk));
                Destroy(w, "結界の柱", true,
                    k.Target("barrier_pillar", "barrier_pillar_broken", -2.2f, 4.2f, 700f, 12f, 1.5f, 80f, 1.2f), k.Target("barrier_pillar", "barrier_pillar_broken", 0f, 4.8f, 700f, 12f, 1.5f, 80f, 1.2f), k.Target("barrier_pillar", "barrier_pillar_broken", 2.2f, 4.2f, 700f, 12f, 1.5f, 80f, 1.2f));
                WaveData boss = Wave(st, "大戦の大魔導士", 2.8f, 0.4f, 1, F(archmage, 1, N0), F(mage, 1, N0), F(hexer, 1, N0));
                Reinforce(boss, 12f, 2, 10f, mage, hexer);
            }, st => k.Piece(st, "ruins", "tower_base", 0f, 7.5f)),
            k.Stage(9, "封印の戦場", "巨大なクレーターの戦場。全部の英霊が混ざる。", "sealing_battlefield", gField, oField, new Vector2(0.80f, 0.55f), 17.1f, 5.6f, st =>
            {
                Wave(st, "クレーターの縁", 2.8f, 0.45f, 1, F(spearman, 2, Fr), F(archer, 1, Bk), F(hexer, 1, Bk));
                Wave(st, "クレーター", 2.6f, 0.5f, 2, F(paladin, 1, Fr), F(heavy, 1, Fr), F(wraith, 1, Fr), F(mage, 1, Bk), F(prayer, 1, Bk), F(bellringer, 1, Mi));
                Wave(st, "戦場の中心", 2.6f, 0.5f, 2, F(gravekeeper, 1, Fr), F(spearman, 2, Fr), F(archer, 2, Bk), F(hexer, 1, Bk), F(prayer, 1, Bk));
            }, st => k.Piece(st, "battlefield", "crater_rock", 2.4f, 6.5f)),
            k.Stage(10, "呪いの鐘楼", "傾いた鐘楼。呪いの鐘を2つ壊せ。鐘が鳴っている間、英霊の魂はすぐ起き上がる。", "cursed_belfry", gGrave, oGrave, new Vector2(0.62f, 0.60f), 17.3f, 5.65f, st =>
            {
                Wave(st, "鐘楼の下", 2.8f, 0.45f, 1, F(bellringer, 2, Mi), F(wraith, 1, Fr));
                WaveData w = Wave(st, "呪いの鐘", 3.0f, 0.4f, 1, F(bellringer, 1, Mi), F(gravekeeper, 1, Fr), F(spearman, 1, Fr), F(prayer, 1, Bk));
                Destroy(w, "呪いの鐘", false,
                    k.Target("cursed_bell", "cursed_bell_broken", -1.6f, 4.6f, 650f, 10f, 1.5f, 80f, 1.2f), k.Target("cursed_bell", "cursed_bell_broken", 1.6f, 4.6f, 650f, 10f, 1.5f, 80f, 1.2f));
                CursedBells(w, 0.8f);
            }, st => k.Piece(st, "graveyard", "bell_tower", 0f, 7.5f)),
            k.Stage(11, "英雄の霊廟", "石の棺が並ぶ霊廟。英霊の精鋭。", "hero_mausoleum", gAltar, oAltar, new Vector2(0.50f, 0.78f), 17.5f, 5.7f, st =>
            {
                Wave(st, "霊廟", 2.8f, 0.45f, 1, F(paladin, 2, Fr), F(archer, 1, Bk), F(mage, 1, Bk), F(prayer, 1, Bk));
                Wave(st, "棺の列", 2.6f, 0.5f, 2, F(heavy, 2, Fr), F(spearman, 1, Fr), F(hexer, 2, Bk), F(bellringer, 1, Mi), F(archer, 1, Bk));
                Wave(st, "霊廟の奥", 2.6f, 0.5f, 2, F(gravekeeper, 2, Fr), F(paladin, 1, Fr), F(mage, 2, Bk), F(prayer, 1, Bk));
            }, st => k.Piece(st, "c11_altar", "stone_coffin", -2.4f, 6.5f)),
            k.Stage(12, "大戦の中心", "封印の戦いがあった中心の祭壇。半魔族の宰相は死者の行軍で骸骨を起こし、倒れると三英傑を呼び出す。宰相が集めた魂が多いほど3人は強い。", "war_center_altar", gAltar, oAltar, new Vector2(0.50f, 0.93f), 17.7f, 5.7f, st =>
            {
                Wave(st, "祭壇", 2.8f, 0.45f, 1, F(spearman, 2, Fr), F(paladin, 1, Fr), F(archer, 1, Bk), F(mage, 1, Bk));
                WaveData boss = Wave(st, "半魔族の宰相", 2.8f, 0.4f, 1, F(chancellor, 1, N0), F(spearman, 2, N0), F(gravekeeper, 1, N0));
                Reinforce(boss, 10f, 3, 8f, spearman, gravekeeper, hexer);
                WaveData heroes = Wave(st, "三英傑", 2.8f, 0.4f, 1, F(hero, 1, N0), F(dwarfHero, 1, N0), F(elfHero, 1, N0), F(paladin, 1, N0), F(archer, 1, N0));
                Reinforce(heroes, 12f, 2, 10f, spearman, archer);
            }, st => k.Piece(st, "c11_altar", "black_altar", 0f, 8.0f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("11章を作成しました（C11_Stage01〜12）");
    }

    // 起き上がる：Prefab に RisesAgain を付ける（prefab は自分自身）
    static void Rises(GameObject obj, Sprite soul)
    {
        RisesAgain r = obj.GetComponent<RisesAgain>();
        if (r == null) r = obj.AddComponent<RisesAgain>();
        r.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(obj)) ?? obj; r.riseAfter = 3f; r.soulSprite = soul;
    }

    static void SoulPowered(GameObject obj) { if (obj.GetComponent<SoulPowered>() == null) obj.AddComponent<SoulPowered>(); }

    // 呪いの鐘楼：鐘がある間は魂がすぐ起き上がる
    static void CursedBells(WaveData wave, float riseAfter) => wave.soulRiseAfter = riseAfter;
}
