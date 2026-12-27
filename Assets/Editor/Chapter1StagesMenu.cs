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
//   ・Wave は、まだ1つも無いステージにだけ作る（調整した Wave は消さない）。
//     「Tools/ストーリー/1章の Wave を作り直す（敵の出方・数の見直し）」は 12 ステージの Wave と敵の倍率を、ここに書いた物で上書きする
//
// ★ 2026-11-14 敵の出方と数を見直した（1章のスキルを作り直して、かなり易しくなったため。docs/CHAPTER1_ASSETS.md「12ステージの構成」）
//   ・同じ種類が固まって出ないよう、Wave の敵は種類を回しながら順に出す（Mix。名もなき民だけ 3 体の組）
//   ・その場所にいておかしくない敵だけを混ぜる：村の中に猪・狐・狼・熊は出さない（鴉は畑・薪の山に来る）。森には狩人・木こり
//   ・手に入りにくかった物を持つ敵を増やす：羊飼い（投石紐）5・6・9、見張り番（投石器）4・7・9、聖職者（祈りの灯）7・8
//   ・数は 1 ステージ 15〜27 体（前は 11〜21）。攻撃の倍率を +0.1。HP の倍率はそのまま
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

    // ★ 2026-11-14 Wave（敵の出方・数）と敵の倍率を、このファイルの物で作り直す
    [MenuItem("Tools/ストーリー/1章の Wave を作り直す（敵の出方・数の見直し）")]
    static void RebuildWaves()
    {
        rebuildWaves = true;
        try { Build(); }
        finally { rebuildWaves = false; }
        Debug.Log("1章の 12 ステージの Wave を作り直しました（敵の出方・数・攻撃の倍率。docs/CHAPTER1_ASSETS.md「12ステージの構成」）");
    }
    static bool rebuildWaves;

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
        // ★ 2026-12-08（2）一面の耕した土に、真ん中の道（決まった配置）と、所々に生えた野菜。区切った区画はやめた
        GroundLayerSet gFarm = Layers("Farm", 1104,
            Sprites($"{A}/ground_farm/L1_base", "farm_soil"), Sprites($"{A}/ground_road/L2_moss", "road_grass"),
            Sprites($"{A}/ground_farm/L3_undergrowth", "farm_veg"), Stones($"{A}/ground_farm/L4_decor"));
        FarmLayers(gFarm);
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

        // ★ 2026-12-08 桟橋は板を渡した絵にしたので、決まった配置の 1 つだけ（砂浜の真ん中に散らばると浮く）
        GroundObjectSet oBeach = Objects("Beach", 2101, 0.16f, new[] { beach, seal },
            "beach_boat", "beach_net", "beach_rocks", "driftwood", "barnacle_rock", "fish_skeleton", "coral");
        GroundObjectSet oWild = Objects("Wild", 2102, 0.3f, new[] { objects, wild },
            "tree_giant", "tree_broadleaf", "tree_dead", "log", "fern_bush", "rock_large", "rock_small", "mushroom",
            "flower_grass", "wild_thicket", "wild_burrow", "wild_mossrock");
        GroundObjectSet oGate = Objects("Gate", 2103, 0.18f, new[] { objects, wild, village },
            "tree_broadleaf", "tree_dead", "fern_bush", "rock_small", "flower_grass", "wild_thicket",
            "palisade_straight", "palisade_corner", "watchtower", "brazier", "fence");
        // 畑：井戸・岩は置かない（畑の中にあると浮いて見えた）
        // ★ 2026-12-08 斜めの「囲いのある畑」（field_plot）はやめ、真上から見た畑の区画を決まった配置で並べる（5面）。散らす物は少なく
        GroundObjectSet oFarm = Objects("Farm", 2104, 0.06f, new[] { village, objects },
            "scarecrow", "haystack", "tree_broadleaf");
        // 道の上に置かない（道は x＝±1.2）。木は畑の外れだけ
        Tune(oFarm, "scarecrow", 1.0f, 1.6f, 0f);
        Tune(oFarm, "haystack", 1.0f, 1.8f, 0f);
        Tune(oFarm, "tree_broadleaf", 0.6f, 2.6f, 0f);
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

        // ━━━ 敵 ━━━
        GameObject people = Enemy("名もなき民");
        GameObject spear = Enemy("見回り兵_槍");
        GameObject bow = Enemy("見回り兵_弓");
        GameObject shield = EnemyOrNull("盾兵") ?? spear;                 // 0章の盾兵（板盾）
        GameObject farmer = Enemy("農民");
        GameObject woodcutter = Enemy("木こり");
        // ★ 2026-11-17 占い師は 1 章から外した（docs/SKILL_COUNT_PLAN.md §8。Prefab は残す。5 章へ移すかは後で決める）
        GameObject cleric = Enemy("聖職者");
        GameObject lucia = EnemyOrNull("聖職者_礼拝堂") ?? cleric;   // ★ 2026-11-15 8 面の村長戦だけに出る聖職者（ルチア。別の図鑑の項目。Tools/story/apply_chapter1_texts.py が作る）
        GameObject gatekeeper = Enemy("村の門番");
        GameObject chief = Enemy("村長");
        GameObject beastmaster = Enemy("魔族の動物使い");
        GameObject fisher = EnemyOrNull("漁師") ?? farmer;
        GameObject hunter = EnemyOrNull("狩人") ?? bow;
        GameObject girl = EnemyOrNull(EnemyPartsMenu.SickleGirl) ?? people;   // 草刈りの娘
        GameObject shepherd = EnemyOrNull("羊飼い") ?? farmer;             // 投石紐（2026-11-10）
        GameObject watchman = EnemyOrNull("見張り番") ?? spear;            // 投石器（2026-11-10）
        // 動物（2026-10-21〜。無ければ名もなき民・熊で代わり）
        GameObject fox = EnemyOrNull("狐") ?? people, boar = EnemyOrNull("猪") ?? people,
                   crow = EnemyOrNull("鴉") ?? people, hare = EnemyOrNull("野うさぎ") ?? people;
        GameObject bear = EnemyOrNull("熊") ?? people, wolf = EnemyOrNull("狼") ?? bear;

        // ━━━ ステージ ━━━
        //   数の目安：1 ステージ 15〜27 体。中ボス・ボスの Wave は少なめにして増援で埋める
        //   倍率（HP・攻撃）：MASTER_PLAN「敵の強さの伸び方」。2026-11-14 攻撃を +0.1
        List<StageData> stages = new List<StageData>
        {
            Stage(1, "砂浜", "打ち上げられた砂浜。見回りの兵がうろついている。", gBeach, oBeach, new Vector2(0.177f, 0.215f), 1.4f, 1.3f, st =>
            {
                Plan(st, "波打ち際", 3.9f, 0.45f, "民3 漁1 +民2");
                Plan(st, "見回り", 3.2f, 0.45f, "民3 槍2| 弓1");
                Plan(st, "弓の見回り", 3.8f, 0.5f, "槍1 +弓1 民3 漁1 +民2");
            }, st =>
            {
                Piece(st, $"{beach}/beach_boat_00.png", 2.9f, 1.2f);
                Piece(st, $"{beach}/beach_pier_00.png", -1.95f, 2.6f, false, 1f, true);   // ★ 2026-12-08 板を渡した桟橋 1 つ（前は杭の絵を 2 つ）
                Piece(st, $"{beach}/beach_net_00.png", -2.6f, -1.6f, true);
            }),
            Stage(2, "荒れた森", "人の手が入っていない森。獣の気配がする。", gWild, oWild, new Vector2(0.325f, 0.324f), 1.6f, 1.38f, st =>
            {
                Plan(st, "下草の中", 4.2f, 0.45f, "兎3 狐1 兎3 +狐1");
                Plan(st, "獣道", 3.4f, 0.5f, "猪1 鴉2 +狐1 鴉2 +猪1 狐1");
                Plan(st, "巣穴", 3.9f, 0.5f, "兎3 +兎1 猪1 +鴉2 狩1 猪1 +鴉2");
            }),
            Stage(3, "けもの道", "獣が踏み固めた細い道。", gWild, oWild, new Vector2(0.431f, 0.382f), 1.85f, 1.46f, st =>
            {
                Plan(st, "いばら", 4.5f, 0.45f, "鴉3 +狐1 兎3 +兎1 鴉3 +狐1");
                Plan(st, "倒木", 2.6f, 0.5f, "木1 狐1 猪1 狐1 +猪1 猪1");
                Plan(st, "群れ", 4.2f, 0.5f, "兎3 +兎1 狼1 +鴉2 狩1 +猪1 猪1 +鴉2");
            }),
            Stage(4, "村の大門", "森を抜けると、丸太の柵と大きな門。門番が守っている。", gGate, oGate, new Vector2(0.478f, 0.44f), 2.1f, 1.55f, st =>
            {
                Plan(st, "森の外れ", 4.5f, 0.45f, "猪1 +狐1 鴉4 猪1 +狐1");
                Plan(st, "柵の前", 2.3f, 0.45f, "民3 槍3| 盾1f 弓1b 見1b 見1");
                WaveData boss = Wave(st, "門番", 2f, 0.4f, (gatekeeper, 1), (spear, 1), (shield, 1), (watchman, 1));
                Reinforce(boss, 9f, 2, 8f, people, spear);
            }, st =>
            {
                // 少し進むと、正面に大門。左右は丸太の柵と見張り台
                Piece(st, $"{village}/gate_00.png", 0f, 9f);
                // ★ 2026-12-08 柵・見張り台を画面の中へ（前は x＝±4.6・−3.7 で画面の外。docs/CHAPTER1_ART_FIX.md）
                Piece(st, $"{village}/palisade_straight_00.png", -3.2f, 9.1f);
                Piece(st, $"{village}/palisade_straight_00.png", 3.2f, 9.1f, true);
                Piece(st, $"{village}/watchtower_00.png", -2.5f, 10.6f);
                Piece(st, $"{village}/brazier_00.png", -1.9f, 8.2f);
                Piece(st, $"{village}/brazier_00.png", 1.9f, 8.2f, true);
            }),
            Stage(5, "村の畑", "門の内側に広がる畑。", gFarm, oFarm, new Vector2(0.482f, 0.553f), 2.4f, 1.65f, st =>
            {
                Plan(st, "畝の間", 3.3f, 0.45f, "民3 農3| 鴉4");
                Plan(st, "あぜ道", 3.8f, 0.5f, "娘2 羊1 +民3 農1");
                Plan(st, "干し草", 3.9f, 0.5f, "農3| +羊1 娘1 羊1 +民3 娘1");
            }, st =>
            {
                // ★ 2026-12-08（2）畑の真ん中を通る道（縦につながる絵を 4 ずつ並べる）。区切った区画はやめた
                for (int i = 0; i < 16; i++)
                    Piece(st, $"{A}/ground_farm/path/farm_path_00.png", 0f, -8f + i * 4f, false, 1f, true);
                Piece(st, $"{village}/scarecrow_00.png", 1.8f, 2.3f);
                Piece(st, $"{village}/haystack_00.png", -2.6f, 5.4f);
                Piece(st, $"{village}/scarecrow_00.png", -1.9f, 9.6f, true);
            }),
            Stage(6, "市の立つ広場", "屋台が並ぶ、村の広場。", gVillage, oPlaza, new Vector2(0.47f, 0.627f), 2.75f, 1.75f, st =>
            {
                Plan(st, "屋台", 3.2f, 0.45f, "民3 農3| 民4");
                Plan(st, "井戸端", 3.4f, 0.5f, "盾2f 槍3| 民3 娘1");
                Plan(st, "人だかり", 4.2f, 0.5f, "民4 +娘1 羊1 民4 +娘1");
            }, st =>
            {
                // ★ 2026-12-08 道の両側に家、真ん中寄りに屋台（前は無作為で、家がほとんど写らなかった）
                Piece(st, $"{village}/house_cottage_00.png", -2.9f, 2.5f, false, 0.85f);
                Piece(st, $"{village}/market_stall_00.png", 1.5f, 4.0f, true);
                Piece(st, $"{village}/house_thatched_00.png", 2.9f, 6.5f, true, 0.8f);
                Piece(st, $"{village}/market_stall_00.png", -1.4f, 8.0f);
                Piece(st, $"{village}/barrels_group_00.png", -2.4f, 9.5f);
                Piece(st, $"{village}/house_cottage_00.png", 2.9f, 11.0f, true, 0.85f);
            }),
            Stage(7, "村の中心", "大きな家が並ぶ、村の中心。", gVillage, oCenter, new Vector2(0.502f, 0.754f), 3.1f, 1.85f, st =>
            {
                Plan(st, "薪の山", 4.5f, 0.45f, "民3 木2 鴉4");
                Plan(st, "物干し", 3.3f, 0.5f, "民3 盾1f 見1b 弓1b");
                Plan(st, "家並み", 2.5f, 0.5f, "民3 槍3| 聖1 木1 弓1");
            }, st =>
            {
                // ★ 2026-12-08 大きな家が道の両側に並ぶ
                Piece(st, $"{village}/house_shingle_00.png", -2.9f, 2.5f, false, 0.8f);
                Piece(st, $"{village}/house_tall_00.png", 2.8f, 4.5f, true, 0.85f);
                Piece(st, $"{village}/woodpile_00.png", -2.3f, 6.0f);
                Piece(st, $"{village}/house_cottage_00.png", -2.9f, 8.5f, false, 0.85f);
                Piece(st, $"{village}/clothesline_00.png", 2.2f, 8.0f, true);
                Piece(st, $"{village}/house_shingle_00.png", 2.9f, 10.5f, true, 0.8f);
            }),
            Stage(8, "村長の家の前", "教会と村長の家。村長と聖職者が待っている。", gVillage, oCenter, new Vector2(0.459f, 0.863f), 3.5f, 1.95f, st =>
            {
                Plan(st, "教会の前", 3.2f, 0.45f, "民3 盾1f 聖1b 民4");
                Plan(st, "村の衆", 3.7f, 0.5f, "農3| +弓1 民3 木1");
                // ★ 2026-12-08 取り巻きを減らした（民 2・盾兵 1 → 民 1、増援 2 → 1）。かわりに村長を強く（間合いを取り、重い一撃）
                WaveData boss = Wave(st, "村長と聖職者", 2f, 0.4f, (chief, 1), (lucia, 1), (people, 1));
                Reinforce(boss, 9f, 1, 8f, people, farmer, spear);
            }, st =>
            {
                // ★ 2026-12-08 教会・村長の家を画面の中へ（前は x＝−4.0・4.5 で写らなかった）。少し小さくして、半分ずつ見える
                Piece(st, $"{village}/church_00.png", -2.6f, 4.0f, false, 0.8f);
                Piece(st, $"{village}/chief_house_00.png", 2.7f, 8.0f, false, 0.8f);
                Piece(st, $"{village}/well2_00.png", 1.6f, 2.2f);
            }),
            Stage(9, "森へ続く道", "村の裏から、深い森へ続く土の道。", gRoad, oRoad, new Vector2(0.729f, 0.683f), 3.9f, 2.05f, st =>
            {
                Plan(st, "村の外れ", 2.5f, 0.45f, "盾1f 見1b 民3 羊1 +見1");
                Plan(st, "荷車", 4.5f, 0.5f, "農3| +木1 民3 鴉4");
                Plan(st, "道ばた", 2.6f, 0.5f, "民3 農1 弓1 +狐1 狐1");
            }, st =>
            {
                Piece(st, $"{road}/road_signpost_00.png", 1.7f, 2.0f);
            }),
            Stage(10, "深い森", "日の光が届かない森。大きな獣が棲む。", gDeep, oDeep, new Vector2(0.8f, 0.544f), 4.3f, 2.15f, st =>
            {
                Plan(st, "苔の道", 4.5f, 0.45f, "鴉2 +狐1 猪2 鴉2 +狐1 狼1");
                Plan(st, "大きな根", 3.4f, 0.5f, "兎2 狩1 兎2 狼3");
                Plan(st, "獣の骨", 4.5f, 0.5f, "熊1 +鴉2 猪2 +狼1 熊1 +鴉2");
            }),
            Stage(11, "森の奥深く", "獣の声が近い。", gDeep, oDeep, new Vector2(0.75f, 0.341f), 4.7f, 2.25f, st =>
            {
                Plan(st, "毒キノコ", 4.5f, 0.45f, "鴉3 +狐1 狼2 鴉3 +狐1 狼1");
                Plan(st, "爪痕", 4.5f, 0.5f, "兎3 +兎1 熊1 猪3 狼2");
                Plan(st, "群れ", 4.5f, 0.5f, "狼3 +鴉2 熊1 熊1 +鴉2");
            }),
            Stage(12, "獣のねぐら", "骨が積み上がった洞窟の前。獣使いが待っている。", gDeep, oLair, new Vector2(0.847f, 0.175f), 5.0f, 2.0f, st =>
            {
                Plan(st, "ねぐらの前", 4.2f, 0.45f, "鴉2 狼2 +猪1 鴉2 狼1 +猪1");
                Plan(st, "骨の山", 4.5f, 0.5f, "狐2 猪2 狼2 +熊1");   // ★ 2026-12-08 戻した（開発者の判断）
                // 熊と狼は獣使いと一緒に最初から出る（EnemySpawner：獣を呼ぶボスの取り巻き）。増援は 2 に戻した
                WaveData boss = Wave(st, "獣使い", 2f, 0.4f, (beastmaster, 1), (bear, 1), (wolf, 1));
                Reinforce(boss, 9f, 2, 8f, boar, crow, wolf);
            }, st =>
            {
                Piece(st, $"{deep}/deep_bone_pile_00.png", -2.6f, 4.5f);
                Piece(st, $"{deep}/deep_claw_rock_00.png", 3.0f, 6.0f, true);
                Piece(st, $"{deep}/deep_cave_00.png", 0.6f, 10.5f);
                Piece(st, $"{deep}/deep_carcass_00.png", -2.4f, 11.0f, true);
            }),
        };

        // ★ 2026-11-10 後から足した敵（羊飼い・見張り番）。Prefab があれば同じ Wave に入れる
        Chapter1NewEnemiesMenu.AddToWaves(stages);

        continent.stages = stages;
        EditorUtility.SetDirty(continent);
        AssetDatabase.SaveAssets();
        Selection.activeObject = continent;
        Debug.Log($"1章の12ステージを作成しました（ステージ：{StageFolder}/C1_Stage01〜12_Data、地面：{GroundData}/Ground_C1_*・Objects_C1_*）");
    }

    // ━━━ 地面 ━━━
    // 畑の飾り：石だけ（斜めの畝の絵は一面の畑の上で浮く）
    static List<Sprite> Stones(string folder)
    {
        List<Sprite> list = Sprites(folder);
        list.RemoveAll(s => s.name == "farm_decor_00" || s.name == "farm_decor_01");
        return list;
    }

    // 畑の層の数値を毎回この値にする：L1 一面の土・L2 道ばたの草・L3 所々の野菜（道の列は空ける）・L4 小石
    static void FarmLayers(GroundLayerSet set)
    {
        if (set.layers.Count < 4) return;
        GroundLayerDef soil = set.layers[0], grass = set.layers[1], veg = set.layers[2], stones = set.layers[3];
        soil.useNoise = false; soil.density = 1f; soil.randomRotate = false; soil.randomFlip = false; soil.skipColumns = false;
        grass.useNoise = true; grass.noiseScale = 0.2f; grass.octaves = 2; grass.noiseMin = 0.6f; grass.noiseMax = 1f;
        grass.density = 0.2f; grass.randomRotate = false; grass.randomFlip = true;
        grass.skipColumns = true; grass.skipColumnMin = -2; grass.skipColumnMax = 1;
        veg.useNoise = true; veg.noiseScale = 0.16f; veg.octaves = 2; veg.noiseMin = 0.42f; veg.noiseMax = 1f;
        veg.density = 0.8f; veg.randomRotate = false; veg.randomFlip = true;
        veg.skipColumns = true; veg.skipColumnMin = -1; veg.skipColumnMax = 0;
        stones.useNoise = false; stones.density = 0.04f; stones.randomRotate = false; stones.randomFlip = true; stones.skipColumns = false;
        EditorUtility.SetDirty(set);
    }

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
                           Vector2 mapPosition, float hpScale, float powerScale,
                           System.Action<StageData> fillWaves, System.Action<StageData> setPieces = null)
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

        // 敵の倍率は、新しく作る時と「Wave を作り直す」時だけ入れる（Inspector で調整した値を、ステージの作成で戻さない）
        if (isNew || rebuildWaves) { stage.enemyHpScale = hpScale; stage.enemyPowerScale = powerScale; }

        if (stage.waves.Count == 0 || rebuildWaves)
        {
            stage.waves.Clear();
            stage.enemies.Clear();
            fillWaves(stage);
            Chapter0SetupMenu.FillEnemyList(stage);
        }

        if (isNew) AssetDatabase.CreateAsset(stage, path);
        EditorUtility.SetDirty(stage);
        return stage;
    }

    // ★ 2026-12-27 面ごとの組み合わせ（docs/CHAPTER1_REWORK.md §38）：書いた順のまま出す。
    //   「民3」＝名もなき民 3 体、頭の + ＝前の敵と一緒に出る、後ろの | ＝1 本の列（農民は横一列）、f・m・b ＝隊の前・中・後ろ
    static readonly Dictionary<char, string> PlanNames = new Dictionary<char, string>
    {
        ['民'] = "名もなき民", ['槍'] = "見回り兵_槍", ['弓'] = "見回り兵_弓", ['盾'] = "盾兵", ['見'] = "見張り番", ['羊'] = "羊飼い", ['娘'] = "草刈りの娘", ['農'] = "農民",
        ['木'] = "木こり", ['聖'] = "聖職者", ['兎'] = "野うさぎ", ['狐'] = "狐", ['猪'] = "猪", ['鴉'] = "鴉", ['狼'] = "狼", ['熊'] = "熊", ['狩'] = "狩人", ['漁'] = "漁師",
    };
    static WaveData Plan(StageData stage, string name, float interval, float scroll, string plan)
    {
        WaveData w = Chapter0SetupMenu.NewWave(name, interval, scroll, false);
        w.inOrder = true;
        foreach (string part in plan.Split(' '))
        {
            bool with = part[0] == '+';
            string t = with ? part.Substring(1) : part;
            GameObject prefab = PlanNames.TryGetValue(t[0], out string who) ? EnemyOrNull(who) : null;
            if (prefab == null) { Debug.LogWarning($"敵が見つかりません：{name}「{part}」"); continue; }
            int count = t[1] - '0';
            char mark = t.Length > 2 ? t[2] : ' ';
            float share = "民鴉兎".IndexOf(t[0]) >= 0 ? 0.67f : mark == '|' ? (count == 2 ? 0.6f : 0.67f) : 1f;   // 群れ・列は 1 体ずつを弱く
            w.enemyEntries.Add(new EnemySpawnEntry
            {
                enemyPrefab = prefab, count = count, share = share, column = mark == '|', together = with,
                rank = mark == 'f' ? FormationRank.Front : mark == 'm' ? FormationRank.Middle : mark == 'b' ? FormationRank.Back : FormationRank.None,
            });
        }
        stage.waves.Add(w);
        return w;
    }

    static WaveData Wave(StageData stage, string name, float interval, float scroll, params (GameObject, int)[] entries)
    {
        WaveData w = Chapter0SetupMenu.NewWave(name, interval, scroll, false, Mix(entries));
        EnemyTypeWaves.Apply(w);   // ★ 2026-12-15 群れ・盾の列＋後衛
        stage.waves.Add(w);
        return w;
    }

    // ★ 2026-11-14 敵は書いた順に出る（A×3, B×2 → A,A,A,B,B）ので、同じ種類が固まらないよう種類を回しながら並べ直す
    //   武器もスキルも持たない敵（名もなき民）は 3 体の組で出る（EnemySpawner の PackSize）ので 3 体ずつ、ほかは 1 体ずつ取る。
    //   先頭の敵（ボス）は先頭のまま。StageData の一覧（FillEnemyList）は名前でまとめるので、同じ敵が何度出てきてもよい
    internal static (GameObject, int)[] Mix(params (GameObject prefab, int count)[] entries)
    {
        List<(GameObject, int)> result = new List<(GameObject, int)>();
        int[] left = new int[entries.Length];
        for (int i = 0; i < entries.Length; i++) left[i] = entries[i].count;
        bool any = true;
        while (any)
        {
            any = false;
            for (int i = 0; i < entries.Length; i++)
            {
                if (left[i] <= 0 || entries[i].prefab == null) continue;
                int take = Mathf.Min(left[i], Unarmed(entries[i].prefab) ? 3 : 1);
                result.Add((entries[i].prefab, take));
                left[i] -= take;
                any = true;
            }
        }
        return result.ToArray();
    }

    static bool Unarmed(GameObject prefab) =>
        prefab.GetComponentInChildren<EnemyWeapon>(true) == null
        && prefab.GetComponentInChildren<EnemyMeleeWeapon>(true) == null
        && prefab.GetComponent<EnemySkillController>() == null;

    // 増援（2026-11-02）：ボスの Wave の間、弱い敵が出続ける
    static void Reinforce(WaveData wave, float interval, int max, float delay, params GameObject[] enemies)
    {
        wave.reinforcements = new List<GameObject>();
        foreach (GameObject g in enemies) if (g != null) wave.reinforcements.Add(g);
        wave.reinforceInterval = interval; wave.reinforceMax = max; wave.reinforceDelay = delay;
    }

    // 決まった配置：位置はプレイヤーの開始位置から（ユニット。画面の横幅は約5.6、yが正＝前方）
    // floor：地面に描く（畑の区画・桟橋など平らな物。キャラより常に下）
    static void Piece(StageData stage, string path, float x, float y, bool flip = false, float scale = 1f, bool floor = false)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning($"配置する画像が見つかりません：{path}");
            return;
        }
        stage.setPieces.Add(new StageSetPiece { sprite = sprite, position = new Vector2(x, y), flipX = flip, scale = scale, onFloor = floor });
    }

    static GameObject EnemyOrNull(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");

    static GameObject Enemy(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{name}.prefab");
        if (prefab == null) Debug.LogWarning($"敵が見つかりません：{EnemyFolder}/{name}.prefab");
        return prefab;
    }
}
