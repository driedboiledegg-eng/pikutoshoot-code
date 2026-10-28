using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章（エルフの森）のスキル19個を作り、敵に持たせる（2026-10-28。数値はすべて【仮】）
//   「Tools/スキル/2章のスキルを作って敵に持たせる」（2章を作成のメニューからも呼ぶ）
//   ・スキル本体の Prefab（Assets/Prefab/SkillPrefab/Chapter2）：毎回この設定に入れ直す
//   ・SkillData（Assets/Resources/SkillData/Chapter2）：無い時だけ作る（手で直した値は残る）。アイコンは assets/skills/icons_ch2
//   ・仕組み：強化・回復・守り＝BlessingSkill、蔓縛り＝VineBindSkill、分身＝SplitImageSkill、
//             光矢の雨・矢雨＝星読みの火（StarFireSkill）、急降下＝幻猪の突進（BoarChargeSkill）、鷹の呼び声＝獣の呼び声（BeastCallSkill）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter2SkillsMenu
{
    const string PrefabFolder = "Assets/Prefab/SkillPrefab/Chapter2";
    const string DataFolder = "Assets/Resources/SkillData/Chapter2";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string IconFolder = "Assets/assets/skills/icons_ch2";
    const string MagicCircle = "Assets/Effects/Common/Textures/MagicCircle.png";
    const string WolfPet = "Assets/Prefab/SkillPrefab/WolfPet.prefab";
    const string HawkSprite = "Assets/assets/enemies/hawk/hawk_00.png";

    static readonly Color Leaf = new Color(0.5f, 0.95f, 0.45f, 0.85f);
    static readonly Color Gold = new Color(1f, 0.88f, 0.4f, 0.9f);
    static readonly Color Water = new Color(0.5f, 0.85f, 1f, 0.85f);
    static readonly Color Bark = new Color(0.75f, 0.55f, 0.3f, 0.85f);

    class Def
    {
        public SkillType type;
        public string file, name, description, icon;   // icon：アイコンのファイル名（無ければ file と同じ）
        public System.Type component;
        public System.Action<SkillBase> setup;
        public int rarity, cost;
        public float[] cooldown, baseDamage, attackRef, baseHeal, hpRef, range, duration;
        public int[] mp;
        // 敵（何体にも持たせる）
        public string[] enemies;
        public float enemyCooldown = 10f, rate = 0.9f, firstUse = 2f, steal = 0.1f;
        public SkillTargetType target = SkillTargetType.Self;
    }

    static float[] Same(float v) => new[] { v, v, v, v, v };
    static int[] Mp(int v) => new[] { v, v, v, v, v };
    static float[] Up(float lv1, float lv5)
    {
        if (lv5 > lv1) lv5 = lv1 + (lv5 - lv1) * 2f;   // 1章と同じ：レベルで上がる分は倍
        float[] a = new float[5];
        for (int i = 0; i < 5; i++) a[i] = Mathf.Round(Mathf.Lerp(lv1, lv5, i / 4f) * 100f) / 100f;
        return a;
    }

    static System.Action<SkillBase> Bless(BlessingSkill.Target target, float duration, float power = 1f, float speed = 1f,
        float taken = 1f, bool immune = false, float heal = 0f, float regen = 0f, float regenCap = 0f, int guard = 0,
        float radius = 3f, MagicCircleTextures.Style circle = MagicCircleTextures.Style.Rune, Color? color = null)
        => s =>
        {
            BlessingSkill b = (BlessingSkill)s;
            b.target = target; b.duration = duration; b.power = power; b.speed = speed; b.damageTaken = taken;
            b.knockbackImmune = immune; b.instantHealRatio = heal; b.regen = regen; b.regenCap = regenCap;
            b.guardCharges = guard; b.radius = radius; b.circle = circle; b.color = color ?? Leaf;
        };

    static List<Def> Defs() => new List<Def>
    {
        // ─── 強化 ───
        new Def { type = SkillType.HawkEye, file = "HawkEye", name = "鷹の目", component = typeof(BlessingSkill),
            description = "狙いを研ぎ澄ます。しばらく攻撃が強くなる",
            setup = Bless(BlessingSkill.Target.Self, 8f, power: 1.25f, color: Gold),
            rarity = 0, cost = 8, cooldown = Same(16), mp = Mp(20), duration = Up(1, 1.2f),
            enemies = new[] { "エルフの斥候", "浅瀬の弓長" }, enemyCooldown = 12, firstUse = 3 },
        new Def { type = SkillType.WindBlessing, file = "WindBlessing", name = "風の加護", component = typeof(BlessingSkill),
            description = "風をまとう。しばらく攻撃と動きが速くなる",
            setup = Bless(BlessingSkill.Target.Self, 8f, speed: 1.35f, color: Leaf),
            rarity = 0, cost = 8, cooldown = Same(16), mp = Mp(20), duration = Up(1, 1.2f),
            enemies = new[] { "エルフの剣士" }, enemyCooldown = 12, firstUse = 2 },
        new Def { type = SkillType.BarkStance, file = "BarkStance", name = "樹皮の構え", component = typeof(BlessingSkill),
            description = "樹皮のように身を固める。受けるダメージが減り、はじかれない",
            setup = Bless(BlessingSkill.Target.Self, 6f, taken: 0.6f, immune: true, circle: MagicCircleTextures.Style.Hex, color: Bark),
            rarity = 1, cost = 10, cooldown = Same(18), mp = Mp(25), duration = Up(1, 1.2f),
            enemies = new[] { "エルフの槍衛士" }, enemyCooldown = 13, firstUse = 2 },
        new Def { type = SkillType.LittleLight, file = "LittleLight", name = "小さな灯", component = typeof(BlessingSkill),
            description = "小さな灯をともす。周りの味方の攻撃が少し上がる",
            setup = Bless(BlessingSkill.Target.Allies, 8f, power: 1.15f, radius: 3f, color: Gold),
            rarity = 0, cost = 6, cooldown = Same(15), mp = Mp(15), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "エルフの見習い術士" }, enemyCooldown = 11, firstUse = 3, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.Chirp, file = "Chirp", name = "さえずり", component = typeof(BlessingSkill),
            description = "さえずりで仲間を急かす。周りの味方の攻撃と動きが少し速くなる",
            setup = Bless(BlessingSkill.Target.Allies, 6f, speed: 1.2f, radius: 3f, color: Gold),
            rarity = 0, cost = 6, cooldown = Same(14), mp = Mp(15), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "小鳥" }, enemyCooldown = 10, firstUse = 2, steal = 0.15f, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.ForestDash, file = "ForestDash", name = "森駆け", component = typeof(BlessingSkill),
            description = "森を駆け抜ける。短い間、とても速くなる",
            setup = Bless(BlessingSkill.Target.Self, 4f, speed: 1.5f, color: Leaf),
            rarity = 0, cost = 6, cooldown = Same(12), mp = Mp(15), duration = Up(1, 1.3f),
            enemies = new[] { "鹿" }, enemyCooldown = 9, firstUse = 2, steal = 0.15f },

        // ─── 回復 ───
        new Def { type = SkillType.HealingDrops, file = "HealingDrops", name = "癒しの雫", component = typeof(BlessingSkill),
            description = "癒しの雫を降らせる。周りの味方が少しずつ回復する",
            setup = Bless(BlessingSkill.Target.Allies, 6f, regen: 0.04f, regenCap: 0.25f, radius: 3.5f, circle: MagicCircleTextures.Style.Holy, color: Water),
            rarity = 1, cost = 10, cooldown = Up(18, 14), mp = Mp(30), baseHeal = Up(4, 8), range = Up(1, 1.3f), duration = Up(1, 1.2f),
            enemies = new[] { "エルフの癒し手" }, enemyCooldown = 9, firstUse = 3, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.CheekPouch, file = "CheekPouch", name = "頬袋", component = typeof(BlessingSkill),
            description = "頬袋の木の実をかじる。少しずつ回復する",
            setup = Bless(BlessingSkill.Target.Self, 6f, regen: 0.03f, regenCap: 0.2f, circle: MagicCircleTextures.Style.Holy, color: Leaf),
            rarity = 0, cost = 6, cooldown = Same(16), mp = Mp(15), baseHeal = Up(3, 6), duration = Up(1, 1.2f),
            enemies = new[] { "リス" }, enemyCooldown = 10, firstUse = 4, steal = 0.15f },
        new Def { type = SkillType.SaplingBlessing, file = "SaplingBlessing", name = "若葉の祝福", component = typeof(BlessingSkill),
            description = "若葉の光で、いちばん傷ついた味方を大きく回復する",
            setup = Bless(BlessingSkill.Target.WoundedAlly, 5f, heal: 0.15f, regen: 0.02f, regenCap: 0.1f, circle: MagicCircleTextures.Style.Holy, color: Gold),
            rarity = 2, cost = 12, cooldown = Up(20, 16), mp = Mp(35), baseHeal = Up(10, 20), duration = Up(1, 1.2f),
            enemies = new[] { "樹の巫女" }, enemyCooldown = 8, firstUse = 4, steal = 0.15f, target = SkillTargetType.SmallArea },

        // ─── 回復を足す（2026-10-28）：すぐ大きく／長く少しずつ／自動の保険、で役割を分ける ───
        new Def { type = SkillType.MorningDew, file = "MorningDew", name = "朝露の祈り", component = typeof(BlessingSkill), icon = "SaplingBlessing",
            description = "朝露の光で、すぐに大きく回復する（最大HPの30%）。クールタイムは長い",
            setup = Bless(BlessingSkill.Target.WoundedAlly, 1f, heal: 0.3f, circle: MagicCircleTextures.Style.Holy, color: Water),
            rarity = 2, cost = 12, cooldown = Up(26, 20), mp = Mp(35), baseHeal = Up(10, 24),
            enemies = new[] { "樹の巫女" }, enemyCooldown = 14, firstUse = 6, steal = 0.15f, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.ForestBreath, file = "ForestBreath", name = "森の息吹", component = typeof(BlessingSkill), icon = "HealingDrops",
            description = "森の息吹をまとう。長い間、少しずつ回復する（合計で最大HPの36%まで）。使い続けるほど得",
            setup = Bless(BlessingSkill.Target.Self, 12f, regen: 0.03f, regenCap: 0.36f, circle: MagicCircleTextures.Style.Holy, color: Leaf),
            rarity = 1, cost = 10, cooldown = Up(22, 18), mp = Mp(25), duration = Up(1, 1.1f),
            enemies = new[] { "大鹿" }, enemyCooldown = 16, firstUse = 4, steal = 0.2f },
        new Def { type = SkillType.LifeSeed, file = "LifeSeed", name = "生命の種", component = typeof(LifeSeedSkill), icon = "SaplingBlessing",
            description = "自動：HPが30%以下になると芽吹き、すぐ最大HPの25%を回復し、次の攻撃を1回防ぐ。クールタイムは長い。MPを使わない",
            rarity = 2, cost = 10, cooldown = Up(60, 45), mp = Mp(0), baseHeal = Up(5, 15),
            enemies = new[] { "エルフの癒し手" }, enemyCooldown = 40, firstUse = 0, steal = 0.1f },

        // ─── 守り ───
        new Def { type = SkillType.LeafGuard, file = "LeafGuard", name = "葉の守り", component = typeof(BlessingSkill),
            description = "葉の盾をかける。次に受ける攻撃を1回防ぐ（敵が使うと、傷ついた仲間にかける）",
            setup = Bless(BlessingSkill.Target.WoundedAlly, 1f, guard: 1, circle: MagicCircleTextures.Style.Rune, color: Leaf),
            rarity = 1, cost = 8, cooldown = Up(14, 11), mp = Mp(20),
            enemies = new[] { "エルフの癒し手" }, enemyCooldown = 11, firstUse = 5, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.BubbleGuard, file = "BubbleGuard", name = "泡の守り", component = typeof(BlessingSkill),
            description = "泡に包まれる。次に受ける攻撃を1回防ぐ",
            setup = Bless(BlessingSkill.Target.Self, 1f, guard: 1, color: Water),
            rarity = 0, cost = 6, cooldown = Up(16, 12), mp = Mp(15),
            enemies = new[] { "蛙" }, enemyCooldown = 12, firstUse = 1, steal = 0.15f },
        new Def { type = SkillType.AntlerWard, file = "AntlerWard", name = "角の結界", component = typeof(BlessingSkill),
            description = "角から結界を広げる。周りの味方の受けるダメージが減る",
            setup = Bless(BlessingSkill.Target.Allies, 6f, taken: 0.7f, radius: 3.5f, circle: MagicCircleTextures.Style.Hex, color: Gold),
            rarity = 2, cost = 12, cooldown = Same(20), mp = Mp(30), range = Up(1, 1.25f), duration = Up(1, 1.2f),
            enemies = new[] { "大鹿" }, enemyCooldown = 12, firstUse = 2, steal = 0.2f, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.TreeVeil, file = "TreeVeil", name = "樹の帳", component = typeof(BlessingSkill),
            description = "光る葉の帳で包む。しばらく受けるダメージが大きく減る（敵が使うと、傷ついた仲間を包む）",
            setup = Bless(BlessingSkill.Target.WoundedAlly, 6f, taken: 0.4f, circle: MagicCircleTextures.Style.Holy, color: Gold),
            rarity = 2, cost = 14, cooldown = Same(24), mp = Mp(35), duration = Up(1, 1.2f),
            enemies = new[] { "樹の巫女" }, enemyCooldown = 12, firstUse = 2, steal = 0.15f, target = SkillTargetType.SmallArea },

        // ─── 攻撃・呼び出し ───
        new Def { type = SkillType.VineBind, file = "VineBind", name = "蔓縛り", component = typeof(VineBindSkill),
            description = "相手の足元から蔓を伸ばし、縛って動けなくする",
            rarity = 1, cost = 10, cooldown = Same(12), mp = Mp(25),
            baseDamage = Up(12, 24), attackRef = Up(0.4f, 0.7f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "エルフの魔術師" }, enemyCooldown = 9, firstUse = 3 },
        new Def { type = SkillType.LightArrowRain, file = "LightArrowRain", name = "光矢の雨", component = typeof(StarFireSkill),
            description = "印を出し、少し後にそこへ光の矢が降る",
            setup = s => { StarFireSkill f = (StarFireSkill)s; f.markCount = 4; f.delay = 1.1f; f.radius = 0.9f;
                           f.markColor = new Color(1f, 0.95f, 0.6f, 0.85f); f.fireColor = new Color(1f, 1f, 0.85f, 0.95f); },
            rarity = 2, cost = 12, cooldown = Same(12), mp = Mp(30),
            baseDamage = Up(20, 36), attackRef = Up(0.6f, 1f), range = Up(1, 1.2f),
            enemies = new[] { "エルフの魔導士" }, enemyCooldown = 8, firstUse = 3 },
        new Def { type = SkillType.Dive, file = "Dive", name = "急降下", component = typeof(BoarChargeSkill),
            description = "狙った方向へ鷹が急降下する。通った敵にダメージ",
            setup = s => { BoarChargeSkill b = (BoarChargeSkill)s; b.phantomSprite = AssetDatabase.LoadAssetAtPath<Sprite>(HawkSprite);
                           b.phantomColor = new Color(1f, 0.9f, 0.6f, 0.75f); b.speed = 14f; },
            rarity = 1, cost = 8, cooldown = Same(9), mp = Mp(20),
            baseDamage = Up(22, 42), attackRef = Up(0.8f, 1.2f), range = Up(1, 1.25f),
            enemies = new[] { "鷹" }, enemyCooldown = 7, firstUse = 2, steal = 0.2f },
        new Def { type = SkillType.ArrowRain, file = "ArrowRain", name = "矢雨", component = typeof(StarFireSkill),
            description = "広い範囲に印を出し、少し後に矢がまとめて降る",
            setup = s => { StarFireSkill f = (StarFireSkill)s; f.markCount = 5; f.delay = 1.3f; f.radius = 1.1f;
                           f.markColor = new Color(0.9f, 0.7f, 0.4f, 0.85f); f.fireColor = new Color(0.85f, 0.75f, 0.55f, 0.95f); },
            rarity = 2, cost = 12, cooldown = Same(13), mp = Mp(30),
            baseDamage = Up(16, 30), attackRef = Up(0.5f, 0.9f), range = Up(1, 1.2f),
            enemies = new[] { "浅瀬の弓長" }, enemyCooldown = 9, firstUse = 4, steal = 0.15f },
        new Def { type = SkillType.HawkCall, file = "HawkCall", name = "鷹の呼び声", component = typeof(BeastCallSkill),
            description = "鷹を呼ぶ。しばらく一緒に戦う",
            setup = s => { BeastCallSkill c = (BeastCallSkill)s; c.callCount = 1; c.maxSummoned = 3; c.color = Gold;
                           GameObject hawk = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/鷹.prefab");
                           c.animalPrefabs = hawk != null ? new[] { hawk } : new GameObject[0];
                           c.petPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPet);
                           Sprite hs = AssetDatabase.LoadAssetAtPath<Sprite>(HawkSprite);
                           c.petSprites = hs != null ? new[] { hs } : new Sprite[0]; },
            rarity = 1, cost = 10, cooldown = Same(20), mp = Mp(30),
            baseDamage = Up(12, 24), attackRef = Up(0.4f, 0.8f), duration = Up(1, 1.3f),
            enemies = new[] { "エルフの鷹匠" }, enemyCooldown = 12, firstUse = 2 },
        new Def { type = SkillType.SplitImage, file = "SplitImage", name = "分身", component = typeof(SplitImageSkill),
            description = "しばらくの間、装備している武器が光の分身になり、援護射撃をする（敵が使うと、写しが同時に光の矢を放つ）",
            rarity = 3, cost = 16, cooldown = Same(24), mp = Mp(40),
            baseDamage = Up(10, 18), attackRef = Up(0.35f, 0.6f), duration = Up(1, 1.2f),
            enemies = new[] { "エルフの王子の分身" }, enemyCooldown = 14, firstUse = 3, steal = 0.15f },
    };

    [MenuItem("Tools/スキル/2章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(DataFolder);
        foreach (Def d in Defs())
        {
            GameObject prefab = EnsurePrefab(d);
            SkillData data = EnsureData(d, prefab);
            if (data == null) continue;
            foreach (string enemy in d.enemies) AssignToEnemy(d, data, enemy);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("2章のスキル：作成と敵への割り当てが終わりました");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    // 本体の Prefab：毎回この設定に入れ直す
    static GameObject EnsurePrefab(Def d)
    {
        string path = $"{PrefabFolder}/{d.file}Skill.prefab";
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
        GameObject obj = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject($"{d.file}Skill");
        SkillBase skill = (SkillBase)obj.GetComponent(d.component);
        if (skill == null) skill = (SkillBase)obj.AddComponent(d.component);
        skill.skillName = d.name;
        skill.cooldown = d.cooldown[0];
        skill.mpCost = d.mp[0];
        if (skill is StarFireSkill star && star.markSprite == null) star.markSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MagicCircle);
        d.setup?.Invoke(skill);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, path);
        if (exists) PrefabUtility.UnloadPrefabContents(obj); else Object.DestroyImmediate(obj);
        return saved;
    }

    static SkillData EnsureData(Def d, GameObject prefab)
    {
        string path = $"{DataFolder}/{d.file}_Data.asset";
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{d.icon ?? d.file}.png");
        if (data != null)
        {
            data.skillPrefab = prefab;
            if (icon != null) data.iconSprite = icon;
            EditorUtility.SetDirty(data);
            return data;
        }

        data = ScriptableObject.CreateInstance<SkillData>();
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
                baseHeal = d.baseHeal != null ? d.baseHeal[i] : 0f,
                hpReferenceRate = d.hpRef != null ? d.hpRef[i] : 0f,
                rangeMultiplier = d.range != null ? d.range[i] : 1f,
                durationMultiplier = d.duration != null ? d.duration[i] : 1f,
                levelDescription = i == 2 ? "特殊効果1が付く" : i == 4 ? "特殊効果2が付く" : "",
            };
        data.effectValue = data.levelData[0].baseDamage + data.levelData[0].baseHeal;
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    static void AssignToEnemy(Def d, SkillData data, string enemy)
    {
        string path = $"{EnemyFolder}/{enemy}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning($"2章のスキル：敵の Prefab がありません：{path}（先に「2章を作成」を実行）");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        if (skills == null) skills = root.AddComponent<EnemySkillController>();
        skills.skillSlots.RemoveAll(s => s == null || s.skillData == null || s.skillData == data || s.skillData.skillType == d.type);
        skills.skillSlots.Add(new EnemySkillSlot
        {
            skillData = data,
            stealChance = d.steal,
            targetType = d.target,
            triggerType = SkillTriggerType.Cooldown,
            activationRate = d.rate,
            cooldownOverride = d.enemyCooldown,
            firstUseDelay = d.firstUse,
            level = 1,
            projectileSpeedScale = 1f,
        });
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
