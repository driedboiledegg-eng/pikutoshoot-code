# 生成プロンプト（2026-10-27）詳細画面の作り直し用

武器の詳細・スキルの詳細（強化）・図鑑のスキル・図鑑の敵を、数字とアイコン中心にする（UI案の画像は会話の中）。
決まりはこれまでと同じ：背景はマゼンタ（#FF00FF）、文字は入れない、部品の間を広く空ける、ドット絵。

## もうある素材（作らなくてよい）
| 使う所 | 素材 |
|---|---|
| お気に入り・ロック | `Icons/icon_star_on`・`icon_star_off`・`icon_lock` |
| HP・攻撃・防御・MP・CT のアイコン | `Types/cost_hp`・`type_attack`・`type_defense`・`cost_mp`・`cost_cooldown` |
| 近接・物理・防御タイプなどの札 | `Types/type_*` |
| スイッチ（弾消し） | `Kit/toggle_on`・`toggle_off` |
| 左右の矢印（狙う敵の切り替え） | `Kit/arrow_left`・`arrow_right` |
| 合成の材料の枠 | `Workbench/slot_empty`・`slot_filled` |
| ゴールド | `Icons/icon_gold` |
| ボタン・閉じる | `Kit/btn_primary`・`Kit/close` |
| スキルのアイコンの枠 | `SkillCard/frame_c` 〜 `frame_ur` |
| 図鑑の絵の枠・紙 | `Codex/specimen_frame`・`Codex/book_page` |
| 脅威の札 | `Enemy/enemy_s` 〜 `enemy_c` |
| 入手方法が分からない | `Codex/letter_sealed` |

## 新しく作る素材

### 1. 数値のアイコン（8個）　置き場所：`Assets/Resources/UI/Types/`
いまの `Types/` のアイコン（40x41 の丸い札）と同じ形。タイルの左上に付ける。
名前：`stat_power`（理論火力）、`stat_interval`（攻撃の間隔）、`stat_critical`（会心）、`stat_pierce`（防御貫通）、`stat_damage`（スキルのダメージ）、`stat_area`（範囲）、`stat_duration`（持続）、`stat_heal`（回復）
```
Pixel art icon sheet on a flat magenta (#FF00FF) background, 8 icons in one row with wide gaps, each icon about 40x40 pixels inside a small round dark coin-shaped badge with a thin bronze rim, front view, no text, no letters, no numbers, crisp 1-pixel outlines, limited palette, 16-bit era, readable at tiny size. All icons share the same badge shape and lighting so they look like one set of RPG stat icons.
1. TOTAL POWER: an orange flame burst rising upward (dark orange badge)
2. ATTACK INTERVAL: a short sword mid-swing with two curved white motion lines (teal badge)
3. CRITICAL HIT: a bright yellow four-pointed star flash striking the center of a small target (gold badge)
4. ARMOR PIERCE: an arrow piercing straight through a small round shield (steel grey badge)
5. SKILL DAMAGE: a red impact explosion with sharp shards flying outward (crimson badge)
6. AREA OF EFFECT: three concentric rings expanding from a center dot (green badge)
7. DURATION: a small lit candle with a thin circular time ring around it (purple badge)
8. HEAL: a green cross with a small sprouting leaf and two tiny sparkles (light green badge)
```

### 2. 狙う敵のアイコン（7個）＋弾消し（1個）　置き場所：`Assets/Resources/UI/Target/`
狙う敵を1つずつ大きく出す所で、名前の上に置く。少し大きめ（48x48）。
名前：`target_nearest`、`target_farthest`、`target_hp_high`、`target_hp_low`、`target_threat`、`target_near_player`、`target_shooter`、`target_bullet_clear`
```
Pixel art icon sheet on a flat magenta (#FF00FF) background, 8 icons in one row with wide gaps, each icon about 48x48 pixels inside a round parchment-colored badge with a dark brown leather rim, front view, no text, no letters, no numbers, crisp 1-pixel outlines, limited palette, 16-bit era, readable at small size. Same badge for all so they look like one set.
1. NEAREST ENEMY: a red crosshair with a small dark enemy head right next to its center
2. FARTHEST ENEMY: a red crosshair at one side and a tiny dark enemy head far away on the other side, joined by a long dotted line
3. ENEMY WITH MOST HP: a big full red heart with a small upward arrow
4. ENEMY WITH LEAST HP: a small cracked heart only one-third filled with a small downward arrow
5. MOST DANGEROUS ENEMY: a horned skull with a faint red glow
6. ENEMY NEAREST TO YOU: a small purple hooded figure on the left and a dark enemy head on the right with a short arrow between them
7. ENEMY THAT SHOOTS AT YOU: a dark enemy head throwing an arrow that flies toward the viewer
8. DESTROY ENEMY BULLETS FIRST: a round bullet being cut in half by a bright white slash
```

### 3. タイルの下地（4つ・伸ばして使う）　置き場所：`Assets/Resources/UI/Kit/`
数値のタイル・札の下地。真ん中は平らに、飾りは縁と角だけ（9スライスで伸ばす）。
名前：`tile_cream`（強化・装備の画面）、`tile_parchment`（図鑑）、`tile_highlight`（いちばん大事な数字＝ダメージ）、`tag_pill`（はじき飛ばす・貫通などの短い札）
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, 4 pieces with wide gaps, front view, no text, no letters. Panels made to be stretched as 9-slice: the center area is completely plain and flat, all decoration stays only on the border and the corners, corners slightly rounded, crisp 1-pixel outlines, 16-bit era.
1. a light cream paper tile (about 64x48) with a thin light-brown border and a slightly darker bottom edge like a soft shadow, for a stat box on a light cream screen
2. a warm tan parchment tile (about 64x48) with a slightly darker, gently ragged ink-brown border, for a stat box on an old parchment book page
3. a pale rose highlighted tile (about 64x48), same shape as tile 1 but with a thin crimson border and a faint warm glow along the inner edge, for the single most important number
4. a small horizontal pill-shaped tag (about 48x16), plain light grey-beige center with a thin dark brown rim, for short labels (color is tinted in the game)
```

### 4. 小さな部品（5つ）　置き場所：`Assets/Resources/UI/Kit/`
名前：`pip_on`・`pip_off`（Lv の点 ●○）、`btn_round`（「？」ボタンの下地。記号はコードで重ねる）、`chevron_down`（くわしい数値 ▼）、`medal_frame`（図鑑の「使う敵」の顔の札）
```
Pixel art game UI sprite sheet on a flat magenta (#FF00FF) background, 5 small pieces with wide gaps, front view, no text, no letters, no symbols, crisp 1-pixel outlines, 16-bit era, same warm brown and gold palette as a medieval fantasy UI.
1. a small round gold gem pip, lit and shiny with a tiny highlight (about 12x12)
2. the same pip empty: a dark round socket with a faint bronze rim (about 12x12)
3. a small round button (about 32x32), parchment-colored face with a dark brown rim and a slight bevel, the face completely blank
4. a small dark brown down-pointing chevron arrow (about 15x15), same style as simple left/right UI arrows
5. a small portrait medallion frame (about 40x52): dark wood with brass corners around an EMPTY transparent square window in the upper part, and a small plain parchment name plate below the window
```

## 出来上がったら
- 1枚の絵から部品を切り出し、マゼンタを透明にして上の名前で置く（これまでと同じ）。
- 置いたら教えてもらえれば、コードで各画面を作り直す。
