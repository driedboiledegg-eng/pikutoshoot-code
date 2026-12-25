using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 10章（魔力の大陸）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER10_PLAN.md。値は【仮】）
//   2026-11-02：大陸を「朽ちた集落と魔力の森」に書き直した（地面 forest/village/roots/marsh/shrine、ボスは白陽・側近は褐羽）。絵は生成し直してから取り込む
//   武器12（2026-11-09 作り直し）：星屑の礫・彗星の杖・流星の魔導書・月輪の魔盾・星剣・衛星の魔珠（魔法6）・土星の血環・天王星の双環・海王星の環・血星の護符・太陽の血爪・月蝕の短剣（血6）
//   仕組み（Battle/Weapons/Chapter10/）：破片 WeaponProjectile.SpawnFragments・尾 CometTrail・頭上から fallFromAbove・満ち欠け MoonPhase・残像 StarAfterimage・二重の珠 TwinOrbitGuard・
//   敵の周りを回る環 GearGrind(orbit)・閉じ込める双環 SpinningGuard(trap)・潮の流れ LaneGuard(flow)・撃ち返し WeaponProjectile.HandleCancel(talismanReflect)・日輪 SunHalo・割合ダメージ MeleeWeapon(percentMaxHpDamage)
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

        // ━━━ 武器（2026-11-09 作り直し。docs/WEAPON_128_TALLY.md の10章。直す3・足す9。やめた物（血魔の大剣・血唱の魔導書・彗星の尾槍・蒼海の三叉槍・横倒しの氷環）はもう作らない）━━━
        // 絵は Assets/assets/weapons/v2/ch10_*.png。天体がモチーフの「光と魔力の固まり」。血の武器は紫がかった赤（待機＝固まった血、攻撃＝広がる血）
        // 持ち手：星屑の精霊→精霊の呼び手、流星の精霊→暴走の研究員、月の精霊→癒しの精霊（計画の名前の敵がいないので、役の近い敵が持つ）
        Vector2 L = new Vector2(0.4f, 0.4f), M = new Vector2(0.55f, 0.55f), S = new Vector2(0.5f, 0.5f), Bs = new Vector2(0.45f, 0.45f);   // Bs＝本（Bk は陣形の後列）
        WeaponData stardust = k.Weapon("StardustPebble", "v2:ch10_stardust_pebble_idle", "星屑の礫", "精霊の呼び手の光る小袋。光る礫を投げ、当たると小さな星屑に割れて周りに散り、近くの敵にも当たる。", WeaponRarity.C, WeaponElement.Physical, ThrowTemplate, S, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.3f, 85f, 60f, 0.3f); Timing(w, 5.5f, 0.08f, 0.9f, 1.2f);
            Power(w, 16f, 0.35f, 0.1f); Shot(w, 12f, 0f, 1, 0.5f); w.fragmentCount = 5; w.fragmentRate = 0.4f;
            Art(w, bullet: "ch10_stardust_pebble_bullet_pebble", bulletScale: 0.9f, split: "ch10_stardust_pebble_bullet_fragment");
            Engrave(w, (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData cometStaff = k.Weapon("CometStaff", "v2:ch10_comet_staff_idle", "彗星の杖", "彗星の精霊の杖。魔法の武器。尾を引く大きな弾を放ち、通った道筋に尾が残る。尾に触れた敵にもダメージ（飛んだ跡が攻撃になる）。", WeaponRarity.R, WeaponElement.Magic, Rt, L, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.5f, 70f, 50f, 0.3f); Timing(w, 6.5f, 0.1f, 1.4f, 1.8f);
            Power(w, 24f, 0.5f, 0.2f); Shot(w, 9f, 0f, 1, 1.0f); w.trailSeconds = 1.2f; w.trailRate = 0.15f;
            Art(w, bullet: "ch10_comet_staff_bullet_comet", bulletScale: 1.0f, placed: new[] { "ch10_comet_staff_tail" });
            Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData meteorBook = k.Weapon("MeteorGrimoire", "v2:ch10_meteor_grimoire_idle", "流星の魔導書", "暴走の研究員の魔導書。魔法の武器。狙った敵の頭上から流星が落ちる。正面に守りの弾があっても上から当たる。", WeaponRarity.R, WeaponElement.Magic, Rt, Bs, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 75f, 55f, 0.3f); Timing(w, 6.0f, 0.1f, 1.3f, 1.7f);
            Power(w, 26f, 0.55f, 0.2f); Shot(w, 10f, 0f, 1, 0.8f); w.fallFromAbove = true;
            Art(w, attack: "ch10_meteor_grimoire_open", bullet: "ch10_meteor_grimoire_bullet_meteor", bulletScale: 0.9f);
            Engrave(w, (UniqueEffectType.Explosion, 1.2f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f));
        });
        WeaponData moonShield = k.Weapon("MoonRingShield", "v2:ch10_moon_ring_shield_idle_full", "月輪の魔盾", "癒しの精霊の盾。魔法の守り。月の輪を弾へ飛ばす。防ぐ力が8秒の周期で満ち欠けし、満月で倍率12、新月で3。満ちる時を待つか、欠けている時は数で凌ぐ。", WeaponRarity.R, WeaponElement.Magic, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.1f, 75f, 55f, 0.3f); Timing(w, 4.5f, 0.1f, 0.9f, 1.3f);
            Power(w, 12f, 0.3f, 0f); Shot(w, 11f, 0f, 1, 0.5f); w.blockMultiplier = 12f; w.moonCycleSeconds = 8f; w.moonMinMultiplier = 3f;
            Art(w, bullet: "ch10_moon_ring_shield_bullet_full", bulletScale: 0.9f,
                parts: new[] { "ch10_moon_ring_shield_idle_new", "ch10_moon_ring_shield_idle_half", "ch10_moon_ring_shield_idle_full", "ch10_moon_ring_shield_bullet_new", "ch10_moon_ring_shield_bullet_half", "ch10_moon_ring_shield_bullet_full" });
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f), (UniqueEffectType.Homing, 2f, 0f));
        });
        WeaponData starSword = k.Weapon("StarSword", "v2:ch10_star_sword_idle", "星剣", "剣の精霊兵の剣。魔法の武器。斬った後に星の刃の残像が0.5秒その場に残り、残像に触れた敵にもう一度当たる。", WeaponRarity.C, WeaponElement.Magic, Mt, M, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 100f, 150f, 0.2f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.06f, 0.8f, 1.1f);
            Power(w, 22f, 0.45f, 0.2f); Hits(w, 2); w.slashRadius = 0.9f; Targets(w, 3); w.afterimageSeconds = 0.5f;
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData satelliteOrbs = k.Weapon("SatelliteOrbs", "v2:ch10_satellite_orbs_idle", "衛星の魔珠", "衛星の精霊の珠。魔法の守り。珠が2つ、内側と外側の軌道で体の周りを回る。外側が先に削り、内側が残りを削る（各 一撃×2）。本体の台座は撃たない。", WeaponRarity.R, WeaponElement.Magic, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.0f, 1.6f, 70f, 50f, 0.3f); Timing(w, 4.0f, 0.1f, 1.0f, 1.4f);
            Power(w, 14f, 0.3f, 0f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 2f; w.twinOrbitGuard = true;
            Art(w, parts: new[] { "ch10_satellite_orbs_orb_outer", "ch10_satellite_orbs_orb_inner" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData saturnRing = k.Weapon("TwinSatelliteOrbs", "v2:ch10_saturn_blood_ring_idle", "土星の血環", "褐羽の環。血の武器。血の環を投げると敵の周りを回り続ける環になり、3秒間その敵に当たり続ける。倒れると近くの敵へ移る。1投で最大HPの2%を払う。投げている間は手元が空。", WeaponRarity.SR, WeaponElement.Blood, ThrowTemplate, S, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 6.0f, 0.12f, 1.6f, 2.0f);
            Power(w, 10f, 0.25f, 0.1f); Shot(w, 11f, 360f, 1, 0.8f); w.bloodCost = 0.02f; w.grindSeconds = 3f; w.grindDamageRate = 0.6f; w.grindOrbitRadius = 0.5f; w.hideWhileFlying = true;
            Art(w, attack: "ch10_saturn_blood_ring_attack", bullet: "ch10_saturn_blood_ring_attack", bulletScale: 0.8f);
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.08f, 0f));
        });
        WeaponData uranusRings = k.Weapon("UranusTwinRings", "v2:ch10_uranus_twin_rings_idle", "天王星の双環", "天王星の環。血の守り。2つの環を敵との間に投げると、その場で逆回りに回り続ける。環の間に入った弾は進めず削られ続ける。2つ合わせてHP（一撃×10）、尽きるか5秒で消える。置くたび最大HPの3%を払う。", WeaponRarity.SR, WeaponElement.Blood, ThrowTemplate, S, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Defense); Orbit(w, 1.2f, 2.3f, 65f, 45f, 0.3f); Timing(w, 5.0f, 0.12f, 1.4f, 2.0f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 10f, 0f, 1, 0.5f); w.blockMultiplier = 10f; w.placeGuardSeconds = 5f; w.placeGuardRadius = 1.0f; w.placeGuardTrap = true; w.hideWhileFlying = true; w.bloodCost = 0.03f;
            Art(w, placed: new[] { "ch10_uranus_twin_rings_placed_1", "ch10_uranus_twin_rings_placed_2" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData neptuneRing = k.Weapon("NeptuneRing", "v2:ch10_neptune_ring_idle", "海王星の環", "海王星の環。血の守り。環から潮の流れが一直線に伸び、流れの上の弾は環へ流されて削られる（流れの上の敵も遅くなる）。流れ全体で防ぐ力（一撃×4）、尽きると止まる。消すたび最大HPの1%を払う。", WeaponRarity.SR, WeaponElement.Blood, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.0f, 70f, 50f, 0.3f); Timing(w, 4.5f, 0.1f, 1.4f, 2.0f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 4f; w.laneGuardSeconds = 6f; w.laneGuardLength = 4.5f; w.laneGuardWidth = 0.45f; w.laneFlow = true; w.bloodCost = 0.01f;
            Art(w, attack: "ch10_neptune_ring_attack", placed: new[] { "ch10_neptune_ring_flow_1", "ch10_neptune_ring_flow_2" });
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData bloodTalisman = k.Weapon("GravityRing", "v2:ch10_blood_star_talisman_idle", "血星の護符", "術の精霊の護符。血の守り。護符を弾へ飛ばし、削り切った弾を血の弾に変えて敵へ撃ち返す（血の弾なので敵の守りも抜ける）。撃ち返せなかった弾はそのまま消える。撃ち返すたび最大HPの2%を払う。", WeaponRarity.R, WeaponElement.Blood, Rt, S, w =>
        {
            Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.2f, 80f, 55f, 0.3f); Timing(w, 5.0f, 0.1f, 1.0f, 1.4f);
            Power(w, 14f, 0.3f, 0.1f); Shot(w, 12f, 0f, 1, 0.5f); w.blockMultiplier = 8f; w.talismanReflect = true; w.bloodCost = 0.02f;
            Art(w, bullet: "ch10_blood_star_talisman_bullet_talisman", bulletScale: 0.9f, alt: "ch10_blood_star_talisman_bullet_reflected");
            w.altProjectileSprite = V2("ch10_blood_star_talisman_bullet_reflected");   // 撃ち返した血の弾の絵（交互の弾ではない）
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f));
        });
        WeaponData sunClaws = k.Weapon("SolarGreatsword", "v2:ch10_sun_blood_claws_idle", "太陽の血爪", "白陽の爪。血の武器。振ると血が伸びて大きな爪になる。払ったHPが熱としてたまり、合計で最大HPの3割分を払うと数秒、爪が日輪になって周りを焼き続ける。1振りで最大HPの3%を払う。", WeaponRarity.SR, WeaponElement.Blood, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.4f, 0.8f, 80f, 120f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.2f, 0.08f, 1.0f, 1.4f);
            Power(w, 40f, 0.8f, 0.3f); Hits(w, 2); w.slashRadius = 1.2f; Targets(w, 4); w.hitKnockback = 2f; w.bloodCost = 0.03f; w.paidHpPowerRate = 0.15f; w.solarHeatRatio = 0.3f;
            Art(w, attack: "ch10_sun_blood_claws_attack", placed: new[] { "ch10_sun_blood_claws_sun_1", "ch10_sun_blood_claws_sun_2" });
            Engrave(w, (UniqueEffectType.Explosion, 1.3f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData eclipseDagger = k.Weapon("EclipseDagger", "v2:ch10_eclipse_dagger_idle", "月蝕の短剣", "血の術の精霊の短剣。血の武器。速い連撃。振ると刃が血で伸びる。一振りごとに自分の最大HPの3%を払い、当てた敵の最大HPの3%も削る（大きい敵は1%）。払いが重いぶん、大きな敵ほど削れる。", WeaponRarity.R, WeaponElement.Blood, Mt, S, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.1f, 0.65f, 120f, 170f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.5f, 0.04f, 0.5f, 0.7f);
            Power(w, 14f, 0.3f, 0.2f); Hits(w, 3); w.slashRadius = 0.7f; Targets(w, 1); w.bloodCost = 0.03f; w.percentMaxHpDamage = 0.03f;
            Art(w, attack: "ch10_eclipse_dagger_attack");
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.7f, 1f));
        });

        WeaponData eStardust = k.EnemyCopy(stardust), eCometStaff = k.EnemyCopy(cometStaff), eMeteor = k.EnemyCopy(meteorBook), eMoon = k.EnemyCopy(moonShield), eStarSword = k.EnemyCopy(starSword),
            eOrbs = k.EnemyCopy(satelliteOrbs), eSaturn = k.EnemyCopy(saturnRing), eUranus = k.EnemyCopy(uranusRings), eNeptune = k.EnemyCopy(neptuneRing), eTalisman = k.EnemyCopy(bloodTalisman),
            eSunClaws = k.EnemyCopy(sunClaws), eEclipse = k.EnemyCopy(eclipseDagger);

        AccessoryData core = k.Accessory("SpiritCore_Data", "spirit_core", "精霊の核", "白陽の核。最大MPが上がる【仮：呼び出しが強くなる効果は後で】", 3, AccessoryEffectType.MaxMPUp, new[] { 20f, 6f, 6f, 6f, 12f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        GameObject swordSpirit = k.Enemy("剣の精霊兵", "c10_sword_spirit", "Profile_C10SwordSpirit", EnemyClass.C, 320f, 0.75f, 24f, 40, 8f, Ch, null, eStarSword, FirstDrop);
        GameObject chantSpirit = k.Enemy("術の精霊", "c10_chant_spirit", "Profile_C10ChantSpirit", EnemyClass.C, 220f, 0.55f, 24f, 40, 4f, Kd, eTalisman, null);
        GameObject cometSpirit = k.Enemy("彗星の精霊", "c10_comet_spirit", "Profile_C10CometSpirit", EnemyClass.C, 230f, 0.6f, 26f, 42, 4f, Kd, eCometStaff, null);
        GameObject satelliteSpirit = k.Enemy("衛星の精霊", "c10_satellite_spirit", "Profile_C10SatelliteSpirit", EnemyClass.C, 240f, 0.6f, 22f, 42, 5f, Kd, eOrbs, null);
        GameObject bloodSpirit = k.Enemy("血の術の精霊", "c10_blood_spirit", "Profile_C10BloodSpirit", EnemyClass.C, 250f, 0.6f, 24f, 42, 5f, St, null, eEclipse);
        GameObject healingSpirit = k.Enemy("癒しの精霊", "c10_healing_spirit", "Profile_C10HealingSpirit", EnemyClass.C, 230f, 0.5f, 18f, 44, 5f, Kd, eMoon, null);
        GameObject researcher = k.Enemy("暴走の研究員", "c10_overload_researcher", "Profile_C10OverloadResearcher", EnemyClass.C, 200f, 0.5f, 22f, 44, 3f, Kd, eMeteor, null);
        GameObject caller = k.Enemy("精霊の呼び手", "c10_spirit_caller", "Profile_C10SpiritCaller", EnemyClass.C, 210f, 0.5f, 20f, 46, 3f, Kd, eStardust, null);
        GameObject neptune = k.Enemy("海王星の精霊", "c10_neptune_spirit", "Profile_C10Neptune", EnemyClass.A, 1300f, 0.55f, 30f, 150, 12f, Kd, eNeptune, null, o => Big(o, 0.46f));
        GameObject uranus = k.Enemy("天王星の精霊", "c10_uranus_spirit", "Profile_C10Uranus", EnemyClass.A, 1200f, 0.6f, 30f, 150, 10f, Kd, eUranus, null, o => Big(o, 0.46f));
        GameObject saturn = k.Enemy("褐羽", "c10_saturn_spirit", "Profile_C10Saturn", EnemyClass.A, 1800f, 0.4f, 28f, 180, 16f, Kd, eSaturn, null, o => Big(o, 0.5f));
        GameObject sun = k.Enemy("白陽", "c10_sun_spirit", "Profile_C10Sun", EnemyClass.S, 3000f, 0.7f, 40f, 360, 16f, Ch, null, eSunClaws, o => { Big(o, 0.5f); Hold(o, core); });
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
            k.Stage(1, "魔力の森の入口", "魔力で巨大に育った光る木と茸の森。剣の精霊兵は武器とスキルを両方使う。初めて倒すと星剣が手に入る。", "mana_forest_edge", gForest, oForest, new Vector2(0.62f, 0.18f), 14.5f, 4.9f, st =>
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
