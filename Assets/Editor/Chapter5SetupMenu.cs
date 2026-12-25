using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 5章（学問の大陸）の武器・敵・アクセサリ・12ステージを、素材から一括で作るメニュー（2026-11-02）
//   「Tools/ストーリー/5章を作成（武器・敵・ステージ）」。案は docs/CHAPTER5_PLAN.md。値はすべて【仮】
//   武器12（2026-11-08 作り直し）：魔導杖・魔導書・結晶の杖・魔導槍・魔法剣・守護の大盾・守護の魔杖・守護結晶・血刃・冒険者の長剣・騎士の長剣・王国騎士の大剣（魔法盾は3章のルーンの盾を名前を変えた物）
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

        // ━━━ 武器（2026-11-08 作り直し。docs/WEAPON_128_TALLY.md の5章。直す6・足す5。やめた物（氷の杖・光線の杖・錫杖・聖者の錫杖・業火の杖・不動の大盾・星詠みの魔導書・緋の大鎌・結界の魔導書→8章）はもう作らない）━━━
        // 絵は Assets/assets/weapons/v2/ch5_*.png（v2:）。大きさ：長物 0.4・中物 0.55・小物 0.5
        Vector2 L = new Vector2(0.4f, 0.4f), M = new Vector2(0.55f, 0.55f), S = new Vector2(0.5f, 0.5f);
        WeaponData magicStaff = k.Weapon("FireStaff", "v2:ch5_academy_fire_staff_idle", "魔導杖", "魔法学院の生徒の杖。当てた敵が4秒燃え続ける。燃えている間は回復を受けられず、燃えた敵が倒れると近くの敵へ燃え移る。", WeaponRarity.C,
            WeaponElement.Magic, Rt, L, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 5.5f, 0.1f, 1.3f, 1.7f);
                Power(w, 14f, 0.35f, 0f); Shot(w, 12f, 0f, 1, 0.6f); w.burnSeconds = 4f; w.burnSpread = true;
                Art(w, bullet: "ch5_academy_fire_staff_bullet_fire", bulletScale: 0.9f);
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Explosion, 1.0f, 0f), (UniqueEffectType.BulletSizeUp, 1.2f, 0f), (UniqueEffectType.Homing, 2f, 0f));
            });
        WeaponData grimoire = k.Weapon("OrbitStarGrimoire", "v2:ch5_academy_grimoire_idle", "魔導書", "魔法学院の研究生の魔導書。3つの玉を放ち、外れた玉は消えずに手元へ戻って周りを回り、次の発射で再び飛ぶ（弾を無駄にしない）。【仮：今は玉が手元へ戻るまで】", WeaponRarity.C,
            WeaponElement.Magic, Rt, S, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.1f, 2.2f, 75f, 55f, 0.3f); Timing(w, 5.5f, 0.1f, 2.2f, 2.6f);
                Power(w, 9f, 0.25f, 0f); Shot(w, 11f, 0f, 3, 0.4f); w.burstInterval = 0.2f; w.boomerangFlight = true; w.returnPower = 1f;
                Art(w, attack: "ch5_academy_grimoire_open", bullet: "ch5_academy_grimoire_bullet_star", bulletScale: 0.9f);
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Chain, 2f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Explosion, 1.0f, 0f));
            });
        WeaponData crystalStaff = k.Weapon("CrystalStaff", "v2:ch5_crystal_staff_idle", "結晶の杖", "王立魔法研究員の杖。他の武器が敵に当てるたびに杖の結晶が育ち、10回で大結晶弾（威力5倍）を放つ。自分では撃たない。", WeaponRarity.R,
            WeaponElement.Magic, Rt, L, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 65f, 45f, 0.3f); Timing(w, 6.0f, 0.15f, 0.8f, 0.6f);
                Power(w, 16f, 0.4f, 0.1f); Shot(w, 10f, 0f, 1, 1.0f); w.growHits = 10; w.growPower = 5f;
                Art(w, attack: "ch5_crystal_staff_grown", bullet: "ch5_crystal_staff_bullet_crystal", bulletScale: 1.0f, bigShot: "ch5_crystal_staff_bullet_crystal");
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Explosion, 1.2f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 2f));
            });
        WeaponData magicLance = k.Weapon("Lance", "v2:ch5_magic_lance_idle", "魔導槍", "王国魔導騎士の槍。魔法の武器。光の突きが遠くまで届き、直線上の敵を威力を落とさず貫く（当てた敵のすぐ後ろにも同じダメージ）。", WeaponRarity.C,
            WeaponElement.Magic, Mt, L, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.5f, 0.85f, 60f, 95f, 0.3f); Shape(w, 0.6f, 0f); Timing(w, 3.0f, 0.1f, 1.4f, 1.8f);
                Power(w, 30f, 0.55f, 0.2f); Hits(w, 1); w.slashRadius = 0.8f; Targets(w, 1); w.hitKnockback = 1.2f; w.pierceBehind = 2.4f;
                Art(w, placed: new[] { "ch5_magic_lance_beam" });
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData magicSword = k.Weapon("MagicSword", "v2:ch5_magic_sword_idle", "魔法剣", "魔導士兵の剣。斬った敵の次の攻撃（弾の発射）を2秒遅らせる。殴り続ければ撃たせない。", WeaponRarity.C,
            WeaponElement.Magic, Mt, M, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 90f, 130f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.2f, 0.08f, 0.9f, 1.2f);
                Power(w, 18f, 0.4f, 0.1f); Hits(w, 2); w.slashRadius = 0.8f; Targets(w, 2); w.attackDelaySeconds = 2f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData guardianShield = k.Weapon("TauntShield", "v2:ch5_guardian_tower_shield_idle", "守護の大盾", "冒険者・重装の大盾。盾の近くを通る打ち消せる弾を盾へ曲げて受け止める（受け止める量は普通の盾と同じ）。盾で押した敵は短く止まる。", WeaponRarity.R,
            WeaponElement.Physical, Dt, S, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 1.0f, 0.7f, 75f, 105f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.06f, 0.9f, 1.3f);
                Power(w, 16f, 0.35f, 0.1f); Hits(w, 1); w.blockMultiplier = 10f; w.slashRadius = 1.1f; w.hitKnockback = 2.2f; w.tauntPull = true; w.rodPullRadius = 2.0f; w.stunOnHit = 0.5f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData guardianStaff = k.Weapon("GuardianStaff", "v2:ch5_guardian_magic_staff_idle", "守護の魔杖", "冒険者・魔法使いの杖。杖から前へ一直線に光の帯を敷き、帯の上の魔法の弾を消し続ける。帯全体で防ぐ力（一撃×8）を持ち、尽きるか5秒で消える。", WeaponRarity.R,
            WeaponElement.Magic, Rt, L, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.2f, 2.3f, 65f, 45f, 0.3f); Timing(w, 5.0f, 0.15f, 1.0f, 1.5f);
                Power(w, 10f, 0.25f, 0f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 8f; w.laneGuardSeconds = 5f; w.laneGuardLength = 4.5f; w.laneGuardWidth = 0.4f;
                Art(w, placed: new[] { "ch5_guardian_magic_staff_band" });
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
            });
        WeaponData guardianCrystal = k.Weapon("GuardianCrystal", "v2:ch5_guardian_crystal_idle", "守護結晶", "魔法学院の防衛教員の結晶。結晶を撃ち、敵の弾に当たると砕けて小さな結晶の片が周りの弾へ散る。残った防ぐ力を片で分けて消す。", WeaponRarity.C,
            WeaponElement.Magic, Rt, S, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Defense); Orbit(w, 1.1f, 2.0f, 70f, 50f, 0.3f); Timing(w, 4.5f, 0.1f, 1.0f, 1.3f);
                Power(w, 8f, 0.2f, 0f); Shot(w, 10f, 0f, 1, 0.3f); w.blockMultiplier = 4f; w.splitGuardCount = 4;
                Art(w, bullet: "ch5_guardian_crystal_bullet_crystal", bulletScale: 0.8f, split: "ch5_guardian_crystal_bullet_splinter");
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Reflect, 1f, 0f));
            });
        WeaponData bloodBlade = k.Weapon("BloodBlade", "v2:ch5_blood_blade_idle", "血刃", "魔法学院学長の刃。血の武器。全部の属性の弾を払える、癖のない血の刃。払うたびに最大HPの1%を払う。", WeaponRarity.SR,
            WeaponElement.Blood, Dt, S, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Defense); Orbit(w, 1.3f, 0.75f, 85f, 125f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.2f, 0.08f, 0.9f, 1.2f);
                Power(w, 22f, 0.5f, 0.2f); Hits(w, 2); w.slashRadius = 1.0f; Targets(w, 2); w.blockMultiplier = 4f; w.bloodCost = 0.01f;
                Art(w, attack: "ch5_blood_blade_attack");
                Engrave(w, (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 中ボス①：冒険者パーティ（僧侶は武器なし）
        WeaponData adventurerSword = k.Weapon("AdventurerSword", "v2:ch5_adventurer_longsword_idle", "冒険者の長剣", "冒険者・剣士の長剣。動けない敵（気絶・縫い止め・凍えで止まった敵）に威力2倍。重装や他の武器が作った隙を突く。", WeaponRarity.R,
            WeaponElement.Physical, Mt, M, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 95f, 140f, 0.2f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.08f, 1.0f, 1.3f);
                Power(w, 26f, 0.5f, 0.2f); Hits(w, 2); w.slashRadius = 0.9f; Targets(w, 2); w.stoppedTargetBonus = 2f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData knightSword = k.Weapon("GaleSword", "v2:ch5_knight_longsword_idle", "騎士の長剣", "王国騎士の長剣。癖のない2回斬り。他の近接武器が直前に当てた敵に当てると威力+3割（連携）。", WeaponRarity.C,
            WeaponElement.Physical, Mt, M, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.3f, 0.75f, 95f, 140f, 0.2f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.08f, 0.9f, 1.2f);
                Power(w, 20f, 0.45f, 0.15f); Hits(w, 2); w.slashRadius = 0.9f; Targets(w, 2); w.comboBonus = 0.3f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 中ボス②：騎士団長
        WeaponData greatsword = k.Weapon("CommanderLance", "v2:ch5_royal_knight_greatsword_idle", "王国騎士の大剣", "騎士団長の大剣。横一文字に広く薙ぐ（8体）。当てた敵の数だけ次の一振りの威力が+1割（上限+5割）。", WeaponRarity.R,
            WeaponElement.Physical, Mt, L, w =>
            {
                Melee(w, MeleeMotion.Sweep, WeaponType.Attack); Orbit(w, 1.6f, 0.9f, 55f, 90f, 0.35f); Shape(w, 1f, 0f); Timing(w, 3.0f, 0.12f, 1.6f, 2.0f);
                Power(w, 44f, 0.8f, 0.3f); Hits(w, 1); w.slashRadius = 1.4f; Targets(w, 8); w.hitKnockback = 1.5f; w.countPowerPerHit = 0.1f; w.countPowerMax = 0.5f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });

        WeaponData eMagicStaff = k.EnemyCopy(magicStaff), eGrimoire = k.EnemyCopy(grimoire), eCrystalStaff = k.EnemyCopy(crystalStaff), eMagicLance = k.EnemyCopy(magicLance),
            eMagicSword = k.EnemyCopy(magicSword), eGuardianShield = k.EnemyCopy(guardianShield), eGuardianStaff = k.EnemyCopy(guardianStaff),
            eGuardianCrystal = k.EnemyCopy(guardianCrystal), eBloodBlade = k.EnemyCopy(bloodBlade), eAdventurerSword = k.EnemyCopy(adventurerSword),
            eKnightSword = k.EnemyCopy(knightSword), eGreatsword = k.EnemyCopy(greatsword);

        // 前の章の武器（王国の兵）。魔法盾は3章のルーンの盾を名前を変えて使う（P3_RuneShield）
        WeaponData eSword = Load("Assets/Resources/WeaponData/Chapter2/E2_ForestKnightSword.asset");   // 森葉の剣
        WeaponData eSpear = Load("Assets/Resources/WeaponData/Chapter2/E2_TwinGuardSwords.asset");     // 枝葉の槍
        WeaponData eShield = Load("Assets/Resources/WeaponData/Chapter3/E3_IronGreatShield.asset");
        WeaponData eHandAxe = Load("Assets/Resources/WeaponData/Chapter1/E_HandAxe.asset");
        WeaponData eBow = Load("Assets/Resources/WeaponData/Chapter1/E1_HuntingBow.asset");
        WeaponData eMagicShield = Load("Assets/Resources/WeaponData/Chapter3/E3_RuneShield.asset");     // 魔法盾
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
        GameObject studentFire = k.Enemy("学院の学生（炎）", "c5_student_fire", "Profile_C5StudentFire", EnemyClass.C, 55f, 0.5f, 12f, 18, 1f, Kd, eMagicStaff, null);
        GameObject studentIce = k.Enemy("学院の学生（氷）", "c5_student_ice", "Profile_C5StudentIce", EnemyClass.C, 55f, 0.5f, 11f, 18, 1f, Kd, eGrimoire, null);
        GameObject researcher = k.Enemy("学院の研究者", "c5_researcher", "Profile_C5Researcher", EnemyClass.C, 60f, 0.5f, 13f, 20, 1f, Kd, eCrystalStaff, null);
        GameObject seniorStudent = k.Enemy("上級の学生", "c5_senior_student", "Profile_C5SeniorStudent", EnemyClass.C, 65f, 0.5f, 12f, 20, 2f, Kd, eGrimoire, null);
        GameObject academyGuard = k.Enemy("学院の守衛", "c5_academy_guard", "Profile_C5AcademyGuard", EnemyClass.C, 95f, 0.55f, 9f, 20, 5f, Kd, eGuardianCrystal, null, FirstDrop);
        GameObject knight = k.Enemy("騎士", "c5_knight", "Profile_C5Knight", EnemyClass.C, 130f, 0.7f, 13f, 22, 6f, Ch, null, eMagicLance);
        GameObject priest = k.Enemy("僧侶の冒険者", "c5_adventurer_priest", "Profile_C5AdventurerPriest", EnemyClass.C, 80f, 0.55f, 10f, 20, 3f, St, null, null);
        GameObject tank = k.Enemy("重装の冒険者", "c5_adventurer_tank", "Profile_C5AdventurerTank", EnemyClass.C, 150f, 0.5f, 10f, 22, 8f, St, null, eGuardianShield);
        // スキルの敵
        GameObject librarian = k.Enemy("沈黙の司書", "c5_librarian", "Profile_C5Librarian", EnemyClass.C, 60f, 0.5f, 9f, 20, 1f, Kd, null, null);
        GameObject dispeller = k.Enemy("解呪師", "c5_dispeller", "Profile_C5Dispeller", EnemyClass.C, 70f, 0.55f, 9f, 20, 2f, Kd, null, null);
        GameObject frostMage = k.Enemy("氷結の術士", "c5_frost_mage", "Profile_C5FrostMage", EnemyClass.C, 60f, 0.5f, 11f, 20, 1f, Kd, null, null);
        GameObject chantResearcher = k.Enemy("詠唱の研究者", "c5_chant_researcher", "Profile_C5ChantResearcher", EnemyClass.C, 65f, 0.5f, 10f, 22, 1f, Kd, eMagicStaff, null);
        GameObject manaResearcher = k.Enemy("魔力の研究者", "c5_mana_researcher", "Profile_C5ManaResearcher", EnemyClass.C, 65f, 0.5f, 10f, 22, 1f, Kd, eCrystalStaff, null);
        GameObject reflectResearcher = k.Enemy("反射の研究者", "c5_reflect_researcher", "Profile_C5ReflectResearcher", EnemyClass.C, 70f, 0.5f, 9f, 22, 2f, Kd, null, eMagicShield);
        GameObject swordPupil = k.Enemy("剣術の門下生", "c5_sword_pupil", "Profile_C5SwordPupil", EnemyClass.C, 90f, 0.7f, 11f, 20, 3f, St, null, eMagicSword);
        GameObject shootingPupil = k.Enemy("射撃の門下生", "c5_shooting_pupil", "Profile_C5ShootingPupil", EnemyClass.C, 60f, 0.55f, 10f, 20, 1f, Kd, eBow, null);
        GameObject owl = k.Enemy("使い魔の梟", "c5_familiar_owl", "Profile_C5FamiliarOwl", EnemyClass.C, 40f, 0.9f, 7f, 10, 1f, EnemyMovementType.Zigzag, null, null);
        // 中ボス①：冒険者パーティ（剣士を倒せばクリア）
        GameObject pSwordsman = k.Enemy("冒険者の剣士", "c5_party_swordsman", "Profile_C5PartySwordsman", EnemyClass.A, 360f, 0.8f, 15f, 60, 5f, Ch, null, eAdventurerSword, o => Big(o, 0.4f));
        GameObject pMage = k.Enemy("冒険者の魔法使い", "c5_party_mage", "Profile_C5PartyMage", EnemyClass.A, 220f, 0.5f, 16f, 50, 2f, Kd, eGuardianStaff, null, o => { Big(o, 0.38f); Hold(o, spectacles); });
        GameObject pPriest = k.Enemy("冒険者の僧侶", "c5_party_priest", "Profile_C5PartyPriest", EnemyClass.A, 240f, 0.5f, 12f, 50, 3f, Kd, null, null, o => Big(o, 0.38f));
        GameObject pTank = k.Enemy("冒険者の重装", "c5_party_tank", "Profile_C5PartyTank", EnemyClass.A, 420f, 0.45f, 12f, 50, 12f, St, null, eGuardianShield, o => Big(o, 0.42f));
        // 中ボス②：騎士団長
        GameObject commander = k.Enemy("騎士団長", "c5_knight_commander", "Profile_C5KnightCommander", EnemyClass.A, 460f, 0.7f, 17f, 80, 9f, Ch, null, eGreatsword, o => Big(o, 0.42f));
        // ボス：人工精霊の少女（第1段階：星詠みの魔導書、第2段階：緋の大鎌）
        GameObject moonGirl = k.Enemy("人工精霊の少女", "c5_moon_girl", "Profile_C5MoonGirl", EnemyClass.S, 520f, 0.5f, 17f, 120, 4f, Kd, eGrimoire, null, o => { Big(o, 0.44f); Hold(o, crystal); });
        GameObject moonGirl2 = k.Enemy("人工精霊の少女（第2段階）", "c5_moon_girl_broken", "Profile_C5MoonGirl", EnemyClass.S, 480f, 0.7f, 19f, 60, 5f, St, null, eBloodBlade, o => Big(o, 0.44f));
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
