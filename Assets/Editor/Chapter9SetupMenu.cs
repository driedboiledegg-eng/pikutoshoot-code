using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 9章（巨大生物の大陸）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER9_PLAN.md。値は【仮】）
//   武器5（2026-11-09 作り直し）：大亀の甲片・大鷲の羽矢・巨獣の角投げ・雷鹿の角杖・嵐羽の爪（竜の民と巨大生物が持つ）。仕組み：Battle/Weapons/Chapter9/（殻割れの印 ShellCrackMark・落雷 SkyBolt・Chapter9Hits）
//   嵐羽の爪の出どころ「竜の民の祈り手」は敵の絵が無いので作っていない。今は嵐を呼ぶ大鷲（8ステージ）が持つ
//   敵13：動物3・巨大生物3（ウェーブの最後に出る）・竜に仕える民4・大亀・大鷲・ドラゴン。民は9章の武器
//   【仮】1〜2章の動物の色違いは作っていない（1〜2章の動物をそのまま混ぜる）。巨大生物は Wave の最後の項目に置く（倒すまで次へ進まない）
public static class Chapter9SetupMenu
{
    [MenuItem("Tools/ストーリー/9章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);
    [MenuItem("Tools/ストーリー/9章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("9章を作成", "9章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(9) { rebuildWaves = rebuild, goldReward = 900, deathCoinReward = 13 };
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;

        // ━━━ 武器（2026-11-09 作り直し。docs/WEAPON_128_TALLY.md の9章。直す1・足す4。やめた物（古亀の甲羅・嵐鷲の風切り羽・雷鹿の角剣）はもう作らない）━━━
        // 絵は Assets/assets/weapons/v2/ch9_*.png。巨大生物の素材（甲羅・羽・角・爪）で作られた竜の民の武器。巨大生物自身も同じ物を持つ（素材の元）
        Vector2 L = new Vector2(0.4f, 0.4f), M = new Vector2(0.55f, 0.55f), S = new Vector2(0.5f, 0.5f);
        WeaponData shellPiece = k.Weapon("GreatHornRam", "v2:ch9_great_turtle_shell_piece_idle", "大亀の甲片", "大亀の甲羅の破片を柄に付けた物。同じ敵に3回当てると殻が割れ、その敵へのダメージが全部の武器で1.5倍になる（大きい敵ほど長く続く）。巨大生物の大技も受け止められる。", WeaponRarity.R, WeaponElement.Physical, Mt, M, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Attack); Orbit(w, 1.4f, 0.8f, 60f, 95f, 0.35f); Shape(w, 0.9f, 0f); Timing(w, 2.2f, 0.1f, 1.4f, 1.8f);
            Power(w, 34f, 0.7f, 0.3f); Hits(w, 1); w.slashRadius = 1.0f; Targets(w, 2); w.hitKnockback = 2.5f; w.crackHits = 3; w.crackAnySize = true; w.giantGuard = true;
            Art(w, placed: new[] { "ch9_great_turtle_shell_piece_mark" });
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData featherBow = k.Weapon("GreatEagleFeatherArrowBow", "v2:ch9_great_eagle_feather_arrow_bow_idle", "大鷲の羽矢", "大鷲の羽で作った矢を放つ弓。羽矢はしっかり曲がって敵を追いかけ、追いながら速くなる（刻印の追尾より強く曲がる）。", WeaponRarity.R, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Draw, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 75f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 1.1f, 1.5f);
            Power(w, 22f, 0.5f, 0.1f); Shot(w, 9f, 0f, 1, 0.5f); w.strongHoming = 240f; w.homingAccel = 0.6f;
            Art(w, bullet: "ch9_great_eagle_feather_arrow_bow_bullet_arrow", bulletScale: 1.1f);
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData hornThrow = k.Weapon("GiantBeastHornThrow", "v2:ch9_giant_beast_horn_idle", "巨獣の角投げ", "巨獣の太い角をそのまま投げる。遅くて大きい。当てた敵が大きいほどダメージが増える（巨大生物向け）。投げている間は手元が空。", WeaponRarity.R, WeaponElement.Physical, ThrowTemplate, M, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.3f, 2.3f, 60f, 45f, 0.35f); Timing(w, 6.5f, 0.12f, 1.6f, 2.2f);
            Power(w, 36f, 0.75f, 0.3f); Shot(w, 7f, 0f, 1, 1.3f); w.sizePowerRate = 0.3f; w.hideWhileFlying = true;
            Art(w, bullet: "ch9_giant_beast_horn_idle", bulletScale: 0.55f);
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData antlerStaff = k.Weapon("ThunderStagAntlerStaff", "v2:ch9_thunder_stag_antler_staff_idle", "雷鹿の角杖", "雷を呼ぶ大鹿の角の杖。魔法の武器。弾は上空へ撃ち上がり、0.7秒後に敵が一番固まっている所へ落雷（範囲）。敵を狙わず群れを狙う。", WeaponRarity.R, WeaponElement.Magic, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.5f, 65f, 45f, 0.3f); Timing(w, 6.5f, 0.1f, 1.5f, 2.0f);
            Power(w, 26f, 0.55f, 0.2f); Shot(w, 12f, 0f, 1, 0.8f); w.skyBoltRadius = 1.4f; w.skyBoltDelay = 0.7f;
            Art(w, bullet: "ch9_thunder_stag_antler_staff_bullet_orb", bulletScale: 0.9f, placed: new[] { "ch9_thunder_stag_antler_staff_bolt", "ch9_thunder_stag_antler_staff_warning" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData stormClaws = k.Weapon("StormFeatherClaws", "v2:ch9_storm_feather_claws_idle", "嵐羽の爪", "嵐の鷲の羽をあしらった爪。魔法の武器。相手の残りHPの割合で連撃の回数が変わる（満タン5回・半分3回・瀕死1回）。削り始めに強く、止めは他の武器に任せる。", WeaponRarity.R, WeaponElement.Magic, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.1f, 0.65f, 110f, 160f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.7f, 0.05f, 0.6f, 0.9f);
            Power(w, 9f, 0.2f, 0.1f); Hits(w, 5); w.slashRadius = 0.75f; Targets(w, 1); w.hpRatioHits = 5;
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.7f, 1f));
        });
        WeaponData eShellPiece = k.EnemyCopy(shellPiece), eFeatherBow = k.EnemyCopy(featherBow), eHornThrow = k.EnemyCopy(hornThrow), eAntlerStaff = k.EnemyCopy(antlerStaff), eStormClaws = k.EnemyCopy(stormClaws);

        AccessoryData fang = k.Accessory("GiantsFang_Data", "giants_fang", "巨獣の牙", "岩角の巨獣の牙。攻撃が上がる【仮：大きい敵に強くなる効果は後で】", 2, AccessoryEffectType.AttackUp, new[] { 4f, 1f, 1f, 1f, 3f });
        AccessoryData scale = k.Accessory("DragonScale_Data", "dragon_scale", "竜の鱗", "ドラゴンの鱗。守りが固くなる（受けるダメージが減る）", 3, AccessoryEffectType.DefenseUp, new[] { 4f, 1f, 1f, 1f, 3f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge, Zz = EnemyMovementType.Zigzag;
        GameObject boar = k.Enemy("牙猪", "c9_tusk_boar", "Profile_C9TuskBoar", EnemyClass.C, 220f, 0.9f, 18f, 30, 6f, Ch, null, null);
        GameObject lizard = k.Enemy("大とかげ", "c9_big_lizard", "Profile_C9BigLizard", EnemyClass.C, 260f, 0.65f, 16f, 30, 8f, St, null, null);
        GameObject eagle = k.Enemy("狩猟の鷲", "c9_hunting_eagle", "Profile_C9HuntingEagle", EnemyClass.C, 150f, 1.0f, 15f, 28, 3f, Zz, null, null);
        GameObject rockBeast = k.Enemy("岩角の巨獣", "c9_rock_horn_beast", "Profile_C9RockHornBeast", EnemyClass.B, 900f, 0.5f, 26f, 120, 14f, Ch, eHornThrow, null, o => { Big(o, 0.55f); Hold(o, fang); });
        GameObject stag = k.Enemy("雷を呼ぶ大鹿", "c9_thunder_stag", "Profile_C9ThunderStag", EnemyClass.B, 800f, 0.7f, 24f, 120, 10f, Kd, eAntlerStaff, null, o => Big(o, 0.55f));
        GameObject ape = k.Enemy("群れの長の大猿", "c9_great_ape", "Profile_C9GreatApe", EnemyClass.B, 1000f, 0.6f, 28f, 130, 12f, Ch, null, null, o => Big(o, 0.55f));
        GameObject warrior = k.Enemy("竜の民の戦士", "c9_dragon_warrior", "Profile_C9DragonWarrior", EnemyClass.C, 260f, 0.7f, 20f, 36, 8f, Kd, eHornThrow, null);
        GameObject archer = k.Enemy("竜の民の射手", "c9_dragon_archer", "Profile_C9DragonArcher", EnemyClass.C, 180f, 0.55f, 20f, 36, 4f, Kd, eFeatherBow, null);
        GameObject guardian = k.Enemy("竜の民の守り手", "c9_dragon_guardian", "Profile_C9DragonGuardian", EnemyClass.C, 320f, 0.55f, 16f, 36, 12f, St, null, eShellPiece);
        GameObject priestess = k.Enemy("竜の巫女", "c9_dragon_priestess", "Profile_C9DragonPriestess", EnemyClass.C, 200f, 0.5f, 18f, 40, 5f, Kd, eAntlerStaff, null);
        GameObject turtle = k.Enemy("山のような大亀", "c9_mountain_turtle", "Profile_C9MountainTurtle", EnemyClass.B, 1600f, 0.3f, 26f, 160, 20f, St, null, eShellPiece, o => Big(o, 0.6f));
        GameObject stormEagle = k.Enemy("嵐を呼ぶ大鷲", "c9_storm_eagle", "Profile_C9StormEagle", EnemyClass.B, 1100f, 1.0f, 28f, 160, 8f, Zz, null, eStormClaws, o => Big(o, 0.55f));
        GameObject dragon = k.Enemy("ドラゴン", "c9_dragon", "Profile_C9Dragon", EnemyClass.A, 2600f, 0.4f, 36f, 320, 16f, Kd, null, null, o => { Big(o, 0.7f); Hold(o, scale); });
        k.Portrait("Profile_C9Dragon", "dragon");
        foreach (string p in new[] { "Profile_C9MountainTurtle", "Profile_C9StormEagle", "Profile_C9Dragon" }) Entrance(p);

        Chapter9SkillsMenu.Build();

        ContinentData continent = k.Continent();
        if (continent == null) return;
        GroundLayerSet gForest = k.Layers("Forest", 1901, "ground_forest"), gGrass = k.Layers("Grassland", 1902, "ground_grassland"), gRocky = k.Layers("RockyMountain", 1903, "ground_rocky_mountain"),
            gLake = k.Layers("Lakeside", 1904, "ground_lakeside"), gNest = k.Layers("DragonNest", 1905, "ground_dragon_nest");
        GroundObjectSet oForest = k.Objects("Forest", 2901, 0.2f, "forest"), oGrass = k.Objects("Grassland", 2902, 0.18f, "grassland"), oRocky = k.Objects("RockyMountain", 2903, 0.18f, "rocky_mountain"),
            oLake = k.Objects("Lakeside", 2904, 0.16f, "lakeside"), oNest = k.Objects("DragonNest", 2905, 0.16f, "dragon_nest");
        k.Tune(oForest, "forest", "giant_trunk", 1f, 2.6f, 0.3f); k.Tune(oGrass, "grassland", "lone_tree", 0.8f, 2.4f, 0.3f);
        k.Tune(oRocky, "rocky_mountain", "rock_pillar", 1f, 2.4f, 0.3f); k.Tune(oLake, "lakeside", "rib_cage", 0.6f, 2.6f, 0.3f); k.Tune(oNest, "dragon_nest", "dragon_statue", 0.5f, 2.8f, 0.3f);

        // 1〜2章の動物（色違いの代わりにそのまま）
        GameObject wolf = LoadEnemy("狼"), bear = LoadEnemy("熊"), deer = LoadEnemy("鹿"), hawk = LoadEnemy("鷹");

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "巨木の森", "家より大きな木の森。牙猪の咆哮。ウェーブの最後に岩角の巨獣が出る。倒すまで次へ進まない。", "giant_forest", gForest, oForest, new Vector2(0.25f, 0.28f), 12f, 4.2f, st =>
            {
                Wave(st, "巨木", 2.8f, 0.45f, 1, F(boar, 2, N0), F(wolf, 2, N0));
                Wave(st, "獣道", 2.6f, 0.5f, 1, F(boar, 2, N0), F(wolf, 2, N0), F(deer, 1, N0), F(rockBeast, 1, N0));
            }, st => k.Piece(st, "forest", "giant_trunk", -2.6f, 6.0f)),
            k.Stage(2, "獣道の草原", "背の高い草の草原。大とかげの脱皮、狩猟の鷲の加護。最後に岩角の巨獣。", "beast_grassland", gGrass, oGrass, new Vector2(0.68f, 0.30f), 12.2f, 4.25f, st =>
            {
                Wave(st, "草原", 2.8f, 0.45f, 1, F(lizard, 2, N0), F(eagle, 2, N0), F(hawk, 1, N0));
                Wave(st, "群れ", 2.6f, 0.5f, 1, F(boar, 2, N0), F(lizard, 1, N0), F(eagle, 2, N0), F(rockBeast, 1, N0));
            }),
            k.Stage(3, "角の谷", "大きな角の跡が残る谷。群れの暴走を45秒しのげ。", "horn_valley", gRocky, oRocky, new Vector2(0.72f, 0.42f), 12.4f, 4.3f, st =>
            {
                Wave(st, "谷の入口", 2.8f, 0.45f, 1, F(boar, 2, N0), F(deer, 2, N0));
                WaveData w = Wave(st, "暴走", 2.0f, 0.3f, 1, F(boar, 1, N0), F(wolf, 1, N0), F(lizard, 1, N0), F(deer, 1, N0), F(bear, 1, N0));
                Survive(w, 45f);
                Wave(st, "谷の奥", 2.6f, 0.5f, 1, F(lizard, 2, N0), F(eagle, 2, N0), F(boar, 1, N0));
            }),
            k.Stage(4, "古亀の湖", "島のような亀が眠る湖。山のような大亀が甲羅にこもり、山崩しを踏む。", "turtle_lake", gLake, oLake, new Vector2(0.22f, 0.55f), 12.6f, 4.35f, st =>
            {
                Wave(st, "湖畔", 2.8f, 0.45f, 1, F(lizard, 2, N0), F(eagle, 1, N0), F(boar, 1, N0));
                WaveData boss = Wave(st, "山のような大亀", 2.8f, 0.4f, 1, F(turtle, 1, N0), F(lizard, 2, N0));
                Reinforce(boss, 12f, 3, 10f, Nameless, lizard, boar);
            }),
            k.Stage(5, "大猿の岩山", "岩の柱が並ぶ山。群れの長の大猿の巨獣の行進。", "ape_mountain", gRocky, oRocky, new Vector2(0.72f, 0.62f), 12.8f, 4.4f, st =>
            {
                Wave(st, "岩の柱", 2.8f, 0.45f, 1, F(boar, 2, N0), F(eagle, 2, N0), F(bear, 1, N0));
                Wave(st, "大猿の縄張り", 2.6f, 0.5f, 1, F(lizard, 2, N0), F(wolf, 2, N0), F(eagle, 1, N0), F(ape, 1, N0));
            }, st => k.Piece(st, "rocky_mountain", "rock_pillar", 2.4f, 6.0f)),
            k.Stage(6, "雷の高原", "雷の落ちる高原。雷を集める石柱を3つ壊せ。最後に雷を呼ぶ大鹿。", "thunder_plateau", gGrass, oGrass, new Vector2(0.50f, 0.65f), 13.0f, 4.45f, st =>
            {
                Wave(st, "高原", 2.8f, 0.45f, 1, F(deer, 2, N0), F(eagle, 2, N0), F(lizard, 1, N0));
                WaveData w = Wave(st, "雷の石柱", 3.0f, 0.4f, 1, F(deer, 2, N0), F(boar, 1, N0), F(eagle, 1, N0));
                Destroy(w, "雷の石柱", false,
                    k.Target("thunder_pillar", "thunder_pillar_broken", -2.2f, 4.2f, 500f, 10f, 1.5f, 60f, 1.2f), k.Target("thunder_pillar", "thunder_pillar_broken", 0f, 4.8f, 500f, 10f, 1.5f, 60f, 1.2f), k.Target("thunder_pillar", "thunder_pillar_broken", 2.2f, 4.2f, 500f, 10f, 1.5f, 60f, 1.2f));
                Wave(st, "雷鹿", 2.6f, 0.5f, 1, F(deer, 2, N0), F(lizard, 1, N0), F(stag, 1, N0));
            }),
            k.Stage(7, "竜の民の村", "竜の像のある村。竜に仕える民が初めて出る。竜の巫女の竜の息。最後に雷を呼ぶ大鹿。", "dragon_village", gForest, oForest, new Vector2(0.55f, 0.48f), 13.2f, 4.5f, st =>
            {
                Wave(st, "村の入口", 2.8f, 0.45f, 1, F(warrior, 2, Fr), F(archer, 1, Bk), F(priestess, 1, Bk));
                Wave(st, "竜の像", 2.6f, 0.5f, 2, F(guardian, 2, Fr), F(warrior, 1, Fr), F(archer, 2, Bk), F(priestess, 1, Bk), F(stag, 1, N0));
            }, st => k.Piece(st, "forest", "dragon_statue", 0f, 7.5f)),
            k.Stage(8, "嵐の断崖", "風の吹き荒れる断崖。嵐を呼ぶ大鷲が風で武器を押し広げ、急降下する。", "storm_cliff", gRocky, oRocky, new Vector2(0.85f, 0.72f), 13.4f, 4.55f, st =>
            {
                Wave(st, "断崖", 2.8f, 0.45f, 1, F(eagle, 3, N0), F(hawk, 2, N0));
                WaveData boss = Wave(st, "嵐を呼ぶ大鷲", 2.8f, 0.4f, 1, F(stormEagle, 1, N0), F(hawk, 2, N0));
                Reinforce(boss, 12f, 3, 10f, Nameless, eagle, hawk);
            }),
            k.Stage(9, "巨獣の墓場", "巨大な骨が眠る谷。全部の動物。最後に岩角の巨獣と雷を呼ぶ大鹿。", "giant_graveyard", gLake, oLake, new Vector2(0.22f, 0.80f), 13.6f, 4.6f, st =>
            {
                Wave(st, "骨の谷", 2.8f, 0.45f, 1, F(boar, 2, N0), F(lizard, 2, N0), F(eagle, 2, N0));
                Wave(st, "巨獣の眠り", 2.6f, 0.5f, 1, F(wolf, 2, N0), F(bear, 1, N0), F(deer, 1, N0), F(eagle, 1, N0), F(rockBeast, 1, N0), F(stag, 1, N0));
            }, st => k.Piece(st, "lakeside", "rib_cage", 0f, 7.0f)),
            k.Stage(10, "竜の参道", "竜の像が並ぶ石の参道。竜を呼ぶ角笛の台を2つ壊せ。", "dragon_road", gNest, oNest, new Vector2(0.50f, 0.78f), 13.8f, 4.65f, st =>
            {
                Wave(st, "参道", 2.8f, 0.45f, 1, F(warrior, 2, Fr), F(guardian, 1, Fr), F(archer, 2, Bk), F(boar, 1, N0));
                WaveData w = Wave(st, "角笛の台", 3.0f, 0.4f, 1, F(guardian, 2, Fr), F(priestess, 1, Bk), F(archer, 1, Bk), F(lizard, 1, N0));
                Destroy(w, "角笛の台", false, k.Target("horn_stand", "horn_stand_broken", -2.0f, 4.4f, 600f, 12f, 0f, 0f, 1.2f), k.Target("horn_stand", "horn_stand_broken", 2.0f, 4.4f, 600f, 12f, 0f, 0f, 1.2f));
            }),
            k.Stage(11, "竜の門", "山を削った巨大な門。竜に仕える民の精鋭。最後に群れの長の大猿。", "dragon_gate", gNest, oNest, new Vector2(0.52f, 0.86f), 14.0f, 4.7f, st =>
            {
                Wave(st, "門の前", 2.8f, 0.45f, 1, F(guardian, 2, Fr), F(warrior, 2, Fr), F(archer, 2, Bk), F(priestess, 1, Bk));
                Wave(st, "精鋭", 2.6f, 0.5f, 2, F(warrior, 3, Fr), F(guardian, 1, Fr), F(priestess, 2, Bk), F(archer, 1, Bk), F(ape, 1, N0));
            }, st => k.Piece(st, "dragon_nest", "gate_pillar", -2.4f, 6.5f)),
            k.Stage(12, "竜の巣", "山の頂の巨大な巣。ドラゴンを中心に、竜に仕える民が無限に湧く。ドラゴンが倒れると、人の敵の黒い影が薄くなる。", "dragon_nest", gNest, oNest, new Vector2(0.50f, 0.95f), 14.2f, 4.7f, st =>
            {
                Wave(st, "巣の縁", 2.8f, 0.45f, 1, F(guardian, 2, Fr), F(warrior, 2, Fr), F(archer, 1, Bk), F(priestess, 1, Bk));
                WaveData boss = Wave(st, "ドラゴン", 2.8f, 0.4f, 1, F(dragon, 1, N0), F(warrior, 2, N0), F(archer, 1, N0));
                Reinforce(boss, 7f, 5, 6f, Nameless, warrior, archer, guardian, priestess);
            }, st => k.Piece(st, "dragon_nest", "treasure_pile", 2.4f, 6.5f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("9章を作成しました（C9_Stage01〜12）");
    }
}
