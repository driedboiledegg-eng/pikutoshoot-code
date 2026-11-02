using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 10章（魔力の大陸）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER10_PLAN.md。値は【仮】）
//   2026-11-02：大陸を「朽ちた集落と魔力の森」に書き直した（地面 forest/village/roots/marsh/shrine、ボスは白陽・側近は褐羽）。絵は生成し直してから取り込む
//   武器8：血魔の大剣・血唱の魔導書・彗星の尾槍・衛星の双珠・蒼海の三叉槍・横倒しの氷環・重力の環・日輪の大剣（全部が血）
//   仕組み（Battle/Skills/Chapter10/Chapter10Field.cs）：払ったHPで重くなる（血魔の大剣・血唱の3発目・日輪の熱）。ほかは今ある動きで代用
//   【仮】彗星の尾槍の「楕円で戻る」はブーメラン、衛星の双珠は歯車の食い込み、重力の環は反射＋吸い寄せで代用。敵の「MPの印」は無い
//   8ステージ：時間内に倒す（WaveGoal.TimeLimit。瓦礫を壊すと延びる）。4ステージ：海王星・天王星の命がつながる（LinkedLife）
public static class Chapter10SetupMenu
{
    [MenuItem("Tools/ストーリー/10章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);
    [MenuItem("Tools/ストーリー/10章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("10章を作成", "10章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(10) { rebuildWaves = rebuild, goldReward = 1000, deathCoinReward = 14 };
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;
        WeaponElement B = WeaponElement.Blood;

        WeaponData bloodSword = k.Weapon("BloodManaGreatsword", "blood_mana_greatsword", "血魔の大剣", "剣の精霊兵の大剣。血の武器。この戦いで払ったHPが多いほど刃が長く重くなる。1振りで最大HPの2%を払う。", WeaponRarity.C, B, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Sweep, WeaponType.Attack); Orbit(w, 1.4f, 0.8f, 70f, 110f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.2f, 0.1f, 1.2f, 1.6f);
            Power(w, 26f, 0.5f, 0.2f); Hits(w, 1); w.slashRadius = 1.3f; Targets(w, 4); w.hitKnockback = 2f; w.bloodCost = 0.02f; w.paidHpPowerRate = 0.2f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData chantBook = k.Weapon("BloodChantGrimoire", "blood_chant_grimoire", "血唱の魔導書", "術の精霊の魔導書。血の武器。2発撃つと、3発目にそれまで払ったHPの分だけ大きな玉。1発で最大HPの1%を払う。", WeaponRarity.C, B, Rt, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 75f, 55f, 0.3f); Timing(w, 5.5f, 0.1f, 0.9f, 1.2f);
            Power(w, 12f, 0.3f, 0.1f); Shot(w, 12f, 0f, 1, 0.5f); w.bloodCost = 0.01f; w.paidHpPowerRate = 0.5f; w.everyThirdShot = true;
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Explosion, 1.2f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData cometSpear = k.Weapon("CometTailSpear", "comet_tail_spear", "彗星の尾槍", "彗星の精霊の槍。血の武器。長い軌道で飛び、通り道の敵を全部貫いて戻ってくる。1投で最大HPの2%を払う。", WeaponRarity.C, B, ThrowTemplate, LongScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.6f, 65f, 45f, 0.35f); Timing(w, 7.0f, 0.12f, 2.2f, 2.8f);
            Power(w, 30f, 0.6f, 0.3f); Shot(w, 12f, 0f, 1, 1f); w.bloodCost = 0.02f;
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Penetrate, 1f, 0f); WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Boomerang, 1f, 0f);
        });
        WeaponData satelliteOrbs = k.Weapon("TwinSatelliteOrbs", "twin_satellite_orbs", "衛星の双珠", "衛星の精霊の珠。血の武器。敵に珠を付け、珠がその敵の周りで当たり続け、倒れると近くの敵へ移る。1投で最大HPの1%を払う。", WeaponRarity.C, B, Rt, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.1f, 2.2f, 80f, 55f, 0.3f); Timing(w, 5.5f, 0.1f, 1.8f, 2.2f);
            Power(w, 8f, 0.2f, 0f); Shot(w, 11f, 600f, 2, 0.3f); w.burstInterval = 0.2f; w.bloodCost = 0.01f; w.grindSeconds = 4f; w.grindDamageRate = 0.3f;
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.25f, 0f), (UniqueEffectType.Lifesteal, 0.04f, 0f));
        });
        WeaponData trident = k.Weapon("AzureSeaTrident", "azure_sea_trident", "蒼海の三叉槍", "海王星の精霊の三叉槍。血の武器。振って血の波を三方へ飛ばし、当たった敵を押し戻す。1振りで最大HPの2%を払う。", WeaponRarity.R, B, Rt, LongScale, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.3f, 2.5f, 65f, 45f, 0.3f); Timing(w, 6.0f, 0.12f, 1.6f, 2.0f);
            Power(w, 26f, 0.55f, 0.2f); Shot(w, 10f, 0f, 1, 3f); w.bloodCost = 0.02f;
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.4f, 0f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.Lifesteal, 0.08f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.TripleShot, 1f, 0f);
        });
        WeaponData iceRing = k.Weapon("TiltedIceRing", "tilted_ice_ring", "横倒しの氷環", "天王星の精霊の輪。血の武器。横に倒れて回る輪が横一列の敵をまとめて切り、凍らせる。1投で最大HPの2%を払う。", WeaponRarity.R, B, ThrowTemplate, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.3f, 2.5f, 65f, 45f, 0.3f); Timing(w, 6.0f, 0.12f, 1.8f, 2.2f);
            Power(w, 28f, 0.6f, 0.2f); Shot(w, 10f, 720f, 1, 1f); w.bloodCost = 0.02f; w.chillPerHit = 0.25f;
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.6f, 0f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.08f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Penetrate, 1f, 0f);
        });
        WeaponData gravityRing = k.Weapon("GravityRing", "gravity_ring", "重力の環", "褐羽の環。血の守り。近づく敵の弾を引き寄せて捕まえ、撃ち返す（跳ね返す）。捕まえるたびに最大HPの1%を払う。", WeaponRarity.R, B, Dt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.1f, 0.75f, 80f, 110f, 0.25f); Shape(w, 1f, 0f); Timing(w, 1.9f, 0.08f, 0.8f, 1.1f);
            Power(w, 16f, 0.35f, 0.1f); Hits(w, 1); w.blockMultiplier = 9f; w.slashRadius = 1.1f; w.hitKnockback = 2f; w.bloodCost = 0.01f; w.tauntPull = true; w.rodPullRadius = 2.6f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Reflect, 1f, 0f);
        });
        WeaponData solarSword = k.Weapon("SolarGreatsword", "solar_greatsword", "日輪の大剣", "白陽の大剣。血の武器。払ったHPが熱としてたまり、最大HPの3割に達すると数秒、剣が日輪になって周りを焼き続ける。1振りで最大HPの3%を払う。", WeaponRarity.SR, B, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Sweep, WeaponType.Attack); Orbit(w, 1.5f, 0.85f, 65f, 105f, 0.3f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.1f, 1.3f, 1.7f);
            Power(w, 44f, 0.8f, 0.3f); Hits(w, 1); w.slashRadius = 1.5f; Targets(w, 5); w.hitKnockback = 2.5f; w.bloodCost = 0.03f; w.paidHpPowerRate = 0.15f; w.solarHeatRatio = 0.3f;
            Engrave(w, (UniqueEffectType.Explosion, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        k.Thrown(cometSpear, "Projectile_CometSpear", 0.9f); k.Thrown(iceRing, "Projectile_IceRing", 0.9f); k.Thrown(satelliteOrbs, "Projectile_SatelliteOrb", 0.5f);

        WeaponData eBloodSword = k.EnemyCopy(bloodSword), eChant = k.EnemyCopy(chantBook), eComet = k.EnemyCopy(cometSpear), eOrbs = k.EnemyCopy(satelliteOrbs),
            eTrident = k.EnemyCopy(trident), eIceRing = k.EnemyCopy(iceRing), eGravity = k.EnemyCopy(gravityRing), eSolar = k.EnemyCopy(solarSword);
        WeaponData eObsidian = Load("Assets/Resources/WeaponData/Chapter7/E7_ObsidianBloodSword.asset"), eSalvation = Load("Assets/Resources/WeaponData/Chapter8/E8_GreatShieldOfSalvation.asset"),
            eStaff = Load("Assets/Resources/WeaponData/Chapter5/E5_FireStaff.asset"), eBarrier = Load("Assets/Resources/WeaponData/Chapter5/E5_BarrierGrimoire.asset");

        AccessoryData core = k.Accessory("SpiritCore_Data", "spirit_core", "精霊の核", "白陽の核。最大MPが上がる【仮：呼び出しが強くなる効果は後で】", 3, AccessoryEffectType.MaxMPUp, new[] { 20f, 6f, 6f, 6f, 12f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        GameObject swordSpirit = k.Enemy("剣の精霊兵", "c10_sword_spirit", "Profile_C10SwordSpirit", EnemyClass.C, 320f, 0.75f, 24f, 40, 8f, Ch, null, eBloodSword, FirstDrop);
        GameObject chantSpirit = k.Enemy("術の精霊", "c10_chant_spirit", "Profile_C10ChantSpirit", EnemyClass.C, 220f, 0.55f, 24f, 40, 4f, Kd, eChant, null);
        GameObject cometSpirit = k.Enemy("彗星の精霊", "c10_comet_spirit", "Profile_C10CometSpirit", EnemyClass.C, 230f, 0.6f, 26f, 42, 4f, Kd, eComet, null);
        GameObject satelliteSpirit = k.Enemy("衛星の精霊", "c10_satellite_spirit", "Profile_C10SatelliteSpirit", EnemyClass.C, 240f, 0.6f, 22f, 42, 5f, Kd, eOrbs, null);
        GameObject bloodSpirit = k.Enemy("血の術の精霊", "c10_blood_spirit", "Profile_C10BloodSpirit", EnemyClass.C, 250f, 0.6f, 24f, 42, 5f, St, null, eObsidian);
        GameObject healingSpirit = k.Enemy("癒しの精霊", "c10_healing_spirit", "Profile_C10HealingSpirit", EnemyClass.C, 230f, 0.5f, 18f, 44, 5f, Kd, eBarrier, null);
        GameObject researcher = k.Enemy("暴走の研究員", "c10_overload_researcher", "Profile_C10OverloadResearcher", EnemyClass.C, 200f, 0.5f, 22f, 44, 3f, Kd, eStaff, null);
        GameObject caller = k.Enemy("精霊の呼び手", "c10_spirit_caller", "Profile_C10SpiritCaller", EnemyClass.C, 210f, 0.5f, 20f, 46, 3f, Kd, eChant, null);
        GameObject neptune = k.Enemy("海王星の精霊", "c10_neptune_spirit", "Profile_C10Neptune", EnemyClass.B, 1300f, 0.55f, 30f, 150, 12f, Kd, eTrident, null, o => Big(o, 0.46f));
        GameObject uranus = k.Enemy("天王星の精霊", "c10_uranus_spirit", "Profile_C10Uranus", EnemyClass.B, 1200f, 0.6f, 30f, 150, 10f, Kd, eIceRing, null, o => Big(o, 0.46f));
        GameObject saturn = k.Enemy("褐羽", "c10_saturn_spirit", "Profile_C10Saturn", EnemyClass.B, 1800f, 0.4f, 28f, 180, 16f, St, null, eGravity, o => Big(o, 0.5f));
        GameObject sun = k.Enemy("白陽", "c10_sun_spirit", "Profile_C10Sun", EnemyClass.A, 3000f, 0.7f, 40f, 360, 16f, Ch, null, eSolar, o => { Big(o, 0.5f); Hold(o, core); });
        LinkLives(neptune, uranus);
        k.Portrait("Profile_C10Sun", "hakuyo"); k.Portrait("Profile_C10Saturn", "katsuha");
        foreach (string p in new[] { "Profile_C10Neptune", "Profile_C10Saturn", "Profile_C10Sun" }) Entrance(p);

        Chapter10SkillsMenu.Build();

        ContinentData continent = k.Continent();
        if (continent == null) return;
        // 地面のフォルダ：forest・village は前の章にもあるので ground_c10_forest / objects_c10_forest（取り込みの時に付け替わる）
        string G(string g) => AssetDatabase.IsValidFolder($"Assets/assets/ground_c10_{g}") ? $"ground_c10_{g}" : $"ground_{g}";
        string O(string g) => AssetDatabase.IsValidFolder($"Assets/assets/objects_c10_{g}") ? $"c10_{g}" : g;
        string fo = O("forest"), vi = O("village"), ro = O("roots"), ma = O("marsh"), sh = O("shrine");
        GroundLayerSet gForest = k.Layers("ManaForest", 11001, G("forest")), gVillage = k.Layers("RuinedVillage", 11002, G("village")), gRoots = k.Layers("RootHollow", 11003, G("roots")),
            gMarsh = k.Layers("ManaMarsh", 11004, G("marsh")), gShrine = k.Layers("SunShrine", 11005, G("shrine"));
        GroundObjectSet oForest = k.Objects("ManaForest", 21001, 0.2f, fo), oVillage = k.Objects("RuinedVillage", 21002, 0.18f, vi), oRoots = k.Objects("RootHollow", 21003, 0.18f, ro),
            oMarsh = k.Objects("ManaMarsh", 21004, 0.16f, ma), oShrine = k.Objects("SunShrine", 21005, 0.14f, sh);
        k.Tune(oForest, fo, "giant_glowing_tree", 0.8f, 2.4f, 0.3f); k.Tune(oVillage, vi, "collapsed_hut", 0.8f, 2.6f, 0.3f); k.Tune(oVillage, vi, "root_house", 0.6f, 2.6f, 0.3f);
        k.Tune(oRoots, ro, "root_arch", 0.6f, 2.6f, 0.3f); k.Tune(oMarsh, ma, "dead_tree", 0.6f, 2.6f, 0.3f); k.Tune(oShrine, sh, "sun_shrine", 0.4f, 2.8f, 0.3f);

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "魔力の森の入口", "魔力で巨大に育った光る木と茸の森。剣の精霊兵は武器とスキルを両方使う。初めて倒すと血魔の大剣が手に入る。", "mana_forest_edge", gForest, oForest, new Vector2(0.62f, 0.18f), 14.5f, 4.9f, st =>
            {
                Wave(st, "森の入口", 2.8f, 0.45f, 1, F(swordSpirit, 2, N0));
                Wave(st, "光る茸", 2.6f, 0.5f, 1, F(swordSpirit, 2, Fr), F(chantSpirit, 1, Bk));
                Wave(st, "森の奥", 2.6f, 0.5f, 2, F(swordSpirit, 3, Fr), F(chantSpirit, 2, Bk));
            }, st => k.Piece(st, fo, "giant_glowing_tree", 2.4f, 6.0f)),
            k.Stage(2, "朽ちた集落の外れ", "根に飲まれた小屋と崩れた柵。術の精霊の魔弾の豪雨。", "ruined_hamlet", gVillage, oVillage, new Vector2(0.18f, 0.40f), 14.7f, 4.95f, st =>
            {
                Wave(st, "崩れた柵", 2.8f, 0.45f, 1, F(chantSpirit, 2, Bk), F(swordSpirit, 1, Fr));
                Wave(st, "小屋の跡", 2.6f, 0.5f, 1, F(swordSpirit, 2, Fr), F(chantSpirit, 2, Bk), F(satelliteSpirit, 1, Mi));
                Wave(st, "集落の門", 2.6f, 0.5f, 2, F(swordSpirit, 2, Fr), F(chantSpirit, 2, Bk), F(cometSpirit, 1, Bk));
            }, st => k.Piece(st, vi, "collapsed_hut", -2.4f, 6.0f)),
            k.Stage(3, "繭の洞", "巨木の根の洞。精霊の繭を3つ壊せ。壊すまで精霊が生まれ続ける。", "cocoon_hollow", gRoots, oRoots, new Vector2(0.35f, 0.36f), 14.9f, 5.0f, st =>
            {
                Wave(st, "根の洞", 2.8f, 0.45f, 1, F(caller, 1, Bk), F(swordSpirit, 2, Fr));
                WaveData w = Wave(st, "精霊の繭", 3.0f, 0.4f, 1, F(caller, 2, Bk), F(swordSpirit, 1, Fr), F(chantSpirit, 1, Bk));
                Destroy(w, "精霊の繭", true,
                    k.Target("spirit_cocoon", "spirit_cocoon_broken", -2.2f, 4.2f, 520f, 8f, 0f, 0f, 1.2f), k.Target("spirit_cocoon", "spirit_cocoon_broken", 0f, 4.8f, 520f, 8f, 0f, 0f, 1.2f), k.Target("spirit_cocoon", "spirit_cocoon_broken", 2.2f, 4.2f, 520f, 8f, 0f, 0f, 1.2f));
            }, st => k.Piece(st, ro, "root_arch", -2.6f, 6.0f)),
            k.Stage(4, "双子の沼", "青い沼と凍った沼が並ぶ所。海王星と天王星の精霊。2人の命はつながっていて、片方だけ倒すと6秒後に起こされる。近い時間に両方倒せ。", "twin_marsh", gMarsh, oMarsh, new Vector2(0.22f, 0.60f), 15.1f, 5.05f, st =>
            {
                Wave(st, "沼のほとり", 2.8f, 0.45f, 1, F(cometSpirit, 1, Bk), F(satelliteSpirit, 1, Mi), F(swordSpirit, 1, Fr));
                WaveData boss = Wave(st, "海王星と天王星", 2.8f, 0.4f, 1, F(neptune, 1, N0), F(uranus, 1, N0));
                Reinforce(boss, 12f, 2, 10f, chantSpirit, swordSpirit);
            }),
            k.Stage(5, "集落の広場", "苔むした広場と古い井戸。衛星の精霊の珠と、癒しの精霊。", "hamlet_square", gVillage, oVillage, new Vector2(0.42f, 0.26f), 15.3f, 5.1f, st =>
            {
                Wave(st, "広場", 2.8f, 0.45f, 1, F(satelliteSpirit, 2, Mi), F(healingSpirit, 1, Bk), F(swordSpirit, 1, Fr));
                Wave(st, "古い井戸", 2.6f, 0.5f, 2, F(swordSpirit, 2, Fr), F(satelliteSpirit, 2, Mi), F(healingSpirit, 1, Bk), F(chantSpirit, 1, Bk));
                Wave(st, "集落の中心", 2.6f, 0.5f, 2, F(bloodSpirit, 2, Fr), F(satelliteSpirit, 1, Mi), F(healingSpirit, 2, Bk), F(cometSpirit, 1, Bk));
            }, st => k.Piece(st, vi, "overgrown_well", 0f, 6.5f)),
            k.Stage(6, "星降る湿原", "魔力の水たまりに星が映る湿原。彗星の精霊の流星群を45秒しのげ。", "falling_star_marsh", gMarsh, oMarsh, new Vector2(0.48f, 0.62f), 15.5f, 5.15f, st =>
            {
                Wave(st, "湿原", 2.8f, 0.45f, 1, F(cometSpirit, 2, Bk), F(swordSpirit, 1, Fr));
                WaveData w = Wave(st, "流星群", 2.2f, 0.3f, 1, F(cometSpirit, 1, N0), F(swordSpirit, 1, N0), F(satelliteSpirit, 1, N0), F(chantSpirit, 1, N0));
                Survive(w, 45f);
                Wave(st, "湿原の奥", 2.6f, 0.5f, 2, F(cometSpirit, 2, Bk), F(bloodSpirit, 1, Fr), F(healingSpirit, 1, Bk));
            }, st => k.Piece(st, ma, "dead_tree", 2.4f, 7.0f)),
            k.Stage(7, "根の炉", "根に取り込まれた古い炉。暴走の研究員の魔力暴走と、血の術の精霊の血魔変換。", "root_furnace", gRoots, oRoots, new Vector2(0.52f, 0.50f), 15.7f, 5.2f, st =>
            {
                Wave(st, "炉の前", 2.8f, 0.45f, 1, F(researcher, 1, Bk), F(bloodSpirit, 2, Fr));
                Wave(st, "根の脈", 2.6f, 0.5f, 1, F(bloodSpirit, 2, Fr), F(researcher, 1, Bk), F(satelliteSpirit, 1, Mi), F(healingSpirit, 1, Bk));
                Wave(st, "古い炉", 2.6f, 0.5f, 2, F(bloodSpirit, 2, Fr), F(swordSpirit, 1, Fr), F(researcher, 2, Bk), F(chantSpirit, 1, Bk));
            }, st => k.Piece(st, ro, "old_furnace", 0f, 7.0f)),
            k.Stage(8, "環の庭", "森の中の円い空き地。褐羽は重力で瓦礫を集め、溜まり切ると自爆する。時間内に倒せ。浮かぶ瓦礫を壊すと時間が少し延びる。", "ring_glade", gForest, oForest, new Vector2(0.66f, 0.58f), 15.9f, 5.25f, st =>
            {
                Wave(st, "空き地の入口", 2.8f, 0.45f, 1, F(satelliteSpirit, 2, Mi), F(chantSpirit, 1, Bk));
                WaveData boss = Wave(st, "褐羽", 2.8f, 0.4f, 1, F(saturn, 1, N0), F(satelliteSpirit, 1, N0), F(chantSpirit, 1, N0));
                Reinforce(boss, 12f, 2, 10f, satelliteSpirit, chantSpirit);
                TimeLimit(boss, "褐羽", 90f, 8f,
                    k.Target("effect_a", "effect_a", -2.4f, 4.0f, 160f, 4f), k.Target("effect_a", "effect_a", -1.2f, 5.0f, 160f, 4f),
                    k.Target("effect_a", "effect_a", 1.2f, 5.0f, 160f, 4f), k.Target("effect_a", "effect_a", 2.4f, 4.0f, 160f, 4f));
            }),
            k.Stage(9, "星の小道", "光る胞子が星のように舞う森の道。全部の精霊が混ざる。", "star_path", gForest, oForest, new Vector2(0.75f, 0.70f), 16.1f, 5.3f, st =>
            {
                Wave(st, "小道", 2.8f, 0.45f, 1, F(swordSpirit, 2, Fr), F(chantSpirit, 1, Bk), F(cometSpirit, 1, Bk));
                Wave(st, "胞子の舞う所", 2.6f, 0.5f, 2, F(bloodSpirit, 2, Fr), F(satelliteSpirit, 1, Mi), F(healingSpirit, 1, Bk), F(researcher, 1, Bk), F(caller, 1, Bk));
                Wave(st, "小道の奥", 2.6f, 0.5f, 2, F(swordSpirit, 2, Fr), F(bloodSpirit, 1, Fr), F(cometSpirit, 2, Bk), F(chantSpirit, 1, Bk), F(satelliteSpirit, 1, Mi));
            }),
            k.Stage(10, "古い研究所跡", "根に割られた研究所。魔力の根を3つ壊せ。精霊の力の元を断つ。", "old_laboratory", gRoots, oRoots, new Vector2(0.88f, 0.62f), 16.3f, 5.35f, st =>
            {
                Wave(st, "研究所の入口", 2.8f, 0.45f, 1, F(researcher, 1, Bk), F(caller, 1, Bk), F(swordSpirit, 2, Fr));
                WaveData w = Wave(st, "魔力の根", 3.0f, 0.4f, 1, F(researcher, 2, Bk), F(caller, 1, Bk), F(bloodSpirit, 1, Fr));
                Destroy(w, "魔力の根", false,
                    k.Target("mana_root", "mana_root_broken", -2.2f, 4.2f, 600f, 10f, 1.5f, 80f, 1.2f), k.Target("mana_root", "mana_root_broken", 0f, 4.8f, 600f, 10f, 1.5f, 80f, 1.2f), k.Target("mana_root", "mana_root_broken", 2.2f, 4.2f, 600f, 10f, 1.5f, 80f, 1.2f));
            }),
            k.Stage(11, "日の社の参道", "苔の石段と倒れた灯籠の参道。精霊の精鋭。", "sun_shrine_path", gShrine, oShrine, new Vector2(0.52f, 0.80f), 16.5f, 5.4f, st =>
            {
                Wave(st, "参道", 2.8f, 0.45f, 1, F(swordSpirit, 2, Fr), F(satelliteSpirit, 1, Mi), F(cometSpirit, 1, Bk), F(healingSpirit, 1, Bk));
                Wave(st, "石段", 2.6f, 0.5f, 2, F(bloodSpirit, 2, Fr), F(swordSpirit, 1, Fr), F(chantSpirit, 2, Bk), F(researcher, 1, Bk), F(satelliteSpirit, 1, Mi));
                Wave(st, "参道の上", 2.6f, 0.5f, 2, F(swordSpirit, 3, Fr), F(cometSpirit, 2, Bk), F(healingSpirit, 1, Bk), F(caller, 1, Bk));
            }, st => k.Piece(st, sh, "old_gate", -2.4f, 6.5f)),
            k.Stage(12, "日の社", "古い太陽の社。白陽は戦いが長引くほど日が昇り、正午に大きな炎を放つ。", "sun_shrine", gShrine, oShrine, new Vector2(0.52f, 0.96f), 16.7f, 5.4f, st =>
            {
                Wave(st, "社の前", 2.8f, 0.45f, 1, F(swordSpirit, 2, Fr), F(chantSpirit, 1, Bk), F(satelliteSpirit, 1, Mi), F(healingSpirit, 1, Bk));
                WaveData boss = Wave(st, "白陽", 2.8f, 0.4f, 1, F(sun, 1, N0), F(swordSpirit, 2, N0), F(healingSpirit, 1, N0));
                Reinforce(boss, 9f, 3, 8f, swordSpirit, chantSpirit, cometSpirit);
            }, st => k.Piece(st, sh, "sun_shrine", 0f, 8.0f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("10章を作成しました（C10_Stage01〜12）");
    }

    // 時間内に倒す（土星）：瓦礫を壊すと延びる
    static void TimeLimit(WaveData wave, string targetName, float seconds, float extend, params WaveObjective[] rubble)
    {
        wave.goal = WaveGoal.TimeLimit; wave.goalTargetName = targetName; wave.timeLimitSeconds = seconds; wave.timeExtendPerObjective = extend;
        wave.objectives = new List<WaveObjective>(rubble); wave.scrollMode = ScrollMode.Stopped;
    }

    // 海王星・天王星：命がつながる（LinkedLife を両方の Prefab に付ける）
    static void LinkLives(GameObject a, GameObject b)
    {
        if (a == null || b == null) return;
        Link(a, b); Link(b, a);
    }

    static void Link(GameObject self, GameObject partner)
    {
        string path = AssetDatabase.GetAssetPath(self);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        LinkedLife l = root.GetComponent<LinkedLife>();
        if (l == null) l = root.AddComponent<LinkedLife>();
        l.partnerPrefab = partner; l.partnerName = partner.name; l.reviveAfter = 6f;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
