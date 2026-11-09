using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 11章（大戦跡地）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER11_PLAN.md。値は【仮】）
//   武器10（2026-11-09 作り直し）：朽ちた英雄弓・戦魂の軍旗・霊槍・魂火の魔導書・魂縛の鎖・英雄の血槍・英霊の血輪・賢聖の血典・救世の血剣・不滅の血盾。仕組みは Battle/Weapons/Chapter11/（Chapter11Hits・Unyielding・SoulLink・OrbitLapGuard）
//   仕組み（Battle/Skills/Chapter11/Chapter11Field.cs）：起き上がる（RisesAgain → 魂 Soul → 一度だけ起き上がる）。魂はこちらの武器・弾で砕ける。宰相の王笏は近くの魂を吸う（soulDrain）
//   宰相は武器なし（魂を吸う王笏はやめた）。11章の武器の無い英霊（聖騎士・重装兵・墓守・怨霊・鐘撞き・祈り手・骸骨）は前の章の武器を「古い型」として持つ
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
        // ━━━ 武器（2026-11-09 作り直し。docs/WEAPON_128_TALLY.md の11章。直す1・足す9。やめた物（英霊の聖盾・宰相の王笏・勇者の円盾・封印の石柱・英傑の葉弓→7章の砂裂きの剛弓）はもう作らない）━━━
        // 絵は Assets/assets/weapons/v2/ch11_*.png。朽ちた・燃え残った・魂の火をまとった形。血は暗い赤
        // 持ち手：知将＝英霊の将軍（4ステージ）、烈将＝英傑のエルフ（英霊の血輪）、賢聖＝大戦の大魔導士、豪傑＝豪傑のドワーフ、救世＝勇者の英霊、宰相は武器なし
        Vector2 L = new Vector2(0.4f, 0.4f), M = new Vector2(0.55f, 0.55f), S = new Vector2(0.5f, 0.5f), Bs = new Vector2(0.45f, 0.45f);
        WeaponData spiritSpear = k.Weapon("UnyieldingSpiritSpear", "v2:ch11_spirit_spear_idle", "霊槍", "英霊の槍兵の槍。2連で突く。この槍を持っていると、HPが0になった時に1回だけHP3割で立ち上がる（1ステージに1回）。", WeaponRarity.C, WeaponElement.Physical, Mt, L, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.3f, 0.8f, 75f, 110f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.08f, 0.9f, 1.3f);
            Power(w, 22f, 0.45f, 0.2f); Hits(w, 2); w.slashRadius = 1.3f; Targets(w, 2); w.hitKnockback = 1.5f; w.unyielding = true;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData heroBow = k.Weapon("RottenHeroBow", "v2:ch11_rotten_hero_bow_idle", "朽ちた英雄弓", "英霊の弓兵の朽ちた大弓。近い敵2体を同時に狙い、1本ずつ放つ（各7割）。1体しかいなければ2本ともその敵へ。", WeaponRarity.C, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Draw, WeaponType.Attack); Orbit(w, 1.2f, 2.5f, 75f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 1.2f, 1.6f);
            Power(w, 20f, 0.45f, 0.1f); Shot(w, 14f, 0f, 1, 0.5f); w.twinTargetShot = true; w.twinTargetRate = 0.7f;
            Art(w, bullet: "ch11_rotten_hero_bow_bullet_arrow", bulletScale: 1.1f);
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData banner = k.Weapon("WarSoulBanner", "v2:ch11_war_soul_banner_idle", "戦魂の軍旗", "英霊の旗手の軍旗。物理の守り。旗の一振りで横に広い衝撃波の弾が前へ飛ぶ。幅が広いので横に並んだ弾をまとめて消す。", WeaponRarity.R, WeaponElement.Physical, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.2f, 2.3f, 65f, 45f, 0.3f); Timing(w, 4.5f, 0.1f, 1.2f, 1.8f);
            Power(w, 16f, 0.35f, 0.1f); Shot(w, 9f, 0f, 1, 0.5f); w.blockMultiplier = 4f; w.wideShotScale = 2f;
            Art(w, bullet: "ch11_war_soul_banner_bullet_wave", bulletScale: 1.0f);
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData soulBook = k.Weapon("SoulFireGrimoire", "v2:ch11_soul_fire_grimoire_idle", "魂火の魔導書", "大戦の魔術師の魔導書。魔法の武器。そのステージで倒れた敵10体ごとに威力+1割（上限+5割）。ステージ中ずっと戻らない。", WeaponRarity.R, WeaponElement.Magic, Rt, Bs, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 75f, 55f, 0.3f); Timing(w, 6.0f, 0.1f, 1.2f, 1.6f);
            Power(w, 20f, 0.45f, 0.1f); Shot(w, 11f, 0f, 1, 0.6f); w.killGrowthPer = 10; w.killGrowthMax = 0.5f;
            Art(w, attack: "ch11_soul_fire_grimoire_open", bullet: "ch11_soul_fire_grimoire_bullet_fire", bulletScale: 0.9f);
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Explosion, 1.2f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData soulChains = k.Weapon("SoulBindingChains", "v2:ch11_soul_binding_chains_idle", "魂縛の鎖", "呪術の亡霊の手枷。魔法の武器。鎖で斬った敵を縛り、続けて斬った2体を繋ぐ。片方が受けたダメージの半分がもう片方にも入る（4秒）。", WeaponRarity.R, WeaponElement.Magic, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.2f, 0.7f, 100f, 150f, 0.2f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.06f, 0.8f, 1.1f);
            Power(w, 18f, 0.4f, 0.2f); Hits(w, 2); w.slashRadius = 0.85f; Targets(w, 1); w.soulLinkSeconds = 4f; w.soulLinkRate = 0.5f;
            Art(w, parts: new[] { "ch11_soul_binding_chains_chain" });
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData bloodSpear = k.Weapon("HeroBloodSpear", "v2:ch11_hero_blood_spear_idle", "英雄の血槍", "英霊の将軍の槍。血の武器。攻撃力が一番高い敵を優先して狙い、その敵への威力+5割。危ない敵から順に潰す。1投で最大HPの2%を払う。投げる時に穂先が血で広がる。", WeaponRarity.SR, WeaponElement.Blood, ThrowTemplate, L, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.3f, 2.5f, 65f, 45f, 0.3f); Timing(w, 6.5f, 0.1f, 1.4f, 1.8f);
            Power(w, 30f, 0.6f, 0.3f); Shot(w, 14f, 0f, 1, 1.2f); w.bloodCost = 0.02f; w.targetStrongest = true; w.strongestBonus = 0.5f;
            Art(w, attack: "ch11_hero_blood_spear_attack", bullet: "ch11_hero_blood_spear_attack", bulletScale: 0.5f);
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
        });
        WeaponData bloodRing = k.Weapon("HeroicSpiritBloodRing", "v2:ch11_heroic_spirit_blood_ring_idle", "英霊の血輪", "英傑のエルフの輪。血の守り。投げた輪が自分の周りを大きく1周して手元へ戻る。円周上の弾を削り続ける（輪全体で一撃×8）。戻るまで次を投げない。投げるたび最大HPの3%を払う。", WeaponRarity.SR, WeaponElement.Blood, ThrowTemplate, S, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Defense); Orbit(w, 1.2f, 2.2f, 65f, 45f, 0.3f); Timing(w, 5.0f, 0.12f, 1.0f, 1.6f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 10f, 0f, 1, 0.5f); w.blockMultiplier = 8f; w.orbitLapGuard = true; w.hideWhileFlying = true; w.bloodCost = 0.03f;
            Art(w, attack: "ch11_heroic_spirit_blood_ring_attack", bullet: "ch11_heroic_spirit_blood_ring_attack", bulletScale: 0.9f);
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData bloodCodex = k.Weapon("SageBloodCodex", "v2:ch11_sage_blood_codex_idle", "賢聖の血典", "大戦の大魔導士の血典。血の守り。血典の頁を弾へ飛ばして消す。消した弾を撃った敵は2秒間、次の弾を撃てない。消すたび最大HPの1%を払う。", WeaponRarity.SR, WeaponElement.Blood, Rt, Bs, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.2f, 80f, 55f, 0.3f); Timing(w, 5.0f, 0.1f, 0.9f, 1.3f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 12f, 0f, 1, 0.5f); w.blockMultiplier = 3f; w.silenceSeconds = 2f; w.bloodCost = 0.01f;
            Art(w, attack: "ch11_sage_blood_codex_open", bullet: "ch11_sage_blood_codex_bullet_page", bulletScale: 0.9f);
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f));
        });
        WeaponData saviorSword = k.Weapon("SaviorBloodSword", "v2:ch11_savior_blood_sword_idle", "救世の血剣", "勇者の英霊の剣。血の武器。重い一振り。当てた敵の残りHPが自分の残りHPより少なければ必ず倒す（大きい敵には残りHPの1割）。自分のHPが減るほど倒せる相手が減る。1振りで最大HPの5%を払う。振る時に刃が血で大きくふくらむ。", WeaponRarity.SR, WeaponElement.Blood, Mt, M, w =>
        {
            Melee(w, MeleeMotion.Smash, WeaponType.Attack); Orbit(w, 1.5f, 0.85f, 60f, 100f, 0.3f); Shape(w, 1f, 0f); Timing(w, 2.8f, 0.12f, 1.5f, 2.0f);
            Power(w, 46f, 0.9f, 0.4f); Hits(w, 1); w.slashRadius = 1.3f; Targets(w, 3); w.hitKnockback = 3f; w.bloodCost = 0.05f; w.executeByOwnHp = true;
            Art(w, attack: "ch11_savior_blood_sword_attack");
            Engrave(w, (UniqueEffectType.DefenseDown, 0.5f, 3f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData immortalShield = k.Weapon("ImmortalBloodShield", "v2:ch11_immortal_blood_shield_idle", "不滅の血盾", "豪傑のドワーフの盾。血の守り。重い盾。一振りの防ぐ力（一撃×8）で足りない分を持ち主のHPで払って必ず消す（足りない弾HP100につき最大HPの1%）。どんな弾も止めるが、大弾ほど血を失う。消すたび最大HPの1%を払う。", WeaponRarity.SR, WeaponElement.Blood, Dt, S, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.2f, 0.8f, 75f, 105f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.08f, 0.9f, 1.2f);
            Power(w, 20f, 0.45f, 0.2f); Hits(w, 1); w.blockMultiplier = 8f; w.slashRadius = 1.2f; w.hitKnockback = 2.5f; w.bloodCost = 0.01f; w.payShortfall = true;
            Art(w, attack: "ch11_immortal_blood_shield_attack");
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.Reflect, 1f, 0f));
        });

        WeaponData eSpear = k.EnemyCopy(spiritSpear), eHeroBow = k.EnemyCopy(heroBow), eBanner = k.EnemyCopy(banner), eSoulBook = k.EnemyCopy(soulBook), eSoulChains = k.EnemyCopy(soulChains),
            eBloodSpear = k.EnemyCopy(bloodSpear), eBloodRing = k.EnemyCopy(bloodRing), eBloodCodex = k.EnemyCopy(bloodCodex), eSaviorSword = k.EnemyCopy(saviorSword), eImmortal = k.EnemyCopy(immortalShield);
        // 前の章の武器（古い型。英霊の武器の無い者）
        WeaponData eIronShield = Load("Assets/Resources/WeaponData/Chapter3/E3_IronGreatShield.asset"), eHammer = Load("Assets/Resources/WeaponData/Chapter3/E3_WarHammer.asset"),
            eDagger = Load("Assets/Resources/WeaponData/Chapter2/E2_LeafRustleDagger.asset"), eHoe = Load("Assets/Resources/WeaponData/Chapter1/E_Hoe.asset"),
            ePrayerStaff = Load("Assets/Resources/WeaponData/Chapter8/E8_PrayerStoneStaff.asset"), eTwinGreat = Load("Assets/Resources/WeaponData/Chapter6/E6_TwinConquerorGreatswords.asset"),
            eWooden = Load("Assets/Resources/WeaponData/Chapter1/E_WoodenSword.asset");
        if (ePrayerStaff == null || eTwinGreat == null) Debug.LogWarning("11章：6章・8章の敵の武器が見つかりません。先に6章・8章を作成してください（英霊の祈り手・将軍の武器が空になります）");

        AccessoryData medal = k.Accessory("HeroicSpiritMedal_Data", "heroic_spirit_medal", "英霊の勲章", "英霊の将軍の勲章。攻撃が上がる【仮：倒した数だけ上がる効果は後で】", 3, AccessoryEffectType.AttackUp, new[] { 8f, 2f, 2f, 2f, 4f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        Sprite soul = k.Fx("soul_bright");
        GameObject skeleton = k.Enemy("骸骨の兵", "c11_skeleton_soldier", "Profile_C11Skeleton", EnemyClass.C, 120f, 0.7f, 14f, 0, 0f, Ch, null, eWooden);
        System.Action<GameObject> rises = o => Rises(o, soul);
        GameObject spearman = k.Enemy("英霊の槍兵", "c11_spirit_spearman", "Profile_C11Spearman", EnemyClass.C, 340f, 0.7f, 26f, 44, 8f, St, null, eSpear, o => { FirstDrop(o); rises(o); });
        GameObject paladin = k.Enemy("英霊の聖騎士", "c11_spirit_paladin", "Profile_C11Paladin", EnemyClass.C, 420f, 0.55f, 22f, 46, 14f, St, null, eIronShield, rises);
        GameObject archer = k.Enemy("英霊の弓兵", "c11_spirit_archer", "Profile_C11Archer", EnemyClass.C, 240f, 0.6f, 26f, 44, 4f, Kd, eHeroBow, null, rises);
        GameObject heavy = k.Enemy("英霊の重装兵", "c11_spirit_heavy", "Profile_C11Heavy", EnemyClass.C, 520f, 0.4f, 24f, 48, 18f, St, null, eIronShield, rises);
        GameObject mage = k.Enemy("英霊の魔術師", "c11_spirit_mage", "Profile_C11Mage", EnemyClass.C, 230f, 0.5f, 28f, 46, 4f, Kd, eSoulBook, null, rises);
        GameObject gravekeeper = k.Enemy("墓守の英霊", "c11_spirit_gravekeeper", "Profile_C11Gravekeeper", EnemyClass.C, 400f, 0.5f, 28f, 48, 10f, St, null, eHammer, rises);
        GameObject hexer = k.Enemy("呪術の亡霊", "c11_spirit_hexer", "Profile_C11Hexer", EnemyClass.C, 230f, 0.5f, 24f, 46, 4f, St, null, eSoulChains, rises);
        GameObject wraith = k.Enemy("怨霊", "c11_spirit_wraith", "Profile_C11Wraith", EnemyClass.C, 260f, 0.85f, 24f, 44, 4f, Ch, null, eDagger, rises);
        GameObject bellringer = k.Enemy("鐘撞きの英霊", "c11_spirit_bellringer", "Profile_C11Bellringer", EnemyClass.C, 320f, 0.55f, 24f, 46, 8f, St, null, eHoe, rises);
        GameObject prayer = k.Enemy("英霊の祈り手", "c11_spirit_prayer", "Profile_C11Prayer", EnemyClass.C, 240f, 0.5f, 20f, 48, 4f, Kd, ePrayerStaff, null, rises);
        GameObject general = k.Enemy("英霊の将軍", "c11_spirit_general", "Profile_C11General", EnemyClass.B, 1500f, 0.6f, 34f, 170, 14f, Kd, eBloodSpear, null, o => { Big(o, 0.46f); Hold(o, medal); rises(o); });
        GameObject bannerman = k.Enemy("英霊の旗手", "c11_spirit_bannerman", "Profile_C11Bannerman", EnemyClass.B, 900f, 0.5f, 22f, 120, 10f, Kd, eBanner, null, o => { Big(o, 0.45f); rises(o); });
        GameObject archmage = k.Enemy("大戦の大魔導士", "c11_spirit_archmage", "Profile_C11Archmage", EnemyClass.B, 1600f, 0.45f, 36f, 190, 10f, Kd, eBloodCodex, null, o => { Big(o, 0.46f); rises(o); });
        GameObject chancellor = k.Enemy("半魔族の宰相", "c11_chancellor", "Profile_C11Chancellor", EnemyClass.A, 2800f, 0.6f, 40f, 300, 16f, Kd, null, null, o => Big(o, 0.5f));
        GameObject hero = k.Enemy("勇者の英霊", "c11_spirit_hero", "Profile_C11Hero", EnemyClass.A, 2000f, 0.7f, 38f, 200, 16f, Ch, null, eSaviorSword, o => { Big(o, 0.46f); SoulPowered(o); });
        GameObject dwarfHero = k.Enemy("豪傑のドワーフ", "c11_spirit_dwarf_hero", "Profile_C11DwarfHero", EnemyClass.A, 2400f, 0.45f, 44f, 200, 20f, St, null, eImmortal, o => { Big(o, 0.5f); SoulPowered(o); });
        GameObject elfHero = k.Enemy("英傑のエルフ", "c11_spirit_elf_hero", "Profile_C11ElfHero", EnemyClass.A, 1700f, 0.65f, 36f, 200, 10f, Kd, eBloodRing, null, o => { Big(o, 0.46f); SoulPowered(o); });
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
            k.Stage(1, "錆びた剣の野", "錆びた剣と鎧が散らばる野。英霊は倒れても魂が残り、数秒後に起き上がる。魂に武器を当てて砕け。初めて倒すと霊槍が手に入る。", "rusted_field", gField, oField, new Vector2(0.50f, 0.15f), 15.5f, 5.2f, st =>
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
