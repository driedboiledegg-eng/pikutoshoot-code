using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 5章（学問の大陸）の武器・敵・アクセサリ・12ステージを、素材から一括で作るメニュー（2026-11-02）
//   「Tools/ストーリー/5章を作成（武器・敵・ステージ）」。案は docs/CHAPTER5_PLAN.md。値はすべて【仮】
//   武器15：炎・氷・光線の杖、巡星の魔導書、騎槍、錫杖、挑発の大盾、結界の魔導書、疾風の剣、業火の杖、聖者の錫杖、不動の大盾、団長の騎槍、星詠みの魔導書、緋の大鎌
//   仕組み（Battle/Weapons/Chapter5/）：燃える・凍える・当てて回復・吸い寄せ・光の板・駆け抜け・血の代償。騎槍は4章の後ろ抜き
//   【仮】巡星・星詠みの魔導書の「玉が守る」動きはまだ無い（今は3発・6発を続けて撃つ）。光線の杖は敵が使うと速い弾
//   敵28：王国の兵4・学院8・騎士・冒険者2・スキルの敵8・梟・冒険者パーティ4・騎士団長・少女2（第1・第2段階）
//   スキル：Chapter5SkillsMenu
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter5SetupMenu
{
    [MenuItem("Tools/ストーリー/5章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);

    [MenuItem("Tools/ストーリー/5章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("5章を作成", "5章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(5) { rebuildWaves = rebuild, goldReward = 480, deathCoinReward = 9 };
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;

        // ━━━ 武器（15）━━━
        WeaponData fireStaff = k.Weapon("FireStaff", "fire_staff", "炎の杖", "学院の学生の杖。当てた敵が4秒燃え、燃えている間は回復を受けられない。回復役がいる陣形に強い。", WeaponRarity.C,
            WeaponElement.Magic, Rt, LongScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 5.5f, 0.1f, 1.3f, 1.7f);
                Power(w, 14f, 0.35f, 0f); Shot(w, 12f, 0f, 1, 0.6f); w.burnSeconds = 4f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Explosion, 1.0f, 0f), (UniqueEffectType.BulletSizeUp, 1.2f, 0f), (UniqueEffectType.Homing, 2f, 0f));
            });
        WeaponData iceStaff = k.Weapon("IceStaff", "ice_staff", "氷の杖", "学院の学生の杖。当てるほど敵が冷えて遅くなり、4回で2秒凍る（ボスは遅くなるだけ）。突進や長い詠唱を止める。", WeaponRarity.C,
            WeaponElement.Magic, Rt, LongScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 5.5f, 0.1f, 1.1f, 1.5f);
                Power(w, 11f, 0.3f, 0f); Shot(w, 12f, 0f, 1, 0.4f); w.chillPerHit = 0.15f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.BulletSizeUp, 1.2f, 0f), (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.Chain, 1f, 0f));
            });
        WeaponData beamStaff = k.Weapon("BeamStaff", "beam_staff", "光線の杖", "学院の研究者の杖。一瞬で届く光線が直線上の敵を貫く。盾を持たない隊列に強い。", WeaponRarity.C,
            WeaponElement.Magic, LaserTemplate, LongScale, w =>
            {
                Laser(w, WeaponType.Attack); Orbit(w, 1.2f, 2.6f, 60f, 40f, 0.35f); Timing(w, 7.0f, 0.12f, 1.8f, 2.4f);
                Power(w, 20f, 0.45f, 0.1f); Shot(w, 30f, 0f, 1, 0.5f);
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
                WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Penetrate, 1f, 0f);
            });
        WeaponData orbitGrimoire = k.Weapon("OrbitStarGrimoire", "orbit_star_grimoire", "巡星の魔導書", "上級の学生の魔導書。魔法の玉を3つ続けて放つ（玉が手元で守る動きは作る途中）。", WeaponRarity.C,
            WeaponElement.Magic, Rt, SquareScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.1f, 2.2f, 75f, 55f, 0.3f); Timing(w, 5.5f, 0.1f, 2.2f, 2.6f);
                Power(w, 9f, 0.25f, 0f); Shot(w, 11f, 0f, 3, 0.4f); w.burstInterval = 0.2f;
                Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Chain, 2f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
            });
        WeaponData lance = k.Weapon("Lance", "lance", "騎槍", "騎士の騎槍。感知が縦に長く、一直線に突き出して並んだ敵を貫く（当てた敵のすぐ後ろにも同じダメージ）。", WeaponRarity.C,
            WeaponElement.Physical, Mt, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.5f, 0.85f, 60f, 95f, 0.3f); Shape(w, 0.6f, 0f); Timing(w, 3.0f, 0.1f, 1.4f, 1.8f);
                Power(w, 30f, 0.55f, 0.2f); Hits(w, 1); w.slashRadius = 0.8f; Targets(w, 1); w.hitKnockback = 1.5f; w.pierceBehind = 2.4f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData ringedStaff = k.Weapon("RingedStaff", "ringed_staff", "錫杖", "僧侶の錫杖。叩くたびに持ち主のHPが少し回復する。長い戦いに強い。", WeaponRarity.C,
            WeaponElement.Magic, Mt, LongScale, w =>
            {
                Melee(w, MeleeMotion.Smash, WeaponType.Attack); Orbit(w, 1.2f, 0.7f, 90f, 130f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.08f, 0.8f, 1.1f);
                Power(w, 16f, 0.35f, 0f); Hits(w, 2); w.slashRadius = 0.8f; Targets(w, 2); w.healOnHit = 0.08f;
                Engrave(w, (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData tauntShield = k.Weapon("TauntShield", "taunt_shield", "挑発の大盾", "重装の冒険者の大盾。近くを飛ぶ敵の弾を自分へ曲げて受け止める。弾が多い所に強い。", WeaponRarity.C,
            WeaponElement.Physical, Dt, SquareScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.0f, 0.7f, 80f, 110f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.06f, 0.8f, 1.1f);
                Power(w, 12f, 0.3f, 0.1f); Hits(w, 1); w.blockMultiplier = 6f; w.slashRadius = 1.0f; w.hitKnockback = 2f; w.tauntPull = true; w.rodPullRadius = 2.2f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData barrierGrimoire = k.Weapon("BarrierGrimoire", "barrier_grimoire", "結界の魔導書", "学院の守衛の魔導書。魔法の弾が来る方へ光の板を飛ばして張る（3枚まで。1枚で3発防ぎ、6秒で消える）。物理の弾は防げない。", WeaponRarity.C,
            WeaponElement.Magic, Rt, SquareScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.0f, 70f, 50f, 0.3f); Timing(w, 4.5f, 0.1f, 1.2f, 1.6f);
                Power(w, 8f, 0.2f, 0f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 6f;
                w.barrierPanels = 3; w.barrierHits = 3; w.barrierSeconds = 6f; w.barrierSprite = k.Fx("barrier_panel");
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
            });
        // 中ボス①：冒険者パーティ
        WeaponData galeSword = k.Weapon("GaleSword", "gale_sword", "疾風の剣", "冒険者の剣士の剣。狙った敵へ一直線に駆け抜け、通り道の敵をまとめて斬る。", WeaponRarity.R,
            WeaponElement.Physical, Mt, LongScale, w =>
            {
                Melee(w, MeleeMotion.Sweep, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 100f, 150f, 0.2f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.08f, 1.0f, 1.4f);
                Power(w, 26f, 0.5f, 0.2f); Hits(w, 1); w.slashRadius = 0.9f; Targets(w, 2); w.lineSweep = 3.5f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData infernoStaff = k.Weapon("InfernoStaff", "inferno_staff", "業火の杖", "冒険者の魔法使いの杖。当てた敵が燃え、燃えた敵が倒れると周りの敵に燃え移る。", WeaponRarity.R,
            WeaponElement.Magic, Rt, LongScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.5f, 65f, 45f, 0.3f); Timing(w, 6.0f, 0.1f, 1.5f, 1.9f);
                Power(w, 22f, 0.5f, 0.1f); Shot(w, 12f, 0f, 1, 0.8f); w.burnSeconds = 5f; w.burnSpread = true;
                Engrave(w, (UniqueEffectType.Explosion, 1.2f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Homing, 2f, 0f));
            });
        WeaponData saintStaff = k.Weapon("SaintStaff", "saint_staff", "聖者の錫杖", "冒険者の僧侶の錫杖。鈴の音の波を飛ばし、当たるたびに持ち主が回復する（敵が持つと周りの仲間も）。", WeaponRarity.R,
            WeaponElement.Magic, Rt, LongScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.3f, 70f, 50f, 0.3f); Timing(w, 5.5f, 0.1f, 1.4f, 1.8f);
                Power(w, 16f, 0.4f, 0f); Shot(w, 10f, 0f, 1, 0.5f); w.healOnHit = 0.15f;
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.4f, 0f), (UniqueEffectType.Chain, 2f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
                WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Penetrate, 1f, 0f);
            });
        WeaponData immovableShield = k.Weapon("ImmovableShield", "immovable_shield", "不動の大盾", "冒険者の重装の大盾。広い範囲の敵の弾を自分へ引き寄せて受け止め、受けても下がらない。", WeaponRarity.R,
            WeaponElement.Physical, Dt, SquareScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.0f, 0.7f, 75f, 105f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.06f, 0.8f, 1.1f);
                Power(w, 16f, 0.35f, 0.1f); Hits(w, 1); w.blockMultiplier = 9f; w.slashRadius = 1.1f; w.hitKnockback = 2.5f; w.tauntPull = true; w.rodPullRadius = 3.2f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.Reflect, 1f, 0f));
            });
        // 中ボス②：騎士団長
        WeaponData commanderLance = k.Weapon("CommanderLance", "commander_lance", "団長の騎槍", "騎士団長の騎槍。一直線に突き抜け、すぐ後ろの敵まで貫いた後、通り道の左右の敵も弾き飛ばす。", WeaponRarity.R,
            WeaponElement.Physical, Mt, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.6f, 0.9f, 55f, 90f, 0.35f); Shape(w, 0.6f, 0f); Timing(w, 3.2f, 0.12f, 1.6f, 2.0f);
                Power(w, 44f, 0.8f, 0.3f); Hits(w, 1); w.slashRadius = 0.9f; Targets(w, 1); w.hitKnockback = 2f; w.pierceBehind = 3.0f; w.steamBurstRadius = 1.4f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // ボス：人工精霊の少女
        WeaponData starGrimoire = k.Weapon("StarReadingGrimoire", "star_reading_grimoire", "星詠みの魔導書", "人工精霊の少女の魔導書。星座のように6つの魔法の玉を続けて放つ（玉が周りを回って守る動きは作る途中）。", WeaponRarity.SR,
            WeaponElement.Magic, Rt, SquareScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 65f, 45f, 0.3f); Timing(w, 6.0f, 0.1f, 2.6f, 3.0f);
                Power(w, 12f, 0.3f, 0.1f); Shot(w, 12f, 0f, 6, 0.4f); w.burstInterval = 0.15f;
                Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.Chain, 2f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
            });
        WeaponData scythe = k.Weapon("CrimsonScythe", "crimson_scythe", "緋の大鎌", "人工精霊の少女の大鎌。血の武器。広く薙ぎ払って3体までを3回斬り、全部の属性の弾を消す。使うたびに持ち主が最大HPの4%を払う。", WeaponRarity.SR,
            WeaponElement.Blood, Dt, LongScale, w =>
            {
                Melee(w, MeleeMotion.Sweep, WeaponType.Defense); Orbit(w, 1.4f, 0.8f, 80f, 120f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.1f, 1.2f, 1.6f);
                Power(w, 30f, 0.6f, 0.2f); Hits(w, 3); w.slashRadius = 1.4f; Targets(w, 3); w.blockMultiplier = 8f; w.hitKnockback = 1.5f; w.bloodCost = 0.04f;
                Engrave(w, (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });

        WeaponData eFire = k.EnemyCopy(fireStaff), eIce = k.EnemyCopy(iceStaff), eBeam = k.EnemyCopy(beamStaff), eOrbit = k.EnemyCopy(orbitGrimoire),
            eLance = k.EnemyCopy(lance), eRinged = k.EnemyCopy(ringedStaff), eTaunt = k.EnemyCopy(tauntShield), eBarrier = k.EnemyCopy(barrierGrimoire),
            eGale = k.EnemyCopy(galeSword), eInferno = k.EnemyCopy(infernoStaff), eSaint = k.EnemyCopy(saintStaff), eImmovable = k.EnemyCopy(immovableShield),
            eCommander = k.EnemyCopy(commanderLance), eStar = k.EnemyCopy(starGrimoire), eScythe = k.EnemyCopy(scythe);
        // 敵の光線の杖：弾の Prefab（光の弾）を速く撃つ
        if (eBeam != null) { eBeam.moveType = WeaponMoveType.Ranged; EditorUtility.SetDirty(eBeam); }

        // 前の章の武器（王国の兵・冒険者）
        WeaponData eSword = Load("Assets/Resources/WeaponData/Chapter2/E2_SlenderSword.asset");
        WeaponData eSpear = Load("Assets/Resources/WeaponData/Chapter2/E2_LeafbladeSpear.asset");
        WeaponData eShield = Load("Assets/Resources/WeaponData/Chapter3/E3_IronGreatShield.asset");
        WeaponData eHandAxe = Load("Assets/Resources/WeaponData/Chapter1/E_HandAxe.asset");
        WeaponData eBow = Load("Assets/Resources/WeaponData/Chapter1/E1_HuntingBow.asset");
        if (eSword == null || eShield == null || eBow == null) Debug.LogWarning("5章：前の章の武器が見つかりません。先に「2章を作成」「3章を作成」を実行してください");

        // ━━━ アクセサリ ━━━
        AccessoryData spectacles = k.Accessory("SageSpectacles_Data", "sage_spectacles", "賢者の眼鏡", "冒険者の魔法使いの眼鏡。スキルの待ち時間が短くなる【仮：自動のスキルだけ縮む効果は後で】", 1,
            AccessoryEffectType.CooldownDown, new[] { 0.06f, 0.02f, 0.02f, 0.02f, 0.04f });
        AccessoryData crystal = k.Accessory("ManaCrystal_Data", "mana_crystal", "魔力の結晶", "人工精霊の少女の結晶。攻撃が上がる【仮：魔法の武器だけ強くなる効果は後で】", 2,
            AccessoryEffectType.AttackUp, new[] { 3f, 1f, 1f, 1f, 2f });

        // ━━━ 敵 ━━━
        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge;
        GameObject soldierSword = k.Enemy("王国の兵（剣）", "c5_soldier_sword", "Profile_C5SoldierSword", EnemyClass.C, 100f, 0.65f, 11f, 18, 4f, St, null, eSword);
        GameObject soldierSpear = k.Enemy("王国の兵（槍）", "c5_soldier_spear", "Profile_C5SoldierSpear", EnemyClass.C, 95f, 0.65f, 12f, 18, 4f, St, null, eSpear);
        GameObject soldierShield = k.Enemy("王国の兵（盾）", "c5_soldier_shield", "Profile_C5SoldierShield", EnemyClass.C, 120f, 0.55f, 10f, 18, 7f, St, eHandAxe, eShield);
        GameObject soldierBow = k.Enemy("王国の兵（弓）", "c5_soldier_bow", "Profile_C5SoldierBow", EnemyClass.C, 60f, 0.55f, 11f, 18, 2f, Kd, eBow, null);
        GameObject studentFire = k.Enemy("学院の学生（炎）", "c5_student_fire", "Profile_C5StudentFire", EnemyClass.C, 55f, 0.5f, 12f, 18, 1f, Kd, eFire, null);
        GameObject studentIce = k.Enemy("学院の学生（氷）", "c5_student_ice", "Profile_C5StudentIce", EnemyClass.C, 55f, 0.5f, 11f, 18, 1f, Kd, eIce, null);
        GameObject researcher = k.Enemy("学院の研究者", "c5_researcher", "Profile_C5Researcher", EnemyClass.C, 60f, 0.5f, 13f, 20, 1f, Kd, eBeam, null);
        GameObject seniorStudent = k.Enemy("上級の学生", "c5_senior_student", "Profile_C5SeniorStudent", EnemyClass.C, 65f, 0.5f, 12f, 20, 2f, Kd, eOrbit, null);
        GameObject academyGuard = k.Enemy("学院の守衛", "c5_academy_guard", "Profile_C5AcademyGuard", EnemyClass.C, 95f, 0.55f, 9f, 20, 5f, Kd, eBarrier, null, FirstDrop);
        GameObject knight = k.Enemy("騎士", "c5_knight", "Profile_C5Knight", EnemyClass.C, 130f, 0.7f, 13f, 22, 6f, Ch, null, eLance);
        GameObject priest = k.Enemy("僧侶の冒険者", "c5_adventurer_priest", "Profile_C5AdventurerPriest", EnemyClass.C, 80f, 0.55f, 10f, 20, 3f, St, null, eRinged);
        GameObject tank = k.Enemy("重装の冒険者", "c5_adventurer_tank", "Profile_C5AdventurerTank", EnemyClass.C, 150f, 0.5f, 10f, 22, 8f, St, null, eTaunt);
        // スキルの敵
        GameObject librarian = k.Enemy("沈黙の司書", "c5_librarian", "Profile_C5Librarian", EnemyClass.C, 60f, 0.5f, 9f, 20, 1f, Kd, null, null);
        GameObject dispeller = k.Enemy("解呪師", "c5_dispeller", "Profile_C5Dispeller", EnemyClass.C, 70f, 0.55f, 9f, 20, 2f, Kd, null, null);
        GameObject frostMage = k.Enemy("氷結の術士", "c5_frost_mage", "Profile_C5FrostMage", EnemyClass.C, 60f, 0.5f, 11f, 20, 1f, Kd, null, null);
        GameObject chantResearcher = k.Enemy("詠唱の研究者", "c5_chant_researcher", "Profile_C5ChantResearcher", EnemyClass.C, 65f, 0.5f, 10f, 22, 1f, Kd, eFire, null);
        GameObject manaResearcher = k.Enemy("魔力の研究者", "c5_mana_researcher", "Profile_C5ManaResearcher", EnemyClass.C, 65f, 0.5f, 10f, 22, 1f, Kd, eIce, null);
        GameObject reflectResearcher = k.Enemy("反射の研究者", "c5_reflect_researcher", "Profile_C5ReflectResearcher", EnemyClass.C, 70f, 0.5f, 9f, 22, 2f, Kd, null, null);
        GameObject swordPupil = k.Enemy("剣術の門下生", "c5_sword_pupil", "Profile_C5SwordPupil", EnemyClass.C, 90f, 0.7f, 11f, 20, 3f, St, null, eSword);
        GameObject shootingPupil = k.Enemy("射撃の門下生", "c5_shooting_pupil", "Profile_C5ShootingPupil", EnemyClass.C, 60f, 0.55f, 10f, 20, 1f, Kd, eBow, null);
        GameObject owl = k.Enemy("使い魔の梟", "c5_familiar_owl", "Profile_C5FamiliarOwl", EnemyClass.C, 40f, 0.9f, 7f, 10, 1f, EnemyMovementType.Zigzag, null, null);
        // 中ボス①：冒険者パーティ（剣士を倒せばクリア）
        GameObject pSwordsman = k.Enemy("冒険者の剣士", "c5_party_swordsman", "Profile_C5PartySwordsman", EnemyClass.B, 360f, 0.8f, 15f, 60, 5f, Ch, null, eGale, o => Big(o, 0.4f));
        GameObject pMage = k.Enemy("冒険者の魔法使い", "c5_party_mage", "Profile_C5PartyMage", EnemyClass.B, 220f, 0.5f, 16f, 50, 2f, Kd, eInferno, null, o => { Big(o, 0.38f); Hold(o, spectacles); });
        GameObject pPriest = k.Enemy("冒険者の僧侶", "c5_party_priest", "Profile_C5PartyPriest", EnemyClass.B, 240f, 0.5f, 12f, 50, 3f, Kd, eSaint, null, o => Big(o, 0.38f));
        GameObject pTank = k.Enemy("冒険者の重装", "c5_party_tank", "Profile_C5PartyTank", EnemyClass.B, 420f, 0.45f, 12f, 50, 12f, St, null, eImmovable, o => Big(o, 0.42f));
        // 中ボス②：騎士団長
        GameObject commander = k.Enemy("騎士団長", "c5_knight_commander", "Profile_C5KnightCommander", EnemyClass.B, 460f, 0.7f, 17f, 80, 9f, Ch, null, eCommander, o => Big(o, 0.42f));
        // ボス：人工精霊の少女（第1段階：星詠みの魔導書、第2段階：緋の大鎌）
        GameObject moonGirl = k.Enemy("人工精霊の少女", "c5_moon_girl", "Profile_C5MoonGirl", EnemyClass.A, 520f, 0.5f, 17f, 120, 4f, Kd, eStar, null, o => { Big(o, 0.44f); Hold(o, crystal); });
        GameObject moonGirl2 = k.Enemy("人工精霊の少女（第2段階）", "c5_moon_girl_broken", "Profile_C5MoonGirl", EnemyClass.A, 480f, 0.7f, 19f, 60, 5f, St, null, eScythe, o => Big(o, 0.44f));
        k.Portrait("Profile_C5MoonGirl", "moon_girl");
        k.Portrait("Profile_C5KnightCommander", "knight_commander");
        foreach (string p in new[] { "Profile_C5PartySwordsman", "Profile_C5KnightCommander", "Profile_C5MoonGirl" }) Entrance(p);

        // ━━━ スキル ━━━
        Chapter5SkillsMenu.Build();

        // ━━━ ステージ ━━━
        ContinentData continent = k.Continent();
        if (continent == null) return;
        GroundLayerSet gRoad = k.Layers("Road", 1501, "ground_road"), gTown = k.Layers("Town", 1502, "ground_town"),
            gAcademy = k.Layers("Academy", 1503, "ground_academy"), gCapital = k.Layers("Capital", 1504, "ground_capital"), gCastle = k.Layers("Castle", 1505, "ground_castle");
        GroundObjectSet oRoad = k.Objects("Road", 2501, 0.2f, "road"), oTown = k.Objects("Town", 2502, 0.18f, "town"),
            oAcademy = k.Objects("Academy", 2503, 0.18f, "academy"), oCapital = k.Objects("Capital", 2504, 0.18f, "capital"), oCastle = k.Objects("Castle", 2505, 0.16f, "castle");
        k.Tune(oRoad, "road", "watchtower", 0.8f, 2.4f, 0.3f); k.Tune(oRoad, "road", "oak_tree", 2f, 1.8f, 0.2f);
        k.Tune(oTown, "town", "timber_house", 1f, 2.4f, 0.3f); k.Tune(oAcademy, "academy", "academy_tower", 0.8f, 2.6f, 0.3f);
        k.Tune(oCapital, "capital", "townhouse", 1f, 2.4f, 0.3f); k.Tune(oCastle, "castle", "portcullis", 0.6f, 2.6f, 0.3f);

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "王国の街道", "麦畑の間の石の街道。王国の兵が隊列を組み、学院の学生が後ろから炎を飛ばす。", "royal_road", gRoad, oRoad, new Vector2(0.50f, 0.28f), 6.8f, 2.9f, st =>
            {
                Wave(st, "街道", 2.4f, 0.45f, 1, F(soldierSword, 2, N0), F(soldierBow, 2, N0), F(owl, 1, N0));
                Wave(st, "隊列", 2.3f, 0.45f, 1, F(soldierShield, 2, Fr), F(soldierSword, 1, Fr), F(studentFire, 2, Bk));
                Wave(st, "学生たち", 2.3f, 0.5f, 2, F(soldierSpear, 2, Fr), F(studentFire, 2, Bk), F(soldierBow, 1, Bk), F(owl, 2, N0));
            }, st => k.Piece(st, "road", "milestone", 1.8f, 3.0f)),
            k.Stage(2, "国境の関所", "石の関所と見張り塔。騎士が初めて突進してくる。剣術の門下生は近くの仲間と一斉に斬る。", "border_gate", gRoad, oRoad, new Vector2(0.52f, 0.12f), 6.9f, 2.92f, st =>
            {
                Wave(st, "関所の前", 2.4f, 0.45f, 1, F(soldierShield, 2, Fr), F(soldierBow, 2, Bk), F(studentIce, 1, Bk));
                Wave(st, "騎士", 2.3f, 0.5f, 1, F(knight, 1, N0), F(swordPupil, 2, Fr), F(soldierSpear, 1, Fr), F(studentFire, 1, Bk));
                Wave(st, "見張り塔", 2.3f, 0.5f, 2, F(knight, 2, Fr), F(swordPupil, 2, Fr), F(soldierBow, 2, Bk), F(studentIce, 1, Bk));
            }, st => k.Piece(st, "road", "watchtower", -2.6f, 6.0f)),
            k.Stage(3, "宿場町の夜", "灯りの点いた宿場町。冒険者たちの夜襲を45秒しのげ。", "night_inn_town", gTown, oTown, new Vector2(0.22f, 0.42f), 7.0f, 2.95f, st =>
            {
                Wave(st, "宿の前", 2.4f, 0.45f, 1, F(priest, 1, Mi), F(tank, 1, Fr), F(soldierSword, 2, Fr), F(soldierBow, 1, Bk));
                WaveData w = Wave(st, "夜襲", 2.0f, 0.3f, 1, F(soldierSword, 1, N0), F(swordPupil, 1, N0), F(priest, 1, N0), F(studentFire, 1, N0), F(owl, 1, N0));
                Survive(w, 45f);
                Wave(st, "夜明け", 2.3f, 0.5f, 2, F(tank, 1, Fr), F(soldierSpear, 2, Fr), F(priest, 1, Mi), F(shootingPupil, 2, Bk));
            }, st => k.Piece(st, "town", "lantern_post", 2.2f, 4.0f)),
            k.Stage(4, "冒険者ギルドの闘技場", "木の柵の闘技場。冒険者パーティ4人が待つ。重装が弾を吸い、僧侶が回復する。剣士を倒せ。", "guild_arena", gTown, oTown, new Vector2(0.24f, 0.50f), 7.1f, 2.97f, st =>
            {
                Wave(st, "前座", 2.4f, 0.45f, 1, F(swordPupil, 2, Fr), F(shootingPupil, 2, Bk), F(priest, 1, Mi));
                WaveData boss = Wave(st, "冒険者パーティ", 2.5f, 0.4f, 1, F(pTank, 1, Fr), F(pSwordsman, 1, Fr), F(pPriest, 1, Mi), F(pMage, 1, Bk));
                Reinforce(boss, 9f, 3, 8f, Nameless, swordPupil, shootingPupil);
            }),
            k.Stage(5, "王都の外壁", "白い城壁と跳ね橋。射撃の門下生が奥から一斉に撃つ。学院の守衛を初めて倒すと結界の魔導書が手に入る。", "capital_wall", gRoad, oRoad, new Vector2(0.42f, 0.47f), 7.2f, 3.0f, st =>
            {
                Wave(st, "跳ね橋", 2.4f, 0.45f, 1, F(soldierShield, 2, Fr), F(academyGuard, 1, Mi), F(shootingPupil, 2, Bk));
                Wave(st, "城壁の弓", 2.3f, 0.5f, 2, F(soldierSpear, 2, Fr), F(academyGuard, 1, Mi), F(shootingPupil, 3, Bk), F(soldierBow, 1, Bk));
                Wave(st, "門の守り", 2.3f, 0.5f, 2, F(knight, 1, Fr), F(soldierShield, 2, Fr), F(academyGuard, 1, Mi), F(studentFire, 2, Bk), F(owl, 1, N0));
            }, st => k.Piece(st, "road", "bridge_rail", 0f, 7.0f)),
            k.Stage(6, "魔法学院の門", "塔の並ぶ学院の門と噴水。炎と氷の杖、光線の杖がそろう。", "academy_gate", gAcademy, oAcademy, new Vector2(0.68f, 0.60f), 7.3f, 3.02f, st =>
            {
                Wave(st, "噴水", 2.4f, 0.45f, 1, F(academyGuard, 1, Mi), F(studentFire, 2, Bk), F(studentIce, 2, Bk), F(owl, 1, N0));
                Wave(st, "研究者", 2.3f, 0.5f, 1, F(academyGuard, 2, Mi), F(researcher, 2, Bk), F(frostMage, 1, Bk));
                Wave(st, "学院の術士", 2.2f, 0.5f, 2, F(soldierShield, 2, Fr), F(academyGuard, 1, Mi), F(researcher, 1, Bk), F(seniorStudent, 2, Bk), F(studentIce, 1, Bk));
            }, st => k.Piece(st, "academy", "crystal_fountain", 0f, 7.5f)),
            k.Stage(7, "図書塔", "本棚の並ぶ高い塔。禁書の書架を3つ壊せ。壊すまで司書が出続ける。", "library_tower", gAcademy, oAcademy, new Vector2(0.72f, 0.68f), 7.4f, 3.05f, st =>
            {
                Wave(st, "書庫", 2.4f, 0.45f, 1, F(librarian, 1, Bk), F(dispeller, 1, Mi), F(seniorStudent, 2, Bk), F(academyGuard, 1, Mi));
                WaveData w = Wave(st, "禁書の書架", 2.8f, 0.4f, 1, F(librarian, 2, Bk), F(dispeller, 1, Mi), F(academyGuard, 1, Mi), F(studentFire, 1, Bk));
                Destroy(w, "禁書の書架", true,
                    k.Target("forbidden_shelf", "forbidden_shelf_broken", -2.2f, 4.2f, 260f, 5f, 0f, 0f, 1.2f),
                    k.Target("forbidden_shelf", "forbidden_shelf_broken", 0f, 4.8f, 260f, 5f, 0f, 0f, 1.2f),
                    k.Target("forbidden_shelf", "forbidden_shelf_broken", 2.2f, 4.2f, 260f, 5f, 0f, 0f, 1.2f));
            }),
            k.Stage(8, "騎士団の練兵場", "砂の練兵場と旗。騎士団長が騎士の隊列の先頭で突進し、後ろに学院の術士。", "training_ground", gRoad, oRoad, new Vector2(0.78f, 0.47f), 7.5f, 3.07f, st =>
            {
                Wave(st, "練兵", 2.4f, 0.45f, 1, F(knight, 2, Fr), F(soldierShield, 1, Fr), F(studentFire, 2, Bk));
                Wave(st, "騎士の隊列", 2.3f, 0.5f, 2, F(knight, 2, Fr), F(tank, 1, Fr), F(researcher, 1, Bk), F(frostMage, 1, Bk), F(studentIce, 1, Bk));
                WaveData boss = Wave(st, "騎士団長", 2.5f, 0.4f, 1, F(commander, 1, Fr), F(knight, 2, Fr), F(researcher, 1, Bk), F(studentFire, 1, Bk));
                Reinforce(boss, 8f, 3, 7f, Nameless, knight, studentFire, studentIce);
            }),
            k.Stage(9, "城下町の大通り", "石畳の大通りと市場。全部の種類が混ざる。", "capital_street", gCapital, oCapital, new Vector2(0.43f, 0.60f), 7.6f, 3.1f, st =>
            {
                Wave(st, "市場", 2.4f, 0.45f, 1, F(soldierSword, 2, Fr), F(priest, 1, Mi), F(soldierBow, 2, Bk), F(owl, 2, N0));
                Wave(st, "大通り", 2.3f, 0.5f, 2, F(tank, 1, Fr), F(swordPupil, 2, Fr), F(manaResearcher, 1, Bk), F(shootingPupil, 2, Bk), F(reflectResearcher, 1, Mi));
                Wave(st, "広場", 2.2f, 0.5f, 2, F(knight, 1, Fr), F(soldierShield, 2, Fr), F(chantResearcher, 1, Bk), F(studentIce, 1, Bk), F(seniorStudent, 1, Bk), F(dispeller, 1, Mi));
            }),
            k.Stage(10, "城門", "王城の大きな門と落とし格子。落とし格子の巻き上げ機を壊せ。王国の兵が守る。", "castle_gate", gCapital, oCapital, new Vector2(0.56f, 0.73f), 7.7f, 3.12f, st =>
            {
                Wave(st, "門前", 2.4f, 0.45f, 1, F(soldierShield, 3, Fr), F(soldierSpear, 1, Fr), F(soldierBow, 2, Bk));
                Wave(st, "重装", 2.3f, 0.5f, 2, F(tank, 2, Fr), F(knight, 1, Fr), F(studentFire, 2, Bk), F(reflectResearcher, 1, Mi));
                WaveData w = Wave(st, "巻き上げ機", 2.6f, 0.4f, 1, F(soldierShield, 2, Fr), F(knight, 1, Fr), F(soldierBow, 2, Bk), F(priest, 1, Mi));
                Destroy(w, "巻き上げ機", false, k.Target("winch", "winch_broken", 0f, 4.6f, 520f, 10f, 0f, 0f, 1.3f));
            }),
            k.Stage(11, "王城の回廊", "赤い絨毯と肖像画の回廊。近衛の騎士と詠唱の研究者。", "castle_corridor", gCastle, oCastle, new Vector2(0.60f, 0.80f), 7.8f, 3.15f, st =>
            {
                Wave(st, "回廊", 2.4f, 0.45f, 1, F(knight, 2, Fr), F(chantResearcher, 1, Bk), F(manaResearcher, 1, Bk), F(studentIce, 1, Bk));
                Wave(st, "近衛", 2.3f, 0.5f, 2, F(knight, 2, Fr), F(soldierShield, 2, Fr), F(chantResearcher, 2, Bk), F(reflectResearcher, 1, Mi), F(librarian, 1, Bk));
                Wave(st, "玉座への道", 2.2f, 0.5f, 2, F(knight, 3, Fr), F(tank, 1, Fr), F(researcher, 1, Bk), F(seniorStudent, 1, Bk), F(frostMage, 1, Bk), F(dispeller, 1, Mi));
            }, st => k.Piece(st, "castle", "banner_pillar", -2.6f, 6.0f)),
            k.Stage(12, "月見の塔", "城の最上の塔、夜空と満月。人工精霊の少女が待つ。星を撃ち尽くした後、緋の大鎌を手に襲いかかる。", "moon_tower", gCastle, oCastle, new Vector2(0.62f, 0.93f), 7.9f, 3.1f, st =>
            {
                Wave(st, "塔の上", 2.4f, 0.45f, 1, F(knight, 1, Fr), F(soldierShield, 1, Fr), F(researcher, 1, Bk), F(seniorStudent, 1, Bk), F(owl, 2, N0));
                WaveData p1 = Wave(st, "月の少女", 2.5f, 0.4f, 1, F(moonGirl, 1, N0), F(studentFire, 1, Bk), F(owl, 2, N0));
                Reinforce(p1, 9f, 3, 8f, Nameless, studentFire, studentIce, owl);
                WaveData p2 = Wave(st, "緋の大鎌", 2.5f, 0.4f, 1, F(moonGirl2, 1, N0), F(knight, 1, Fr), F(seniorStudent, 1, Bk));
                Reinforce(p2, 9f, 3, 8f, Nameless, knight, seniorStudent);
            }, st => k.Piece(st, "castle", "throne_chair", 0f, 8.0f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("5章を作成しました（武器：" + k.WeaponFolder + "、敵：" + EnemyFolder + "、ステージ：C5_Stage01〜12）");
    }
}
