using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 4章（蒸気機関の雪国）のスキルを作り、敵に持たせる（2026-11-02。数値はすべて【仮】）
//   「Tools/スキル/4章のスキルを作って敵に持たせる」（4章を作成のメニューからも呼ぶ）
//   ・スキル本体の Prefab（Assets/Prefab/SkillPrefab/Chapter4）・SkillData（Assets/Resources/SkillData/Chapter4）：毎回この設定に入れ直す
//   ・アイコンは Assets/assets/skills/icons_ch4、置物の絵は Assets/assets/effects/ch4
//   ・仕組み（Battle/Skills/Chapter4/）：過熱炉・ボイラー人形・偵察機・吹雪の帳・反動砲・軌道拡張機・写し身の突撃・大実験
//   ・雪狼は1章の群猟（遠吠えを 2026-11-18 に作り直した）、白熊は1章の荒熊の怒り（本物。奪える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter4SkillsMenu
{
    const string PrefabFolder = "Assets/Prefab/SkillPrefab/Chapter4";
    const string DataFolder = "Assets/Resources/SkillData/Chapter4";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string IconFolder = "Assets/assets/skills/icons_ch4";
    const string FX = "Assets/assets/effects/ch4";
    const string Howl = "Assets/Resources/SkillData/Chapter1/Howl_Data.asset";
    const string BearRage = "Assets/Resources/SkillData/Chapter1/BearRage_Data.asset";

    class Def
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

    static float[] Same(float v) => new[] { v, v, v, v, v };
    static int[] Mp(int v) => new[] { v, v, v, v, v };
    static float[] Up(float lv1, float lv5)
    {
        if (lv5 > lv1) lv5 = lv1 + (lv5 - lv1) * 2f;
        float[] a = new float[5];
        for (int i = 0; i < 5; i++) a[i] = Mathf.Round(Mathf.Lerp(lv1, lv5, i / 4f) * 100f) / 100f;
        return a;
    }
    static Sprite Fx(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/{n}.png");

    static List<Def> Defs() => new List<Def>
    {
        new Def { type = SkillType.OverheatFurnace, file = "OverheatFurnace", name = "過熱炉", component = typeof(OverheatFurnaceSkill),
            description = "炉を過熱させる。8秒の間、全部の武器の攻撃の間隔が半分になる。終わると全部の武器が4秒止まる（敵が使うと、周りの仲間が速く攻め、その後の4秒は止まる）",
            setup = s => { OverheatFurnaceSkill o = (OverheatFurnaceSkill)s; o.duration = 8f; o.speed = 2f; o.stall = 4f; o.allyRadius = 3.5f; },
            rarity = 2, cost = 14, cooldown = Same(40), mp = Mp(30), duration = Up(1, 1.3f),
            enemies = new[] { "機関士", "機関長" }, enemyCooldown = 14, firstUse = 4, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.BoilerDoll, file = "BoilerDoll", name = "ボイラー人形", component = typeof(BoilerDollSkill),
            description = "狙った向きへボイラーの人形を歩かせる。歩いた距離が長いほど大きく爆発する。途中で相手に触れるか弾を受けると、その場で小さく爆発（敵が使うと、人形がこちらへ歩いてくる。守りの武器や弾で早めに壊す）",
            setup = s => { BoilerDollSkill b = (BoilerDollSkill)s; b.dollSprite = Fx("boiler_doll"); b.dollSize = 0.7f; b.walkSpeed = 1.6f; b.distance = 6f; b.maxRadius = 2.4f; b.minRadius = 0.8f; },
            rarity = 1, cost = 12, cooldown = Same(30), mp = Mp(25), baseDamage = Up(30, 55), attackRef = Up(0.9f, 1.4f), range = Up(1, 1.2f),
            enemies = new[] { "人形技師" }, enemyCooldown = 12, firstUse = 3 },
        new Def { type = SkillType.ScoutDrone, file = "ScoutDrone", name = "偵察機", component = typeof(ScoutDroneSkill),
            description = "偵察機が飛んで、いちばん脅威の高い敵に印を付ける。10秒の間、印の敵は受けるダメージが+50%（敵が使うと、こちらに印が付く。偵察機は武器で撃ち落とせる）",
            setup = s => { ScoutDroneSkill d = (ScoutDroneSkill)s; d.droneSprite = Fx("scout_drone"); d.droneSize = 0.6f; d.duration = 10f; d.takenBonus = 0.5f; d.flySpeed = 6f; d.searchRange = 9f; },
            rarity = 1, cost = 10, cooldown = Same(25), mp = Mp(20), duration = Up(1, 1.3f),
            enemies = new[] { "偵察機乗り", "砲兵隊長" }, enemyCooldown = 13, firstUse = 3 },
        new Def { type = SkillType.BlizzardVeil, file = "BlizzardVeil", name = "吹雪の帳", component = typeof(BlizzardVeilSkill),
            description = "6秒の間、吹雪を起こす。敵の弾と敵の動きが半分の速さになる。その間、自分の遠距離の武器の射程も半分（敵が使うと、こちらの弾が遅く、遠距離の射程が半分。近接と守りで耐える）",
            setup = s => { ((BlizzardVeilSkill)s).duration = 6f; },
            rarity = 2, cost = 12, cooldown = Same(35), mp = Mp(30), baseDamage = Up(10, 18), attackRef = Up(0.3f, 0.5f), duration = Up(1, 1.3f),
            enemies = new[] { "雪原の斥候" }, enemyCooldown = 15, firstUse = 2 },
        new Def { type = SkillType.RecoilCannon, file = "RecoilCannon", name = "反動砲", component = typeof(RecoilCannonSkill),
            description = "狙った向きの扇の中の敵を大きく後ろへ吹き飛ばす。前衛が後衛にぶつかってダメージ。撃った反動で、守りの武器が3秒止まる（敵が使うと、こちらの武器が押し出されて遅くなり、守りの武器が止まる）",
            setup = s => { RecoilCannonSkill r = (RecoilCannonSkill)s; r.range = 5f; r.halfAngle = 30f; r.knockback = 5f; r.stall = 3f; r.collisionRate = 0.8f; },
            rarity = 1, cost = 12, cooldown = Same(30), mp = Mp(25), baseDamage = Up(18, 32), attackRef = Up(0.6f, 0.9f), range = Up(1, 1.2f),
            enemies = new[] { "反動砲の砲手" }, enemyCooldown = 12, firstUse = 3 },
        new Def { type = SkillType.OrbitExpander, file = "OrbitExpander", name = "軌道拡張機", component = typeof(OrbitExpanderSkill),
            description = "10秒の間、武器の軌道が2倍に広がり、回っている武器が通った敵全部に当たる。守りの武器も外へ出るので手元が空く（敵が使うと、周りの仲間が広く守られ、本人は守りが手薄になる）",
            setup = s => { OrbitExpanderSkill o = (OrbitExpanderSkill)s; o.duration = 10f; o.scale = 2f; o.sweepRate = 0.3f; o.sweepInterval = 0.3f; o.allyRadius = 4f; },
            rarity = 2, cost = 14, cooldown = Same(40), mp = Mp(30), duration = Up(1, 1.3f),
            enemies = new[] { "軌道技師" }, enemyCooldown = 16, firstUse = 3, target = SkillTargetType.SmallArea },

        // ─── ボス ───
        new Def { type = SkillType.MirrorCharge, file = "MirrorCharge", name = "写し身の突撃", component = typeof(MirrorChargeSkill),
            description = "自分と装備している武器の写し身を出し、狙った向きへ突撃させる。写し身は敵を引きつけながら進み、ぶつかった所で写した武器が一斉に1回攻撃して消える（王子が使うと、写し身が武器ごと突っ込んでくる。守りの武器で受けるか、近接の武器で壊す）",
            setup = s => { MirrorChargeSkill m = (MirrorChargeSkill)s; m.distance = 6f; m.speed = 7f; m.hitRadius = 1.3f; m.attractRadius = 5f; m.enemyHitRate = 1.5f; },
            rarity = 3, cost = 16, cooldown = Same(26), mp = Mp(35), baseDamage = Up(24, 44), attackRef = Up(0.8f, 1.2f), range = Up(1, 1.2f),
            enemies = new[] { "エルフの王子" }, enemyCooldown = 14, firstUse = 5, steal = 0.1f },
        new Def { type = SkillType.GrandExperiment, file = "GrandExperiment", name = "大実験", component = typeof(GrandExperimentSkill),
            description = "10秒の間、画面の全員の攻撃の属性が入れ替わる（物理↔魔法。血はそのまま）。女王が使うと、こちらの守りの武器が合わなくなる。血の守りか、入れ替わった後に合う守りで耐える。プレイヤーが使うと、敵の魔法の弾を物理の守りで消せる",
            setup = s => { ((GrandExperimentSkill)s).duration = 10f; },
            rarity = 3, cost = 16, cooldown = Same(36), mp = Mp(40), duration = Up(1, 1.3f),
            enemies = new[] { "科学の女王" }, enemyCooldown = 18, firstUse = 6, steal = 0.1f },
    };

    static readonly string[] Chapter4Enemies =
    {
        "雪原の兵", "雪原の銃兵", "歯車の兵", "砲兵", "機械工", "鎖鋸の機械工", "噴出口の機械工", "ゼンマイ技師",
        "鉤縄の狩人", "罠師", "電工", "避雷針の技師", "機関士", "人形技師", "偵察機乗り", "雪原の斥候", "反動砲の砲手", "軌道技師",
        "雪狼", "白熊", "砲兵隊長", "機関長", "科学の女王", "エルフの王子",
    };

    [MenuItem("Tools/スキル/4章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        Chapter0SetupMenu.EnsureFolder(PrefabFolder);
        Chapter0SetupMenu.EnsureFolder(DataFolder);
        ClearAssignments();
        foreach (Def d in Defs())
        {
            GameObject prefab = EnsurePrefab(d);
            SkillData data = EnsureData(d, prefab);
            if (data == null) continue;
            foreach (string enemy in d.enemies) Assign(enemy, data, d.type, d.steal, d.target, d.rate, d.enemyCooldown, d.firstUse);
        }
        // 動物：1章のスキル（本物）
        SkillData howl = AssetDatabase.LoadAssetAtPath<SkillData>(Howl);
        SkillData rage = AssetDatabase.LoadAssetAtPath<SkillData>(BearRage);
        if (howl != null) Assign("雪狼", howl, SkillType.Howl, 0.15f, SkillTargetType.Self, 0.9f, 15f, 2f);
        if (rage != null) Assign("白熊", rage, SkillType.BearRage, 0.15f, SkillTargetType.Self, 0.9f, 18f, 3f);
        AssetDatabase.SaveAssets();
        Debug.Log("4章のスキル：作成と敵への割り当てが終わりました");
    }

    static GameObject EnsurePrefab(Def d)
    {
        string path = $"{PrefabFolder}/{d.file}Skill.prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        GameObject obj = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject($"{d.file}Skill");
        foreach (SkillBase old in obj.GetComponents<SkillBase>())
            if (old.GetType() != d.component) Object.DestroyImmediate(old);
        SkillBase skill = (SkillBase)obj.GetComponent(d.component);
        if (skill == null) skill = (SkillBase)obj.AddComponent(d.component);
        skill.skillName = d.name;
        skill.cooldown = d.cooldown[0];
        skill.mpCost = d.mp[0];
        d.setup?.Invoke(skill);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, path);
        if (exists) PrefabUtility.UnloadPrefabContents(obj); else Object.DestroyImmediate(obj);
        return saved;
    }

    static SkillData EnsureData(Def d, GameObject prefab)
    {
        string path = $"{DataFolder}/{d.file}_Data.asset";
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        bool isNew = data == null;
        if (isNew) data = ScriptableObject.CreateInstance<SkillData>();
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{d.file}.png");
        if (icon == null) Debug.LogWarning($"4章のスキル：アイコンが見つかりません：{IconFolder}/{d.file}.png");
        data.skillName = d.name;
        data.description = d.description;
        data.skillType = d.type;
        data.rarity = d.rarity;
        data.skillCost = d.cost;
        data.cooldown = d.cooldown[0];
        data.mpCost = d.mp[0];
        data.skillPrefab = prefab;
        data.iconSprite = icon;
        data.levelData = new SkillLevelData[5];
        int[] upgrade = { 0, 100, 200, 400, 800 };
        for (int i = 0; i < 5; i++)
            data.levelData[i] = new SkillLevelData
            {
                upgradeCost = upgrade[i],
                mpCost = d.mp[i],
                cooldown = d.cooldown[i],
                baseDamage = d.baseDamage != null ? d.baseDamage[i] : 0f,
                attackReferenceRate = d.attackRef != null ? d.attackRef[i] : 0f,
                rangeMultiplier = d.range != null ? d.range[i] : 1f,
                durationMultiplier = d.duration != null ? d.duration[i] : 1f,
                levelDescription = i == 2 ? "特殊効果1が付く" : i == 4 ? "特殊効果2が付く" : "",
            };
        data.effectValue = data.levelData[0].baseDamage;
        if (isNew) AssetDatabase.CreateAsset(data, path);
        EditorUtility.SetDirty(data);
        return data;
    }

    static void ClearAssignments()
    {
        foreach (string enemy in Chapter4Enemies)
        {
            string path = $"{EnemyFolder}/{enemy}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            EnemySkillController skills = root.GetComponent<EnemySkillController>();
            // 4章の敵には4章のスキル（と動物の1章のスキル）だけ。仮で持たせていた前の章のスキルも外す
            int removed = skills != null ? skills.skillSlots.RemoveAll(sl => true) : 0;
            if (removed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void Assign(string enemy, SkillData data, SkillType type, float steal, SkillTargetType target, float rate, float cooldown, float firstUse)
    {
        string path = $"{EnemyFolder}/{enemy}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning($"4章のスキル：敵の Prefab がありません：{path}（先に「4章を作成」を実行）");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        if (skills == null) skills = root.AddComponent<EnemySkillController>();
        skills.skillSlots.RemoveAll(s => s == null || s.skillData == null || s.skillData == data || s.skillData.skillType == type);
        skills.skillSlots.Add(new EnemySkillSlot
        {
            skillData = data, stealChance = steal, targetType = target, triggerType = SkillTriggerType.Cooldown,
            activationRate = rate, cooldownOverride = cooldown, firstUseDelay = firstUse, level = 1, projectileSpeedScale = 1f,
        });
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
