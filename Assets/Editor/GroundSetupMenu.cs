using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面タイルのセットアップを自動化するメニュー
//
// 森（1章）と封印跡（0章）で、素材フォルダと作るセットのファイルだけが違う。
//   森    ：Assets/assets/ground, objects            → Ground/Objects_Continent01_Forest
//   封印跡：Assets/assets/ground_seal, objects_seal  → Ground/Objects_Chapter00_Seal
//
// ①「レイヤーセットを作成（素材フォルダから）」
//    Assets/assets/ground/L1〜L4 の画像を読み込み、依頼書の既定値で
//    GroundLayerSet を作る（既にあれば素材だけ入れ直し、数値は残す）
// ②「シーンに地面タイルを追加」
//    開いているシーンに GroundTileGenerator を置き、
//    レイヤーセットと、隠す旧背景（MidLayer・SideDecorationLayer）を自動で割り当てる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GroundSetupMenu
{
    const string GroundRoot = "Assets/assets/ground";
    const string SetFolder = "Assets/Resources/GroundData";
    const string SetPath = SetFolder + "/Ground_Continent01_Forest.asset";

    const string SealGroundRoot = "Assets/assets/ground_seal";
    const string SealSetPath = SetFolder + "/Ground_Chapter00_Seal.asset";

    // 層ごとの素材フォルダと既定値（依頼書 2-3）
    static readonly (string folder, System.Action<GroundLayerDef> preset)[] Layers =
    {
        ("L1_base", d =>
        {
            // 全面・シームレス・回転なし
            d.useNoise = false; d.density = 1f;
            d.randomRotate = false; d.randomFlip = false;
        }),
        ("L2_moss", d =>
        {
            // ノイズが中程度の場所に、広めに
            d.useNoise = true; d.noiseScale = 0.08f; d.octaves = 2;
            d.noiseMin = 0.45f; d.noiseMax = 0.62f; d.density = 0.35f;
            // ★ 斜め上視点の素材は回転すると草が横倒しになるので、反転だけにする
            d.randomRotate = false; d.randomFlip = true;
        }),
        ("L3_undergrowth", d =>
        {
            // ノイズが高い場所に、狭めに
            d.useNoise = true; d.noiseScale = 0.15f; d.octaves = 2;
            d.noiseMin = 0.66f; d.noiseMax = 1f; d.density = 0.35f;
            d.randomRotate = false; d.randomFlip = true;
        }),
        ("L4_decor", d =>
        {
            // ごくまばらに
            d.useNoise = false; d.density = 0.015f;
            d.randomRotate = false; d.randomFlip = true;
        }),
    };

    [MenuItem("Tools/地面タイル/レイヤーセットを作成（素材フォルダから）")]
    static void CreateLayerSet() => CreateLayerSet(GroundRoot, SetPath);

    [MenuItem("Tools/地面タイル/封印跡（0章）/レイヤーセットを作成")]
    internal static void CreateSealLayerSet() => CreateLayerSet(SealGroundRoot, SealSetPath);

    // ─── 岸辺（0章の3ステージ目）：封印跡の素材に、森（地上）の素材を混ぜて「地上に近づけた」地面 ───
    //   L1 は岸辺の土（ground_shore）、L2〜L4 は封印跡と森の素材を半々に
    const string ShoreSetPath = SetFolder + "/Ground_Chapter00_Shore.asset";
    const string ShoreObjectSetPath = SetFolder + "/Objects_Chapter00_Shore.asset";

    [MenuItem("Tools/地面タイル/封印跡（0章）/岸辺（3ステージ目）のセットを作成")]
    internal static void CreateShoreSets()
    {
        CreateLayerSet(new[]
        {
            new[] { "Assets/assets/ground_shore/L1_base" },   // 岸辺の土（本番の素材 2026-10-16）
            new[] { $"{SealGroundRoot}/L2_moss", $"{GroundRoot}/L2_moss" },
            new[] { $"{SealGroundRoot}/L3_undergrowth", $"{GroundRoot}/L3_undergrowth" },
            new[] { $"{SealGroundRoot}/L4_decor", $"{GroundRoot}/L4_decor" },
        }, ShoreSetPath);

        // 地上物：海の名残（流木・フジツボの岩・珊瑚・魚の骨）と、地上の物（岩・草・枯れ木）
        CreateObjectSet(new[] { SealObjectRoot, ObjectRoot }, ShoreObjectSetPath, new HashSet<string>
        {
            "driftwood", "barnacle_rock", "coral", "fish_skeleton",
            "rock_small", "rock_large", "fern_bush", "flower_grass", "tree_dead",
        });
    }

    static void CreateLayerSet(string groundRoot, string setPath)
    {
        string[][] folders = new string[Layers.Length][];
        for (int i = 0; i < Layers.Length; i++) folders[i] = new[] { $"{groundRoot}/{Layers[i].folder}" };
        CreateLayerSet(folders, setPath);
    }

    // layerFolders[i]：i層目に入れる素材のフォルダ（複数なら混ぜる）
    static void CreateLayerSet(string[][] layerFolders, string setPath)
    {
        List<Sprite>[] layerSprites = new List<Sprite>[layerFolders.Length];
        for (int i = 0; i < layerFolders.Length; i++)
        {
            layerSprites[i] = new List<Sprite>();
            foreach (string folder in layerFolders[i]) layerSprites[i].AddRange(LoadSprites(folder));
        }
        CreateLayerSet(layerSprites, setPath);
    }

    // layerSprites[i]：i層目に入れる素材（1章の12ステージのように、フォルダの一部だけ使う時）
    internal static GroundLayerSet CreateLayerSet(List<Sprite>[] layerSprites, string setPath)
    {
        GroundLayerSet set = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(setPath);
        bool isNew = set == null;

        if (isNew)
        {
            if (!AssetDatabase.IsValidFolder(SetFolder))
            {
                Directory.CreateDirectory(SetFolder);
                AssetDatabase.Refresh();
            }
            set = ScriptableObject.CreateInstance<GroundLayerSet>();
        }

        for (int i = 0; i < Layers.Length; i++)
        {
            if (set.layers.Count <= i)
            {
                GroundLayerDef def = new GroundLayerDef { layerName = Layers[i].folder };
                Layers[i].preset(def);
                set.layers.Add(def);
            }
            // ★ 素材は毎回フォルダの中身で入れ直す（数値は残す）
            GroundLayerDef layer = set.layers[i];
            layer.sprites = new List<Sprite>(layerSprites[i]);
            ApplyPatternFromNames(layer);
        }

        if (isNew) AssetDatabase.CreateAsset(set, setPath);
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();

        Selection.activeObject = set;
        Debug.Log($"地面レイヤーセットを{(isNew ? "作成" : "更新")}しました：{setPath}");
        return set;
    }

    internal static List<Sprite> LoadSprites(string folder)
    {
        List<Sprite> sprites = new List<Sprite>();
        if (!AssetDatabase.IsValidFolder(folder)) return sprites;

        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if (sprite != null) sprites.Add(sprite);
        }
        sprites.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        return sprites;
    }

    // ★ pixel_snap.py --split の出力（名前_r00_c00）なら、行数・列数を読み取って模様モードにする。
    //   名前順に並べてあるので、spritesは「模様ごと → 上の行から → 左から」の順になる
    static readonly System.Text.RegularExpressions.Regex SplitName =
        new System.Text.RegularExpressions.Regex(@"_r(\d+)_c(\d+)$");

    static void ApplyPatternFromNames(GroundLayerDef layer)
    {
        int maxRow = -1, maxCol = -1;
        foreach (Sprite sprite in layer.sprites)
        {
            var m = SplitName.Match(sprite.name);
            if (!m.Success)
            {
                // 分割タイルでない素材が混ざっていれば通常モード
                if (layer.IsPattern)
                {
                    layer.patternColumns = layer.patternRows = 1;
                    Debug.Log($"{layer.layerName}：分割タイル以外が含まれるため、模様モードを解除しました");
                }
                return;
            }
            maxRow = Mathf.Max(maxRow, int.Parse(m.Groups[1].Value));
            maxCol = Mathf.Max(maxCol, int.Parse(m.Groups[2].Value));
        }
        if (maxRow < 0) return;

        layer.patternColumns = maxCol + 1;
        layer.patternRows = maxRow + 1;
        layer.randomRotate = false;
        layer.randomFlip = false;
        Debug.Log($"{layer.layerName}：模様モード（{layer.patternColumns}×{layer.patternRows}枚）を設定しました");
    }

    // ━━━ 地上物（木・岩など）━━━
    const string ObjectRoot = "Assets/assets/objects";
    const string ObjectSetPath = SetFolder + "/Objects_Continent01_Forest.asset";
    const string SealObjectRoot = "Assets/assets/objects_seal";
    const string SealObjectSetPath = SetFolder + "/Objects_Chapter00_Seal.asset";
    const string ColorAdjustShaderPath = "Assets/Shaders/SpriteColorAdjust.shader";

    // 種類ごとの既定値（名前の「_番号」を除いた部分で引く）
    //   weight：出やすさ / center：画面中央から離す距離 / noise：置く場所のノイズ範囲
    static readonly Dictionary<string, (float weight, float center, float noiseMin, float noiseMax)> ObjectPresets =
        new Dictionary<string, (float, float, float, float)>
        {
            // 大きな木は端に寄せ、ノイズの高い「森っぽい場所」に固める
            { "tree_giant",     (1.0f, 2.0f, 0.50f, 1f) },
            { "tree_broadleaf", (1.5f, 1.6f, 0.45f, 1f) },
            // 枯れ木は森の薄い場所に
            { "tree_dead",      (0.6f, 1.6f, 0.00f, 0.55f) },
            { "log",            (0.6f, 1.2f, 0f, 1f) },
            { "fern_bush",      (1.5f, 0.8f, 0f, 1f) },
            { "rock_large",     (0.8f, 1.0f, 0f, 1f) },
            { "rock_small",     (1.2f, 0f,   0f, 1f) },
            { "mushroom",       (1.2f, 0f,   0f, 1f) },
            { "flower_grass",   (1.2f, 0f,   0f, 1f) },

            // ─── 封印跡（0章）：大きな物（船の残骸・祠・石柱）は端に寄せてまばらに ───
            { "shipwreck",       (0.3f, 2.2f, 0.55f, 1f) },
            { "shrine",          (0.3f, 1.8f, 0f,    1f) },
            { "pillar_standing", (0.7f, 1.6f, 0f,    1f) },
            { "pillar_leaning",  (0.7f, 1.6f, 0f,    1f) },
            { "pillar_fallen",   (0.6f, 1.6f, 0f,    1f) },
            { "lantern_post",    (0.4f, 1.6f, 0f,    1f) },
            { "barnacle_rock",   (1.0f, 1.0f, 0f,    1f) },
            { "driftwood",       (1.0f, 1.0f, 0f,    1f) },
            { "chain_broken",    (1.0f, 0.5f, 0f,    1f) },
            { "fish_skeleton",   (0.8f, 0.5f, 0f,    1f) },
            { "coral",           (1.2f, 0f,   0f,    1f) },

            // ─── 1章（12ステージ）───
            //   画面の横幅は約5.6ユニット（32px＝1ユニット）。大きな建物は真ん中を空けるよう、
            //   「画面の中央から 1.5 ＋ 横幅の半分」より外に置く（画面の端から一部がのぞく）
            // 砂浜
            { "beach_boat",      (0.4f, 3.5f, 0f,    1f) },
            { "beach_net",       (0.6f, 2.5f, 0f,    1f) },
            { "beach_pier",      (0.6f, 2.0f, 0f,    1f) },
            { "beach_rocks",     (0.8f, 2.5f, 0f,    1f) },
            // 荒れた森・森の奥
            { "wild_thicket",    (1.2f, 1.5f, 0.4f,  1f) },
            { "wild_burrow",     (0.4f, 2.5f, 0f,    1f) },
            { "wild_mossrock",   (0.8f, 1.5f, 0f,    1f) },
            { "deep_roots",      (0.4f, 4.2f, 0f,    1f) },
            { "deep_carcass",    (0.5f, 1.5f, 0f,    1f) },
            { "deep_poison_mushroom", (1.0f, 0.8f, 0f, 1f) },
            { "deep_claw_rock",  (0.6f, 2.0f, 0f,    1f) },
            { "deep_bone_pile",  (0.5f, 2.5f, 0f,    1f) },
            { "deep_cave",       (0.2f, 4.0f, 0f,    1f) },
            // 土の道
            { "road_signpost",   (0.4f, 1.5f, 0f,    1f) },
            { "road_stump",      (1.0f, 1.2f, 0f,    1f) },
            // 村の大門
            { "palisade_straight", (1.0f, 3.5f, 0f,  1f) },
            { "palisade_corner", (0.4f, 3.5f, 0f,    1f) },
            { "watchtower",      (0.4f, 3.0f, 0f,    1f) },
            { "brazier",         (0.6f, 1.5f, 0f,    1f) },
            // 畑
            { "field_plot",      (1.0f, 3.5f, 0f,    1f) },
            { "scarecrow",       (0.8f, 1.2f, 0f,    1f) },
            { "haystack",        (1.0f, 1.2f, 0f,    1f) },
            { "shed",            (0.4f, 3.3f, 0f,    1f) },
            { "cart",            (0.4f, 3.3f, 0f,    1f) },
            { "fence",           (0.8f, 2.0f, 0f,    1f) },
            // 村
            { "house_shingle",   (0.6f, 4.3f, 0f,    1f) },
            { "house_cottage",   (0.8f, 3.5f, 0f,    1f) },
            { "house_tall",      (0.8f, 3.3f, 0f,    1f) },
            { "house_thatched",  (0.6f, 4.0f, 0f,    1f) },
            { "market_stall",    (0.8f, 3.3f, 0f,    1f) },
            { "well",            (0.3f, 2.2f, 0f,    1f) },
            { "well2",           (0.3f, 2.2f, 0f,    1f) },
            { "barrel",          (1.0f, 0.8f, 0f,    1f) },
            { "barrels_group",   (0.8f, 1.6f, 0f,    1f) },
            { "crate",           (1.0f, 0.8f, 0f,    1f) },
            { "campfire",        (0.3f, 1.5f, 0f,    1f) },
            { "woodpile",        (0.6f, 3.0f, 0f,    1f) },
            { "clothesline",     (0.5f, 3.5f, 0f,    1f) },
        };

    [MenuItem("Tools/地面タイル/地上物セットを作成（素材フォルダから）")]
    static void CreateObjectSet() => CreateObjectSet(ObjectRoot, ObjectSetPath);

    [MenuItem("Tools/地面タイル/封印跡（0章）/地上物セットを作成")]
    internal static void CreateSealObjectSet() => CreateObjectSet(SealObjectRoot, SealObjectSetPath);

    static void CreateObjectSet(string objectRoot, string objectSetPath) =>
        CreateObjectSet(new[] { objectRoot }, objectSetPath, null);

    // only：この種類だけ入れる（null なら全部）
    internal static GroundObjectSet CreateObjectSet(string[] objectRoots, string objectSetPath, HashSet<string> only)
    {
        GroundObjectSet set = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(objectSetPath);
        bool isNew = set == null;
        if (isNew)
        {
            if (!AssetDatabase.IsValidFolder(SetFolder))
            {
                Directory.CreateDirectory(SetFolder);
                AssetDatabase.Refresh();
            }
            set = ScriptableObject.CreateInstance<GroundObjectSet>();
        }

        // 素材を種類ごとにまとめる（tree_giant_00, tree_giant_01 → tree_giant）
        var groups = new SortedDictionary<string, List<Sprite>>();
        List<Sprite> sprites = new List<Sprite>();
        foreach (string root in objectRoots) sprites.AddRange(LoadSprites(root));
        foreach (Sprite sprite in sprites)
        {
            string key = System.Text.RegularExpressions.Regex.Replace(sprite.name, @"_\d+$", "");
            if (only != null && !only.Contains(key)) continue;
            if (!groups.TryGetValue(key, out List<Sprite> list))
                groups[key] = list = new List<Sprite>();
            list.Add(sprite);
        }

        foreach (var pair in groups)
        {
            // ★ 既にある種類は素材だけ入れ直し、調整した数値は残す
            GroundObjectEntry entry = set.entries.Find(e => e.name == pair.Key);
            if (entry == null)
            {
                entry = new GroundObjectEntry { name = pair.Key };
                if (ObjectPresets.TryGetValue(pair.Key, out var preset))
                {
                    entry.weight = preset.weight;
                    entry.minDistanceFromCenter = preset.center;
                    entry.noiseMin = preset.noiseMin;
                    entry.noiseMax = preset.noiseMax;
                }
                set.entries.Add(entry);
            }
            entry.sprites = pair.Value;
        }

        // ★ シェーダーを参照しておくと、ビルドにも含まれる
        set.colorAdjustShader = AssetDatabase.LoadAssetAtPath<Shader>(ColorAdjustShaderPath);

        if (isNew) AssetDatabase.CreateAsset(set, objectSetPath);
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();

        Selection.activeObject = set;
        Debug.Log($"地上物セットを{(isNew ? "作成" : "更新")}しました：{objectSetPath}（{groups.Count}種類）");
        return set;
    }

    [MenuItem("Tools/地面タイル/シーンに地面タイルを追加")]
    static void AddToScene()
    {
        GroundTileGenerator generator = Object.FindObjectOfType<GroundTileGenerator>();
        bool created = false;

        if (generator == null)
        {
            GroundLayerSet set = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(SetPath);
            if (set == null)
            {
                CreateLayerSet();
                set = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(SetPath);
            }

            GameObject obj = new GameObject("GroundTiles");
            Undo.RegisterCreatedObjectUndo(obj, "地面タイルを追加");

            generator = obj.AddComponent<GroundTileGenerator>();
            generator.defaultLayerSet = set;
            generator.stageScrollManager = Object.FindObjectOfType<StageScrollManager>();

            // ★ 置き換える旧背景（見つかったものだけ）
            foreach (string name in new[] { "MidLayer", "SideDecorationLayer" })
            {
                GameObject legacy = GameObject.Find(name);
                if (legacy != null) generator.legacyBackgrounds.Add(legacy);
            }
            created = true;
        }

        // ★ 地上物の配置（既にGroundTilesがあるシーンにも後から足せる）
        GroundObjectPlacer placer = generator.GetComponent<GroundObjectPlacer>();
        bool placerAdded = false;
        if (placer == null)
        {
            GroundObjectSet objectSet = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(ObjectSetPath);
            if (objectSet == null)
            {
                CreateObjectSet();
                objectSet = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(ObjectSetPath);
            }

            placer = Undo.AddComponent<GroundObjectPlacer>(generator.gameObject);
            placer.ground = generator;
            placer.defaultObjectSet = objectSet;
            placer.colorAdjustShader = AssetDatabase.LoadAssetAtPath<Shader>(ColorAdjustShaderPath);
            placerAdded = true;
        }

        EditorSceneManager.MarkSceneDirty(generator.gameObject.scene);
        Selection.activeObject = generator.gameObject;

        if (!created && !placerAdded)
            Debug.Log("このシーンには既に地面タイルと地上物の配置があります");
        else
            Debug.Log($"GroundTiles を{(created ? "追加" : "更新")}しました" +
                      $"（隠す旧背景：{generator.legacyBackgrounds.Count}件、地上物：{(placerAdded ? "追加" : "既存")}）。シーンを保存してください");
    }
}
