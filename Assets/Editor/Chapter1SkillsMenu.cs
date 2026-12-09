using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// ★ 1章のスキル（2026-10-22、docs/SKILLS_DRAFT.md）を作り、敵に持たせる
//   ・スキル本体の Prefab（Assets/Prefab/SkillPrefab/Chapter1）と SkillData（Assets/Resources/SkillData/Chapter1）を作る
//     （既にある物は作り直さない＝手で調整した値は残る）
//   ・敵の Prefab にスキルを持たせる（聖職者・村長・占い師・狼・熊・狐・猪・鴉・野うさぎ）
//   数値はすべて【仮】
public static class Chapter1SkillsMenu
{
    const string PrefabFolder = "Assets/Prefab/SkillPrefab/Chapter1";
    const string DataFolder = "Assets/Resources/SkillData/Chapter1";
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string MagicCircle = "Assets/Effects/Common/Textures/MagicCircle.png";
    const string BoarSprite = "Assets/assets/enemies/boar/boar_00.png";
    const string CrowSprite = "Assets/assets/enemies/crow/crow_00.png";
    const string Beastmaster = "魔族の動物使い";
    const string FoxSprite = "Assets/assets/enemies/fox/fox_00.png";
    const string WolfSprite = "Assets/assets/enemies/wolf/wolf_00.png";
    const string WolfPet = "Assets/Prefab/SkillPrefab/WolfPet.prefab";
    static readonly string[] CalledAnimals = { "狐", "猪", "鴉", "狼" };

    // 1つのスキルの設定
    class Def
    {
        public SkillType type;
        public string file, name, description;
        public System.Type component;
        public int rarity, cost;
        public float hpCost;
        // Lv1〜5
        public float[] cooldown, baseDamage, attackRef, baseHeal, hpRef, range, duration;
        public int[] mp;
        // 敵
        public string enemy;
        public SkillTriggerType trigger = SkillTriggerType.Cooldown;
        public float enemyCooldown, rate = 1f, firstUse = 2f, hpThreshold = 0.5f, steal = 0.1f;
        public SkillTargetType target = SkillTargetType.Self;
    }

    static float[] Same(float v) => new[] { v, v, v, v, v };
    static int[] Mp(int v) => new[] { v, v, v, v, v };
    // ★ 2026-10-26：レベルで上がる分を倍に（Lv1→Lv5 の差 ×2）。下がる値（クールタイムなど）はそのまま
    const float LevelGainScale = 2f;
    static float[] Up(float lv1, float lv5)
    {
        if (lv5 > lv1) lv5 = lv1 + (lv5 - lv1) * LevelGainScale;
        float[] a = new float[5];
        for (int i = 0; i < 5; i++) a[i] = Mathf.Round(Mathf.Lerp(lv1, lv5, i / 4f) * 100f) / 100f;
        return a;
    }

    static List<Def> Defs() => new List<Def>
    {
        new Def { type = SkillType.PrayerLight, file = "PrayerLight", name = "祈りの灯", component = typeof(PrayerLightSkill),
            description = "自動：HPが 40% 以下になると祈りの灯がともり、しばらく毎秒回復する（Lv3 から受けるダメージも減る）。2 つ付けた時、2 つ目は半分",
            // ★ 2026-11-14 作り直し（§4-6 型A）：回復は最大HPの割合だけ（hpRef）。置く・範囲・付いてくるは無し。時間・軽減は PrayerLightSkill の表
            // ★ 2026-11-18 自動にした（HP 40% 以下で出る。CT は効果が終わってから数える）【仮】
            rarity = 2, cost = 12, cooldown = new float[] { 30, 30, 30, 28, 25 }, mp = new[] { 30, 27, 27, 24, 24 },
            hpRef = new float[] { 0.035f, 0.04f, 0.04f, 0.045f, 0.045f },
            enemy = "聖職者", enemyCooldown = 11, rate = 0.9f, firstUse = 3, target = SkillTargetType.SmallArea, steal = 0.6f },   // 2026-11-15 0.1→0.6（1 周で 3 体しか出ない。実際は ×0.5×0.6 で 18%）

        new Def { type = SkillType.Rally, file = "Rally", name = "号令", component = typeof(RallySkill),
            description = "号令で武器が速く・強くなる。Lv5 はかかっている間に敵を倒すたびに少し延びる",
            // ★ 2026-11-14 作り直し（§4-7 型A）：コスト 12。攻撃・速さ・時間は RallySkill の表。範囲は敵が使う時だけ。Lv5 の受けるダメージ -20% は「勢い」に
            rarity = 2, cost = 12, cooldown = new float[] { 24, 24, 24, 23, 23 }, mp = new[] { 28, 26, 26, 22, 22 },   // ★ 2026-12-08 35〜29 → 28〜22（重すぎた）
            enemy = "村長", enemyCooldown = 14, rate = 1, firstUse = 2, target = SkillTargetType.SmallArea },

        new Def { type = SkillType.StarFire, file = "StarFire", name = "星降り", component = typeof(StarFireSkill),
            description = "画面の中の敵に小さな星が次々と降り、最後に大きな星が敵の固まった所に落ちる（外れない）",
            // ★ 2026-11-14 作り直し（§4-2 型A）：希少 1・コスト 11。小さな星 1 個のダメージ（狼の HP の 3〜4 割）。大きな星は StarFireSkill の表の倍率
            rarity = 1, cost = 11, cooldown = new float[] { 16, 16, 15, 15, 15 }, mp = new[] { 30, 27, 27, 24, 22 },
            baseDamage = new float[] { 9.5f, 11, 11, 12.5f, 12.5f }, attackRef = new float[] { 0.35f, 0.4f, 0.4f, 0.44f, 0.44f },   // 2026-11-14 弱体化（3〜4 割 → 2〜2.6 割。大きな星は 3 倍）
            enemy = "占い師", enemyCooldown = 7, rate = 0.8f, firstUse = 3, steal = 0.4f },   // 2026-11-15 0.1→0.4（1 周で 5 体しか出ない。実際は ×0.5×0.6 で 12%）

        new Def { type = SkillType.Howl, file = "Howl", name = "群猟", component = typeof(PackHuntSkill),
            description = "常時：武器が当たった敵に爪の印が付く（2 秒）。前と別の武器が当たると印が増え、印 1 つごとにその敵が受けるダメージが増える（MP を使わない）",
            // ★ 2026-11-18 遠吠えを「群猟」に作り直した（§4-3。常時・MP も CT も無し）。印の強さ・上限は PackHuntSkill の表【仮】。ファイル名・SkillType は Howl のまま
            //   敵の狼は常時（仲間と続けて当てると攻撃力アップ）。下の enemyCooldown・rate は使われない
            rarity = 1, cost = 7, cooldown = new float[] { 0, 0, 0, 0, 0 }, mp = Mp(0),
            enemy = "狼", enemyCooldown = 10, rate = 0.8f, firstUse = 3, steal = 0.1f },   // 2026-11-13 0.2→0.1（EnemyTuning でも上限 0.1）

        new Def { type = SkillType.BearRage, file = "BearRage", name = "荒熊の怒り", component = typeof(BearRageSkill),
            description = "最大HPの12%を払って怒る。攻撃が上がり、殴られるたびにさらに上がる（上限あり）。怒っている間はすくみ・遅さが効かない",
            // ★ 2026-11-14 作り直し（§4-4 型C）：コスト 8・HP 20%（全レベル同じ）。攻撃・上乗せ・時間は BearRageSkill の表
            rarity = 1, cost = 8, hpCost = 0.12f,   /* ★ 2026-12-08 0.2 → 0.12（敵の熊は 0.2 のまま：BearRageSkill） */ cooldown = new float[] { 22, 21, 21, 20, 20 }, mp = Mp(0),
            enemy = "熊", trigger = SkillTriggerType.HPThreshold, hpThreshold = 0.5f, rate = 1, steal = 0.1f },   // 2026-11-13 0.2→0.1

        new Def { type = SkillType.FoxTrick, file = "FoxTrick", name = "化かし", component = typeof(FoxTrickSkill),
            description = "自動：敵が 3 体以上寄るか、続けてダメージを受けると、敵の多い方へ狐火が飛んで分身を出す。分身は敵を引き寄せ、何回か攻撃を耐え、消える時に周りの敵をすくませる",   // 2026-11-18 自動にした
            // ★ 2026-11-14 作り直し（§4-1 型B）：コスト 6。Lv の値は Up() を使わず直接（分身・耐える回数・残る・すくみは FoxTrickSkill の表）
            rarity = 0, cost = 6, cooldown = new float[] { 14, 14, 13, 13, 10 }, mp = new[] { 14, 12, 12, 10, 8 },
            enemy = "狐", enemyCooldown = 12, rate = 0.8f, firstUse = 2 },

        new Def { type = SkillType.BoarCharge, file = "BoarCharge", name = "幻猪の突進", component = typeof(BoarChargeSkill),
            description = "狙った方向へ幻の猪を走らせる。通った敵を押し返してすくませる（一直線に止める）",   // 2026-12-08 押し返しを戻した（火力は控えめ）
            // ★ 2026-11-14 「弱いけど軽い」：コスト 6→5・MP 15→12。Lv の値は Up() を使わず直接（Lv5 は「2回までためられる」＝MaxStocks 2）
            // ★ 2026-12-08 強すぎた：CT 6→9・MP 12→18（Lv5 で CT 8・MP 14）
            // ★ 2026-12-08 押し返し＋すくみを主に：ダメージを約 4 割に、CT 8〜7・MP 15〜11（敵の猪のダメージは BoarChargeSkill.EnemyDamage で前のまま）
            rarity = 0, cost = 5, cooldown = new float[] { 8, 8, 7.5f, 7.5f, 7 }, mp = new[] { 15, 14, 13, 12, 11 },   // 2026-11-14 MP はレベルで下がる
            baseDamage = new float[] { 8, 9.5f, 11, 12.5f, 14 }, attackRef = new float[] { 0.3f, 0.35f, 0.4f, 0.45f, 0.5f }, range = Up(1, 1.25f),
            enemy = "猪", enemyCooldown = 6, rate = 0.9f, firstUse = 2 },

        new Def { type = SkillType.CrowFlock, file = "CrowFlock", name = "黒羽の群れ", component = typeof(CrowFlockSkill),
            description = "敵が予告を始めた時か近づいた時、影の鴉が飛んでつつく（遅くする＋予告を延ばす）",   // 2026-11-14 作り直し
            // ★ 2026-11-14 「弱いけど軽い」：コスト 6→5。Lv の値は Up() を使わず直接（鴉の数・遅さ・延ばす秒は CrowFlockSkill の表）
            rarity = 0, cost = 5, cooldown = new float[] { 12, 12, 11, 10, 8 }, mp = new[] { 10, 8, 8, 6, 5 },
            baseDamage = new float[] { 5, 6, 6.5f, 7, 8 }, attackRef = new float[] { 0.3f, 0.35f, 0.4f, 0.45f, 0.5f },
            enemy = "鴉", enemyCooldown = 8, rate = 1, firstUse = 2 },

        new Def { type = SkillType.HareDodge, file = "HareDodge", name = "脱兎", component = typeof(HareDodgeSkill),
            description = "常時：受けた攻撃を 8% の確率でまるごとよけ、よけた後しばらくダメージを受けない（MP を使わない）。2 つ付けても確率は増えない",
            // ★ 2026-11-18 プレイヤーは常時（5% でよける。MP も CT も無し）。よけた後の無効時間は HareDodgeSkill の表【仮】。敵の野うさぎは今まで通り（下の enemyCooldown）
            rarity = 0, cost = 4, cooldown = new float[] { 0, 0, 0, 0, 0 }, mp = Mp(0),
            enemy = "野うさぎ", enemyCooldown = 20, rate = 1, firstUse = 0 },

        // ─── 魔物使い（ボス）：5つとも奪える（1回倒して奪えるのは1つ。まだ持っていない物が優先）───
        // ★ 2026-11-01 獣の呼び声・獣語り・身代わりの群れを1つにまとめた（魔物使いのスキルが多すぎた）
        new Def { type = SkillType.BeastLord, file = "BeastLord", name = "獣使いの笛", component = typeof(BeastLordSkill),
            description = "笛で獣を 2 体（狼・猪）呼んで一緒に戦う。獣はそばを離れず、少しずつ弱る。Lv3 から画面の中の敵の動物も少しの間味方に。Lv5 は 1 体が群れの長になる",   // 2026-12-08
            // ★ 2026-11-14 作り直し（§4-8 型A）：身代わりはプレイヤーには無い。獣の 1 回の攻撃＝狼の HP の 2〜2.6 割。呼ぶ数・残る時間は BeastLordSkill の表
            rarity = 3, cost = 16, cooldown = new float[] { 24, 24, 24, 23, 23 }, mp = new[] { 45, 42, 42, 39, 39 },
            baseDamage = new float[] { 9.5f, 11, 11, 12.5f, 12.5f }, attackRef = new float[] { 0.35f, 0.4f, 0.4f, 0.44f, 0.44f },
            enemy = Beastmaster, enemyCooldown = 20, rate = 1, firstUse = 2, steal = 0.15f },   // ★ 2026-12-08 獣使いの笛 12→20 秒（取り巻き・増援を戻したかわり）

        new Def { type = SkillType.FeatherHide, file = "FeatherHide", name = "羽隠れ", component = typeof(FeatherHideSkill),
            description = "羽に紛れて姿を隠す。どんな攻撃も当たらないが、自分の武器も攻撃しない。Lv3 から現れる時に羽返しで周りを切る",
            // ★ 2026-11-14 作り直し（§4-9 型C）：隠れる秒数は FeatherHideSkill の表。CT は隠れ終わってから。羽返し（Lv3 から）＝狼の HP の 3 割
            rarity = 3, cost = 10, cooldown = new float[] { 18, 18, 18, 17, 17 }, mp = new[] { 20, 18, 18, 16, 16 },
            baseDamage = new float[] { 0, 0, 14, 14, 14 }, attackRef = new float[] { 0, 0, 0.55f, 0.55f, 0.55f },
            enemy = "", enemyCooldown = 7, rate = 1, firstUse = 3, steal = 0.15f },   // ★ 2026-11-17 やめた（RetiredContent。データは残す。敵には持たせない）

        new Def { type = SkillType.HalfDemon, file = "HalfDemon", name = "半魔の目覚め", component = typeof(HalfDemonSkill),
            description = "HPが減ると魔族の血が目覚める（自動・1ステージに1回）。目覚めた瞬間にHPを2割回復し、攻撃と速さが上がる。代わりに受けるダメージ1.5倍",
            // ★ 2026-11-14 作り直し（§4-10 型C）：持続回復を外した。攻撃・速さ・時間は HalfDemonSkill の表
            rarity = 3, cost = 12, cooldown = Same(1), mp = Mp(0),
            // 条件（HP40%以下）は スキル側で見るので、1秒ごとに確かめる
            enemy = Beastmaster, enemyCooldown = 1, rate = 1, firstUse = 0, steal = 0.15f },
    };

    [MenuItem("Tools/スキル/1章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(DataFolder);

        foreach (Def d in Defs())
        {
            GameObject prefab = EnsurePrefab(d);
            SkillData data = EnsureData(d, prefab);
            if (data != null) AssignToEnemy(d, data);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("1章のスキル：作成と敵への割り当てが終わりました");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    static GameObject EnsurePrefab(Def d)
    {
        string path = $"{PrefabFolder}/{d.file}Skill.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        GameObject obj = new GameObject($"{d.file}Skill");
        SkillBase skill = (SkillBase)obj.AddComponent(d.component);
        skill.skillName = d.name;
        skill.cooldown = d.cooldown[0];
        skill.mpCost = d.mp[0];
        skill.hpCostRatio = d.hpCost;

        // 絵（専用の絵ができるまでは、今ある物を使う）
        if (skill is StarFireSkill star) star.markSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MagicCircle);
        if (skill is BoarChargeSkill boar) boar.phantomSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BoarSprite);
        if (skill is CrowFlockSkill crow) crow.crowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrowSprite);
        if (skill is BeastLordSkill lord)   // ★ 2026-11-01
        {
            List<GameObject> animals = new List<GameObject>();
            foreach (string a in CalledAnimals)
            {
                GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{a}.prefab");
                if (g != null) animals.Add(g);
            }
            lord.animalPrefabs = animals.ToArray();
            lord.petPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPet);
            lord.petSprites = new[] { FoxSprite, BoarSprite, WolfSprite, CrowSprite }
                .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p)).Where(x => x != null).ToArray();
        }
        if (skill is BeastCallSkill call)
        {
            List<GameObject> animals = new List<GameObject>();
            foreach (string a in CalledAnimals)
            {
                GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{a}.prefab");
                if (g != null) animals.Add(g);
            }
            call.animalPrefabs = animals.ToArray();
            call.petPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WolfPet);
            call.petSprites = new[] { FoxSprite, BoarSprite, WolfSprite, CrowSprite }
                .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p)).Where(s => s != null).ToArray();
        }

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
        return saved;
    }

    static SkillData EnsureData(Def d, GameObject prefab)
    {
        string path = $"{DataFolder}/{d.file}_Data.asset";
        SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/assets/skills/icons/{d.file}.png");   // ★ アイコン（2026-10-22）
        if (icon == null && d.type == SkillType.BeastLord) icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/assets/skills/icons/BeastCall.png");   // ★ 2026-11-01 専用の絵ができるまで
        if (data != null)
        {
            if (data.skillPrefab == null) { data.skillPrefab = prefab; EditorUtility.SetDirty(data); }
            if (data.iconSprite == null && icon != null) { data.iconSprite = icon; EditorUtility.SetDirty(data); }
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
        {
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
        }
        data.effectValue = data.levelData[0].baseDamage + data.levelData[0].baseHeal;
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    // 敵の Prefab に持たせる。同じスキル・入れ替える前のスキル（占い師の火の玉・聖職者の回復）は外す
    static void AssignToEnemy(Def d, SkillData data)
    {
        if (string.IsNullOrEmpty(d.enemy)) return;   // ★ 2026-11-17 やめたスキル（羽隠れ）は敵に持たせない
        AssignToPrefab(d, data, d.enemy, true);
        if (d.enemy == "聖職者") AssignToPrefab(d, data, "聖職者_礼拝堂", false);   // ★ 2026-11-15 8 面の村長戦の個体（ルチア）にも同じ設定
    }

    static void AssignToPrefab(Def d, SkillData data, string enemyName, bool warn)
    {
        string path = $"{EnemyFolder}/{enemyName}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            if (warn) Debug.LogWarning($"1章のスキル：敵の Prefab がありません：{path}");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        EnemySkillController skills = root.GetComponent<EnemySkillController>();
        if (skills == null) skills = root.AddComponent<EnemySkillController>();

        skills.skillSlots.RemoveAll(s => s == null || s.skillData == null || s.skillData == data ||
            RetiredContent.IsRetired(s.skillData) ||   // ★ 2026-11-17 やめたスキル（羽隠れなど）が残っていたら外す
            s.skillData.skillType == d.type ||
            (d.enemy == Beastmaster && s.skillData.skillType == SkillType.PetSummon) ||
            // ★ 2026-11-01 獣使いの笛に、まとめる前の3つを置き換える
            (d.type == SkillType.BeastLord && (s.skillData.skillType == SkillType.BeastCall || s.skillData.skillType == SkillType.BeastTalk || s.skillData.skillType == SkillType.ProxyHerd)) ||
            (d.type == SkillType.StarFire && s.skillData.skillType == SkillType.Fireball) ||
            (d.type == SkillType.PrayerLight && s.skillData.skillType == SkillType.Heal));

        skills.skillSlots.Add(new EnemySkillSlot
        {
            skillData = data,
            stealChance = d.steal,
            targetType = d.target,
            triggerType = d.trigger,
            activationRate = d.rate,
            cooldownOverride = d.enemyCooldown,
            firstUseDelay = d.firstUse,
            hpThreshold = d.hpThreshold,
            level = 1,
            projectileSpeedScale = 1f,
        });

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
