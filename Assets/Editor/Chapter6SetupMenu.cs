using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static ChapterKit;

// ★ 6章（商人の大陸）の武器・敵・アクセサリ・12ステージを作るメニュー（2026-11-02。案は docs/CHAPTER6_PLAN.md。値は【仮】）
//   武器12：双剣・居合刀・魔導の斧槍・受け流しの小盾・金貨袋・隠し短剣・捕縛の鎖・長槍・双覇の大剣・影の短剣・断罪の鎖枷・螺旋槍
//   仕組み（Battle/Weapons/Chapter6/）：金貨・盾の裏（守りに狙われない）・鎖でつなぐ。ほかは今ある動き
//   【仮】螺旋槍の「3回ごとに手を離れて飛ぶ」は無い。ボス戦の団長の交代は、増援（遅れて出る）で代わりにしている。会長を倒せばクリアは、全員を倒すとクリア
//   敵21：団員10・動物2・幹部4・団長4・会長。アクセサリ8
public static class Chapter6SetupMenu
{
    [MenuItem("Tools/ストーリー/6章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);
    [MenuItem("Tools/ストーリー/6章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("6章を作成", "6章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    static void Create(bool rebuild)
    {
        ChapterKit k = new ChapterKit(6) { rebuildWaves = rebuild, goldReward = 620, deathCoinReward = 10 };
        string Rt = Chapter0SetupMenu.RangedTemplate, Mt = Chapter0SetupMenu.MeleeTemplate, Dt = Chapter0SetupMenu.DefenseMeleeTemplate;

        WeaponData twinSwords = k.Weapon("TwinSwords", "twin_swords", "双剣", "実力主義の団員の双剣。左右交互のとても速い連撃。硬くない1体を早く倒す。", WeaponRarity.C, WeaponElement.Physical, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Attack); Orbit(w, 1.2f, 0.7f, 110f, 160f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.6f, 0.04f, 0.4f, 0.6f);
            Power(w, 8f, 0.18f, 0f); Hits(w, 4); w.slashRadius = 0.7f; Targets(w, 1);
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.04f, 0f), (UniqueEffectType.SlowEnemy, 0.75f, 1f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData iaito = k.Weapon("Iaito", "iaito", "居合刀", "少数精鋭の団員の刀。鞘に納めて待ち、近づいた物理の弾か敵を一閃で斬る。弾なら斬り落とし、敵なら重い一撃。一閃の後は戻りが長い。", WeaponRarity.C, WeaponElement.Physical, Dt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Swing, WeaponType.Defense); Orbit(w, 1.1f, 0.7f, 70f, 100f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.0f, 0.05f, 1.6f, 2.0f);
            Power(w, 34f, 0.7f, 0.3f); Hits(w, 1); w.slashRadius = 1.1f; Targets(w, 2); w.blockMultiplier = 7f; w.hitKnockback = 2f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.06f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            WeaponPersonalityMenu.Crit(w, 0.2f, 2.0f);
        });
        WeaponData halberd = k.Weapon("MagicHalberd", "magic_halberd", "魔導の斧槍", "少数精鋭の魔法剣士の斧槍。魔法の刃で薙ぎ払い、すぐ後ろの敵にも届く。物理の盾をすり抜ける。", WeaponRarity.C, WeaponElement.Magic, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Sweep, WeaponType.Attack); Orbit(w, 1.4f, 0.8f, 75f, 115f, 0.25f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.1f, 1.1f, 1.5f);
            Power(w, 24f, 0.5f, 0.1f); Hits(w, 1); w.slashRadius = 1.3f; Targets(w, 3); w.pierceBehind = 1.5f;
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData buckler = k.Weapon("ParryingBuckler", "parrying_buckler", "受け流しの小盾", "正義の団員の小盾。弾はほとんど防がないが、近接の一撃を受け流してすぐ斬り返す。近接の敵が多い所に強い。", WeaponRarity.C, WeaponElement.Physical, Dt, SquareScale, w =>
        {
            Melee(w, MeleeMotion.Bash, WeaponType.Defense); Orbit(w, 0.9f, 0.6f, 100f, 140f, 0.15f); Shape(w, 1f, 0f); Timing(w, 1.4f, 0.05f, 0.5f, 0.7f);
            Power(w, 16f, 0.35f, 0.1f); Hits(w, 2); w.blockMultiplier = 1.5f; w.slashRadius = 0.8f; w.hitKnockback = 1.5f;
            Engrave(w, (UniqueEffectType.ExtraSlash, 1f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.Reflect, 1f, 0f));
        });
        WeaponData coinBag = k.Weapon("CoinBag", "coin_bag", "金貨袋", "隠密の掏摸の金貨袋。投げて当てるたびにゴールドが手に入る。敵が当てるとゴールドが減る。", WeaponRarity.C, WeaponElement.Physical, ThrowTemplate, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.1f, 2.2f, 80f, 55f, 0.3f); Timing(w, 5.0f, 0.1f, 1.2f, 1.6f);
            Power(w, 14f, 0.3f, 0f); Shot(w, 9f, 400f, 1, 1.2f); w.goldOnHit = 2;
            Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.Bounce, 2f, 0f), (UniqueEffectType.Lifesteal, 0.04f, 0f));
        });
        WeaponData hiddenDagger = k.Weapon("HiddenDagger", "hidden_dagger", "隠し短剣", "隠密の幹部の短剣。投げた短剣が盾の裏に回り込んで刺さる（守りの武器に狙われない）。威力は低い。", WeaponRarity.R, WeaponElement.Physical, ThrowTemplate, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.1f, 2.2f, 85f, 60f, 0.3f); Timing(w, 5.5f, 0.08f, 0.9f, 1.2f);
            Power(w, 12f, 0.3f, 0.3f); Shot(w, 13f, 720f, 1, 0.5f); w.ignoreGuard = true;
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.TripleShot, 1f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData bindingChain = k.Weapon("BindingChain", "binding_chain", "捕縛の鎖", "正義の幹部の鎖。投げて当てた敵と近くの敵をつなぎ、片方へのダメージの半分がもう片方にも入る。", WeaponRarity.R, WeaponElement.Physical, ThrowTemplate, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.3f, 75f, 50f, 0.3f); Timing(w, 5.5f, 0.1f, 1.6f, 2.0f);
            Power(w, 16f, 0.35f, 0.1f); Shot(w, 10f, 300f, 1, 0.8f); w.linkCount = 2; w.linkRatio = 0.5f; w.linkSeconds = 6f;
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Lifesteal, 0.05f, 0f));
        });
        WeaponData longSpear = k.Weapon("LongSpear", "long_spear", "長槍", "少数精鋭の幹部の長槍。とても長い間合いからまっすぐ突く。", WeaponRarity.R, WeaponElement.Physical, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.6f, 0.9f, 60f, 95f, 0.3f); Shape(w, 0.7f, 0f); Timing(w, 3.0f, 0.08f, 0.9f, 1.3f);
            Power(w, 28f, 0.55f, 0.2f); Hits(w, 2); w.slashRadius = 0.8f; Targets(w, 2); w.pierceBehind = 1.2f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData twinGreat = k.Weapon("TwinConquerorGreatswords", "twin_conqueror_greatswords", "双覇の大剣", "実力主義の団長の大剣2本。左右から交互に薙ぎ、1本目で浮かせ2本目で叩き落とす。", WeaponRarity.SR, WeaponElement.Physical, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Sweep, WeaponType.Attack); Orbit(w, 1.5f, 0.85f, 65f, 105f, 0.3f); Shape(w, 1f, 0f); Timing(w, 2.4f, 0.1f, 1.4f, 1.8f);
            Power(w, 40f, 0.75f, 0.3f); Hits(w, 2); w.slashRadius = 1.5f; Targets(w, 6); w.hitKnockback = 2.5f; w.twinStrike = true;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        WeaponData shadowDagger = k.Weapon("ShadowDagger", "shadow_dagger", "影の短剣", "隠密の団長の短剣。盾の裏に回って刺し、刺した敵の影から2本目が出て近くの敵へ飛ぶ。", WeaponRarity.SR, WeaponElement.Physical, ThrowTemplate, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.3f, 85f, 60f, 0.3f); Timing(w, 6.0f, 0.08f, 0.9f, 1.2f);
            Power(w, 22f, 0.45f, 0.4f); Shot(w, 14f, 720f, 1, 0.5f); w.ignoreGuard = true;
            Engrave(w, (UniqueEffectType.Homing, 3f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.TripleShot, 1f, 0f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
            WeaponPersonalityMenu.FromLv1(w, UniqueEffectType.Chain, 1f, 0f);
        });
        WeaponData judgmentChains = k.Weapon("ChainsOfJudgment", "chains_of_judgment", "断罪の鎖枷", "正義の団長の鎖枷。当てた敵と近くの敵を3体までつなぎ、つないだ全員でダメージを分け合う。", WeaponRarity.SR, WeaponElement.Physical, ThrowTemplate, SquareScale, w =>
        {
            Ranged(w, RangedMotion.Throw, WeaponType.Attack); Orbit(w, 1.2f, 2.4f, 70f, 50f, 0.3f); Timing(w, 6.0f, 0.1f, 1.8f, 2.2f);
            Power(w, 24f, 0.5f, 0.2f); Shot(w, 10f, 300f, 1, 1f); w.linkCount = 3; w.linkRatio = 0.6f; w.linkSeconds = 8f;
            Engrave(w, (UniqueEffectType.SlowEnemy, 0.5f, 2f), (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.Lifesteal, 0.06f, 0f));
        });
        WeaponData spiralSpear = k.Weapon("SpiralSpear", "spiral_spear", "螺旋槍", "少数精鋭の団長の槍。突くと螺旋の衝撃が後ろへ抜け、直線上の敵にも当たる（3回ごとに槍が飛ぶ動きは作る途中）。", WeaponRarity.SR, WeaponElement.Physical, Mt, LongScale, w =>
        {
            Melee(w, MeleeMotion.Thrust, WeaponType.Attack); Orbit(w, 1.6f, 0.9f, 60f, 95f, 0.3f); Shape(w, 0.7f, 0f); Timing(w, 3.2f, 0.08f, 1.0f, 1.4f);
            Power(w, 38f, 0.7f, 0.3f); Hits(w, 2); w.slashRadius = 0.9f; Targets(w, 2); w.pierceBehind = 3.5f; w.lineSweep = 3f;
            Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 1.5f), (UniqueEffectType.Lifesteal, 0.08f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
        });
        k.Thrown(coinBag, "Projectile_CoinBag", 0.8f); k.Thrown(hiddenDagger, "Projectile_HiddenDagger", 0.8f); k.Thrown(bindingChain, "Projectile_BindingChain", 0.8f);
        k.Thrown(shadowDagger, "Projectile_ShadowDagger", 0.8f); k.Thrown(judgmentChains, "Projectile_JudgmentChains", 0.8f);

        WeaponData eTwin = k.EnemyCopy(twinSwords), eIai = k.EnemyCopy(iaito), eHalberd = k.EnemyCopy(halberd), eBuckler = k.EnemyCopy(buckler),
            eCoin = k.EnemyCopy(coinBag), eHidden = k.EnemyCopy(hiddenDagger), eBinding = k.EnemyCopy(bindingChain), eLong = k.EnemyCopy(longSpear),
            eTwinGreat = k.EnemyCopy(twinGreat), eShadow = k.EnemyCopy(shadowDagger), eJudgment = k.EnemyCopy(judgmentChains), eSpiral = k.EnemyCopy(spiralSpear);
        WeaponData eGreatsword = Load("Assets/Resources/WeaponData/Chapter2/E2_WardenGreatsword.asset");
        WeaponData eRustle = Load("Assets/Resources/WeaponData/Chapter2/E2_LeafRustleDagger.asset");
        WeaponData eSword = Load("Assets/Resources/WeaponData/Chapter2/E2_SlenderSword.asset");
        WeaponData eBow = Load("Assets/Resources/WeaponData/Chapter1/E1_HuntingBow.asset");

        AccessoryData medal = k.Accessory("MercenaryMedal_Data", "mercenary_medal", "傭兵の勲章", "実力主義の幹部の勲章。武器の攻撃が速くなる【仮：近接だけの効果は後で】", 1, AccessoryEffectType.AttackSpeedUp, new[] { 0.06f, 0.02f, 0.02f, 0.02f, 0.04f });
        AccessoryData hourglass = k.Accessory("Hourglass_Data", "hourglass", "砂時計", "少数精鋭の幹部の砂時計。スキルの待ち時間が短くなる【仮：強化の時間が延びる効果は後で】", 1, AccessoryEffectType.CooldownDown, new[] { 0.05f, 0.02f, 0.02f, 0.02f, 0.04f });
        AccessoryData keyRing = k.Accessory("KeyRing_Data", "key_ring", "鍵束", "隠密の幹部の鍵束。もらえるゴールドが増える【仮：落とし物が増える効果は後で】", 1, AccessoryEffectType.GoldUp, new[] { 0.1f, 0.03f, 0.03f, 0.03f, 0.06f });
        AccessoryData mirror = k.Accessory("MirrorPendant_Data", "mirror_pendant", "鏡のペンダント", "正義の幹部のペンダント。守りが固くなる【仮：弾を跳ね返す効果は後で】", 1, AccessoryEffectType.DefenseUp, new[] { 2f, 1f, 1f, 1f, 2f });
        AccessoryData necklace = k.Accessory("JeweledNecklace_Data", "jeweled_necklace", "宝石の首飾り", "商会の会長の首飾り。最大HPが上がる【仮：最大MPも上がる効果は後で】", 2, AccessoryEffectType.HPUp, new[] { 20f, 8f, 8f, 8f, 16f });
        AccessoryData contract = k.Accessory("Contract_Data", "contract", "契約書", "実力主義の勧誘係の契約書。スキルのMPが減る", 1, AccessoryEffectType.MPCostDown, new[] { 0.08f, 0.03f, 0.03f, 0.03f, 0.06f });
        AccessoryData purse = k.Accessory("MerchantPurse_Data", "merchant_purse", "商人の財布", "正義の金庫番の財布。もらえるゴールドが増える", 1, AccessoryEffectType.GoldUp, new[] { 0.15f, 0.04f, 0.04f, 0.04f, 0.08f });
        AccessoryData luckyCoin = k.Accessory("LuckyCoin_Data", "lucky_coin", "幸運の金貨", "実力主義の博徒の金貨。会心が出やすくなる【仮：会心でゴールドが出る効果は後で】", 1, AccessoryEffectType.CriticalRateUp, new[] { 0.04f, 0.01f, 0.01f, 0.01f, 0.03f });

        EnemyMovementType St = EnemyMovementType.Straight, Kd = EnemyMovementType.KeepDistance, Ch = EnemyMovementType.Charge, Zz = EnemyMovementType.Zigzag;
        GameObject redTwin = k.Enemy("実力主義の双剣の団員", "c6_red_twinblade", "Profile_C6RedTwinblade", EnemyClass.C, 115f, 0.75f, 12f, 22, 3f, Ch, null, eTwin, FirstDrop);
        GameObject redGambler = k.Enemy("実力主義の博徒", "c6_red_gambler", "Profile_C6RedGambler", EnemyClass.C, 90f, 0.6f, 11f, 26, 2f, Kd, null, null, o => Hold(o, luckyCoin));
        GameObject redRecruiter = k.Enemy("実力主義の勧誘係", "c6_red_recruiter", "Profile_C6RedRecruiter", EnemyClass.C, 85f, 0.5f, 10f, 24, 2f, Kd, null, null, o => Hold(o, contract));
        GameObject blueIai = k.Enemy("少数精鋭の居合の団員", "c6_blue_iai", "Profile_C6BlueIai", EnemyClass.C, 110f, 0.65f, 14f, 24, 4f, St, null, eIai);
        GameObject blueSpell = k.Enemy("少数精鋭の魔法剣士", "c6_blue_spellblade", "Profile_C6BlueSpellblade", EnemyClass.C, 105f, 0.65f, 13f, 24, 3f, St, null, eHalberd);
        GameObject blackPick = k.Enemy("隠密の掏摸", "c6_black_pickpocket", "Profile_C6BlackPickpocket", EnemyClass.C, 70f, 0.8f, 10f, 30, 1f, Kd, eCoin, null);
        GameObject blackKnifer = k.Enemy("隠密の短剣使い", "c6_black_knifer", "Profile_C6BlackKnifer", EnemyClass.C, 90f, 0.85f, 12f, 22, 2f, Zz, null, eRustle);
        GameObject whiteShield = k.Enemy("正義の盾の団員", "c6_white_shield", "Profile_C6WhiteShield", EnemyClass.C, 140f, 0.55f, 11f, 22, 8f, St, null, eBuckler);
        GameObject whiteVault = k.Enemy("正義の金庫番", "c6_white_vaultkeeper", "Profile_C6WhiteVaultkeeper", EnemyClass.C, 150f, 0.45f, 10f, 30, 8f, St, null, null, o => Hold(o, purse));
        GameObject whiteDrummer = k.Enemy("正義の鼓手", "c6_white_drummer", "Profile_C6WhiteDrummer", EnemyClass.C, 80f, 0.5f, 9f, 22, 2f, Kd, null, null);
        GameObject dog = k.Enemy("港の番犬", "c6_harbor_dog", "Profile_C6HarborDog", EnemyClass.C, 85f, 1.0f, 11f, 10, 2f, Ch, null, null);
        GameObject seagull = k.Enemy("かもめ", "c6_seagull", "Profile_C6Seagull", EnemyClass.C, 40f, 1.0f, 7f, 8, 1f, Zz, null, null);
        GameObject redOfficer = k.Enemy("実力主義の幹部", "c6_red_officer", "Profile_C6RedOfficer", EnemyClass.B, 420f, 0.7f, 17f, 70, 6f, Ch, null, eGreatsword, o => { Big(o, 0.42f); Hold(o, medal); });
        GameObject blueOfficer = k.Enemy("少数精鋭の幹部", "c6_blue_officer", "Profile_C6BlueOfficer", EnemyClass.B, 360f, 0.7f, 18f, 70, 5f, St, null, eLong, o => { Big(o, 0.4f); Hold(o, hourglass); });
        GameObject blackOfficer = k.Enemy("隠密の幹部", "c6_black_officer", "Profile_C6BlackOfficer", EnemyClass.B, 340f, 0.85f, 17f, 80, 4f, Kd, eHidden, null, o => { Big(o, 0.4f); Hold(o, keyRing); });
        GameObject whiteOfficer = k.Enemy("正義の幹部", "c6_white_officer", "Profile_C6WhiteOfficer", EnemyClass.B, 460f, 0.55f, 16f, 80, 10f, Kd, eBinding, null, o => { Big(o, 0.42f); Hold(o, mirror); });
        GameObject redLeader = k.Enemy("実力主義の団長", "c6_red_leader", "Profile_C6RedLeader", EnemyClass.B, 560f, 0.7f, 20f, 100, 8f, Ch, null, eTwinGreat, o => Big(o, 0.44f));
        GameObject blackLeader = k.Enemy("隠密の団長", "c6_black_leader", "Profile_C6BlackLeader", EnemyClass.B, 440f, 0.9f, 19f, 100, 5f, Kd, eShadow, null, o => Big(o, 0.42f));
        GameObject whiteLeader = k.Enemy("正義の団長", "c6_white_leader", "Profile_C6WhiteLeader", EnemyClass.B, 600f, 0.55f, 18f, 100, 12f, Kd, eJudgment, null, o => Big(o, 0.44f));
        GameObject blueLeader = k.Enemy("少数精鋭の団長", "c6_blue_leader", "Profile_C6BlueLeader", EnemyClass.B, 500f, 0.75f, 21f, 100, 7f, St, null, eSpiral, o => Big(o, 0.44f));
        GameObject master = k.Enemy("商会の会長", "c6_guild_master", "Profile_C6GuildMaster", EnemyClass.A, 700f, 0.3f, 10f, 200, 6f, Kd, null, null, o => { Big(o, 0.46f); Hold(o, necklace); });
        k.Portrait("Profile_C6GuildMaster", "guild_master");
        foreach (string p in new[] { "Profile_C6RedOfficer", "Profile_C6BlackOfficer", "Profile_C6GuildMaster" }) Entrance(p);

        Chapter6SkillsMenu.Build();

        ContinentData continent = k.Continent();
        if (continent == null) return;
        GroundLayerSet gHarbor = k.Layers("Harbor", 1601, "ground_harbor"), gMarket = k.Layers("Market", 1602, "ground_market"), gCanal = k.Layers("Canal", 1603, "ground_canal"),
            gBack = k.Layers("Backstreet", 1604, "ground_backstreet"), gMansion = k.Layers("Mansion", 1605, "ground_mansion");
        GroundObjectSet oHarbor = k.Objects("Harbor", 2601, 0.18f, "harbor"), oMarket = k.Objects("Market", 2602, 0.2f, "market"), oCanal = k.Objects("Canal", 2603, 0.18f, "canal"),
            oBack = k.Objects("Backstreet", 2604, 0.18f, "backstreet"), oMansion = k.Objects("Mansion", 2605, 0.16f, "mansion");
        k.Tune(oHarbor, "harbor", "ship_bow", 0.6f, 2.6f, 0.3f); k.Tune(oHarbor, "harbor", "lighthouse_lamp", 0.8f, 2.4f, 0.3f);
        k.Tune(oMarket, "market", "tavern", 0.8f, 2.6f, 0.3f); k.Tune(oCanal, "canal", "stone_bridge", 0.8f, 2.4f, 0.3f); k.Tune(oCanal, "canal", "narrow_house", 1f, 2.4f, 0.3f);
        k.Tune(oBack, "backstreet", "gallows", 0.6f, 2.6f, 0.3f); k.Tune(oMansion, "mansion", "gold_fountain", 0.6f, 2.6f, 0.3f); k.Tune(oMansion, "mansion", "gold_statue", 0.8f, 2.4f, 0.3f);

        (GameObject, int, FormationRank) F(GameObject g, int c, FormationRank r) => (g, c, r);
        List<StageData> stages = new List<StageData>
        {
            k.Stage(1, "港の桟橋", "船の並ぶ板張りの桟橋。実力主義の団員が双剣で斬りかかる。港の番犬とかもめ。", "harbor_pier", gHarbor, oHarbor, new Vector2(0.50f, 0.15f), 8.0f, 3.2f, st =>
            {
                Wave(st, "桟橋", 2.4f, 0.45f, 1, F(dog, 2, N0), F(seagull, 2, N0), F(redTwin, 2, N0));
                Wave(st, "荷揚げ場", 2.3f, 0.5f, 1, F(redTwin, 3, Fr), F(blackPick, 1, Bk), F(seagull, 2, N0));
                Wave(st, "船着き場", 2.3f, 0.5f, 2, F(redTwin, 3, Fr), F(dog, 2, N0), F(blackPick, 2, Bk));
            }, st => k.Piece(st, "harbor", "mooring_post", 2.2f, 3.0f)),
            k.Stage(2, "魚市場", "屋台の並ぶ市場。少数精鋭の団員が居合で迎え撃ち、博徒が一攫千金を狙う。", "fish_market", gMarket, oMarket, new Vector2(0.35f, 0.25f), 8.1f, 3.22f, st =>
            {
                Wave(st, "市場の入口", 2.4f, 0.45f, 1, F(blueIai, 2, Fr), F(redGambler, 1, Mi), F(seagull, 2, N0));
                Wave(st, "屋台", 2.3f, 0.5f, 1, F(blueIai, 2, Fr), F(redTwin, 2, Fr), F(redGambler, 1, Mi), F(blackPick, 1, Bk));
                Wave(st, "競り", 2.3f, 0.5f, 2, F(blueIai, 3, Fr), F(redGambler, 2, Mi), F(dog, 1, N0), F(blackPick, 1, Bk));
            }),
            k.Stage(3, "倉庫街", "積み荷の並ぶ倉庫。密輸の木箱を4つ壊せ（壊すと金貨が飛び散る）。勧誘係が傭兵を雇う。", "warehouses", gMarket, oMarket, new Vector2(0.65f, 0.28f), 8.2f, 3.25f, st =>
            {
                Wave(st, "倉庫の前", 2.4f, 0.45f, 1, F(redTwin, 2, Fr), F(redRecruiter, 1, Bk), F(blueIai, 1, Fr));
                WaveData w = Wave(st, "密輸の木箱", 2.6f, 0.4f, 1, F(redTwin, 2, Fr), F(redRecruiter, 1, Bk), F(blueSpell, 1, Fr), F(blackPick, 1, Bk));
                Destroy(w, "密輸の木箱", false,
                    k.Target("smuggling_crate", "smuggling_crate_broken", -2.4f, 3.4f, 140f, 3f), k.Target("smuggling_crate", "smuggling_crate_broken", -0.8f, 4.6f, 140f, 3f),
                    k.Target("smuggling_crate", "smuggling_crate_broken", 0.8f, 4.6f, 140f, 3f), k.Target("smuggling_crate", "smuggling_crate_broken", 2.4f, 3.4f, 140f, 3f));
            }, st => k.Piece(st, "market", "warehouse_door", -2.6f, 6.0f)),
            k.Stage(4, "傭兵の酒場", "樽と長机の大きな酒場。実力主義と少数精鋭の幹部が待つ。2人とも倒せ。", "mercenary_tavern", gMarket, oMarket, new Vector2(0.20f, 0.45f), 8.3f, 3.27f, st =>
            {
                Wave(st, "酒場の入口", 2.4f, 0.45f, 1, F(redTwin, 2, Fr), F(blueIai, 2, Fr), F(redGambler, 1, Mi));
                WaveData boss = Wave(st, "二人の幹部", 2.5f, 0.4f, 1, F(redOfficer, 1, Fr), F(blueOfficer, 1, Fr), F(redGambler, 1, Mi));
                Reinforce(boss, 9f, 3, 8f, Nameless, redTwin, blueIai);
            }),
            k.Stage(5, "運河の街", "水路と石橋の街。正義の団員が小盾で受け流し、鼓手が風を送る。魔法剣士の斧槍。", "canal_city", gCanal, oCanal, new Vector2(0.50f, 0.50f), 8.4f, 3.3f, st =>
            {
                Wave(st, "石橋", 2.4f, 0.45f, 1, F(whiteShield, 2, Fr), F(whiteDrummer, 1, Bk), F(seagull, 2, N0));
                Wave(st, "水路", 2.3f, 0.5f, 2, F(whiteShield, 2, Fr), F(blueSpell, 2, Fr), F(whiteDrummer, 1, Bk), F(blackPick, 1, Bk));
                Wave(st, "街の広場", 2.3f, 0.5f, 2, F(blueSpell, 2, Fr), F(whiteShield, 2, Fr), F(whiteDrummer, 2, Bk), F(dog, 1, N0));
            }, st => k.Piece(st, "canal", "stone_bridge", 0f, 7.0f)),
            k.Stage(6, "両替商の通り", "両替商と金貸しの通り。隠密の団員が金貨袋で懐を狙い、短剣使いが忍び寄る。", "money_street", gCanal, oCanal, new Vector2(0.42f, 0.58f), 8.5f, 3.32f, st =>
            {
                Wave(st, "両替商", 2.4f, 0.45f, 1, F(blackPick, 3, Bk), F(blackKnifer, 2, N0));
                Wave(st, "金貸し", 2.3f, 0.5f, 1, F(blackKnifer, 3, N0), F(blackPick, 2, Bk), F(whiteShield, 1, Fr));
                Wave(st, "裏路地", 2.2f, 0.5f, 2, F(blackKnifer, 3, N0), F(blackPick, 2, Bk), F(blueSpell, 1, Fr), F(whiteDrummer, 1, Bk));
            }),
            k.Stage(7, "金庫の地下", "地下の金庫室。正義の金庫番が金の盾で守る。大金庫を壊せ。", "vault_basement", gBack, oBack, new Vector2(0.75f, 0.45f), 8.6f, 3.35f, st =>
            {
                Wave(st, "地下への階段", 2.4f, 0.45f, 1, F(whiteShield, 2, Fr), F(whiteVault, 1, Mi), F(blackPick, 1, Bk));
                WaveData w = Wave(st, "大金庫", 2.6f, 0.4f, 1, F(whiteVault, 2, Mi), F(whiteShield, 2, Fr), F(whiteDrummer, 1, Bk));
                Destroy(w, "大金庫", false, k.Target("vault_door", "vault_door_broken", 0f, 4.6f, 600f, 12f, 0f, 0f, 1.3f));
            }, st => k.Piece(st, "backstreet", "iron_door", -2.6f, 6.0f)),
            k.Stage(8, "裁きの広場", "絞首台のある夜の広場。隠密と正義の幹部が待つ。2人とも倒せ。", "judgment_square", gBack, oBack, new Vector2(0.78f, 0.58f), 8.7f, 3.37f, st =>
            {
                Wave(st, "広場の入口", 2.4f, 0.45f, 1, F(whiteShield, 2, Fr), F(blackKnifer, 2, N0), F(whiteVault, 1, Mi));
                WaveData boss = Wave(st, "二人の幹部", 2.5f, 0.4f, 1, F(whiteOfficer, 1, Mi), F(blackOfficer, 1, Bk), F(whiteShield, 1, Fr));
                Reinforce(boss, 9f, 3, 8f, Nameless, blackKnifer, whiteShield);
            }, st => k.Piece(st, "backstreet", "gallows", 0f, 7.5f)),
            k.Stage(9, "闇市", "灯りの暗い裏通りの市。4つの団の団員が混ざる。", "black_market", gBack, oBack, new Vector2(0.80f, 0.72f), 8.8f, 3.4f, st =>
            {
                Wave(st, "闇市の入口", 2.4f, 0.45f, 1, F(redTwin, 2, Fr), F(blackKnifer, 2, N0), F(redGambler, 1, Mi), F(blackPick, 1, Bk));
                Wave(st, "露店", 2.3f, 0.5f, 2, F(blueIai, 2, Fr), F(whiteShield, 2, Fr), F(whiteVault, 1, Mi), F(whiteDrummer, 1, Bk), F(redRecruiter, 1, Bk));
                Wave(st, "奥の市", 2.2f, 0.5f, 2, F(blueSpell, 2, Fr), F(redTwin, 2, Fr), F(blackKnifer, 2, N0), F(redGambler, 1, Mi), F(blackPick, 1, Bk));
            }),
            k.Stage(10, "商会の庭", "噴水と生け垣の庭。警報の間、60秒しのげ。傭兵が出続ける。", "guild_garden", gMansion, oMansion, new Vector2(0.50f, 0.78f), 8.9f, 3.42f, st =>
            {
                Wave(st, "庭の門", 2.4f, 0.45f, 1, F(whiteShield, 2, Fr), F(blueIai, 1, Fr), F(whiteDrummer, 1, Bk), F(dog, 2, N0));
                WaveData w = Wave(st, "警報", 2.0f, 0.3f, 1, F(redTwin, 1, N0), F(blueIai, 1, N0), F(blackKnifer, 1, N0), F(whiteShield, 1, N0), F(redRecruiter, 1, N0));
                Survive(w, 60f);
                Wave(st, "警報の後", 2.3f, 0.5f, 2, F(blueSpell, 2, Fr), F(whiteVault, 1, Mi), F(blackPick, 2, Bk), F(whiteDrummer, 1, Bk));
            }, st => k.Piece(st, "mansion", "gold_fountain", 0f, 7.5f)),
            k.Stage(11, "宝物庫の回廊", "金銀の飾りの回廊。4つの団の古参の団員。", "treasure_corridor", gMansion, oMansion, new Vector2(0.42f, 0.88f), 9.0f, 3.45f, st =>
            {
                Wave(st, "回廊", 2.4f, 0.45f, 1, F(redTwin, 2, Fr), F(blueIai, 2, Fr), F(whiteDrummer, 1, Bk), F(blackPick, 1, Bk));
                Wave(st, "宝物庫の前", 2.3f, 0.5f, 2, F(whiteShield, 2, Fr), F(blueSpell, 2, Fr), F(whiteVault, 1, Mi), F(redGambler, 1, Mi), F(blackKnifer, 2, N0));
                Wave(st, "古参", 2.2f, 0.5f, 2, F(blueIai, 3, Fr), F(redTwin, 2, Fr), F(whiteDrummer, 2, Bk), F(redRecruiter, 1, Bk), F(blackPick, 1, Bk));
            }),
            k.Stage(12, "会長の大広間", "金の装飾の大広間。商会の会長が後ろで団長を強くし続ける。団長は2人ずつ代わる。", "grand_hall", gMansion, oMansion, new Vector2(0.50f, 0.95f), 9.1f, 3.4f, st =>
            {
                Wave(st, "大広間の衛兵", 2.4f, 0.45f, 1, F(whiteShield, 2, Fr), F(blueIai, 2, Fr), F(whiteDrummer, 1, Bk), F(blackPick, 1, Bk));
                // 会長＋実力主義・少数精鋭の団長。遅れて隠密・正義の団長が加わる【仮：2人ずつの交代は、増援で代わりにしている】
                WaveData boss = Wave(st, "会長と団長", 2.5f, 0.4f, 1, F(redLeader, 1, Fr), F(blueLeader, 1, Fr), F(master, 1, Bk));
                Reinforce(boss, 12f, 3, 10f, Nameless, Nameless, blackLeader, whiteLeader);
            }, st => k.Piece(st, "mansion", "ledger_desk", 0f, 8.0f)),
        };
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("6章を作成しました（C6_Stage01〜12）");
    }
}
