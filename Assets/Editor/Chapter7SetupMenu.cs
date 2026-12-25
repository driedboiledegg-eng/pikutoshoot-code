using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 7章（流刑の島）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER7_PLAN.md。値は【仮】）
//   武器10（2026-11-09 作り直し）：棘骨の棍棒・獣骨の弓・砂裂きの剛弓・毒針の吹き筒・黒曜の山刀・返し鉤の投索・瘴気の呪玉・呪棘の腕輪・連環投刃・血砂の数珠（破城棍・鉄輪刃は3章の大地砕き・不壊の盾を改名）
//   仕組み（Battle/Weapons/Chapter7/）：毒・縫い止め・ためる（投石紐）・血の見返り。棍棒の連撃は4章の鎖鋸の重ね、呪盾の棘は3章の大盾の重ね
//   【仮】先読みの双刃の「構えを潰す」は無い（速い連撃だけ）。原生生物の形（蛸・蛇）は四つ足の組み立てで代用
//   敵15：島の戦士6・囚人2・原生生物4・大顎の主・毒沼の女王・島のリーダー。アクセサリ2
public static class Chapter7SetupMenu
{
    [MenuItem("Tools/ストーリー/7章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);
    [MenuItem("Tools/ストーリー/7章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("7章を作成", "7章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(7) { rebuildWaves = rebuild, goldReward = 700, deathCoinReward = 11 };
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;

        // ━━━ 武器（2026-11-09 作り直し。docs/WEAPON_128_TALLY.md の7章。直す5・足す5。投石紐は1章へ（P1_Sling）、獣骨の呪盾はやめた。破城棍・鉄輪刃は3章の大地砕き・不壊の盾を改名）━━━
        Vector2 L = new Vector2(0.4f, 0.4f), M = new Vector2(0.55f, 0.55f), S = new Vector2(0.5f, 0.5f);
        WeaponData club = k.Weapon("DemonThornClub", "v2:ch7_thorn_bone_club_idle", "棘骨の棍棒", "棍棒の戦士の棘骨の棍棒。当て続けるほど重く速くなる（6重ねまで）。空振りが続くと戻る。", WeaponRarity.C, WeaponElement.Physical, Mt, L, w =>
        {
            Melee(w, MeleeMotion.Smash, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 80f, 120f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.08f, 0.9f, 1.2f);
            Power(w, 22f, 0.45f, 0.1f); Hits(w, 1); w.slashRadius = 0.9f; Targets(w, 2); w.hitKnockback = 1.5f; w.rampPerHit = 0.2f;
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData boneBow = k.Weapon("MightyBow", "v2:ch7_beast_bone_bow_idle", "獣骨の弓", "剛弓の戦士の弓。長く引いて撃ち、当てた敵をその場に2秒縫い止める。", WeaponRarity.C, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Draw, WeaponType.Attack); Orbit(w, 1.2f, 2.6f, 60f, 40f, 0.35f); Timing(w, 7.0f, 0.15f, 1.8f, 2.4f);
            Power(w, 34f, 0.7f, 0.3f); Shot(w, 18f, 0f, 1, 1.5f); w.pinSeconds = 2f;
            Art(w, bullet: "ch7_beast_bone_bow_bullet_arrow", bulletScale: 0.5f);
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f));
        });
        WeaponData sandBow = k.Weapon("SandGreatbow", "v2:ch7_sand_splitter_greatbow_idle", "砂裂きの剛弓", "砂塵の狩人の剛弓。3本の矢を扇に放ち、どれも敵を貫く。", WeaponRarity.R, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Draw, WeaponType.Attack); Orbit(w, 1.2f, 2.6f, 60f, 40f, 0.35f); Timing(w, 6.5f, 0.15f, 1.6f, 2.2f);
            Power(w, 26f, 0.55f, 0.2f); Shot(w, 17f, 0f, 1, 1.0f); w.spreadCount = 3; w.spreadAngle = 12f; w.alwaysPierce = true;
            Art(w, bullet: "ch7_sand_splitter_greatbow_bullet_arrow", bulletScale: 0.5f);
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData blowgun = k.Weapon("PoisonBlowgun", "v2:ch7_poison_blowgun_idle", "毒針の吹き筒", "吹き矢の狩人の吹き筒。小さく速い針。当てるたびに毒を重ね（5つまで）、毒は守りを無視して削る。", WeaponRarity.C, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.3f, 80f, 60f, 0.3f); Timing(w, 6.0f, 0.06f, 0.6f, 0.9f);
            Power(w, 6f, 0.15f, 0f); Shot(w, 20f, 0f, 1, 0.2f); w.poisonPerHit = 0.4f;
            Art(w, bullet: "ch7_poison_blowgun_bullet_dart", bulletScale: 0.6f);
            Engrave(w, (UniqueEffectType.TripleShot, 1f, 0f), (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Lifesteal, 0.04f, 0f));
        });
        WeaponData machete = k.Weapon("ObsidianBloodSword", "v2:ch7_obsidian_machete_idle", "黒曜の山刀", "黒曜の剣士の山刀。湾曲した刃の素早い連続斬り。当てた敵に出血を重ね（3つまで）、守りを無視して削る。", WeaponRarity.C, WeaponElement.Physical, Mt, M, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 100f, 150f, 0.2f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.06f, 0.7f, 1.0f);
            Power(w, 18f, 0.4f, 0.1f); Hits(w, 3); w.slashRadius = 0.85f; Targets(w, 2); w.bleedPerHit = 0.15f;
            Engrave(w, (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData hookRope = k.Weapon("BarbedHookRope", "v2:ch7_barbed_hook_rope_idle", "返し鉤の投索", "鉤縄の狩人の投索。鉤を投げて弾を引っ掛け、手元へ引き戻す。鉤が防ぐ力（一撃×3）を持ち、引っ掛けた弾と戻る途中で触れた弾を削る。", WeaponRarity.C, WeaponElement.Physical, Rt, M, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Defense); Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 5.0f, 0.1f, 1.0f, 1.4f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 10f, 0f, 1, 0.5f); w.blockMultiplier = 3f; w.boomerangFlight = true; w.returnPower = 1f; w.hideWhileFlying = false; w.hookPullRadius = 1.0f;
            Art(w, bullet: "ch7_barbed_hook_rope_hook", bulletScale: 1.2f, parts: new[] { "ch1_fisher_harpoon_rope" });
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData miasmaOrb = k.Weapon("MiasmaOrb", "v2:ch7_miasma_cursed_orb_idle", "瘴気の呪玉", "毒沼の呪術師の呪玉。魔法の武器。当たった所に瘴気の雲を4秒残す。雲の中の敵は1秒ごとに最大HPの1%を失う（ボスにも効く）。同じ敵には雲1つ分しか効かない。", WeaponRarity.R, WeaponElement.Magic, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.1f, 2.3f, 70f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 1.6f, 2.0f);
            Power(w, 8f, 0.2f, 0f); Shot(w, 9f, 0f, 1, 0.3f); w.miasmaSeconds = 4f; w.miasmaRate = 0.01f; w.miasmaRadius = 1.2f;
            Art(w, bullet: "ch7_miasma_cursed_orb_bullet_orb", bulletScale: 0.9f, placed: new[] { "ch7_miasma_cursed_orb_cloud_1", "ch7_miasma_cursed_orb_cloud_2" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f));
        });
        WeaponData thornBracelet = k.Weapon("CursedThornBracelet", "v2:ch7_cursed_thorn_bracelet_idle", "呪棘の腕輪", "罠師の腕輪。魔法の武器。斬った敵に呪いの棘を仕込み、その敵が動くたびに動いた分だけ削る（3秒。止まっていれば減らない）。", WeaponRarity.C, WeaponElement.Magic, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.2f, 0.7f, 95f, 140f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.9f, 0.06f, 0.8f, 1.1f);
            Power(w, 16f, 0.35f, 0.1f); Hits(w, 2); w.slashRadius = 0.8f; Targets(w, 2); w.curseMoveRate = 0.3f; w.curseSeconds = 3f;
            Art(w, placed: new[] { "ch7_cursed_thorn_bracelet_thorns" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData chainRings = k.Weapon("ForesightTwinBlades", "v2:ch7_chain_rings_idle", "連環投刃", "神算の策士の連環。守りの武器。複数の環がプレイヤーの周りを回り続け、触れるたびに一撃×2を弾HPから引く。環は消えず、同じ弾には少し間を置いてまた当たる。", WeaponRarity.SR, WeaponElement.Physical, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Defense); Orbit(w, 1.1f, 2.0f, 70f, 50f, 0.3f); Timing(w, 3.0f, 0.1f, 1.0f, 999f);
            Power(w, 16f, 0.35f, 0.1f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 2f; w.ringGuardCount = 4; w.ringGuardRadius = 1.1f;
            Art(w, parts: new[] { "ch7_chain_rings_ring" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData bloodBeads = k.Weapon("BloodSandBeads", "v2:ch7_blood_sand_prayer_beads_idle", "血砂の数珠", "砂海の賢者の数珠。血の守り。珠を弾へ飛ばして消す普通の迎撃だが、払うHPが消した弾のHPに比例する。小さな弾はほぼ無料、ボスの大弾は高くつく。", WeaponRarity.SR, WeaponElement.Blood, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.2f, 75f, 55f, 0.3f); Timing(w, 5.0f, 0.1f, 1.0f, 1.3f);
            Power(w, 16f, 0.35f, 0.1f); Shot(w, 11f, 0f, 1, 0.3f); w.blockMultiplier = 4f; w.bloodCost = 0f; w.bloodCostPerBulletHp = 0.0002f;
            Art(w, attack: "ch7_blood_sand_prayer_beads_attack", bullet: "ch7_blood_sand_prayer_beads_bullet_bead", bulletScale: 0.9f);
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
        });

        WeaponData eClub = k.EnemyCopy(club), eBow = k.EnemyCopy(boneBow), eSandBow = k.EnemyCopy(sandBow), eBlow = k.EnemyCopy(blowgun),
            eMachete = k.EnemyCopy(machete), eHook = k.EnemyCopy(hookRope), eMiasma = k.EnemyCopy(miasmaOrb), eThorn = k.EnemyCopy(thornBracelet),
            eRings = k.EnemyCopy(chainRings), eBeads = k.EnemyCopy(bloodBeads);
        WeaponData eSiegeClub = Load("Assets/Resources/WeaponData/Chapter3/E3_EarthBreaker.asset");       // 破城棍（3章の大地砕きを改名）
        WeaponData eRingBlade = Load("Assets/Resources/WeaponData/Chapter3/E3_UnbreakableShield.asset");  // 鉄輪刃（3章の不壊の盾を改名）

        AccessoryData shackle = k.Accessory("PrisonerShackle_Data", "prisoner_shackle", "囚人の枷", "首切り役人の囚人の枷。攻撃が上がる【仮：HPが少ないほど上がる効果は後で】", 1, AccessoryEffectType.AttackUp, new[] { 3f, 1f, 1f, 1f, 2f });
        AccessoryData fang = k.Accessory("VenomFang_Data", "venom_fang", "毒の牙", "毒沼の女王の牙。会心が出やすくなる【仮：物理の攻撃に毒が付く効果は後で】", 2, AccessoryEffectType.CriticalRateUp, new[] { 0.05f, 0.01f, 0.01f, 0.01f, 0.03f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge, Zz = EnemyMovementType.Zigzag;
        GameObject clubWarrior = k.Enemy("棍棒の戦士", "c7_club_warrior", "Profile_C7ClubWarrior", EnemyClass.C, 170f, 0.7f, 15f, 30, 5f, St, null, eClub, FirstDrop);
        GameObject slinger = k.Enemy("投石の戦士", "c7_slinger", "Profile_C7Slinger", EnemyClass.C, 110f, 0.55f, 14f, 28, 3f, Kd, eSandBow, null);
        GameObject archer = k.Enemy("剛弓の戦士", "c7_mighty_archer", "Profile_C7MightyArcher", EnemyClass.C, 120f, 0.5f, 17f, 30, 3f, Kd, eBow, null);
        GameObject hunter = k.Enemy("吹き矢の狩人", "c7_blowgun_hunter", "Profile_C7BlowgunHunter", EnemyClass.C, 100f, 0.65f, 12f, 28, 2f, Kd, eBlow, null);
        GameObject swordsman = k.Enemy("黒曜の剣士", "c7_obsidian_swordsman", "Profile_C7ObsidianSwordsman", EnemyClass.C, 190f, 0.7f, 18f, 32, 5f, Ch, null, eMachete);
        GameObject shaman = k.Enemy("骨盾の呪い師", "c7_hex_shaman", "Profile_C7HexShaman", EnemyClass.C, 160f, 0.55f, 12f, 30, 7f, Kd, eBeads, null);
        GameObject warden = k.Enemy("牢番の囚人", "c7_prison_warden", "Profile_C7PrisonWarden", EnemyClass.C, 140f, 0.55f, 12f, 28, 4f, St, null, eThorn);
        GameObject executioner = k.Enemy("首切り役人の囚人", "c7_executioner", "Profile_C7Executioner", EnemyClass.C, 160f, 0.5f, 14f, 30, 5f, St, null, eRingBlade, o => Hold(o, shackle));
        GameObject frog = k.Enemy("毒沼の蛙", "c7_poison_frog", "Profile_C7PoisonFrog", EnemyClass.C, 110f, 0.7f, 10f, 20, 2f, Zz, null, null);
        GameObject octopus = k.Enemy("墨吐きの大蛸", "c7_ink_octopus", "Profile_C7InkOctopus", EnemyClass.C, 150f, 0.4f, 11f, 24, 4f, Kd, null, null);
        GameObject volcanoLizard = k.Enemy("火山とかげ", "c7_volcano_lizard", "Profile_C7VolcanoLizard", EnemyClass.C, 170f, 0.6f, 14f, 24, 6f, St, null, null);
        GameObject mimicLizard = k.Enemy("擬態とかげ", "c7_mimic_lizard", "Profile_C7MimicLizard", EnemyClass.C, 130f, 0.75f, 12f, 22, 4f, Ch, null, null);
        GameObject greatJaw = k.Enemy("大顎の主", "c7_great_jaw", "Profile_C7GreatJaw", EnemyClass.A, 620f, 0.5f, 22f, 90, 10f, Ch, null, null, o => Big(o, 0.5f));
        GameObject swampQueen = k.Enemy("毒沼の女王", "c7_swamp_queen", "Profile_C7SwampQueen", EnemyClass.A, 580f, 0.45f, 20f, 100, 8f, Kd, eMiasma, null, o => { Big(o, 0.5f); Hold(o, fang); });
        GameObject leader = k.Enemy("島のリーダー", "c7_island_leader", "Profile_C7IslandLeader", EnemyClass.S, 820f, 0.85f, 24f, 200, 8f, Kd, eRings, null, o => Big(o, 0.44f));
        k.Portrait("Profile_C7IslandLeader", "island_leader");
        foreach (string p in new[] { "Profile_C7GreatJaw", "Profile_C7SwampQueen", "Profile_C7IslandLeader" }) Entrance(p);

        Chapter7SkillsMenu.Build();

        ContinentData continent = k.Continent();
        if (continent == null) return;
        GroundLayerSet gBeach = k.Layers("Beach", 1701, "ground_c7_beach"), gJungle = k.Layers("Jungle", 1702, "ground_jungle"), gSwamp = k.Layers("Swamp", 1703, "ground_swamp"),
            gVolcano = k.Layers("Volcano", 1704, "ground_volcano"), gVillage = k.Layers("Village", 1705, "ground_c7_village");
        GroundObjectSet oBeach = k.Objects("Beach", 2701, 0.16f, "c7_beach"), oJungle = k.Objects("Jungle", 2702, 0.22f, "jungle"), oSwamp = k.Objects("Swamp", 2703, 0.18f, "swamp"),
            oVolcano = k.Objects("Volcano", 2704, 0.18f, "volcano"), oVillage = k.Objects("Village", 2705, 0.16f, "c7_village");
        k.Tune(oBeach, "c7_beach", "wrecked_ship", 0.5f, 2.6f, 0.3f); k.Tune(oBeach, "c7_beach", "palm_tree", 1.5f, 1.8f, 0.2f);
        k.Tune(oJungle, "jungle", "huge_tree", 1f, 2.4f, 0.3f); k.Tune(oSwamp, "swamp", "dead_tree", 1f, 2.4f, 0.3f);
        k.Tune(oVolcano, "volcano", "obsidian_spire", 0.8f, 2.4f, 0.3f); k.Tune(oVolcano, "volcano", "beacon_tower", 0.5f, 2.6f, 0.3f);
        k.Tune(oVillage, "c7_village", "totem_pole", 1f, 2.2f, 0.3f); k.Tune(oVillage, "c7_village", "watchtower", 0.6f, 2.6f, 0.3f);

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "流刑の浜", "流刑船が着く黒い砂の浜。棍棒の戦士と投石の戦士。1体ずつが強い。", "exile_beach", gBeach, oBeach, new Vector2(0.58f, 0.17f), 9.2f, 3.5f, st =>
            {
                Wave(st, "浜", 2.8f, 0.45f, 1, F(clubWarrior, 2, N0), F(slinger, 1, N0));
                Wave(st, "流刑船", 2.6f, 0.5f, 1, F(clubWarrior, 2, Fr), F(slinger, 2, Bk));
                Wave(st, "崖の下", 2.6f, 0.5f, 1, F(clubWarrior, 3, Fr), F(slinger, 2, Bk), F(mimicLizard, 1, N0));
            }, st => k.Piece(st, "c7_beach", "wrecked_ship", -2.4f, 6.0f)),
            k.Stage(2, "密林の入口", "巨大なシダの密林。吹き矢の狩人の毒が初めて出る。擬態とかげが姿を消す。", "jungle_edge", gJungle, oJungle, new Vector2(0.35f, 0.35f), 9.3f, 3.52f, st =>
            {
                Wave(st, "シダの道", 2.8f, 0.45f, 1, F(hunter, 2, Mi), F(mimicLizard, 2, N0));
                Wave(st, "密林", 2.6f, 0.5f, 1, F(clubWarrior, 2, Fr), F(hunter, 2, Mi), F(mimicLizard, 1, N0));
                Wave(st, "奥へ", 2.6f, 0.5f, 2, F(clubWarrior, 2, Fr), F(hunter, 2, Mi), F(slinger, 1, Bk), F(frog, 1, N0));
            }),
            k.Stage(3, "瘴気の湿地", "霧の立つ湿地。瘴気の噴き出し口を3つ壊せ。壊すまで毒霧の蛙が出続ける。", "miasma_marsh", gSwamp, oSwamp, new Vector2(0.22f, 0.60f), 9.4f, 3.55f, st =>
            {
                Wave(st, "湿地", 2.8f, 0.45f, 1, F(frog, 3, N0), F(hunter, 1, Mi));
                WaveData w = Wave(st, "瘴気", 3.0f, 0.4f, 1, F(frog, 2, N0), F(hunter, 1, Mi), F(clubWarrior, 1, Fr));
                Destroy(w, "瘴気の噴き出し口", true,
                    k.Target("toxic_vent", "toxic_vent_broken", -2.2f, 4.0f, 300f, 6f), k.Target("toxic_vent", "toxic_vent_broken", 0f, 4.8f, 300f, 6f), k.Target("toxic_vent", "toxic_vent_broken", 2.2f, 4.0f, 300f, 6f));
            }),
            k.Stage(4, "大顎の川", "濁った大きな川。大顎の主が待つ。飲み込まれた敵は吐き出されるまで戦えない。", "great_jaw_river", gJungle, oJungle, new Vector2(0.38f, 0.55f), 9.5f, 3.57f, st =>
            {
                Wave(st, "川辺", 2.8f, 0.45f, 1, F(frog, 2, N0), F(hunter, 1, Mi), F(mimicLizard, 1, N0));
                WaveData boss = Wave(st, "大顎の主", 2.8f, 0.4f, 1, F(greatJaw, 1, N0), F(frog, 2, N0), F(mimicLizard, 1, N0));
                Reinforce(boss, 10f, 3, 8f, Nameless, frog, mimicLizard);
            }),
            k.Stage(5, "戦士の村", "木の柵と見張り台の村。剛弓の戦士が縫い止め、骨盾の呪い師が魔法を消す。", "warrior_village", gVillage, oVillage, new Vector2(0.52f, 0.47f), 9.6f, 3.6f, st =>
            {
                Wave(st, "村の門", 2.8f, 0.45f, 1, F(shaman, 1, Fr), F(archer, 2, Bk));
                Wave(st, "見張り台", 2.6f, 0.5f, 1, F(shaman, 2, Fr), F(archer, 2, Bk), F(clubWarrior, 1, Fr));
                Wave(st, "村の広場", 2.6f, 0.5f, 2, F(shaman, 2, Fr), F(clubWarrior, 2, Fr), F(archer, 2, Bk), F(slinger, 1, Bk));
            }, st => k.Piece(st, "c7_village", "watchtower", -2.6f, 6.0f)),
            k.Stage(6, "黒曜の崖", "黒く光る岩の崖。黒曜の血剣の剣士と、崖下の海から墨を吐く大蛸。", "obsidian_cliff", gVolcano, oVolcano, new Vector2(0.75f, 0.42f), 9.7f, 3.62f, st =>
            {
                Wave(st, "崖の道", 2.8f, 0.45f, 1, F(swordsman, 2, Fr), F(octopus, 1, Bk));
                Wave(st, "黒曜の岩", 2.6f, 0.5f, 1, F(swordsman, 2, Fr), F(shaman, 1, Fr), F(octopus, 1, Bk), F(archer, 1, Bk));
                Wave(st, "崖の上", 2.6f, 0.5f, 2, F(swordsman, 3, Fr), F(octopus, 2, Bk), F(hunter, 1, Mi));
            }),
            k.Stage(7, "火山の麓", "溶岩の川と黒い岩。火山とかげの溶岩溜まり。見張りの狼煙台を2つ壊せ。戦士が守る。", "volcano_foot", gVolcano, oVolcano, new Vector2(0.82f, 0.65f), 9.8f, 3.65f, st =>
            {
                Wave(st, "溶岩の川", 2.8f, 0.45f, 1, F(volcanoLizard, 2, N0), F(slinger, 1, Bk));
                WaveData w = Wave(st, "狼煙台", 3.0f, 0.4f, 1, F(volcanoLizard, 2, N0), F(clubWarrior, 2, Fr), F(archer, 1, Bk));
                Destroy(w, "狼煙台", false, k.Target("beacon_tower", "beacon_tower_broken", -2.0f, 4.4f, 420f, 8f, 0f, 0f, 1.2f), k.Target("beacon_tower", "beacon_tower_broken", 2.0f, 4.4f, 420f, 8f, 0f, 0f, 1.2f));
            }),
            k.Stage(8, "毒沼の奥", "紫の毒沼と枯れ木。毒沼の女王の猛毒の沼が広がり続ける。", "deep_swamp", gSwamp, oSwamp, new Vector2(0.20f, 0.75f), 9.9f, 3.67f, st =>
            {
                Wave(st, "毒沼", 2.8f, 0.45f, 1, F(frog, 2, N0), F(hunter, 2, Mi));
                WaveData boss = Wave(st, "毒沼の女王", 2.8f, 0.4f, 1, F(swampQueen, 1, N0), F(frog, 2, N0), F(hunter, 1, N0));
                Reinforce(boss, 10f, 3, 8f, Nameless, frog, hunter);
            }, st => k.Piece(st, "swamp", "dead_tree", 2.4f, 6.5f)),
            k.Stage(9, "囚人の採石場", "石切り場と鎖。牢番の牢獄と首切り役人の処刑場。フィールドが出そろう。", "prison_quarry", gVillage, oVillage, new Vector2(0.65f, 0.85f), 10.0f, 3.7f, st =>
            {
                Wave(st, "採石場", 2.8f, 0.45f, 1, F(warden, 1, Mi), F(clubWarrior, 2, Fr), F(slinger, 1, Bk));
                Wave(st, "鎖の道", 2.6f, 0.5f, 1, F(executioner, 1, Mi), F(warden, 1, Mi), F(swordsman, 1, Fr), F(hunter, 1, Mi));
                Wave(st, "石切り場の奥", 2.6f, 0.5f, 2, F(warden, 2, Mi), F(executioner, 1, Mi), F(shaman, 1, Fr), F(archer, 2, Bk));
            }),
            k.Stage(10, "監獄の跡", "崩れた石の監獄。囚人の暴動を60秒しのげ。", "prison_ruins", gVillage, oVillage, new Vector2(0.38f, 0.90f), 10.1f, 3.72f, st =>
            {
                Wave(st, "監獄の門", 2.8f, 0.45f, 1, F(warden, 1, Mi), F(executioner, 1, Mi), F(clubWarrior, 1, Fr));
                WaveData w = Wave(st, "暴動", 2.2f, 0.3f, 1, F(warden, 1, N0), F(executioner, 1, N0), F(clubWarrior, 1, N0), F(hunter, 1, N0), F(mimicLizard, 1, N0));
                Survive(w, 60f);
                Wave(st, "鎮圧", 2.6f, 0.5f, 2, F(swordsman, 2, Fr), F(shaman, 1, Fr), F(warden, 1, Mi), F(archer, 1, Bk));
            }, st => k.Piece(st, "c7_village", "prison_wall", 0f, 7.0f)),
            k.Stage(11, "族長たちの広場", "トーテムの並ぶ広場。島の戦士の精鋭と原生生物が混ざる。", "chief_plaza", gVillage, oVillage, new Vector2(0.44f, 0.66f), 10.2f, 3.75f, st =>
            {
                Wave(st, "トーテム", 2.8f, 0.45f, 1, F(swordsman, 1, Fr), F(shaman, 1, Fr), F(archer, 1, Bk), F(frog, 1, N0));
                Wave(st, "精鋭", 2.6f, 0.5f, 2, F(clubWarrior, 2, Fr), F(swordsman, 1, Fr), F(hunter, 1, Mi), F(archer, 1, Bk), F(slinger, 1, Bk), F(volcanoLizard, 1, N0));
                Wave(st, "族長たち", 2.6f, 0.5f, 2, F(shaman, 2, Fr), F(swordsman, 2, Fr), F(executioner, 1, Mi), F(archer, 2, Bk), F(octopus, 1, Bk));
            }, st => k.Piece(st, "c7_village", "totem_pole", -2.4f, 6.0f)),
            k.Stage(12, "対等の卓", "島の真ん中の大きな石の卓。島のリーダーが軽い双刃の手数で攻め、対等の卓を開く。", "table_of_equals", gVillage, oVillage, new Vector2(0.52f, 0.72f), 10.3f, 3.7f, st =>
            {
                Wave(st, "卓の前", 2.8f, 0.45f, 1, F(swordsman, 1, Fr), F(shaman, 1, Fr), F(archer, 1, Bk), F(hunter, 1, Mi));
                WaveData boss = Wave(st, "島のリーダー", 2.8f, 0.4f, 1, F(leader, 1, N0), F(clubWarrior, 2, N0), F(archer, 1, N0));
                Reinforce(boss, 10f, 4, 8f, Nameless, clubWarrior, archer, hunter);
            }, st => k.Piece(st, "c7_village", "stone_table", 0f, 7.5f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("7章を作成しました（C7_Stage01〜12）");
    }
}
