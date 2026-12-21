using System.Collections.Generic;
using System.Linq;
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
// 「2章を作成（Wave も作り直す）」は、全ステージの Wave をこのファイルの物に入れ直す（手で直した Wave は消える。2026-10-29）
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
    const string Chapter0Weapons = "Assets/Resources/WeaponData/Chapter0";
    const float StealChance = 0.2f;
    static bool rebuildWaves;
    // Wave だけを作り直す時（地面・配置物・ステージの名前や大陸の並びには触らない）
    static bool wavesOnly;

    static readonly Vector2 LongScale = Chapter0SetupMenu.LongWeaponScale;
    static readonly Vector2 SquareScale = new Vector2(0.34f, 0.34f);
    // ★ 2026-10-30：魔導書は盾より大きかったので、ひと回り小さく
    static readonly Vector2 BookScale = new Vector2(0.26f, 0.26f);

    [MenuItem("Tools/ストーリー/2章を作成（武器・敵・ステージ）")]
    static void Create() => Create(false);

    [MenuItem("Tools/ストーリー/2章を作成（Wave も作り直す）")]
    static void CreateAndRebuildWaves()
    {
        if (!EditorUtility.DisplayDialog("2章を作成", "2章の全ステージの Wave を作り直します。手で直した Wave は消えます。", "作り直す", "やめる")) return;
        Create(true);
    }

    // ★ 2026-11-15：2章の Wave だけを作り直す（1章と同じ考え方）。武器・敵・地面・ステージの名前や配置物には触らない
    //   （「2章を作成」は武器を古い値に戻してしまうので、敵の出方だけ直したい時はこちらを使う）。
    //   敵は Assets/Prefab/Enemy にある今の prefab を名前で読む
    [MenuItem("Tools/ストーリー/2章の Wave を作り直す（敵の出方の見直し）")]
    static void RebuildWavesOnly()
    {
        if (!EditorUtility.DisplayDialog("2章の Wave を作り直す", "2章の全ステージの Wave と難しさの倍率（敵の HP・攻撃力）を作り直します（武器・敵・地面は変えません）。手で直した Wave・倍率は消えます。", "作り直す", "やめる")) return;
        RebuildWaves();
    }

    static void RebuildWaves()
    {
        Dictionary<string, GameObject> e = new Dictionary<string, GameObject>();
        (string key, string name)[] names =
        {
            ("scout", "エルフの斥候"), ("archer", "エルフの弓兵"), ("magicArcher", "エルフの魔弓手"), ("sword", "エルフの剣士"),
            ("knight", "エルフの騎士"), ("spear", "エルフの槍衛士"), ("healer", "エルフの癒し手"), ("apprentice", "エルフの見習い術士"),
            ("shield", "エルフの盾持ち"), ("barrier", "エルフの障壁番"), ("mage", "エルフの魔術師"), ("sorcerer", "エルフの魔導士"),
            ("falconer", "エルフの鷹匠"), ("captain", "浅瀬の弓長"), ("maiden", "樹の巫女"), ("warden", "守り人"),
            ("prince", "エルフの王子の分身"), ("frog", "蛙"), ("deer", "鹿"), ("hawk", "鷹"), ("stag", "大鹿"),
            ("fox", "狐"), ("rabbit", "野うさぎ"), ("people", "名もなき民"),
        };
        foreach ((string key, string name) in names)
        {
            GameObject prefab = Load(name);
            if (prefab == null) { Debug.LogError($"2章の敵が見つかりません：{name}（Wave は作り直していません）"); return; }
            e[key] = prefab;
        }
        MagicGuardDropOnPrefab();   // ★ 2026-11-15 障壁番が若枝の杖を必ず落とすように（Prefab の値）
        FitEnemiesToWeapons();      // ★ 2026-11-15 間合い・歩く速さを武器に合わせる（Prefab の値）
        rebuildWaves = true;
        wavesOnly = true;
        try
        {
            BuildStages(e);
            AssetDatabase.SaveAssets();
            Debug.Log("2章の Wave を作り直しました（C2_Stage01〜12）");
        }
        finally { rebuildWaves = false; wavesOnly = false; }
    }

    static void Create(bool rebuild)
    {
        rebuildWaves = rebuild;
        Chapter0SetupMenu.EnsureFolder(WeaponFolder);

        // ━━━ 武器 ━━━
        // ★ 2026-11-15 注意：2章の武器の個性（軌道・間隔・射程・威力・振り方・当たる数）は、データ（Assets/Resources/WeaponData/Chapter2/P2_～）に直接入れた。
        //   下の値は古い（名前も 128 本の作り直しの前の物）。このメニューを実行すると古い値に戻るので、実行した後は docs/TEST_CHECKLIST.md その239 の表の値に戻すこと
        // ★ 2026-10-29：2章の武器を作り直した（11個。docs/MASTER_PLAN.md）。画像がまだ無い物は、前の武器の画像を仮に使う（Sprite の2つ目）。
        //   前の武器（葉の弓・細身の剣・葉刃の槍・見習いの杖・若木の杖・葉の障壁・翠の魔導書・王家の細剣）は作らない（RetiredContent。ファイルは残る）
        //   2026-10-29 大剣の薙ぎ払い（MeleeMotion.Sweep）・近衛剣の2体同時（twinStrike）・魔導書の薔薇（bloomFrames → RoseBloom）を作った

        // 近距離・物理：大振りで広く5回当たる。1回は弱い。足止め向き
        WeaponData dagger = Weapon("LeafRustleDagger", SpritePath("leaf_rustle_dagger", "slender_sword"), "葉擦れの短剣",
            "エルフの剣士の短剣。大きく振り、近くの敵を広く5回斬る。1回は弱いが、当てた敵を遅くする（足止め）。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Attack);
                Orbit(w, 1.0f, 0.55f, 150f, 230f, 0.12f); Shape(w, 1f, 0f); Timing(w, 1.7f, 0.05f, 0.8f, 0.95f);
                Power(w, 9f, 0.20f, 0f); Hits(w, 5);   /* ★ 2026-12-15 0.10→0.20（弱すぎた。速い連撃） */ w.slashRadius = 1.25f; Targets(w, 6);   // 多段・広い・弱い
                Engrave(w, (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f),   // 遅くするのは Lv1 から（下の FromLv1）
                    (UniqueEffectType.Lifesteal, 0.04f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 近距離・魔法：騎士の長剣。長く届く突き。貫通と押し出しが強い
        WeaponData knightSword = Weapon("ForestKnightSword", SpritePath("forest_knight_sword", "slender_sword"), "森騎士の長剣",
            "エルフの騎士の長剣。光をまとった突きが遠くまで届き、3体まで突き抜けて強く押し返す（魔法の近接）。", WeaponRarity.C,
            WeaponElement.Magic, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack);
                Orbit(w, 2.0f, 1.0f, 50f, 85f, 0.4f); Shape(w, 0.85f, 6f); Timing(w, 3.2f, 0.1f, 1.0f, 1.4f);
                Power(w, 26f, 0.60f, 0.3f); /* ★ 2026-12-16 20・0.40→26・0.60（大樹薙ぎの大剣の 3 割しかなかった。敵の写しは前のまま：EnemyCopy） */ Hits(w, 1); w.slashRadius = 0.75f; Targets(w, 3); w.hitKnockback = 2.5f;   // 貫通・押し出し
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.65f, 1.5f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 遠距離・物理：短弓。射程は短く、連射が速い。軌道が広い
        WeaponData shortbow = Weapon("TreetopShortbow", SpritePath("treetop_shortbow", "leaf_bow"), "梢の短弓",
            "エルフの斥候の短弓。届く距離は短いが、素早く撃ち続ける。大きく回りながら撃つ。", WeaponRarity.C,
            WeaponElement.Physical, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Draw; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.6f, 2.8f, 115f, 70f, 0.2f); Timing(w, 4.2f, 0.05f, 0.25f, 0.4f); Power(w, 13f, 0.15f, 0f);   // 連射
                w.projectileSpeed = 14f; w.projectileSpinSpeed = 0f; w.burstCount = 1;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.75f, 1.2f), (UniqueEffectType.Penetrate, 1f, 0f),
                    (UniqueEffectType.BulletSizeUp, 1.25f, 0f), (UniqueEffectType.Homing, 2f, 0f));
            });
        // 遠距離・魔法①：杖。いつもそばを小さく回り、遠くへ遅い重い弾を撃ち続ける（守りに弱い）
        WeaponData staff = Weapon("MistletoeStaff", SpritePath("mistletoe_staff", "apprentice_staff"), "宿木の杖",
            "エルフの見習い術士の杖。いつもそばに浮き、遠くの敵へ遅く重い魔法の弾を撃ち続ける。魔法の弾は物理の盾では消せない。", WeaponRarity.C,
            WeaponElement.Magic, MagicTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Cast; w.weaponType = WeaponType.Attack;
                Orbit(w, 0.7f, 0.85f, 70f, 50f, 0.3f); Timing(w, 7.0f, 0.1f, 0.5f, 0.75f); Power(w, 24f, 0.35f, 0.1f);   // 狭い軌道・長い射程
                w.projectileSpeed = 4f; w.burstCount = 1;   // 遅い弾（守りに消されやすい）
                Engrave(w, (UniqueEffectType.BulletSizeUp, 1.3f, 0f), (UniqueEffectType.SlowEnemy, 0.7f, 2f),
                    (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.Explosion, 1.2f, 0f));
            });
        // 遠距離・魔法②：普通の弓の魔法版。少し火力高め・連射は控えめ（前の世界樹の弓を直した）
        WeaponData worldtreeBow = Weapon("WorldTreeBow", SpritePath("worldtree_bow", null), "世界樹の弓",
            "世界樹の枝から育った弓。光の矢を放つ（魔法の弓。1本が少し重い）。", WeaponRarity.C,
            WeaponElement.Magic, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Draw; w.weaponType = WeaponType.Attack;
                Orbit(w, 1.1f, 2.6f, 95f, 55f, 0.25f); Timing(w, 6.5f, 0.1f, 1.0f, 1.4f); Power(w, 30f, 0.45f, 0.1f);
                w.projectileSpeed = 14f; w.projectileSpinSpeed = 0f; w.burstCount = 1;
                Engrave(w, (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.Penetrate, 1f, 0f),
                    (UniqueEffectType.SlowEnemy, 0.7f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
            });
        // 近距離・魔法の守り：魔法の宿った短剣。斬って、近づく魔法の弾を打ち消す（物理の弾は通す）
        WeaponData wardDagger = Weapon("LeafWardDagger", SpritePath("leaf_ward_dagger", "leaf_barrier"), "葉守りの短剣",
            "エルフの障壁番の短剣。魔法が宿り、近づく魔法の弾を斬って打ち消す（物理の弾は通す）。", WeaponRarity.C,
            WeaponElement.Magic, Chapter0SetupMenu.DefenseMeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Swing, WeaponType.Defense);
                Orbit(w, 0.9f, 0.7f, 90f, 120f, 0.2f); Shape(w, 1f, 0f); Timing(w, 1.6f, 0.05f, 0.5f, 0.8f);
                Power(w, 12f, 0.4f, 0f); Hits(w, 2); w.blockMultiplier = 5f; w.slashRadius = 0.8f;
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.Lifesteal, 0.05f, 0f),
                    (UniqueEffectType.DefenseDown, 0.3f, 3f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // 遠距離・魔法の守り：魔導書。速い種を敵の弾へ飛ばして打ち消す。弾へのダメージ5倍。敵へはとても弱い
        //   ★ 2026-10-29 当たった所で種が止まり、薔薇が咲いて障壁と続けて効くダメージの範囲を残す（RoseBloom。3秒・半径1）
        WeaponData grimoire = Weapon("BloomSeedGrimoire", SpritePath("bloom_seed_grimoire", "emerald_grimoire"), "咲き種の魔導書",
            "樹の巫女の魔導書。種を山なりに投げ、自分の少し前に落とす。落ちた所に薔薇が咲き、3秒の間、魔法の弾を防ぎ、中の敵を少しずつ傷つける。", WeaponRarity.R,
            WeaponElement.Magic, MagicTemplate, BookScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Cast; w.weaponType = WeaponType.Defense;
                w.motionStyle = WeaponMotionStyle.SeedSow;   // ★ 2026-12-15 ページの上で種が芽吹き、指で弾くように放つ
                // ★ 2026-10-29：強すぎたので連射を遅く（1回の間隔 1.1秒 → 2.9秒）
                Orbit(w, 1.1f, 2.4f, 85f, 55f, 0.3f); Timing(w, 5.5f, 0.1f, 1.2f, 1.6f); Power(w, 10f, 0.12f, 0f);   // 弱い
                w.blockMultiplier = 5f;   // 弾へは5倍
                w.projectileSpeed = 12f; w.burstCount = 1;
                string rose = $"{A}/effects/bloom_rose";
                w.bloomFrames = new[] { "bloom_00", "bloom_01", "bloom_02", "bloom_03", "bloom_04" }
                    .Select(n => AssetDatabase.LoadAssetAtPath<Sprite>($"{rose}/{n}.png")).Where(x => x != null).ToArray();
                w.bloomRing = AssetDatabase.LoadAssetAtPath<Sprite>($"{rose}/ring.png");
                w.bloomPetals = new[] { "petal_00", "petal_01", "petal_02" }
                    .Select(n => AssetDatabase.LoadAssetAtPath<Sprite>($"{rose}/{n}.png")).Where(x => x != null).ToArray();
                w.bloomDuration = 3f; w.bloomRadius = 1f; w.bloomDamageRate = 0.2f;
                w.arcShot = true; w.arcRadius = 1f;   // ★ 2026-12-15 曲射：自分の少し前に種を落として薔薇を置く（敵の樹の巫女は今まで通り：EnemyCopy）
                if (w.bloomFrames.Length == 0) Debug.LogWarning($"2章：薔薇の絵が見つかりません（{rose}）。咲き種の魔導書の薔薇は咲きません");
                Engrave(w, (UniqueEffectType.SlowEnemy, 0.6f, 2f), (UniqueEffectType.Homing, 3f, 0f),
                    (UniqueEffectType.Explosion, 1.2f, 0f), (UniqueEffectType.BulletSizeUp, 1.4f, 0f));
            });
        // 中ボス：精巧な長弓。魔法の、高火力・低頻度・長射程（門番の槍の魔法版）。前の長弓のファイルを使う
        WeaponData longbow = Weapon("Longbow", SpritePath("longbow", null), "星穿ちの長弓",
            "浅瀬の弓長の精巧な長弓。遠くの1体へ、重い光の矢を放つ（魔法）。", WeaponRarity.R,
            WeaponElement.Magic, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Draw; w.weaponType = WeaponType.Attack;
                w.motionStyle = WeaponMotionStyle.StarBow;
                // ★ 2026-12-15 弦をコードで描く（1 章の弓と同じ。持った絵は弦を消した c2_longbow_nostring・持ち物の絵は弦のあるまま）
                Sprite noString = AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/weapons/c2_longbow_nostring.png");
                if (noString != null) { w.weaponSprite = noString; w.bowString = true; }   // ★ 2026-12-15 満月に引き絞り、星の光・狙いの線 → 弓が反る。星屑の尾
                Orbit(w, 1.3f, 2.8f, 55f, 35f, 0.5f); Timing(w, 7.4f, 0.15f, 1.6f, 2.2f); Power(w, 34f, 1.1f, 0.3f);   // 長射程・単体の重撃
                w.projectileSpeed = 15f; w.projectileSpinSpeed = 0f; w.burstCount = 1;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.6f, 2f),
                    (UniqueEffectType.Homing, 2f, 0f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
            });
        // 中ボス：精巧な大剣。多くの敵へ重く当たる、高火力・低頻度。前の守り人の大剣のファイルを使う
        //   ★ 2026-10-29 薙ぎ払いの動き（MeleeMotion.Sweep）
        WeaponData greatsword = Weapon("WardenGreatsword", SpritePath("warden_greatsword", null), "大樹薙ぎの大剣",
            "守り人の精巧な大剣。遅いが、広く8体までを重く薙ぎ払う。", WeaponRarity.R,
            WeaponElement.Physical, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Sweep, WeaponType.Attack);
                w.motionStyle = WeaponMotionStyle.TreeCleave;   // ★ 2026-12-15 担いで踏ん張り → 大きく薙ぐ → 地面に食い込み、引き抜く
                Orbit(w, 1.7f, 0.85f, 55f, 95f, 0.4f); Shape(w, 0.85f, 10f); Timing(w, 2.6f, 0.12f, 1.8f, 2.3f);
                Power(w, 40f, 0.85f, 0.3f); Hits(w, 1); w.slashRadius = 1.6f; Targets(w, 8);   // 一撃高火力・広い
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.5f, 2f),
                    (UniqueEffectType.Lifesteal, 0.1f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });
        // ボス：王族の弓。矢ではなく、とても速い閃光（見てから防ぐのが難しい）
        WeaponData royalBow = Weapon("DawnlightRoyalBow", SpritePath("dawnlight_royal_bow", "worldtree_bow"), "曙光の王弓",
            "エルフの王族の弓。矢ではなく、とても速い閃光を放つ（魔法）。", WeaponRarity.SR,
            WeaponElement.Magic, Chapter0SetupMenu.RangedTemplate, LongScale, w =>
            {
                w.moveType = WeaponMoveType.Ranged; w.rangedMotion = RangedMotion.Draw; w.weaponType = WeaponType.Attack;
                // ★ 2026-12-15 矢を持たずに引くと光の矢ができる → 放つと弦が震える。弦はコードで描く（持った絵は弦を消した c2_dawnlight_royal_bow_nostring）
                w.motionStyle = WeaponMotionStyle.DawnBow;
                Sprite noStringRoyal = AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/weapons/c2_dawnlight_royal_bow_nostring.png");
                if (noStringRoyal != null) { w.weaponSprite = noStringRoyal; w.bowString = true; }
                w.attackSprite = null;   // ★ 2026-12-15 引き絞る間だけ別の弓（聖樹穿ちの引いた絵・向きが逆）に替わっていた
                Sprite lightArrow = AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/weapons/v2/ch2_leaf_bow_bullet_light_arrow.png");   // 構えの光の矢の絵（金色に光らせる）
                if (lightArrow != null) w.partSprites = new[] { lightArrow };
                Orbit(w, 1.2f, 2.7f, 90f, 50f, 0.3f); Timing(w, 7.5f, 0.08f, 0.9f, 1.3f); Power(w, 30f, 0.9f, 0.15f);   // ★ 2026-12-15 0.5→0.9（測ると SR なのに 2 章の C より弱かった）
                w.projectileSpeed = 30f; w.projectileSpinSpeed = 0f; w.burstCount = 1;   // とても速い
                Engrave(w, (UniqueEffectType.Penetrate, 1f, 0f), (UniqueEffectType.DefenseDown, 0.4f, 3f),
                    (UniqueEffectType.SlowEnemy, 0.65f, 1.5f), (UniqueEffectType.BulletSizeUp, 1.3f, 0f));
            });
        // ボス：近衛の剣。長く届く2本の剣。範囲は狭い
        //   ★ 2026-10-29 2体を同時に狙う（twinStrike。1体しかいない時は2本ともその1体へ）
        WeaponData guardSwords = Weapon("TwinGuardSwords", SpritePath("twin_guard_swords", "royal_rapier"), "対の近衛剣",
            "王族を守る近衛の、対の剣。長く届き、2体を同時に突く（1体しかいない時は2本ともその1体へ）。", WeaponRarity.SR,
            WeaponElement.Magic, Chapter0SetupMenu.MeleeTemplate, LongScale, w =>
            {
                Melee(w, MeleeMotion.Thrust, WeaponType.Attack);
                Orbit(w, 1.9f, 0.95f, 60f, 95f, 0.35f); Shape(w, 0.9f, 4f); Timing(w, 3.0f, 0.08f, 0.9f, 1.2f);
                Power(w, 22f, 0.30f, 0.2f); Hits(w, 1); w.slashRadius = 0.6f; Targets(w, 2);   // 狭い・2体（2本で1回ずつ）
                w.twinStrike = true;
                Engrave(w, (UniqueEffectType.DefenseDown, 0.4f, 3f), (UniqueEffectType.SlowEnemy, 0.7f, 1.5f),
                    (UniqueEffectType.Lifesteal, 0.05f, 0f), (UniqueEffectType.ExtraSlash, 1f, 0f));
            });

        // 前の武器で付けた会心・Lv1 からの刻印を戻す（長弓は会心特化をやめた）
        WeaponPersonalityMenu.Crit(longbow, 0.1f, 2.0f);
        WeaponPersonalityMenu.FromLv1(dagger, UniqueEffectType.SlowEnemy, 0.8f, 1f);   // 足止め向き：Lv1 から少し遅くする
        foreach (WeaponData w in new[] { longbow, dagger }) EditorUtility.SetDirty(w);

        WeaponData eDagger = EnemyCopy(dagger), eKnight = EnemyCopy(knightSword), eShortbow = EnemyCopy(shortbow),
            eStaff = EnemyCopy(staff), eWtBow = EnemyCopy(worldtreeBow), eWard = EnemyCopy(wardDagger),
            eGrimoire = EnemyCopy(grimoire), eLongbow = EnemyCopy(longbow), eGreatsword = EnemyCopy(greatsword),
            eRoyalBow = EnemyCopy(royalBow), eGuardSwords = EnemyCopy(guardSwords);

        // 0章の粗末な武器（敵用）。2章ではエルフに持たせて使い回す（2026-10-29）
        WeaponData eCrudeSpear = AssetDatabase.LoadAssetAtPath<WeaponData>(Chapter0Weapons + "/E_CrudeSpear.asset");
        WeaponData eCrudeBow = AssetDatabase.LoadAssetAtPath<WeaponData>(Chapter0Weapons + "/E_CrudeBow.asset");
        WeaponData eCrudeShield = AssetDatabase.LoadAssetAtPath<WeaponData>(Chapter0Weapons + "/E_CrudeShield.asset");

        // ━━━ アクセサリ（中ボス・ボスが身に付ける）━━━
        AccessoryData quiver = Accessory("HawkQuiver_Data", "hawk_quiver", "鷹羽の矢筒", "浅瀬の弓長の矢筒。遠距離の武器だけ、攻撃の速さが上がる【仮】", 1,
            AccessoryEffectType.RangedAttackSpeedUp, new[] { 0.05f, 0.02f, 0.02f, 0.02f, 0.04f });
        // ★ 2026-10-29：若葉の祝福（スキル）の「受ける回復が増える」を、このアクセサリに移した（前は MPの回復）
        AccessoryData leaf = Accessory("SaplingLeaf_Data", "sapling_leaf", "世界樹の若葉", "樹の巫女の若葉。受ける回復が増える（回復のスキル・吸血と相性がよい）【仮】", 2,
            AccessoryEffectType.HealBoost, new[] { 0.15f, 0.05f, 0.05f, 0.05f, 0.1f });
        AccessoryData crown = Accessory("LeafCrown_Data", "leaf_crown", "王家の葉冠", "王子の分身の葉冠。スキルのクールタイムが短くなる【仮】", 2,
            AccessoryEffectType.CooldownDown, new[] { 0.05f, 0.02f, 0.02f, 0.02f, 0.04f });

        // ━━━ 敵：エルフ（脅威C）━━━
        //   2026-10-28：雑魚は「武器の敵」か「スキルの敵」のどちらか。癒し手・魔術師・鷹匠はスキルだけ（武器なし）
        //   2026-10-29：武器を作り直した。0章の粗末な槍・弓・盾もエルフに持たせて使い回す（槍衛士・弓兵・盾持ち）
        //   弓兵・魔弓手・騎士の絵は 2026-10-29 に取り込んだ（elf_archer・elf_magic_archer・elf_knight）
        GameObject scout = Elf("エルフの斥候", "elf_scout", "Profile_ElfScout", EnemyClass.C, 40f, 0.7f, 8f, 12, EnemyMovementType.KeepDistance, eShortbow, null);
        GameObject archer = Elf("エルフの弓兵", "elf_archer", "Profile_ElfArcher", EnemyClass.C, 38f, 0.65f, 8f, 10, EnemyMovementType.KeepDistance, eCrudeBow, null);
        GameObject magicArcher = Elf("エルフの魔弓手", "elf_magic_archer", "Profile_ElfMagicArcher", EnemyClass.C, 45f, 0.65f, 9f, 14, EnemyMovementType.KeepDistance, eWtBow, null);
        GameObject swordsman = Elf("エルフの剣士", "elf_swordsman", "Profile_ElfSwordsman", EnemyClass.C, 50f, 0.85f, 9f, 12, EnemyMovementType.Zigzag, null, eDagger);
        GameObject knight = Elf("エルフの騎士", "elf_knight", "Profile_ElfKnight", EnemyClass.C, 75f, 0.6f, 10f, 16, EnemyMovementType.Straight, null, eKnight,
            obj => obj.GetComponent<EnemyController>().defensePower = 5f);
        GameObject spearguard = Elf("エルフの槍衛士", "elf_spearguard", "Profile_ElfSpearguard", EnemyClass.C, 60f, 0.9f, 9f, 12, EnemyMovementType.Charge, null, eCrudeSpear,
            obj => obj.GetComponent<EnemyController>().defensePower = 3f);
        GameObject healer = Elf("エルフの癒し手", "elf_healer", "Profile_ElfHealer", EnemyClass.C, 45f, 0.55f, 6f, 12, EnemyMovementType.KeepDistance, null, null);
        // ★ 魔法の守りのチュートリアル（2026-10-29 作り直し）
        //   1ステージ：障壁番（葉守りの短剣）を初めて倒した時だけ、必ず奪える。ホームに戻ると説明が出る（Chapter2HomeTutorial）
        //   見習い術士（宿木の杖）の必ず奪えるのはやめた（ふつうの確率）
        GameObject apprentice = Elf("エルフの見習い術士", "elf_apprentice", "Profile_ElfApprentice", EnemyClass.C, 32f, 0.6f, 6f, 10, EnemyMovementType.KeepDistance, eStaff, null,
            obj => obj.GetComponent<EnemyController>().guaranteedFirstWeapon = false);
        GameObject shieldBearer = Elf("エルフの盾持ち", "elf_swordsman", "Profile_ElfShieldBearer", EnemyClass.C, 60f, 0.55f, 8f, 12, EnemyMovementType.Straight, null, eCrudeShield);
        GameObject barrierKeeper = Elf("エルフの障壁番", "elf_healer", "Profile_ElfBarrierKeeper", EnemyClass.C, 55f, 0.65f, 7f, 14, EnemyMovementType.Straight, null, eWard,
            obj => MagicGuardDrop(obj.GetComponent<EnemyController>()));
        GameObject mage = Elf("エルフの魔術師", "elf_mage", "Profile_ElfMage", EnemyClass.C, 45f, 0.6f, 8f, 14, EnemyMovementType.KeepDistance, null, null);
        GameObject sorcerer = Elf("エルフの魔導士", "elf_sorcerer", "Profile_ElfSorcerer", EnemyClass.C, 60f, 0.55f, 10f, 18, EnemyMovementType.KeepDistance, eStaff, null);
        GameObject falconer = Elf("エルフの鷹匠", "elf_falconer", "Profile_ElfFalconer", EnemyClass.C, 45f, 0.6f, 7f, 14, EnemyMovementType.KeepDistance, null, null);

        // ━━━ 中ボス・ボス ━━━
        GameObject bowCaptain = Elf("浅瀬の弓長", "elf_bow_captain", "Profile_ElfBowCaptain", EnemyClass.B, 300f, 0.5f, 10f, 50, EnemyMovementType.KeepDistance, eLongbow, null,
            obj => { Big(obj, 0.36f); Hold(obj, quiver); });
        // ★ 2026-10-29：強すぎたので、葉守りの短剣を外し（魔導書だけ）、HP 220→160・攻撃 10→7
        GameObject maiden = Elf("樹の巫女", "elf_shrine_maiden", "Profile_ElfShrineMaiden", EnemyClass.B, 160f, 0.5f, 7f, 40, EnemyMovementType.KeepDistance, eGrimoire, null,
            obj => { Big(obj, 0.34f); Hold(obj, leaf); });
        // ★ 2026-10-29：強すぎたので HP 360→260
        GameObject warden = Elf("守り人", "elf_warden", "Profile_ElfWarden", EnemyClass.B, 260f, 0.45f, 14f, 50, EnemyMovementType.Straight, null, eGreatsword,
            obj => { Big(obj, 0.4f); obj.GetComponent<EnemyController>().defensePower = 8f; });
        // ★ 2026-10-29：本体は曙光の王弓だけで、1人で戦い始める。戦いの途中で分身のスキルを使い、対の近衛剣を持った分身を呼ぶ
        GameObject prince = Elf("エルフの王子の分身", "elf_prince_clone", "Profile_ElfPrinceClone", EnemyClass.A, 520f, 0.55f, 14f, 120, EnemyMovementType.KeepDistance, eRoyalBow, null,
            obj => { Big(obj, 0.42f); Hold(obj, crown);
                     EnemyController ec = obj.GetComponent<EnemyController>(); ec.meleeRushInterval = 0f; ec.meleeRushDuration = 0f; });
        // 本体が呼ぶ分身（スキル「分身」で呼ぶ。ステージには直接出さない。同じ物語のデータを使う）
        Elf(PrinceSwordImage, "elf_prince_clone", "Profile_ElfPrinceClone", EnemyClass.A, 160f, 0.8f, 7f, 0, EnemyMovementType.Straight, null, eGuardSwords,
            obj => Big(obj, 0.42f));
        SetPortrait("Profile_ElfPrinceClone", $"{A}/story/portraits/elf_prince_clone_portrait.png");
        // ★ 2026-10-29：中ボス3体とボスは、初めて出た時に登場の演出（StageCinematics.BossEntrance）
        foreach (string p in new[] { "Profile_ElfBowCaptain", "Profile_ElfShrineMaiden", "Profile_ElfWarden", "Profile_ElfPrinceClone" })
            Entrance(p);

        // ━━━ 動物 ━━━
        // ★ 2026-10-29：小鳥・リスは2章から外し、1章の狐・野うさぎを出す（作らない。Prefab は残る）
        GameObject frog = Animal("蛙", "frog", "Profile_Frog", EnemyClass.C, 28f, 0.8f, 6f, 6, EnemyMovementType.Charge, 0f);
        GameObject deer = Animal("鹿", "deer", "Profile_Deer", EnemyClass.C, 55f, 0.9f, 9f, 9, EnemyMovementType.Charge, 0f);
        GameObject hawk = Animal("鷹", "hawk", "Profile_Hawk", EnemyClass.B, 60f, 1.15f, 10f, 12, EnemyMovementType.Straight, 0f);   // ★ 2026-12-10 突進して距離を詰める敵 → ふつうの敵（開発者。急降下で突っ込むので）
        GameObject stag = Animal("大鹿", "great_stag", "Profile_GreatStag", EnemyClass.B, 220f, 0.55f, 17f, 30, EnemyMovementType.Straight, 0.45f);

        // ━━━ ステージ ━━━
        FitEnemiesToWeapons();
        BuildStages(new Dictionary<string, GameObject>
        {
            ["scout"] = scout, ["sword"] = swordsman, ["spear"] = spearguard, ["healer"] = healer,
            ["apprentice"] = apprentice, ["mage"] = mage, ["sorcerer"] = sorcerer, ["falconer"] = falconer,
            ["shield"] = shieldBearer, ["barrier"] = barrierKeeper,
            ["archer"] = archer, ["knight"] = knight, ["magicArcher"] = magicArcher,
            ["captain"] = bowCaptain, ["maiden"] = maiden, ["warden"] = warden, ["prince"] = prince,
            ["fox"] = Load("狐"), ["rabbit"] = Load("野うさぎ"), ["frog"] = frog, ["deer"] = deer, ["hawk"] = hawk, ["stag"] = stag,
            ["people"] = Load("名もなき民"),
        });

        // ━━━ 2章のスキルを作って持たせる ━━━
        Chapter2SkillsMenu.Build();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("2章を作成しました（武器：" + WeaponFolder + "、敵：" + EnemyFolder + "、ステージ：C2_Stage01〜12）");
    }

    // ━━━ 武器 ━━━
    // 武器の画像：c2_{name}_00.png。まだ無い時は fallback の画像を仮に使う（2026-10-29）
    static string SpritePath(string name, string fallback)
    {
        string path = $"{A}/weapons/c2_{name}_00.png";
        if (fallback == null || AssetDatabase.LoadAssetAtPath<Sprite>(path) != null) return path;
        Debug.Log($"2章：{path} がまだ無いので、c2_{fallback}_00.png を仮に使います");
        return $"{A}/weapons/c2_{fallback}_00.png";
    }

    static WeaponData Weapon(string id, string spritePath, string name, string description, WeaponRarity rarity,
        WeaponElement element, string template, Vector2 scale, System.Action<WeaponData> setup)
    {
        WeaponData w = Chapter0SetupMenu.CreateWeapon($"P2_{id}", template, spritePath, scale,
            name, description, 10f, _ => { }, WeaponFolder);
        if (w == null) return null;
        w.weaponName = name;
        w.description = description;
        w.rarity = rarity;
        w.element = element;
        w.stealResult = null;
        w.shopPrice = 0;
        setup(w);
        // ★ 2026-12-19 2 章のふつうの武器の振り方・撃ち方（docs/WEAPON_MOTION_PLAN.md。ここで作らない武器はアセットに直接入れた）
        switch (id)
        {
            case "LeafRustleDagger": w.motionStyle = WeaponMotionStyle.DaggerDance; break;
            case "ForestKnightSword": w.motionStyle = WeaponMotionStyle.KnightThrust; break;
            case "LeafWardDagger": w.motionStyle = WeaponMotionStyle.LeafParry; break;
            case "TwinGuardSwords": w.motionStyle = WeaponMotionStyle.TwinThrust; break;
            case "MistletoeStaff": w.motionStyle = WeaponMotionStyle.NoviceChant; break;
            case "WorldTreeBow": w.motionStyle = WeaponMotionStyle.BuddingBow; w.bowString = true; break;
            case "RoyalRapier": w.motionStyle = WeaponMotionStyle.MirrorParry; break;
            case "LeafbladeSpear": w.motionStyle = WeaponMotionStyle.LowJavelin; break;
            case "SaplingStaff": w.motionStyle = WeaponMotionStyle.SeedFlick; break;
            case "EmeraldGrimoire": w.motionStyle = WeaponMotionStyle.LeafLob; break;
            case "JadeRing": w.motionStyle = WeaponMotionStyle.JadeAim; break;
        }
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
        e.arcShot = false;   // ★ 2026-12-15 敵の曲射は武器ごとに決める
        if (file == "E2_BloomSeedGrimoire") { e.arcShot = true; e.arcRadius = 0.75f; }   // ★ 2026-12-16 樹の巫女も山なりに落とす（開発者「敵の巫女も攻撃を曲線に」）
        if (file == "E2_ForestKnightSword" && e.levelData != null)   // ★ 2026-12-16 自分の長剣だけ強くした。エルフの騎士は前の強さ（20・0.40）
            foreach (WeaponLevelData l in e.levelData) { l.attackPower = Mathf.Round(l.attackPower * 20f / 26f); l.attackReferenceRate = Mathf.Round(l.attackReferenceRate * 0.4f / 0.6f * 100f) / 100f; }
        if (file == "E2_DawnlightRoyalBow" && e.levelData != null)   // ★ 2026-12-16 王子：参照率 ×1.8 は自分の弓だけ。敵は前の 0.5 の 8 割・攻撃 8 割（開発者「攻撃頻度の割に火力が高い」）
            // ★ 2026-12-21 自分の弓を 0.9 → 0.7 に下げた（測ると真ん中の武器の約 1.7 倍）。敵は 0.4 のまま
            foreach (WeaponLevelData l in e.levelData) { l.attackReferenceRate *= 0.4f / 0.7f; l.attackPower = Mathf.Round(l.attackPower * 0.8f); }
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

    // ★ 2026-11-15：障壁番は、まだ持っていない間、若枝の杖（魔法の守り）を必ず落とす。
    //   持っている武器（葉守りの短剣）とは別に落とす。ホームの案内（Chapter2HomeTutorial）が済んだら、もう必ずは落とさない
    const string MagicGuardWeapon = "Assets/Resources/WeaponData/Chapter2/P2_SaplingStaff.asset";
    static void MagicGuardDrop(EnemyController ec)
    {
        if (ec == null) return;
        WeaponData staff = AssetDatabase.LoadAssetAtPath<WeaponData>(MagicGuardWeapon);
        if (staff == null) { Debug.LogError($"2章：若枝の杖が見つかりません：{MagicGuardWeapon}"); return; }
        ec.guaranteedFirstWeapon = false;
        ec.guaranteedFirstDrop = staff;
        ec.guaranteedFirstDropDoneId = Chapter2HomeTutorial.Id;
    }

    // ★ 2026-11-15：間合い・歩く速さを武器に合わせる（どの敵も「4 で止まる」だったのを、武器の射程に合わせる）
    //   keep：止まる距離（0 以下は変えない）　speed：歩く速さ（0 以下は変えない）　trigger：突進を始める距離（0 以下は変えない）
    //   画面の上の端はプレイヤーから 5.5 くらいなので、止まる距離は 4.8 まで
    static readonly (string name, float keep, float speed, float trigger)[] WeaponFits =
    {
        ("エルフの斥候",     3.4f, 0f,    0f),    // 梢の短弓 4.2：4 で止まると、少し離れただけで届かない
        ("エルフの弓兵",     3.8f, 0f,    0f),    // 粗末な弓 4.5
        ("エルフの魔弓手",   4.8f, 0f,    0f),    // 世界樹の弓 6.5：遠くから撃つ
        ("エルフの見習い術士", 4.6f, 0.6f,  0f),    // 宿木の杖 7：術士は遠くから。歩きは 0.7 → 0.6
        ("エルフの魔導士",   4.8f, 0f,    0f),    // 宿木の杖 7
        ("浅瀬の弓長",       4.2f, 0f,    0f),    // 星穿ちの長弓 7.4。★ 2026-12-15 4.8 → 4.2（遠すぎて幻猪の突進が届かなかった）
        ("エルフの盾持ち",   0f,   0.55f, 0f),    // 盾を構えて歩く。騎士（0.6）より速かった（0.7）
        ("エルフの槍衛士",   0f,   0.9f,  4.2f),  // 突進の型は歩きが半分（0.3 で遅すぎた）。槍の間合い 2.55 の外（4.2）から踏み込む
        ("エルフの剣士",     0f,   1.0f,  0f),    // ★ 2026-12-08 0.85 → 1.0（武器 4 本だと近づく前に倒れていた）
        ("エルフの騎士",     0f,   0.75f, 0f),    // ★ 2026-12-08 0.6 → 0.75
        ("エルフの王子の分身", 0f, 0f,    0f),    // 弾の重さ（RangedDamage）を入れるため
        ("守り人",           0f,   0f,    0f),    // 近接の重さを入れるため
    };

    // ★ 2026-12-08 遠くから撃つエルフの弾の 1 発の重さ（EnemyWeapon.damageScale）。武器の攻撃力がそのまま乗るので、1 章の終わりの射手の 1.2 倍くらいに合わせる
    public static readonly (string name, float scale)[] RangedDamage =
    {
        ("エルフの見習い術士", 0.6f), ("エルフの斥候", 0.35f), ("エルフの魔弓手", 0.55f), ("エルフの魔導士", 0.7f),
        ("エルフの弓兵", 0.85f), ("浅瀬の弓長", 0.6f), ("エルフの王子の分身", 0.8f),
    };

    // ★ 2026-12-08 確かめ用：確かめの窓を出さずに Wave と倍率・敵の値だけ作り直す（RebuildWavesOnly と同じ）
    public static void RebuildWavesOnlyQuiet() => RebuildWaves();

    static void FitEnemiesToWeapons()
    {
        foreach ((string name, float keep, float speed, float trigger) in WeaponFits)
        {
            string path = $"{EnemyFolder}/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            EnemyController ec = root.GetComponent<EnemyController>();
            if (name == "守り人") foreach (EnemyMeleeWeapon m in root.GetComponentsInChildren<EnemyMeleeWeapon>(true)) m.damageScale = 0.8f;   // ★ 2026-12-08 8面の山場：中くらいの強さで負けすぎた
            foreach ((string n2, float sc) in RangedDamage)
                if (n2 == name) foreach (EnemyWeapon w in root.GetComponentsInChildren<EnemyWeapon>(true)) w.damageScale = sc;
            if (ec != null)
            {
                if (keep > 0f) ec.keepDistanceRange = keep;
                if (speed > 0f) ec.moveSpeed = speed;
                if (trigger > 0f) ec.chargeTriggerRange = trigger;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void MagicGuardDropOnPrefab()
    {
        string path = $"{EnemyFolder}/エルフの障壁番.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        MagicGuardDrop(root.GetComponent<EnemyController>());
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

        // ★ 2026-11-15：敵の出方を見直した（1章と同じ考え方）。
        //   ・その場所に合う敵だけにする（樹の上の見張り台・里・世界樹の上に狐は出さない → 斥候・弓兵・鷹に。光る苔の森は水たまりの蛙を足す）
        //   ・1 つの Wave に 4〜7 種類を入れて、Wave() の中でまんべんなく混ぜる（同じ敵が続けて出ない）
        //   ・数は 1 ステージ 16〜19 体 → 19〜24 体（王子の分身の Wave はそのまま）
        // ★ 2026-11-16：易しすぎた（枠のレベルが全部 2・武器 4 本・スキルなしでクリアできた）ので手ごわくした。
        //   ・敵の HP の倍率を 1.3 倍に（2.6〜4.0 → 3.4〜5.2。3章の最初と同じくらいの硬さでつながる。攻撃力はそのまま）
        //   ・数を増やす：Wave() の中で、2 体以上出る敵を 1 体ずつ足す（Thicken。1 ステージ 19〜24 体 → 26〜32 体くらい）。出る間隔は 0.85 倍に詰める
        //   ・倍率は、もうあるステージにも入れ直す（前は新しく作る時だけだった）
        List<StageData> stages = new List<StageData>
        {
            Stage(1, "森の外の草原", "エルフの森の手前に広がる草原。見慣れた槍や弓を持ったエルフが見張っている。", "ch2_meadow", gMeadow, oMeadow, new Vector2(0.20f, 0.38f), 3.45f, 1.6f, st =>
            {
                // ★ 2026-11-15：障壁番を最初の Wave の先頭に（必ず倒せるように）。まだ持っていない間、若枝の杖（魔法の守り）を必ず落とす
                Wave(st, "草原", 2.4f, 0.45f, (P("barrier"), 1), (P("fox"), 3), (P("rabbit"), 2), (people, 3));
                Wave(st, "見張り", 2.3f, 0.5f, (P("archer"), 2), (P("spear"), 2), (P("fox"), 2), (P("rabbit"), 1));
                Wave(st, "石碑のそば", 2.2f, 0.5f, (P("apprentice"), 1), (P("archer"), 2), (P("spear"), 2), (people, 3));
            }, st => Piece(st, $"{meadow}/c2_meadow_standing_stone_00.png", 1.8f, 3.0f)),
            Stage(2, "花の丘", "花の咲く丘。盾を持ったエルフが道をふさぎ、見習い術士が魔法の弾を撃ってくる。", "ch2_flower_hill", gMeadow, oMeadow, new Vector2(0.38f, 0.30f), 3.55f, 1.63f, st =>
            {
                Wave(st, "花畑", 2.4f, 0.45f, (P("rabbit"), 3), (P("archer"), 2), (P("shield"), 1), (P("fox"), 1));
                Wave(st, "盾の列", 2.3f, 0.5f, (P("shield"), 2), (P("spear"), 2), (P("apprentice"), 1), (P("rabbit"), 2));
                Wave(st, "魔法の弾", 2.2f, 0.5f, (P("apprentice"), 2), (P("shield"), 2), (P("archer"), 1), (P("spear"), 1), (P("rabbit"), 1));
            }, st => Piece(st, $"{meadow}/c2_meadow_signpost_00.png", -1.8f, 2.6f)),
            Stage(3, "河原", "石の多い河原。短弓のエルフが素早く矢を射かけてくる。", "ch2_riverbank", gRiver, oRiver, new Vector2(0.60f, 0.34f), 3.75f, 1.66f, st =>
            {
                Wave(st, "川べり", 2.4f, 0.45f, (P("frog"), 3), (P("fox"), 2), (P("scout"), 2));
                Wave(st, "斥候", 2.3f, 0.5f, (P("scout"), 2), (P("sword"), 2), (P("frog"), 2), (P("spear"), 1));
                Wave(st, "浅瀬の手前", 2.2f, 0.5f, (P("scout"), 2), (P("spear"), 2), (P("apprentice"), 1), (P("sword"), 1), (P("frog"), 1));
            }),
            Stage(4, "浅瀬の渡し", "杭の並ぶ浅瀬。弓隊の長が渡しを守っている。", "ch2_ford", gRiver, oRiver, new Vector2(0.53f, 0.43f), 4.55f, 1.75f, st =>
            {
                Wave(st, "渡しの前", 2.4f, 0.45f, (P("frog"), 3), (P("scout"), 2), (P("archer"), 1), (P("spear"), 1));
                Wave(st, "見張りの台", 2.3f, 0.5f, (P("spear"), 2), (P("archer"), 2), (P("apprentice"), 1), (P("scout"), 1), (P("frog"), 1));
                WaveData boss = Wave(st, "浅瀬の弓長", 2f, 0.4f, (P("captain"), 1), (P("scout"), 2), (P("archer"), 2), (P("spear"), 1));
                Reinforce(boss, 9f, 2, 8f, P("scout"), P("frog"));
            }, st =>
            {
                Piece(st, $"{river}/c2_river_post_00.png", -1.6f, 4.5f);
                Piece(st, $"{river}/c2_river_post_00.png", 0.2f, 5.2f);
                Piece(st, $"{river}/c2_river_post_00.png", 1.8f, 4.7f);
                Piece(st, $"{river}/c2_river_watch_post_00.png", 2.6f, 9.5f);
            }),
            Stage(5, "苔の森の入口", "苔に覆われた森の入口。傷を癒やすエルフがいる。", "ch2_moss_forest_gate", gMoss, oMoss, new Vector2(0.63f, 0.48f), 4.45f, 1.8f, st =>
            {
                Wave(st, "木漏れ日", 2.4f, 0.45f, (P("rabbit"), 3), (P("deer"), 2), (P("sword"), 1), (P("shield"), 1));
                Wave(st, "癒し手", 2.3f, 0.5f, (P("healer"), 1), (P("sword"), 2), (P("shield"), 2), (P("rabbit"), 1), (P("deer"), 1));
                Wave(st, "苔の門", 2.2f, 0.5f, (P("knight"), 1), (P("healer"), 1), (P("sword"), 2), (P("shield"), 1), (P("rabbit"), 2));
            }),
            Stage(6, "森の小道", "蔦の垂れた細い道。強い魔法を使うエルフが待つ。", "ch2_forest_path", gMoss, oMoss, new Vector2(0.66f, 0.58f), 5.05f, 1.83f, st =>
            {
                Wave(st, "蔦の下", 2.4f, 0.45f, (P("rabbit"), 3), (P("apprentice"), 2), (P("hawk"), 1), (P("sword"), 1));
                Wave(st, "魔術師", 2.3f, 0.5f, (P("mage"), 1), (P("apprentice"), 2), (P("sword"), 2), (P("rabbit"), 1), (P("hawk"), 1));
                Wave(st, "青い花の道", 2.2f, 0.5f, (P("mage"), 2), (P("healer"), 1), (P("knight"), 1), (P("sword"), 1), (P("apprentice"), 1), (P("hawk"), 1));
            }),
            Stage(7, "樹上の見張り台", "高い木の上の見張り台。鷹が空から襲ってくる。", "ch2_lookout", gTreetop, oTreetop, new Vector2(0.78f, 0.61f), 5.3f, 1.9f, st =>
            {
                Wave(st, "見張り台", 2.4f, 0.45f, (P("hawk"), 2), (P("scout"), 2), (P("archer"), 2), (P("sword"), 1));
                Wave(st, "鷹匠", 2.3f, 0.5f, (P("falconer"), 1), (P("hawk"), 2), (P("magicArcher"), 1), (P("scout"), 2), (P("sword"), 1));
                Wave(st, "見張りの交代", 2.2f, 0.5f, (P("falconer"), 1), (P("knight"), 1), (P("mage"), 1), (P("magicArcher"), 1), (P("sword"), 2), (P("hawk"), 1));
            }, st => Piece(st, $"{treetop}/c2_treetop_lookout_00.png", -2.4f, 6.5f)),
            Stage(8, "樹上の里", "枝の上の里。樹の巫女と守り人が待っている。", "ch2_treetop_village", gTreetop, oTreetop, new Vector2(0.55f, 0.71f), 6.25f, 1.95f, st =>
            {
                Wave(st, "吊り橋", 2.4f, 0.45f, (P("healer"), 1), (P("sword"), 2), (P("scout"), 2), (P("apprentice"), 1), (P("shield"), 1));
                Wave(st, "里の衆", 2.2f, 0.5f, (P("apprentice"), 2), (P("knight"), 1), (P("magicArcher"), 1), (P("healer"), 1), (P("sword"), 1), (P("shield"), 1));
                WaveData boss = Wave(st, "樹の巫女と守り人", 2f, 0.4f, (P("maiden"), 1), (P("warden"), 1), (P("sword"), 2), (P("knight"), 1));
                Reinforce(boss, 9f, 2, 8f, P("sword"), P("apprentice"));
            }, st =>
            {
                Piece(st, $"{treetop}/c2_treetop_shrine_00.png", 0f, 9.0f);
                Piece(st, $"{treetop}/c2_treetop_treehouse_00.png", -3.8f, 4.5f);
                Piece(st, $"{treetop}/c2_treetop_rope_bridge_00.png", 3.0f, 6.5f);
            }),
            Stage(9, "巨木の回廊", "柱のような巨木が並ぶ。魔導士の重い魔法の弾が飛んでくる。", "ch2_giant_tree_corridor", gMoss, oMoss, new Vector2(0.62f, 0.80f), 5.95f, 2.0f, st =>
            {
                Wave(st, "根のアーチ", 2.4f, 0.45f, (P("deer"), 2), (P("rabbit"), 2), (people, 3), (P("sword"), 1));
                Wave(st, "魔導士", 2.3f, 0.5f, (P("sorcerer"), 1), (P("healer"), 1), (P("sword"), 2), (P("knight"), 1), (P("apprentice"), 1), (P("deer"), 1));
                Wave(st, "回廊の奥", 2.2f, 0.5f, (P("sorcerer"), 1), (P("mage"), 1), (P("knight"), 2), (P("sword"), 1), (P("healer"), 1), (P("deer"), 1));
            }),
            Stage(10, "光る苔の森", "青く光る苔の森。森の主の大鹿が棲む。", "ch2_glowing_moss", gWorldTree, oGlow, new Vector2(0.90f, 0.79f), 6.1f, 2.03f, st =>
            {
                Wave(st, "光る苔", 2.4f, 0.45f, (P("deer"), 2), (P("hawk"), 2), (P("frog"), 2), (P("rabbit"), 1));
                Wave(st, "大鹿", 2.3f, 0.5f, (P("stag"), 1), (P("deer"), 2), (P("mage"), 1), (P("hawk"), 1), (P("frog"), 1), (P("healer"), 1));
                Wave(st, "森の主", 2.2f, 0.5f, (P("stag"), 1), (P("sorcerer"), 1), (P("hawk"), 2), (P("deer"), 1), (P("mage"), 1), (P("frog"), 1));
            }),
            Stage(11, "世界樹の根", "大地を覆う世界樹の根。エルフが総出で守っている。", "ch2_world_tree_roots", gWorldTree, oRoots, new Vector2(0.80f, 0.80f), 6.4f, 2.1f, st =>
            {
                Wave(st, "根の丘", 2.3f, 0.45f, (P("magicArcher"), 2), (P("sword"), 2), (P("stag"), 1), (P("shield"), 1), (P("hawk"), 1));
                Wave(st, "金の脈", 2.2f, 0.5f, (P("knight"), 2), (P("sorcerer"), 1), (P("healer"), 1), (P("hawk"), 2), (P("magicArcher"), 1), (P("sword"), 1));
                Wave(st, "総出", 2.1f, 0.5f, (P("knight"), 2), (P("sword"), 2), (P("mage"), 1), (P("sorcerer"), 1), (P("healer"), 1), (P("magicArcher"), 1), (P("falconer"), 1));
            }),
            Stage(12, "世界樹", "世界樹の上。王子の姿をした分身が待っている。", "ch2_world_tree_crown", gWorldTree, oRoots, new Vector2(0.78f, 0.90f), 7.85f, 1.9f, st =>
            {
                Wave(st, "枝の上", 2.4f, 0.45f, (P("hawk"), 2), (P("scout"), 2), (P("sword"), 2), (P("apprentice"), 1));
                Wave(st, "金の葉", 2.2f, 0.5f, (P("hawk"), 2), (P("sword"), 2), (P("healer"), 1), (P("magicArcher"), 1), (P("knight"), 1));
                // ★ 2026-10-29：本体（曙光の王弓）が1人で出る。戦いの途中で分身のスキルを使い、剣の分身を呼ぶ。
                //   弱いエルフ（斥候・剣士・見習い術士）の増援も出続ける（2026-10-28）
                WaveData boss = Wave(st, "王子の分身", 2.5f, 0.4f, (P("prince"), 1));
                Reinforce(boss, 9f, 2, 8f, P("scout"), P("sword"), P("apprentice"));
            }, st =>
            {
                Piece(st, $"{world}/c2_worldtree_shrine_00.png", 0f, 10.0f);
                Piece(st, $"{world}/c2_worldtree_trunk_00.png", -4.5f, 12.0f);
                Piece(st, $"{world}/c2_worldtree_golden_flowers_00.png", 2.0f, 3.0f);
            }),
        };

        if (wavesOnly) return;
        continent.stages = stages;
        EditorUtility.SetDirty(continent);
    }

    static GroundLayerSet Layers(string name, int seed, string folder)
    {
        string path = $"{GroundData}/Ground_C2_{name}.asset";
        if (wavesOnly) return AssetDatabase.LoadAssetAtPath<GroundLayerSet>(path);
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
        if (wavesOnly) return AssetDatabase.LoadAssetAtPath<GroundObjectSet>(path);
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
        if (wavesOnly || set == null) return;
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
        if (wavesOnly)
        {
            if (isNew) { Debug.LogWarning($"2章のステージがありません：{path}（先に「2章を作成」が要ります）"); return null; }
            stage.waves.Clear();
            stage.enemies.Clear();
            fillWaves(stage);
            Chapter0SetupMenu.FillEnemyList(stage);
            stage.enemyHpScale = hpScale;        // ★ 2026-11-16 難しさの倍率も入れ直す
            stage.enemyPowerScale = powerScale;
            EditorUtility.SetDirty(stage);
            return stage;
        }
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageData>();
            stage.isUnlocked = number == 1;
            stage.sceneName = "main";
            stage.goldReward = 260;
            stage.deathCoinReward = 6;
            // 【仮】BGM は1章の1ステージ目の物を借りる
            StageData c1 = AssetDatabase.LoadAssetAtPath<StageData>($"{StageFolder}/C1_Stage01_Data.asset");
            if (c1 != null) stage.battleBGM = c1.battleBGM;
        }
        stage.enemyHpScale = hpScale;        // ★ 2026-11-16 難しさの倍率は毎回入れ直す（前は新しく作る時だけ）
        stage.enemyPowerScale = powerScale;
        // ★ 2026-10-29：名前と説明は毎回入れ直す（前は新しく作る時だけで、敵を変えた後も古い説明が残っていた）
        stage.stageName = name;
        stage.description = description;
        stage.mapPosition = mapPosition;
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
        // ★ 2026-11-15：種類をまんべんなく混ぜる（1章と同じ。同じ敵が続けて出ないように 1 体ずつ順番に。先頭の敵＝ボスは先頭のまま）
        // ★ 2026-11-16：数を増やし、出る間隔を詰める（易しすぎたため）
        WaveData w = Chapter0SetupMenu.NewWave(name, interval * 0.85f, scroll, false, Chapter1StagesMenu.Mix(Thicken(entries)));
        EnemyTypeWaves.Apply(w);   // ★ 2026-12-15 群れ・盾の列＋後衛
        stage.waves.Add(w);
        return w;
    }

    // 2 体以上出る敵を 1 体ずつ足す（1 体だけの敵＝ボス・強い敵・王子の分身の Wave はそのまま）
    static (GameObject, int)[] Thicken((GameObject, int)[] entries)
    {
        (GameObject, int)[] r = new (GameObject, int)[entries.Length];
        for (int i = 0; i < entries.Length; i++)
            r[i] = (entries[i].Item1, entries[i].Item2 >= 2 ? entries[i].Item2 + 1 : entries[i].Item2);
        return r;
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
