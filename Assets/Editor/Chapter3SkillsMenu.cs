using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章（ドワーフの鉱山）のスキルを作り、敵に持たせる（2026-10-30。数値はすべて【仮】）
//   「Tools/スキル/3章のスキルを作って敵に持たせる」（3章を作成のメニューからも呼ぶ）
//   武器の敵はスキルを持たない。スキルの敵は武器を持たない（中ボス・ボスは両方）
//   ・スキル本体の Prefab（Assets/Prefab/SkillPrefab/Chapter3）・SkillData（Assets/Resources/SkillData/Chapter3）：毎回この設定に入れ直す
//   ・アイコンは Assets/assets/skills/icons_ch3
//   ・仕組み：強化・守り＝BlessingSkill（鍛え直し・鉄壁・不屈の酒・坑夫の灯・焼き入れ・山の守り）、
//             落盤＝RockfallSkill、大落盤＝GreatCaveInSkill（ドラッグ。岩の壁は RockWall）、地鳴り＝GroundRumbleSkill、総掛かりの号令＝AllOutChargeSkill
//   ・岩とかげには2章の「樹皮の構え」を持たせる（2章から移した）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter3SkillsMenu
{
    const string PrefabFolder = "Assets/Prefab/SkillPrefab/Chapter3";
    const string DataFolder = "Assets/Resources/SkillData/Chapter3";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string IconFolder = "Assets/assets/skills/icons_ch3";
    const string FX = "Assets/assets/effects/ch3";

    static readonly Color Fire = new Color(1f, 0.55f, 0.25f, 0.9f);
    static readonly Color Steel = new Color(0.75f, 0.82f, 0.9f, 0.85f);
    static readonly Color Amber = new Color(1f, 0.75f, 0.3f, 0.85f);
    static readonly Color Lamp = new Color(1f, 0.9f, 0.55f, 0.85f);
    static readonly Color Gold = new Color(1f, 0.85f, 0.4f, 0.9f);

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
        if (lv5 > lv1) lv5 = lv1 + (lv5 - lv1) * 2f;   // 1・2章と同じ：レベルで上がる分は倍
        float[] a = new float[5];
        for (int i = 0; i < 5; i++) a[i] = Mathf.Round(Mathf.Lerp(lv1, lv5, i / 4f) * 100f) / 100f;
        return a;
    }

    static System.Action<SkillBase> Bless(BlessingSkill.Target target, float duration, Color color, MagicCircleTextures.Style circle,
        float power = 1f, float taken = 1f, bool immune = false, float crit = 0f, float radius = 3f, float reflect = 0f, bool pierce = false,
        BlessingSkill.Mode mode = BlessingSkill.Mode.Manual)
        => s =>
        {
            BlessingSkill b = (BlessingSkill)s;
            // 2章の効き目は使わない物を元に戻す（Prefab を入れ直すたびに同じになるように）
            b.speed = 1f; b.regen = 0f; b.regenCap = 0f; b.instantHealRatio = 0f; b.guardCharges = 0; b.shieldRatio = 0f;
            b.lastStandSeconds = 0f; b.powerAtZeroHP = 1f; b.magicTaken = 1f; b.mpRestoreRatio = 0f; b.repelRadius = 0f; b.guardPushRadius = 0f;
            b.healBoost = 1f; b.autoHpBelow = 0f; b.autoNear = 0f;
            b.mode = mode; b.target = target; b.duration = duration; b.color = color; b.circle = circle;
            b.power = power; b.damageTaken = taken; b.knockbackImmune = immune; b.critBonus = crit; b.radius = radius;
            b.reflectRatio = reflect; b.pierceDefense = pierce;
        };

    static Sprite Fx(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FX}/{n}.png");

    static List<Def> Defs() => new List<Def>
    {
        // ─── 雑魚のドワーフ・動物 ───
        // §1 鍛え直し（手動・型C）。熱の回数・倍率・制限時間は ReforgeSkill の配列
        new Def { type = SkillType.Reforge, file = "Reforge", name = "鍛え直し", component = typeof(ReforgeSkill),
            description = "炉の火で武器を熱する。熱があるうちは、長押しですぐ満タンになり、解放の後の待ちもない。熱い解放は威力が上がる。熱を使い切るか時間が来ると、4秒の間 溜められない（敵が使うと、周りの仲間の次の1回の攻撃が強くなる）",
            rarity = 1, cost = 10, cooldown = new float[] { 18, 18, 17, 17, 16 }, mp = new[] { 25, 22, 22, 19, 19 },
            enemies = new[] { "炉の番人" }, enemyCooldown = 10, firstUse = 3, target = SkillTargetType.SmallArea },
        // §2 地鳴り（手動・型B）。1 波＝狼の HP の 1〜1.4 割（防御 1 につき +8%）。波の数・半径は GroundRumbleSkill の配列
        new Def { type = SkillType.GroundRumble, file = "GroundRumble", name = "地鳴り", component = typeof(GroundRumbleSkill),
            description = "地面を打ち、揺れの波を何度か広げる。揺れは防御を無視し、防御が高い敵ほど大きなダメージ。重い鎧の敵は転んですくむ（敵が使うと、波が通るたびに小さなダメージと、武器の溜めが消える）",
            rarity = 1, cost = 8, cooldown = new float[] { 12, 12, 11, 11, 9 }, mp = new[] { 18, 16, 16, 14, 11 },
            baseDamage = new float[] { 4.8f, 5.8f, 5.8f, 6.7f, 6.7f }, attackRef = new float[] { 0.17f, 0.2f, 0.2f, 0.24f, 0.24f },
            enemies = new[] { "鉱山の呪い師" }, enemyCooldown = 9, firstUse = 3, target = SkillTargetType.SmallArea },
        new Def { type = SkillType.Rockfall, file = "Rockfall", name = "落盤", component = typeof(RockfallSkill),
            description = "武器の届かない所に敵が3体以上かたまると、ひとりでに岩を落とす。当たった敵はダメージを受けてすくむ（敵が使うと、こちらの足元に岩が落ち、武器が少しの間遅くなる）",
            setup = s => { RockfallSkill r = (RockfallSkill)s; r.weaponRing = 1.5f; r.clusterRadius = 1.0f; r.clusterCount = 3; r.stun = 1.2f;
                           r.fragmentRoll = 1.2f; r.fragmentStun = 0.4f; r.range = 6f; r.enemySlow = 0.8f; r.rockSprite = Fx("boulder"); },
            rarity = 1, cost = 8, cooldown = new float[] { 10, 10, 9, 9, 7 }, mp = new[] { 14, 12, 12, 10, 8 },
            baseDamage = new float[] { 24, 29, 29, 33, 33 }, attackRef = new float[] { 0.85f, 1.0f, 1.0f, 1.2f, 1.2f },
            enemies = new[] { "発破頭", "土竜" }, enemyCooldown = 8, firstUse = 3 },
        new Def { type = SkillType.IronWall, file = "IronWall", name = "鉄壁", component = typeof(IronWallSkill),
            description = "常時：構えが残っている時に近接の攻撃を受けると、盾の壁で受け止めてダメージを減らし、殴った敵を武器の輪の外へ押し返してすくませる。構えは時間で 1 つずつ戻る（弾とスキルには効かない）",
            setup = s => { IronWallSkill w = (IronWallSkill)s; w.pushTo = 2.0f; w.bumpRadius = 0.45f; w.bumpStun = 0.5f;
                           w.enemyTaken = 0.5f; w.enemyFreeze = 0.6f; w.enemyRegen = 7f; w.color = Steel; },
            rarity = 1, cost = 8, cooldown = new float[] { 0, 0, 0, 0, 0 }, mp = new[] { 0, 0, 0, 0, 0 },
            enemies = new[] { "古参の盾持ち" }, enemyCooldown = 11, firstUse = 2 },
        new Def { type = SkillType.StoutAle, file = "StoutAle", name = "不屈の酒", component = typeof(StoutAleSkill),
            description = "自動：一気に削られた時に強い酒をあおる。酔っている間、受けたダメージを HP から減らさず溜める。その間に敵を倒すと溜めた分が減る。醒めると、溜めた分を 6 秒かけて HP から払う",
            setup = s => { StoutAleSkill a = (StoutAleSkill)s; a.burstWindow = 2f; a.burstRatio = 0.12f; a.paySeconds = 6f;
                           a.breathRatio = 0.3f; a.breathRadius = 1.5f; a.enemyDrunk = 5f; a.color = Amber; },
            rarity = 0, cost = 8, cooldown = new float[] { 30, 30, 28, 28, 26 }, mp = new[] { 15, 13, 13, 11, 11 },
            enemies = new[] { "酒樽運び" }, enemyCooldown = 12, firstUse = 3 },
        new Def { type = SkillType.MinersLamp, file = "MinersLamp", name = "坑夫の灯", component = typeof(MinersLampSkill),
            description = "常時：結晶の周りを光の灯が回る。灯の輪の中で敵が倒れると、その魂を灯が吸って MP が戻る（敵が持つと、照らした円の中で仲間が倒れるたびに、円の中の仲間が回復する）",
            setup = s => { MinersLampSkill m = (MinersLampSkill)s; m.killsPerSecond = 2; m.bigSoulMp = 8f; m.fullKills = 8; m.fullCostMul = 0.5f;
                           m.soulsPerSecond = 4; m.enemyRadius = 3f; m.enemyHealRatio = 0.05f; m.color = Lamp; },
            rarity = 1, cost = 8, cooldown = new float[] { 0, 0, 0, 0, 0 }, mp = new[] { 0, 0, 0, 0, 0 },
            enemies = new[] { "坑道の案内人" }, enemyCooldown = 12, firstUse = 1, target = SkillTargetType.SmallArea },

        // ★ 2026-11-16 岩の鱗（旧名：樹皮の構え）：データ・Prefab・アイコンを 2章のフォルダから 3章へ移した（GUID はそのまま。SkillType.BarkStance のまま）
        new Def { type = SkillType.BarkStance, file = "BarkStance", name = "岩の鱗", component = typeof(RockScaleSkill),
            description = "常時：岩の鱗が、遠距離の弾から受けるダメージを減らす。育つと、何秒かに 1 回、弾を丸ごと弾く（近接とスキルには効かない）",
            setup = s => { RockScaleSkill r = (RockScaleSkill)s; r.enemyTaken = 0.7f; r.enemyDeflectEvery = 6f; r.color = new Color(0.72f, 0.52f, 0.32f, 0.9f); },
            rarity = 1, cost = 8, cooldown = new float[] { 0, 0, 0, 0, 0 }, mp = new[] { 0, 0, 0, 0, 0 },
            enemies = new[] { "岩とかげ" }, enemyCooldown = 13, firstUse = 2, steal = 0.15f },

        // ─── 中ボス ───
        new Def { type = SkillType.GreatCaveIn, file = "GreatCaveIn", name = "大落盤", component = typeof(GreatCaveInSkill),
            description = "指で向きを決めて、武器の輪の外に岩を弧の形に並べて落とす。下にいた敵はダメージを受けて気絶し、壁の外へ押し出される。岩は壁として残り、敵と敵の弾を止める（自分の弾は通る）",
            setup = s => { GreatCaveInSkill r = (GreatCaveInSkill)s; r.ringRadius = 2.0f; r.rockRadius = 0.55f; r.interval = 0.25f;
                           r.crumbleRadius = 0.8f; r.crumbleRatio = 0.625f; r.crumbleStun = 0.4f;
                           r.range = 7f; r.enemyRadius = 0.9f; r.enemySide = 1.8f; r.enemyStun = 1.5f; r.enemyWallSeconds = 6f; r.enemyWallHits = 3;
                           r.rockSprite = Fx("boulder"); r.wallSprite = Fx("boulder_wall"); },
            rarity = 2, cost = 14, cooldown = new float[] { 22, 22, 21, 21, 20 }, mp = new[] { 40, 37, 37, 34, 34 },
            baseDamage = new float[] { 29, 33, 33, 38, 38 }, attackRef = new float[] { 1.0f, 1.2f, 1.2f, 1.4f, 1.4f },
            enemies = new[] { "鉱山の親方" }, enemyCooldown = 12, firstUse = 5 },
        new Def { type = SkillType.Quenching, file = "Quenching", name = "焼き入れ", component = typeof(QuenchingSkill),
            description = "固い敵に武器が何度も止められると、ひとりでに刃を焼き入れする。焼き入れの間、武器の攻撃が敵の防御を無視する（敵が使うと、周りの仲間の攻撃がこちらの守りを通す）",
            setup = s => { QuenchingSkill q = (QuenchingSkill)s; q.window = 2f; q.hitsNeeded = 3; q.cutRatio = 0.5f;
                           q.enemyRadius = 3.5f; q.enemySeconds = 6f; q.enemyPower = 1.15f; q.fire = Fire; },
            rarity = 2, cost = 12, cooldown = new float[] { 26, 26, 25, 25, 24 }, mp = new[] { 35, 32, 32, 29, 29 },
            enemies = new[] { "鍛冶の名工" }, enemyCooldown = 13, firstUse = 4, target = SkillTargetType.SmallArea },

        // ─── ボス（ドワーフの王）───
        new Def { type = SkillType.MountainGuard, file = "MountainGuard", name = "山の守り", component = typeof(BlessingSkill),
            description = "山のように動じない。8秒の間、受けるダメージが減り、受けたダメージの50%を相手に返し、はじかれない（鉄壁の上位）",
            setup = Bless(BlessingSkill.Target.Self, 8f, Gold, MagicCircleTextures.Style.Hex, taken: 0.8f, immune: true, reflect: 0.5f),
            rarity = 3, cost = 16, cooldown = Up(26, 20), mp = Mp(40), duration = Up(1, 1.2f),
            enemies = new[] { "ドワーフの王" }, enemyCooldown = 14, firstUse = 3, steal = 0.1f },
        new Def { type = SkillType.AllOutCharge, file = "AllOutCharge", name = "総掛かりの号令", component = typeof(AllOutChargeSkill),
            description = "号令をかける。装備している武器が全部（守りの武器も）、射程・攻撃の間隔に関係なく、いっせいに攻撃する。近接はいちばん近い敵へ飛んで斬り、遠距離は撃つ（王が使うと、王と周りのドワーフの武器がいっせいに襲いかかる）",
            setup = s => { AllOutChargeSkill a = (AllOutChargeSkill)s; a.allyRadius = 7f; a.stagger = 0.06f; },
            rarity = 3, cost = 18, cooldown = Same(30), mp = Mp(50),
            enemies = new[] { "ドワーフの王" }, enemyCooldown = 16, firstUse = 6, steal = 0.1f },
    };

    // 3章の敵（割り当てを付け直す前に、3章のスキルを外す）
    static readonly string[] Chapter3Enemies =
    {
        "ドワーフの鉱夫", "ドワーフの鍛冶屋", "坑道の衛兵", "ドワーフの石弓兵", "ドワーフの発破師", "ルーン刻み", "酒場の用心棒", "近衛の重装兵",
        "炉の番人", "酒樽運び", "鉱山の呪い師", "発破頭", "古参の盾持ち", "坑道の案内人",
        "鉱山の親方", "鍛冶の名工", "ドワーフの王", "からくりの番兵", "岩とかげ", "土竜",
    };

    [MenuItem("Tools/スキル/3章のスキルを作って敵に持たせる")]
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
        AssetDatabase.SaveAssets();
        Debug.Log("3章のスキル：作成と敵への割り当てが終わりました");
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
        if (icon == null) Debug.LogWarning($"3章のスキル：アイコンが見つかりません：{IconFolder}/{d.file}.png");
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
        foreach (string enemy in Chapter3Enemies)
        {
            string path = $"{EnemyFolder}/{enemy}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            EnemySkillController skills = root.GetComponent<EnemySkillController>();
            int removed = skills != null ? skills.skillSlots.RemoveAll(sl => sl == null || sl.skillData == null
                || AssetDatabase.GetAssetPath(sl.skillData).StartsWith(DataFolder)) : 0;
            if (removed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void Assign(string enemy, SkillData data, SkillType type, float steal, SkillTargetType target, float rate, float cooldown, float firstUse)
    {
        string path = $"{EnemyFolder}/{enemy}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning($"3章のスキル：敵の Prefab がありません：{path}（先に「3章を作成」を実行）");
            return;
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        if (skills == null) skills = root.AddComponent<EnemySkillController>();
        skills.skillSlots.RemoveAll(s => s == null || s.skillData == null || s.skillData == data || s.skillData.skillType == type);
        skills.skillSlots.Add(new EnemySkillSlot
        {
            skillData = data,
            stealChance = steal,
            targetType = target,
            triggerType = SkillTriggerType.Cooldown,
            activationRate = rate,
            cooldownOverride = cooldown,
            firstUseDelay = firstUse,
            level = 1,
            projectileSpeedScale = 1f,
        });
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
