using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 部品に分けた敵の絵を、敵の Prefab に取り込むメニュー
//
// 「Tools/敵/部品の見た目をすべて取り込む」：下の表の敵すべてに取り込む。狩人・漁師（武器は熊手）が無ければ作る
//   見回り兵（槍・弓）＝農民兵（鍋の兜）、村の門番＝甲冑（肩当てつき）、農民・木こり・占い師・聖職者・村長・狩人・漁師
// 「Tools/敵/部品の見た目を取り込む（見回り兵）」など、1種類ずつのメニューもある
//   Tools/build_enemy_parts.py が作った Assets/assets/enemies/<名前>/（組み上げた姿・parts/・layout.json）を読み、
//   ・体の絵（Circle）を「組み上げた姿」にし、体の中心が当たり判定の中心に来るよう下へずらす
//   ・EnemyPartsVisual を付けて、部品の絵・位置・順番・役割を書き込む
//   ・赤い目の位置を、兜の暗がりに合わせる（EnemyVisualController の overrideEyeAnchor）
// 何度実行してもよい（毎回入れ直す）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyPartsMenu
{
    const string EnemyArt = "Assets/assets/enemies";
    const string EnemyPrefabs = "Assets/Prefab/Enemy";
    const float PixelsPerUnit = 32f;

    [System.Serializable]
    class Layout
    {
        public string name;
        public int width, height;
        public LayoutPart[] parts;
        public float[] eye;
        public bool elbow;     // ★ 2026-12-20 腕をひじで分けた絵（ボス）
    }

    [System.Serializable]
    class LayoutPart
    {
        public string name, role;
        public int order;
        public float x, y;
        public bool glow;
        public float jx, jy;   // ★ 2026-12-10 関節のある羽の回る所（部品の足元から）
        public float scale;    // ★ 2026-12-15 部品の大きさ（書かなければ 1）
    }

    // 素材（Assets/assets/enemies/<名前>）→ その見た目にする敵。もとからある敵の絵のフォルダと重なる物は <名前>_parts
    static readonly (string art, string[] prefabs)[] Table =
    {
        ("militia", new[] { "見回り兵_槍", "見回り兵_弓", "盾兵" }),   // 盾兵：2026-10-23 0章（槍の見回り兵の部品で、盾を持つ）
        ("gatekeeper", new[] { "村の門番" }),
        ("farmer_parts", new[] { "農民" }),
        ("woodcutter_parts", new[] { "木こり" }),
        ("fortune_teller_parts", new[] { "占い師" }),
        ("cleric_parts", new[] { "聖職者", "聖職者_礼拝堂" }),   // 聖職者_礼拝堂：2026-11-15 8 面の村長戦の個体（ルチア）
        ("village_chief_parts", new[] { "村長" }),
        ("beastmaster_parts", new[] { "魔族の動物使い" }),   // 1章のボス（2026-10-22）
        ("hunter_parts", new[] { "狩人" }),
        ("fisher", new[] { "漁師" }),
        ("fox", new[] { "狐" }),
        ("boar", new[] { "猪" }),
        ("wolf", new[] { "狼" }),
        ("bear", new[] { "熊" }),
        ("crow", new[] { "鴉" }),
        ("hare", new[] { "野うさぎ" }),
    };

    [MenuItem("Tools/敵/部品の見た目をすべて取り込む")]
    static void All()
    {
        CreateHunterAndFisher();
        CreateAnimals();
        CreateSickleGirl();
        foreach (var (art, prefabs) in Table) Apply(art, prefabs);
        ApplyNameless("名もなき民");

        // ★ 動物などを作り直した時も、1章のスキルを持たせ直す
        Chapter1SkillsMenu.Build();
        AssetDatabase.SaveAssets();
        Debug.Log("部品の見た目をすべて取り込みました");
    }

    // ━━━ 脅威D（名もなき民）：Tools/build_nameless.py が作った組み合わせを、出てくるたびに1つ選ぶ ━━━
    [System.Serializable] class VariantList { public VariantEntry[] variants; }
    [System.Serializable] class VariantEntry { public string folder, name, head, body; }

    static void ApplyNameless(string prefabName)
    {
        string root = $"{EnemyArt}/nameless_parts";
        string listPath = $"{root}/variants.json";
        if (!File.Exists(listPath))
        {
            Debug.LogWarning($"脅威Dの組み合わせが見つかりません：{listPath}（先に python3 Tools/build_nameless.py を実行）");
            return;
        }
        List<EnemyPartsVisual.Variant> variants = new List<EnemyPartsVisual.Variant>();
        foreach (VariantEntry e in JsonUtility.FromJson<VariantList>(File.ReadAllText(listPath)).variants)
        {
            string folder = $"{root}/{e.folder}";
            Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText($"{folder}/layout.json"));
            Sprite assembled = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{e.name}_00.png");
            if (assembled == null) { Debug.LogWarning($"組み上げた姿が見つかりません：{folder}"); continue; }
            variants.Add(new EnemyPartsVisual.Variant
            {
                name = $"{e.head}の頭＋{e.body}の胴",
                assembled = assembled,
                height = layout.height,
                eye = layout.eye != null && layout.eye.Length == 2 ? new Vector2(layout.eye[0], layout.eye[1]) : new Vector2(0.5f, 0.7f),
                parts = LoadParts(folder, layout),
            });
        }
        if (variants.Count == 0) return;

        string path = $"{EnemyPrefabs}/{prefabName}.prefab";
        GameObject prefab = PrefabUtility.LoadPrefabContents(path);
        SpriteRenderer body = FindBody(prefab);
        if (body == null) { PrefabUtility.UnloadPrefabContents(prefab); return; }

        // 1枚絵を選んでいた仕組みは外す（部品の組み合わせから選ぶ）
        EnemySpriteVariants old = prefab.GetComponent<EnemySpriteVariants>();
        if (old != null) Object.DestroyImmediate(old);

        EnemyPartsVisual visual = prefab.GetComponent<EnemyPartsVisual>();
        if (visual == null) visual = prefab.AddComponent<EnemyPartsVisual>();
        visual.body = body;
        visual.variants = variants;
        visual.parts = new List<EnemyPartsVisual.Part>(variants[0].parts);   // エディタで見る用（実行時は選んだ組に替わる）
        body.sprite = variants[0].assembled;
        Vector3 lp = body.transform.localPosition;
        body.transform.localPosition = new Vector3(lp.x, -variants[0].height / 2f / PixelsPerUnit, lp.z);
        if (prefab.GetComponent<EnemyVisualController>() == null) prefab.AddComponent<EnemyVisualController>();

        PrefabUtility.SaveAsPrefabAsset(prefab, path);
        PrefabUtility.UnloadPrefabContents(prefab);
        Debug.Log($"{prefabName}：脅威Dの見た目（{variants.Count}通り）を取り込みました");
    }

    static List<EnemyPartsVisual.Part> LoadParts(string folder, Layout layout)
    {
        List<EnemyPartsVisual.Part> parts = new List<EnemyPartsVisual.Part>();
        foreach (LayoutPart lp in layout.parts)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/parts/{lp.name}.png");
            if (sprite == null) continue;
            parts.Add(new EnemyPartsVisual.Part
            {
                name = lp.name, sprite = sprite, offset = new Vector2(lp.x, lp.y), order = lp.order,
                role = ParseRole(lp.role), light = lp.glow, joint = new Vector2(lp.jx, lp.jy),
            });
        }
        return parts;
    }

    // ★ 2026-12-10 鷹（関節のある羽。Tools/build_spirit_hawk.py が作る）
    [MenuItem("Tools/敵/部品の見た目を取り込む（鷹）")]
    public static void Hawk() => Apply("hawk", "鷹");

    // ★ 2026-12-20 2 章のボス（腕をひじで分けた絵：二の腕＝arm・前腕＋こぶし＝hand）
    [MenuItem("Tools/敵/部品の見た目を取り込む（2章の弓長・王子の分身）")]
    public static void Chapter2Bosses()
    {
        Apply("elf_bow_captain", "浅瀬の弓長");
        Apply("elf_prince_clone", "エルフの王子の分身", Chapter2SetupMenu.PrinceSwordImage);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/敵/部品の見た目を取り込む（見回り兵）")]
    static void PatrolGuard() => Apply("militia", "見回り兵_槍", "見回り兵_弓");

    // ━━━ 狩人（弓）・漁師（熊手）：まだ無ければ作る【性能は仮】━━━
    const string Chapter0Weapons = "Assets/Resources/WeaponData/Chapter0";
    const string Chapter1Weapons = "Assets/Resources/WeaponData/Chapter1";
    const string StoryData = "Assets/Resources/StoryData";

    static void CreateHunterAndFisher()
    {
        // 漁師の武器は熊手（2026-10-23。釣り竿は使わないので消した）
        WeaponData ePitchfork = AssetDatabase.LoadAssetAtPath<WeaponData>($"{Chapter1Weapons}/E_Pitchfork.asset");
        WeaponData eBow = AssetDatabase.LoadAssetAtPath<WeaponData>($"{Chapter0Weapons}/E_CrudeBow.asset");

        string hunterProfile = EnsureProfile("Profile_Hunter", "狩人", "装備：粗末な弓、矢筒（仮）");
        string fisherProfile = EnsureProfile("Profile_Fisher", "漁師", "装備：熊手、魚籠（仮）");

        Chapter0SetupMenu.CreateEnemy("狩人", $"{EnemyArt}/hunter_parts/hunter_parts_00.png", null, hunterProfile,
            34f, 0.6f, 8f, 10, EnemyMovementType.KeepDistance, eBow, null);
        Chapter0SetupMenu.CreateEnemy("漁師", $"{EnemyArt}/fisher/fisher_00.png", null, fisherProfile,
            42f, 0.7f, 7f, 10, EnemyMovementType.Straight, null, ePitchfork);
    }

    // ━━━ 草刈りの娘（2026-10-25）【性能は仮】━━━
    //   畑で草を刈っていた村の娘。草刈り鎌を手に、ジグザグに素早く走り込んで細かい3連撃。体力は低い
    //   絵（Assets/assets/enemies/sickle_girl/）が届くまでは、農民の部品の見た目を小さくして代わりにする
    //   村の畑（5面）・市の立つ広場（6面）の Wave に足す。倒すと草刈り鎌を奪える（E_Sickle の奪える確率）
    public const string SickleGirl = "草刈りの娘";
    const string SickleGirlArt = "sickle_girl";

    [MenuItem("Tools/敵/草刈りの娘を作る")]
    static void SickleGirlMenu()
    {
        CreateSickleGirl();
        AddSickleGirlToStages();
        AssetDatabase.SaveAssets();
        Debug.Log("草刈りの娘を作り、村の畑（5面）・市の立つ広場（6面）に足しました");
    }

    static void CreateSickleGirl()
    {
        WeaponData eSickle = AssetDatabase.LoadAssetAtPath<WeaponData>($"{Chapter1Weapons}/E_Sickle.asset");
        string profile = EnsureProfile("Profile_SickleGirl", SickleGirl, "装備：草刈り鎌、刈った草の束（仮）");
        bool ownArt = File.Exists($"{EnemyArt}/{SickleGirlArt}/layout.json");
        string art = ownArt ? SickleGirlArt : "farmer_parts";
        Chapter0SetupMenu.CreateEnemy(SickleGirl, $"{EnemyArt}/{art}/{art}_00.png", null, profile,
            30f, 0.85f, 6f, 9, EnemyMovementType.Zigzag, null, eSickle, obj =>   // 2026-10-26 速さ 1.15→0.85
            {
                EnemyController ec = obj.GetComponent<EnemyController>();
                ec.zigzagAmplitude = 1.0f;
                ec.zigzagFrequency = 3.2f;
                obj.transform.localScale = obj.transform.localScale * 0.85f;   // 小柄
            });
        Apply(art, SickleGirl);
    }

    // 村の畑（5面）：2つ目・3つ目の Wave に2体ずつ。市の立つ広場（6面）：3つ目の Wave に2体。何度実行しても増えない
    static void AddSickleGirlToStages()
    {
        GameObject girl = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyPrefabs}/{SickleGirl}.prefab");
        if (girl == null) return;
        AddToWaves("Assets/Resources/StageData/C1_Stage05_Data.asset", girl, 2, 1, 2);
        AddToWaves("Assets/Resources/StageData/C1_Stage06_Data.asset", girl, 2, 2);
    }

    static void AddToWaves(string stagePath, GameObject enemy, int count, params int[] waveIndices)
    {
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(stagePath);
        if (stage == null) { Debug.LogWarning($"ステージが見つかりません：{stagePath}"); return; }
        foreach (int i in waveIndices)
        {
            if (i < 0 || i >= stage.waves.Count) continue;
            WaveData wave = stage.waves[i];
            if (wave.enemyEntries.Exists(e => e.enemyPrefab == enemy)) continue;
            wave.enemyEntries.Add(new EnemySpawnEntry { enemyPrefab = enemy, count = count });
        }
        stage.enemies.Clear();
        Chapter0SetupMenu.FillEnemyList(stage);
        EditorUtility.SetDirty(stage);
    }

    // ━━━ 動物（2026-10-21）【性能は仮】：武器は持たない。スキル（倒すと奪える）は、中身が決まってから ━━━
    //   弱い動物（2〜4）：狐・猪。強い動物（10〜12）：狼・熊
    static void CreateAnimals()
    {
        Animal("狐", "fox", "Profile_Fox", EnemyClass.C, 22f, 1.0f, 5f, 6, EnemyMovementType.Zigzag, 0f);
        Animal("猪", "boar", "Profile_Boar", EnemyClass.C, 40f, 0.8f, 8f, 8, EnemyMovementType.Charge, 0f);
        Animal("狼", "wolf", "Profile_Wolf", EnemyClass.B, 70f, 1.1f, 10f, 14, EnemyMovementType.Charge, 0f);
        Animal("熊", "bear", "Profile_Bear", EnemyClass.B, 160f, 0.5f, 16f, 25, EnemyMovementType.Straight, 0.42f);
        Animal("鴉", "crow", "Profile_Crow", EnemyClass.C, 18f, 1.2f, 4f, 5, EnemyMovementType.Zigzag, 0f);
        Animal("野うさぎ", "hare", "Profile_Hare", EnemyClass.C, 16f, 1.3f, 4f, 5, EnemyMovementType.Zigzag, 0f);
    }

    static void Animal(string name, string art, string profileFile, EnemyClass enemyClass, float hp, float speed, float power,
                       int gold, EnemyMovementType movement, float colliderRadius)
    {
        string profile = EnsureProfile(profileFile, name, "【仮】野生の動物", enemyClass);
        Chapter0SetupMenu.CreateEnemy(name, $"{EnemyArt}/{art}/{art}_00.png", null, profile,
            hp, speed, power, gold, movement, null, null, obj =>
            {
                if (colliderRadius <= 0f) return;
                CircleCollider2D col = obj.GetComponent<CircleCollider2D>();
                if (col != null) col.radius = colliderRadius;   // 体の大きい動物は当たり判定を広げる
            });
    }

    // 物語のデータ（脅威C）。無ければ農民のものを写して作る
    static string EnsureProfile(string file, string jobName, string memo, EnemyClass enemyClass = EnemyClass.C)
    {
        string path = $"{StoryData}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<EnemyProfile>(path) != null) return path;
        if (!AssetDatabase.CopyAsset($"{StoryData}/Profile_Farmer.asset", path)) return path;
        EnemyProfile profile = AssetDatabase.LoadAssetAtPath<EnemyProfile>(path);
        profile.jobName = jobName;
        profile.enemyClass = enemyClass;
        profile.memos = new List<EnemyMemo> { new EnemyMemo { fromChapter = 1, text = memo } };
        EditorUtility.SetDirty(profile);
        return path;
    }

    internal static void Apply(string artName, params string[] prefabNames)
    {
        string folder = $"{EnemyArt}/{artName}";
        string layoutPath = $"{folder}/layout.json";
        if (!File.Exists(layoutPath))
        {
            Debug.LogError($"部品の配置が見つかりません：{layoutPath}（先に python3 Tools/build_enemy_parts.py を実行）");
            return;
        }
        Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText(layoutPath));
        Sprite assembled = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{artName}_00.png");
        if (assembled == null)
        {
            Debug.LogError($"組み上げた姿が見つかりません：{folder}/{artName}_00.png（Unity の取り込みが終わってから実行）");
            return;
        }

        List<EnemyPartsVisual.Part> parts = new List<EnemyPartsVisual.Part>();
        foreach (LayoutPart lp in layout.parts)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/parts/{lp.name}.png");
            if (sprite == null)
            {
                Debug.LogWarning($"部品の絵が見つかりません：{folder}/parts/{lp.name}.png");
                continue;
            }
            parts.Add(new EnemyPartsVisual.Part
            {
                name = lp.name,
                sprite = sprite,
                offset = new Vector2(lp.x, lp.y),
                order = lp.order,
                role = ParseRole(lp.role),
                light = lp.glow,
                joint = new Vector2(lp.jx, lp.jy),
                scale = lp.scale > 0f ? lp.scale : 1f,
            });
        }

        foreach (string prefabName in prefabNames)
        {
            string path = $"{EnemyPrefabs}/{prefabName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogWarning($"敵が見つかりません：{path}");
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            SpriteRenderer body = FindBody(root);
            if (body == null)
            {
                Debug.LogWarning($"{prefabName}：体の絵（Circle）が見つかりません");
                PrefabUtility.UnloadPrefabContents(root);
                continue;
            }

            // 体の絵を組み上げた姿に。足元ピボットなので、絵の中心が当たり判定の中心（ルート）に来るよう下げる
            body.sprite = assembled;
            Vector3 lp0 = body.transform.localPosition;
            body.transform.localPosition = new Vector3(lp0.x, -layout.height / 2f / PixelsPerUnit, lp0.z);

            EnemyPartsVisual visual = root.GetComponent<EnemyPartsVisual>();
            if (visual == null) visual = root.AddComponent<EnemyPartsVisual>();
            visual.body = body;
            visual.parts = new List<EnemyPartsVisual.Part>(parts);
            visual.elbow = layout.elbow;

            // 赤い目：兜の暗がりへ
            if (layout.eye != null && layout.eye.Length == 2)
            {
                EnemyVisualController ev = root.GetComponent<EnemyVisualController>();
                if (ev == null) ev = root.AddComponent<EnemyVisualController>();
                ev.overrideEyeAnchor = true;
                ev.eyeAnchor = new Vector2(layout.eye[0], layout.eye[1]);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"{prefabName}：部品の見た目（{artName}、部品{parts.Count}つ）を取り込みました");
        }
        AssetDatabase.SaveAssets();
    }

    // 体の絵：Circle という名前の SpriteRenderer（無ければ、敵の層でいちばん大きい絵）
    static SpriteRenderer FindBody(GameObject root)
    {
        SpriteRenderer best = null;
        float largest = 0f;
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.gameObject.name == "Circle") return sr;
            if (sr.sortingLayerID != SortingLayer.NameToID("Enemy") || sr.sprite == null) continue;
            float area = sr.sprite.bounds.size.x * sr.sprite.bounds.size.y;
            if (area > largest) { largest = area; best = sr; }
        }
        return best;
    }

    static EnemyPartsVisual.Role ParseRole(string role) => role switch
    {
        "head" => EnemyPartsVisual.Role.Head,
        "shoulder" => EnemyPartsVisual.Role.Shoulder,
        "hand" => EnemyPartsVisual.Role.Hand,
        "skirt" => EnemyPartsVisual.Role.Skirt,
        "hang" => EnemyPartsVisual.Role.Hang,
        "arm" => EnemyPartsVisual.Role.Arm,
        "tail" => EnemyPartsVisual.Role.Tail,
        "leg_f" => EnemyPartsVisual.Role.LegFront,
        "leg_h" => EnemyPartsVisual.Role.LegHind,
        "wing" => EnemyPartsVisual.Role.Wing,
        "wing_tip" => EnemyPartsVisual.Role.WingTip,
        "ear" => EnemyPartsVisual.Role.Ear,
        _ => EnemyPartsVisual.Role.Body,
    };
}
