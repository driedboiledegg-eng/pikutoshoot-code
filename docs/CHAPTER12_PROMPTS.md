# 12章（空島）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER12_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

---

## 1. 武器（1個・1枚）
### 武器
→ `ArtSource/raw/ch12/weapons/sheet_a.png`
```
Pixel art weapon sprite on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a single weapon drawn upright (blade or tip pointing up), centered, no text, no hands.
The legendary sword that a spirit transforms into, the one that sealed the demon lord:
sealing spirit sword: a radiant holy sword of white light and silver, a spirit's crystal in the hilt, faint sealing runes along the blade
```

## 2. スキルのアイコン（1個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch12/skills/sheet_a.png`
```
Pixel art skill icon on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, a dynamic emblem-like icon without a frame, about 70x70 pixels, centered, no text.
Sealing Flash: a radiant sword slash freezing everything in chains of light
```

## 3. 敵の部品（5人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 勇者の村の見張り役（槍）
→ `ArtSource/raw/enemy_parts/c12_watch_spear_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a guard of the hero's village (the same village as chapter 1), simple but well-made gear, sky-blue cloth. The gear has the same shape as the chapter 0 patrol soldier, but finer.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a polished open helmet with a small blue plume
2. torso: a fine leather armor with a sky-blue tabard
3. upper arm (pointing down): sleeve with a steel bracer
4. upper arm (mirror of 3)
5. hand: a leather glove, closed fist
6. hand (mirror of 5)
7. a small horn
```

### E-2 勇者の村の見張り役（弓）
→ `ArtSource/raw/enemy_parts/c12_watch_bow_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a guard of the hero's village (the same village as chapter 1), simple but well-made gear, sky-blue cloth. The gear has the same shape as the chapter 0 patrol archer, but finer.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a sky-blue hood
2. torso: a light leather jerkin with a quiver
3. upper arm (pointing down): light sleeve
4. upper arm (mirror of 3)
5. hand: a thin glove, closed fist
6. hand (mirror of 5)
7. a bundle of arrows
```

### E-3 中ボス：精霊の守り手
→ `ArtSource/raw/enemy_parts/c12_spirit_guardian_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a guard of the hero's village (the same village as chapter 1), simple but well-made gear, sky-blue cloth. A guardian who serves the spirit, more decorated, faint white spirit light around.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white helmet with wing ornaments
2. torso: white and sky-blue armor with spirit runes glowing faintly
3. upper arm (pointing down): sleeve with silver bracers
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. a spirit charm
```

### E-4 ラスボス：勇者の子孫
→ `ArtSource/raw/enemy_parts/c12_hero_descendant_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
The descendant of the hero, the son of the village chief of chapter 1: a young man in white and sky-blue armor based on the ancient hero's design, a sunburst emblem, a blue cape.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: short hair with a silver winged circlet
2. torso: white and sky-blue armor with a sunburst emblem and a blue cape
3. upper arm (pointing down): sleeve with a gold bracer
4. upper arm (mirror of 3)
5. hand: a white gauntlet, closed fist
6. hand (mirror of 5)
7. a village charm from his father
```

### E-5 ラスボス：精霊（第1形態）
→ `ArtSource/raw/enemy_parts/c12_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
The original spirit who fought beside the ancient hero (the model of the artificial spirits): a graceful female spirit of pure white light, long flowing hair like light, feather-like wings of light.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank serene mask with flowing light hair
2. torso: a flowing white dress of light with feather wings
3. upper arm (pointing down): flowing glowing arm
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. a sealing rune of light
```

## 4. 地面（2種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 空島（1面）・下地（L1）
→ `ArtSource/raw/ground/ch12_sky_island_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Old stone paving with grass on a floating island, clouds visible through gaps, even so it tiles without visible seams.
```

### 空島（1面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch12_sky_island_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: old paving, grass, cloud gap, moss.
Middle row: 4 tufts: a small floating rock, a sky flower, a stone fragment, a bush.
Bottom row: 6 details: a feather, a pebble, a petal, a rune chip, a coin, a crack.
```

### 神殿（2・3面）・下地（L1）
→ `ArtSource/raw/ground/ch12_temple_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
White temple stone floor with glowing sealing patterns (the same patterns as the seal in chapter 0), even so it tiles without visible seams.
```

### 神殿（2・3面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch12_temple_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: glowing seal pattern, white marble, light beam, cloud mist.
Middle row: 4 tufts: a broken chain on the floor, a small pillar base, a feather of light, an offering bowl.
Bottom row: 6 details: a feather, a rune chip, a gem, a chain link, a petal, a crack.
```

## 5. 地上物（2枚）
### 空島の地上物
→ `ArtSource/raw/objects/ch12_sky_island_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a floating sky island: 1. a floating rock island piece (big), 2. an old stone archway, 3. a watch post of the hero's village, 4. a sky tree, 5. a stone lantern, 6. a broken bridge, 7. clouds.
```

### 神殿の地上物
→ `ArtSource/raw/objects/ch12_temple_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a sky temple of the spirit: 1. a cracked sealing stone pillar with broken chains (the same shape as chapter 0) (big), 2. a white temple pillar, 3. a spirit statue, 4. an altar of light, 5. a broken chain, 6. a stone with racial emblems (an elf leaf, a dwarf hammer), 7. a feather of light.
```

## 6. 立ち絵（2枚。タップ詳細・図鑑で黒塗りで出す）
### 勇者の子孫
→ `ArtSource/raw/story/hero_descendant_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
A young hero, the descendant of the ancient hero and the son of a village chief: short hair, a silver winged circlet, white and sky-blue armor with a sunburst emblem, a blue cape, holding a radiant holy sword of white light, a floating sky island behind him. Determined, kind but resolute expression.
```

### 精霊
→ `ArtSource/raw/story/original_spirit_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The original spirit who fought beside the ancient hero: a graceful female spirit of pure white light, long flowing hair like light, feather-like wings of light, a serene blank mask, sealing runes floating around her, clouds below. Calm, ancient, sorrowful presence.
```

## 7. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch12.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
Floating sky islands above a sea of clouds, connected by old stone bridges, no continent below.
South: a floating island with an old cloud road and watch posts of the hero's village.
Center: a white temple of the spirit with glowing patterns.
North (top): the highest island with a sealing altar and cracked stone pillars with broken chains, the same as the seal ruins of chapter 0.
A faint winding path connects them. Sacred, quiet atmosphere: sky blue, cloud white, soft gold light.
```

## 8. ステージの詳細の絵（3枚）
→ `ArtSource/raw/stages/ch12_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch12_cloud_road`：Scene: an old stone road above the clouds with floating rocks.
2. `ch12_spirit_temple`（中ボス：精霊の守り手）：Scene: a white temple with glowing patterns on a floating island.
3. `ch12_sealing_altar`（ラスボス：勇者の子孫＋精霊）：Scene: a sealing altar at the top of the sky island with cracked stone pillars and broken chains.

