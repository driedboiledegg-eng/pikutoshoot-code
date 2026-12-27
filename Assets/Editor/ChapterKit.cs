using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 5章からの「N章を作成」メニューの共通の道具（2026-11-02）。4章の Chapter4SetupMenu の中身を、章の番号だけ変えて使えるようにした
//   使い方：ChapterKit k = new ChapterKit(5); k.Weapon(...); k.Enemy(...); k.Stage(...)
//   武器      ：プレイヤー用 PN_～ と、敵用 EN_～（EnemyCopy。奪うとプレイヤー用になる）。絵は Assets/assets/weapons/cN_<名前>_00.png
//   敵        ：Prefab/Enemy/<名前>.prefab。絵は Assets/assets/enemies/<art>/<art>_00.png、部品は EnemyPartsMenu.Apply
//   ステージ  ：CN_Stage01〜12。地面・地上物のセット、Wave（陣形）、勝利条件
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ChapterKit
{
    public readonly int N;
    public readonly string WeaponFolder, FX, ContinentPath;
    public const string AccessoryFolder = "Assets/Resources/AccessoryData";
    public const string StoryData = "Assets/Resources/StoryData";
    public const string EnemyFolder = "Assets/Prefab/Enemy";
    public const string StageFolder = "Assets/Resources/StageData";
    public const string GroundData = "Assets/Resources/GroundData";
    public const string A = "Assets/assets";
    public const string ThrowTemplate = "Assets/Resources/WeaponData/Chapter1/P_HandAxe.asset";
    public const string LaserTemplate = "Assets/Resources/WeaponData/Prototype_Weapon/M_A_R_PiercingBeamGun.asset";
    public const float StealChance = 0.2f;
    public bool rebuildWaves;
    public int goldReward = 480, deathCoinReward = 9;

    public static readonly Vector2 LongScale = Chapter0SetupMenu.LongWeaponScale;
    public static readonly Vector2 SquareScale = new Vector2(0.36f, 0.36f);
    public const FormationRank N0 = FormationRank.None, Fr = FormationRank.Front, Mi = FormationRank.Middle, Bk = FormationRank.Back;

    public ChapterKit(int chapter)
    {
        N = chapter;
        WeaponFolder = $"Assets/Resources/WeaponData/Chapter{N}";
        FX = $"{A}/effects/ch{N}";
        ContinentPath = $"{StageFolder}/Continent_{N:00}_Data.asset";
        Chapter0SetupMenu.EnsureFolder(WeaponFolder);
    }

    public Sprite Fx(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/{n}.png");
    public static WeaponData Load(string path) => AssetDatabase.LoadAssetAtPath<WeaponData>(path);

    // ━━━ 武器 ━━━
    public WeaponData Weapon(string id, string sprite, string name, string description, WeaponRarity rarity,
        WeaponElement element, string template, Vector2 scale, System.Action<WeaponData> setup)
    {
        // ★ 2026-11-08 作り直しの絵：「v2:ch5_blood_blade_idle」のように書くと Assets/assets/weapons/v2/ から読む（docs/WEAPON_ART_PLAN.md）
        string spritePath = sprite.StartsWith("v2:") ? $"{A}/weapons/v2/{sprite.Substring(3)}.png" : $"{A}/weapons/c{N}_{sprite}_00.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(spritePath) == null) Debug.LogWarning($"{N}章：武器の絵がありません：{spritePath}");
        WeaponData w = Chapter0SetupMenu.CreateWeapon($"P{N}_{id}", template, spritePath, scale, name, description, 10f, _ => { }, WeaponFolder);
        if (w == null) return null;
        w.weaponName = name; w.description = description; w.rarity = rarity; w.element = element;
        w.stealResult = null; w.shopPrice = 0;
        ClearChapterFields(w);
        setup(w);
        EditorUtility.SetDirty(w);
        return w;
    }

    public WeaponData EnemyCopy(WeaponData player)
    {
        if (player == null) return null;
        string file = player.name.Replace($"P{N}_", $"E{N}_");
        string path = $"{WeaponFolder}/{file}.asset";
        WeaponData e = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
        if (e == null) { e = Object.Instantiate(player); AssetDatabase.CreateAsset(e, path); }
        EditorUtility.CopySerialized(player, e);
        e.name = file;
        e.weaponName = player.weaponName + "（敵）";
        e.stealResult = player;
        e.stealChance = StealChance;
        EditorUtility.SetDirty(e);
        return e;
    }

    // 4章・5章以降の仕組みの項目を全部戻す（武器ごとに使う物だけ入れる）
    // ★ 2026-11-08 作り直しの絵（Assets/assets/weapons/v2/<名前>.png）
    public static Sprite V2(string name) => string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/weapons/v2/{name}.png");
    public static Sprite[] V2s(params string[] names)
    {
        if (names == null || names.Length == 0) return new Sprite[0];
        Sprite[] r = new Sprite[names.Length];
        for (int i = 0; i < names.Length; i++) { r[i] = V2(names[i]); if (r[i] == null) Debug.LogWarning($"作り直しの絵がありません：{names[i]}"); }
        return r;
    }
    // 攻撃の絵・弾の絵（と大きさ）・分離・設置の絵をまとめて付ける
    public static void Art(WeaponData w, string attack = null, string bullet = null, float bulletScale = 1f, string[] parts = null, string[] placed = null,
        string bigShot = null, string alt = null, string split = null)
    {
        w.attackSprite = V2(attack); w.projectileSprite = V2(bullet); w.projectileSpriteScale = bulletScale;
        w.partSprites = parts != null ? V2s(parts) : new Sprite[0]; w.placedSprites = placed != null ? V2s(placed) : new Sprite[0];
        w.bigShotSprite = V2(bigShot); w.altProjectileSprite = V2(alt); w.splitSprite = V2(split);
        if (w.projectileSprite != null && w.projectilePrefab == null)
            w.projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/test_Bullet/Arrow.prefab");
    }

    public static void ClearChapterFields(WeaponData w)
    {
        // ★ 2026-11-08 作り直し（1〜5章）の欄
        w.attackSprite = null; w.projectileSprite = null; w.projectileSpriteScale = 1f; w.partSprites = new Sprite[0]; w.placedSprites = new Sprite[0];
        w.bigShotEvery = 0; w.bigShotPower = 2f; w.bigShotScale = 1.25f; w.bigShotSprite = null; w.bigShotPierce = true; w.distancePowerMax = 0f; w.nearPowerMax = 0f; w.gatherRadius = 0f; w.burstGrow = 0;
        w.smallTargetBonus = 0f; w.smallTargetHpMax = 60f;
        w.spreadCount = 0; w.spreadAngle = 12f; w.hitboxGrowScale = 0f; w.hitboxGrowSeconds = 1.5f; w.allAroundStrike = false; w.backstabBonus = 0f;
        w.alwaysPierce = false; w.mirrorTwin = false; w.preferDamagedBullets = false;
        w.boomerangFlight = false; w.returnPower = 1f; w.hideWhileFlying = false; w.placeGuardSeconds = 0f; w.placeGuardRadius = 0.9f; w.placeGuardReflect = false;
        w.missPlaceSeconds = 0f; w.missPlaceDamageRate = 0.5f; w.chainBallLook = false;
        w.impactShockRadius = 0f; w.impactShockRate = 0.5f; w.lastBurstCrit = false; w.burstGuardRadius = 0f; w.armorPowerRate = 0f; w.floatingOrb = false;
        w.orbSpeed = 4f; w.resonanceRate = 0f; w.resonanceMarks = 3; w.altProjectileSprite = null;
        w.stoppedTargetBonus = 0f; w.countPowerPerHit = 0f; w.countPowerMax = 0.5f; w.comboBonus = 0f; w.growHits = 0; w.growPower = 5f;
        w.laneGuardSeconds = 0f; w.laneGuardLength = 4.5f; w.laneGuardWidth = 0.4f; w.splitGuardCount = 0; w.splitSprite = null; w.attackDelaySeconds = 0f;
        w.loneTargetBonus = 0f; w.loneRadius = 2f; w.pincerShot = false; w.stickySeconds = 0f; w.stickyBurstRadius = 1.2f; w.stickyBurstRate = 2f;
        w.orbitBoostPerHit = 0f; w.orbitBoostMax = 0.5f; w.chainWall = false; w.chainWallRefill = 3f;
        w.bleedPerHit = 0f; w.ringGuardCount = 0; w.ringGuardRadius = 1.1f; w.spinGuardPooled = false; w.hookPullRadius = 0f;
        w.miasmaSeconds = 0f; w.miasmaRate = 0.01f; w.miasmaRadius = 1.2f; w.curseMoveRate = 0f; w.curseSeconds = 3f; w.bloodCostPerBulletHp = 0f;
        w.finisherPower = 0f; w.attackDownRate = 0f; w.attackDownSeconds = 3f; w.barrierPooled = false; w.enemyAttackPowerRate = 0f;
        w.fullHpPower = 0f; w.lowHpPower = 0.6f; w.bloodCostOnHit = false; w.oathShieldMax = 0f;
        w.strongHoming = 0f; w.homingAccel = 0.6f; w.sizePowerRate = 0f; w.crackAnySize = false; w.skyBoltRadius = 0f; w.skyBoltDelay = 0.7f; w.hpRatioHits = 0;
        w.fragmentCount = 0; w.fragmentRate = 0.4f; w.trailSeconds = 0f; w.trailRate = 0.15f; w.fallFromAbove = false; w.moonCycleSeconds = 0f; w.moonMinMultiplier = 3f;
        w.afterimageSeconds = 0f; w.twinOrbitGuard = false; w.grindOrbitRadius = 0f; w.placeGuardTrap = false; w.laneFlow = false; w.talismanReflect = false; w.percentMaxHpDamage = 0f;
        w.twinTargetShot = false; w.twinTargetRate = 0.7f; w.wideShotScale = 0f; w.unyielding = false; w.killGrowthPer = 0; w.killGrowthMax = 0.5f; w.soulLinkSeconds = 0f; w.soulLinkRate = 0.5f;
        w.targetStrongest = false; w.strongestBonus = 0.5f; w.orbitLapGuard = false; w.silenceSeconds = 0f; w.executeByOwnHp = false; w.payShortfall = false;
        w.windJumps = 0; w.barrierBreakRate = 0f; w.starfallAll = false; w.shadowSinkSeconds = 0f; w.bloodMarkSeconds = 0f; w.bloodMarkRate = 0.3f; w.hpRatioTempo = false; w.blockToPower = false;
        w.armorShred = 0f; w.stunOnHit = 0f; w.releaseShockwave = 0f; w.fissureSeconds = 0f; w.spinRounds = 0; w.spinPull = 0f;
        w.blockStackBonus = 0f; w.spinGuardSeconds = 0f; w.fuseSeconds = 0f; w.releaseVolley = 0; w.bannerSeconds = 0f; w.twinStrike = false;
        w.pullDistance = 0f; w.pierceBehind = 0f; w.steamBurstRadius = 0f; w.rampPerHit = 0f; w.grindSeconds = 0f; w.grindDamageRate = 0.25f;
        w.ramCollisionRate = 0f; w.lightningJumps = 0; w.lightningRamp = 0.25f; w.lightningRange = 2.6f; w.lightningReturn = false;
        w.mineTriggerRadius = 0f; w.clockworkSeconds = 0f; w.ventMinBullets = 0; w.rodAbsorbCount = 0; w.rodPullRadius = 2.2f;
        w.alchemyBurstRadius = 0f; w.alchemyBurstRate = 1.5f;
        w.burnSeconds = 0f; w.burnSpread = false; w.chillPerHit = 0f; w.healOnHit = 0f; w.tauntPull = false; w.barrierPanels = 0;
        w.barrierHits = 3; w.barrierSeconds = 6f; w.barrierSprite = null; w.lineSweep = 0f; w.bloodCost = 0f;
        w.goldOnHit = 0; w.ignoreGuard = false; w.linkCount = 0; w.linkRatio = 0.5f; w.linkSeconds = 6f;
        w.poisonPerHit = 0f; w.pinSeconds = 0f; w.idleChargeMax = 0f; w.bloodRefund = false;
        w.hpPowerRate = 0f; w.counterRate = 0f;
        w.crackHits = 0; w.shotsVsBig = 0; w.chargeToStrike = 0; w.giantGuard = false;
        w.paidHpPowerRate = 0f; w.everyThirdShot = false; w.solarHeatRatio = 0f;
        w.soulDrain = false;
    }

    public static void Melee(WeaponData w, MeleeMotion motion, WeaponType type)
    {
        w.moveType = WeaponMoveType.Melee; w.meleeMotion = motion; w.weaponType = type; w.projectilePrefab = null; w.projectileSpinSpeed = 0f;
    }
    public static void Ranged(WeaponData w, RangedMotion motion, WeaponType type)
    {
        w.moveType = WeaponMoveType.Ranged; w.rangedMotion = motion; w.weaponType = type;
    }
    public static void Laser(WeaponData w, WeaponType type)
    {
        w.moveType = WeaponMoveType.InstantLaser; w.rangedMotion = RangedMotion.Cast; w.weaponType = type;
    }
    public static void Orbit(WeaponData w, float radius, float holdRadius, float speed, float holdSpeed, float changeTime)
    {
        w.defaultRadius = radius; w.altRadius = holdRadius; w.orbitSpeed = speed; w.orbitSpeedAtMax = holdSpeed; w.radiusChangeTime = changeTime;
    }
    public static void Shape(WeaponData w, float ellipseRatio, float precession)
    {
        w.orbitShape = ellipseRatio >= 0.999f && precession == 0f ? OrbitShape.Circle : OrbitShape.Ellipse;
        w.orbitEllipseRatio = ellipseRatio; w.orbitPrecessionSpeed = precession;
    }
    public static void Timing(WeaponData w, float range, float firing, float postFire, float charging)
    {
        w.attackRange = range; w.firingDuration = firing; w.postFireDuration = postFire; w.chargingDuration = charging;
    }
    // 1〜4章と同じ上がり方：基礎攻撃力はレベルごとに4割、攻撃参照率は1割
    public static void Power(WeaponData w, float basePower, float referenceRate, float defenseBreak)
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
    public static void Hits(WeaponData w, int count) => w.slashCount = count;
    public static void Targets(WeaponData w, int count) => WeaponPersonalityMenu.Targets(w, count);
    public static void Engrave(WeaponData w, params (UniqueEffectType, float, float)[] perLevel) => WeaponPersonalityMenu.Engrave(w, perLevel);
    public static void Shot(WeaponData w, float speed, float spin, int burst, float knockback)
    {
        w.projectileSpeed = speed; w.projectileSpinSpeed = spin; w.burstCount = burst; w.hitKnockback = knockback;
    }

    // 武器の絵そのものを弾にする
    public void Thrown(WeaponData w, string name, float scale)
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
            obj = Object.Instantiate(template.projectilePrefab); obj.name = name;
        }
        Vector2 s = w.weaponScale * WeaponBase.SizeMultiplier * scale;
        obj.transform.localScale = new Vector3(s.x, s.y, 1f);
        SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) { sr.sprite = w.weaponSprite; sr.drawMode = SpriteDrawMode.Simple; }
        BoxCollider2D box = obj.GetComponent<BoxCollider2D>();
        if (box != null) { Vector2 size = w.weaponSprite.bounds.size; float side = Mathf.Max(size.x, size.y) * 0.7f; box.size = new Vector2(side, side); box.offset = Vector2.zero; }
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        if (exists) PrefabUtility.UnloadPrefabContents(obj); else Object.DestroyImmediate(obj);
        w.projectilePrefab = prefab;
        EditorUtility.SetDirty(w);
    }

    // ━━━ アクセサリ ━━━
    public AccessoryData Accessory(string file, string sprite, string name, string description, int rarity, AccessoryEffectType type, float[] perLevel)
    {
        string path = $"{AccessoryFolder}/{file}.asset";
        AccessoryData a = AssetDatabase.LoadAssetAtPath<AccessoryData>(path);
        bool isNew = a == null;
        if (isNew) a = ScriptableObject.CreateInstance<AccessoryData>();
        a.accessoryName = name; a.description = description; a.rarity = rarity; a.shopPrice = 0;
        a.iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/accessories/{sprite}.png");
        a.levelData = new AccessoryLevelData[5];
        for (int i = 0; i < 5; i++)
            a.levelData[i] = new AccessoryLevelData { unlockedEffects = new List<AccessoryUniqueEffect> { new AccessoryUniqueEffect { effectType = type, effectValue = perLevel[i] } } };
        if (isNew) AssetDatabase.CreateAsset(a, path);
        EditorUtility.SetDirty(a);
        return a;
    }

    // ━━━ 敵 ━━━
    public GameObject Enemy(string name, string art, string profile, EnemyClass cls, float hp, float speed, float power, int gold, float defense,
        EnemyMovementType movement, WeaponData ranged, WeaponData melee, System.Action<GameObject> extra = null)
    {
        System.Action<GameObject> all = obj =>
        {
            EnemyController ec = obj.GetComponent<EnemyController>();
            if (ec != null) ec.defensePower = defense;
            extra?.Invoke(obj);
        };
        if (AssetDatabase.LoadAssetAtPath<Sprite>($"{A}/enemies/{art}/{art}_00.png") == null) Debug.LogWarning($"{N}章：敵の絵がありません：{A}/enemies/{art}/{art}_00.png");
        string profilePath = EnsureProfile(profile, name, cls);
        Chapter0SetupMenu.CreateEnemy(name, $"{A}/enemies/{art}/{art}_00.png", null, profilePath, hp, speed, power, gold, movement, ranged, melee, all);
        Refresh(name, hp, speed, power, gold, movement, ranged, melee, all);
        // 部品の配置（layout.json）が無い絵（0・1章の1枚絵。12章の仮の敵など）は、部品を組まずに1枚絵のまま
        if (System.IO.File.Exists($"{A}/enemies/{art}/layout.json")) EnemyPartsMenu.Apply(art, name);
        else Debug.LogWarning($"{N}章：{name} は部品の配置が無いので1枚絵のまま（{A}/enemies/{art}）");
        return LoadEnemy(name);
    }

    void Refresh(string name, float hp, float speed, float power, int gold, EnemyMovementType movement, WeaponData ranged, WeaponData melee, System.Action<GameObject> extra)
    {
        string path = $"{EnemyFolder}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemyController ec = root.GetComponent<EnemyController>();
        if (ec != null) { ec.maxHP = hp; ec.moveSpeed = speed; ec.basePower = power; ec.goldDrop = gold; ec.movementType = movement; }
        EnemyWeapon rw = root.GetComponent<EnemyWeapon>();
        if (rw != null && ranged != null) rw.weaponData = ranged;
        else if (rw != null) Object.DestroyImmediate(rw);
        else if (ranged != null) Debug.LogWarning($"{N}章：{name} に遠距離の武器を付けられません（Prefab を消して作り直す）");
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

    public static void Big(GameObject obj, float radius) { CircleCollider2D col = obj.GetComponent<CircleCollider2D>(); if (col != null) col.radius = radius; }
    public static void Hold(GameObject obj, AccessoryData accessory) { EnemyController ec = obj.GetComponent<EnemyController>(); if (ec != null) ec.heldAccessory = accessory; }
    public static void FirstDrop(GameObject obj) { EnemyController ec = obj.GetComponent<EnemyController>(); if (ec != null) ec.guaranteedFirstWeapon = true; }
    public static void Drops(GameObject obj, float rate, params WeaponData[] items)
    {
        EnemyController ec = obj.GetComponent<EnemyController>();
        if (ec == null) return;
        ec.dropItems = new List<WeaponData>(); foreach (WeaponData w in items) if (w != null) ec.dropItems.Add(w);
        ec.dropRate = rate;
    }

    public string EnsureProfile(string file, string jobName, EnemyClass cls)
    {
        string path = $"{StoryData}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<EnemyProfile>(path) == null)
        {
            if (!AssetDatabase.CopyAsset($"{StoryData}/Profile_Farmer.asset", path)) return path;
            EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
            p.jobName = jobName; p.portrait = null;
            p.memos = new List<EnemyMemo> { new EnemyMemo { fromChapter = N, text = "【仮】" } };
            EditorUtility.SetDirty(p);
        }
        EnemyProfile profile = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
        if (profile != null && profile.enemyClass != cls) { profile.enemyClass = cls; EditorUtility.SetDirty(profile); }
        return path;
    }

    public static void Entrance(string profileFile)
    {
        EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>($"{StoryData}/{profileFile}.asset");
        if (p == null || p.entranceCinematic) return;
        p.entranceCinematic = true; EditorUtility.SetDirty(p);
    }

    public static void SetPortrait(string profileFile, string spritePath)
    {
        EnemyProfile p = AssetDatabase.LoadAssetAtPath<EnemyProfile>($"{StoryData}/{profileFile}.asset");
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (p == null || s == null) return;
        p.portrait = s; EditorUtility.SetDirty(p);
    }
    public void Portrait(string profileFile, string name) => SetPortrait(profileFile, $"{A}/story/portraits/{name}_portrait.png");

    // 脅威Dの名もなき民：4〜9章のボス戦で無限に湧く肉壁（2026-11-02）
    public static GameObject Nameless => LoadEnemy("名もなき民");
    public static GameObject LoadEnemy(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");

    // ━━━ ステージ ━━━
    public GroundLayerSet Layers(string name, int seed, string folder)
    {
        string path = $"{GroundData}/Ground_C{N}_{name}.asset";
        bool isNew = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(path) == null;
        GroundLayerSet set = GroundSetupMenu.CreateLayerSet(new[]
        {
            GroundSetupMenu.LoadSprites($"{A}/{folder}/L1_base"), GroundSetupMenu.LoadSprites($"{A}/{folder}/L2_moss"),
            GroundSetupMenu.LoadSprites($"{A}/{folder}/L3_undergrowth"), GroundSetupMenu.LoadSprites($"{A}/{folder}/L4_decor"),
        }, path);
        if (isNew) { set.seed = seed; EditorUtility.SetDirty(set); }
        return set;
    }

    // 地面の名前が "cN_浜" のように章の印付き（前の章と同じ名前のフォルダがある時）なら、ファイル名の印は "cN_浜_"
    string Base(string ground) => ground.StartsWith($"c{N}_") ? ground.Substring(3) : ground;

    // 地上物のセット：objects_<ground> の中の cN_<ground>_* 全部（kinds を渡した時はその物だけ）
    public GroundObjectSet Objects(string name, int seed, float density, string ground, params string[] kinds)
    {
        string root = $"{A}/objects_{ground}";
        ground = Base(ground);
        string path = $"{GroundData}/Objects_C{N}_{name}.asset";
        bool isNew = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(path) == null;
        HashSet<string> only = null;
        if (kinds != null && kinds.Length > 0) { only = new HashSet<string>(); foreach (string k in kinds) only.Add($"c{N}_{ground}_{k}"); }
        GroundObjectSet set = GroundSetupMenu.CreateObjectSet(new[] { root }, path, only);
        if (isNew) set.seed = seed;
        set.density = density;
        if (only != null) set.entries.RemoveAll(x => !only.Contains(x.name));
        EditorUtility.SetDirty(set);
        return set;
    }

    public void Tune(GroundObjectSet set, string ground, string kind, float weight, float minDistanceFromCenter, float noiseMin)
    {
        GroundObjectEntry entry = set.entries.Find(x => x.name == $"c{N}_{Base(ground)}_{kind}");
        if (entry == null) return;
        entry.weight = weight; entry.minDistanceFromCenter = minDistanceFromCenter; entry.noiseMin = noiseMin; entry.noiseMax = 1f;
        EditorUtility.SetDirty(set);
    }

    public ContinentData Continent()
    {
        ContinentData c = AssetDatabase.LoadAssetAtPath<ContinentData>(ContinentPath);
        if (c == null) Debug.LogError($"{N}章の大陸データが見つかりません：{ContinentPath}");
        return c;
    }

    public StageData Stage(int number, string name, string description, string image, GroundLayerSet ground, GroundObjectSet objects,
        Vector2 mapPosition, float hpScale, float powerScale, System.Action<StageData> fillWaves, System.Action<StageData> setPieces = null)
    {
        string path = $"{StageFolder}/C{N}_Stage{number:00}_Data.asset";
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        bool isNew = stage == null;
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageData>();
            stage.isUnlocked = number == 1; stage.sceneName = "main"; stage.goldReward = goldReward; stage.deathCoinReward = deathCoinReward;
            StageData c1 = AssetDatabase.LoadAssetAtPath<StageData>($"{StageFolder}/C1_Stage01_Data.asset");
            if (c1 != null) stage.battleBGM = c1.battleBGM;   // 【仮】BGM は1章の物を借りる
        }
        stage.stageName = name; stage.description = description; stage.mapPosition = mapPosition;
        stage.enemyHpScale = hpScale; stage.enemyPowerScale = powerScale;
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/UI/Stages/ch{N}_{image}.png");
        if (icon != null) stage.stageImage = icon; else Debug.LogWarning($"{N}章：ステージの絵がありません：ch{N}_{image}");
        stage.groundLayerSet = ground; stage.groundObjectSet = objects;
        stage.setPieces.Clear();
        setPieces?.Invoke(stage);
        if (stage.waves.Count == 0 || rebuildWaves)
        {
            stage.waves.Clear(); stage.enemies.Clear();
            fillWaves(stage);
            Chapter0SetupMenu.FillEnemyList(stage);
        }
        if (isNew) AssetDatabase.CreateAsset(stage, path);
        EditorUtility.SetDirty(stage);
        return stage;
    }

    // 陣形つきの Wave：squads は隊の数
    public static WaveData Wave(StageData stage, string name, float interval, float scroll, int squads, params (GameObject prefab, int count, FormationRank rank)[] entries)
    {
        WaveData w = Chapter0SetupMenu.NewWave(name, interval, scroll, false);
        w.enemyEntries.Clear();
        foreach (var e in entries)
            if (e.prefab != null) w.enemyEntries.Add(new EnemySpawnEntry { enemyPrefab = e.prefab, count = e.count, rank = e.rank });
        w.formationSquads = Mathf.Max(1, squads);
        stage.waves.Add(w);
        return w;
    }

    public static void Reinforce(WaveData wave, float interval, int max, float delay, params GameObject[] enemies)
    {
        wave.reinforcements = new List<GameObject>();
        foreach (GameObject g in enemies) if (g != null) wave.reinforcements.Add(g);
        wave.reinforceInterval = interval; wave.reinforceMax = max; wave.reinforceDelay = delay;
    }

    public void Piece(StageData stage, string ground, string kind, float x, float y, bool flip = false)
    {
        string path = $"{A}/objects_{ground}/c{N}_{Base(ground)}_{kind}_00.png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) { Debug.LogWarning($"配置する画像が見つかりません：{path}"); return; }
        stage.setPieces.Add(new StageSetPiece { sprite = sprite, position = new Vector2(x, y), flipX = flip });
    }

    public WaveObjective Target(string sprite, string broken, float x, float y, float hp, float defense, float explodeRadius = 0f, float explodeDamage = 0f, float scale = 1f)
    {
        Sprite s = Fx(sprite);
        if (s == null) Debug.LogWarning($"{N}章：壊す置物の絵が見つかりません：{FX}/{sprite}.png");
        return new WaveObjective
        {
            sprite = s, brokenSprite = Fx(broken), position = new Vector2(x, y), scale = scale,
            hp = hp, defense = defense, explodeRadius = explodeRadius, explodeDamage = explodeDamage,
        };
    }

    public static void Destroy(WaveData wave, string targetName, bool spawnUntilGoal, params WaveObjective[] targets)
    {
        wave.goal = WaveGoal.Destroy; wave.goalTargetName = targetName; wave.spawnUntilGoal = spawnUntilGoal;
        wave.objectives = new List<WaveObjective>(targets); wave.scrollMode = ScrollMode.Stopped;
    }

    public static void Survive(WaveData wave, float seconds) { wave.goal = WaveGoal.Survive; wave.surviveSeconds = seconds; }
}

// ━━━ スキルのメニューの共通の道具 ━━━
public class SkillsKit
{
    public readonly int N;
    public readonly string PrefabFolder, DataFolder, IconFolder, FX;
    public const string EnemyFolder = "Assets/Prefab/Enemy";

    public class Def
    {
        public SkillType type;
        public string file, name, description;
        public System.Type component;
        public System.Action<SkillBase> setup;
        public int rarity, cost;
        public float[] cooldown, baseDamage, attackRef, range, duration;
        public int[] mp;
        public string[] enemies;
        public float enemyCooldown = 10f, rate = 0.9f, firstUse = 2f, steal = 0.12f;
        public SkillTargetType target = SkillTargetType.Self;
    }

    public SkillsKit(int chapter)
    {
        N = chapter;
        PrefabFolder = $"Assets/Prefab/SkillPrefab/Chapter{N}";
        DataFolder = $"Assets/Resources/SkillData/Chapter{N}";
        IconFolder = $"Assets/assets/skills/icons_ch{N}";
        FX = $"Assets/assets/effects/ch{N}";
        Chapter0SetupMenu.EnsureFolder(PrefabFolder);
        Chapter0SetupMenu.EnsureFolder(DataFolder);
    }

    public static float[] Same(float v) => new[] { v, v, v, v, v };
    public static int[] Mp(int v) => new[] { v, v, v, v, v };
    public static float[] Up(float lv1, float lv5)
    {
        if (lv5 > lv1) lv5 = lv1 + (lv5 - lv1) * 2f;
        float[] a = new float[5];
        for (int i = 0; i < 5; i++) a[i] = Mathf.Round(Mathf.Lerp(lv1, lv5, i / 4f) * 100f) / 100f;
        return a;
    }
    public Sprite Fx(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/{n}.png");
    public static SkillData Data(string path) => AssetDatabase.LoadAssetAtPath<SkillData>(path);

    // 強化・守りのスキル（BlessingSkill）の設定
    public static System.Action<SkillBase> Bless(BlessingSkill.Target target, float duration, Color color, MagicCircleTextures.Style circle,
        float power = 1f, float taken = 1f, bool immune = false, float crit = 0f, float radius = 3f, bool pierce = false,
        BlessingSkill.Mode mode = BlessingSkill.Mode.Manual, float speed = 1f, float regen = 0f, float shield = 0f, int guard = 0, float heal = 0f)
        => s =>
        {
            BlessingSkill b = (BlessingSkill)s;
            b.speed = speed; b.regen = regen; b.regenCap = 0f; b.instantHealRatio = heal; b.guardCharges = guard; b.shieldRatio = shield;
            b.lastStandSeconds = 0f; b.powerAtZeroHP = 1f; b.magicTaken = 1f; b.mpRestoreRatio = 0f; b.repelRadius = 0f; b.guardPushRadius = 0f;
            b.healBoost = 1f; b.autoHpBelow = 0f; b.autoNear = 0f;
            b.mode = mode; b.target = target; b.duration = duration; b.color = color; b.circle = circle;
            b.power = power; b.damageTaken = taken; b.knockbackImmune = immune; b.critBonus = crit; b.radius = radius;
            b.pierceDefense = pierce;
        };

    // 全部作って持たせる。enemies：この章の敵（先に割り当てを全部外す）。extra：前の章のスキルを持たせる（敵の名前, SkillData のパス, 奪える確率, CT, 最初に使うまで）
    public void Build(List<Def> defs, string[] enemies, params (string enemy, string data, float steal, float cooldown, float firstUse)[] extra)
    {
        ClearAssignments(enemies);
        foreach (Def d in defs)
        {
            GameObject prefab = EnsurePrefab(d);
            SkillData data = EnsureData(d, prefab);
            if (data == null) continue;
            foreach (string enemy in d.enemies ?? new string[0]) Assign(enemy, data, d.type, d.steal, d.target, d.rate, d.enemyCooldown, d.firstUse);
        }
        foreach (var x in extra)
        {
            SkillData data = Data(x.data);
            if (data == null) { Debug.LogWarning($"{N}章のスキル：{x.data} が見つかりません（先に前の章を作成）"); continue; }
            Assign(x.enemy, data, data.skillType, x.steal, SkillTargetType.Self, 0.9f, x.cooldown, x.firstUse);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"{N}章のスキル：作成と敵への割り当てが終わりました");
    }

    GameObject EnsurePrefab(Def d)
    {
        string path = $"{PrefabFolder}/{d.file}Skill.prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        GameObject obj = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject($"{d.file}Skill");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(obj);   // ★ 2026-11-02 1ファイルに複数のクラスを入れていた頃の、見つからないスクリプトを外す
        foreach (SkillBase old in obj.GetComponents<SkillBase>()) if (old.GetType() != d.component) Object.DestroyImmediate(old);
        SkillBase skill = (SkillBase)obj.GetComponent(d.component);
        if (skill == null) skill = (SkillBase)obj.AddComponent(d.component);
        skill.skillName = d.name; skill.cooldown = d.cooldown[0]; skill.mpCost = d.mp[0];
        d.setup?.Invoke(skill);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, path);
        if (exists) PrefabUtility.UnloadPrefabContents(obj); else Object.DestroyImmediate(obj);
        return saved;
    }

    SkillData EnsureData(Def d, GameObject prefab)
    {
        string path = $"{DataFolder}/{d.file}_Data.asset";
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        bool isNew = data == null;
        if (isNew) data = ScriptableObject.CreateInstance<SkillData>();
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{d.file}.png");
        if (icon == null) Debug.LogWarning($"{N}章のスキル：アイコンが見つかりません：{IconFolder}/{d.file}.png");
        data.skillName = d.name; data.description = d.description; data.skillType = d.type; data.rarity = d.rarity; data.skillCost = d.cost;
        data.cooldown = d.cooldown[0]; data.mpCost = d.mp[0]; data.skillPrefab = prefab; data.iconSprite = icon;
        data.levelData = new SkillLevelData[5];
        int[] upgrade = { 0, 100, 200, 400, 800 };
        for (int i = 0; i < 5; i++)
            data.levelData[i] = new SkillLevelData
            {
                upgradeCost = upgrade[i], mpCost = d.mp[i], cooldown = d.cooldown[i],
                baseDamage = d.baseDamage != null ? d.baseDamage[i] : 0f, attackReferenceRate = d.attackRef != null ? d.attackRef[i] : 0f,
                rangeMultiplier = d.range != null ? d.range[i] : 1f, durationMultiplier = d.duration != null ? d.duration[i] : 1f,
                levelDescription = i == 2 ? "特殊効果1が付く" : i == 4 ? "特殊効果2が付く" : "",
            };
        data.effectValue = data.levelData[0].baseDamage;
        if (isNew) AssetDatabase.CreateAsset(data, path);
        EditorUtility.SetDirty(data);
        return data;
    }

    void ClearAssignments(string[] enemies)
    {
        foreach (string enemy in enemies)
        {
            string path = $"{EnemyFolder}/{enemy}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            EnemySkillController skills = root.GetComponent<EnemySkillController>();
            int removed = skills != null ? skills.skillSlots.RemoveAll(sl => true) : 0;
            if (removed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public void Assign(string enemy, SkillData data, SkillType type, float steal, SkillTargetType target, float rate, float cooldown, float firstUse)
    {
        string path = $"{EnemyFolder}/{enemy}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning($"{N}章のスキル：敵の Prefab がありません：{path}（先に「{N}章を作成」）"); return; }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        if (skills == null) skills = root.AddComponent<EnemySkillController>();
        skills.skillSlots.RemoveAll(s => s == null || s.skillData == null || s.skillData == data);
        skills.skillSlots.Add(new EnemySkillSlot
        {
            skillData = data, stealChance = steal, targetType = target, triggerType = SkillTriggerType.Cooldown,
            activationRate = rate, cooldownOverride = cooldown, firstUseDelay = firstUse, level = 1, projectileSpeedScale = 1f,
        });
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
