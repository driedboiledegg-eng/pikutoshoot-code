using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章（エルフの森）の武器・敵・アクセサリ・12ステージを、素材から一括で作るメニュー（2026-10-28）
//
// 「Tools/ストーリー/2章を作成（武器・敵・ステージ）」
//   案は docs/CHAPTER2_PLAN.md。値はすべて【仮】（武器4つ・Lv1〜2 で遊んで直す）。
//   武器      ：プレイヤー用 P2_～ と、敵用 E2_～（中身はプレイヤー用と同じ。奪うとプレイヤー用になる）
//   敵        ：エルフ8・中ボス3（浅瀬の弓長・樹の巫女・守り人）・ボス（王子の分身）・動物6。部品の見た目も入れる
//   アクセサリ：鷹羽の矢筒・世界樹の若葉・王家の葉冠（中ボス・ボスが身に付け、倒すと奪える）
//   ステージ  ：C2_Stage01〜12。地面・地上物のセット、決まった配置、Wave、難しさの倍率。大陸 Continent_02_Data に並べる
// 2章のスキルは Chapter2SkillsMenu が作って持たせる（このメニューの最後に呼ぶ）。
// 何度実行してもよい：武器・敵の値は毎回この値に、Wave は、まだ1つも無いステージにだけ作る。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter2SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter2";
    const string AccessoryFolder = "Assets/Resources/AccessoryData";
    const string StoryData = "Assets/Resources/StoryData";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string StageFolder = "Assets/Resources/StageData";
    const string GroundData = "Assets/Resources/GroundData";
    const string ContinentPath = StageFolder + "/Continent_02_Data.asset";
    const string A = "Assets/assets";
    const string MagicTemplate = "Assets/Resources/WeaponData/Prototype_Weapon/M_A_R_AzureGrimoire.asset";
    const float StealChance = 0.2f;

    static readonly Vector2 LongScale = Chapter0SetupMenu.LongWeaponScale;
    static readonly Vector2 SquareScale = new Vector2(0.34f, 0.34f);

    [MenuItem("Tools/ストーリー/2章を作成（武器・敵・ステージ）")]
    static void Create()
    {
        Chapter0SetupMenu.EnsureFolder(WeaponFolder);

        // ━━━ 武器 ━━━
        WeaponData leafBow = Weapon("LeafBow", "leaf_bow", "葉の弓", "エルフの斥候の弓。自分は弱いが、持つだけでほかの武器が強くなる（サブ）。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Draw; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.0f, 2.4f, 100f, 60f, 0.2f); Timing(w, 6.2f, 0.1f, 0.5f, 0.8f); Power(w, 26f, 0.15f, 0.05f);   // サブ（底上げ）
                w.projectileSpeed = 13f; w.projectileSpinSpeed = 0f;
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.25f, 0f), (UniqueEffectType.Penetrate, 1f, 0f),
                    (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.TripleShot, 1f, 0f));
            });
        // ★ 2026-10-28：魔法の近接にした（光をまとった斬撃。物理の守りに受け止められない・魔法の守りに弱い）
        WeaponData slenderSword = Weapon("SlenderSword", "slender_sword", "細身の剣", "エルフの剣士の剣。光をまとい、1体を素早く4回斬る（魔法の近接。強い1体を削る）。", WeaponRarity.C,
            WeaponElement.Magic, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack);
                Orbit(w, 1.4f, 0.65f, 140f, 220f, 0.13f); Shape(w, 1f, 0f); Timing(w, 2.1f, 0.06f, 0.7f, 0.84f);
                Power(w, 17f, 0.20f, 0.05f); Hits(w, 4); w.slashRadius = 0.85f; Targets(w, 1);   // 多段・単体
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.75f, 1.5f), (UniqueEffectType.ExtraSlash, 1f, 0f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f));
            });
        WeaponData leafSpear = Weapon("LeafbladeSpear", "leafblade_spear", "葉刃の槍", "槍衛士の槍。防御を大きく貫き、2体まで突き抜ける（硬い敵向け）。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack);
                Orbit(w, 2.0f, 1.0f, 50f, 85f, 0.4f); Shape(w, 0.85f, 6f); Timing(w, 3.0f, 0.1f, 1.1f, 1.5f);
                Power(w, 19f, 0.45f, 0.5f); Hits(w, 1); w.slashRadius = 0.75f; Targets(w, 2);   // 貫通特化
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.65f, 1.5f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData apprenticeStaff = Weapon("ApprenticeStaff", "apprentice_staff", "見習いの杖", "見習い術士の杖。自分は弱いが、持つだけでほかの武器が強くなる（魔法のサブ）。魔法の弾は物理の盾では消せない。", WeaponRarity.C,
            WeaponElement.Magic, MagicTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Cast; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.0f, 2.2f, 90f, 60f, 0.25f); Timing(w, 5.0f, 0.15f, 0.7f, 1.1f); Power(w, 22f, 0.15f, 0f);   // 魔法のサブ
                w.projectileSpeed = 6f; w.burstCount = 1;
                Engrave(w, (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f),
                    (UniqueEffectType.SlowEnemy, 0.7f, 2f), (UniqueEffectType.Chain, 1f, 0f));
            });
        // ★ 2026-10-28：遠距離の魔法の守りにした（熊手の魔法版。遠くの魔法の弾を打ち消す。弾が無い時は敵を撃つ）
        WeaponData saplingStaff = Weapon("SaplingStaff", "sapling_staff", "若木の杖", "樹の巫女の杖。若木の種を飛ばし、遠くの魔法の弾を打ち消す（遠距離の魔法の守り。物理の弾は通す）。弾が無い時は敵を撃ち、遅くする。", WeaponRarity.R,
            WeaponElement.Magic, MagicTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Cast; w.weaponType = WeaponType.Defense;
                Orbit(w, 1.1f, 2.4f, 85f, 55f, 0.3f); Timing(w, 5.5f, 0.12f, 0.5f, 0.8f); Power(w, 20f, 0.29f, 0.1f);   // 遠距離の魔法の守り（熊手と同じくらい）
                w.blockMultiplier = 2f;
                w.projectileSpeed = 7f; w.burstCount = 1;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.Homing, 3f, 0f),
                    (UniqueEffectType.Explosion, 1.2f, 0f), (UniqueEffectType.BulletSizeUp, 1.4f, 0f));
            });
        WeaponData leafBarrier = Weapon("LeafBarrier", "leaf_barrier", "葉の障壁", "樹の巫女の魔法の守り。向かってくる魔法の弾を打ち消す（物理の弾は通す）。", WeaponRarity.R,
            WeaponElement.Magic, Chapter0SetupMenu.DefenseMeleeTemplate, SquareScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense);
                Orbit(w, 0.9f, 0.7f, 90f, 120f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.6f, 0.05f, 0.5f, 0.8f);
                Power(w, 14f, 0.5f, 0f); w.slashCount = 1; w.blockMultiplier = 5f; w.slashRadius = 0.8f;
                Engrave(w, (UniqueEffectType.Reflect, 1f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 2f),
                    (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
            });
        WeaponData grimoire = Weapon("EmeraldGrimoire", "emerald_grimoire", "翠の魔導書", "魔導士の魔導書。追いかける小さな光の球を5つ放つ（弾幕）。", WeaponRarity.R,
            WeaponElement.Magic, MagicTemplate, SquareScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Cast; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.1f, 2.4f, 80f, 50f, 0.35f); Timing(w, 5.5f, 0.2f, 1.0f, 1.6f); Power(w, 20f, 0.12f, 0f);
                w.projectileSpeed = 6f; w.burstCount = 5; w.burstInterval = 0.12f;   // 追尾の弾幕
                Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.SlowEnemy, 0.65f, 2f),
                    (UniqueEffectType.Chain, 2f, 0f), (UniqueEffectType.BulletSizeUp, 1.4f, 0f));
            });
        WeaponData longbow = Weapon("Longbow", "longbow", "長弓", "浅瀬の弓長の長弓。直線上の敵をつらぬく一矢。会心が出やすい（狙撃）。", WeaponRarity.R,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Draw; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.3f, 2.8f, 55f, 35f, 0.5f); Timing(w, 7.0f, 0.15f, 1.3f, 1.9f); Power(w, 30f, 0.7f, 0.3f);   // 狙撃
                w.projectileSpeed = 15f; w.projectileSpinSpeed = 0f;
                Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f),
                    (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.TripleShot, 1f, 0f));
            });
        WeaponData greatsword = Weapon("WardenGreatsword", "warden_greatsword", "守り人の大剣", "樹皮と青銅の大剣。遅いが、広い範囲を重く叩きつける（5体まで）。", WeaponRarity.R,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Smash, WeaponType.Attack);
                Orbit(w, 1.7f, 0.85f, 55f, 95f, 0.4f); Shape(w, 0.85f, 10f); Timing(w, 2.5f, 0.12f, 1.6f, 2.08f);
                Power(w, 36f, 0.75f, 0.3f); Hits(w, 1); w.slashRadius = 1.3f; Targets(w, 5);   // 一撃高火力・範囲
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f),
                    (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData rapier = Weapon("RoyalRapier", "royal_rapier", "王家の細剣", "エルフの王家の細剣。速い3連斬り。会心が出やすく、会心の一撃がとても重い（会心特化）。", WeaponRarity.SR,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack);
                Orbit(w, 1.5f, 0.7f, 150f, 240f, 0.12f); Shape(w, 1f, 0f); Timing(w, 2.3f, 0.06f, 0.7f, 0.9f);
                Power(w, 22f, 0.26f, 0.15f); Hits(w, 3); w.slashRadius = 1.0f; Targets(w, 3);   // 会心特化
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f),
                    (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        WeaponData worldtreeBow = Weapon("WorldTreeBow", "worldtree_bow", "世界樹の弓", "世界樹の枝から育った弓。光の矢を放つ。", WeaponRarity.SR,
            WeaponElement.Magic, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Draw; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.1f, 2.6f, 95f, 55f, 0.25f); Timing(w, 7.0f, 0.1f, 0.5f, 0.8f); Power(w, 26f, 0.36f, 0.1f);
                w.projectileSpeed = 14f; w.projectileSpinSpeed = 0f;
                Engrave(w, (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.Penetrate, 1f, 0f),
                    (UniqueEffectType.Chain, 2f, 0f), (UniqueEffectType.TripleShot, 1f, 0f));
            });

        // ★ 2026-10-28：役割分けの会心・Lv1 からの刻印（docs/ROLE_PLAN.md）
        WeaponPersonalityMenu.Crit(rapier, 0.3f, 2.5f);
        WeaponPersonalityMenu.Crit(longbow, 0.25f, 2.0f);
        WeaponPersonalityMenu.FromLv1(longbow, UniqueEffectType.Penetrate, 1f, 0f);
        WeaponPersonalityMenu.FromLv1(saplingStaff, UniqueEffectType.SlowEnemy, 0.6f, 2f);
        foreach (WeaponData w in new[] { rapier, longbow, saplingStaff }) EditorUtility.SetDirty(w);

        WeaponData eLeafBow = EnemyCopy(leafBow), eSword = EnemyCopy(slenderSword), eSpear = EnemyCopy(leafSpear),
            eApprentice = EnemyCopy(apprenticeStaff), eSapling = EnemyCopy(saplingStaff), eBarrier = EnemyCopy(leafBarrier),
            eGrimoire = EnemyCopy(grimoire), eLongbow = EnemyCopy(longbow), eGreatsword = EnemyCopy(greatsword),
            eRapier = EnemyCopy(rapier), eWtBow = EnemyCopy(worldtreeBow);

        // ━━━ アクセサリ（中ボス・ボスが身に付ける）━━━
        AccessoryData quiver = Accessory("HawkQuiver_Data", "hawk_quiver", "鷹羽の矢筒", "浅瀬の弓長の矢筒。遠距離の武器だけ、攻撃の速さが上がる【仮】", 1,
            AccessoryEffectType.RangedAttackSpeedUp, new[] { 0.05f, 0.02f, 0.02f, 0.02f, 0.04f });
        AccessoryData leaf = Accessory("SaplingLeaf_Data", "sapling_leaf", "世界樹の若葉", "樹の巫女の若葉。MPの回復が速くなる【仮】", 1,
            AccessoryEffectType.MPRecoveryUp, new[] { 0.5f, 0.2f, 0.2f, 0.2f, 0.4f });
        AccessoryData crown = Accessory("LeafCrown_Data", "leaf_crown", "王家の葉冠", "王子の分身の葉冠。スキルのクールタイムが短くなる【仮】", 2,
            AccessoryEffectType.CooldownDown, new[] { 0.05f, 0.02f, 0.02f, 0.02f, 0.04f });

        // ━━━ 敵：エルフ（脅威C）━━━
        //   2026-10-28：雑魚は「武器の敵」か「スキルの敵」のどちらか。癒し手・魔術師・鷹匠はスキルだけ（武器なし）
        GameObject scout = Elf("エルフの斥候", "elf_scout", "Profile_ElfScout", EnemyClass.C, 40f, 0.7f, 8f, 12, EnemyMovementType.KeepDistance, eLeafBow, null);
        GameObject swordsman = Elf("エルフの剣士", "elf_swordsman", "Profile_ElfSwordsman", EnemyClass.C, 50f, 0.85f, 9f, 12, EnemyMovementType.Zigzag, null, eSword);
        GameObject spearguard = Elf("エルフの槍衛士", "elf_spearguard", "Profile_ElfSpearguard", EnemyClass.C, 70f, 0.6f, 10f, 14, EnemyMovementType.Charge, null, eSpear,
            obj => obj.GetComponent<EnemyController>().defensePower = 5f);
        GameObject healer = Elf("エルフの癒し手", "elf_healer", "Profile_ElfHealer", EnemyClass.C, 45f, 0.55f, 6f, 12, EnemyMovementType.KeepDistance, null, null);
        // ★ 2026-10-28：初めて倒した時は、見習いの杖（魔法の遠距離）を必ず奪える（属性のチュートリアル。1ステージに1体）
        GameObject apprentice = Elf("エルフの見習い術士", "elf_apprentice", "Profile_ElfApprentice", EnemyClass.C, 32f, 0.7f, 6f, 10, EnemyMovementType.KeepDistance, eApprentice, null,
            obj => obj.GetComponent<EnemyController>().guaranteedFirstWeapon = true);
        // ★ 2026-10-28：属性のチュートリアル（2ステージ）
        //   盾持ち：粗末な盾（物理）だけ。物理の弾は防ぐが、魔法の弾はすり抜ける（「魔法は防げない！」）
        //   障壁番：葉の障壁（魔法の盾）だけ。初めて倒した時は、葉の障壁を必ず奪える
        WeaponData eCrudeShield = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/Resources/WeaponData/Chapter0/E_CrudeShield.asset");
        GameObject shieldBearer = Elf("エルフの盾持ち", "elf_swordsman", "Profile_ElfShieldBearer", EnemyClass.C, 60f, 0.7f, 8f, 12, EnemyMovementType.Straight, null, eCrudeShield);
        GameObject barrierKeeper = Elf("エルフの障壁番", "elf_healer", "Profile_ElfBarrierKeeper", EnemyClass.C, 55f, 0.65f, 7f, 14, EnemyMovementType.Straight, null, eBarrier,
            obj => obj.GetComponent<EnemyController>().guaranteedFirstWeapon = true);
        GameObject mage = Elf("エルフの魔術師", "elf_mage", "Profile_ElfMage", EnemyClass.C, 45f, 0.6f, 8f, 14, EnemyMovementType.KeepDistance, null, null);
        GameObject sorcerer = Elf("エルフの魔導士", "elf_sorcerer", "Profile_ElfSorcerer", EnemyClass.C, 60f, 0.55f, 10f, 18, EnemyMovementType.KeepDistance, eGrimoire, null);
        GameObject falconer = Elf("エルフの鷹匠", "elf_falconer", "Profile_ElfFalconer", EnemyClass.C, 45f, 0.6f, 7f, 14, EnemyMovementType.KeepDistance, null, null);

        // ━━━ 中ボス・ボス ━━━
        // ★ 2026-10-28：強すぎたので攻撃 14→10（取り巻きの斥候も 2→1 に減らした）
        GameObject bowCaptain = Elf("浅瀬の弓長", "elf_bow_captain", "Profile_ElfBowCaptain", EnemyClass.B, 300f, 0.5f, 10f, 50, EnemyMovementType.KeepDistance, eLongbow, null,
            obj => { Big(obj, 0.36f); Hold(obj, quiver); });
        GameObject maiden = Elf("樹の巫女", "elf_shrine_maiden", "Profile_ElfShrineMaiden", EnemyClass.B, 220f, 0.5f, 10f, 40, EnemyMovementType.KeepDistance, eSapling, eBarrier,   // 葉の障壁は癒し手から移した（2026-10-28）
            obj => { Big(obj, 0.34f); Hold(obj, leaf); });
        GameObject warden = Elf("守り人", "elf_warden", "Profile_ElfWarden", EnemyClass.B, 360f, 0.45f, 14f, 50, EnemyMovementType.Straight, null, eGreatsword,
            obj => { Big(obj, 0.4f); obj.GetComponent<EnemyController>().defensePower = 8f; });
        // ★ 2026-10-28：本体は1体。分身のスキルで、弓の分身（体力が少ない）と剣の分身（攻撃が弱い）を呼んで戦う。
        //   本体も時々近づいて細剣で斬りに来る（以前は距離を取ったままで弓しか使わなかった）
        GameObject prince = Elf("エルフの王子の分身", "elf_prince_clone", "Profile_ElfPrinceClone", EnemyClass.A, 520f, 0.55f, 14f, 120, EnemyMovementType.KeepDistance, eWtBow, eRapier,
            obj => { Big(obj, 0.42f); Hold(obj, crown);
                     EnemyController ec = obj.GetComponent<EnemyController>(); ec.meleeRushInterval = 6f; ec.meleeRushDuration = 3f; });
        // 本体が呼ぶ分身（スキル「分身」で呼ぶ。ステージには直接出さない。同じ物語のデータを使う）
        Elf(PrinceBowImage, "elf_prince_clone", "Profile_ElfPrinceClone", EnemyClass.A, 70f, 0.6f, 12f, 0, EnemyMovementType.KeepDistance, eWtBow, null,
            obj => { Big(obj, 0.42f); obj.GetComponent<EnemyController>().keepDistanceRange = 4.5f; });
        Elf(PrinceSwordImage, "elf_prince_clone", "Profile_ElfPrinceClone", EnemyClass.A, 160f, 0.8f, 6f, 0, EnemyMovementType.Straight, null, eRapier,
            obj => Big(obj, 0.42f));
        SetPortrait("Profile_ElfPrinceClone", $"{A}/story/portraits/elf_prince_clone_portrait.png");

        // ━━━ 動物 ━━━
        GameObject songbird = Animal("小鳥", "songbird", "Profile_Songbird", EnemyClass.C, 16f, 1.25f, 4f, 4, EnemyMovementType.Zigzag, 0f);
        GameObject squirrel = Animal("リス", "squirrel", "Profile_Squirrel", EnemyClass.C, 18f, 1.2f, 4f, 5, EnemyMovementType.Zigzag, 0f);
        GameObject frog = Animal("蛙", "frog", "Profile_Frog", EnemyClass.C, 28f, 0.8f, 6f, 6, EnemyMovementType.Charge, 0f);
        GameObject deer = Animal("鹿", "deer", "Profile_Deer", EnemyClass.C, 55f, 0.9f, 9f, 9, EnemyMovementType.Charge, 0f);
        GameObject hawk = Animal("鷹", "hawk", "Profile_Hawk", EnemyClass.B, 60f, 1.15f, 10f, 12, EnemyMovementType.Charge, 0f);
        GameObject stag = Animal("大鹿", "great_stag", "Profile_GreatStag", EnemyClass.B, 220f, 0.55f, 17f, 30, EnemyMovementType.Straight, 0.45f);

        // ━━━ ステージ ━━━
        BuildStages(new Dictionary<string, GameObject>
        {
            ["scout"] = scout, ["sword"] = swordsman, ["spear"] = spearguard, ["healer"] = healer,
            ["apprentice"] = apprentice, ["mage"] = mage, ["sorcerer"] = sorcerer, ["falconer"] = falconer,
            ["shield"] = shieldBearer, ["barrier"] = barrierKeeper,
            ["captain"] = bowCaptain, ["maiden"] = maiden, ["warden"] = warden, ["prince"] = prince,
            ["bird"] = songbird, ["squirrel"] = squirrel, ["frog"] = frog, ["deer"] = deer, ["hawk"] = hawk, ["stag"] = stag,
            ["people"] = Load("名もなき民"),
        });

        // ━━━ 2章のスキルを作って持たせる ━━━
        Chapter2SkillsMenu.Build();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("2章を作成しました（武器：" + WeaponFolder + "、敵：" + EnemyFolder + "、ステージ：C2_Stage01〜12）");
    }

    // ━━━ 武器 ━━━
    static WeaponData Weapon(string id, string sprite, string name, string description, WeaponRarity rarity,
        WeaponElement element, string template, Vector2 scale, System.Action<WeaponData> setup)
    {
        WeaponData w = Chapter0SetupMenu.CreateWeapon($"P2_{id}", template, $"{A}/weapons/c2_{sprite}_00.png", scale,
            name, description, 10f, _ => { }, WeaponFolder);
        if (w == null) return null;
        w.weaponName = name;
        w.description = description;
        w.rarity = rarity;
        w.element = element;
        w.stealResult = null;
        w.shopPrice = 0;
        setup(w);
        EditorUtility.SetDirty(w);
        return w;
    }

    // 敵用：プレイヤー用と同じ中身。名前・奪える物・奪える確率だけ敵用
    static WeaponData EnemyCopy(WeaponData player)
    {
        if (player == null) return null;
        string file = player.name.Replace("P2_", "E2_");
        string path = $"{WeaponFolder}/{file}.asset";
        WeaponData e = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (e == null)
        {
            e = Object.Instantiate(player);
            AssetDatabase.CreateAsset(e, path);
        }
        EditorUtility.CopySerialized(player, e);
        e.name = file;
        e.weaponName = player.weaponName + "（敵）";
        e.stealResult = player;
        e.stealChance = StealChance;
        EditorUtility.SetDirty(e);
        return e;
    }

    static void Melee(WeaponData w, MeleeMotion motion, WeaponType type)
    {
        w.moveType = WeaponMoveType.Melee;
        w.meleeMotion = motion;
        w.weaponType = type;
        w.projectilePrefab = null;
        w.projectileSpinSpeed = 0f;
    }

    static void Orbit(WeaponData w, float radius, float holdRadius, float speed, float holdSpeed, float changeTime)
    {
        w.defaultRadius = radius; w.altRadius = holdRadius;
        w.orbitSpeed = speed; w.orbitSpeedAtMax = holdSpeed; w.radiusChangeTime = changeTime;
    }

    static void Shape(WeaponData w, float ellipseRatio, float precession)
    {
        w.orbitShape = ellipseRatio >= 0.999f && precession == 0f ? OrbitShape.Circle : OrbitShape.Ellipse;
        w.orbitEllipseRatio = ellipseRatio;
        w.orbitPrecessionSpeed = precession;
    }

    static void Timing(WeaponData w, float range, float firing, float postFire, float charging)
    {
        w.attackRange = range; w.firingDuration = firing; w.postFireDuration = postFire; w.chargingDuration = charging;
    }

    // 1章と同じ上がり方：基礎攻撃力はレベルごとに4割、攻撃参照率は1割
    static void Power(WeaponData w, float basePower, float referenceRate, float defenseBreak)
    {
        if (w.levelData == null) return;
        for (int i = 0; i < w.levelData.Length; i++)
        {
            WeaponLevelData lv = w.levelData[i];
            if (lv == null) continue;
            lv.attackPower = Mathf.Round(basePower * (1f + 0.4f * i));
            lv.attackReferenceRate = Mathf.Round(referenceRate * (1f + 0.1f * i) * 100f) / 100f;
            lv.defenseBreakRate = defenseBreak;
        }
    }

    static void Hits(WeaponData w, int count) => w.slashCount = count;
    static void Targets(WeaponData w, int count) => WeaponPersonalityMenu.Targets(w, count);

    // 刻印：Lv2〜Lv5 に1つずつ（1章と同じ）
    static void Engrave(WeaponData w, params (UniqueEffectType, float, float)[] perLevel)
        => WeaponPersonalityMenu.Engrave(w, perLevel);

    // ━━━ アクセサリ ━━━
    static AccessoryData Accessory(string file, string sprite, string name, string description, int rarity,
        AccessoryEffectType type, float[] perLevel)
    {
        string path = $"{AccessoryFolder}/{file}.asset";
        AccessoryData a = AssetDatabase.LoadAssetAtPath<AccessoryData>(path);
        bool isNew = a == null;
        if (isNew) a = ScriptableObject.CreateInstance<AccessoryData>();
        a.accessoryName = name;
        a.description = description;
        a.rarity = rarity;
        a.shopPrice = 0;
        a.iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/accessories/{sprite}.png");
        a.levelData = new AccessoryLevelData[5];
        for (int i = 0; i < 5; i++)
            a.levelData[i] = new AccessoryLevelData
            {
                unlockedEffects = new List<AccessoryUniqueEffect> { new AccessoryUniqueEffect { effectType = type, effectValue = perLevel[i] } },
            };
        if (isNew) AssetDatabase.CreateAsset(a, path);
        EditorUtility.SetDirty(a);
        return a;
    }

    // ━━━ 敵 ━━━
    public const string PrinceBowImage = "王子の分身・弓";
    public const string PrinceSwordImage = "王子の分身・剣";

    static GameObject Elf(string name, string art, string profile, EnemyClass cls, float hp, float speed, float power, int gold,
        EnemyMovementType movement, WeaponData ranged, WeaponData melee, System.Action<GameObject> extra = null)
    {
        string profilePath = EnsureProfile(profile, name, cls);
        Chapter0SetupMenu.CreateEnemy(name, $"{A}/enemies/{art}/{art}_00.png", null, profilePath,
            hp, speed, power, gold, movement, ranged, melee, extra);
        Refresh(name, hp, speed, power, gold, movement, ranged, melee, extra);
        EnemyPartsMenu.Apply(art, name);
        return Load(name);
    }

    static GameObject Animal(string name, string art, string profile, EnemyClass cls, float hp, float speed, float power, int gold,
        EnemyMovementType movement, float radius)
    {
        System.Action<GameObject> extra = radius > 0f ? obj => Big(obj, radius) : (System.Action<GameObject>)null;
        Chapter0SetupMenu.CreateEnemy(name, $"{A}/enemies/{art}/{art}_00.png", null, EnsureProfile(profile, name, cls),
            hp, speed, power, gold, movement, null, null, extra);
        Refresh(name, hp, speed, power, gold, movement, null, null, extra);
        EnemyPartsMenu.Apply(art, name);
        return Load(name);
    }

    // 既にある敵も、値と武器・持ち物はこの値に入れ直す（CreateEnemy は既にある時は見た目しか変えないため）
    static void Refresh(string name, float hp, float speed, float power, int gold, EnemyMovementType movement,
        WeaponData ranged, WeaponData melee, System.Action<GameObject> extra)
    {
        string path = $"{EnemyFolder}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemyController ec = root.GetComponent<EnemyController>();
        if (ec != null)
        {
            ec.maxHP = hp; ec.moveSpeed = speed; ec.basePower = power; ec.goldDrop = gold; ec.movementType = movement;
        }
        // ★ 2026-10-28：武器はここの設定に合わせる（null なら外す。近接が無ければ付ける。遠距離は後から付けられないので外すだけ）
        EnemyWeapon rw = root.GetComponent<EnemyWeapon>();
        if (rw != null && ranged != null) rw.weaponData = ranged;
        else if (rw != null) Object.DestroyImmediate(rw);
        else if (ranged != null) Debug.LogWarning($"2章：{name} に遠距離の武器を付けられません（Prefab を消して作り直す）");
        EnemyMeleeWeapon mw = root.GetComponent<EnemyMeleeWeapon>();
        if (melee == null) { if (mw != null) Object.DestroyImmediate(mw); }
        else
        {
            if (mw == null) { mw = root.AddComponent<EnemyMeleeWeapon>(); mw.weaponOffset = new Vector2(0.5f, 0f); }
            mw.weaponData = melee;
        }
        extra?.Invoke(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static void Big(GameObject obj, float radius)
    {
        CircleCollider2D col = obj.GetComponent<CircleCollider2D>();
        if (col != null) col.radius = radius;
    }

    static void Hold(GameObject obj, AccessoryData accessory)
    {
        EnemyController ec = obj.GetComponent<EnemyController>();
        if (ec != null) ec.heldAccessory = accessory;
    }

    // 物語のデータ。無ければ農民のものを写して作る（2章から開くメモ）
    static string EnsureProfile(string file, string jobName, EnemyClass cls)
    {
        string path = $"{StoryData}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<EnemyProfile>(path) == null)
        {
            if (!AssetDatabase.CopyAsset($"{StoryData}/Profile_Farmer.asset", path)) return path;
            EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
            p.jobName = jobName;
            p.memos = new List<EnemyMemo> { new EnemyMemo { fromChapter = 2, text = "【仮】エルフの森に棲む者" } };
            EditorUtility.SetDirty(p);
        }
        EnemyProfile profile = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
        if (profile != null && profile.enemyClass != cls)
        {
            profile.enemyClass = cls;
            EditorUtility.SetDirty(profile);
        }
        return path;
    }

    static void SetPortrait(string profileFile, string spritePath)
    {
        EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>($"{StoryData}/{profileFile}.asset");
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (p == null || s == null) return;
        p.portrait = s;
        EditorUtility.SetDirty(p);
    }

    static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");

    // ━━━ ステージ ━━━
    static void BuildStages(Dictionary<string, GameObject> e)
    {
        ContinentData continent = AssetDatabase.LoadAssetAtPath<ContinentData>(ContinentPath);
        if (continent == null) { Debug.LogError($"2章の大陸データが見つかりません：{ContinentPath}"); return; }

        GroundLayerSet gMeadow = Layers("Meadow", 1201, "ground_meadow");
        GroundLayerSet gRiver = Layers("River", 1202, "ground_river");
        GroundLayerSet gMoss = Layers("MossForest", 1203, "ground_mossforest");
        GroundLayerSet gTreetop = Layers("Treetop", 1204, "ground_treetop");
        GroundLayerSet gWorldTree = Layers("WorldTree", 1205, "ground_worldtree");

        string meadow = $"{A}/objects_meadow", river = $"{A}/objects_river", moss = $"{A}/objects_mossforest",
               treetop = $"{A}/objects_treetop", world = $"{A}/objects_worldtree";
        GroundObjectSet oMeadow = Objects("Meadow", 2201, 0.18f, new[] { meadow },
            "c2_meadow_tree", "c2_meadow_flower_bush", "c2_meadow_boulder", "c2_meadow_rock", "c2_meadow_standing_stone", "c2_meadow_tall_grass");
        GroundObjectSet oRiver = Objects("River", 2202, 0.16f, new[] { river, meadow },
            "c2_river_driftwood", "c2_river_stone_stack", "c2_river_reeds", "c2_river_boat", "c2_meadow_rock", "c2_meadow_tall_grass");
        GroundObjectSet oMoss = Objects("MossForest", 2203, 0.3f, new[] { moss },
            "c2_mossforest_tree", "c2_mossforest_fallen_log", "c2_mossforest_giant_mushroom", "c2_mossforest_fern",
            "c2_mossforest_hollow_stump", "c2_mossforest_glow_flowers", "c2_mossforest_vine_rock");
        GroundObjectSet oTreetop = Objects("Treetop", 2204, 0.2f, new[] { treetop, moss },
            "c2_treetop_treehouse", "c2_treetop_lantern", "c2_treetop_banner", "c2_treetop_barrels", "c2_mossforest_fern", "c2_mossforest_tree");
        GroundObjectSet oGlow = Objects("GlowMoss", 2205, 0.26f, new[] { world, moss },
            "c2_worldtree_moss_rock", "c2_worldtree_seed_pod", "c2_worldtree_golden_flowers", "c2_worldtree_pool",
            "c2_mossforest_tree", "c2_mossforest_giant_mushroom", "c2_mossforest_glow_flowers");
        GroundObjectSet oRoots = Objects("WorldTreeRoots", 2206, 0.22f, new[] { world },
            "c2_worldtree_arch_root", "c2_worldtree_moss_rock", "c2_worldtree_seed_pod", "c2_worldtree_golden_flowers", "c2_worldtree_pool");
        Tune(oMoss, "c2_mossforest_tree", 3f, 1.6f, 0.25f);
        Tune(oGlow, "c2_mossforest_tree", 2f, 1.6f, 0.25f);
        Tune(oMeadow, "c2_meadow_tree", 1.5f, 1.6f, 0.2f);
        Tune(oTreetop, "c2_treetop_treehouse", 1.2f, 2.2f, 0.3f);
        Tune(oRoots, "c2_worldtree_arch_root", 1.5f, 2.0f, 0.2f);

        GameObject P(string key) => e.TryGetValue(key, out GameObject g) ? g : null;
        var people = P("people");

        List<StageData> stages = new List<StageData>
        {
            Stage(1, "森の外の草原", "エルフの森の手前に広がる草原。遠くから矢が飛んでくる。", "ch2_meadow", gMeadow, oMeadow, new Vector2(0.20f, 0.38f), 2.6f, 1.6f, st =>
            {
                Wave(st, "草原", 2.4f, 0.45f, (P("bird"), 4), (people, 2));
                Wave(st, "見張り", 2.3f, 0.5f, (P("bird"), 3), (P("scout"), 2));
                // ★ 2026-10-28：見習い術士を1体（初めて倒すと見習いの杖を必ず奪える）
                Wave(st, "石碑のそば", 2.2f, 0.5f, (people, 2), (P("scout"), 2), (P("apprentice"), 1));
            }, st => Piece(st, $"{meadow}/c2_meadow_standing_stone_00.png", 1.8f, 3.0f)),
            Stage(2, "花の丘", "花の咲く丘。盾を持ったエルフが道をふさぐ。", "ch2_flower_hill", gMeadow, oMeadow, new Vector2(0.38f, 0.30f), 2.7f, 1.63f, st =>
            {
                Wave(st, "花畑", 2.4f, 0.45f, (P("squirrel"), 4), (P("bird"), 2));
                // ★ 2026-10-28：盾持ち（物理の盾。魔法はすり抜ける）と、障壁番（魔法の盾。初めて倒すと葉の障壁）
                Wave(st, "盾の列", 2.3f, 0.5f, (P("shield"), 2), (P("sword"), 1), (P("scout"), 1));
                Wave(st, "障壁の番", 2.2f, 0.5f, (P("barrier"), 1), (P("shield"), 1), (P("sword"), 1), (P("squirrel"), 3));
            }, st => Piece(st, $"{meadow}/c2_meadow_signpost_00.png", -1.8f, 2.6f)),
            Stage(3, "河原", "石の多い河原。初めて魔法の弾を撃つエルフが現れる。", "ch2_riverbank", gRiver, oRiver, new Vector2(0.60f, 0.34f), 2.8f, 1.66f, st =>
            {
                Wave(st, "川べり", 2.4f, 0.45f, (P("frog"), 4), (P("bird"), 2));
                Wave(st, "見習い", 2.3f, 0.5f, (P("apprentice"), 2), (P("frog"), 3), (P("spear"), 1));
                Wave(st, "浅瀬の手前", 2.2f, 0.5f, (P("apprentice"), 2), (P("spear"), 2), (P("scout"), 1));
            }),
            Stage(4, "浅瀬の渡し", "杭の並ぶ浅瀬。弓隊の長が渡しを守っている。", "ch2_ford", gRiver, oRiver, new Vector2(0.53f, 0.43f), 3.0f, 1.75f, st =>
            {
                Wave(st, "渡しの前", 2.4f, 0.45f, (P("frog"), 3), (P("scout"), 2));
                Wave(st, "見張りの台", 2.3f, 0.5f, (P("spear"), 2), (P("scout"), 2), (P("apprentice"), 1));
                Wave(st, "浅瀬の弓長", 2f, 0.4f, (P("captain"), 1), (P("scout"), 1));
            }, st =>
            {
                Piece(st, $"{river}/c2_river_post_00.png", -1.6f, 4.5f);
                Piece(st, $"{river}/c2_river_post_00.png", 0.2f, 5.2f);
                Piece(st, $"{river}/c2_river_post_00.png", 1.8f, 4.7f);
                Piece(st, $"{river}/c2_river_watch_post_00.png", 2.6f, 9.5f);
            }),
            Stage(5, "苔の森の入口", "苔に覆われた森の入口。傷を癒やすエルフがいる。", "ch2_moss_forest_gate", gMoss, oMoss, new Vector2(0.63f, 0.48f), 3.1f, 1.8f, st =>
            {
                Wave(st, "木漏れ日", 2.4f, 0.45f, (P("squirrel"), 4), (P("deer"), 1));
                Wave(st, "癒し手", 2.3f, 0.5f, (P("healer"), 1), (P("sword"), 2), (P("apprentice"), 1));
                Wave(st, "苔の門", 2.2f, 0.5f, (P("healer"), 1), (P("sword"), 2), (P("spear"), 1), (P("squirrel"), 2));
            }),
            Stage(6, "森の小道", "蔦の垂れた細い道。強い魔法を使うエルフが待つ。", "ch2_forest_path", gMoss, oMoss, new Vector2(0.66f, 0.58f), 3.2f, 1.83f, st =>
            {
                Wave(st, "蔦の下", 2.4f, 0.45f, (P("squirrel"), 3), (P("hawk"), 1));
                Wave(st, "魔術師", 2.3f, 0.5f, (P("mage"), 1), (P("apprentice"), 2), (P("sword"), 1));
                Wave(st, "青い花の道", 2.2f, 0.5f, (P("mage"), 2), (P("healer"), 1), (P("spear"), 1));
            }),
            Stage(7, "樹上の見張り台", "高い木の上の見張り台。鷹が空から襲ってくる。", "ch2_lookout", gTreetop, oTreetop, new Vector2(0.78f, 0.61f), 3.4f, 1.9f, st =>
            {
                Wave(st, "見張り台", 2.4f, 0.45f, (P("hawk"), 2), (P("bird"), 3));
                Wave(st, "鷹匠", 2.3f, 0.5f, (P("falconer"), 1), (P("hawk"), 1), (P("scout"), 2));
                Wave(st, "見張りの交代", 2.2f, 0.5f, (P("sword"), 2), (P("spear"), 1), (P("mage"), 1), (P("falconer"), 1));
            }, st => Piece(st, $"{treetop}/c2_treetop_lookout_00.png", -2.4f, 6.5f)),
            Stage(8, "樹上の里", "枝の上の里。樹の巫女と守り人が待っている。", "ch2_treetop_village", gTreetop, oTreetop, new Vector2(0.55f, 0.71f), 3.5f, 1.95f, st =>
            {
                Wave(st, "吊り橋", 2.4f, 0.45f, (P("healer"), 1), (P("sword"), 2), (P("bird"), 2));
                Wave(st, "里の衆", 2.2f, 0.5f, (P("apprentice"), 2), (P("spear"), 1), (P("scout"), 1));
                Wave(st, "樹の巫女と守り人", 2f, 0.4f, (P("maiden"), 1), (P("warden"), 1), (P("sword"), 2));
            }, st =>
            {
                Piece(st, $"{treetop}/c2_treetop_shrine_00.png", 0f, 9.0f);
                Piece(st, $"{treetop}/c2_treetop_treehouse_00.png", -3.8f, 4.5f);
                Piece(st, $"{treetop}/c2_treetop_rope_bridge_00.png", 3.0f, 6.5f);
            }),
            Stage(9, "巨木の回廊", "柱のような巨木が並ぶ。魔導士の光の球が追ってくる。", "ch2_giant_tree_corridor", gMoss, oMoss, new Vector2(0.62f, 0.80f), 3.6f, 2.0f, st =>
            {
                Wave(st, "根のアーチ", 2.4f, 0.45f, (P("deer"), 2), (P("squirrel"), 3), (people, 2));
                Wave(st, "魔導士", 2.3f, 0.5f, (P("sorcerer"), 1), (P("healer"), 1), (P("sword"), 2));
                Wave(st, "回廊の奥", 2.2f, 0.5f, (P("sorcerer"), 1), (P("mage"), 1), (P("spear"), 2));
            }),
            Stage(10, "光る苔の森", "青く光る苔の森。森の主の大鹿が棲む。", "ch2_glowing_moss", gWorldTree, oGlow, new Vector2(0.90f, 0.79f), 3.7f, 2.03f, st =>
            {
                Wave(st, "光る苔", 2.4f, 0.45f, (P("deer"), 2), (P("hawk"), 2));
                Wave(st, "大鹿", 2.3f, 0.5f, (P("stag"), 1), (P("deer"), 2), (P("mage"), 1));
                Wave(st, "森の主", 2.2f, 0.5f, (P("stag"), 1), (P("sorcerer"), 1), (P("hawk"), 2));
            }),
            Stage(11, "世界樹の根", "大地を覆う世界樹の根。エルフが総出で守っている。", "ch2_world_tree_roots", gWorldTree, oRoots, new Vector2(0.80f, 0.80f), 3.9f, 2.1f, st =>
            {
                Wave(st, "根の丘", 2.3f, 0.45f, (P("scout"), 2), (P("sword"), 2), (P("stag"), 1));
                Wave(st, "金の脈", 2.2f, 0.5f, (P("spear"), 2), (P("sorcerer"), 1), (P("healer"), 1), (P("hawk"), 2));
                Wave(st, "総出", 2.1f, 0.5f, (P("sword"), 2), (P("mage"), 1), (P("sorcerer"), 1), (P("healer"), 1), (P("spear"), 2));
            }),
            Stage(12, "世界樹", "世界樹の上。王子の姿をした分身が待っている。", "ch2_world_tree_crown", gWorldTree, oRoots, new Vector2(0.78f, 0.90f), 4.0f, 1.9f, st =>
            {
                Wave(st, "枝の上", 2.4f, 0.45f, (P("bird"), 4), (P("hawk"), 2));
                Wave(st, "金の葉", 2.2f, 0.5f, (P("hawk"), 2), (P("sword"), 2), (P("healer"), 1));
                // ★ 2026-10-28：本体は1体（分身のスキルで弓・剣の分身を呼ぶ）。弱いエルフ（斥候・剣士・見習い術士）の増援も出続ける
                WaveData boss = Wave(st, "王子の分身", 2.5f, 0.4f, (P("prince"), 1), (P("bird"), 2));
                Reinforce(boss, 9f, 2, 8f, P("scout"), P("sword"), P("apprentice"));
            }, st =>
            {
                Piece(st, $"{world}/c2_worldtree_shrine_00.png", 0f, 10.0f);
                Piece(st, $"{world}/c2_worldtree_trunk_00.png", -4.5f, 12.0f);
                Piece(st, $"{world}/c2_worldtree_golden_flowers_00.png", 2.0f, 3.0f);
            }),
        };

        continent.stages = stages;
        EditorUtility.SetDirty(continent);
    }

    static GroundLayerSet Layers(string name, int seed, string folder)
    {
        string path = $"{GroundData}/Ground_C2_{name}.asset";
        bool isNew = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(path) == null;
        GroundLayerSet set = GroundSetupMenu.CreateLayerSet(new[]
        {
            GroundSetupMenu.LoadSprites($"{A}/{folder}/L1_base"), GroundSetupMenu.LoadSprites($"{A}/{folder}/L2_moss"),
            GroundSetupMenu.LoadSprites($"{A}/{folder}/L3_undergrowth"), GroundSetupMenu.LoadSprites($"{A}/{folder}/L4_decor"),
        }, path);
        if (isNew) { set.seed = seed; EditorUtility.SetDirty(set); }
        return set;
    }

    static GroundObjectSet Objects(string name, int seed, float density, string[] roots, params string[] kinds)
    {
        string path = $"{GroundData}/Objects_C2_{name}.asset";
        bool isNew = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(path) == null;
        HashSet<string> only = new HashSet<string>(kinds);
        GroundObjectSet set = GroundSetupMenu.CreateObjectSet(roots, path, only);
        if (isNew) set.seed = seed;
        set.density = density;
        set.entries.RemoveAll(x => !only.Contains(x.name));
        EditorUtility.SetDirty(set);
        return set;
    }

    static void Tune(GroundObjectSet set, string kind, float weight, float minDistanceFromCenter, float noiseMin)
    {
        GroundObjectEntry entry = set.entries.Find(x => x.name == kind);
        if (entry == null) return;
        entry.weight = weight; entry.minDistanceFromCenter = minDistanceFromCenter;
        entry.noiseMin = noiseMin; entry.noiseMax = 1f;
        EditorUtility.SetDirty(set);
    }

    static StageData Stage(int number, string name, string description, string image, GroundLayerSet ground, GroundObjectSet objects,
        Vector2 mapPosition, float hpScale, float powerScale, System.Action<StageData> fillWaves, System.Action<StageData> setPieces = null)
    {
        string path = $"{StageFolder}/C2_Stage{number:00}_Data.asset";
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        bool isNew = stage == null;
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageData>();
            stage.stageName = name;
            stage.description = description;
            stage.isUnlocked = number == 1;
            stage.sceneName = "main";
            stage.goldReward = 260;
            stage.deathCoinReward = 6;
            stage.enemyHpScale = hpScale;
            stage.enemyPowerScale = powerScale;
            // 【仮】BGM は1章の1ステージ目の物を借りる
            StageData c1 = AssetDatabase.LoadAssetAtPath<StageData>($"{StageFolder}/C1_Stage01_Data.asset");
            if (c1 != null) stage.battleBGM = c1.battleBGM;
        }
        stage.mapPosition = mapPosition;
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/UI/Stages/{image}.png");
        if (icon != null) stage.stageImage = icon;
        stage.groundLayerSet = ground;
        stage.groundObjectSet = objects;
        stage.setPieces.Clear();
        setPieces?.Invoke(stage);
        if (stage.waves.Count == 0)
        {
            stage.enemies.Clear();
            fillWaves(stage);
            Chapter0SetupMenu.FillEnemyList(stage);
        }
        if (isNew) AssetDatabase.CreateAsset(stage, path);
        EditorUtility.SetDirty(stage);
        return stage;
    }

    static WaveData Wave(StageData stage, string name, float interval, float scroll, params (GameObject, int)[] entries)
    {
        WaveData w = Chapter0SetupMenu.NewWave(name, interval, scroll, false, entries);
        stage.waves.Add(w);
        return w;
    }

    // 増援：Wave の間、この中から1体ずつ、interval 秒ごとに出し続ける（同時に max 体まで。最初は delay 秒後）
    static void Reinforce(WaveData wave, float interval, int max, float delay, params GameObject[] enemies)
    {
        wave.reinforcements = new List<GameObject>();
        foreach (GameObject e in enemies) if (e != null) wave.reinforcements.Add(e);
        wave.reinforceInterval = interval;
        wave.reinforceMax = max;
        wave.reinforceDelay = delay;
    }

    static void Piece(StageData stage, string path, float x, float y, bool flip = false)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) { Debug.LogWarning($"配置する画像が見つかりません：{path}"); return; }
        stage.setPieces.Add(new StageSetPiece { sprite = sprite, position = new Vector2(x, y), flipX = flip });
    }
}
