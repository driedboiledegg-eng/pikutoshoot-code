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
//   ステージ    ：1章の12ステージ（Chapter1StagesMenu。地面・地上物・決まった配置ごと作る）
// 作り方は0章と同じ（Chapter0SetupMenu の部品を使う）。既にあるファイルは上書きせず、見た目だけ入れ直す。
// 【仮のデザイン】1章が完成したら、敵と武器のデザインを見直す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter1SetupMenu
{
    const string WeaponFolder = "Assets/Resources/WeaponData/Chapter1";
    const string StoryData = "Assets/Resources/StoryData";

    const string FireballSkillPath = "Assets/Resources/SkillData/FireballSkill_Data.asset";
    const string HealSkillPath = "Assets/Resources/SkillData/HealSkill_Data.asset";
    const string PetSkillPath = "Assets/Resources/SkillData/PetSummonSkill_Data.asset";
    const string BeastmasterPortrait = "Assets/assets/story/portraits/beastmaster_portrait.png";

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
        // 2026-10-23：草刈り・牧夫（部品の動きの前の敵）は消した。作り直さない
        GameObject woodcutter = Enemy("木こり", "woodcutter", "Profile_Woodcutter", 65f, 0.55f, 10f, 12, EnemyMovementType.Straight, eAxe);

        // 占い師・聖職者：スキルだけを使う（武器なし）
        GameObject teller = Enemy("占い師", "fortune_teller", "Profile_FortuneTeller", 30f, 0.6f, 5f, 10,
            EnemyMovementType.KeepDistance, null, obj => AddSkill(obj, FireballSlot()));
        GameObject cleric = Enemy("聖職者", "cleric", "Profile_Cleric", 35f, 0.6f, 5f, 10,
            EnemyMovementType.KeepDistance, null, obj => AddSkill(obj, HealSlot()));

        // ─── 中ボス・ボス ───
        GameObject gatekeeper = Enemy("村の門番", "village_gatekeeper", "Profile_VillageGatekeeper", 220f, 0.5f, 12f, 40,
            EnemyMovementType.Straight, eGateSpear, obj => Big(obj, 0.35f));
        // ★ 2026-12-08 村長は間合いを取り、4 秒ごとに踏み込んで重い一撃（振る間 ×1.8・一撃 ×1.7。剣はほかの敵と共用なので、村長の分だけ）
        GameObject chief = Enemy("村長", "village_chief", "Profile_VillageChief", 300f, 0.55f, 20f, 40,
            EnemyMovementType.KeepDistance, eWoodSword, obj =>
            {
                Big(obj, 0.33f);
                EnemyController ec = obj.GetComponent<EnemyController>();
                if (ec != null) { ec.keepDistanceRange = 2.8f; ec.meleeRushInterval = 4f; ec.meleeRushDuration = 2.2f; }
                EnemyMeleeWeapon mw = obj.GetComponentInChildren<EnemyMeleeWeapon>();
                if (mw != null) { mw.cooldownScale = 1.8f; mw.damageScale = 1.7f; }
            });
        GameObject beastmaster = Enemy("魔族の動物使い", "beastmaster", "Profile_Beastmaster", 400f, 0.4f, 14f, 100,
            EnemyMovementType.KeepDistance, null, obj =>
            {
                Big(obj, 0.42f);
                AddSkill(obj, PetSlot());   // 【仮】狼を呼ぶ。スキル・武器・アクセサリはキャラクターができてから
                // ★ 2026-10-28：身に付けている魔族の短いツノ（倒すと奪えることがある。最大MPが上がる【仮】）
                EnemyController ec = obj.GetComponent<EnemyController>();
                if (ec != null) ec.heldAccessory = AssetDatabase.LoadAssetAtPath<AccessoryData>("Assets/Resources/AccessoryData/DemonHorn_Data.asset");
            });

        // 動物使い（Aクラス）の立ち絵：タップ詳細・図鑑で黒塗りで出す
        EnemyProfile bmProfile = AssetDatabase.LoadAssetAtPath<EnemyProfile>($"{StoryData}/Profile_Beastmaster.asset");
        Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(BeastmasterPortrait);
        if (bmProfile != null && portrait != null && bmProfile.portrait != portrait)
        {
            bmProfile.portrait = portrait;
            EditorUtility.SetDirty(bmProfile);
        }

        // ─── 既に作ってある敵のスキルの使う間隔を設定する ───
        foreach (string name in new[] { "占い師", "聖職者", "魔族の動物使い" })
            SetSkillTiming($"Assets/Prefab/Enemy/{name}.prefab");

        // ─── ステージ（12）───
        Chapter1StagesMenu.Build();

        // ─── 1章のスキル（聖職者・村長・占い師・動物）を作って持たせる ───
        Chapter1SkillsMenu.Build();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("1章を作成しました（武器：" + WeaponFolder + "、敵：Assets/Prefab/Enemy、ステージ：Chapter1StagesMenu）");
    }

    // ━━━ 武器・敵 ━━━
    // ★ 2026-12-08 作り直した絵があればそれ（熊手：weapons/v2/ch1_pitchfork_v2_idle.png。GUID は前の絵のまま）
    static string SpritePath(string sprite)
    {
        string v2 = sprite == "pitchfork" ? "Assets/assets/weapons/v2/ch1_pitchfork_v2_idle.png" : null;
        return v2 != null && System.IO.File.Exists(v2) ? v2 : $"Assets/assets/weapons/{sprite}_00.png";
    }

    static WeaponData Weapon(string file, string sprite, string name, string description, float power,
                             MeleeMotion motion, WeaponData stealResult)
    {
        return Chapter0SetupMenu.CreateWeapon(file, Chapter0SetupMenu.MeleeTemplate,
            SpritePath(sprite), Chapter0SetupMenu.LongWeaponScale, name, description, power,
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

    // ★ 敵のスキルは、プレイヤーと同じスキルの本体（SkillData.skillPrefab）を使う（2026-10-21 統一）。
    //   ここで決めるのは「いつ・誰に使うか」「奪える確率」「弾の速さ」だけ

    // 占い師：プレイヤーへファイヤーボール【仮】。弾はプレイヤーの約半分の速さ（以前の 4.5 に合わせる）
    static EnemySkillSlot FireballSlot()
    {
        EnemySkillSlot slot = new EnemySkillSlot
        {
            skillData = AssetDatabase.LoadAssetAtPath<SkillData>(FireballSkillPath),
            stealChance = 0.1f,
            targetType = SkillTargetType.PlayerPosition,
            triggerType = SkillTriggerType.Cooldown,
            projectileSpeedScale = 0.56f,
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
            targetType = SkillTargetType.SmallArea,
            triggerType = SkillTriggerType.Cooldown,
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
            targetType = SkillTargetType.Self,
            triggerType = SkillTriggerType.Cooldown,
        };
        ApplyTiming(slot);
        return slot;
    }

    // ★ 敵のスキルの使う間隔【仮】。以前はプレイヤー用のクールタイム（ペット召喚は20秒）に、
    //   さらに30%の確率がかかっていて、ボスを倒すまでに一度も使わないことが多かった
    //   （クールタイム, 使う確率, 出てきてから最初に使うまでの秒数）
    static void ApplyTiming(EnemySkillSlot slot)
    {
        if (slot.skillData == null) return;
        switch (slot.skillData.skillType)
        {
            case SkillType.Fireball: Timing(slot, 6f, 0.8f, 3f); break;   // 占い師
            case SkillType.Heal: Timing(slot, 7f, 0.8f, 4f); break;       // 聖職者
            case SkillType.PetSummon: Timing(slot, 14f, 1f, 2f); break;   // 動物使い：出てすぐ狼を呼ぶ
        }
    }

    static void Timing(EnemySkillSlot slot, float cooldown, float rate, float firstUse)
    {
        slot.cooldownOverride = cooldown;
        slot.activationRate = rate;
        slot.firstUseDelay = firstUse;
    }

    // 既にある敵のPrefabのスキルに、使う間隔を入れる（まだ入っていない時だけ）
    static void SetSkillTiming(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        bool changed = false;
        if (skills != null)
        {
            foreach (EnemySkillSlot slot in skills.skillSlots)
            {
                if (slot == null || slot.cooldownOverride > 0f) continue;
                ApplyTiming(slot);
                changed = true;
            }
        }
        if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
