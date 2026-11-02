using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 4章（蒸気機関の雪国）の武器・敵・アクセサリ・12ステージを、素材から一括で作るメニュー（2026-11-02）
//
// 「Tools/ストーリー/4章を作成（武器・敵・ステージ）」
//   案は docs/CHAPTER4_PLAN.md。値はすべて【仮】。難しさは MASTER_PLAN の表（HP 5.7→6.6、攻撃 2.6→2.85）
//   武器      ：プレイヤー用 P4_～ と、敵用 E4_～（奪うとプレイヤー用になる）
//               2026-11-02 4章の仕組みを入れた（WeaponData の「4章」の項目、Battle/Weapons/Chapter4/）：
//               鉤縄で引きずる・杭が後ろへ抜ける・鎖鋸の重ね・衝角でぶつける・歯車が食い込む・跳ねるほど強い雷・機雷・ゼンマイ兵・噴出口・避雷針・双剣の薬
//   敵        ：人間4・ドワーフ4・エルフ4（武器の敵）、スキルの敵6、動物2、中ボス2（砲兵隊長・機関長）、ボス2（科学の女王・エルフの王子）
//   スキル    ：4章のスキル8つはまだ無い。スキルの敵には、前の章の似たスキルを仮で持たせる（奪えない）。雪狼・白熊は1章のスキル（本物）
//   陣形      ：Wave の敵に前衛・中衛・後衛を付け、隊にして出す（Battle/Enemy/Formation.cs）
//   ステージ  ：C4_Stage01〜12。勝利条件（3：蒸気の弁・10：雷の柱を壊す、6：生き残る）
// 何度実行してもよい：武器・敵の値は毎回この値に、Wave は、まだ1つも無いステージにだけ作る。
// 「4章を作成（Wave も作り直す）」は、全ステージの Wave をこのファイルの物に入れ直す（手で直した Wave は消える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter4SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter4";
    const string AccessoryFolder = "Assets/Resources/AccessoryData";
    const string StoryData = "Assets/Resources/StoryData";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string StageFolder = "Assets/Resources/StageData";
    const string GroundData = "Assets/Resources/GroundData";
    const string ContinentPath = StageFolder + "/Continent_04_Data.asset";
    const string A = "Assets/assets";
    const string ThrowTemplate = "Assets/Resources/WeaponData/Chapter1/P_HandAxe.asset";
    const string FX = A + "/effects/ch4";
    const float StealChance = 0.2f;
    static bool rebuildWaves;

    static readonly Vector2 LongScale = Chapter0SetupMenu.LongWeaponScale;
    static readonly Vector2 SquareScale = new Vector2(0.36f, 0.36f);

    const FormationRank N = FormationRank.None, Fr = FormationRank.Front, Mi = FormationRank.Middle, Bk = FormationRank.Back;

    [MenuItem("Tools/ストーリー/4章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);

    [MenuItem("Tools/ストーリー/4章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("4章を作成", "4章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        rebuildWaves = rebuild;
        Chapter0SetupMenu.EnsureFolder(WeaponFolder);

        // ━━━ 武器（14）。2026-11-02 4章の仕組みを入れた（WeaponData の「4章」の項目・Battle/Weapons/Chapter4/）━━━
        // 遠・物理：感知がとても広く、いちばん奥の敵に鉤を撃ち込み、プレイヤーの近くまで引きずる。攻撃は弱い
        WeaponData grapple = Weapon("GrappleGun", "grapple_gun", "鉤縄銃",
            "エルフの狩人の鉤縄銃。とても遠くまで届き、いちばん奥の敵に鉤を撃ち込んで、手元まで引きずる。後ろで撃つ敵や回復役を、前衛から引きはがす。攻撃は弱く、危ない敵も手元に来る。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                Ranged(w, RangedMotion.Recoil, WeaponType.Attack);
                Orbit(w, 1.2f, 2.4f, 70f, 45f, 0.35f); Timing(w, 8.5f, 0.12f, 2.4f, 3.0f); Power(w, 10f, 0.2f, 0f);
                w.projectileSpeed = 14f; w.projectileSpinSpeed = 0f; w.burstCount = 1; w.hitKnockback = 0.5f;
                Clear4(w); w.pullDistance = 3.5f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f),
                    (UniqueEffectType.BulletSizeUp, 1.25f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
            });
        // 近・物理：溜めて一突き。盾の前衛を貫き、すぐ後ろの敵にも同じダメージ。間隔がとても長い
        WeaponData steamPile = Weapon("SteamPile", "steam_pile", "蒸気杭打ち機",
            "ドワーフの機械工の杭打ち機。長く溜めて一突きし、盾を持つ敵ごと貫いて、すぐ後ろの敵にも同じダメージを与える。撃つ間がとても長く、群れには弱い。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack);
                Orbit(w, 1.4f, 0.8f, 60f, 95f, 0.35f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.12f, 2.2f, 2.6f);
                Power(w, 42f, 0.75f, 0.3f); Hits(w, 1); w.slashRadius = 0.8f; Targets(w, 1); w.hitKnockback = 1.5f;
                Clear4(w); w.pierceBehind = 1.6f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f),
                    (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 近・物理：感知がとても狭い。手元の敵に当て続け、続くほど速く強くなる（最大6重ね）
        WeaponData chainsaw = Weapon("Chainsaw", "chainsaw", "鎖鋸",
            "ドワーフの鎖鋸。手元まで来た敵にしか届かないが、当て続けるほど速く強く削る（1.2秒当てないと元に戻る）。押し寄せる前衛の群れに強い。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack);
                Orbit(w, 0.9f, 0.6f, 120f, 170f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.1f, 0.04f, 0.35f, 0.5f);
                Power(w, 6f, 0.13f, 0f); Hits(w, 3); w.slashRadius = 0.7f; Targets(w, 2);
                Clear4(w); w.rampPerHit = 0.15f;
                Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.04f, 0f),
                    (UniqueEffectType.SlowEnemy, 0.75f, 1f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 遠・物理：重い弾で当てた敵を後ろへ大きく押し返し、押された先の敵にもダメージ
        WeaponData ramCannon = Weapon("RamCannon", "ram_cannon", "衝角砲",
            "人間の砲兵の衝角砲。重い弾で当てた敵を後ろへ大きく押し返し、押された先にいる敵にもダメージを与える。前衛を後ろの敵にぶつけて陣形を崩す。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                Ranged(w, RangedMotion.Recoil, WeaponType.Attack);
                Orbit(w, 1.2f, 2.4f, 65f, 45f, 0.35f); Timing(w, 5.0f, 0.12f, 1.6f, 2.0f); Power(w, 18f, 0.4f, 0.1f);
                w.projectileSpeed = 11f; w.projectileSpinSpeed = 0f; w.burstCount = 1; w.hitKnockback = 4f;
                Clear4(w); w.ramCollisionRate = 0.6f;
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f),
                    (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
            });
        // 遠・物理：約10秒に1発。一直線に全部を貫き、会心が出やすい
        WeaponData longRifle = Weapon("LongRifle", "long_rifle", "長銃",
            "雪原の銃兵の長銃。撃つのは約10秒に1発だが、一直線に全部を貫き、会心が出やすい。縦に並んで来る隊列やボスに強い。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                Ranged(w, RangedMotion.Recoil, WeaponType.Attack);
                Orbit(w, 1.2f, 2.8f, 55f, 35f, 0.4f); Timing(w, 9.0f, 0.15f, 8.0f, 9.5f); Power(w, 44f, 1.0f, 0.4f);
                w.projectileSpeed = 24f; w.projectileSpinSpeed = 0f; w.burstCount = 1; w.hitKnockback = 1.2f;
                Clear4(w);
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.2f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f),
                    (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.Homing, 1.5f, 0f));
                WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Penetrate, 1f, 0f);
                WeaponPersonalityMenu.Crit(w, 0.25f, 2.2f);
            });
        // 遠・物理（多段）：回る歯車が食い込み、3秒の間0.2秒ごとに削り続ける。倒れたら次の敵へ転がる
        WeaponData gear = Weapon("GearLauncher", "gear_launcher", "歯車弾",
            "歯車の兵の銃。回る歯車を撃ち、当たった敵に食い込んで3秒削り続け、その敵が倒れたら近くの敵へ転がる。HPが多く防御の低い敵に強いが、防御の高い敵にはほとんど効かない。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, SquareScale, w =>
            {
                Ranged(w, RangedMotion.Recoil, WeaponType.Attack);
                Orbit(w, 1.1f, 2.2f, 80f, 55f, 0.3f); Timing(w, 5.5f, 0.1f, 2.0f, 2.4f); Power(w, 6f, 0.15f, 0f);
                w.projectileSpeed = 9f; w.projectileSpinSpeed = 900f; w.burstCount = 1; w.hitKnockback = 0.3f;
                Clear4(w); w.grindSeconds = 3f; w.grindDamageRate = 0.3f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.25f, 0f),
                    (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.04f, 0f));
            });
        // 遠・魔法：近くの敵から敵へ跳ね、跳ねるたびにダメージが上がる
        WeaponData coil = Weapon("LightningCoil", "lightning_coil", "雷撃コイル",
            "エルフの電工の雷撃コイル。雷が近くの敵から敵へ3回まで跳ね、跳ねるたびにダメージが上がる。固まった陣形ほど多く跳ね、最後の1体に大きく入る。ばらけた敵には1体だけ。", WeaponRarity.C,
            WeaponElement.Magic, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack);
                Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 5.5f, 0.1f, 1.6f, 2.0f); Power(w, 13f, 0.32f, 0f);
                w.projectileSpeed = 13f; w.projectileSpinSpeed = 0f; w.burstCount = 1; w.hitKnockback = 0.4f;
                Clear4(w); w.lightningJumps = 3; w.lightningRamp = 0.25f; w.lightningRange = 2.6f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f),
                    (UniqueEffectType.BulletSizeUp, 1.2f, 0f), (UniqueEffectType.Lifesteal, 0.04f, 0f));
            });
        // 遠・物理（置く）：敵が来る道の先に置き、踏まれる（近づかれる）と爆発して押し返す。来なければ6秒で爆発
        WeaponData frostMine = Weapon("FrostMine", "frost_mine", "霜の機雷",
            "エルフの罠師の機雷。敵が来る道の先に置き、敵が近づくと爆発して周りを押し返し、凍えさせる（来なければ6秒で爆発）。走ってくる前衛や突進に強い。", WeaponRarity.C,
            WeaponElement.Physical, ThrowTemplate, SquareScale, w =>
            {
                Ranged(w, RangedMotion.Throw, WeaponType.Attack);
                Orbit(w, 1.1f, 2.2f, 80f, 55f, 0.3f); Timing(w, 5.0f, 0.1f, 2.4f, 2.8f); Power(w, 22f, 0.45f, 0.1f);
                w.projectileSpeed = 6f; w.projectileSpinSpeed = 180f; w.burstCount = 1; w.hitKnockback = 2.5f;
                w.fuseSeconds = 6.0f; w.fuseRadius = 1.5f; w.fuseSprite = Fx("frost_mine_placed");
                Clear4(w); w.mineTriggerRadius = 0.9f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.BulletSizeUp, 1.25f, 0f),
                    (UniqueEffectType.DefenseDown, 0.3f, 3f));
            });
        // 遠・物理（置いて自分で動く）：機械の兵を前へ置く。兵は歩いて敵を叩き、前衛を足止めする壁になる（10秒）
        WeaponData clockwork = Weapon("ClockworkSoldier", "clockwork_soldier", "ゼンマイ兵",
            "ドワーフのゼンマイ技師の機械の兵。前へ投げて置くと、兵が10秒歩いて近くの敵を叩き、触れた敵の足を止める壁になる（敵の弾を3つ受けると壊れる）。置いている間、武器そのものは攻撃しない。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, SquareScale, w =>
            {
                Ranged(w, RangedMotion.Throw, WeaponType.Attack);
                Orbit(w, 1.1f, 2.0f, 75f, 55f, 0.3f); Timing(w, 4.5f, 0.1f, 2.0f, 2.4f); Power(w, 20f, 0.4f, 0.1f);
                w.projectileSpeed = 1.6f; w.projectileSpinSpeed = 0f; w.burstCount = 1; w.hitKnockback = 1.5f;   // 速さは敵の兵（歩いてくる）の物
                Clear4(w); w.clockworkSeconds = 10f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f));
            });
        // 近・物理の守り：弾が一度に3つ以上来た時に、扇に噴き出して全部消す。1発ずつの弾には反応しない
        WeaponData steamVent = Weapon("SteamVent", "steam_vent", "蒸気の噴出口",
            "ドワーフの噴出口。近くに敵の弾が3つ以上たまった時に、扇に蒸気を噴き出してまとめて消し、近くの敵を押し返す。1発ずつの弾には反応しない。間隔が長い。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.DefenseMeleeTemplate, SquareScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense);
                Orbit(w, 1.1f, 0.8f, 70f, 100f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.8f, 0.1f, 2.4f, 3.0f);
                Power(w, 10f, 0.25f, 0f); Hits(w, 1); w.blockMultiplier = 9f; w.slashRadius = 1.5f; w.hitKnockback = 2.5f;
                Clear4(w); w.ventMinBullets = 3;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 近・魔法の守り：近くを飛ぶ魔法の弾を引き寄せて吸い、5発で近くの敵へ雷を落とす。ふつうの守りもする
        WeaponData lightningRod = Weapon("LightningRod", "lightning_rod", "魔導の避雷針",
            "エルフの避雷針。近くを飛ぶ魔法の弾を引き寄せて吸い、5発吸うと近くの敵へ雷を落とす。物理の弾は引き寄せない。", WeaponRarity.C,
            WeaponElement.Magic, Chapter0SetupMenu.DefenseMeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Bash, WeaponType.Defense);
                Orbit(w, 1.0f, 0.75f, 75f, 105f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.08f, 1.0f, 1.3f);
                Power(w, 12f, 0.3f, 0f); Hits(w, 1); w.blockMultiplier = 7f; w.slashRadius = 1.1f;
                Clear4(w); w.rodAbsorbCount = 5; w.rodPullRadius = 2.2f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // ボス（王子）：近・魔法の二刀。1回目の振りが赤、2回目が青。同じ敵に両方付くと反応して爆発し、周りも巻き込む
        WeaponData twinSwords = Weapon("AlchemistTwinSwords", "alchemist_twin_swords", "調合の双剣",
            "エルフの王子の二刀。右の剣は赤い薬、左の剣は青い薬をまとい、同じ敵に赤と青が両方付くと反応して爆発し、周りも巻き込む。片方の色だけでは何も起きない。", WeaponRarity.SR,
            WeaponElement.Magic, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack);
                Orbit(w, 1.3f, 0.75f, 100f, 150f, 0.2f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.06f, 0.7f, 1.0f);
                Power(w, 18f, 0.36f, 0.1f); Hits(w, 2); w.slashRadius = 0.9f; Targets(w, 3);
                Clear4(w); w.alchemyBurstRadius = 1.4f; w.alchemyBurstRate = 1.5f;
                Engrave(w, (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.SlowEnemy, 0.6f, 2f),
                    (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 中ボス（機関長）：杭打ち機の上位。後ろまで打ち抜き、打ち込んだ杭から蒸気が噴き出して周りを押し返す
        WeaponData greatPile = Weapon("GreatPileDriver", "great_pile_driver", "大杭打ち機",
            "機関長の大杭打ち機。長く溜めて一突きし、すぐ後ろの敵まで打ち抜く。打ち込んだ杭から蒸気が噴き出して、周りの敵を押し返す。", WeaponRarity.R,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack);
                Orbit(w, 1.5f, 0.85f, 55f, 90f, 0.4f); Shape(w, 1f, 0f); Timing(w, 2.6f, 0.14f, 2.2f, 2.6f);
                Power(w, 58f, 1.05f, 0.4f); Hits(w, 1); w.slashRadius = 0.9f; Targets(w, 1); w.hitKnockback = 2f;
                w.releaseShockwave = 0f;
                Clear4(w); w.pierceBehind = 1.9f; w.steamBurstRadius = 1.8f;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f),
                    (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // ボス（女王）：雷撃コイルの上位。5回まで跳ね、最後に最初の敵へ戻ってもう一度当たる
        WeaponData discharge = Weapon("GreatDischarge", "great_discharge", "大放電",
            "科学の女王の王笏。大きな雷が敵から敵へ5回まで跳ね、跳ねるたびに強くなり、最後に最初の敵へ戻ってもう一度当たる。", WeaponRarity.SR,
            WeaponElement.Magic, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                Ranged(w, RangedMotion.Cast, WeaponType.Attack);
                Orbit(w, 1.3f, 2.6f, 65f, 45f, 0.3f); Timing(w, 6.5f, 0.12f, 1.8f, 2.2f); Power(w, 22f, 0.5f, 0.1f);
                w.projectileSpeed = 14f; w.projectileSpinSpeed = 0f; w.burstCount = 1; w.hitKnockback = 0.6f;
                Clear4(w); w.lightningJumps = 5; w.lightningRamp = 0.25f; w.lightningRange = 3.0f; w.lightningReturn = true;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.4f, 3f),
                    (UniqueEffectType.BulletSizeUp, 1.25f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
            });

        // 歯車弾・ゼンマイ兵の弾は、武器の絵そのもの（弾の絵は12章までの武器を作った後にまとめて作る：docs/PROJECTILES.md）
        Thrown(gear, "Projectile_Gear", 0.8f);
        Thrown(clockwork, "Projectile_ClockworkSoldier", 1f);

        WeaponData eGrapple = EnemyCopy(grapple), eSteamPile = EnemyCopy(steamPile), eChainsaw = EnemyCopy(chainsaw),
            eRamCannon = EnemyCopy(ramCannon), eLongRifle = EnemyCopy(longRifle), eGear = EnemyCopy(gear),
            eCoil = EnemyCopy(coil), eFrostMine = EnemyCopy(frostMine), eClockwork = EnemyCopy(clockwork),
            eSteamVent = EnemyCopy(steamVent), eLightningRod = EnemyCopy(lightningRod), eTwinSwords = EnemyCopy(twinSwords),
            eGreatPile = EnemyCopy(greatPile), eDischarge = EnemyCopy(discharge);

        // 前の章の武器（敵用）を使い回す：雪原の兵の鉄の大盾（3章）と手斧（1章）
        WeaponData eHandAxe = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/Resources/WeaponData/Chapter1/E_HandAxe.asset");
        WeaponData eIronShield = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/Resources/WeaponData/Chapter3/E3_IronGreatShield.asset");
        if (eIronShield == null) Debug.LogWarning("4章：3章の鉄の大盾（敵用）が見つかりません。先に「3章を作成」を実行してください");

        // ━━━ アクセサリ（効果は仮：本当の効果は仕組みを作ってから）━━━
        AccessoryData goggles = Accessory("AimingGoggles_Data", "aiming_goggles", "照準ゴーグル",
            "砲兵隊長のゴーグル。遠距離の武器の狙いが鋭くなる【仮：射程が延びる効果は後で。今は会心が出やすくなる】", 1,
            AccessoryEffectType.CriticalRateUp, new[] { 0.04f, 0.01f, 0.01f, 0.01f, 0.03f });
        AccessoryData spareGear = Accessory("SpareGear_Data", "spare_gear", "予備の歯車",
            "科学の女王の予備の歯車。呼び出したものが長く動く【仮：呼び出しの時間が延びる効果は後で。今はスキルの待ち時間が短くなる】", 2,
            AccessoryEffectType.CooldownDown, new[] { 0.05f, 0.02f, 0.02f, 0.02f, 0.04f });

        // ━━━ 敵：武器の敵（人間4・ドワーフ4・エルフ4）━━━
        //   人間：防御が低くHPはふつう。ドワーフ：防御が高く遅い。エルフ：HPが低く少し速い
        GameObject snowSoldier = Enemy("雪原の兵", "human_snow_soldier", "Profile_SnowSoldier", EnemyClass.C, 95f, 0.6f, 10f, 16, 4f, EnemyMovementType.Straight, eHandAxe, eIronShield,
            obj => obj.GetComponent<EnemyController>().guaranteedFirstWeapon = true);
        GameObject rifleman = Enemy("雪原の銃兵", "human_rifleman", "Profile_SnowRifleman", EnemyClass.C, 45f, 0.5f, 12f, 16, 1f, EnemyMovementType.KeepDistance, eLongRifle, null);
        GameObject gearGunner = Enemy("歯車の兵", "human_gear_gunner", "Profile_GearGunner", EnemyClass.C, 60f, 0.55f, 10f, 16, 2f, EnemyMovementType.KeepDistance, eGear, null);
        GameObject gunner = Enemy("砲兵", "human_gunner", "Profile_Gunner", EnemyClass.C, 70f, 0.5f, 11f, 18, 3f, EnemyMovementType.KeepDistance, eRamCannon, null);
        GameObject mechanic = Enemy("機械工", "dwarf_mechanic", "Profile_DwarfMechanic", EnemyClass.C, 100f, 0.6f, 13f, 18, 6f, EnemyMovementType.Straight, null, eSteamPile,
            obj => obj.GetComponent<EnemyController>().guaranteedFirstWeapon = true);
        GameObject sawyer = Enemy("鎖鋸の機械工", "dwarf_sawyer", "Profile_DwarfSawyer", EnemyClass.C, 110f, 0.7f, 11f, 18, 6f, EnemyMovementType.Charge, null, eChainsaw);
        GameObject ventWorker = Enemy("噴出口の機械工", "dwarf_steam_vent", "Profile_DwarfSteamVent", EnemyClass.C, 85f, 0.5f, 9f, 18, 6f, EnemyMovementType.KeepDistance, null, eSteamVent);
        GameObject clockmaker = Enemy("ゼンマイ技師", "dwarf_clockmaker", "Profile_DwarfClockmaker", EnemyClass.C, 70f, 0.5f, 9f, 18, 4f, EnemyMovementType.KeepDistance, eClockwork, null);
        GameObject hookHunter = Enemy("鉤縄の狩人", "elf_hook_hunter", "Profile_ElfHookHunter", EnemyClass.C, 45f, 0.65f, 10f, 16, 1f, EnemyMovementType.KeepDistance, eGrapple, null);
        GameObject trapper = Enemy("罠師", "elf_trapper", "Profile_ElfTrapper", EnemyClass.C, 50f, 0.6f, 10f, 16, 1f, EnemyMovementType.KeepDistance, eFrostMine, null);
        GameObject electrician = Enemy("電工", "elf_electrician", "Profile_ElfElectrician", EnemyClass.C, 45f, 0.55f, 11f, 18, 1f, EnemyMovementType.KeepDistance, eCoil, null);
        GameObject rodTech = Enemy("避雷針の技師", "elf_lightning_rod", "Profile_ElfLightningRod", EnemyClass.C, 60f, 0.55f, 9f, 18, 2f, EnemyMovementType.KeepDistance, null, eLightningRod);

        // ━━━ スキルの敵（スキルは下の Skills で持たせる）━━━
        GameObject engineer = Enemy("機関士", "dwarf_engineer", "Profile_DwarfEngineer", EnemyClass.C, 80f, 0.55f, 10f, 18, 5f, EnemyMovementType.KeepDistance, null, null);
        GameObject puppeteer = Enemy("人形技師", "dwarf_puppeteer", "Profile_DwarfPuppeteer", EnemyClass.C, 75f, 0.5f, 9f, 18, 5f, EnemyMovementType.KeepDistance, null, null);
        GameObject pilot = Enemy("偵察機乗り", "human_scout_pilot", "Profile_ScoutPilot", EnemyClass.C, 50f, 0.55f, 9f, 16, 1f, EnemyMovementType.KeepDistance, null, null);
        GameObject snowScout = Enemy("雪原の斥候", "elf_snow_scout", "Profile_ElfSnowScout", EnemyClass.C, 45f, 0.7f, 9f, 16, 1f, EnemyMovementType.KeepDistance, null, null);
        GameObject recoilGunner = Enemy("反動砲の砲手", "human_recoil_gunner", "Profile_RecoilGunner", EnemyClass.C, 70f, 0.5f, 10f, 18, 3f, EnemyMovementType.KeepDistance, null, null);
        GameObject orbitTech = Enemy("軌道技師", "elf_orbit_engineer", "Profile_ElfOrbitEngineer", EnemyClass.C, 50f, 0.55f, 9f, 18, 1f, EnemyMovementType.KeepDistance, null, null);

        // ━━━ 動物（少なめ）━━━
        GameObject snowWolf = Enemy("雪狼", "snow_wolf", "Profile_SnowWolf", EnemyClass.C, 75f, 0.95f, 10f, 10, 2f, EnemyMovementType.Charge, null, null);
        GameObject polarBear = Enemy("白熊", "polar_bear", "Profile_PolarBear", EnemyClass.C, 160f, 0.6f, 14f, 16, 5f, EnemyMovementType.Straight, null, null,
            obj => Big(obj, 0.4f));

        // ━━━ 中ボス・ボス ━━━
        GameObject captain = Enemy("砲兵隊長", "human_artillery_captain", "Profile_ArtilleryCaptain", EnemyClass.B, 380f, 0.5f, 15f, 70, 5f, EnemyMovementType.KeepDistance, eLongRifle, null,
            obj => { Big(obj, 0.4f); Hold(obj, goggles); });
        GameObject chiefEngineer = Enemy("機関長", "dwarf_chief_engineer", "Profile_ChiefEngineer", EnemyClass.B, 420f, 0.55f, 16f, 70, 10f, EnemyMovementType.Straight, null, eGreatPile,
            obj => Big(obj, 0.42f));
        GameObject queen = Enemy("科学の女王", "elf_science_queen", "Profile_ScienceQueen", EnemyClass.A, 560f, 0.45f, 16f, 140, 4f, EnemyMovementType.KeepDistance, eDischarge, null,
            obj => { Big(obj, 0.44f); Hold(obj, spareGear); });
        GameObject prince = Enemy("エルフの王子", "elf_prince", "Profile_ElfPrince", EnemyClass.A, 600f, 0.75f, 16f, 140, 5f, EnemyMovementType.Straight, null, eTwinSwords,
            obj => Big(obj, 0.44f));
        SetPortrait("Profile_ScienceQueen", $"{A}/story/portraits/elf_science_queen_portrait.png");
        SetPortrait("Profile_ElfPrince", $"{A}/story/portraits/elf_prince_portrait.png");
        foreach (string p in new[] { "Profile_ArtilleryCaptain", "Profile_ChiefEngineer", "Profile_ScienceQueen", "Profile_ElfPrince" })
            Entrance(p);

        // ━━━ スキル（4章のスキルはまだ無いので、前の章の似たスキルを仮で。奪えない）━━━
        Skills();

        // ━━━ ステージ ━━━
        BuildStages(new Dictionary<string, GameObject>
        {
            ["soldier"] = snowSoldier, ["rifle"] = rifleman, ["gear"] = gearGunner, ["gunner"] = gunner,
            ["mechanic"] = mechanic, ["sawyer"] = sawyer, ["vent"] = ventWorker, ["clock"] = clockmaker,
            ["hook"] = hookHunter, ["trapper"] = trapper, ["electric"] = electrician, ["rod"] = rodTech,
            ["engineer"] = engineer, ["puppet"] = puppeteer, ["pilot"] = pilot, ["scout"] = snowScout,
            ["recoil"] = recoilGunner, ["orbit"] = orbitTech, ["wolf"] = snowWolf, ["bear"] = polarBear,
            ["captain"] = captain, ["chief"] = chiefEngineer, ["queen"] = queen, ["prince"] = prince,
        });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("4章を作成しました（武器：" + WeaponFolder + "、敵：" + EnemyFolder + "、ステージ：C4_Stage01〜12）");
    }

    static Sprite Fx(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/{n}.png");

    // ━━━ 武器 ━━━
    static WeaponData Weapon(string id, string sprite, string name, string description, WeaponRarity rarity,
        WeaponElement element, string template, Vector2 scale, System.Action<WeaponData> setup)
    {
        string spritePath = $"{A}/weapons/c4_{sprite}_00.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(spritePath) == null) Debug.LogWarning($"4章：武器の絵がありません：{spritePath}");
        WeaponData w = Chapter0SetupMenu.CreateWeapon($"P4_{id}", template, spritePath, scale,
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
        string file = player.name.Replace("P4_", "E4_");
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

    static void Ranged(WeaponData w, RangedMotion motion, WeaponType type)
    {
        w.moveType = WeaponMoveType.Ranged;
        w.rangedMotion = motion;
        w.weaponType = type;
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

    // 1〜3章と同じ上がり方：基礎攻撃力はレベルごとに4割、攻撃参照率は1割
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

    // 4章の項目を全部0に戻す（武器ごとに、使う物だけを入れ直す）
    static void Clear4(WeaponData w)
    {
        w.pullDistance = 0f; w.pierceBehind = 0f; w.steamBurstRadius = 0f;
        w.rampPerHit = 0f; w.grindSeconds = 0f; w.grindDamageRate = 0.25f;
        w.ramCollisionRate = 0f; w.lightningJumps = 0; w.lightningRamp = 0.25f; w.lightningRange = 2.6f; w.lightningReturn = false;
        w.mineTriggerRadius = 0f; w.clockworkSeconds = 0f;
        w.ventMinBullets = 0; w.rodAbsorbCount = 0; w.rodPullRadius = 2.2f;
        w.alchemyBurstRadius = 0f; w.alchemyBurstRate = 1.5f;
    }

    // 武器の絵そのものを弾にする（練習の弓の矢をひな形に、見た目だけ武器の絵。もうあれば絵と大きさだけ入れ直す）
    static void Thrown(WeaponData w, string name, float scale)
    {
        if (w == null || w.weaponSprite == null) return;
        string path = $"Assets/Prefab/Projectile/{name}.prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        GameObject obj;
        if (exists) obj = PrefabUtility.LoadPrefabContents(path);
        else
        {
            WeaponData template = AssetDatabase.LoadAssetAtPath<WeaponData>(Chapter0SetupMenu.RangedTemplate);
            if (template == null || template.projectilePrefab == null) return;
            obj = Object.Instantiate(template.projectilePrefab);
            obj.name = name;
        }
        Vector2 s = w.weaponScale * WeaponBase.SizeMultiplier * scale;
        obj.transform.localScale = new Vector3(s.x, s.y, 1f);
        SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) { sr.sprite = w.weaponSprite; sr.drawMode = SpriteDrawMode.Simple; }
        BoxCollider2D box = obj.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            Vector2 size = w.weaponSprite.bounds.size;
            float side = Mathf.Max(size.x, size.y) * 0.7f;
            box.size = new Vector2(side, side);
            box.offset = Vector2.zero;
        }
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        if (exists) PrefabUtility.UnloadPrefabContents(obj); else Object.DestroyImmediate(obj);
        w.projectilePrefab = prefab;
        EditorUtility.SetDirty(w);
    }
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
    static GameObject Enemy(string name, string art, string profile, EnemyClass cls, float hp, float speed, float power, int gold, float defense,
        EnemyMovementType movement, WeaponData ranged, WeaponData melee, System.Action<GameObject> extra = null)
    {
        System.Action<GameObject> all = obj =>
        {
            EnemyController ec = obj.GetComponent<EnemyController>();
            if (ec != null) ec.defensePower = defense;
            extra?.Invoke(obj);
        };
        if (AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/enemies/{art}/{art}_00.png") == null)
            Debug.LogWarning($"4章：敵の絵がありません：{A}/enemies/{art}/{art}_00.png");
        string profilePath = EnsureProfile(profile, name, cls);
        Chapter0SetupMenu.CreateEnemy(name, $"{A}/enemies/{art}/{art}_00.png", null, profilePath,
            hp, speed, power, gold, movement, ranged, melee, all);
        Refresh(name, hp, speed, power, gold, movement, ranged, melee, all);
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
        EnemyWeapon rw = root.GetComponent<EnemyWeapon>();
        if (rw != null && ranged != null) rw.weaponData = ranged;
        else if (rw != null) Object.DestroyImmediate(rw);
        else if (ranged != null) Debug.LogWarning($"4章：{name} に遠距離の武器を付けられません（Prefab を消して作り直す）");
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

    static string EnsureProfile(string file, string jobName, EnemyClass cls)
    {
        string path = $"{StoryData}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<EnemyProfile>(path) == null)
        {
            if (!AssetDatabase.CopyAsset($"{StoryData}/Profile_Farmer.asset", path)) return path;
            EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
            p.jobName = jobName;
            p.portrait = null;
            p.memos = new List<EnemyMemo> { new EnemyMemo { fromChapter = 4, text = "【仮】蒸気機関の雪国に暮らす者" } };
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

    // ━━━ スキル（仮）━━━
    //   4章のスキル8つ（過熱炉・ボイラー人形・偵察機・吹雪の帳・反動砲・軌道拡張機・大実験・写し身の突撃）を作るまで、
    //   前の章の似たスキルを持たせておく。奪えない（奪うと前の章のスキルが手に入ってしまうため）。
    //   雪狼・白熊は1章のスキルそのもの（本物。奪える）
    static void Skills()
    {
        const string S1 = "Assets/Resources/SkillData/Chapter1", S2 = "Assets/Resources/SkillData/Chapter2", S3 = "Assets/Resources/SkillData/Chapter3";
        GiveSkill("機関士", $"{S3}/Reforge_Data.asset", 0f, 12f, 3f);              // 過熱炉 → 鍛え直し
        GiveSkill("機関長", $"{S3}/Reforge_Data.asset", 0f, 12f, 4f);
        GiveSkill("人形技師", $"{S3}/Rockfall_Data.asset", 0f, 10f, 3f);           // ボイラー人形 → 落盤
        GiveSkill("偵察機乗り", $"{S3}/GroundRumble_Data.asset", 0f, 10f, 3f);     // 偵察機 → 地鳴り
        GiveSkill("砲兵隊長", $"{S3}/GroundRumble_Data.asset", 0f, 11f, 4f);
        GiveSkill("雪原の斥候", $"{S2}/BubbleGuard_Data.asset", 0f, 14f, 2f);       // 吹雪の帳 → 泡の守り
        GiveSkill("反動砲の砲手", $"{S1}/BoarCharge_Data.asset", 0f, 10f, 3f);      // 反動砲 → 幻猪の突進
        GiveSkill("軌道技師", $"{S1}/Rally_Data.asset", 0f, 14f, 3f);              // 軌道拡張機 → 号令
        GiveSkill("科学の女王", $"{S2}/LightArrowRain_Data.asset", 0f, 13f, 4f);    // 大実験 → 光矢の雨
        GiveSkill("エルフの王子", $"{S2}/SplitImage_Data.asset", 0f, 16f, 6f);      // 写し身の突撃 → 分身
        GiveSkill("雪狼", $"{S1}/Howl_Data.asset", 0.15f, 15f, 2f);                // 本物：遠吠え
        GiveSkill("白熊", $"{S1}/BearRage_Data.asset", 0.15f, 18f, 3f);            // 本物：荒熊の怒り
    }

    // 狙い方（targetType）・発動のしかたは、そのスキルを前の章で持っている敵からそのまま写す
    static void GiveSkill(string enemy, string skillPath, float steal, float cooldown, float firstUse)
    {
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(skillPath);
        if (data == null) { Debug.LogWarning($"4章：仮のスキルが見つかりません：{skillPath}（先に前の章を作成）"); return; }
        string path = $"{EnemyFolder}/{enemy}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;

        EnemySkillSlot model = FindSlot(data);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        if (skills == null) skills = root.AddComponent<EnemySkillController>();
        skills.skillSlots.Clear();   // 仮のスキルは1つだけ（入れ替えた時に古い物が残らないように）
        skills.skillSlots.Add(new EnemySkillSlot
        {
            skillData = data,
            stealChance = steal,
            targetType = model != null ? model.targetType : SkillTargetType.Self,
            triggerType = model != null ? model.triggerType : SkillTriggerType.Cooldown,
            activationRate = model != null ? model.activationRate : 0.9f,
            cooldownOverride = cooldown,
            firstUseDelay = firstUse,
            level = 1,
            projectileSpeedScale = 1f,
        });
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static EnemySkillSlot FindSlot(SkillData data)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EnemyFolder }))
        {
            GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            EnemySkillController c = g != null ? g.GetComponent<EnemySkillController>() : null;
            if (c == null || c.skillSlots == null) continue;
            EnemySkillSlot s = c.skillSlots.Find(x => x != null && x.skillData == data);
            if (s != null && s.stealChance > 0f) return s;   // 4章の仮の物（奪えない）ではなく、元の章の敵の物
        }
        return null;
    }

    // ━━━ ステージ ━━━
    //   難しさ：MASTER_PLAN の表（HP 5.7→6.6・ボス 6.7、攻撃 2.6→2.85・ボス 2.75）。1ステージ約18体、出る間隔は3体／7秒くらい
    //   陣形：Wave の敵に前衛（Fr）・中衛（Mi）・後衛（Bk）を付ける。付けない敵（N）は今まで通り1体ずつ出る
    static void BuildStages(Dictionary<string, GameObject> e)
    {
        ContinentData continent = AssetDatabase.LoadAssetAtPath<ContinentData>(ContinentPath);
        if (continent == null) { Debug.LogError($"4章の大陸データが見つかりません：{ContinentPath}"); return; }

        GroundLayerSet gSnow = Layers("Snowfield", 1401, "ground_snowfield");
        GroundLayerSet gTown = Layers("SteamTown", 1402, "ground_steam_town");
        GroundLayerSet gRail = Layers("Railway", 1403, "ground_railway");
        GroundLayerSet gFactory = Layers("Factory", 1404, "ground_factory");
        GroundLayerSet gLab = Layers("Laboratory", 1405, "ground_laboratory");

        string snow = $"{A}/objects_snowfield", town = $"{A}/objects_steam_town", rail = $"{A}/objects_railway",
               factory = $"{A}/objects_factory", lab = $"{A}/objects_laboratory";
        GroundObjectSet oSnow = Objects("Snowfield", 2401, 0.2f, new[] { snow },
            "c4_snowfield_pine", "c4_snowfield_boulder", "c4_snowfield_rock", "c4_snowfield_fence", "c4_snowfield_lamp_post",
            "c4_snowfield_cart", "c4_snowfield_snow_pile");
        GroundObjectSet oTown = Objects("SteamTown", 2402, 0.18f, new[] { town },
            "c4_steam_town_chimney", "c4_steam_town_street_lamp", "c4_steam_town_crates", "c4_steam_town_pressure_tank",
            "c4_steam_town_gear_sign", "c4_steam_town_house", "c4_steam_town_pipe_junction");
        GroundObjectSet oRail = Objects("Railway", 2403, 0.18f, new[] { rail },
            "c4_railway_signal_post", "c4_railway_water_tower", "c4_railway_coal_pile", "c4_railway_snow_rock",
            "c4_railway_sleeper_stack", "c4_railway_pine", "c4_railway_switch_lever");
        GroundObjectSet oFactory = Objects("Factory", 2404, 0.18f, new[] { factory },
            "c4_factory_boiler", "c4_factory_conveyor", "c4_factory_crane", "c4_factory_iron_plates",
            "c4_factory_toolbox_cart", "c4_factory_giant_gear", "c4_factory_furnace");
        GroundObjectSet oLab = Objects("Laboratory", 2405, 0.18f, new[] { lab },
            "c4_laboratory_tesla_coil", "c4_laboratory_glass_tank", "c4_laboratory_lab_desk", "c4_laboratory_crystal_pillar",
            "c4_laboratory_cable_spool", "c4_laboratory_broken_capsule", "c4_laboratory_telescope");
        Tune(oSnow, "c4_snowfield_pine", 2f, 1.8f, 0.2f);
        Tune(oTown, "c4_steam_town_house", 1.0f, 2.4f, 0.3f);
        Tune(oRail, "c4_railway_water_tower", 0.8f, 2.4f, 0.3f);
        Tune(oFactory, "c4_factory_boiler", 1.0f, 2.2f, 0.3f);
        Tune(oFactory, "c4_factory_crane", 0.8f, 2.4f, 0.3f);
        Tune(oLab, "c4_laboratory_tesla_coil", 1.0f, 2.2f, 0.3f);

        GameObject P(string key) => e.TryGetValue(key, out GameObject g) ? g : null;
        (GameObject, int, FormationRank) F(string key, int count, FormationRank rank) => (P(key), count, rank);

        List<StageData> stages = new List<StageData>
        {
            Stage(1, "吹雪の雪原", "国境の雪原。盾を構えた兵が前に並び、その後ろから銃兵が撃ってくる。初めての陣形。", "ch4_blizzard_field", gSnow, oSnow, new Vector2(0.30f, 0.30f), 5.7f, 2.6f, st =>
            {
                // ★ 雪原の兵を初めて倒すと、鉄の大盾を必ず奪える（3章で取り逃した人向け）
                Wave(st, "雪原", 2.4f, 0.45f, 1, F("wolf", 3, N), F("soldier", 2, N));
                Wave(st, "盾と銃", 2.4f, 0.45f, 1, F("soldier", 2, Fr), F("rifle", 2, Bk), F("wolf", 2, N));
                Wave(st, "国境の柵", 2.3f, 0.5f, 2, F("soldier", 3, Fr), F("rifle", 2, Bk), F("gear", 1, Mi), F("wolf", 1, N));
            }, st => Piece(st, $"{snow}/c4_snowfield_fence_00.png", 1.8f, 3.0f)),
            Stage(2, "凍った運河", "氷の張った運河と跳ね橋。杭打ち機を持つ機械工が、盾の陰の銃兵ごと崩しにかかる。", "ch4_frozen_canal", gSnow, oSnow, new Vector2(0.50f, 0.25f), 5.8f, 2.62f, st =>
            {
                // ★ 機械工を初めて倒すと、蒸気杭打ち機を必ず奪える
                Wave(st, "運河の岸", 2.4f, 0.45f, 1, F("mechanic", 2, N), F("wolf", 2, N), F("gear", 1, N));
                Wave(st, "跳ね橋", 2.4f, 0.45f, 1, F("soldier", 2, Fr), F("gear", 1, Mi), F("rifle", 2, Bk), F("mechanic", 1, N));
                Wave(st, "氷の上", 2.3f, 0.5f, 2, F("mechanic", 2, Fr), F("soldier", 1, Fr), F("gunner", 1, Mi), F("rifle", 2, Bk));
            }),
            Stage(3, "蒸気の街の門", "歯車の門と煙突。蒸気の弁を3つ壊せ。壊すと蒸気が噴き出して周りを押し返す。", "ch4_city_gate", gTown, oTown, new Vector2(0.32f, 0.47f), 5.9f, 2.64f, st =>
            {
                Wave(st, "門の前", 2.4f, 0.45f, 1, F("soldier", 2, Fr), F("pilot", 1, Bk), F("gear", 2, Mi));
                Wave(st, "見張り", 2.4f, 0.45f, 1, F("mechanic", 2, Fr), F("pilot", 1, Bk), F("rifle", 1, Bk), F("wolf", 1, N));
                // ★ 勝利条件：蒸気の弁を3つ壊せ（敵を全部倒しても終わらない）
                WaveData w = Wave(st, "蒸気の弁", 2.6f, 0.4f, 1, F("soldier", 2, Fr), F("gear", 2, Mi), F("pilot", 1, Bk), F("rifle", 1, Bk));
                Destroy(w, "蒸気の弁", false,
                    Target(Fx("steam_valve"), Fx("steam_valve_broken"), -2.0f, 3.4f, 140f, 3f, 1.8f, 40f),
                    Target(Fx("steam_valve"), Fx("steam_valve_broken"), 0.2f, 4.6f, 140f, 3f, 1.8f, 40f),
                    Target(Fx("steam_valve"), Fx("steam_valve_broken"), 2.2f, 3.2f, 140f, 3f, 1.8f, 40f));
            }, st => Piece(st, $"{town}/c4_steam_town_chimney_00.png", -2.6f, 6.0f)),
            Stage(4, "歯車の広場", "大きな時計塔の広場。砲兵隊長が砲兵の陣形を率いる。", "ch4_gear_plaza", gTown, oTown, new Vector2(0.33f, 0.62f), 6.0f, 2.66f, st =>
            {
                Wave(st, "広場の口", 2.4f, 0.45f, 1, F("soldier", 2, Fr), F("gunner", 2, Mi), F("rifle", 1, Bk));
                Wave(st, "砲列", 2.3f, 0.5f, 2, F("soldier", 2, Fr), F("gunner", 2, Mi), F("pilot", 1, Bk), F("rifle", 1, Bk));
                WaveData boss = Wave(st, "砲兵隊長", 2.5f, 0.4f, 1, F("soldier", 2, Fr), F("gunner", 1, Mi), F("captain", 1, Bk));
                Reinforce(boss, 8f, 2, 7f, P("soldier"), P("gunner"), P("rifle"));
            }, st => Piece(st, $"{town}/c4_steam_town_gear_sign_00.png", 0f, 7.5f)),
            Stage(5, "工房通り", "工房が並ぶ通り。人形技師とゼンマイ技師が、機械仕掛けで道をふさぐ。", "ch4_workshop_street", gTown, oTown, new Vector2(0.20f, 0.57f), 6.1f, 2.68f, st =>
            {
                Wave(st, "工房の前", 2.4f, 0.45f, 1, F("clock", 2, N), F("gear", 2, N), F("wolf", 1, N));
                Wave(st, "パイプの下", 2.4f, 0.45f, 1, F("mechanic", 2, Fr), F("clock", 1, Mi), F("puppet", 1, Mi), F("rifle", 1, Bk));
                Wave(st, "からくり", 2.3f, 0.5f, 2, F("mechanic", 2, Fr), F("soldier", 1, Fr), F("clock", 1, Mi), F("puppet", 1, Mi), F("hook", 1, Bk));
            }),
            Stage(6, "雪山の鉄道", "雪山を走る線路と鉄橋。吹雪の中、押し寄せる敵を40秒しのげ。", "ch4_mountain_railway", gRail, oRail, new Vector2(0.58f, 0.58f), 6.2f, 2.7f, st =>
            {
                Wave(st, "線路", 2.4f, 0.45f, 1, F("engineer", 1, Mi), F("mechanic", 2, Fr), F("hook", 1, Bk), F("wolf", 1, N));
                // ★ 勝利条件：40秒間 生き残れ（雪原の斥候が出続ける）
                WaveData w = Wave(st, "吹雪の鉄橋", 2.0f, 0.3f, 1, F("scout", 2, N), F("wolf", 2, N), F("soldier", 1, N), F("hook", 1, N));
                Survive(w, 40f);
                Wave(st, "機関車の前", 2.3f, 0.5f, 2, F("mechanic", 2, Fr), F("engineer", 1, Mi), F("trapper", 1, Mi), F("hook", 1, Bk), F("rifle", 1, Bk));
            }, st => Piece(st, $"{rail}/c4_railway_signal_post_00.png", 2.4f, 4.0f)),
            Stage(7, "凍える工場", "蒸気機関の工場。噴出口と鎖鋸を持つドワーフの、厚い前衛が並ぶ。", "ch4_frozen_factory", gFactory, oFactory, new Vector2(0.78f, 0.55f), 6.3f, 2.72f, st =>
            {
                Wave(st, "ベルトコンベア", 2.4f, 0.45f, 1, F("sawyer", 2, N), F("vent", 1, N), F("gear", 2, N));
                Wave(st, "炉の前", 2.4f, 0.45f, 1, F("sawyer", 2, Fr), F("mechanic", 1, Fr), F("vent", 1, Mi), F("rifle", 1, Bk));
                Wave(st, "厚い前衛", 2.3f, 0.5f, 2, F("sawyer", 2, Fr), F("mechanic", 2, Fr), F("vent", 1, Mi), F("engineer", 1, Mi), F("gunner", 1, Mi));
            }),
            Stage(8, "機関庫", "機関車の並ぶ車庫。機関長が機械工の厚い陣形を率いる。", "ch4_engine_depot", gFactory, oFactory, new Vector2(0.82f, 0.45f), 6.4f, 2.74f, st =>
            {
                Wave(st, "車庫の口", 2.4f, 0.45f, 1, F("mechanic", 2, Fr), F("vent", 1, Mi), F("clock", 1, Mi), F("hook", 1, Bk));
                Wave(st, "機関車の間", 2.3f, 0.5f, 2, F("sawyer", 2, Fr), F("mechanic", 1, Fr), F("engineer", 1, Mi), F("puppet", 1, Mi), F("rifle", 1, Bk));
                WaveData boss = Wave(st, "機関長", 2.5f, 0.4f, 1, F("chief", 1, Fr), F("mechanic", 1, Fr), F("vent", 1, Mi));
                Reinforce(boss, 8f, 2, 7f, P("mechanic"), P("sawyer"), P("engineer"));
            }, st => Piece(st, $"{factory}/c4_factory_giant_gear_00.png", -2.4f, 7.0f)),
            Stage(9, "白熊の峠", "吹雪の峠道。白熊と雪狼が、雪原の斥候と一緒に押し寄せる。", "ch4_polar_pass", gSnow, oSnow, new Vector2(0.83f, 0.75f), 6.45f, 2.76f, st =>
            {
                Wave(st, "峠の入口", 2.4f, 0.45f, 1, F("wolf", 3, N), F("bear", 1, N), F("scout", 1, N));
                Wave(st, "吹雪", 2.4f, 0.45f, 1, F("bear", 1, Fr), F("wolf", 2, Fr), F("trapper", 1, Mi), F("scout", 1, Bk));
                Wave(st, "白熊の群れ", 2.3f, 0.5f, 2, F("bear", 2, Fr), F("wolf", 2, Fr), F("trapper", 1, Mi), F("scout", 1, Bk), F("hook", 1, Bk));
            }),
            Stage(10, "研究所の外壁", "氷の壁と雷の柱。雷の柱を2本壊すまで、後ろの電工が出続ける。", "ch4_lab_wall", gLab, oLab, new Vector2(0.60f, 0.85f), 6.5f, 2.78f, st =>
            {
                Wave(st, "氷の壁", 2.4f, 0.45f, 1, F("rod", 1, Mi), F("soldier", 2, Fr), F("electric", 2, Bk));
                Wave(st, "電工の列", 2.4f, 0.45f, 1, F("mechanic", 2, Fr), F("rod", 1, Mi), F("electric", 2, Bk), F("orbit", 1, Bk));
                // ★ 勝利条件：雷の柱を2本壊せ（壊すまで敵が出続ける）
                WaveData w = Wave(st, "雷の柱", 2.8f, 0.4f, 1, F("soldier", 2, Fr), F("rod", 1, Mi), F("electric", 2, Bk));
                Destroy(w, "雷の柱", true,
                    Target(Fx("lightning_pillar"), Fx("lightning_pillar_broken"), -1.8f, 4.4f, 320f, 6f, 0f, 0f, 1.2f),
                    Target(Fx("lightning_pillar"), Fx("lightning_pillar_broken"), 1.8f, 4.4f, 320f, 6f, 0f, 0f, 1.2f));
            }),
            Stage(11, "実験棟", "ガラスの実験室。今までの敵が全部混ざった総まとめ。", "ch4_experiment_hall", gLab, oLab, new Vector2(0.38f, 0.85f), 6.6f, 2.8f, st =>
            {
                Wave(st, "試験管の間", 2.4f, 0.45f, 1, F("soldier", 2, Fr), F("gear", 1, Mi), F("orbit", 1, Bk), F("electric", 1, Bk));
                Wave(st, "実験台", 2.3f, 0.5f, 2, F("mechanic", 1, Fr), F("sawyer", 1, Fr), F("gunner", 1, Mi), F("recoil", 1, Mi), F("orbit", 1, Bk), F("hook", 1, Bk));
                Wave(st, "総まとめ", 2.2f, 0.5f, 2, F("soldier", 2, Fr), F("mechanic", 1, Fr), F("vent", 1, Mi), F("trapper", 1, Mi), F("rifle", 1, Bk), F("electric", 1, Bk));
            }),
            Stage(12, "女王の研究塔", "塔の頂上の大きな実験装置。科学の女王と、戻ってきたエルフの王子が2人で戦う。", "ch4_research_tower", gLab, oLab, new Vector2(0.50f, 0.93f), 6.7f, 2.75f, st =>
            {
                Wave(st, "塔の階段", 2.4f, 0.45f, 1, F("soldier", 2, Fr), F("rod", 1, Mi), F("electric", 1, Bk), F("orbit", 1, Bk));
                Wave(st, "女王の衛兵", 2.3f, 0.5f, 2, F("mechanic", 2, Fr), F("recoil", 1, Mi), F("trapper", 1, Mi), F("electric", 1, Bk), F("rifle", 1, Bk));
                // 王子が前衛で斬り込み、女王が後ろから撃つ（2人とも倒すとクリア）。片方が倒れるともう片方が強くなるのは仕組みを作ってから
                WaveData boss = Wave(st, "女王と王子", 2.5f, 0.4f, 1, F("prince", 1, Fr), F("queen", 1, Bk));
                Reinforce(boss, 8f, 3, 7f, P("soldier"), P("electric"), P("rifle"));
            }, st => Piece(st, $"{lab}/c4_laboratory_tesla_coil_00.png", -2.6f, 8.0f)),
        };

        continent.stages = stages;
        EditorUtility.SetDirty(continent);
    }

    // 壊す置物
    static WaveObjective Target(Sprite sprite, Sprite broken, float x, float y, float hp, float defense,
        float explodeRadius = 0f, float explodeDamage = 0f, float scale = 1f)
    {
        if (sprite == null) Debug.LogWarning("4章：壊す置物の絵が見つかりません（Assets/assets/effects/ch4）");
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
        string path = $"{GroundData}/Ground_C4_{name}.asset";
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
        string path = $"{GroundData}/Objects_C4_{name}.asset";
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
        string path = $"{StageFolder}/C4_Stage{number:00}_Data.asset";
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        bool isNew = stage == null;
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageData>();
            stage.isUnlocked = number == 1;
            stage.sceneName = "main";
            stage.goldReward = 420;
            stage.deathCoinReward = 8;
            StageData c1 = AssetDatabase.LoadAssetAtPath<StageData>($"{StageFolder}/C1_Stage01_Data.asset");
            if (c1 != null) stage.battleBGM = c1.battleBGM;   // 【仮】BGM は1章の物を借りる
        }
        // 名前・説明・難しさは毎回入れ直す
        stage.stageName = name;
        stage.description = description;
        stage.mapPosition = mapPosition;
        stage.enemyHpScale = hpScale;
        stage.enemyPowerScale = powerScale;
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/UI/Stages/{image}.png");
        if (icon != null) stage.stageImage = icon;
        else Debug.LogWarning($"4章：ステージの絵がありません：Assets/Resources/UI/Stages/{image}.png");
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

    // 陣形つきの Wave：squads は隊の数（rank の付いた敵を、この数の隊に分けて出す）
    static WaveData Wave(StageData stage, string name, float interval, float scroll, int squads,
        params (GameObject prefab, int count, FormationRank rank)[] entries)
    {
        WaveData w = Chapter0SetupMenu.NewWave(name, interval, scroll, false);
        w.enemyEntries.Clear();
        foreach (var e in entries)
            if (e.prefab != null)
                w.enemyEntries.Add(new EnemySpawnEntry { enemyPrefab = e.prefab, count = e.count, rank = e.rank });
        w.formationSquads = Mathf.Max(1, squads);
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
