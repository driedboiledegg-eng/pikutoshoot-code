# ステージの背景・生成物・生成割合の一覧（今のゲーム）

`python3 Tools/list_stage_scenery.py` で作り直す。手で直さない。値の正本は各章の Setup メニュー（`ChapterNSetupMenu.cs` の `Objects`・`Tune`、1 章は `Chapter1StagesMenu.cs`）。
おおよその見た目は `ArtSource/work/scenery/ch<章>.png`（地面を並べ、地上物を同じ決まりで散らした目安。森の濃さのノイズは省いている）。

- **置く確率**：画面をマス（cell）に分け、1 マスに地上物を置く確率（density）。
- **割合**：置く時にどの種類になるか（重み ÷ 重みの合計）。**画面の目安**＝置く確率 × 割合（1 マスあたり）。
- **中央から**：画面の中央からこの距離（ユニット）より内には置かない（敵とプレイヤーを隠さない）。

## 1 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 砂浜 | Ground_C1_Beach | Objects_C1_Beach | 16% | beach_boat_00・beach_pier_00・beach_net_00 |
| 2 | 荒れた森 | Ground_C1_Wild | Objects_C1_Wild | 30% | — |
| 3 | けもの道 | Ground_C1_Wild | Objects_C1_Wild | 30% | — |
| 4 | 村の大門 | Ground_C1_Gate | Objects_C1_Gate | 18% | gate_00・palisade_straight_00・palisade_straight_00・watchtower_00・brazier_00・brazier_00 |
| 5 | 村の畑 | Ground_C1_Farm | Objects_C1_Farm | 6% | farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・farm_path_00・scarecrow_00・haystack_00・scarecrow_00 |
| 6 | 市の立つ広場 | Ground_C1_Village | Objects_C1_Plaza | 20% | house_cottage_00・market_stall_00・house_thatched_00・market_stall_00・barrels_group_00・house_cottage_00 |
| 7 | 村の中心 | Ground_C1_Village | Objects_C1_Center | 20% | house_shingle_00・house_tall_00・woodpile_00・house_cottage_00・clothesline_00・house_shingle_00 |
| 8 | 村長の家の前 | Ground_C1_Village | Objects_C1_Center | 20% | church_00・chief_house_00・well2_00 |
| 9 | 森へ続く道 | Ground_C1_Road | Objects_C1_Road | 16% | road_signpost_00 |
| 10 | 深い森 | Ground_C1_Deep | Objects_C1_Deep | 30% | — |
| 11 | 森の奥深く | Ground_C1_Deep | Objects_C1_Deep | 30% | — |
| 12 | 獣のねぐら | Ground_C1_Deep | Objects_C1_Lair | 26% | deep_bone_pile_00・deep_claw_rock_00・deep_cave_00・deep_carcass_00 |

### 地面：Ground_C1_Beach（砂浜）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 5 | ばらばら | 全面 | 2% |

### 地上物：Objects_C1_Beach（砂浜）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| coral | 1 | 1.2 | 21% | 3.3% | 0 | 0.00〜1.00 |
| barnacle_rock | 1 | 1 | 17% | 2.8% | 1 | 0.00〜1.00 |
| driftwood | 1 | 1 | 17% | 2.8% | 1 | 0.00〜1.00 |
| beach_rocks | 1 | 0.8 | 14% | 2.2% | 2.5 | 0.00〜1.00 |
| fish_skeleton | 1 | 0.8 | 14% | 2.2% | 0.5 | 0.00〜1.00 |
| beach_net | 1 | 0.6 | 10% | 1.7% | 2.5 | 0.00〜1.00 |
| beach_boat | 1 | 0.4 | 7% | 1.1% | 3.5 | 0.00〜1.00 |

### 地面：Ground_C1_Wild（荒れた森・けもの道）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 43 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 21 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 19 | ばらばら | 全面 | 2% |

### 地上物：Objects_C1_Wild（荒れた森・けもの道）　置く確率 30%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| tree_broadleaf | 1 | 3 | 19% | 5.8% | 1.4 | 0.25〜1.00 |
| tree_giant | 1 | 2.5 | 16% | 4.9% | 2 | 0.30〜1.00 |
| fern_bush | 1 | 1.5 | 10% | 2.9% | 0.8 | 0.00〜1.00 |
| flower_grass | 1 | 1.2 | 8% | 2.3% | 0 | 0.00〜1.00 |
| mushroom | 1 | 1.2 | 8% | 2.3% | 0 | 0.00〜1.00 |
| rock_small | 1 | 1.2 | 8% | 2.3% | 0 | 0.00〜1.00 |
| wild_thicket | 1 | 1.2 | 8% | 2.3% | 1.5 | 0.40〜1.00 |
| tree_dead | 1 | 1 | 6% | 1.9% | 1.4 | 0.00〜1.00 |
| rock_large | 1 | 0.8 | 5% | 1.6% | 1 | 0.00〜1.00 |
| wild_mossrock | 1 | 0.8 | 5% | 1.6% | 1.5 | 0.00〜1.00 |
| log | 1 | 0.6 | 4% | 1.2% | 1.2 | 0.00〜1.00 |
| wild_burrow | 1 | 0.4 | 3% | 0.8% | 2.5 | 0.00〜1.00 |

### 地面：Ground_C1_Gate（村の大門）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C1_Gate（村の大門）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| tree_broadleaf | 1 | 2 | 18% | 3.2% | 1.4 | 0.00〜1.00 |
| fern_bush | 1 | 1.5 | 13% | 2.4% | 0.8 | 0.00〜1.00 |
| flower_grass | 1 | 1.2 | 11% | 1.9% | 0 | 0.00〜1.00 |
| rock_small | 1 | 1.2 | 11% | 1.9% | 0 | 0.00〜1.00 |
| wild_thicket | 1 | 1.2 | 11% | 1.9% | 1.5 | 0.40〜1.00 |
| palisade_straight | 1 | 1 | 9% | 1.6% | 3.5 | 0.00〜1.00 |
| tree_dead | 1 | 1 | 9% | 1.6% | 1.4 | 0.00〜1.00 |
| fence | 1 | 0.8 | 7% | 1.3% | 2 | 0.00〜1.00 |
| brazier | 1 | 0.6 | 5% | 1.0% | 1.5 | 0.00〜1.00 |
| palisade_corner | 1 | 0.4 | 4% | 0.6% | 3.5 | 0.00〜1.00 |
| watchtower | 1 | 0.4 | 4% | 0.6% | 3 | 0.00〜1.00 |

### 地面：Ground_C1_Farm（村の畑）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.60〜1.00 | 20% |
| L3_undergrowth | 12 | ばらばら | 0.42〜1.00 | 80% |
| L4_decor | 4 | ばらばら | 全面 | 4% |

### 地上物：Objects_C1_Farm（村の畑）　置く確率 6%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| haystack | 1 | 1 | 38% | 2.3% | 1.8 | 0.00〜1.00 |
| scarecrow | 1 | 1 | 38% | 2.3% | 1.6 | 0.00〜1.00 |
| tree_broadleaf | 1 | 0.6 | 23% | 1.4% | 2.6 | 0.00〜1.00 |

### 地面：Ground_C1_Village（市の立つ広場・村の中心・村長の家の前）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C1_Plaza（市の立つ広場）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| barrel | 1 | 1 | 17% | 3.3% | 0.8 | 0.00〜1.00 |
| crate | 1 | 1 | 17% | 3.3% | 0.8 | 0.00〜1.00 |
| barrels_group | 1 | 0.8 | 13% | 2.7% | 1.6 | 0.00〜1.00 |
| house_cottage | 1 | 0.8 | 13% | 2.7% | 3.5 | 0.00〜1.00 |
| market_stall | 1 | 0.8 | 13% | 2.7% | 3.3 | 0.00〜1.00 |
| house_thatched | 1 | 0.6 | 10% | 2.0% | 4 | 0.00〜1.00 |
| cart | 1 | 0.4 | 7% | 1.3% | 3.3 | 0.00〜1.00 |
| campfire | 1 | 0.3 | 5% | 1.0% | 1.5 | 0.00〜1.00 |
| well | 1 | 0.3 | 5% | 1.0% | 2.2 | 0.00〜1.00 |

### 地上物：Objects_C1_Center（村の中心・村長の家の前）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| barrel | 1 | 1 | 16% | 3.1% | 0.8 | 0.00〜1.00 |
| crate | 1 | 1 | 16% | 3.1% | 0.8 | 0.00〜1.00 |
| barrels_group | 1 | 0.8 | 13% | 2.5% | 1.6 | 0.00〜1.00 |
| house_cottage | 1 | 0.8 | 13% | 2.5% | 3.5 | 0.00〜1.00 |
| house_tall | 1 | 0.8 | 13% | 2.5% | 3.3 | 0.00〜1.00 |
| house_shingle | 1 | 0.6 | 9% | 1.9% | 4.3 | 0.00〜1.00 |
| woodpile | 1 | 0.6 | 9% | 1.9% | 3 | 0.00〜1.00 |
| clothesline | 1 | 0.5 | 8% | 1.6% | 3.5 | 0.00〜1.00 |
| well2 | 1 | 0.3 | 5% | 0.9% | 2.2 | 0.00〜1.00 |

### 地面：Ground_C1_Road（森へ続く道）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 8 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C1_Road（森へ続く道）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| fern_bush | 1 | 1.5 | 16% | 2.6% | 0.8 | 0.00〜1.00 |
| tree_broadleaf | 1 | 1.5 | 16% | 2.6% | 1.6 | 0.45〜1.00 |
| flower_grass | 1 | 1.2 | 13% | 2.1% | 0 | 0.00〜1.00 |
| rock_small | 1 | 1.2 | 13% | 2.1% | 0 | 0.00〜1.00 |
| road_stump | 1 | 1 | 11% | 1.7% | 1.2 | 0.00〜1.00 |
| fence | 1 | 0.8 | 9% | 1.4% | 2 | 0.00〜1.00 |
| log | 1 | 0.6 | 7% | 1.0% | 1.2 | 0.00〜1.00 |
| tree_dead | 1 | 0.6 | 7% | 1.0% | 1.6 | 0.00〜0.55 |
| cart | 1 | 0.4 | 4% | 0.7% | 3.3 | 0.00〜1.00 |
| road_signpost | 1 | 0.4 | 4% | 0.7% | 1.5 | 0.00〜1.00 |

### 地面：Ground_C1_Deep（深い森・森の奥深く・獣のねぐら）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C1_Deep（深い森・森の奥深く）　置く確率 30%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| tree_giant | 1 | 2.5 | 23% | 6.9% | 2 | 0.30〜1.00 |
| fern_bush | 1 | 1.5 | 14% | 4.1% | 0.8 | 0.00〜1.00 |
| mushroom | 1 | 1.2 | 11% | 3.3% | 0 | 0.00〜1.00 |
| deep_poison_mushroom | 1 | 1 | 9% | 2.8% | 0.8 | 0.00〜1.00 |
| tree_dead | 1 | 1 | 9% | 2.8% | 1.4 | 0.00〜1.00 |
| rock_large | 1 | 0.8 | 7% | 2.2% | 1 | 0.00〜1.00 |
| wild_mossrock | 1 | 0.8 | 7% | 2.2% | 1.5 | 0.00〜1.00 |
| deep_claw_rock | 1 | 0.6 | 6% | 1.7% | 2 | 0.00〜1.00 |
| log | 1 | 0.6 | 6% | 1.7% | 1.2 | 0.00〜1.00 |
| deep_carcass | 1 | 0.5 | 5% | 1.4% | 1.5 | 0.00〜1.00 |
| deep_roots | 1 | 0.4 | 4% | 1.1% | 4.2 | 0.00〜1.00 |

### 地上物：Objects_C1_Lair（獣のねぐら）　置く確率 26%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| tree_giant | 1 | 2.5 | 25% | 6.5% | 2 | 0.30〜1.00 |
| fern_bush | 1 | 1.5 | 15% | 3.9% | 0.8 | 0.00〜1.00 |
| deep_poison_mushroom | 1 | 1 | 10% | 2.6% | 0.8 | 0.00〜1.00 |
| tree_dead | 1 | 1 | 10% | 2.6% | 1.4 | 0.00〜1.00 |
| rock_large | 1 | 0.8 | 8% | 2.1% | 1 | 0.00〜1.00 |
| wild_mossrock | 1 | 0.8 | 8% | 2.1% | 1.5 | 0.00〜1.00 |
| deep_claw_rock | 1 | 0.6 | 6% | 1.6% | 2 | 0.00〜1.00 |
| deep_bone_pile | 1 | 0.5 | 5% | 1.3% | 2.5 | 0.00〜1.00 |
| deep_carcass | 1 | 0.5 | 5% | 1.3% | 1.5 | 0.00〜1.00 |
| deep_roots | 1 | 0.4 | 4% | 1.0% | 4.2 | 0.00〜1.00 |
| wild_burrow | 1 | 0.4 | 4% | 1.0% | 2.5 | 0.00〜1.00 |

## 2 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 森の外の草原 | Ground_C2_Meadow | Objects_C2_Meadow | 18% | c2_meadow_standing_stone_00 |
| 2 | 花の丘 | Ground_C2_Meadow | Objects_C2_Meadow | 18% | c2_meadow_signpost_00 |
| 3 | 河原 | Ground_C2_River | Objects_C2_River | 16% | — |
| 4 | 浅瀬の渡し | Ground_C2_River | Objects_C2_River | 16% | c2_river_post_00・c2_river_post_00・c2_river_post_00・c2_river_watch_post_00 |
| 5 | 苔の森の入口 | Ground_C2_MossForest | Objects_C2_MossForest | 30% | — |
| 6 | 森の小道 | Ground_C2_MossForest | Objects_C2_MossForest | 30% | — |
| 7 | 樹上の見張り台 | Ground_C2_Treetop | Objects_C2_Treetop | 20% | c2_treetop_lookout_00 |
| 8 | 樹上の里 | Ground_C2_Treetop | Objects_C2_Treetop | 20% | c2_treetop_shrine_00・c2_treetop_treehouse_00・c2_treetop_rope_bridge_00 |
| 9 | 巨木の回廊 | Ground_C2_MossForest | Objects_C2_MossForest | 30% | — |
| 10 | 光る苔の森 | Ground_C2_WorldTree | Objects_C2_GlowMoss | 26% | — |
| 11 | 世界樹の根 | Ground_C2_WorldTree | Objects_C2_WorldTreeRoots | 22% | — |
| 12 | 世界樹 | Ground_C2_WorldTree | Objects_C2_WorldTreeRoots | 22% | c2_worldtree_shrine_00・c2_worldtree_trunk_00・c2_worldtree_golden_flowers_00 |

### 地面：Ground_C2_Meadow（森の外の草原・花の丘）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C2_Meadow（森の外の草原・花の丘）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c2_meadow_tree | 1 | 1.5 | 23% | 4.2% | 1.6 | 0.20〜1.00 |
| c2_meadow_boulder | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c2_meadow_flower_bush | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c2_meadow_rock | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c2_meadow_standing_stone | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c2_meadow_tall_grass | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |

### 地面：Ground_C2_River（河原・浅瀬の渡し）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C2_River（河原・浅瀬の渡し）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c2_meadow_rock | 1 | 1 | 17% | 2.7% | 0 | 0.00〜1.00 |
| c2_meadow_tall_grass | 1 | 1 | 17% | 2.7% | 0 | 0.00〜1.00 |
| c2_river_boat | 1 | 1 | 17% | 2.7% | 0 | 0.00〜1.00 |
| c2_river_driftwood | 1 | 1 | 17% | 2.7% | 0 | 0.00〜1.00 |
| c2_river_reeds | 1 | 1 | 17% | 2.7% | 0 | 0.00〜1.00 |
| c2_river_stone_stack | 1 | 1 | 17% | 2.7% | 0 | 0.00〜1.00 |

### 地面：Ground_C2_MossForest（苔の森の入口・森の小道・巨木の回廊）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C2_MossForest（苔の森の入口・森の小道・巨木の回廊）　置く確率 30%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c2_mossforest_tree | 1 | 3 | 33% | 10.0% | 1.6 | 0.25〜1.00 |
| c2_mossforest_fallen_log | 1 | 1 | 11% | 3.3% | 0 | 0.00〜1.00 |
| c2_mossforest_fern | 1 | 1 | 11% | 3.3% | 0 | 0.00〜1.00 |
| c2_mossforest_giant_mushroom | 1 | 1 | 11% | 3.3% | 0 | 0.00〜1.00 |
| c2_mossforest_glow_flowers | 1 | 1 | 11% | 3.3% | 0 | 0.00〜1.00 |
| c2_mossforest_hollow_stump | 1 | 1 | 11% | 3.3% | 0 | 0.00〜1.00 |
| c2_mossforest_vine_rock | 1 | 1 | 11% | 3.3% | 0 | 0.00〜1.00 |

### 地面：Ground_C2_Treetop（樹上の見張り台・樹上の里）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C2_Treetop（樹上の見張り台・樹上の里）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c2_treetop_treehouse | 1 | 1.2 | 19% | 3.9% | 2.2 | 0.30〜1.00 |
| c2_mossforest_fern | 1 | 1 | 16% | 3.2% | 0 | 0.00〜1.00 |
| c2_mossforest_tree | 1 | 1 | 16% | 3.2% | 0 | 0.00〜1.00 |
| c2_treetop_banner | 1 | 1 | 16% | 3.2% | 0 | 0.00〜1.00 |
| c2_treetop_barrels | 1 | 1 | 16% | 3.2% | 0 | 0.00〜1.00 |
| c2_treetop_lantern | 1 | 1 | 16% | 3.2% | 0 | 0.00〜1.00 |

### 地面：Ground_C2_WorldTree（光る苔の森・世界樹の根・世界樹）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C2_GlowMoss（光る苔の森）　置く確率 26%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c2_mossforest_tree | 1 | 2 | 25% | 6.5% | 1.6 | 0.25〜1.00 |
| c2_mossforest_giant_mushroom | 1 | 1 | 12% | 3.2% | 0 | 0.00〜1.00 |
| c2_mossforest_glow_flowers | 1 | 1 | 12% | 3.2% | 0 | 0.00〜1.00 |
| c2_worldtree_golden_flowers | 1 | 1 | 12% | 3.2% | 0 | 0.00〜1.00 |
| c2_worldtree_moss_rock | 1 | 1 | 12% | 3.2% | 0 | 0.00〜1.00 |
| c2_worldtree_pool | 1 | 1 | 12% | 3.2% | 0 | 0.00〜1.00 |
| c2_worldtree_seed_pod | 1 | 1 | 12% | 3.2% | 0 | 0.00〜1.00 |

### 地上物：Objects_C2_WorldTreeRoots（世界樹の根・世界樹）　置く確率 22%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c2_worldtree_arch_root | 1 | 1.5 | 27% | 6.0% | 2 | 0.20〜1.00 |
| c2_worldtree_golden_flowers | 1 | 1 | 18% | 4.0% | 0 | 0.00〜1.00 |
| c2_worldtree_moss_rock | 1 | 1 | 18% | 4.0% | 0 | 0.00〜1.00 |
| c2_worldtree_pool | 1 | 1 | 18% | 4.0% | 0 | 0.00〜1.00 |
| c2_worldtree_seed_pod | 1 | 1 | 18% | 4.0% | 0 | 0.00〜1.00 |

## 3 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 赤岩の渓谷 | Ground_C3_Canyon | Objects_C3_Canyon | 20% | c3_canyon_waymarker_00 |
| 2 | 谷底の道 | Ground_C3_Canyon | Objects_C3_Canyon | 20% | c3_canyon_rope_post_00 |
| 3 | 鉱山の入口 | Ground_C3_Mine | Objects_C3_Mine | 20% | c3_mine_watch_tower_00 |
| 4 | 第一坑道 | Ground_C3_Mine | Objects_C3_Mine | 20% | — |
| 5 | 水晶の坑 | Ground_C3_Cave | Objects_C3_Cave | 22% | — |
| 6 | 地下水脈 | Ground_C3_Cave | Objects_C3_Cave | 22% | — |
| 7 | 鍛冶の街の門 | Ground_C3_ForgeTown | Objects_C3_ForgeTown | 18% | — |
| 8 | 炉の広場 | Ground_C3_ForgeTown | Objects_C3_ForgeTown | 18% | c3_forgetown_anvil_00 |
| 9 | 溶鉱炉 | Ground_C3_Smelter | Objects_C3_Smelter | 18% | — |
| 10 | 職人通り | Ground_C3_ForgeTown | Objects_C3_ForgeTown | 18% | — |
| 11 | 王の坑道 | Ground_C3_Mine | Objects_C3_RoyalShaft | 18% | — |
| 12 | 山の王座 | Ground_C3_Smelter | Objects_C3_Smelter | 18% | c3_smelter_dwarf_statue_00 |

### 地面：Ground_C3_Canyon（赤岩の渓谷・谷底の道）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C3_Canyon（赤岩の渓谷・谷底の道）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c3_canyon_rock_pillar | 1 | 2 | 29% | 5.7% | 1.8 | 0.20〜1.00 |
| c3_canyon_boulder | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c3_canyon_dead_tree | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c3_canyon_rock | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c3_canyon_thorn_bush | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c3_canyon_waymarker | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |

### 地面：Ground_C3_Mine（鉱山の入口・第一坑道・王の坑道）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C3_Mine（鉱山の入口・第一坑道）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c3_mine_timber_frame | 1 | 1.5 | 23% | 4.6% | 2 | 0.20〜1.00 |
| c3_mine_crates | 1 | 1 | 15% | 3.1% | 0 | 0.00〜1.00 |
| c3_mine_lantern_post | 1 | 1 | 15% | 3.1% | 0 | 0.00〜1.00 |
| c3_mine_ore_cart | 1 | 1 | 15% | 3.1% | 0 | 0.00〜1.00 |
| c3_mine_ore_pile | 1 | 1 | 15% | 3.1% | 0 | 0.00〜1.00 |
| c3_mine_wheelbarrow | 1 | 1 | 15% | 3.1% | 0 | 0.00〜1.00 |

### 地面：Ground_C3_Cave（水晶の坑・地下水脈）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C3_Cave（水晶の坑・地下水脈）　置く確率 22%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c3_cave_crystal_cluster | 1 | 2 | 29% | 6.3% | 1.6 | 0.20〜1.00 |
| c3_cave_crystal_rock | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c3_cave_glow_mushrooms | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c3_cave_pond | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c3_cave_rune_pillar | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c3_cave_stalagmite | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |

### 地面：Ground_C3_ForgeTown（鍛冶の街の門・炉の広場・職人通り）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C3_ForgeTown（鍛冶の街の門・炉の広場・職人通り）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c3_forgetown_workshop | 1 | 1.2 | 17% | 3.0% | 2.4 | 0.30〜1.00 |
| c3_forgetown_ale_barrels | 1 | 1 | 14% | 2.5% | 0 | 0.00〜1.00 |
| c3_forgetown_anvil | 1 | 1 | 14% | 2.5% | 0 | 0.00〜1.00 |
| c3_forgetown_banner | 1 | 1 | 14% | 2.5% | 0 | 0.00〜1.00 |
| c3_forgetown_chimney | 1 | 1 | 14% | 2.5% | 0 | 0.00〜1.00 |
| c3_forgetown_lamp_post | 1 | 1 | 14% | 2.5% | 0 | 0.00〜1.00 |
| c3_forgetown_weapon_rack | 1 | 1 | 14% | 2.5% | 0 | 0.00〜1.00 |

### 地面：Ground_C3_Smelter（溶鉱炉・山の王座）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C3_Smelter（溶鉱炉・山の王座）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c3_smelter_bellows | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c3_smelter_brazier | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c3_smelter_chain_frame | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c3_smelter_crucible | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c3_smelter_ingots | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c3_smelter_slag_pile | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c3_smelter_dwarf_statue | 1 | 0.8 | 12% | 2.1% | 2.4 | 0.30〜1.00 |

### 地上物：Objects_C3_RoyalShaft（王の坑道）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c3_mine_lantern_post | 1 | 1 | 20% | 3.6% | 0 | 0.00〜1.00 |
| c3_mine_ore_pile | 1 | 1 | 20% | 3.6% | 0 | 0.00〜1.00 |
| c3_mine_timber_frame | 1 | 1 | 20% | 3.6% | 0 | 0.00〜1.00 |
| c3_smelter_brazier | 1 | 1 | 20% | 3.6% | 0 | 0.00〜1.00 |
| c3_smelter_dwarf_statue | 1 | 1 | 20% | 3.6% | 0 | 0.00〜1.00 |

## 4 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 吹雪の雪原 | Ground_C4_Snowfield | Objects_C4_Snowfield | 20% | c4_snowfield_fence_00 |
| 2 | 凍った運河 | Ground_C4_Snowfield | Objects_C4_Snowfield | 20% | — |
| 3 | 蒸気の街の門 | Ground_C4_SteamTown | Objects_C4_SteamTown | 18% | c4_steam_town_chimney_00 |
| 4 | 歯車の広場 | Ground_C4_SteamTown | Objects_C4_SteamTown | 18% | c4_steam_town_gear_sign_00 |
| 5 | 工房通り | Ground_C4_SteamTown | Objects_C4_SteamTown | 18% | — |
| 6 | 雪山の鉄道 | Ground_C4_Railway | Objects_C4_Railway | 18% | c4_railway_signal_post_00 |
| 7 | 凍える工場 | Ground_C4_Factory | Objects_C4_Factory | 18% | — |
| 8 | 機関庫 | Ground_C4_Factory | Objects_C4_Factory | 18% | c4_factory_giant_gear_00 |
| 9 | 白熊の峠 | Ground_C4_Snowfield | Objects_C4_Snowfield | 20% | — |
| 10 | 研究所の外壁 | Ground_C4_Laboratory | Objects_C4_Laboratory | 18% | — |
| 11 | 実験棟 | Ground_C4_Laboratory | Objects_C4_Laboratory | 18% | — |
| 12 | 女王の研究塔 | Ground_C4_Laboratory | Objects_C4_Laboratory | 18% | c4_laboratory_tesla_coil_00 |

### 地面：Ground_C4_Snowfield（吹雪の雪原・凍った運河・白熊の峠）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C4_Snowfield（吹雪の雪原・凍った運河・白熊の峠）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c4_snowfield_pine | 1 | 2 | 25% | 5.0% | 1.8 | 0.20〜1.00 |
| c4_snowfield_boulder | 1 | 1 | 12% | 2.5% | 0 | 0.00〜1.00 |
| c4_snowfield_cart | 1 | 1 | 12% | 2.5% | 0 | 0.00〜1.00 |
| c4_snowfield_fence | 1 | 1 | 12% | 2.5% | 0 | 0.00〜1.00 |
| c4_snowfield_lamp_post | 1 | 1 | 12% | 2.5% | 0 | 0.00〜1.00 |
| c4_snowfield_rock | 1 | 1 | 12% | 2.5% | 0 | 0.00〜1.00 |
| c4_snowfield_snow_pile | 1 | 1 | 12% | 2.5% | 0 | 0.00〜1.00 |

### 地面：Ground_C4_SteamTown（蒸気の街の門・歯車の広場・工房通り）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C4_SteamTown（蒸気の街の門・歯車の広場・工房通り）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c4_steam_town_chimney | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_steam_town_crates | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_steam_town_gear_sign | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_steam_town_house | 1 | 1 | 14% | 2.6% | 2.4 | 0.30〜1.00 |
| c4_steam_town_pipe_junction | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_steam_town_pressure_tank | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_steam_town_street_lamp | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |

### 地面：Ground_C4_Railway（雪山の鉄道）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C4_Railway（雪山の鉄道）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c4_railway_coal_pile | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_railway_pine | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_railway_signal_post | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_railway_sleeper_stack | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_railway_snow_rock | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_railway_switch_lever | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_railway_water_tower | 1 | 0.8 | 12% | 2.1% | 2.4 | 0.30〜1.00 |

### 地面：Ground_C4_Factory（凍える工場・機関庫）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C4_Factory（凍える工場・機関庫）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c4_factory_boiler | 1 | 1 | 15% | 2.6% | 2.2 | 0.30〜1.00 |
| c4_factory_conveyor | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_factory_furnace | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_factory_giant_gear | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_factory_iron_plates | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_factory_toolbox_cart | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c4_factory_crane | 1 | 0.8 | 12% | 2.1% | 2.4 | 0.30〜1.00 |

### 地面：Ground_C4_Laboratory（研究所の外壁・実験棟・女王の研究塔）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 5 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C4_Laboratory（研究所の外壁・実験棟・女王の研究塔）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c4_laboratory_broken_capsule | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_laboratory_cable_spool | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_laboratory_crystal_pillar | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_laboratory_glass_tank | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_laboratory_lab_desk | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_laboratory_telescope | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c4_laboratory_tesla_coil | 1 | 1 | 14% | 2.6% | 2.2 | 0.30〜1.00 |

## 5 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 王国の街道 | Ground_C5_Road | Objects_C5_Road | 20% | c5_road_milestone_00 |
| 2 | 国境の関所 | Ground_C5_Road | Objects_C5_Road | 20% | c5_road_watchtower_00 |
| 3 | 宿場町の夜 | Ground_C5_Town | Objects_C5_Town | 18% | c5_town_lantern_post_00 |
| 4 | 冒険者ギルドの闘技場 | Ground_C5_Town | Objects_C5_Town | 18% | — |
| 5 | 王都の外壁 | Ground_C5_Road | Objects_C5_Road | 20% | c5_road_bridge_rail_00 |
| 6 | 魔法学院の門 | Ground_C5_Academy | Objects_C5_Academy | 18% | c5_academy_crystal_fountain_00 |
| 7 | 図書塔 | Ground_C5_Academy | Objects_C5_Academy | 18% | — |
| 8 | 騎士団の練兵場 | Ground_C5_Road | Objects_C5_Road | 20% | — |
| 9 | 城下町の大通り | Ground_C5_Capital | Objects_C5_Capital | 18% | — |
| 10 | 城門 | Ground_C5_Capital | Objects_C5_Capital | 18% | — |
| 11 | 王城の回廊 | Ground_C5_Castle | Objects_C5_Castle | 16% | c5_castle_banner_pillar_00 |
| 12 | 月見の塔 | Ground_C5_Castle | Objects_C5_Castle | 16% | c5_castle_throne_chair_00 |

### 地面：Ground_C5_Road（王国の街道・国境の関所・王都の外壁・騎士団の練兵場）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 32 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 8 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 12 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 12 | ばらばら | 全面 | 2% |

### 地上物：Objects_C5_Road（王国の街道・国境の関所・王都の外壁・騎士団の練兵場）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c5_road_oak_tree | 1 | 2 | 22% | 4.3% | 1.8 | 0.20〜1.00 |
| c5_road_bridge_rail | 1 | 1 | 11% | 2.2% | 0 | 0.00〜1.00 |
| c5_road_broken_cart | 1 | 1 | 11% | 2.2% | 0 | 0.00〜1.00 |
| c5_road_milestone | 1 | 1 | 11% | 2.2% | 0 | 0.00〜1.00 |
| c5_road_signpost | 1 | 1 | 11% | 2.2% | 0 | 0.00〜1.00 |
| c5_road_wheat_stack | 1 | 1 | 11% | 2.2% | 0 | 0.00〜1.00 |
| road_stump | 1 | 1 | 11% | 2.2% | 1.2 | 0.00〜1.00 |
| c5_road_watchtower | 1 | 0.8 | 9% | 1.7% | 2.4 | 0.30〜1.00 |
| road_signpost | 1 | 0.4 | 4% | 0.9% | 1.5 | 0.00〜1.00 |

### 地面：Ground_C5_Town（宿場町の夜・冒険者ギルドの闘技場）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C5_Town（宿場町の夜・冒険者ギルドの闘技場）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c5_town_barrels | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_town_hay_cart | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_town_lantern_post | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_town_quest_board | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_town_tavern_sign | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_town_timber_house | 1 | 1 | 14% | 2.6% | 2.4 | 0.30〜1.00 |
| c5_town_well | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |

### 地面：Ground_C5_Academy（魔法学院の門・図書塔）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C5_Academy（魔法学院の門・図書塔）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c5_academy_bookshelf | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c5_academy_crystal_fountain | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c5_academy_podium | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c5_academy_rune_stone | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c5_academy_scholar_statue | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c5_academy_telescope | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c5_academy_academy_tower | 1 | 0.8 | 12% | 2.1% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C5_Capital（城下町の大通り・城門）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C5_Capital（城下町の大通り・城門）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c5_capital_bench | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_capital_flower_cart | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_capital_guard_post | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_capital_lamp_post | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_capital_market_stall | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_capital_stone_fountain | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c5_capital_townhouse | 1 | 1 | 14% | 2.6% | 2.4 | 0.30〜1.00 |

### 地面：Ground_C5_Castle（王城の回廊・月見の塔）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C5_Castle（王城の回廊・月見の塔）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c5_castle_armor_stand | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c5_castle_banner_pillar | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c5_castle_candelabra | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c5_castle_portrait_frame | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c5_castle_rose_vase | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c5_castle_throne_chair | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c5_castle_portcullis | 1 | 0.6 | 9% | 1.5% | 2.6 | 0.30〜1.00 |

## 6 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 港の桟橋 | Ground_C6_Harbor | Objects_C6_Harbor | 18% | c6_harbor_mooring_post_00 |
| 2 | 魚市場 | Ground_C6_Market | Objects_C6_Market | 20% | — |
| 3 | 倉庫街 | Ground_C6_Market | Objects_C6_Market | 20% | c6_market_warehouse_door_00 |
| 4 | 傭兵の酒場 | Ground_C6_Market | Objects_C6_Market | 20% | — |
| 5 | 運河の街 | Ground_C6_Canal | Objects_C6_Canal | 18% | c6_canal_stone_bridge_00 |
| 6 | 両替商の通り | Ground_C6_Canal | Objects_C6_Canal | 18% | — |
| 7 | 金庫の地下 | Ground_C6_Backstreet | Objects_C6_Backstreet | 18% | c6_backstreet_iron_door_00 |
| 8 | 裁きの広場 | Ground_C6_Backstreet | Objects_C6_Backstreet | 18% | c6_backstreet_gallows_00 |
| 9 | 闇市 | Ground_C6_Backstreet | Objects_C6_Backstreet | 18% | — |
| 10 | 商会の庭 | Ground_C6_Mansion | Objects_C6_Mansion | 16% | c6_mansion_gold_fountain_00 |
| 11 | 宝物庫の回廊 | Ground_C6_Mansion | Objects_C6_Mansion | 16% | — |
| 12 | 会長の大広間 | Ground_C6_Mansion | Objects_C6_Mansion | 16% | c6_mansion_ledger_desk_00 |

### 地面：Ground_C6_Harbor（港の桟橋）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C6_Harbor（港の桟橋）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c6_harbor_barrels | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c6_harbor_crane | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c6_harbor_crates | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c6_harbor_mooring_post | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c6_harbor_net_rack | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c6_harbor_lighthouse_lamp | 1 | 0.8 | 13% | 2.3% | 2.4 | 0.30〜1.00 |
| c6_harbor_ship_bow | 1 | 0.6 | 9% | 1.7% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C6_Market（魚市場・倉庫街・傭兵の酒場）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C6_Market（魚市場・倉庫街・傭兵の酒場）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c6_market_fish_stall | 1 | 1 | 15% | 2.9% | 0 | 0.00〜1.00 |
| c6_market_fruit_stall | 1 | 1 | 15% | 2.9% | 0 | 0.00〜1.00 |
| c6_market_hand_cart | 1 | 1 | 15% | 2.9% | 0 | 0.00〜1.00 |
| c6_market_sacks | 1 | 1 | 15% | 2.9% | 0 | 0.00〜1.00 |
| c6_market_scale | 1 | 1 | 15% | 2.9% | 0 | 0.00〜1.00 |
| c6_market_warehouse_door | 1 | 1 | 15% | 2.9% | 0 | 0.00〜1.00 |
| c6_market_tavern | 1 | 0.8 | 12% | 2.4% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C6_Canal（運河の街・両替商の通り）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C6_Canal（運河の街・両替商の通り）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c6_canal_changer_booth | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c6_canal_flower_box | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c6_canal_gondola | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c6_canal_mooring_post | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c6_canal_narrow_house | 1 | 1 | 15% | 2.6% | 2.4 | 0.30〜1.00 |
| c6_canal_street_lamp | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c6_canal_stone_bridge | 1 | 0.8 | 12% | 2.1% | 2.4 | 0.30〜1.00 |

### 地面：Ground_C6_Backstreet（金庫の地下・裁きの広場・闇市）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C6_Backstreet（金庫の地下・裁きの広場・闇市）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c6_backstreet_barrels | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c6_backstreet_broken_cart | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c6_backstreet_dim_lantern | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c6_backstreet_iron_door | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c6_backstreet_shady_stall | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c6_backstreet_trash_pile | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c6_backstreet_gallows | 1 | 0.6 | 9% | 1.6% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C6_Mansion（商会の庭・宝物庫の回廊・会長の大広間）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 7 | ばらばら | 全面 | 2% |

### 地上物：Objects_C6_Mansion（商会の庭・宝物庫の回廊・会長の大広間）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c6_mansion_chandelier_base | 1 | 1 | 16% | 2.5% | 0 | 0.00〜1.00 |
| c6_mansion_flower_vase | 1 | 1 | 16% | 2.5% | 0 | 0.00〜1.00 |
| c6_mansion_hedge | 1 | 1 | 16% | 2.5% | 0 | 0.00〜1.00 |
| c6_mansion_ledger_desk | 1 | 1 | 16% | 2.5% | 0 | 0.00〜1.00 |
| c6_mansion_treasure_chest | 1 | 1 | 16% | 2.5% | 0 | 0.00〜1.00 |
| c6_mansion_gold_statue | 1 | 0.8 | 12% | 2.0% | 2.4 | 0.30〜1.00 |
| c6_mansion_gold_fountain | 1 | 0.6 | 9% | 1.5% | 2.6 | 0.30〜1.00 |

## 7 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 流刑の浜 | Ground_C7_Beach | Objects_C7_Beach | 16% | c7_beach_wrecked_ship_00 |
| 2 | 密林の入口 | Ground_C7_Jungle | Objects_C7_Jungle | 22% | — |
| 3 | 瘴気の湿地 | Ground_C7_Swamp | Objects_C7_Swamp | 18% | — |
| 4 | 大顎の川 | Ground_C7_Jungle | Objects_C7_Jungle | 22% | — |
| 5 | 戦士の村 | Ground_C7_Village | Objects_C7_Village | 16% | c7_village_watchtower_00 |
| 6 | 黒曜の崖 | Ground_C7_Volcano | Objects_C7_Volcano | 18% | — |
| 7 | 火山の麓 | Ground_C7_Volcano | Objects_C7_Volcano | 18% | — |
| 8 | 毒沼の奥 | Ground_C7_Swamp | Objects_C7_Swamp | 18% | c7_swamp_dead_tree_00 |
| 9 | 囚人の採石場 | Ground_C7_Village | Objects_C7_Village | 16% | — |
| 10 | 監獄の跡 | Ground_C7_Village | Objects_C7_Village | 16% | c7_village_prison_wall_00 |
| 11 | 族長たちの広場 | Ground_C7_Village | Objects_C7_Village | 16% | c7_village_totem_pole_00 |
| 12 | 対等の卓 | Ground_C7_Village | Objects_C7_Village | 16% | c7_village_stone_table_00 |

### 地面：Ground_C7_Beach（流刑の浜）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C7_Beach（流刑の浜）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c7_beach_palm_tree | 1 | 1.5 | 21% | 3.4% | 1.8 | 0.20〜1.00 |
| c7_beach_black_rock | 1 | 1 | 14% | 2.3% | 0 | 0.00〜1.00 |
| c7_beach_broken_anchor | 1 | 1 | 14% | 2.3% | 0 | 0.00〜1.00 |
| c7_beach_crate | 1 | 1 | 14% | 2.3% | 0 | 0.00〜1.00 |
| c7_beach_driftwood | 1 | 1 | 14% | 2.3% | 0 | 0.00〜1.00 |
| c7_beach_iron_cage | 1 | 1 | 14% | 2.3% | 0 | 0.00〜1.00 |
| c7_beach_wrecked_ship | 1 | 0.5 | 7% | 1.1% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C7_Jungle（密林の入口・大顎の川）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C7_Jungle（密林の入口・大顎の川）　置く確率 22%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c7_jungle_bush | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c7_jungle_carnivorous_plant | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c7_jungle_fallen_log | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c7_jungle_giant_fern | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c7_jungle_huge_tree | 1 | 1 | 14% | 3.1% | 2.4 | 0.30〜1.00 |
| c7_jungle_mossy_rock | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |
| c7_jungle_vines | 1 | 1 | 14% | 3.1% | 0 | 0.00〜1.00 |

### 地面：Ground_C7_Swamp（瘴気の湿地・毒沼の奥）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C7_Swamp（瘴気の湿地・毒沼の奥）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c7_swamp_bones | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c7_swamp_dead_tree | 1 | 1 | 14% | 2.6% | 2.4 | 0.30〜1.00 |
| c7_swamp_giant_mushroom | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c7_swamp_reeds | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c7_swamp_rotten_log | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c7_swamp_sunken_totem | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c7_swamp_toxic_vent | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |

### 地面：Ground_C7_Village（戦士の村・囚人の採石場・監獄の跡・族長たちの広場・対等の卓）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C7_Village（戦士の村・囚人の採石場・監獄の跡・族長たちの広場・対等の卓）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c7_village_big_drum | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c7_village_prison_wall | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c7_village_quarry_block | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c7_village_stone_table | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c7_village_straw_hut | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c7_village_totem_pole | 1 | 1 | 15% | 2.4% | 2.2 | 0.30〜1.00 |
| c7_village_watchtower | 1 | 0.6 | 9% | 1.5% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C7_Volcano（黒曜の崖・火山の麓）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C7_Volcano（黒曜の崖・火山の麓）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c7_volcano_boulder | 1 | 1 | 16% | 2.9% | 0 | 0.00〜1.00 |
| c7_volcano_charred_tree | 1 | 1 | 16% | 2.9% | 0 | 0.00〜1.00 |
| c7_volcano_lava_rock | 1 | 1 | 16% | 2.9% | 0 | 0.00〜1.00 |
| c7_volcano_smoking_vent | 1 | 1 | 16% | 2.9% | 0 | 0.00〜1.00 |
| c7_volcano_sulfur_rock | 1 | 1 | 16% | 2.9% | 0 | 0.00〜1.00 |
| c7_volcano_obsidian_spire | 1 | 0.8 | 13% | 2.3% | 2.4 | 0.30〜1.00 |
| c7_volcano_beacon_tower | 1 | 0.5 | 8% | 1.4% | 2.6 | 0.30〜1.00 |

## 8 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 砂の関門 | Ground_C8_Sand | Objects_C8_Sand | 16% | c8_sand_border_gate_00 |
| 2 | 乾いた峡谷 | Ground_C8_Rocks | Objects_C8_Rocks | 18% | — |
| 3 | 巡礼の道 | Ground_C8_Wasteland | Objects_C8_Wasteland | 16% | — |
| 4 | 修練院 | Ground_C8_Rocks | Objects_C8_Rocks | 18% | — |
| 5 | 岩場の町 | Ground_C8_Town | Objects_C8_Town | 18% | c8_town_brick_house_00 |
| 6 | 鍛冶の修練場 | Ground_C8_Town | Objects_C8_Town | 18% | — |
| 7 | 巨獣の骨の谷 | Ground_C8_Wasteland | Objects_C8_Wasteland | 16% | c8_wasteland_rib_cage_00 |
| 8 | 大聖堂の前庭 | Ground_C8_Cathedral | Objects_C8_Cathedral | 16% | — |
| 9 | 血の泉 | Ground_C8_Rocks | Objects_C8_Rocks | 18% | c8_rocks_red_spring_00 |
| 10 | 聖杯の間 | Ground_C8_Cathedral | Objects_C8_Cathedral | 16% | — |
| 11 | 大聖堂の回廊 | Ground_C8_Cathedral | Objects_C8_Cathedral | 16% | c8_cathedral_war_god_statue_00 |
| 12 | 武神の間 | Ground_C8_Cathedral | Objects_C8_Cathedral | 16% | c8_cathedral_war_god_statue_00 |

### 地面：Ground_C8_Sand（砂の関門）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C8_Sand（砂の関門）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c8_sand_boulder | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_sand_camel_cart | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_sand_desert_shrub | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_sand_sandstone_pillar | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_sand_stone_sign | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_sand_water_well | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_sand_border_gate | 1 | 0.5 | 8% | 1.2% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C8_Rocks（乾いた峡谷・修練院・血の泉）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C8_Rocks（乾いた峡谷・修練院・血の泉）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c8_rocks_boulder | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c8_rocks_cave_entrance | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c8_rocks_dead_tree | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c8_rocks_prayer_flag | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c8_rocks_red_spring | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c8_rocks_stacked_stones | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c8_rocks_rock_spire | 1 | 0.8 | 12% | 2.1% | 2.4 | 0.30〜1.00 |

### 地面：Ground_C8_Wasteland（巡礼の道・巨獣の骨の谷）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C8_Wasteland（巡礼の道・巨獣の骨の谷）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c8_wasteland_bell_tower | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c8_wasteland_broken_pillar | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c8_wasteland_dead_shrub | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c8_wasteland_giant_skull | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c8_wasteland_pilgrim_marker | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c8_wasteland_stone_altar | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c8_wasteland_rib_cage | 1 | 0.6 | 9% | 1.5% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C8_Town（岩場の町・鍛冶の修練場）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C8_Town（岩場の町・鍛冶の修練場）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c8_town_brick_house | 1 | 1 | 14% | 2.6% | 2.4 | 0.30〜1.00 |
| c8_town_forge_anvil | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c8_town_market_awning | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c8_town_palm_tree | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c8_town_stone_bench | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c8_town_training_dummy | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c8_town_water_jars | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |

### 地面：Ground_C8_Cathedral（大聖堂の前庭・聖杯の間・大聖堂の回廊・武神の間）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C8_Cathedral（大聖堂の前庭・聖杯の間・大聖堂の回廊・武神の間）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c8_cathedral_brazier | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_cathedral_candle_stand | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_cathedral_chalice_altar | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_cathedral_gold_pillar | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_cathedral_prayer_bench | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_cathedral_sun_banner | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c8_cathedral_war_god_statue | 1 | 0.5 | 8% | 1.2% | 2.8 | 0.30〜1.00 |

## 9 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 巨木の森 | Ground_C9_Forest | Objects_C9_Forest | 20% | c9_forest_giant_trunk_00 |
| 2 | 獣道の草原 | Ground_C9_Grassland | Objects_C9_Grassland | 18% | — |
| 3 | 角の谷 | Ground_C9_RockyMountain | Objects_C9_RockyMountain | 18% | — |
| 4 | 古亀の湖 | Ground_C9_Lakeside | Objects_C9_Lakeside | 16% | — |
| 5 | 大猿の岩山 | Ground_C9_RockyMountain | Objects_C9_RockyMountain | 18% | c9_rocky_mountain_rock_pillar_00 |
| 6 | 雷の高原 | Ground_C9_Grassland | Objects_C9_Grassland | 18% | — |
| 7 | 竜の民の村 | Ground_C9_Forest | Objects_C9_Forest | 20% | c9_forest_dragon_statue_00 |
| 8 | 嵐の断崖 | Ground_C9_RockyMountain | Objects_C9_RockyMountain | 18% | — |
| 9 | 巨獣の墓場 | Ground_C9_Lakeside | Objects_C9_Lakeside | 16% | c9_lakeside_rib_cage_00 |
| 10 | 竜の参道 | Ground_C9_DragonNest | Objects_C9_DragonNest | 16% | — |
| 11 | 竜の門 | Ground_C9_DragonNest | Objects_C9_DragonNest | 16% | c9_dragon_nest_gate_pillar_00 |
| 12 | 竜の巣 | Ground_C9_DragonNest | Objects_C9_DragonNest | 16% | c9_dragon_nest_treasure_pile_00 |

### 地面：Ground_C9_Forest（巨木の森・竜の民の村）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C9_Forest（巨木の森・竜の民の村）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c9_forest_dragon_statue | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c9_forest_fallen_log | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c9_forest_fern | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c9_forest_giant_trunk | 1 | 1 | 14% | 2.9% | 2.6 | 0.30〜1.00 |
| c9_forest_huge_mushroom | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c9_forest_mossy_boulder | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c9_forest_wooden_hut | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |

### 地面：Ground_C9_Grassland（獣道の草原・雷の高原）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C9_Grassland（獣道の草原・雷の高原）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c9_grassland_big_rock | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c9_grassland_bush | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c9_grassland_giant_footprint | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c9_grassland_grass_clump | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c9_grassland_scorched_stump | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c9_grassland_thunder_pillar | 1 | 1 | 15% | 2.6% | 0 | 0.00〜1.00 |
| c9_grassland_lone_tree | 1 | 0.8 | 12% | 2.1% | 2.4 | 0.30〜1.00 |

### 地面：Ground_C9_RockyMountain（角の谷・大猿の岩山・嵐の断崖）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 5 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C9_RockyMountain（角の谷・大猿の岩山・嵐の断崖）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c9_rocky_mountain_boulder | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c9_rocky_mountain_cave_entrance | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c9_rocky_mountain_cliff_edge | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c9_rocky_mountain_giant_nest | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c9_rocky_mountain_mountain_shrub | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |
| c9_rocky_mountain_rock_pillar | 1 | 1 | 14% | 2.6% | 2.4 | 0.30〜1.00 |
| c9_rocky_mountain_scarred_rock | 1 | 1 | 14% | 2.6% | 0 | 0.00〜1.00 |

### 地面：Ground_C9_Lakeside（古亀の湖・巨獣の墓場）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C9_Lakeside（古亀の湖・巨獣の墓場）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c9_lakeside_driftwood_pile | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c9_lakeside_huge_skull | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c9_lakeside_island_rock | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c9_lakeside_reeds | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c9_lakeside_smooth_rock | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c9_lakeside_water_lilies | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c9_lakeside_rib_cage | 1 | 0.6 | 9% | 1.5% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C9_DragonNest（竜の参道・竜の門・竜の巣）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 5 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 5 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C9_DragonNest（竜の参道・竜の門・竜の巣）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c9_dragon_nest_bones | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c9_dragon_nest_burnt_tree | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c9_dragon_nest_gate_pillar | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c9_dragon_nest_horn_stand | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c9_dragon_nest_shed_scale | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c9_dragon_nest_treasure_pile | 1 | 1 | 15% | 2.5% | 0 | 0.00〜1.00 |
| c9_dragon_nest_dragon_statue | 1 | 0.5 | 8% | 1.2% | 2.8 | 0.30〜1.00 |

## 10 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 魔力の森の入口 | Ground_C10_ManaForest | Objects_C10_ManaForest | 20% | — |
| 2 | 朽ちた集落の外れ | Ground_C10_RuinedVillage | Objects_C10_RuinedVillage | 18% | c10_village_collapsed_hut_00 |
| 3 | 繭の洞 | Ground_C10_RootHollow | Objects_C10_RootHollow | 18% | c10_roots_root_arch_00 |
| 4 | 双子の沼 | Ground_C10_ManaMarsh | Objects_C10_ManaMarsh | 16% | — |
| 5 | 集落の広場 | Ground_C10_RuinedVillage | Objects_C10_RuinedVillage | 18% | c10_village_overgrown_well_00 |
| 6 | 星降る湿原 | Ground_C10_ManaMarsh | Objects_C10_ManaMarsh | 16% | c10_marsh_dead_tree_00 |
| 7 | 根の炉 | Ground_C10_RootHollow | Objects_C10_RootHollow | 18% | c10_roots_old_furnace_00 |
| 8 | 環の庭 | Ground_C10_ManaForest | Objects_C10_ManaForest | 20% | — |
| 9 | 星の小道 | Ground_C10_ManaForest | Objects_C10_ManaForest | 20% | — |
| 10 | 古い研究所跡 | Ground_C10_RootHollow | Objects_C10_RootHollow | 18% | — |
| 11 | 日の社の参道 | Ground_C10_SunShrine | Objects_C10_SunShrine | 14% | c10_shrine_old_gate_00 |
| 12 | 日の社 | Ground_C10_SunShrine | Objects_C10_SunShrine | 14% | c10_shrine_sun_shrine_00 |

### 地面：Ground_C10_ManaForest（魔力の森の入口・環の庭・星の小道）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C10_ManaForest（魔力の森の入口・環の庭・星の小道）　置く確率 20%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c10_forest_crystal_bloom | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c10_forest_floating_rock | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c10_forest_giant_glowing_tree | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c10_forest_glowing_fern | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c10_forest_mushroom_cluster | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c10_forest_old_signpost | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |
| c10_forest_root_arch | 1 | 1 | 14% | 2.9% | 0 | 0.00〜1.00 |

### 地面：Ground_C10_RuinedVillage（朽ちた集落の外れ・集落の広場）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C10_RuinedVillage（朽ちた集落の外れ・集落の広場）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c10_village_broken_fence | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c10_village_lantern_post | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c10_village_mossy_cart | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c10_village_overgrown_well | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c10_village_stone_oven | 1 | 1 | 16% | 2.8% | 0 | 0.00〜1.00 |
| c10_village_collapsed_hut | 1 | 0.8 | 13% | 2.3% | 2.6 | 0.30〜1.00 |
| c10_village_root_house | 1 | 0.6 | 9% | 1.7% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C10_RootHollow（繭の洞・根の炉・古い研究所跡）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C10_RootHollow（繭の洞・根の炉・古い研究所跡）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c10_roots_blueprint_stand | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c10_roots_broken_table | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c10_roots_crystal_crate | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c10_roots_mana_root | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c10_roots_old_furnace | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c10_roots_spirit_cocoon | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c10_roots_root_arch | 1 | 0.6 | 9% | 1.6% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C10_ManaMarsh（双子の沼・星降る湿原）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 5 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C10_ManaMarsh（双子の沼・星降る湿原）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c10_marsh_bone_pile | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c10_marsh_giant_lily | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c10_marsh_mana_pool | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c10_marsh_mossy_rock | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c10_marsh_reeds | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c10_marsh_sunken_boat | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c10_marsh_dead_tree | 1 | 0.6 | 9% | 1.5% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C10_SunShrine（日の社の参道・日の社）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C10_SunShrine（日の社の参道・日の社）　置く確率 14%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c10_shrine_broken_statue | 1 | 1 | 16% | 2.2% | 0 | 0.00〜1.00 |
| c10_shrine_moss_stairs | 1 | 1 | 16% | 2.2% | 0 | 0.00〜1.00 |
| c10_shrine_offering_stone | 1 | 1 | 16% | 2.2% | 0 | 0.00〜1.00 |
| c10_shrine_old_gate | 1 | 1 | 16% | 2.2% | 0 | 0.00〜1.00 |
| c10_shrine_stone_lantern | 1 | 1 | 16% | 2.2% | 0 | 0.00〜1.00 |
| c10_shrine_torn_banner | 1 | 1 | 16% | 2.2% | 0 | 0.00〜1.00 |
| c10_shrine_sun_shrine | 1 | 0.4 | 6% | 0.9% | 2.8 | 0.30〜1.00 |

## 11 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 錆びた剣の野 | Ground_C11_Battlefield | Objects_C11_Battlefield | 18% | c11_battlefield_rusted_greatsword_00 |
| 2 | 骨の原 | Ground_C11_Battlefield | Objects_C11_Battlefield | 18% | — |
| 3 | 崩れた砦 | Ground_C11_Fort | Objects_C11_Fort | 18% | c11_fort_collapsed_tower_00 |
| 4 | 将軍の陣跡 | Ground_C11_Fort | Objects_C11_Fort | 18% | c11_fort_command_tent_00 |
| 5 | 塹壕の跡 | Ground_C11_Fort | Objects_C11_Fort | 18% | — |
| 6 | 霧の墓地 | Ground_C11_Graveyard | Objects_C11_Graveyard | 18% | c11_graveyard_angel_statue_00 |
| 7 | 廃墟の村 | Ground_C11_Ruins | Objects_C11_Ruins | 16% | c11_ruins_collapsed_house_00 |
| 8 | 魔導士の塔跡 | Ground_C11_Ruins | Objects_C11_Ruins | 16% | c11_ruins_tower_base_00 |
| 9 | 封印の戦場 | Ground_C11_Battlefield | Objects_C11_Battlefield | 18% | c11_battlefield_crater_rock_00 |
| 10 | 呪いの鐘楼 | Ground_C11_Graveyard | Objects_C11_Graveyard | 18% | c11_graveyard_bell_tower_00 |
| 11 | 英雄の霊廟 | Ground_C11_Altar | Objects_C11_Altar | 14% | — |
| 12 | 大戦の中心 | Ground_C11_Altar | Objects_C11_Altar | 14% | — |

### 地面：Ground_C11_Battlefield（錆びた剣の野・骨の原・封印の戦場）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C11_Battlefield（錆びた剣の野・骨の原・封印の戦場）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c11_battlefield_broken_banner | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_battlefield_crater_rock | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_battlefield_dead_tree | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_battlefield_empty_armor | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_battlefield_rusted_greatsword | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_battlefield_shield_pile | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_battlefield_broken_catapult | 1 | 0.6 | 9% | 1.6% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C11_Fort（崩れた砦・将軍の陣跡・塹壕の跡）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C11_Fort（崩れた砦・将軍の陣跡・塹壕の跡）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c11_fort_broken_wall | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_fort_calling_lantern | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_fort_command_tent | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_fort_rusted_cannon | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_fort_weapon_rack | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_fort_wooden_stakes | 1 | 1 | 15% | 2.7% | 0 | 0.00〜1.00 |
| c11_fort_collapsed_tower | 1 | 0.6 | 9% | 1.6% | 2.8 | 0.30〜1.00 |

### 地面：Ground_C11_Graveyard（霧の墓地・呪いの鐘楼）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C11_Graveyard（霧の墓地・呪いの鐘楼）　置く確率 18%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c11_graveyard_angel_statue | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c11_graveyard_candles | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c11_graveyard_crypt_door | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c11_graveyard_dead_tree | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c11_graveyard_iron_fence | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c11_graveyard_tombstone | 1 | 1 | 15% | 2.8% | 0 | 0.00〜1.00 |
| c11_graveyard_bell_tower | 1 | 0.5 | 8% | 1.4% | 2.8 | 0.30〜1.00 |

### 地面：Ground_C11_Ruins（廃墟の村・魔導士の塔跡）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C11_Ruins（廃墟の村・魔導士の塔跡）　置く確率 16%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c11_ruins_barrier_pillar | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c11_ruins_broken_fence | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c11_ruins_burnt_well | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c11_ruins_charred_tree | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c11_ruins_fallen_cart | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c11_ruins_tower_base | 1 | 1 | 15% | 2.4% | 0 | 0.00〜1.00 |
| c11_ruins_collapsed_house | 1 | 0.7 | 10% | 1.7% | 2.4 | 0.30〜1.00 |

### 地面：Ground_C11_Altar（英雄の霊廟・大戦の中心）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C11_Altar（英雄の霊廟・大戦の中心）　置く確率 14%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c11_altar_black_altar | 1 | 1 | 14% | 2.0% | 0 | 0.00〜1.00 |
| c11_altar_black_brazier | 1 | 1 | 14% | 2.0% | 0 | 0.00〜1.00 |
| c11_altar_broken_seal | 1 | 1 | 14% | 2.0% | 0 | 0.00〜1.00 |
| c11_altar_candles | 1 | 1 | 14% | 2.0% | 0 | 0.00〜1.00 |
| c11_altar_hero_statue | 1 | 1 | 14% | 2.0% | 0 | 0.00〜1.00 |
| c11_altar_skull_pillar | 1 | 1 | 14% | 2.0% | 0 | 0.00〜1.00 |
| c11_altar_stone_coffin | 1 | 1 | 14% | 2.0% | 0 | 0.00〜1.00 |

## 12 章

| 面 | ステージ | 地面の層 | 地上物の組 | 置く確率 | 置き物 |
|---|---|---|---|---|---|
| 1 | 雲の古道 | Ground_C12_SkyIsland | Objects_C12_SkyIsland | 14% | c12_sky_island_stone_archway_00 |
| 2 | 精霊の神殿 | Ground_C12_Temple | Objects_C12_Temple | 12% | c12_temple_spirit_statue_00 |
| 3 | 封印の祭壇 | Ground_C12_Temple | Objects_C12_Temple | 12% | c12_temple_sealing_pillar_00 |

### 地面：Ground_C12_SkyIsland（雲の古道）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 4 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C12_SkyIsland（雲の古道）　置く確率 14%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c10_shrine_broken_statue | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c10_shrine_moss_stairs | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c10_shrine_offering_stone | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c10_shrine_old_gate | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c10_shrine_stone_lantern | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c10_shrine_sun_shrine | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c10_shrine_torn_banner | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c12_sky_island_broken_bridge | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c12_sky_island_clouds | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c12_sky_island_sky_tree | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c12_sky_island_stone_archway | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c12_sky_island_stone_lantern | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c12_sky_island_watch_post | 1 | 1 | 7% | 1.0% | 0 | 0.00〜1.00 |
| c12_sky_island_floating_rock | 1 | 0.6 | 4% | 0.6% | 2.6 | 0.30〜1.00 |

### 地面：Ground_C12_Temple（精霊の神殿・封印の祭壇）

| 層 | 絵の数 | 並べ方 | 出る所（ノイズ） | 濃さ |
|---|---|---|---|---|
| L1_base | 16 | 4×4 の模様 | 全面 | 100% |
| L2_moss | 4 | ばらばら | 0.45〜0.62 | 35% |
| L3_undergrowth | 6 | ばらばら | 0.66〜1.00 | 35% |
| L4_decor | 6 | ばらばら | 全面 | 2% |

### 地上物：Objects_C12_Temple（精霊の神殿・封印の祭壇）　置く確率 12%・マス 1.5 ユニット

| 種類 | 絵の数 | 重み | 割合 | 画面の目安 | 中央から | 出る所（ノイズ） |
|---|---|---|---|---|---|---|
| c10_shrine_broken_statue | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c10_shrine_moss_stairs | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c10_shrine_offering_stone | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c10_shrine_old_gate | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c10_shrine_stone_lantern | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c10_shrine_sun_shrine | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c10_shrine_torn_banner | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c12_temple_broken_chain | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c12_temple_emblem_stone | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c12_temple_light_altar | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c12_temple_light_feather | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c12_temple_spirit_statue | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c12_temple_temple_pillar | 1 | 1 | 7% | 0.9% | 0 | 0.00〜1.00 |
| c12_temple_sealing_pillar | 1 | 0.5 | 4% | 0.4% | 2.8 | 0.30〜1.00 |

