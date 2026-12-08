using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章（封印跡）の敵と武器を、素材から一括で作るメニュー
//
// 「Tools/ストーリー/0章を作成（敵・武器・大陸・ステージ）」
//   武器（プレイヤー用）：木の枝・石（最初の武器）、粗末な弓・粗末な槍（初めて奪う武器）
//   武器（敵用）        ：粗末な弓・粗末な槍。奪うと上のプレイヤー用になる（0章は必ず奪える）
//   敵                  ：見回り兵_槍・見回り兵_弓（脅威C）、名もなき民（脅威D、武器なし。見た目8種から毎回選ぶ）
//                         盾持ちの村人（脅威C、木の盾）、見回りの長（脅威B、③のボス。スキルを必ず落とす）
//   大陸・ステージ      ：Resources/Chapter0/Continent_00_Data・Stage0_Data（世界地図には出ない。Chapter0.cs）
//
// 既存の武器・敵をひな形にして複製する（数値の初期値はひな形のまま、名前・見た目・強さだけ変える）。
// ★ 既にあるファイルは上書きしない（調整した数値を消さないため）。見た目（画像）だけ入れ直す。
//    作り直したい時は、そのファイルを消してから実行する。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter0SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter0";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string ProjectileFolder = "Assets/Prefab/Projectile";

    // ひな形
    internal const string MeleeTemplate = "Assets/Resources/WeaponData/Prototype_Weapon/P_A_M_GreatstSword.asset";
    internal const string RangedTemplate = "Assets/Resources/WeaponData/Prototype_Weapon/P_A_R_PracticeBow.asset";
    internal const string EnemyBowTemplate = "Assets/Resources/WeaponData/EnemyWeapon/EnemyBow.asset";
    const string EnemyTemplate = "Assets/Prefab/Enemy/見回り兵_弓.prefab";   // 2026-10-23 弓兵（部品の動きの前の敵）は消した

    // 素材
    const string SpriteStick = "Assets/assets/weapons/v2/ch0_stick_v2_idle.png";   // ★ 2026-12-08 作り直した絵（前は weapons/stick_00.png。GUID はそのまま）
    const string SpriteStone = "Assets/assets/weapons/v2/ch0_stone_v2_idle.png";
    const string SpriteBow = "Assets/assets/weapons/v2/ch0_crude_bow_v2_idle.png";
    const string SpriteSpear = "Assets/assets/weapons/v2/ch0_crude_spear_v2_idle.png";
    const string SpritePatrol = "Assets/assets/enemies/patrol/patrol_00.png";
    const string SpriteHunter = "Assets/assets/enemies/hunter/hunter_00.png";          // 弓の見回り兵の体（とんがり帽子）
    const string SpriteShieldVillager = "Assets/assets/enemies/shield_villager/shield_villager_00.png";
    const string SpritePatrolLeader = "Assets/assets/enemies/patrol_leader/patrol_leader_00.png";
    const string SpriteShield = "Assets/assets/weapons/crude_shield_00.png";
    const string ProfileShieldVillager = "Assets/Resources/StoryData/Profile_ShieldVillager.asset";
    const string ProfilePatrolLeader = "Assets/Resources/StoryData/Profile_PatrolLeader.asset";
    internal const string DefenseMeleeTemplate = "Assets/Resources/WeaponData/Prototype_Weapon/P_D_M_dagger.asset";
    // ③のボスが必ず落とすスキル【仮】：③で「防ぐ」を見せるので、バリア
    const string BossDropSkill = "Assets/Resources/SkillData/BarrierSkill_Data.asset";
    // ② で最初から持たせる回復スキル
    const string HealSkillPath = "Assets/Resources/SkillData/HealSkill_Data.asset";
    const string NamelessFolder = "Assets/assets/enemies/nameless";
    const string ProfilePatrol = "Assets/Resources/StoryData/Profile_Patrol.asset";
    const string ProfileNameless = "Assets/Resources/StoryData/Profile_Nameless.asset";

    // 武器の画像は長さ約100px。この倍率で画面に約38px（2026-10-16 大きくした：0.28 では木の枝と槍の見分けがつかなかった）
    internal static readonly Vector2 LongWeaponScale = new Vector2(0.38f, 0.38f);
    static readonly Vector2 StoneScale = new Vector2(0.7f, 0.7f);
    static readonly Vector2 ShieldScale = new Vector2(0.34f, 0.34f);

    const string Chapter0Folder = "Assets/Resources/Chapter0";
    const string ContinentPath = Chapter0Folder + "/Continent_00_Data.asset";
    const string Stage1Path = Chapter0Folder + "/Stage0_Data.asset";     // ① 目覚め（最初に作った物をそのまま使う）
    const string Stage2Path = Chapter0Folder + "/Stage0_2_Data.asset";   // ② 灯り
    const string Stage3Path = Chapter0Folder + "/Stage0_3_Data.asset";   // ③ 岸辺
    const string SealGroundSetPath = "Assets/Resources/GroundData/Ground_Chapter00_Seal.asset";
    const string SealObjectSetPath = "Assets/Resources/GroundData/Objects_Chapter00_Seal.asset";
    const string ShoreGroundSetPath = "Assets/Resources/GroundData/Ground_Chapter00_Shore.asset";
    const string ShoreObjectSetPath = "Assets/Resources/GroundData/Objects_Chapter00_Shore.asset";
    const string SealCirclePath = "Assets/assets/story/seal_circle_00.png";
    const string SealObjectFolder = "Assets/assets/objects_seal";

    // ★ 2026-10-23：このメニューは「0章を作り直す」（Chapter0RebuildMenu）に置き換えた。部品の見た目の敵の絵を上書きしてしまうため、メニューからは外す
    static void Create()
    {
        EnsureFolder(WeaponFolder);
        EnsureFolder(ProjectileFolder);

        // ─── プレイヤー用 ───
        GameObject stoneProjectile = CreateStoneProjectile();

        WeaponData stick = CreateWeapon("P_Stick", MeleeTemplate, SpriteStick, LongWeaponScale,
            "木の枝", "封印跡に落ちていた木の枝。振り回すしかない。", 6f, w => { });
        WeaponData stone = CreateWeapon("P_Stone", RangedTemplate, SpriteStone, StoneScale,
            "石", "封印跡に落ちていた石。投げるしかない。", 5f, w =>
            {
                if (stoneProjectile != null) w.projectilePrefab = stoneProjectile;
                w.rangedMotion = RangedMotion.Throw;
            });
        WeaponData bow = CreateWeapon("P_CrudeBow", RangedTemplate, SpriteBow, LongWeaponScale,
            "粗末な弓", "枝と紐で作った弓。見回り兵が持っていた。", 10f, w => { });
        WeaponData spear = CreateWeapon("P_CrudeSpear", MeleeTemplate, SpriteSpear, LongWeaponScale,
            "粗末な槍", "棒の先に石を縛りつけた槍。見回り兵が持っていた。", 12f, w => { w.meleeMotion = MeleeMotion.Thrust; });

        // ─── 敵用（奪うとプレイヤー用になる。0章では「まだ持っていない物を必ず落とす」判定なので確率は使わない）───
        //   ★ 2026-11-15 stealChance は 1 → 0.2（1章の職業の武器と同じ）。1章でも見回り兵・盾兵が出るので、1 のままだと 1章で他の武器の 5 倍落ちていた
        WeaponData enemyBow = CreateWeapon("E_CrudeBow", EnemyBowTemplate, SpriteBow, LongWeaponScale,
            "粗末な弓（敵）", "見回り兵の弓。", 6f, w =>
            {
                w.stealResult = bow;
                w.stealChance = 0.2f;
            });
        WeaponData enemySpear = CreateWeapon("E_CrudeSpear", MeleeTemplate, SpriteSpear, LongWeaponScale,
            "粗末な槍（敵）", "見回り兵の槍。", 6f, w =>
            {
                w.stealResult = spear;
                w.stealChance = 0.2f;
                w.shopPrice = 0;
                w.meleeMotion = MeleeMotion.Thrust;
            });

        // ─── 盾（③で敵から奪う、防御の武器）【仮】防御の近接（短剣と同じ動き）をひな形にする ───
        WeaponData shield = CreateWeapon("P_CrudeShield", DefenseMeleeTemplate, SpriteShield, ShieldScale,
            "粗末な木の盾", "板切れを縄で束ねた盾。攻撃を防ぐ。", 4f, w => { w.weaponType = WeaponType.Defense; w.meleeMotion = MeleeMotion.Bash; });
        WeaponData enemyShield = CreateWeapon("E_CrudeShield", DefenseMeleeTemplate, SpriteShield, ShieldScale,
            "粗末な木の盾（敵）", "盾持ちの村人の盾。", 3f, w =>
            {
                w.weaponType = WeaponType.Defense;
                w.meleeMotion = MeleeMotion.Bash;
                w.stealResult = shield;
                w.stealChance = 0.2f;
            });

        // ─── 敵 ───
        //   見回り兵は槍の兵と弓の兵の2種類（同じ見た目・同じ物語データ。図鑑では別の項目）
        List<Sprite> nameless = LoadSprites(NamelessFolder);
        GameObject patrolSpear = CreateEnemy("見回り兵_槍", SpritePatrol, null, ProfilePatrol,
            40f, 0.7f, 8f, 10, EnemyMovementType.Straight, null, enemySpear);
        GameObject patrolBow = CreateEnemy("見回り兵_弓", SpriteHunter, null, ProfilePatrol,
            32f, 0.6f, 8f, 10, EnemyMovementType.KeepDistance, enemyBow, null);
        GameObject namelessPeople = CreateEnemy("名もなき民", null, nameless, ProfileNameless,
            20f, 0.6f, 6f, 5, EnemyMovementType.Straight, null, null);
        // 盾持ち：プレイヤーの弾を盾で防ぐ（EnemyMeleeWeapon の防御）。硬めで遅い
        GameObject shieldVillager = CreateEnemy("盾持ちの村人", SpriteShieldVillager, null, ProfileShieldVillager,
            55f, 0.5f, 8f, 12, EnemyMovementType.Straight, null, enemyShield);
        // ③のボス：大きく、弓で撃つ。スキルを必ず落とす
        SkillData bossSkill = AssetDatabase.LoadAssetAtPath<SkillData>(BossDropSkill);
        GameObject patrolLeader = CreateEnemy("見回りの長", SpritePatrolLeader, null, ProfilePatrolLeader,
            260f, 0.4f, 12f, 60, EnemyMovementType.KeepDistance, enemyBow, null, obj =>
            {
                EnemyController ec = obj.GetComponent<EnemyController>();
                ec.dropSkills.Clear();
                if (bossSkill != null) ec.dropSkills.Add(bossSkill);
                ec.dropRate = 1f;   // 必ず落とす
                CircleCollider2D col = obj.GetComponent<CircleCollider2D>();
                if (col != null) col.radius = 0.4f;   // 体が大きいので当たり判定も広げる
            });

        // ─── 地面 ───
        if (AssetDatabase.LoadAssetAtPath<GroundLayerSet>(SealGroundSetPath) == null) GroundSetupMenu.CreateSealLayerSet();
        if (AssetDatabase.LoadAssetAtPath<GroundObjectSet>(SealObjectSetPath) == null) GroundSetupMenu.CreateSealObjectSet();
        GroundSetupMenu.CreateShoreSets();   // 岸辺の地面（本番の素材を入れ直す。調整した数値は残る）

        // ─── 大陸・ステージ ───
        CreateContinentAndStage(namelessPeople, patrolSpear, patrolBow, stick, stone, shieldVillager, patrolLeader,
            spear, shield);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("0章を作成しました（武器：" + WeaponFolder + "、敵：" + EnemyFolder + "、大陸・ステージ：" + Chapter0Folder + "）");
    }

    // ━━━ 大陸・ステージ ━━━
    //   0章は3ステージ（チュートリアルの内容は後で作り直す）
    //     ① 目覚め：武器の軌道・奪取。武器なしで始め、封印の石板の上で目覚める。少し先の木の枝と石を拾う
    //     ② 灯り  ：武器の攻撃と防御（地面は封印跡のまま）
    //     ③ 岸辺  ：属性。地面は封印跡に森の素材を混ぜ、地上に近づける
    //   ★ 既にあるステージのWave・配置は上書きしない（調整を消さないため）。地面の設定だけ入れ直す
    static void CreateContinentAndStage(GameObject nameless, GameObject patrolSpear, GameObject patrolBow,
        WeaponData stick, WeaponData stone, GameObject shieldVillager, GameObject patrolLeader,
        WeaponData spear, WeaponData shield)
    {
        EnsureFolder(Chapter0Folder);
        GroundLayerSet seal = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(SealGroundSetPath);
        GroundObjectSet sealObjects = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(SealObjectSetPath);
        GroundLayerSet shore = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(ShoreGroundSetPath);
        GroundObjectSet shoreObjects = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(ShoreObjectSetPath);

        // ① 目覚め
        //   目覚め：名もなき民を撃退するまで地面は止まる（チュートリアル）
        //   弓    ：弓の見回り兵が撃ってきたら、タップで持ち物を確かめる（初めてのスロー）
        //   槍    ：槍の見回り兵（②の前にホームで槍を装備する）
        System.Action<StageData> stage1Waves = stage =>
        {
            stage.waves.Add(NewWave("目覚め", 2.5f, 0.35f, false, (nameless, 2)));
            stage.waves.Add(NewWave("弓", 2.5f, 0.4f, false, (nameless, 2), (patrolBow, 1)));
            stage.waves.Add(NewWave("槍", 2f, 0.45f, false, (nameless, 2), (patrolSpear, 1)));
        };
        StageData s1 = LoadOrCreateStage(Stage1Path, "封印跡", "干上がった海の底。目を覚ました場所。", stage1Waves);
        // ★ 以前の構成（弓の見回り兵が最後）なら作り直す
        if (!s1.waves.Exists(w => w.waveName == "弓"))
        {
            s1.waves.Clear();
            s1.enemies.Clear();
            stage1Waves(s1);
            FillEnemyList(s1);
            Debug.Log("① 封印跡のWaveを、弓の見回り兵が先に出る構成に作り直しました");
        }
        s1.startWithoutWeapons = true;
        if (s1.setPieces.Count == 0) AddStage1SetPieces(s1);
        if (s1.weaponPickups.Count == 0)
        {
            // 少し先に落ちている（画面の中に見える位置）。敵が近づくと、チュートリアルが拾わせる
            s1.weaponPickups.Add(new StageWeaponPickup { weapon = stick, position = new Vector2(-0.8f, 2.2f) });
            s1.weaponPickups.Add(new StageWeaponPickup { weapon = stone, position = new Vector2(0.8f, 2.6f) });
        }
        SetGround(s1, seal, sealObjects);

        // ② 灯り
        StageData s2 = LoadOrCreateStage(Stage2Path, "封印跡の外れ", "見回りの灯りが近づいてくる。", stage =>
        {
            stage.waves.Add(NewWave("灯り", 2.5f, 0.4f, false, (nameless, 3)));
            stage.waves.Add(NewWave("槍", 2.2f, 0.45f, false, (nameless, 2), (patrolSpear, 2)));
            stage.waves.Add(NewWave("弓", 2f, 0.45f, false, (nameless, 2), (patrolSpear, 1), (patrolBow, 2)));
        });
        SetGround(s2, seal, sealObjects);
        // ★ 最後に盾持ちの村人（盾を奪う。③の前にホームで装備する）
        if (shieldVillager != null && s2.waves.Count > 0 &&
            !s2.waves.Exists(w => w.enemyEntries.Exists(e => e.enemyPrefab == shieldVillager)))
        {
            s2.waves[s2.waves.Count - 1].enemyEntries.Add(new EnemySpawnEntry { enemyPrefab = shieldVillager, count = 1 });
            s2.enemies.Clear();
            FillEnemyList(s2);
            Debug.Log("② の最後のWaveに盾持ちの村人を加えました");
        }
        // ② の前に、ホームで①で奪った槍を装備する案内。回復スキルを持たせる
        s2.homeEquipWeapon = spear;
        s2.grantSkill = AssetDatabase.LoadAssetAtPath<SkillData>(HealSkillPath);
        EditorUtility.SetDirty(s2);

        // ③ 岸辺：盾持ちで「攻撃を防ぐ物がある」ことを見せ、最後に見回りの長（スキルを必ず落とす）
        System.Action<StageData> stage3Waves = stage =>
        {
            stage.waves.Add(NewWave("岸辺", 2.5f, 0.45f, false, (nameless, 3), (patrolBow, 1)));
            stage.waves.Add(NewWave("盾", 2.2f, 0.45f, false, (shieldVillager, 2), (nameless, 2)));
            stage.waves.Add(NewWave("見回りの長", 2f, 0.4f, false, (patrolLeader, 1), (shieldVillager, 1), (nameless, 2)));
        };
        StageData s3 = LoadOrCreateStage(Stage3Path, "岸辺", "海の名残が途切れ、土と草が混ざりはじめる。", stage3Waves);
        // ★ 盾持ち・見回りの長が入る前の仮のWaveなら、作り直す
        if (patrolLeader != null && !s3.waves.Exists(w => w.enemyEntries.Exists(e => e.enemyPrefab == patrolLeader)))
        {
            s3.waves.Clear();
            s3.enemies.Clear();
            stage3Waves(s3);
            FillEnemyList(s3);
            Debug.Log("③ 岸辺のWaveを、盾持ち・見回りの長の入った構成に作り直しました");
        }
        SetGround(s3, shore, shoreObjects);
        // ③ の前に、ホームで②で奪った盾を装備する案内
        s3.homeEquipWeapon = shield;
        EditorUtility.SetDirty(s3);

        ContinentData continent = AssetDatabase.LoadAssetAtPath<ContinentData>(ContinentPath);
        if (continent == null)
        {
            continent = ScriptableObject.CreateInstance<ContinentData>();
            continent.continentNumber = 0;
            continent.continentName = "封印跡";
            AssetDatabase.CreateAsset(continent, ContinentPath);
        }
        continent.stages.RemoveAll(st => st == null);
        foreach (StageData st in new[] { s1, s2, s3 })
            continent.stages.Remove(st);
        continent.stages.InsertRange(0, new[] { s1, s2, s3 });
        EditorUtility.SetDirty(continent);
    }

    static StageData LoadOrCreateStage(string path, string name, string description, System.Action<StageData> fillWaves)
    {
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        if (stage != null) return stage;

        stage = ScriptableObject.CreateInstance<StageData>();
        stage.stageName = name;
        stage.description = description;
        stage.isUnlocked = true;
        stage.sceneName = "main";
        stage.goldReward = 50;
        stage.deathCoinReward = 0;
        fillWaves(stage);
        FillEnemyList(stage);
        AssetDatabase.CreateAsset(stage, path);
        return stage;
    }

    // ステージ詳細に出す出現敵の一覧（見回り兵は槍・弓をまとめる）
    internal static void FillEnemyList(StageData stage)
    {
        foreach (WaveData w in stage.waves)
            foreach (EnemySpawnEntry e in w.enemyEntries)
            {
                string enemyName = e.enemyPrefab.name.StartsWith("見回り兵") ? "見回り兵" : e.enemyPrefab.name;
                EnemyAppearInfo info = stage.enemies.Find(i => i.enemyName == enemyName);
                if (info == null)
                {
                    info = new EnemyAppearInfo { enemyName = enemyName, count = 0, isUnlocked = true };
                    stage.enemies.Add(info);
                }
                info.count += e.count;
            }
        EditorUtility.SetDirty(stage);
    }

    static void SetGround(StageData stage, GroundLayerSet ground, GroundObjectSet objects)
    {
        stage.groundLayerSet = ground;
        stage.groundObjectSet = objects;
        EditorUtility.SetDirty(stage);
    }

    // ① の開始地点：封印の石板（魔法陣）の上で目覚める。周りに崩れた柱・割れた鎖・祠
    //   位置はプレイヤーの開始位置から（ユニット。画面の横幅は約5.6）。StageData の Inspector で調整できる
    static void AddStage1SetPieces(StageData stage)
    {
        void Add(string path, float x, float y, float scale = 1f, bool flip = false, bool floor = false)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"配置する画像が見つかりません：{path}");
                return;
            }
            stage.setPieces.Add(new StageSetPiece { sprite = sprite, position = new Vector2(x, y), scale = scale, flipX = flip, onFloor = floor });
        }

        Add(SealCirclePath, 0f, 0f, 0.75f, false, true);
        Add($"{SealObjectFolder}/pillar_standing_00.png", -2.0f, 0.7f);
        Add($"{SealObjectFolder}/pillar_leaning_00.png", 2.1f, 1.2f);
        Add($"{SealObjectFolder}/pillar_fallen_00.png", -1.8f, -1.9f, 1f, true);
        Add($"{SealObjectFolder}/pillar_standing_00.png", 2.0f, -1.4f, 1f, true);
        Add($"{SealObjectFolder}/chain_broken_00.png", 1.2f, -0.6f);
        Add($"{SealObjectFolder}/chain_broken_00.png", -1.1f, 1.5f, 1f, true);
        Add($"{SealObjectFolder}/shrine_00.png", -2.2f, 3.6f);
    }

    internal static WaveData NewWave(string name, float interval, float scrollSpeed, bool special,
        params (GameObject prefab, int count)[] entries)
    {
        WaveData wave = new WaveData
        {
            waveName = name,
            spawnInterval = interval,
            scrollMode = ScrollMode.Constant,
            scrollSpeed = scrollSpeed,
            fastForwardDistance = 20f,
            fastForwardSpeed = 20f,
            isSpecialWave = special,
        };
        wave.enemyEntries.Clear();
        foreach (var e in entries)
            if (e.prefab != null)
                wave.enemyEntries.Add(new EnemySpawnEntry { enemyPrefab = e.prefab, count = e.count });
        return wave;
    }

    static List<Sprite> LoadSprites(string folder)
    {
        List<Sprite> list = new List<Sprite>();
        if (!AssetDatabase.IsValidFolder(folder)) return list;
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if (sprite != null) list.Add(sprite);
        }
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list;
    }

    // ━━━ 武器 ━━━（1章のメニューからも使う。folder を省くと0章の武器のフォルダ）
    internal static WeaponData CreateWeapon(string fileName, string templatePath, string spritePath, Vector2 scale,
        string displayName, string description, float basePower, System.Action<WeaponData> setup, string folder = null)
    {
        string path = $"{folder ?? WeaponFolder}/{fileName}.asset";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null) Debug.LogWarning($"画像が見つかりません：{spritePath}（Unityに取り込まれているか確認）");

        WeaponData existing = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (existing != null)
        {
            // 既にある：見た目（画像・大きさ）だけ入れ直す
            existing.weaponSprite = sprite;
            existing.iconSprite = sprite;
            existing.weaponScale = scale;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        WeaponData template = AssetDatabase.LoadAssetAtPath<WeaponData>(templatePath);
        if (template == null)
        {
            Debug.LogError($"ひな形が見つかりません：{templatePath}");
            return null;
        }

        WeaponData w = Object.Instantiate(template);
        w.name = fileName;
        w.weaponName = displayName;
        w.description = description;
        w.rarity = WeaponRarity.C;
        w.shopPrice = 0;
        w.weaponSprite = sprite;
        w.iconSprite = sprite;
        w.weaponScale = scale;
        w.element = WeaponElement.Physical;
        w.stealResult = null;

        // 強さ：Lv1 を basePower にして、レベルごとに2割ずつ上げる
        if (w.levelData != null)
            for (int i = 0; i < w.levelData.Length; i++)
                if (w.levelData[i] != null)
                    w.levelData[i].attackPower = Mathf.Round(basePower * (1f + 0.2f * i));

        setup(w);
        AssetDatabase.CreateAsset(w, path);
        return w;
    }

    // 石の弾：練習の弓の矢をひな形に、見た目だけ石にする
    static GameObject CreateStoneProjectile()
    {
        string path = $"{ProjectileFolder}/Projectile_Stone.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        WeaponData bowTemplate = AssetDatabase.LoadAssetAtPath<WeaponData>(RangedTemplate);
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteStone);
        if (bowTemplate == null || bowTemplate.projectilePrefab == null || sprite == null) return null;

        GameObject obj = Object.Instantiate(bowTemplate.projectilePrefab);
        obj.name = "Projectile_Stone";
        obj.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
        SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Simple;
        }
        BoxCollider2D box = obj.GetComponent<BoxCollider2D>();
        if (box != null) box.size = new Vector2(0.8f, 0.8f);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    // ━━━ 敵 ━━━
    //   spritePath：見た目が1種類の時。variants：見た目を毎回ランダムに選ぶ時（EnemySpriteVariants）
    internal static GameObject CreateEnemy(string name, string spritePath, List<Sprite> variants, string profilePath,
        float hp, float speed, float power, int gold, EnemyMovementType movement,
        WeaponData rangedWeapon, WeaponData meleeWeapon, System.Action<GameObject> extraSetup = null)
    {
        string path = $"{EnemyFolder}/{name}.prefab";
        Sprite sprite = spritePath != null
            ? AssetDatabase.LoadAssetAtPath<Sprite>(spritePath)
            : variants != null && variants.Count > 0 ? variants[0] : null;
        if (sprite == null) Debug.LogWarning($"{name}：画像が見つかりません（Unityに取り込まれているか確認）");

        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            // 既にある：見た目だけ入れ直す
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            SetBodySprite(contents, sprite);
            SetVariants(contents, variants);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyTemplate);
        if (template == null)
        {
            Debug.LogError($"ひな形が見つかりません：{EnemyTemplate}");
            return null;
        }

        GameObject obj = Object.Instantiate(template);
        obj.name = name;
        SetBodySprite(obj, sprite);
        SetVariants(obj, variants);

        EnemyController ec = obj.GetComponent<EnemyController>();
        ec.profile = AssetDatabase.LoadAssetAtPath<EnemyProfile>(profilePath);
        ec.maxHP = hp;
        ec.moveSpeed = speed;
        ec.basePower = power;
        ec.goldDrop = gold;
        ec.movementType = movement;
        ec.dropItems.Clear();   // 持っていない物は落とさない
        ec.dropSkills.Clear();
        if (ec.encyclopedia != null)
        {
            ec.encyclopedia.displayName = name;
            ec.encyclopedia.icon = sprite;
        }

        // 武器：遠距離（EnemyWeapon）はひな形の弓兵に付いている。無ければ外す
        EnemyWeapon ranged = obj.GetComponent<EnemyWeapon>();
        if (rangedWeapon != null && ranged != null) ranged.weaponData = rangedWeapon;
        else if (ranged != null) Object.DestroyImmediate(ranged);

        if (meleeWeapon != null)
        {
            EnemyMeleeWeapon melee = obj.AddComponent<EnemyMeleeWeapon>();
            melee.weaponData = meleeWeapon;
            melee.weaponOffset = new Vector2(0.5f, 0f);
        }

        extraSetup?.Invoke(obj);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    static void SetVariants(GameObject root, List<Sprite> variants)
    {
        if (variants == null || variants.Count == 0) return;
        EnemySpriteVariants v = root.GetComponent<EnemySpriteVariants>();
        if (v == null) v = root.AddComponent<EnemySpriteVariants>();
        v.variants = new List<Sprite>(variants);
    }

    // 体の画像（HPバー以外の SpriteRenderer）を差し替える
    static void SetBodySprite(GameObject root, Sprite sprite)
    {
        if (sprite == null) return;
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.GetComponentInParent<Canvas>() != null) continue;
            sr.sprite = sprite;
            return;
        }
    }

    internal static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
    }
}
