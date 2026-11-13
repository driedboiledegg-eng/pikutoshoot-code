using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 1章（深い森と小さな村）の12ステージを、地面・地上物・決まった配置ごと作るメニュー
//
// 「Tools/ストーリー/1章の12ステージを作成」
//   地面のセット（7つ）  ：砂浜・荒れた森・門の前・畑・村の広場・土の道・森の奥（Resources/GroundData/Ground_C1_*）
//   地上物のセット（9つ）：上の7つ＋村の広場を「市の立つ広場（6）」「村の中心（7・8）」に分け、森の奥に「獣のねぐら（12）」
//   ステージ（12）       ：Resources/StageData/C1_Stage01〜12_Data。大陸（Continent_01_Data）の一覧を12ステージに差し替える
//   決まった配置         ：①小舟・桟橋 ④大門と柵 ⑧教会・村長の家 ⑨道標 ⑫洞窟の入口・骨の山
// 構成は docs/CHAPTER1_ASSETS.md「12ステージの構成」。
//
// 何度実行してもよい：
//   ・地面・地上物のセットは素材だけ入れ直し、Inspector で変えた数値は残す
//   ・ステージの地面・地上物・決まった配置は毎回入れ直す
//   ・Wave は、まだ1つも無いステージにだけ作る（調整した Wave は消さない）
// 【仮】敵：動物・漁師・狩人の絵がまだ無いので、今ある敵で代わりにしている
//   動物（弱）→ 名もなき民、動物（強）→ 突撃兵（漁師・狩人は 2026-10-21 に本物を作った）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter1StagesMenu
{
    const string GroundData = "Assets/Resources/GroundData";
    const string StageFolder = "Assets/Resources/StageData";
    const string ContinentPath = StageFolder + "/Continent_01_Data.asset";
    const string OldStage1Path = StageFolder + "/C1_Stage01_Data.asset";   // 1章の1ステージ目（絵・BGMを借りる。以前の Stage1_Data は 2026-10-23 に消した）
    const string EnemyFolder = "Assets/Prefab/Enemy";
    const string A = "Assets/assets";

    [MenuItem("Tools/ストーリー/1章の12ステージを作成")]
    static void Create() => Build();

    internal static void Build()
    {
        ContinentData continent = AssetDatabase.LoadAssetAtPath<ContinentData>(ContinentPath);
        if (continent == null)
        {
            Debug.LogError($"1章の大陸データが見つかりません：{ContinentPath}");
            return;
        }

        // ━━━ 地面のセット ━━━
        GroundLayerSet gBeach = Layers("Beach", 1101,
            Sprites($"{A}/ground_beach/L1_base"), Sprites($"{A}/ground_beach/L2_moss"),
            Sprites($"{A}/ground_beach/L3_undergrowth"), Sprites($"{A}/ground_beach/L4_decor"));
        // 荒れた森：草の茂った地面（2026-10-19）に、落ち葉・いばら・獣の足跡を足す
        GroundLayerSet gWild = Layers("Wild", 1102,
            Sprites($"{A}/ground_wild/L1_base", "wild_grass"),
            Mix($"{A}/ground_wild/L2_moss", $"{A}/ground/L2_moss"),
            Mix($"{A}/ground_wild/L3_undergrowth", $"{A}/ground/L3_undergrowth"),
            Mix($"{A}/ground_wild/L4_decor", $"{A}/ground/L4_decor"));
        // 門の前（森の外れ）：草まじりの土（2026-10-19）に、土の道の草・茂み・石
        GroundLayerSet gGate = Layers("Gate", 1103,
            Sprites($"{A}/ground_wild/L1_base", "wild_dirt"), Sprites($"{A}/ground_road/L2_moss", "road_grass"),
            Sprites($"{A}/ground_road/L3_undergrowth", "road_bush"), Sprites($"{A}/ground_road/L4_decor", "road_decor"));   // ★ 2026-11-13 同じフォルダの5章の絵（c5_road_*）を混ぜない
        // 畑：あぜの草は土の道の草を使う
        GroundLayerSet gFarm = Layers("Farm", 1104,
            Sprites($"{A}/ground_farm/L1_base"), Sprites($"{A}/ground_road/L2_moss", "road_grass"),
            Sprites($"{A}/ground_farm/L3_undergrowth"), Sprites($"{A}/ground_farm/L4_decor"));
        GroundLayerSet gVillage = Layers("Village", 1105,
            Sprites($"{A}/ground_village/L1_base"), Sprites($"{A}/ground_village/L2_moss"),
            Sprites($"{A}/ground_village/L3_undergrowth"), Sprites($"{A}/ground_village/L4_decor"));
        // ★ 2026-11-13 L1 は轍の道（road_ruts）だけ。road_ground（麦畑と石畳）は 10/18 にやめた絵だが、フォルダごと読むと戻ってしまい、森へ続く道に畑の区画が出ていた。L3・L4 も5章の c5_road_* を混ぜない
        GroundLayerSet gRoad = Layers("Road", 1106,
            Sprites($"{A}/ground_road/L1_base", "road_ruts"), Sprites($"{A}/ground_road/L2_moss", "road_grass"),
            Sprites($"{A}/ground_road/L3_undergrowth", "road_"), Sprites($"{A}/ground_road/L4_decor", "road_decor"));
        GroundLayerSet gDeep = Layers("Deep", 1107,
            Sprites($"{A}/ground_deep/L1_base"), Sprites($"{A}/ground_deep/L2_moss"),
            Sprites($"{A}/ground_deep/L3_undergrowth"), Sprites($"{A}/ground_deep/L4_decor"));

        // ━━━ 地上物のセット ━━━
        string objects = $"{A}/objects", seal = $"{A}/objects_seal", beach = $"{A}/objects_beach",
               wild = $"{A}/objects_wild", village = $"{A}/village", road = $"{A}/objects_road", deep = $"{A}/objects_deep";

        GroundObjectSet oBeach = Objects("Beach", 2101, 0.16f, new[] { beach, seal },
            "beach_boat", "beach_net", "beach_pier", "beach_rocks", "driftwood", "barnacle_rock", "fish_skeleton", "coral");
        GroundObjectSet oWild = Objects("Wild", 2102, 0.3f, new[] { objects, wild },
            "tree_giant", "tree_broadleaf", "tree_dead", "log", "fern_bush", "rock_large", "rock_small", "mushroom",
            "flower_grass", "wild_thicket", "wild_burrow", "wild_mossrock");
        GroundObjectSet oGate = Objects("Gate", 2103, 0.18f, new[] { objects, wild, village },
            "tree_broadleaf", "tree_dead", "fern_bush", "rock_small", "flower_grass", "wild_thicket",
            "palisade_straight", "palisade_corner", "watchtower", "brazier", "fence");
        // 畑：井戸・岩は置かない（畑の中にあると浮いて見えた）
        GroundObjectSet oFarm = Objects("Farm", 2104, 0.16f, new[] { village, objects },
            "field_plot", "scarecrow", "haystack", "shed", "cart", "fence", "flower_grass", "tree_broadleaf");
        GroundObjectSet oPlaza = Objects("Plaza", 2105, 0.2f, new[] { village },
            "house_cottage", "house_thatched", "market_stall", "well", "barrel", "crate", "barrels_group", "cart", "campfire");
        GroundObjectSet oCenter = Objects("Center", 2106, 0.2f, new[] { village },
            "house_shingle", "house_tall", "house_cottage", "woodpile", "clothesline", "well2", "barrels_group", "crate", "barrel");
        GroundObjectSet oRoad = Objects("Road", 2107, 0.16f, new[] { road, village, objects },
            "road_signpost", "road_stump", "cart", "fence", "tree_broadleaf", "tree_dead", "fern_bush", "rock_small", "flower_grass", "log");
        GroundObjectSet oDeep = Objects("Deep", 2108, 0.3f, new[] { objects, wild, deep },
            "tree_giant", "tree_dead", "fern_bush", "mushroom", "rock_large", "log", "wild_mossrock",
            "deep_roots", "deep_carcass", "deep_poison_mushroom", "deep_claw_rock");
        GroundObjectSet oLair = Objects("Lair", 2109, 0.26f, new[] { objects, wild, deep },
            "tree_giant", "tree_dead", "fern_bush", "rock_large", "wild_mossrock", "wild_burrow",
            "deep_roots", "deep_carcass", "deep_poison_mushroom", "deep_claw_rock", "deep_bone_pile");

        // 森は木を多く：木が選ばれやすく、置ける場所（森の濃さ）も広くする。大きな木は真ん中を空ける
        foreach (GroundObjectSet forest in new[] { oWild, oDeep, oLair })
        {
            Tune(forest, "tree_giant", 2.5f, 2.0f, 0.3f);
            Tune(forest, "tree_broadleaf", 3.0f, 1.4f, 0.25f);
            Tune(forest, "tree_dead", 1.0f, 1.4f, 0f);
        }
        Tune(oGate, "tree_broadleaf", 2.0f, 1.4f, 0f);
        Tune(oGate, "tree_dead", 1.0f, 1.4f, 0f);

        // ━━━ 敵（【仮】の代わりは上の説明のとおり）━━━
        GameObject people = Enemy("名もなき民");
        GameObject spear = Enemy("見回り兵_槍");
        GameObject bow = Enemy("見回り兵_弓");
        GameObject farmer = Enemy("農民");
        GameObject woodcutter = Enemy("木こり");
        GameObject teller = Enemy("占い師");
        GameObject cleric = Enemy("聖職者");
        GameObject gatekeeper = Enemy("村の門番");
        GameObject chief = Enemy("村長");
        GameObject beastmaster = Enemy("魔族の動物使い");
        GameObject animal = people;            // 【仮】動物（弱）
        GameObject beast = EnemyOrNull("熊") ?? people;    // 動物（強）。2026-10-23 部品の動きの前の敵（突撃兵）は消した
        // 漁師・狩人（2026-10-21、部品の見た目と一緒に作った。「Tools/敵/部品の見た目をすべて取り込む」）。無ければ仮の代わり
        GameObject herder = EnemyOrNull("農民") ?? people;   // 2026-10-23 部品の動きの前の敵（牧夫）は消した
        GameObject fisher = EnemyOrNull("漁師") ?? herder;
        GameObject hunter = EnemyOrNull("狩人") ?? bow;
        GameObject girl = EnemyOrNull(EnemyPartsMenu.SickleGirl) ?? people;   // 2026-10-25 草刈りの娘（Tools/敵/草刈りの娘を作る）

        // ━━━ ステージ ━━━
        List<StageData> stages = new List<StageData>
        {
            Stage(1, "砂浜", "打ち上げられた砂浜。見回りの兵がうろついている。", gBeach, oBeach, new Vector2(0.13f, 0.17f), st =>
            {
                Wave(st, "波打ち際", 2.6f, 0.45f, (people, 2));
                Wave(st, "見回り", 2.4f, 0.45f, (people, 2), (spear, 1));
                Wave(st, "弓の見回り", 2.3f, 0.5f, (people, 2), (bow, 1));
            }, st =>
            {
                Piece(st, $"{beach}/beach_boat_00.png", 2.9f, 1.2f);
                Piece(st, $"{beach}/beach_pier_00.png", -2.3f, 2.4f);
                Piece(st, $"{beach}/beach_pier_00.png", -2.0f, 3.6f);
                Piece(st, $"{beach}/beach_net_00.png", -2.6f, -1.6f, true);
            }),
            Stage(2, "荒れた森", "人の手が入っていない森。獣の気配がする。", gWild, oWild, new Vector2(0.24f, 0.30f), st =>
            {
                Wave(st, "下草の中【仮：動物】", 2.6f, 0.45f, (animal, 3));
                Wave(st, "獣道【仮：動物】", 2.4f, 0.5f, (animal, 3));
                Wave(st, "巣穴【仮：動物】", 2.2f, 0.5f, (animal, 4));
            }),
            Stage(3, "けもの道", "獣が踏み固めた細い道。", gWild, oWild, new Vector2(0.36f, 0.42f), st =>
            {
                Wave(st, "いばら【仮：動物】", 2.4f, 0.45f, (animal, 3));
                Wave(st, "倒木【仮：動物】", 2.2f, 0.5f, (animal, 4));
                Wave(st, "群れ【仮：動物】", 2.1f, 0.5f, (animal, 5));
            }),
            Stage(4, "村の大門", "森を抜けると、丸太の柵と大きな門。門番が守っている。", gGate, oGate, new Vector2(0.50f, 0.63f), st =>
            {
                Wave(st, "森の外れ【仮：動物】", 2.4f, 0.45f, (animal, 3));
                Wave(st, "柵の前", 2.3f, 0.45f, (people, 2), (spear, 1));
                WaveData boss = Wave(st, "門番", 2f, 0.4f, (gatekeeper, 1), (people, 2), (spear, 1));
                Reinforce(boss, 9f, 2, 8f, people);
            }, st =>
            {
                // 少し進むと、正面に大門。左右は丸太の柵と見張り台
                Piece(st, $"{village}/gate_00.png", 0f, 9f);
                Piece(st, $"{village}/palisade_straight_00.png", -4.6f, 9.1f);
                Piece(st, $"{village}/palisade_straight_00.png", 4.6f, 9.1f, true);
                Piece(st, $"{village}/watchtower_00.png", -3.7f, 10.6f);
                Piece(st, $"{village}/brazier_00.png", -1.9f, 8.2f);
                Piece(st, $"{village}/brazier_00.png", 1.9f, 8.2f, true);
            }),
            Stage(5, "村の畑", "門の内側に広がる畑。", gFarm, oFarm, new Vector2(0.58f, 0.55f), st =>
            {
                Wave(st, "畝の間", 2.5f, 0.45f, (people, 2), (farmer, 1));
                Wave(st, "あぜ道【仮：漁師】", 2.3f, 0.5f, (people, 2), (fisher, 1), (girl, 2));
                Wave(st, "干し草", 2.2f, 0.5f, (people, 2), (farmer, 1), (fisher, 1), (girl, 2));
            }, st =>
            {
                Piece(st, $"{village}/scarecrow_00.png", 1.8f, 2.2f);
            }),
            Stage(6, "市の立つ広場", "屋台が並ぶ、村の広場。", gVillage, oPlaza, new Vector2(0.42f, 0.74f), st =>
            {
                Wave(st, "屋台", 2.4f, 0.45f, (people, 3), (farmer, 1));
                Wave(st, "井戸端【仮：漁師】", 2.3f, 0.5f, (people, 2), (fisher, 1));
                Wave(st, "人だかり", 2.1f, 0.5f, (people, 3), (farmer, 1), (fisher, 1), (girl, 2));
            }),
            Stage(7, "村の中心", "大きな家が並ぶ、村の中心。", gVillage, oCenter, new Vector2(0.50f, 0.78f), st =>
            {
                Wave(st, "薪の山", 2.4f, 0.45f, (people, 3), (woodcutter, 1));
                Wave(st, "物干し【仮：狩人】", 2.2f, 0.5f, (people, 2), (hunter, 1));
                Wave(st, "家並み", 2.1f, 0.5f, (people, 2), (woodcutter, 1), (hunter, 1));
            }),
            Stage(8, "村長の家の前", "教会と村長の家。村長と聖職者が待っている。", gVillage, oCenter, new Vector2(0.55f, 0.88f), st =>
            {
                Wave(st, "教会の前", 2.4f, 0.45f, (people, 3));
                Wave(st, "村の衆", 2.2f, 0.5f, (people, 2), (farmer, 1));
                WaveData boss = Wave(st, "村長と聖職者", 2f, 0.4f, (chief, 1), (cleric, 1), (people, 2), (farmer, 1));
                Reinforce(boss, 9f, 2, 8f, people, farmer);
            }, st =>
            {
                Piece(st, $"{village}/church_00.png", -4.0f, 3.5f);
                Piece(st, $"{village}/chief_house_00.png", 4.5f, 7.5f);
                Piece(st, $"{village}/well2_00.png", 2.0f, 2.0f);
            }),
            Stage(9, "森へ続く道", "村の裏から、深い森へ続く土の道。", gRoad, oRoad, new Vector2(0.70f, 0.66f), st =>
            {
                Wave(st, "村の外れ", 2.5f, 0.45f, (people, 3));
                Wave(st, "荷車", 2.3f, 0.5f, (people, 2), (farmer, 1));
                Wave(st, "占い師", 2.1f, 0.5f, (people, 2), (teller, 1), (farmer, 1));
            }, st =>
            {
                Piece(st, $"{road}/road_signpost_00.png", 1.7f, 2.0f);
            }),
            Stage(10, "深い森", "日の光が届かない森。大きな獣が棲む。", gDeep, oDeep, new Vector2(0.78f, 0.50f), st =>
            {
                Wave(st, "苔の道【仮：動物（強）】", 2.6f, 0.45f, (beast, 2), (animal, 2));
                Wave(st, "大きな根【仮：動物（強）】", 2.4f, 0.5f, (beast, 3));
                Wave(st, "獣の骨【仮：動物（強）】", 2.2f, 0.5f, (beast, 3), (animal, 2));
            }),
            Stage(11, "森の奥深く", "獣の声が近い。", gDeep, oDeep, new Vector2(0.76f, 0.34f), st =>
            {
                Wave(st, "毒キノコ【仮：動物（強）】", 2.5f, 0.45f, (beast, 3));
                Wave(st, "爪痕【仮：動物（強）】", 2.3f, 0.5f, (beast, 3), (animal, 2));
                Wave(st, "群れ【仮：動物（強）】", 2.1f, 0.5f, (beast, 4));
            }),
            Stage(12, "獣のねぐら", "骨が積み上がった洞窟の前。獣使いが待っている。", gDeep, oLair, new Vector2(0.84f, 0.18f), st =>
            {
                Wave(st, "ねぐらの前【仮：動物（強）】", 2.4f, 0.45f, (beast, 3));
                Wave(st, "骨の山【仮：動物（強）】", 2.2f, 0.5f, (beast, 2), (animal, 2));
                WaveData boss = Wave(st, "獣使い", 2f, 0.4f, (beastmaster, 1), (beast, 2), (animal, 2));
                Reinforce(boss, 9f, 2, 8f, animal, beast);
            }, st =>
            {
                Piece(st, $"{deep}/deep_bone_pile_00.png", -2.6f, 4.5f);
                Piece(st, $"{deep}/deep_claw_rock_00.png", 3.0f, 6.0f, true);
                Piece(st, $"{deep}/deep_cave_00.png", 0.6f, 10.5f);
                Piece(st, $"{deep}/deep_carcass_00.png", -2.4f, 11.0f, true);
            }),
        };

        // 作ってあった Wave の【仮】の動物を、本物に差し替える（2026-10-21）
        //   弱い動物（②〜④の【仮：動物】の名もなき民）→ 狐・猪を Wave ごとに交互
        //   強い動物（⑩〜⑫の突撃兵）→ 狼（3つ目の Wave ごとに熊）。そこに混ざる弱い動物は猪
        GameObject fox = EnemyOrNull("狐"), boar = EnemyOrNull("猪"), wolf = EnemyOrNull("狼"), bear = EnemyOrNull("熊");
        for (int i = 0; i < stages.Count; i++)
        {
            StageData stage = stages[i];
            bool changed = false;
            for (int k = 0; k < stage.waves.Count; k++)
            {
                WaveData wave = stage.waves[k];
                if (i >= 1 && i <= 3 && wave.waveName.Contains("【仮：動物】") && fox != null && boar != null)
                    changed |= Swap(wave, people, k % 2 == 0 ? fox : boar, "【仮：動物】");
                if (i >= 9 && i <= 11 && wolf != null && bear != null)
                {
                    bool tagged = wave.waveName.Contains("【仮：動物（強）】");
                    if (tagged && boar != null) changed |= Swap(wave, people, boar, "");
                    if (tagged || wave.waveName == "獣使い")
                        changed |= Swap(wave, beast, k % 3 == 2 ? bear : wolf, "【仮：動物（強）】");
                }
            }
            if (!changed) continue;
            stage.enemies.Clear();
            Chapter0SetupMenu.FillEnemyList(stage);
            EditorUtility.SetDirty(stage);
        }

        // ②〜④の弱い動物は、狐 → 猪 → 鴉 → 野うさぎ を Wave ごとに順に（鴉・野うさぎがあれば）
        GameObject crow = EnemyOrNull("鴉"), hare = EnemyOrNull("野うさぎ");
        if (fox != null && boar != null && crow != null && hare != null)
        {
            GameObject[] weak = { fox, boar, crow, hare };
            for (int i = 1; i <= 3 && i < stages.Count; i++)
            {
                StageData stage = stages[i];
                bool changed = false;
                for (int k = 0; k < stage.waves.Count; k++)
                {
                    GameObject want = weak[(i * 3 + k) % weak.Length];
                    foreach (EnemySpawnEntry e in stage.waves[k].enemyEntries)
                        if (System.Array.IndexOf(weak, e.enemyPrefab) >= 0 && e.enemyPrefab != want)
                        {
                            e.enemyPrefab = want;
                            changed = true;
                        }
                }
                if (!changed) continue;
                stage.enemies.Clear();
                Chapter0SetupMenu.FillEnemyList(stage);
                EditorUtility.SetDirty(stage);
            }
        }

        // 作ってあった Wave の【仮】の漁師（⑤⑥の牧夫）・狩人（⑦の見回り兵・弓）を、本物に差し替える
        //   （①の見回り兵・弓は本物の見回り兵なので、そのまま）
        for (int i = 0; i < stages.Count; i++)
        {
            StageData stage = stages[i];
            bool changed = false;
            foreach (WaveData wave in stage.waves)
            {
                if ((i == 4 || i == 5) && fisher != herder) changed |= Swap(wave, herder, fisher, "【仮：漁師】");
                if (i == 6 && hunter != bow) changed |= Swap(wave, bow, hunter, "【仮：狩人】");
            }
            if (!changed) continue;
            stage.enemies.Clear();
            Chapter0SetupMenu.FillEnemyList(stage);
            EditorUtility.SetDirty(stage);
        }

        // ★ 2026-11-10 後から足した敵（羊飼い・見張り番）。Prefab があれば同じ Wave に入れる
        Chapter1NewEnemiesMenu.AddToWaves(stages);

        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        Selection.activeObject = continent;
        Debug.Log($"1章の12ステージを作成しました（ステージ：{StageFolder}/C1_Stage01〜12_Data、地面：{GroundData}/Ground_C1_*・Objects_C1_*）");
    }

    // ━━━ 地面 ━━━
    static List<Sprite> Sprites(string folder, string prefix = null)
    {
        List<Sprite> list = GroundSetupMenu.LoadSprites(folder);
        if (prefix != null) list.RemoveAll(s => !s.name.StartsWith(prefix));
        if (list.Count == 0) Debug.LogWarning($"素材が見つかりません：{folder}{(prefix != null ? "（" + prefix + "）" : "")}");
        return list;
    }

    // 2つのフォルダの素材を混ぜる
    static List<Sprite> Mix(string folderA, string folderB)
    {
        List<Sprite> list = Sprites(folderA);
        list.AddRange(Sprites(folderB));
        return list;
    }

    static GroundLayerSet Layers(string name, int seed, List<Sprite> l1, List<Sprite> l2, List<Sprite> l3, List<Sprite> l4)
    {
        string path = $"{GroundData}/Ground_C1_{name}.asset";
        bool isNew = AssetDatabase.LoadAssetAtPath<GroundLayerSet>(path) == null;
        GroundLayerSet set = GroundSetupMenu.CreateLayerSet(new[] { l1, l2, l3, l4 }, path);
        if (isNew)
        {
            set.seed = seed;
            EditorUtility.SetDirty(set);
        }
        return set;
    }

    static GroundObjectSet Objects(string name, int seed, float density, string[] roots, params string[] kinds)
    {
        string path = $"{GroundData}/Objects_C1_{name}.asset";
        bool isNew = AssetDatabase.LoadAssetAtPath<GroundObjectSet>(path) == null;
        HashSet<string> only = new HashSet<string>(kinds);
        GroundObjectSet set = GroundSetupMenu.CreateObjectSet(roots, path, only);
        if (isNew) set.seed = seed;
        set.density = density;
        // 一覧から外した種類は、セットからも消す（CreateObjectSet は、無くなった種類を残すため）
        set.entries.RemoveAll(e => !only.Contains(e.name));
        EditorUtility.SetDirty(set);
        return set;
    }

    // 種類ごとの出やすさ・画面の中央から離す距離・置く場所（森の濃さがこの値より上）を、毎回この値にする
    static void Tune(GroundObjectSet set, string kind, float weight, float minDistanceFromCenter, float noiseMin)
    {
        GroundObjectEntry entry = set.entries.Find(e => e.name == kind);
        if (entry == null) return;
        entry.weight = weight;
        entry.minDistanceFromCenter = minDistanceFromCenter;
        entry.noiseMin = noiseMin;
        entry.noiseMax = 1f;
        EditorUtility.SetDirty(set);
    }

    // ━━━ ステージ ━━━
    static StageData Stage(int number, string name, string description, GroundLayerSet ground, GroundObjectSet objects,
                           Vector2 mapPosition, System.Action<StageData> fillWaves, System.Action<StageData> setPieces = null)
    {
        string path = $"{StageFolder}/C1_Stage{number:00}_Data.asset";
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        bool isNew = stage == null;
        if (isNew)
        {
            stage = ScriptableObject.CreateInstance<StageData>();
            stage.stageName = name;
            stage.description = description;
            stage.isUnlocked = number == 1;
            stage.sceneName = "main";
            stage.mapPosition = mapPosition;
            stage.goldReward = 200;
            stage.deathCoinReward = 5;

            // 【仮】ステージの絵とBGMは、1章の1ステージ目の物を借りる
            StageData old = AssetDatabase.LoadAssetAtPath<StageData>(OldStage1Path);
            if (old != null)
            {
                stage.stageImage = old.stageImage;
                stage.battleBGM = old.battleBGM;
            }
        }

        // ★ ステージの絵（2026-10-23、生成AI。Assets/Resources/UI/Stages）
        string[] icons = { "beach", "wild_forest", "beast_trail", "village_gate", "farm", "plaza",
                           "village_center", "chief_house", "forest_road", "deep_forest", "forest_depths", "beast_lair" };
        if (number >= 1 && number <= icons.Length)
        {
            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/UI/Stages/{icons[number - 1]}.png");
            if (icon != null) stage.stageImage = icon;
        }

        stage.groundLayerSet = ground;
        stage.groundObjectSet = objects;

        stage.setPieces.Clear();
        setPieces?.Invoke(stage);

        if (stage.waves.Count == 0)
        {
            stage.enemies.Clear();
            fillWaves(stage);
            Chapter0SetupMenu.FillEnemyList(stage);
        }

        if (isNew) AssetDatabase.CreateAsset(stage, path);
        EditorUtility.SetDirty(stage);
        return stage;
    }

    static WaveData Wave(StageData stage, string name, float interval, float scroll, params (GameObject, int)[] entries)
    {
        WaveData w = Chapter0SetupMenu.NewWave(name, interval, scroll, false, entries);
        stage.waves.Add(w);
        return w;
    }

    // 増援（2026-11-02）：ボスの Wave の間、弱い敵が出続ける
    static void Reinforce(WaveData wave, float interval, int max, float delay, params GameObject[] enemies)
    {
        wave.reinforcements = new List<GameObject>();
        foreach (GameObject g in enemies) if (g != null) wave.reinforcements.Add(g);
        wave.reinforceInterval = interval; wave.reinforceMax = max; wave.reinforceDelay = delay;
    }

    // 決まった配置：位置はプレイヤーの開始位置から（ユニット。画面の横幅は約5.6、yが正＝前方）
    static void Piece(StageData stage, string path, float x, float y, bool flip = false)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning($"配置する画像が見つかりません：{path}");
            return;
        }
        stage.setPieces.Add(new StageSetPiece { sprite = sprite, position = new Vector2(x, y), flipX = flip });
    }

    static bool Swap(WaveData wave, GameObject from, GameObject to, string tag)
    {
        bool hasTag = !string.IsNullOrEmpty(tag) && wave.waveName.Contains(tag);
        bool changed = hasTag;
        foreach (EnemySpawnEntry e in wave.enemyEntries)
            if (e.enemyPrefab == from) { e.enemyPrefab = to; changed = true; }
        if (hasTag) wave.waveName = wave.waveName.Replace(tag, "");   // 空の印で Replace すると例外になる
        return changed;
    }

    static GameObject EnemyOrNull(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");

    static GameObject Enemy(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");
        if (prefab == null) Debug.LogWarning($"敵が見つかりません：{EnemyFolder}/{name}.prefab");
        return prefab;
    }
}
