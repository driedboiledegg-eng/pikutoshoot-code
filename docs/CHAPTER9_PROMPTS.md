# 9章（巨大生物の大陸）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER9_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

---

## 1. 武器（4個・1枚）
### 武器
→ `ArtSource/raw/ch9/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 4 weapons in one row, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Weapons made from parts of giant creatures, given as proof of acknowledgment: horn, feather, shell, antler, leather, natural colors:
1. great horn battering ram: a huge curved horn of a giant beast bound to a thick log handle
2. storm eagle flight feather: a giant feather shaped like a blade, crackling with wind
3. ancient turtle shell: a large mossy turtle shell used as a shield with leather straps
4. thunder stag antler sword: a sword made from a branching antler with lightning sparks
```

## 2. スキルのアイコン（10個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch9/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 10 icons in two rows, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Roar: a beast's open jaws with sound waves erasing arrows
2. Molt: a lizard shedding old skin with a fresh glow
3. Giant Stomp: a huge foot stomping with a ground ripple
4. Dragon Breath: a cone of fire from a dragon's mouth
5. Giant Slayer's Blessing: a small arrow aimed at a huge silhouette
6. March of Giants: a giant beast shadow crossing the land
7. Mountain Collapse: a giant turtle foot cracking a mountain
8. Storm: swirling wind arrows blowing sideways
9. Great Dragon Breath: a huge wave of fire covering half the frame
10. Dragon's Wisdom: a glowing dragon eye with ancient runes around it
```

## 3. 動物（道中）（3体・1体1枚）
### F-1 牙猪（咆哮）
→ `ArtSource/raw/enemy_parts/c9_tusk_boar_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a large wild boar with huge curved tusks and bristly brown fur.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. short tail
```

### F-2 大とかげ（脱皮）
→ `ArtSource/raw/enemy_parts/c9_big_lizard_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a large green monitor lizard with peeling old skin.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. long tail
```

### F-3 狩猟の鷲（巨獣の加護）
→ `ArtSource/raw/enemy_parts/c9_hunting_eagle_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a brown hunting eagle with sharp talons and a leather hood strap.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. left wing
4. right wing
5. left talon
6. right talon
7. tail feathers
```

## 4. 巨大生物（ウェーブの最後・中ボス・ボス。大きい絵）（6体・1体1枚）
### G-1 岩角の巨獣
→ `ArtSource/raw/enemy_parts/c9_rock_horn_beast_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: a giant rhinoceros-like beast with a huge rocky horn and stone-plated hide.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head with the great horn
2. stone-plated body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. short heavy tail
```

### G-2 雷を呼ぶ大鹿
→ `ArtSource/raw/enemy_parts/c9_thunder_stag_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: a giant stag with huge branching antlers crackling with lightning, white and grey fur.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head with lightning antlers
2. body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. tail
```

### G-3 群れの長の大猿
→ `ArtSource/raw/enemy_parts/c9_great_ape_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: a giant silverback ape with long arms and scars, the leader of the herd.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. massive body
3. long arm (left)
4. long arm (right)
5. leg (left)
6. leg (right)
7. big fist
```

### G-4 中ボス：山のような大亀
→ `ArtSource/raw/enemy_parts/c9_mountain_turtle_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: a gigantic turtle whose shell is like a mountain with trees and rocks growing on it.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. mountain shell
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. short tail
```

### G-5 中ボス：嵐を呼ぶ大鷲
→ `ArtSource/raw/enemy_parts/c9_storm_eagle_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: a gigantic eagle with storm-grey feathers crackling with wind, huge talons.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. left wing (huge)
4. right wing (huge)
5. left talon
6. right talon
7. tail feathers
```

### G-6 ボス：ドラゴン
→ `ArtSource/raw/enemy_parts/c9_dragon_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: an ancient wise dragon with deep green-gold scales, long horns, a long beard-like frill and huge wings, calm and majestic.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head with horns
2. long neck
3. body
4. left wing
5. right wing
6. front claw (left and right as one piece)
7. long tail
```

## 5. 竜に仕える民（4人・1人1枚）（4人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 竜の民の戦士
→ `ArtSource/raw/enemy_parts/c9_dragon_warrior_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a people who serve a dragon: earthy robes, dragon-scale ornaments, bone and green-gold jewelry.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a dragon-head helmet with horns
2. torso: a green-gold scale armor with a dragon emblem
3. upper arm (pointing down): arm with scale plates
4. upper arm (mirror of 3)
5. hand: a scale glove, closed fist
6. hand (mirror of 5)
7. a dragon tooth charm
```

### E-2 竜の民の射手
→ `ArtSource/raw/enemy_parts/c9_dragon_archer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed as a member of a people who serve a dragon: earthy robes, dragon-scale ornaments, bone and green-gold jewelry.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair with dragon-scale clips
2. torso: a light green tunic with scale patches and a quiver
3. upper arm (pointing down): sleeve with a scale bracer
4. upper arm (mirror of 3)
5. hand: a thin glove, closed fist
6. hand (mirror of 5)
7. a bundle of arrows
```

### E-3 竜の民の守り手
→ `ArtSource/raw/enemy_parts/c9_dragon_guardian_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a people who serve a dragon: earthy robes, dragon-scale ornaments, bone and green-gold jewelry.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a heavy scale helmet, a green-dyed braided beard
2. torso: thick scale armor with a dragon crest
3. upper arm (pointing down): thick arm with scale plates
4. upper arm (mirror of 3)
5. hand: a heavy glove, closed fist
6. hand (mirror of 5)
7. a small dragon idol
```

### E-4 竜の巫女
→ `ArtSource/raw/enemy_parts/c9_dragon_priestess_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a people who serve a dragon: earthy robes, dragon-scale ornaments, bone and green-gold jewelry.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair with a golden dragon-horn crown
2. torso: a white and green-gold priestess robe with flame patterns
3. upper arm (pointing down): flowing sleeve
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. a dragon fire charm
```

## 6. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 森（1・7面）・下地（L1）
→ `ArtSource/raw/ground/ch9_forest_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
A forest floor of giant tree roots and moss, light rays, even so it tiles without visible seams.
```

### 森（1・7面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch9_forest_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: moss, giant root, leaf litter, sunlight patch.
Middle row: 4 tufts: a huge mushroom, a fern, a fallen branch, a flower.
Bottom row: 6 details: a giant footprint, a feather, an acorn, a pebble, a beetle, a crack.
```

### 草原（2・6面）・下地（L1）
→ `ArtSource/raw/ground/ch9_grassland_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Tall grass plains swaying, with paths of trampled grass, even so it tiles without visible seams.
```

### 草原（2・6面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch9_grassland_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: tall grass, trampled grass, wild flowers, scorched grass from lightning.
Middle row: 4 tufts: a grass tuft, a rock, a bush, a lone wildflower.
Bottom row: 6 details: a hoof print, a feather, a bone, a pebble, a scorch mark, a crack.
```

### 岩山（3・5・8面）・下地（L1）
→ `ArtSource/raw/ground/ch9_rocky_mountain_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Grey rocky mountain ground with gravel and wind-swept stone, even so it tiles without visible seams.
```

### 岩山（3・5・8面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch9_rocky_mountain_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: grey rock, gravel, cliff edge, claw marks.
Middle row: 4 tufts: a boulder, a mountain shrub, a rock pillar base, a nest of twigs.
Bottom row: 6 details: a giant feather, a pebble, a bone, a horn chip, a stone, a crack.
```

### 湖畔（4・9面）・下地（L1）
→ `ArtSource/raw/ground/ch9_lakeside_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Sandy lakeside with water plants and shallow water edges, even so it tiles without visible seams.
```

### 湖畔（4・9面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch9_lakeside_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: wet sand, shallow water, water lilies, giant bone half buried.
Middle row: 4 tufts: reeds, a smooth rock, a driftwood, a shell.
Bottom row: 6 details: a fish, a pebble, a feather, a bone, a lily pad, a crack.
```

### 竜の巣（10〜12面）・下地（L1）
→ `ArtSource/raw/ground/ch9_dragon_nest_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Scorched rock with old shed dragon scales and ancient carvings, even so it tiles without visible seams.
```

### 竜の巣（10〜12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch9_dragon_nest_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: scorched rock, scattered scales, gold coins, carved stone.
Middle row: 4 tufts: a big shed scale, a pile of bones, a dragon statue base, a burnt tree.
Bottom row: 6 details: a gold coin, a scale, a gem, a bone, an ember, a crack.
```

## 7. 地上物（5枚）
### 森の地上物
→ `ArtSource/raw/objects/ch9_forest_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a forest of giants: 1. a giant tree trunk (big), 2. a huge mushroom, 3. a mossy boulder, 4. a dragon statue of the people, 5. a fern, 6. a fallen log, 7. a wooden hut.
```

### 草原の地上物
→ `ArtSource/raw/objects/ch9_grassland_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for giant grasslands: 1. a lone huge tree (big), 2. a lightning-collecting stone pillar (intact), 3. a big rock, 4. a giant footprint, 5. a bush, 6. a tall grass clump, 7. a scorched stump.
```

### 岩山の地上物
→ `ArtSource/raw/objects/ch9_rocky_mountain_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for giant rocky mountains: 1. a tall rock pillar (big), 2. a giant nest, 3. a boulder, 4. a cliff edge, 5. a mountain shrub, 6. a cave entrance, 7. a horn-scarred rock.
```

### 湖畔の地上物
→ `ArtSource/raw/objects/ch9_lakeside_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a giant lakeside: 1. a giant bone rib cage (big), 2. a huge skull, 3. reeds, 4. a smooth rock, 5. a driftwood pile, 6. a small island rock, 7. water lilies.
```

### 竜の巣の地上物
→ `ArtSource/raw/objects/ch9_dragon_nest_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a dragon's nest: 1. a giant dragon statue (big), 2. a horn-shaped signal stand with a big horn (intact), 3. a pile of treasure, 4. a huge shed scale, 5. a stone gate pillar, 6. a burnt tree, 7. bones.
```

## 8. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch9/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a tall stone pillar collecting lightning at the top (intact), 2. the same pillar broken and sparking,
3. a stone stand holding a huge horn used to call the dragon (intact), 4. the same stand smashed.
Row 2 (skill effects): 5. a cone of dragon fire, 6. a ground ripple from a giant stomp, 7. a swirl of storm wind.
Row 3 (small item icons, about 48x48 pixels each):
8. Giant's Fang: a huge white fang on a cord, 9. Dragon Scale: a single green-gold dragon scale glowing faintly.
```

## 9. 立ち絵（1枚。タップ詳細・図鑑で黒塗りで出す）
### ドラゴン
→ `ArtSource/raw/story/dragon_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
An ancient wise dragon: deep green-gold scales, long curved horns, a long beard-like frill, huge folded wings, calm golden eyes full of wisdom, resting on a mountain peak with people bowing far below. Majestic, wise, kind but overwhelming presence.
```

## 10. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch9.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a vast wild continent of giant creatures ruled by a dragon.
South: a forest of enormous trees.
South-east: endless tall grasslands and a valley marked by giant horns.
Center-west: a big lake with a turtle as large as an island sleeping in it.
Center: rocky mountains with stone pillars, a high plateau struck by lightning, and a village with dragon statues.
East: windy cliffs with a giant eagle's nest.
North: a graveyard of giant bones, a stone road lined with dragon statues, a huge gate carved into a mountain, and a dragon's nest at the peak.
A faint winding path connects them. Grand, ancient atmosphere: deep green, stone grey, sky blue, dragon gold.
```

## 11. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch9_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch9_giant_forest`：Scene: a forest of trees bigger than houses.
2. `ch9_beast_grassland`：Scene: tall grass plains with a trampled beast path.
3. `ch9_horn_valley`（生き残る）：Scene: a valley with giant horn scars and a stampede of beasts.
4. `ch9_turtle_lake`（中ボス：大亀）：Scene: a lake with a turtle as large as an island sleeping in it.
5. `ch9_ape_mountain`：Scene: rocky mountains with tall stone pillars.
6. `ch9_thunder_plateau`（石柱を壊す）：Scene: a high plateau struck by lightning with tall stone pillars.
7. `ch9_dragon_village`：Scene: a village of people who serve the dragon with dragon statues.
8. `ch9_storm_cliff`（中ボス：大鷲）：Scene: windy cliffs with a giant eagle's nest.
9. `ch9_giant_graveyard`：Scene: a valley of giant creature bones.
10. `ch9_dragon_road`（角笛の台を壊す）：Scene: a stone road lined with dragon statues and horn stands.
11. `ch9_dragon_gate`：Scene: a huge gate carved into the mountain.
12. `ch9_dragon_nest`（ボス：ドラゴン）：Scene: a huge dragon nest at the mountain peak.

