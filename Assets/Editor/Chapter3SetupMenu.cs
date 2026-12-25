using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章（ドワーフの鉱山）の武器・敵・アクセサリ・12ステージを、素材から一括で作るメニュー（2026-10-30）
//
// 「Tools/ストーリー/3章を作成（武器・敵・ステージ）」
//   案は docs/CHAPTER3_PLAN.md。値はすべて【仮】。2章より少し難しく（ステージの倍率を上げ、ドワーフは防御が高い）
//   武器      ：プレイヤー用 P3_～ と、敵用 E3_～（中身はプレイヤー用と同じ。奪うとプレイヤー用になる）
//               2026-10-30 3章の仕組みを入れた（WeaponData の armorShred・stunOnHit・releaseShockwave・fissure・spinRounds・
//               spinGuardSeconds・blockStackBonus・fuseSeconds・releaseVolley・banner）
//   敵        ：ドワーフ14・中ボス2（鉱山の親方・鍛冶の名工）・ボス（ドワーフの王）・からくりの番兵・動物2
//               スキルは Chapter3SkillsMenu が作って持たせる（このメニューの最後に呼ぶ）
//   アクセサリ：鉱石の指輪・重い腕輪（中ボス・ボスが身に付け、倒すと奪える。効果は仮）
//   ステージ  ：C3_Stage01〜12。地面・地上物のセット、Wave、勝利条件（3：火薬の樽・6：水門の歯車・10：動力炉を壊す、9：生き残る）
// 何度実行してもよい：武器・敵の値は毎回この値に、Wave は、まだ1つも無いステージにだけ作る。
// 「3章を作成（Wave も作り直す）」は、全ステージの Wave をこのファイルの物に入れ直す（手で直した Wave は消える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter3SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter3";
    const string AccessoryFolder = "Assets/Resources/AccessoryData";
    const string StoryData = "Assets/Resources/StoryData";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string StageFolder = "Assets/Resources/StageData";
    const string GroundData = "Assets/Resources/GroundData";
    const string ContinentPath = StageFolder + "/Continent_03_Data.asset";
    const string A = "Assets/assets";
    const string ThrowTemplate = "Assets/Resources/WeaponData/Chapter1/P_HandAxe.asset";
    const string FX = A + "/effects/ch3";
    const float StealChance = 0.2f;
    static bool rebuildWaves;

    static readonly Vector2 LongScale = Chapter0SetupMenu.LongWeaponScale;
    static readonly Vector2 SquareScale = new Vector2(0.36f, 0.36f);

    [MenuItem("Tools/ストーリー/3章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);

    [MenuItem("Tools/ストーリー/3章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("3章を作成", "3章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        rebuildWaves = rebuild;
        Chapter0SetupMenu.EnsureFolder(WeaponFolder);

        // ━━━ 武器（11）━━━
        // 近・物理：素早く2回振り下ろす（剣のような振り。2026-10-30 突きから変更）。守りを砕くのに振り切った武器（2026-10-30）
        //   当てるたびに敵の防御が2ずつ下がって重なり、0になると「砕けた」（受けるダメージ×1.3）。防御ダウンの刻印とは被らないよう、刻印には入れない
        WeaponData pickaxe = Weapon("Pickaxe", "pickaxe", "つるはし",
            "ドワーフの鉱夫のつるはし。素早く2回振り下ろす。当てるたびに敵の防御が下がって重なり、0になると「砕けた」となって、その敵へのダメージが増える。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack);
                Orbit(w, 1.2f, 0.7f, 110f, 160f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.05f, 0.55f, 0.8f);
                Power(w, 11f, 0.2f, 0f); Hits(w, 2); w.slashRadius = 0.7f; Targets(w, 1);
                w.armorShred = 2f; w.shatterBonus = 1.3f;
                Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.SlowEnemy, 0.75f, 1.2f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 近・物理：遅く重い叩きつけ。当てた敵を気絶させる。満タンの溜めで離すと、地面を叩いて衝撃波
        WeaponData hammer = Weapon("WarHammer", "war_hammer", "戦鎚",
            "ドワーフの鍛冶屋の戦鎚。遅いが重く叩きつけ、当てた敵を気絶させる。満タンまで溜めて離すと、地面を叩いて周りに衝撃波を起こす。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Smash, WeaponType.Attack);
                Orbit(w, 1.5f, 0.8f, 60f, 100f, 0.35f); Shape(w, 0.9f, 4f); Timing(w, 2.2f, 0.12f, 1.6f, 2.0f);
                Power(w, 34f, 0.7f, 0.3f); Hits(w, 1); w.slashRadius = 1.1f; Targets(w, 4); w.hitKnockback = 2.2f;
                w.stunOnHit = 0.8f; w.releaseShockwave = 2.0f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.5f, 1.5f), (UniqueEffectType.DefenseDown, 0.4f, 3f),
                    (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 近・物理：狙った所を軸に、コンパスのように一周する回転斬り。回っている間、近くの敵の弾も弾く
        WeaponData doubleAxe = Weapon("DoubleAxe", "double_axe", "両刃の大斧",
            "酒場の用心棒の両刃の大斧。狙った所に柄を置き、コンパスのように刃をぐるりと一周させる回転斬りで、周りの敵を広く斬る。回っている間、近くの敵の弾も弾く。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Sweep, WeaponType.Attack);
                Orbit(w, 1.3f, 0.75f, 80f, 130f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.1f, 1.3f, 1.7f);
                Power(w, 24f, 0.45f, 0.2f); Hits(w, 1); w.slashRadius = 1.5f; Targets(w, 8);
                w.spinRounds = 1;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f),
                    (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 遠・物理：とても遅いが重い矢。防御を大きく無視し、強く押し返す
        WeaponData crossbow = Weapon("HeavyCrossbow", "heavy_crossbow", "石弓",
            "ドワーフの石弓。とても遅いが、重い矢が守りを大きく無視して突き刺さり、強く押し返す。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Recoil; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.2f, 2.6f, 60f, 40f, 0.4f); Timing(w, 6.5f, 0.15f, 1.8f, 2.3f); Power(w, 38f, 0.9f, 0.6f);
                w.projectileSpeed = 16f; w.projectileSpinSpeed = 0f; w.burstCount = 1; w.hitKnockback = 2.5f;
                w.releaseVolley = 0;   // 2026-10-30 溜めで矢が3本になるのは強すぎたのでやめた
                Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f),
                    (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Homing, 2f, 0f));
            });
        // 遠・物理：筒を投げる。落ちた所で1.5秒後に大爆発。爆風は敵の弾も消す
        WeaponData blastTube = Weapon("BlastingTube", "blasting_tube", "発破筒",
            "発破師の発破筒。投げた筒が落ちた所で、1.5秒後に大爆発する。爆風は周りの敵をまとめて吹き飛ばし、敵の弾も消す。", WeaponRarity.C,
            WeaponElement.Physical, ThrowTemplate, SquareScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Throw; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.1f, 2.2f, 85f, 60f, 0.3f); Timing(w, 5.0f, 0.1f, 1.5f, 2.0f); Power(w, 26f, 0.5f, 0.2f);
                w.projectileSpeed = 7f; w.projectileSpinSpeed = 540f; w.burstCount = 1;
                w.fuseSeconds = 1.5f; w.fuseRadius = 1.6f; w.fuseSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/blast_tube_lit.png");
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.25f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f),   // 大きさ＝爆発の広さ
                    (UniqueEffectType.DefenseDown, 0.4f, 3f));
            });
        // 近・物理の守り：体当たりで弾を消す（防いだ数だけ強くなるのは仕組みを作ってから）
        WeaponData ironShield = Weapon("IronGreatShield", "iron_great_shield", "鉄の大盾",
            "坑道の衛兵の鉄の大盾。体当たりで近づく物理の弾を消し、敵を押し返す。防いだ弾の数だけ、次の体当たりが強くなる（5つまで）。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.DefenseMeleeTemplate, SquareScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense);
                Orbit(w, 1.0f, 0.7f, 80f, 110f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.6f, 0.06f, 0.7f, 1.0f);
                Power(w, 14f, 0.35f, 0.1f); Hits(w, 1); w.blockMultiplier = 5f; w.slashRadius = 1.0f; w.hitKnockback = 2.5f;
                w.blockStackBonus = 0.25f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 近・魔法の守り：魔法の弾を消す。葉守りの短剣より硬いが遅い
        WeaponData runeShield = Weapon("RuneShield", "rune_shield", "ルーンの盾",
            "ルーン刻みの盾。刻まれたルーンが、近づく魔法の弾を打ち消す（物理の弾は通す）。葉守りの短剣より硬いが遅い。", WeaponRarity.C,
            WeaponElement.Magic, Chapter0SetupMenu.DefenseMeleeTemplate, SquareScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense);
                Orbit(w, 1.0f, 0.75f, 70f, 100f, 0.25f); Shape(w, 1f, 0f); Timing(w, 1.7f, 0.08f, 0.9f, 1.2f);
                Power(w, 12f, 0.3f, 0f); Hits(w, 1); w.blockMultiplier = 7f; w.slashRadius = 0.9f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 中ボス（鉱山の親方）：戦鎚の上位。叩いた所に地割れが残り、上にいる敵に当たり続ける
        WeaponData earthBreaker = Weapon("EarthBreaker", "earth_breaker", "大地砕き",
            "鉱山の親方の大鎚。地面ごと叩き割り、広く6体までを重く打って気絶させる。叩いた所に地割れが3秒残り、上にいる敵に当たり続ける。満タンで離すと衝撃波。", WeaponRarity.R,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Smash, WeaponType.Attack);
                Orbit(w, 1.6f, 0.85f, 55f, 95f, 0.4f); Shape(w, 0.85f, 8f); Timing(w, 2.4f, 0.14f, 1.9f, 2.4f);
                Power(w, 48f, 1.0f, 0.4f); Hits(w, 1); w.slashRadius = 1.5f; Targets(w, 6); w.hitKnockback = 2.5f;
                w.stunOnHit = 0.6f; w.releaseShockwave = 2.4f;
                w.fissureSeconds = 3f; w.fissureRadius = 0.9f; w.fissureDamageRate = 0.2f;
                w.fissureSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/earth_fissure.png");
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f),
                    (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 中ボス（鍛冶の名工）：弾を見つけたら、弾の所へ飛んでいき、着いた所で止まって3回転（約0.8秒。2026-10-30 以前はその場）。反射は Lv3 以降の刻印
        WeaponData unbreakable = Weapon("UnbreakableShield", "unbreakable_shield", "不壊の盾",
            "鍛冶の名工が鍛えた盾。弾を見つけると、弾の所へ飛んでいき、着いた所で止まって3回転し、回っている間ずっと弾を消して、近くの敵を打つ（Lv3から弾を跳ね返す）。", WeaponRarity.R,
            WeaponElement.Physical, Chapter0SetupMenu.DefenseMeleeTemplate, SquareScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense);
                Orbit(w, 1.1f, 0.75f, 75f, 105f, 0.25f); Shape(w, 1f, 0f); Timing(w, 1.8f, 0.08f, 0.8f, 1.1f);
                Power(w, 18f, 0.4f, 0.2f); Hits(w, 1); w.blockMultiplier = 8f; w.slashRadius = 1.2f; w.hitKnockback = 2.5f;
                w.spinGuardSeconds = 0.8f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Reflect, 1f, 0f),
                    (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
            });
        // ボス（ドワーフの王）：両刃の大斧の上位。回転斬りが2周し、回る前に周りの敵を引き寄せる
        WeaponData kingsAxe = Weapon("KingsTwinAxe", "kings_twin_axe", "王の両刃",
            "ドワーフの王の両刃の大斧。周りの敵を引き寄せてから、回転斬りで2周し、10体までを重く斬る。回っている間、近くの敵の弾も弾く。", WeaponRarity.SR,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Sweep, WeaponType.Attack);
                Orbit(w, 1.5f, 0.85f, 70f, 115f, 0.3f); Shape(w, 1f, 0f); Timing(w, 2.3f, 0.12f, 1.5f, 1.9f);
                Power(w, 36f, 0.6f, 0.3f); Hits(w, 1); w.slashRadius = 1.8f; Targets(w, 10);
                w.spinRounds = 2; w.spinPull = 2.8f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Lifesteal, 0.08f, 0f),
                    (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // ボス（ドワーフの王）：突いた所に旗を立てる。旗の輪の中で攻撃する武器が強くなる
        WeaponData banner = Weapon("RoyalWarBanner", "royal_war_banner", "王家の戦旗",
            "ドワーフの王家の戦旗。長い竿で突き、突いた所に旗を6秒立てる。旗の輪の中で攻撃する武器は、攻撃が×1.25になる。", WeaponRarity.SR,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack);
                Orbit(w, 1.8f, 0.9f, 60f, 95f, 0.35f); Shape(w, 0.9f, 4f); Timing(w, 2.8f, 0.1f, 1.1f, 1.4f);
                Power(w, 20f, 0.4f, 0.2f); Hits(w, 1); w.slashRadius = 0.8f; Targets(w, 3);
                w.bannerSeconds = 6f; w.bannerRadius = 2.2f; w.bannerPower = 1.25f;
                w.bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/war_banner_planted.png");
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.65f, 1.5f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });

        WeaponPersonalityMenu.Crit(crossbow, 0.08f, 2.0f);
        if (crossbow != null) EditorUtility.SetDirty(crossbow);

        WeaponData ePickaxe = EnemyCopy(pickaxe), eHammer = EnemyCopy(hammer), eDoubleAxe = EnemyCopy(doubleAxe),
            eCrossbow = EnemyCopy(crossbow), eBlastTube = EnemyCopy(blastTube), eIronShield = EnemyCopy(ironShield),
            eRuneShield = EnemyCopy(runeShield), eEarthBreaker = EnemyCopy(earthBreaker), eUnbreakable = EnemyCopy(unbreakable),
            eKingsAxe = EnemyCopy(kingsAxe);
        EnemyCopy(banner);   // 王は近接の武器を1つまでしか持てないので、戦旗は持たせず、倒すと確率で落とす（下の王の dropItems）

        // 前の章の武器（敵用）を使い回す
        WeaponData eHandAxe = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/Resources/WeaponData/Chapter1/E_HandAxe.asset");
        WeaponData eStaff = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/Resources/WeaponData/Chapter2/E2_MistletoeStaff.asset");

        // ━━━ アクセサリ（中ボス・ボスが身に付ける。効果は仮：本当の効果は仕組みを作ってから）━━━
        AccessoryData oreRing = Accessory("OreRing_Data", "ore_ring", "鉱石の指輪",
            "鍛冶の名工の指輪。守りが固くなる【仮：守りの武器が弾を消す範囲が広がる効果は後で】", 1,
            AccessoryEffectType.DefenseUp, new[] { 2f, 1f, 1f, 1f, 2f });
        AccessoryData bracelet = Accessory("HeavyBracelet_Data", "heavy_bracelet", "重い腕輪",
            "ドワーフの王の腕輪。1回の攻撃が重くなる【仮：攻撃が遅くなるかわりに重くなる効果は後で】", 2,
            AccessoryEffectType.AttackUp, new[] { 3f, 1f, 1f, 1f, 2f });

        // ━━━ 敵：ドワーフ（脅威C）━━━
        //   武器の敵とスキルの敵に分ける。防御が高い（細かい攻撃だと半分くらいに減る）。足は遅め
        GameObject miner = Dwarf("ドワーフの鉱夫", "dwarf_miner", "Profile_DwarfMiner", EnemyClass.C, 66f, 0.75f, 9f, 12, 3f, EnemyMovementType.Straight, null, ePickaxe,
            obj => obj.GetComponent<EnemyController>().guaranteedFirstWeapon = true);   // 初めて倒すと、つるはしを必ず奪える（1ステージのチュートリアル）
        GameObject smith = Dwarf("ドワーフの鍛冶屋", "dwarf_smith", "Profile_DwarfSmith", EnemyClass.C, 84f, 0.68f, 11f, 14, 5f, EnemyMovementType.Straight, null, eHammer);
        GameObject tunnelGuard = Dwarf("坑道の衛兵", "dwarf_tunnel_guard", "Profile_DwarfTunnelGuard", EnemyClass.C, 90f, 0.63f, 9f, 14, 7f, EnemyMovementType.Straight, eHandAxe, eIronShield);
        GameObject crossbowman = Dwarf("ドワーフの石弓兵", "dwarf_crossbowman", "Profile_DwarfCrossbowman", EnemyClass.C, 36f, 0.5f, 11f, 14, 4f, EnemyMovementType.KeepDistance, eCrossbow, null);
        GameObject blaster = Dwarf("ドワーフの発破師", "dwarf_blaster", "Profile_DwarfBlaster", EnemyClass.C, 42f, 0.55f, 10f, 14, 3f, EnemyMovementType.KeepDistance, eBlastTube, null);
        GameObject runecarver = Dwarf("ルーン刻み", "dwarf_runecarver", "Profile_DwarfRunecarver", EnemyClass.C, 52f, 0.5f, 9f, 16, 4f, EnemyMovementType.KeepDistance, eStaff, eRuneShield);
        GameObject bouncer = Dwarf("酒場の用心棒", "dwarf_bouncer", "Profile_DwarfBouncer", EnemyClass.C, 100f, 0.85f, 11f, 16, 4f, EnemyMovementType.Charge, null, eDoubleAxe);
        GameObject royalGuard = Dwarf("近衛の重装兵", "dwarf_royal_guard", "Profile_DwarfRoyalGuard", EnemyClass.C, 130f, 0.58f, 12f, 20, 12f, EnemyMovementType.Straight, null, eHammer);
        // スキルの敵（スキルは Chapter3SkillsMenu が持たせる）
        // ★ 2026-12-21 鍛え直しを外したので、投げ槌を持つ（開発者「1a」。11/8 に足した武器なので、ここでは作らずデータを読む）
        GameObject furnaceKeeper = Dwarf("炉の番人", "dwarf_furnace_keeper", "Profile_DwarfFurnaceKeeper", EnemyClass.C, 65f, 0.5f, 10f, 14, 4f, EnemyMovementType.KeepDistance,
            AssetDatabase.LoadAssetAtPath<WeaponData>($"{WeaponFolder}/E3_ThrowingHammer.asset"), null);
        GameObject aleCarrier = Dwarf("酒樽運び", "dwarf_ale_carrier", "Profile_DwarfAleCarrier", EnemyClass.C, 80f, 0.75f, 10f, 14, 3f, EnemyMovementType.Straight, null, null);
        GameObject hexer = Dwarf("鉱山の呪い師", "dwarf_hexer", "Profile_DwarfHexer", EnemyClass.C, 55f, 0.5f, 8f, 14, 2f, EnemyMovementType.KeepDistance, null, null);
        GameObject blastChief = Dwarf("発破頭", "dwarf_blast_chief", "Profile_DwarfBlastChief", EnemyClass.C, 60f, 0.5f, 10f, 16, 3f, EnemyMovementType.KeepDistance, null, null);
        GameObject veteran = Dwarf("古参の盾持ち", "dwarf_veteran", "Profile_DwarfVeteran", EnemyClass.C, 90f, 0.65f, 10f, 16, 8f, EnemyMovementType.Straight, null, null);
        GameObject guide = Dwarf("坑道の案内人", "dwarf_guide", "Profile_DwarfGuide", EnemyClass.C, 55f, 0.55f, 8f, 12, 3f, EnemyMovementType.KeepDistance, null, null);

        // ━━━ 中ボス・ボス ━━━
        GameObject mineBoss = Dwarf("鉱山の親方", "dwarf_mine_boss", "Profile_DwarfMineBoss", EnemyClass.A, 300f, 0.6f, 14f, 60, 9f, EnemyMovementType.Straight, null, eEarthBreaker,
            obj => Big(obj, 0.4f));
        GameObject masterSmith = Dwarf("鍛冶の名工", "dwarf_master_smith", "Profile_DwarfMasterSmith", EnemyClass.A, 270f, 0.6f, 13f, 60, 10f, EnemyMovementType.Straight, null, eUnbreakable,
            obj => { Big(obj, 0.4f); Hold(obj, oreRing); });
        GameObject king = Dwarf("ドワーフの王", "dwarf_king", "Profile_DwarfKing", EnemyClass.S, 560f, 0.6f, 16f, 140, 12f, EnemyMovementType.Straight, null, eKingsAxe,
            obj => { Big(obj, 0.46f); Hold(obj, bracelet);
                     EnemyController ec = obj.GetComponent<EnemyController>();
                     ec.dropItems = new List<WeaponData> { banner }; ec.dropRate = 0.25f; });   // 王家の戦旗は確率で落とす
        SetPortrait("Profile_DwarfKing", $"{A}/story/portraits/dwarf_king_portrait.png");
        foreach (string p in new[] { "Profile_DwarfMineBoss", "Profile_DwarfMasterSmith", "Profile_DwarfKing" })
            Entrance(p);

        // ━━━ からくりの番兵（10ステージ。4章の機械を少し見せる。動力炉の番をする）━━━
        GameObject sentinel = Dwarf("からくりの番兵", "clockwork_sentinel", "Profile_ClockworkSentinel", EnemyClass.A, 240f, 0.4f, 12f, 40, 14f, EnemyMovementType.Straight, null, null,
            obj => Big(obj, 0.38f));

        // ━━━ 動物（少なめ）━━━
        GameObject lizard = Animal("岩とかげ", "rock_lizard", "Profile_RockLizard", EnemyClass.C, 60f, 0.75f, 9f, 9, 6f, EnemyMovementType.Charge, 0f);
        GameObject mole = Animal("土竜", "mole", "Profile_Mole", EnemyClass.C, 40f, 0.85f, 8f, 8, 2f, EnemyMovementType.Zigzag, 0f);

        // ━━━ ステージ ━━━
        BuildStages(new Dictionary<string, GameObject>
        {
            ["miner"] = miner, ["smith"] = smith, ["tunnel"] = tunnelGuard, ["crossbow"] = crossbowman, ["blaster"] = blaster,
            ["rune"] = runecarver, ["bouncer"] = bouncer, ["royal"] = royalGuard,
            ["furnace"] = furnaceKeeper, ["ale"] = aleCarrier, ["hexer"] = hexer, ["blastChief"] = blastChief,
            ["veteran"] = veteran, ["guide"] = guide,
            ["mineBoss"] = mineBoss, ["masterSmith"] = masterSmith, ["king"] = king, ["sentinel"] = sentinel,
            ["lizard"] = lizard, ["mole"] = mole,
        });

        // ━━━ 3章のスキルを作って持たせる ━━━
        Chapter3SkillsMenu.Build();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("3章を作成しました（武器：" + WeaponFolder + "、敵：" + EnemyFolder + "、ステージ：C3_Stage01〜12）");
    }

    // ━━━ 武器 ━━━
    static WeaponData Weapon(string id, string sprite, string name, string description, WeaponRarity rarity,
        WeaponElement element, string template, Vector2 scale, System.Action<WeaponData> setup)
    {
        // ★ 2026-12-21 もうある武器は触らない。11/8 の作り直し（名前・動き・数値）と 12/21 の数値の直しは、武器のデータを直接直していて、
        //   ここの中身は古い（石弓・王の両刃などの昔の名前と数値）。作り直すと上書きして戻ってしまっていた
        WeaponData existing = AssetDatabase.LoadAssetAtPath<WeaponData>($"{WeaponFolder}/P3_{id}.asset");
        if (existing != null) return existing;
        string spritePath = $"{A}/weapons/c3_{sprite}_00.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(spritePath) == null) Debug.LogWarning($"3章：武器の絵がありません：{spritePath}");
        WeaponData w = Chapter0SetupMenu.CreateWeapon($"P3_{id}", template, spritePath, scale,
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

    static WeaponData EnemyCopy(WeaponData player)
    {
        if (player == null) return null;
        string file = player.name.Replace("P3_", "E3_");
        string path = $"{WeaponFolder}/{file}.asset";
        WeaponData e = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (e != null) return e;   // ★ 2026-12-21 もうある敵の武器も触らない（上の Weapon と同じ。自分の武器だけ数値を変えた物がある）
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

    // 1・2章と同じ上がり方：基礎攻撃力はレベルごとに4割、攻撃参照率は1割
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
    static void Engrave(WeaponData w, params (UniqueEffectType, float, float)[] perLevel) => WeaponPersonalityMenu.Engrave(w, perLevel);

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
    static GameObject Dwarf(string name, string art, string profile, EnemyClass cls, float hp, float speed, float power, int gold, float defense,
        EnemyMovementType movement, WeaponData ranged, WeaponData melee, System.Action<GameObject> extra = null)
    {
        System.Action<GameObject> all = obj =>
        {
            EnemyController ec = obj.GetComponent<EnemyController>();
            if (ec != null) ec.defensePower = defense;
            extra?.Invoke(obj);
        };
        string profilePath = EnsureProfile(profile, name, cls);
        Chapter0SetupMenu.CreateEnemy(name, $"{A}/enemies/{art}/{art}_00.png", null, profilePath,
            hp, speed, power, gold, movement, ranged, melee, all);
        Refresh(name, hp, speed, power, gold, movement, ranged, melee, all);
        EnemyPartsMenu.Apply(art, name);
        return Load(name);
    }

    static GameObject Animal(string name, string art, string profile, EnemyClass cls, float hp, float speed, float power, int gold, float defense,
        EnemyMovementType movement, float radius)
        => Dwarf(name, art, profile, cls, hp, speed, power, gold, defense, movement, null, null,
            radius > 0f ? obj => Big(obj, radius) : (System.Action<GameObject>)null);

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
        EnemyWeapon rw = root.GetComponent<EnemyWeapon>();
        if (rw != null && ranged != null) rw.weaponData = ranged;
        else if (rw != null) Object.DestroyImmediate(rw);
        else if (ranged != null) { rw = root.AddComponent<EnemyWeapon>(); rw.weaponData = ranged; }   // ★ 2026-12-21 武器の無かった敵に後から持たせる（炉の番人）
        if (rw != null && ranged != null)
        {
            rw.damageScale = 1f;
            foreach ((string n2, float sc) in RangedDamage) if (n2 == name) rw.damageScale = sc;
        }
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

    // ★ 2026-12-22 遠くから撃つドワーフの弾の 1 発の重さ（EnemyWeapon.damageScale。2 章の RangedDamage と同じ考え）。
    // 倍率なしだと 2 章の終わりの装備（4 本・枠 Lv6）で 2 面に負け、受けたダメージの大半が弾だった（docs/CHAPTER3_FINISH.md §6）
    public static readonly (string name, float scale)[] RangedDamage =
    {
        ("ドワーフの石弓兵", 0.5f), ("ルーン刻み", 0.5f), ("炉の番人", 0.45f), ("ドワーフの発破師", 0.7f), ("坑道の衛兵", 0.5f),
    };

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

    static string EnsureProfile(string file, string jobName, EnemyClass cls)
    {
        string path = $"{StoryData}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<EnemyProfile>(path) == null)
        {
            if (!AssetDatabase.CopyAsset($"{StoryData}/Profile_Farmer.asset", path)) return path;
            EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
            p.jobName = jobName;
            p.memos = new List<EnemyMemo> { new EnemyMemo { fromChapter = 3, text = "【仮】ドワーフの鉱山に棲む者" } };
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

    static void Entrance(string profileFile)
    {
        EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>($"{StoryData}/{profileFile}.asset");
        if (p == null || p.entranceCinematic) return;
        p.entranceCinematic = true;
        EditorUtility.SetDirty(p);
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
    //   難しさ：2章（HP 2.6〜4.0倍・攻撃 1.6〜2.1倍）の続きから、少し急に上げる（HP 4.1〜5.6倍・攻撃 2.1〜2.6倍）。
    //   1つの Wave の敵も2章より1〜2体多い。ドワーフは防御が高いので、細かく当てる武器だけでは削りにくい
    static void BuildStages(Dictionary<string, GameObject> e)
    {
        ContinentData continent = AssetDatabase.LoadAssetAtPath<ContinentData>(ContinentPath);
        if (continent == null) { Debug.LogError($"3章の大陸データが見つかりません：{ContinentPath}"); return; }

        GroundLayerSet gCanyon = Layers("Canyon", 1301, "ground_canyon");
        GroundLayerSet gMine = Layers("Mine", 1302, "ground_mine");
        GroundLayerSet gCave = Layers("Cave", 1303, "ground_cave");
        GroundLayerSet gTown = Layers("ForgeTown", 1304, "ground_forgetown");
        GroundLayerSet gSmelter = Layers("Smelter", 1305, "ground_smelter");

        string canyon = $"{A}/objects_canyon", mine = $"{A}/objects_mine", cave = $"{A}/objects_cave",
               town = $"{A}/objects_forgetown", smelter = $"{A}/objects_smelter";
        GroundObjectSet oCanyon = Objects("Canyon", 2301, 0.2f, new[] { canyon },
            "c3_canyon_rock_pillar", "c3_canyon_boulder", "c3_canyon_rock", "c3_canyon_dead_tree", "c3_canyon_waymarker", "c3_canyon_thorn_bush");
        GroundObjectSet oMine = Objects("Mine", 2302, 0.2f, new[] { mine },
            "c3_mine_ore_cart", "c3_mine_timber_frame", "c3_mine_lantern_post", "c3_mine_crates", "c3_mine_ore_pile", "c3_mine_wheelbarrow");
        GroundObjectSet oCave = Objects("Cave", 2303, 0.22f, new[] { cave },
            "c3_cave_crystal_cluster", "c3_cave_stalagmite", "c3_cave_rune_pillar", "c3_cave_glow_mushrooms", "c3_cave_crystal_rock", "c3_cave_pond");
        GroundObjectSet oTown = Objects("ForgeTown", 2304, 0.18f, new[] { town },
            "c3_forgetown_chimney", "c3_forgetown_anvil", "c3_forgetown_weapon_rack", "c3_forgetown_ale_barrels",
            "c3_forgetown_lamp_post", "c3_forgetown_banner", "c3_forgetown_workshop");
        GroundObjectSet oSmelter = Objects("Smelter", 2305, 0.18f, new[] { smelter },
            "c3_smelter_crucible", "c3_smelter_ingots", "c3_smelter_bellows", "c3_smelter_slag_pile",
            "c3_smelter_chain_frame", "c3_smelter_dwarf_statue", "c3_smelter_brazier");
        GroundObjectSet oRoyal = Objects("RoyalShaft", 2306, 0.18f, new[] { mine, smelter },
            "c3_mine_timber_frame", "c3_mine_lantern_post", "c3_smelter_dwarf_statue", "c3_smelter_brazier", "c3_mine_ore_pile");
        Tune(oCanyon, "c3_canyon_rock_pillar", 2f, 1.8f, 0.2f);
        Tune(oMine, "c3_mine_timber_frame", 1.5f, 2.0f, 0.2f);
        Tune(oCave, "c3_cave_crystal_cluster", 2f, 1.6f, 0.2f);
        Tune(oTown, "c3_forgetown_workshop", 1.2f, 2.4f, 0.3f);
        Tune(oSmelter, "c3_smelter_dwarf_statue", 0.8f, 2.4f, 0.3f);

        GameObject P(string key) => e.TryGetValue(key, out GameObject g) ? g : null;
        Sprite Fx(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/{n}.png");

        List<StageData> stages = new List<StageData>
        {
            Stage(1, "赤岩の渓谷", "赤い岩の谷の入口。つるはしを持った鉱夫と、硬い盾の見張りがいる。", "ch3_red_canyon", gCanyon, oCanyon, new Vector2(0.22f, 0.30f), 5.0f, 2.0f, 1.2f, st =>
            {
                // ★ 鉱夫を初めて倒すと、つるはしを必ず奪える（チュートリアル）
                Wave(st, "谷の入口", 2.4f, 0.45f, (P("lizard"), 3), (P("miner"), 2));
                Wave(st, "崖の道", 2.3f, 0.5f, (P("miner"), 2), (P("crossbow"), 1), (P("lizard"), 2), (P("mole"), 1));
                Wave(st, "見張り", 2.2f, 0.5f, (P("miner"), 2), (P("tunnel"), 1), (P("mole"), 2), (P("crossbow"), 1));
            }, st => Piece(st, $"{canyon}/c3_canyon_waymarker_00.png", 1.8f, 3.0f)),
            Stage(2, "谷底の道", "谷底の川沿い。大盾の衛兵が道をふさぐ。つるはしで守りを崩す。", "ch3_canyon_floor", gCanyon, oCanyon, new Vector2(0.28f, 0.48f), 5.1f, 1.9f, 1.2f, st =>
            {
                Wave(st, "川沿い", 2.4f, 0.45f, (P("mole"), 3), (P("lizard"), 2), (P("miner"), 1));
                Wave(st, "大盾", 2.3f, 0.5f, (P("tunnel"), 2), (P("miner"), 2), (P("lizard"), 1));
                Wave(st, "崩れた岩", 2.2f, 0.5f, (P("tunnel"), 2), (P("crossbow"), 2), (P("hexer"), 1), (P("miner"), 1));
            }, st => Piece(st, $"{canyon}/c3_canyon_rope_post_00.png", -2.0f, 4.0f)),
            Stage(3, "鉱山の入口", "線路とトロッコの並ぶ鉱山の入口。火薬の樽を壊せ。壊すと周りを巻き込んで爆発する。", "ch3_mine_entrance", gMine, oMine, new Vector2(0.41f, 0.55f), 5.25f, 2.05f, 1.25f, st =>
            {
                Wave(st, "線路", 2.4f, 0.45f, (P("miner"), 3), (P("mole"), 2), (P("crossbow"), 1));
                Wave(st, "発破師", 2.3f, 0.5f, (P("blaster"), 2), (P("tunnel"), 1), (P("miner"), 2));
                // ★ 勝利条件：火薬の樽を3つ壊せ（敵を全部倒しても終わらない）
                WaveData w = Wave(st, "火薬の樽", 2.6f, 0.4f, (P("blaster"), 2), (P("miner"), 3), (P("blastChief"), 1), (P("tunnel"), 1));
                Destroy(w, "火薬の樽", false,
                    Target(Fx("powder_barrel"), Fx("powder_barrel_broken"), -2.0f, 3.2f, 120f, 2f, 2.2f, 80f),
                    Target(Fx("powder_barrel"), Fx("powder_barrel_broken"), 0.2f, 4.4f, 120f, 2f, 2.2f, 80f),
                    Target(Fx("powder_barrel"), Fx("powder_barrel_broken"), 2.2f, 3.0f, 120f, 2f, 2.2f, 80f));
            }, st => Piece(st, $"{mine}/c3_mine_watch_tower_00.png", -2.6f, 6.0f)),
            Stage(4, "第一坑道", "ランタンの並ぶ坑道。鉱山の親方が待ち構えている。", "ch3_first_shaft", gMine, oMine, new Vector2(0.52f, 0.50f), 5.65f, 2.25f, 1.25f, st =>
            {
                Wave(st, "坑道の口", 2.4f, 0.45f, (P("miner"), 2), (P("guide"), 1), (P("lizard"), 2), (P("mole"), 1));
                Wave(st, "鍛冶屋", 2.3f, 0.5f, (P("smith"), 2), (P("blaster"), 1), (P("tunnel"), 1), (P("miner"), 1));
                WaveData boss = Wave(st, "鉱山の親方", 2.5f, 0.4f, (P("mineBoss"), 1), (P("miner"), 2), (P("lizard"), 1));
                Reinforce(boss, 8f, 2, 7f, P("miner"), P("blaster"));
            }),
            Stage(5, "水晶の坑", "青く光る水晶の洞窟。ルーンを刻むドワーフが、魔法の守りを固めている。", "ch3_crystal_cave", gCave, oCave, new Vector2(0.41f, 0.66f), 5.75f, 2.3f, 1.3f, st =>
            {
                Wave(st, "水晶の道", 2.4f, 0.45f, (P("lizard"), 3), (P("mole"), 2), (P("miner"), 1));
                Wave(st, "ルーン刻み", 2.3f, 0.5f, (P("rune"), 2), (P("crossbow"), 2), (P("lizard"), 1));
                Wave(st, "光る広間", 2.2f, 0.5f, (P("rune"), 1), (P("hexer"), 1), (P("smith"), 1), (P("tunnel"), 1), (P("guide"), 1), (P("mole"), 1));
            }),
            Stage(6, "地下水脈", "地底の川と水車。水門の歯車を壊すまで、ドワーフが出続ける。", "ch3_underground_river", gCave, oCave, new Vector2(0.72f, 0.44f), 5.85f, 2.35f, 1.3f, st =>
            {
                Wave(st, "川辺", 2.4f, 0.45f, (P("crossbow"), 2), (P("mole"), 3), (P("lizard"), 1));
                Wave(st, "水車", 2.3f, 0.5f, (P("crossbow"), 2), (P("rune"), 1), (P("veteran"), 1), (P("miner"), 2));
                // ★ 勝利条件：水門の歯車を壊せ（壊すまで敵が出続ける）
                WaveData w = Wave(st, "水門", 2.8f, 0.4f, (P("crossbow"), 1), (P("tunnel"), 1), (P("miner"), 2), (P("mole"), 1));
                Destroy(w, "水門の歯車", true,
                    Target(Fx("sluice_gear"), Fx("sluice_gear_broken"), 0f, 4.2f, 420f, 6f, 0f, 0f, 1.3f));
            }),
            Stage(7, "鍛冶の街の門", "石造りの城門と煙突。武器の衛兵と、技を使うドワーフが混ざって守る。", "ch3_forge_gate", gTown, oTown, new Vector2(0.80f, 0.39f), 6.0f, 2.4f, 1.35f, st =>
            {
                Wave(st, "城門の前", 2.4f, 0.45f, (P("tunnel"), 2), (P("crossbow"), 2), (P("ale"), 1));
                Wave(st, "門の衛兵", 2.3f, 0.5f, (P("smith"), 2), (P("furnace"), 1), (P("veteran"), 1), (P("miner"), 1));
                Wave(st, "街へ", 2.2f, 0.5f, (P("bouncer"), 1), (P("tunnel"), 2), (P("hexer"), 1), (P("crossbow"), 1), (P("ale"), 1));
            }),
            Stage(8, "炉の広場", "大きな炉と金床の広場。鍛冶の名工と弟子たちが待つ。", "ch3_furnace_plaza", gTown, oTown, new Vector2(0.80f, 0.53f), 6.35f, 2.6f, 1.4f, st =>
            {
                Wave(st, "金床", 2.4f, 0.45f, (P("smith"), 2), (P("furnace"), 1), (P("ale"), 1), (P("miner"), 1));
                Wave(st, "広場の衆", 2.3f, 0.5f, (P("bouncer"), 2), (P("rune"), 1), (P("crossbow"), 2));
                WaveData boss = Wave(st, "鍛冶の名工", 2.5f, 0.4f, (P("masterSmith"), 1), (P("smith"), 2));
                Reinforce(boss, 8f, 2, 7f, P("smith"), P("furnace"));
            }, st => Piece(st, $"{town}/c3_forgetown_anvil_00.png", 0f, 7.5f)),
            Stage(9, "溶鉱炉", "溶けた鉄が流れる工房。熱の中、押し寄せるドワーフを耐え抜け。", "ch3_smelter", gSmelter, oSmelter, new Vector2(0.88f, 0.62f), 6.2f, 2.5f, 1.4f, st =>
            {
                Wave(st, "炉の口", 2.4f, 0.45f, (P("smith"), 2), (P("furnace"), 2), (P("ale"), 1), (P("crossbow"), 1));   // ★ 2026-12-21 溶けた鉄の工房に土竜は合わない → 酒樽運び・石弓兵
                // ★ 勝利条件：40秒間 生き残れ（敵は出続ける）
                WaveData w = Wave(st, "押し寄せる衆", 2.0f, 0.3f, (P("smith"), 1), (P("blaster"), 1), (P("miner"), 2), (P("bouncer"), 1), (P("ale"), 1));
                Survive(w, 40f);
                Wave(st, "鋳型の間", 2.2f, 0.5f, (P("smith"), 2), (P("bouncer"), 1), (P("furnace"), 1), (P("blastChief"), 1), (P("crossbow"), 1));
            }),
            Stage(10, "職人通り", "工房が並ぶ通り。からくりの番兵が動力炉を守っている。動力炉を壊せ。", "ch3_artisan_street", gTown, oTown, new Vector2(0.72f, 0.62f), 6.3f, 2.55f, 1.45f, st =>
            {
                Wave(st, "荷車の道", 2.4f, 0.45f, (P("ale"), 2), (P("miner"), 2), (P("crossbow"), 2));
                Wave(st, "工房の前", 2.3f, 0.5f, (P("bouncer"), 2), (P("guide"), 1), (P("rune"), 1), (P("smith"), 1));
                // ★ 勝利条件：動力炉を壊せ（からくりの番兵が守る）
                WaveData w = Wave(st, "動力炉", 2.6f, 0.4f, (P("sentinel"), 1), (P("tunnel"), 1), (P("crossbow"), 1), (P("miner"), 2));
                Destroy(w, "動力炉", false,
                    Target(Fx("power_core"), Fx("power_core_broken"), 0f, 4.6f, 450f, 10f, 2.5f, 60f, 1.1f));
            }),
            Stage(11, "王の坑道", "金の装飾が施された深い坑道。とても硬い近衛の重装兵が守る。", "ch3_royal_shaft", gMine, oRoyal, new Vector2(0.76f, 0.76f), 6.4f, 2.6f, 1.5f, st =>
            {
                Wave(st, "金の柱", 2.4f, 0.45f, (P("royal"), 2), (P("crossbow"), 2), (P("mole"), 1));
                Wave(st, "近衛", 2.3f, 0.5f, (P("royal"), 2), (P("veteran"), 1), (P("rune"), 1), (P("hexer"), 1));
                Wave(st, "玉座への道", 2.2f, 0.5f, (P("royal"), 2), (P("bouncer"), 1), (P("blastChief"), 1), (P("veteran"), 1), (P("guide"), 1));   // ★ 2026-12-21 坑道に炉の番人は合わない → 古参の盾持ち
            }),
            Stage(12, "山の王座", "地底の巨大な広間。ドワーフの王が玉座から立ち上がる。", "ch3_mountain_throne", gSmelter, oSmelter, new Vector2(0.57f, 0.90f), 6.5f, 2.5f, 1.5f, st =>
            {
                Wave(st, "大広間", 2.4f, 0.45f, (P("royal"), 1), (P("miner"), 2), (P("crossbow"), 2), (P("veteran"), 1));   // ★ 2026-12-21 王の広間に岩とかげ → 古参の盾持ち
                Wave(st, "王の衆", 2.2f, 0.5f, (P("bouncer"), 2), (P("smith"), 2), (P("veteran"), 1));
                // 王は近衛と鉱夫を連れて出る（総掛かりの号令の相手がいるように）。弱いドワーフの増援も出続ける
                WaveData boss = Wave(st, "ドワーフの王", 2.5f, 0.4f, (P("king"), 1), (P("royal"), 1), (P("miner"), 2), (P("crossbow"), 1));
                Reinforce(boss, 8f, 3, 7f, P("miner"), P("crossbow"), P("smith"));
            }, st => Piece(st, $"{smelter}/c3_smelter_dwarf_statue_00.png", -2.6f, 8.0f)),
        };

        continent.stages = stages;
        EditorUtility.SetDirty(continent);
    }

    // 壊す置物
    static WaveObjective Target(Sprite sprite, Sprite broken, float x, float y, float hp, float defense,
        float explodeRadius = 0f, float explodeDamage = 0f, float scale = 1f)
    {
        if (sprite == null) Debug.LogWarning("3章：壊す置物の絵が見つかりません（Assets/assets/effects/ch3）");
        return new WaveObjective
        {
            sprite = sprite, brokenSprite = broken, position = new Vector2(x, y), scale = scale,
            hp = hp, defense = defense, explodeRadius = explodeRadius, explodeDamage = explodeDamage,
        };
    }

    static void Destroy(WaveData wave, string targetName, bool spawnUntilGoal, params WaveObjective[] targets)
    {
        wave.goal = WaveGoal.Destroy;
        wave.goalTargetName = targetName;
        wave.spawnUntilGoal = spawnUntilGoal;
        wave.objectives = new List<WaveObjective>(targets);
        wave.scrollMode = ScrollMode.Stopped;
    }

    static void Survive(WaveData wave, float seconds)
    {
        wave.goal = WaveGoal.Survive;
        wave.surviveSeconds = seconds;
    }

    static GroundLayerSet Layers(string name, int seed, string folder)
    {
        string path = $"{GroundData}/Ground_C3_{name}.asset";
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
        string path = $"{GroundData}/Objects_C3_{name}.asset";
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
        Vector2 mapPosition, float hpScale, float powerScale, float defenseScale, System.Action<StageData> fillWaves, System.Action<StageData> setPieces = null)
    {
        string path = $"{StageFolder}/C3_Stage{number:00}_Data.asset";
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        bool isNew = stage == null;
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageData>();
            stage.isUnlocked = number == 1;
            stage.sceneName = "main";
            stage.goldReward = 340;
            stage.deathCoinReward = 7;
            StageData c1 = AssetDatabase.LoadAssetAtPath<StageData>($"{StageFolder}/C1_Stage01_Data.asset");
            if (c1 != null) stage.battleBGM = c1.battleBGM;   // 【仮】BGM は1章の物を借りる
        }
        // 名前・説明・難しさは毎回入れ直す
        stage.stageName = name;
        stage.description = description;
        stage.mapPosition = mapPosition;
        stage.enemyHpScale = hpScale;
        stage.enemyPowerScale = powerScale;
        stage.enemyDefenseScale = defenseScale;   // ★ 2026-11-16 防御も面で育てる（docs/CHAPTER3_BALANCE_REVIEW.md）
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/UI/Stages/{image}.png");
        if (icon != null) stage.stageImage = icon;
        stage.groundLayerSet = ground;
        stage.groundObjectSet = objects;
        stage.setPieces.Clear();
        setPieces?.Invoke(stage);
        if (stage.waves.Count == 0 || rebuildWaves)
        {
            stage.waves.Clear();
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
        // ★ 2026-12-21 種類をまんべんなく混ぜる（1・2 章と同じ。同じ敵がかたまって続けて出ないように。先頭の敵＝ボスは先頭のまま）
        WaveData w = Chapter0SetupMenu.NewWave(name, interval, scroll, false, Chapter1StagesMenu.Mix(entries));
        EnemyTypeWaves.Apply(w);   // ★ 2026-12-21 盾の列＋後衛・隊列（鉱夫）。docs/CHAPTER3_FINISH.md §2
        stage.waves.Add(w);
        return w;
    }

    static void Reinforce(WaveData wave, float interval, int max, float delay, params GameObject[] enemies)
    {
        wave.reinforcements = new List<GameObject>();
        foreach (GameObject g in enemies) if (g != null) wave.reinforcements.Add(g);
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
