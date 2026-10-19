using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 1章（深い森と小さな村）の敵・武器・ステージを、素材から一括で作るメニュー
//
// 「Tools/ストーリー/1章を作成（敵・武器・ステージ）」
//   武器（農具）：鍬（叩きつけ）・草刈り鎌（振り抜き）・熊手（突き）・手斧（叩きつけ）
//   武器（ほか）：門番の槍（突き）・村長の木剣（振り抜き）【性能は仮】
//                 それぞれプレイヤー用（P_）と、敵用（E_。奪うとプレイヤー用になる）
//   敵（脅威C） ：農民（鍬）・草刈り（鎌。小柄で速い）・牧夫（熊手）・木こり（手斧。硬くて遅い）
//                 占い師（スキルのみ：ファイヤーボール【仮】）・聖職者（スキルのみ：近くの敵を回復【仮】）
//   敵（B・A）  ：村の門番（B・中ボス。槍）・村長（B。木剣）・魔族の動物使い（A・ボス。狼を呼ぶ【仮】）
//                 門番・村長・動物使いのスキル、動物使いの武器・アクセサリは、キャラクターができてから決める
//   ステージ    ：1章は5ステージ（①森の入口 ②石橋の関 ③大門〔門番〕 ④村の広場〔村長〕 ⑤森の奥〔動物使い〕）
// 作り方は0章と同じ（Chapter0SetupMenu の部品を使う）。既にあるファイルは上書きせず、見た目だけ入れ直す。
// ステージは、1章の敵が入っていない（以前の構成の）時だけWaveを作り直す。
// 【仮のデザイン】1章が完成したら、敵と武器のデザインを見直す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter1SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter1";
    const string StoryData = "Assets/Resources/StoryData";
    const string StageFolder = "Assets/Resources/StageData";
    const string ContinentPath = StageFolder + "/Continent_01_Data.asset";

    const string FireballSkillPath = "Assets/Resources/SkillData/FireballSkill_Data.asset";
    const string FireballSkillPrefab = "Assets/Prefab/SkillPrefab/FireballSkill.prefab";
    const string HealSkillPath = "Assets/Resources/SkillData/HealSkill_Data.asset";
    const string PetSkillPath = "Assets/Resources/SkillData/PetSummonSkill_Data.asset";
    const string WolfPetPrefab = "Assets/Prefab/SkillPrefab/EnemyWolfPet.prefab";
    const string BeastmasterPortrait = "Assets/assets/story/portraits/beastmaster_portrait.png";
    // プレイヤーの同じスキルのPrefab（敵がスキルを使った時に、同じ発動の演出を借りる）
    const string HealSkillPrefab = "Assets/Prefab/SkillPrefab/HealSkill.prefab";
    const string PetSkillPrefab = "Assets/Prefab/SkillPrefab/PetSummonSkill.prefab";

    // 本編の奪取の確率（0章は必ず奪えるが、1章からは確率）
    const float StealChance = 0.2f;

    // ★ 作成した後に「Tools/武器/0章・1章の武器に個性を付ける」→「Tools/ストーリー/1章の敵を整える」の順に実行する
    //   （鍬・手斧・門番の槍を投げる武器に、武器を持つ敵を減らす。Chapter1BalanceMenu）
    [MenuItem("Tools/ストーリー/1章を作成（敵・武器・ステージ）")]
    static void Create()
    {
        Chapter0SetupMenu.EnsureFolder(WeaponFolder);

        // ─── 農具（プレイヤー用・敵用）───
        WeaponData hoe = Weapon("P_Hoe", "hoe", "鍬", "畑を耕す鍬。重く振り下ろす。", 13f, MeleeMotion.Smash, null);
        WeaponData sickle = Weapon("P_Sickle", "sickle", "草刈り鎌", "草を刈る鎌。素早く振り抜く。", 9f, MeleeMotion.Swing, null);
        WeaponData fork = Weapon("P_Pitchfork", "pitchfork", "熊手", "干し草をすくう熊手。まっすぐ突く。", 11f, MeleeMotion.Thrust, null);
        WeaponData axe = Weapon("P_HandAxe", "hand_axe", "手斧", "木こりの手斧。重い一撃。", 15f, MeleeMotion.Smash, null);
        WeaponData eHoe = Weapon("E_Hoe", "hoe", "鍬（敵）", "農民の鍬。", 7f, MeleeMotion.Smash, hoe);
        WeaponData eSickle = Weapon("E_Sickle", "sickle", "草刈り鎌（敵）", "草刈りの鎌。", 5f, MeleeMotion.Swing, sickle);
        WeaponData eFork = Weapon("E_Pitchfork", "pitchfork", "熊手（敵）", "牧夫の熊手。", 6f, MeleeMotion.Thrust, fork);
        WeaponData eAxe = Weapon("E_HandAxe", "hand_axe", "手斧（敵）", "木こりの手斧。", 8f, MeleeMotion.Smash, axe);

        // ─── 門番の槍・村長の木剣【性能は仮】───
        WeaponData gateSpear = Weapon("P_GateSpear", "gate_spear", "門番の槍", "村の門を守ってきた槍。【性能は仮】", 16f, MeleeMotion.Thrust, null);
        WeaponData woodSword = Weapon("P_WoodenSword", "wooden_sword", "村長の木剣", "剣と太陽の紋が彫られた木剣。【性能は仮】", 14f, MeleeMotion.Swing, null);
        WeaponData eGateSpear = Weapon("E_GateSpear", "gate_spear", "門番の槍（敵）", "門番の槍。", 10f, MeleeMotion.Thrust, gateSpear);
        WeaponData eWoodSword = Weapon("E_WoodenSword", "wooden_sword", "村長の木剣（敵）", "村長の木剣。", 9f, MeleeMotion.Swing, woodSword);

        // ─── 敵（脅威C）───
        GameObject farmer = Enemy("農民", "farmer", "Profile_Farmer", 45f, 0.7f, 8f, 10, EnemyMovementType.Straight, eHoe);
        GameObject cutter = Enemy("草刈り", "grass_cutter", "Profile_GrassCutter", 28f, 1.1f, 6f, 8, EnemyMovementType.Zigzag, eSickle);
        GameObject herder = Enemy("牧夫", "herder", "Profile_Herder", 40f, 0.8f, 7f, 9, EnemyMovementType.Straight, eFork);
        GameObject woodcutter = Enemy("木こり", "woodcutter", "Profile_Woodcutter", 65f, 0.55f, 10f, 12, EnemyMovementType.Straight, eAxe);

        // 占い師・聖職者：スキルだけを使う（武器なし）
        GameObject teller = Enemy("占い師", "fortune_teller", "Profile_FortuneTeller", 30f, 0.6f, 5f, 10,
            EnemyMovementType.KeepDistance, null, obj => AddSkill(obj, FireballSlot()));
        GameObject cleric = Enemy("聖職者", "cleric", "Profile_Cleric", 35f, 0.6f, 5f, 10,
            EnemyMovementType.KeepDistance, null, obj => AddSkill(obj, HealSlot()));

        // ─── 中ボス・ボス ───
        GameObject gatekeeper = Enemy("村の門番", "village_gatekeeper", "Profile_VillageGatekeeper", 220f, 0.5f, 12f, 40,
            EnemyMovementType.Straight, eGateSpear, obj => Big(obj, 0.35f));
        GameObject chief = Enemy("村長", "village_chief", "Profile_VillageChief", 200f, 0.55f, 11f, 40,
            EnemyMovementType.Straight, eWoodSword, obj => Big(obj, 0.33f));
        GameObject beastmaster = Enemy("魔族の動物使い", "beastmaster", "Profile_Beastmaster", 400f, 0.4f, 14f, 100,
            EnemyMovementType.KeepDistance, null, obj =>
            {
                Big(obj, 0.42f);
                AddSkill(obj, PetSlot());   // 【仮】狼を呼ぶ。スキル・武器・アクセサリはキャラクターができてから
            });

        // 動物使い（Aクラス）の立ち絵：タップ詳細・図鑑で黒塗りで出す
        EnemyProfile bmProfile = AssetDatabase.LoadAssetAtPath<EnemyProfile>($"{StoryData}/Profile_Beastmaster.asset");
        Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(BeastmasterPortrait);
        if (bmProfile != null && portrait != null && bmProfile.portrait != portrait)
        {
            bmProfile.portrait = portrait;
            EditorUtility.SetDirty(bmProfile);
        }

        // ─── 既に作ってある敵のスキルにも、プレイヤーと同じ発動の演出を設定する ───
        foreach (string name in new[] { "占い師", "聖職者", "魔族の動物使い" })
            SetSkillVisuals($"Assets/Prefab/Enemy/{name}.prefab");

        // ─── ステージ（5つ）───
        CreateStages(farmer, cutter, herder, woodcutter, teller, cleric, gatekeeper, chief, beastmaster);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("1章を作成しました（武器：" + WeaponFolder + "、敵：Assets/Prefab/Enemy、ステージ：" + StageFolder + "）");
    }

    // ━━━ ステージ ━━━
    static void CreateStages(GameObject farmer, GameObject cutter, GameObject herder, GameObject woodcutter,
        GameObject teller, GameObject cleric, GameObject gatekeeper, GameObject chief, GameObject beastmaster)
    {
        ContinentData continent = AssetDatabase.LoadAssetAtPath<ContinentData>(ContinentPath);
        if (continent == null)
        {
            Debug.LogError($"1章の大陸データが見つかりません：{ContinentPath}");
            return;
        }

        // 1章の敵が1体でも入っていれば、調整済みとみなして作り直さない
        HashSet<GameObject> chapter1 = new HashSet<GameObject>
            { farmer, cutter, herder, woodcutter, teller, cleric, gatekeeper, chief, beastmaster };

        StageData s1 = Stage("Stage1_Data", "森の入口", "森を抜けた先に、小さな村がある。", true, chapter1, st =>
        {
            Wave(st, "畑の外れ", 2.4f, 0.45f, (farmer, 3));
            Wave(st, "草むら", 2.2f, 0.5f, (farmer, 2), (cutter, 2));
            Wave(st, "牧草地", 2f, 0.5f, (herder, 2), (cutter, 2));
        });
        StageData s2 = Stage("Stage2_Data", "石橋の関", "村へ続く石橋。木こりたちが行き来する。", false, chapter1, st =>
        {
            Wave(st, "石橋", 2.3f, 0.45f, (farmer, 3), (herder, 1));
            Wave(st, "木こり", 2.2f, 0.5f, (woodcutter, 1), (cutter, 3));
            Wave(st, "占い師", 2f, 0.5f, (woodcutter, 2), (farmer, 2), (teller, 1));
        });
        StageData s3 = Stage("Stage3_Data", "大門", "村の門。門番が守っている。", false, chapter1, st =>
        {
            Wave(st, "門の前", 2.3f, 0.45f, (herder, 2), (teller, 1), (farmer, 2));
            Wave(st, "聖職者", 2.1f, 0.5f, (woodcutter, 2), (cleric, 1), (farmer, 2));
            Wave(st, "門番", 2f, 0.4f, (gatekeeper, 1), (farmer, 2), (cleric, 1));
        });
        StageData s4 = Stage("Stage4_Data", "村の広場", "村の真ん中。村長が待っている。", false, chapter1, st =>
        {
            Wave(st, "広場", 2.2f, 0.45f, (farmer, 3), (teller, 1));
            Wave(st, "人だかり", 2f, 0.5f, (woodcutter, 2), (cleric, 1), (cutter, 2));
            Wave(st, "村長", 2f, 0.4f, (chief, 1), (herder, 2), (teller, 1));
        });
        StageData s5 = Stage("Stage5_Data", "森の奥", "村の裏の深い森。獣の気配がする。", false, chapter1, st =>
        {
            Wave(st, "森の小道", 2.2f, 0.45f, (cutter, 3), (herder, 2));
            Wave(st, "獣の気配", 2f, 0.5f, (woodcutter, 2), (teller, 2), (cleric, 1));
            Wave(st, "動物使い", 2f, 0.4f, (beastmaster, 1), (farmer, 2));
        });

        continent.stages = new List<StageData> { s1, s2, s3, s4, s5 };
        EditorUtility.SetDirty(continent);
    }

    // ステージを読み込む（無ければ作る）。1章の敵が入っていなければWaveを作り直す
    static StageData Stage(string file, string name, string description, bool unlocked,
                           HashSet<GameObject> chapter1, System.Action<StageData> fillWaves)
    {
        string path = $"{StageFolder}/{file}.asset";
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        bool isNew = stage == null;
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageData>();
            stage.stageName = name;
            stage.description = description;
            stage.isUnlocked = unlocked;
            stage.sceneName = "main";
            stage.goldReward = 200;
            stage.deathCoinReward = 5;
        }

        bool hasChapter1 = stage.waves.Exists(w => w.enemyEntries.Exists(e => chapter1.Contains(e.enemyPrefab)));
        if (!hasChapter1)
        {
            stage.waves.Clear();
            stage.enemies.Clear();
            fillWaves(stage);
            Chapter0SetupMenu.FillEnemyList(stage);
            if (string.IsNullOrEmpty(stage.description)) stage.description = description;
            Debug.Log($"1章「{stage.stageName}」のWaveを作りました");
        }

        if (isNew) AssetDatabase.CreateAsset(stage, path);
        EditorUtility.SetDirty(stage);
        return stage;
    }

    static void Wave(StageData stage, string name, float interval, float scroll, params (GameObject, int)[] entries)
    {
        stage.waves.Add(Chapter0SetupMenu.NewWave(name, interval, scroll, false, entries));
    }

    // ━━━ 武器・敵 ━━━
    static WeaponData Weapon(string file, string sprite, string name, string description, float power,
                             MeleeMotion motion, WeaponData stealResult)
    {
        return Chapter0SetupMenu.CreateWeapon(file, Chapter0SetupMenu.MeleeTemplate,
            $"Assets/assets/weapons/{sprite}_00.png", Chapter0SetupMenu.LongWeaponScale, name, description, power,
            w =>
            {
                w.meleeMotion = motion;
                w.weaponType = WeaponType.Attack;
                if (stealResult != null)
                {
                    w.stealResult = stealResult;
                    w.stealChance = StealChance;
                }
            }, WeaponFolder);
    }

    static GameObject Enemy(string name, string sprite, string profile, float hp, float speed, float power, int gold,
                            EnemyMovementType movement, WeaponData melee, System.Action<GameObject> extra = null)
    {
        return Chapter0SetupMenu.CreateEnemy(name, $"Assets/assets/enemies/{sprite}/{sprite}_00.png", null,
            $"{StoryData}/{profile}.asset", hp, speed, power, gold, movement, null, melee, extra);
    }

    // 体の大きい敵：当たり判定を広げる
    static void Big(GameObject obj, float radius)
    {
        CircleCollider2D col = obj.GetComponent<CircleCollider2D>();
        if (col != null) col.radius = radius;
    }

    static void AddSkill(GameObject obj, EnemySkillSlot slot)
    {
        if (slot == null || slot.skillData == null) return;
        EnemySkillController skills = obj.GetComponent<EnemySkillController>();
        if (skills == null) skills = obj.AddComponent<EnemySkillController>();
        skills.skillSlots.Add(slot);
    }

    // 占い師：プレイヤーへファイヤーボール【仮】
    static EnemySkillSlot FireballSlot()
    {
        GameObject skillPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireballSkillPrefab);
        FireballSkill fs = skillPrefab != null ? skillPrefab.GetComponent<FireballSkill>() : null;
        EnemySkillSlot slot = new EnemySkillSlot
        {
            skillData = AssetDatabase.LoadAssetAtPath<SkillData>(FireballSkillPath),
            stealChance = 0.1f,
            effectType = EnemySkillEffectType.Fireball,
            targetType = SkillTargetType.PlayerPosition,
            triggerType = SkillTriggerType.Cooldown,
            fireballPrefab = fs != null ? fs.fireballPrefab : null,
            fireballSpeed = 4.5f,
            visualSkillPrefab = skillPrefab,
        };
        ApplyTiming(slot);
        return slot;
    }

    // 聖職者：近くの敵を回復【仮】
    static EnemySkillSlot HealSlot()
    {
        EnemySkillSlot slot = new EnemySkillSlot
        {
            skillData = AssetDatabase.LoadAssetAtPath<SkillData>(HealSkillPath),
            stealChance = 0.1f,
            effectType = EnemySkillEffectType.Heal,
            targetType = SkillTargetType.SmallArea,
            triggerType = SkillTriggerType.Cooldown,
            visualSkillPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealSkillPrefab),
        };
        ApplyTiming(slot);
        return slot;
    }

    // 動物使い：狼を呼ぶ【仮】
    static EnemySkillSlot PetSlot()
    {
        EnemySkillSlot slot = new EnemySkillSlot
        {
            skillData = AssetDatabase.LoadAssetAtPath<SkillData>(PetSkillPath),
            stealChance = 0.3f,
            effectType = EnemySkillEffectType.PetSummon,
            targetType = SkillTargetType.Self,
            triggerType = SkillTriggerType.Cooldown,
            petPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPetPrefab),
            petCount = 2,
            visualSkillPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PetSkillPrefab),
        };
        ApplyTiming(slot);
        return slot;
    }

    // ★ 敵のスキルの使う間隔【仮】。以前はプレイヤー用のクールタイム（ペット召喚は20秒）に、
    //   さらに30%の確率がかかっていて、ボスを倒すまでに一度も使わないことが多かった
    //   （クールタイム, 使う確率, 出てきてから最初に使うまでの秒数）
    static void ApplyTiming(EnemySkillSlot slot)
    {
        switch (slot.effectType)
        {
            case EnemySkillEffectType.Fireball: Timing(slot, 6f, 0.8f, 3f); break;   // 占い師
            case EnemySkillEffectType.Heal: Timing(slot, 7f, 0.8f, 4f); break;       // 聖職者
            case EnemySkillEffectType.PetSummon: Timing(slot, 14f, 1f, 2f); break;   // 動物使い：出てすぐ狼を呼ぶ
        }
    }

    static void Timing(EnemySkillSlot slot, float cooldown, float rate, float firstUse)
    {
        slot.cooldownOverride = cooldown;
        slot.activationRate = rate;
        slot.firstUseDelay = firstUse;
    }

    // 既にある敵のPrefabのスキルに、発動の演出（プレイヤーの同じスキルのPrefab）を入れる
    static void SetSkillVisuals(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        bool changed = false;
        if (skills != null)
        {
            foreach (EnemySkillSlot slot in skills.skillSlots)
            {
                if (slot == null) continue;
                if (slot.cooldownOverride <= 0f)
                {
                    ApplyTiming(slot);
                    changed = true;
                }
                if (slot.visualSkillPrefab != null) continue;
                string visual =
                    slot.effectType == EnemySkillEffectType.Fireball ? FireballSkillPrefab :
                    slot.effectType == EnemySkillEffectType.Heal ? HealSkillPrefab :
                    slot.effectType == EnemySkillEffectType.PetSummon ? PetSkillPrefab : null;
                if (visual == null) continue;
                slot.visualSkillPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(visual);
                changed = true;
            }
        }
        if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
