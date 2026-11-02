# 8章（教皇国の岩場）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER8_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

---

## 1. 武器（9個・1枚）
### 武器
→ `ArtSource/raw/ch8/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 9 weapons in two rows, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Holy weapons of a desert theocracy that worships a war god: sandstone, gold, red cloth, bone, blood-red glow:
1. training knuckles: blood-red iron knuckle gauntlets wrapped in cloth
2. great shield of salvation: a tall red and gold shield with a hand-and-sun holy emblem, glowing faint red
3. giant-beast bone hammer: a huge hammer whose head is a giant creature's bone, red cloth wrapped
4. vigil javelin: a slim red javelin with a small bell tied near the tip
5. sandstorm chakram: a round bladed ring with sand swirling around it, red edges
6. chain of oaths: a red chain with prayer beads and a hook at the end
7. true giant-beast bone hammer: an even larger bone hammer with glowing red cracks and gold bands
8. true great shield of salvation: a massive gold shield with a radiant red sun emblem
9. fist of the war god: huge golden gauntlets with blood-red gems and a sun emblem
```

## 2. スキルのアイコン（7個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch8/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 7 icons in two rows, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Blood Pact: a drop of blood turning into a blue mana orb
2. Blood Blade: a blade dripping red with a bleeding aura
3. Vampiric Mist: a red mist drawing life streams toward a hand
4. Descent of the War God: a giant golden fist descending from the sky
5. Sleepless Vigil: an open eye with a burning candle and no sleep
6. Salvation: a golden hand lifting a fallen figure with light
7. Trial of the War God: a ring of fire with crossed fists in the center
```

## 3. 敵の部品（雑魚）（14人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 修行僧
→ `ArtSource/raw/enemy_parts/c8_monk_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a shaved head with a red headband
2. torso: a bare muscular chest with a red sash and prayer beads
3. upper arm (pointing down): muscular arm with cloth wraps
4. upper arm (mirror of 3)
5. hand: a cloth-wrapped fist
6. hand (mirror of 5)
7. prayer beads
```

### E-2 守護僧
→ `ArtSource/raw/enemy_parts/c8_guardian_monk_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a sun-crested helmet, a grey braided beard
2. torso: a red and gold robe over chain mail
3. upper arm (pointing down): thick arm with a gold cuff
4. upper arm (mirror of 3)
5. hand: a heavy glove, closed fist
6. hand (mirror of 5)
7. a small holy relic
```

### E-3 戦司祭
→ `ArtSource/raw/enemy_parts/c8_war_priest_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a bone-crowned hood, a red braided beard
2. torso: a heavy robe decorated with giant creature bones
3. upper arm (pointing down): arm with bone bracers
4. upper arm (mirror of 3)
5. hand: a heavy glove, closed fist
6. hand (mirror of 5)
7. a bone charm
```

### E-4 修練院の鍛冶
→ `ArtSource/raw/enemy_parts/c8_temple_smith_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a leather cap with a sun badge, a black braided beard
2. torso: a leather apron over a red robe, chains across the chest
3. upper arm (pointing down): sooty arm
4. upper arm (mirror of 3)
5. hand: a heavy glove, closed fist
6. hand (mirror of 5)
7. a small hammer
```

### E-5 巡回兵
→ `ArtSource/raw/enemy_parts/c8_patrol_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a sand-colored turban with a face veil
2. torso: a light sand armor with a red sash and a bell
3. upper arm (pointing down): sleeve with a bracer
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a small bell
```

### E-6 砂漠の狩人
→ `ArtSource/raw/enemy_parts/c8_desert_hunter_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a hooded desert scarf with goggles
2. torso: a sand cloak with chakram holsters
3. upper arm (pointing down): wrapped sleeve
4. upper arm (mirror of 3)
5. hand: a wrapped hand, closed
6. hand (mirror of 5)
7. a water skin
```

### E-7 町の人（人間）
→ `ArtSource/raw/enemy_parts/c8_townsman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a simple head wrap
2. torso: a plain tunic over a trained body with a red sash
3. upper arm (pointing down): bare arm
4. upper arm (mirror of 3)
5. hand: a wrapped fist
6. hand (mirror of 5)
7. a basket
```

### E-8 町の人（ドワーフ）
→ `ArtSource/raw/enemy_parts/c8_town_dwarf_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a cloth cap, a braided beard
2. torso: a work tunic with a red sash
3. upper arm (pointing down): thick bare arm
4. upper arm (mirror of 3)
5. hand: a thick fist
6. hand (mirror of 5)
7. a small toolbag
```

### E-9 血の司祭
→ `ArtSource/raw/enemy_parts/c8_blood_priest_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a red hood with a blood-drop emblem
2. torso: a deep red priest robe with gold trim
3. upper arm (pointing down): red sleeve
4. upper arm (mirror of 3)
5. hand: a red glove, closed fist
6. hand (mirror of 5)
7. a small chalice
```

### E-10 血の司教
→ `ArtSource/raw/enemy_parts/c8_blood_bishop_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a tall red mitre with a blood-drop
2. torso: a heavy red and black bishop robe
3. upper arm (pointing down): wide sleeve
4. upper arm (mirror of 3)
5. hand: a red glove, closed fist
6. hand (mirror of 5)
7. a censer with red smoke
```

### E-11 血の祈り手
→ `ArtSource/raw/enemy_parts/c8_blood_supplicant_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a red veil, a braided beard
2. torso: a red robe with blood-stained bandages
3. upper arm (pointing down): bandaged arm
4. upper arm (mirror of 3)
5. hand: a bandaged fist
6. hand (mirror of 5)
7. a ritual knife sheath
```

### E-12 武神の巫女
→ `ArtSource/raw/enemy_parts/c8_war_shrine_maiden_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair with a golden sun crown
2. torso: a white and red shrine robe with gold sun patterns
3. upper arm (pointing down): flowing sleeve
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. a golden bell
```

### E-13 不眠の行者
→ `ArtSource/raw/enemy_parts/c8_sleepless_ascetic_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a gaunt shaved head with wide-open black hole and dark rings
2. torso: a thin ragged robe with a lit candle on the shoulder
3. upper arm (pointing down): thin arm
4. upper arm (mirror of 3)
5. hand: a thin hand, closed fist
6. hand (mirror of 5)
7. a candle
```

### E-14 救済の尼僧
→ `ArtSource/raw/enemy_parts/c8_salvation_nun_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white veil, a short braided beard
2. torso: a white nun robe with a gold hand emblem
3. upper arm (pointing down): white sleeve
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. a bandage roll
```

## 4. 中ボス・ボスの部品（3人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-15 中ボス：修練院の長
→ `ArtSource/raw/enemy_parts/c8_training_head_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies. The huge head of the training temple, larger and more decorated.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a great bone crown helmet, a long white braided beard
2. torso: heavy gold and red armor with giant bones
3. upper arm (pointing down): massive arm with bone plates
4. upper arm (mirror of 3)
5. hand: a huge gauntlet, closed fist
6. hand (mirror of 5)
7. a big bone relic
```

### E-16 中ボス：枢機卿
→ `ArtSource/raw/enemy_parts/c8_cardinal_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies. A tall, stern cardinal, more decorated.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a red cardinal hat with a gold sun
2. torso: a long red and gold cardinal robe with a large sun emblem
3. upper arm (pointing down): wide red sleeve
4. upper arm (mirror of 3)
5. hand: a gold-ringed glove, closed fist
6. hand (mirror of 5)
7. a blood-red chalice
```

### E-17 ボス：教皇
→ `ArtSource/raw/enemy_parts/c8_pope_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies. The pope of the war god: a towering, extremely muscular figure in holy vestments, the strongest of all.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a tall golden papal crown with a sun, a stern presence
2. torso: massive bare muscular chest under a white and gold open vestment
3. upper arm (pointing down): huge muscular arm with gold bands
4. upper arm (mirror of 3)
5. hand: a huge golden gauntlet, closed fist
6. hand (mirror of 5)
7. prayer beads of gold
```

## 5. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 砂地（1面）・下地（L1）
→ `ArtSource/raw/ground/ch8_sand_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Desert sand with scattered flat stones near a rock gate, even so it tiles without visible seams.
```

### 砂地（1面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch8_sand_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: rippled sand, flat stones, dry grass, footprints.
Middle row: 4 tufts: a desert shrub, a rock, a sand drift, a cactus-like plant.
Bottom row: 6 details: a bone, a bell, a coin, a broken pot shard, a pebble, a crack.
```

### 岩場（2・4・9面）・下地（L1）
→ `ArtSource/raw/ground/ch8_rocks_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Red-brown rocky ground with cracks, even so it tiles without visible seams.
```

### 岩場（2・4・9面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch8_rocks_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: red rock, gravel, cracked stone, red spring water.
Middle row: 4 tufts: a boulder, a dry bush, a rock spire base, a pile of stones.
Bottom row: 6 details: a pebble, a bone, a prayer bead, a feather, a blood drop, a crack.
```

### 荒野（3・7面）・下地（L1）
→ `ArtSource/raw/ground/ch8_wasteland_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Cracked dry wasteland earth under harsh sun, even so it tiles without visible seams.
```

### 荒野（3・7面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch8_wasteland_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: cracked earth, dust, sun-bleached stone, giant bone fragment.
Middle row: 4 tufts: a dead shrub, a skull of a beast, a stone marker, a sand drift.
Bottom row: 6 details: a pebble, a bone, a feather, a broken bell, a coin, a crack.
```

### 町（5・6面）・下地（L1）
→ `ArtSource/raw/ground/ch8_town_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Sun-dried brick streets of a desert town, even so it tiles without visible seams.
```

### 町（5・6面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch8_town_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: brick paving, sand on bricks, shade under awning, training mat.
Middle row: 4 tufts: a clay pot, a pile of bricks, a water jar, a training dummy base.
Bottom row: 6 details: a date fruit, a coin, a bead, a cloth scrap, a nail, a crack.
```

### 大聖堂（8・10〜12面）・下地（L1）
→ `ArtSource/raw/ground/ch8_cathedral_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
White stone cathedral floor with gold sun patterns, even so it tiles without visible seams.
```

### 大聖堂（8・10〜12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch8_cathedral_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: gold sun mosaic, white marble, red carpet, candle light.
Middle row: 4 tufts: a candle stand base, a chalice altar base, a broken statue piece, a prayer cushion.
Bottom row: 6 details: a gold coin, a bead, a petal, a blood drop, a gem, a crack.
```

## 6. 地上物（5枚）
### 砂地の地上物
→ `ArtSource/raw/objects/ch8_sand_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a desert border: 1. a rock-carved border gate (big), 2. a sandstone pillar, 3. a camel-like cart, 4. a stone sign (no text), 5. a desert shrub, 6. a boulder, 7. a water well.
```

### 岩場の地上物
→ `ArtSource/raw/objects/ch8_rocks_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a rocky desert: 1. a red rock spire (big), 2. a cave entrance, 3. a boulder, 4. a red spring pool, 5. a prayer flag pole, 6. a dead tree, 7. stacked stones.
```

### 荒野の地上物
→ `ArtSource/raw/objects/ch8_wasteland_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a holy wasteland: 1. a giant beast skeleton rib cage (big), 2. a giant skull, 3. a stone pilgrimage marker, 4. a warning bell tower, 5. a dead shrub, 6. a stone altar, 7. a broken pillar.
```

### 町の地上物
→ `ArtSource/raw/objects/ch8_town_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a desert temple town: 1. a sun-dried brick house (big), 2. a market awning, 3. a forge and anvil, 4. a training dummy, 5. a water jar stack, 6. a palm tree, 7. a stone bench.
```

### 大聖堂の地上物
→ `ArtSource/raw/objects/ch8_cathedral_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a war god cathedral: 1. a giant war god statue (big), 2. a tall candle stand, 3. a chalice altar, 4. a gold pillar, 5. a red banner with a sun, 6. a prayer bench, 7. a brazier.
```

## 7. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch8/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a bronze warning bell hanging in a stone frame (intact), 2. the same bell cracked and fallen,
3. a stone chalice altar with a red glowing chalice (intact), 4. the same altar shattered.
Row 2 (skill and weapon effects): 5. a ground crack glowing red, 6. a red blood mist cloud, 7. a giant golden fist of light.
Row 3 (small item icons, about 48x48 pixels each):
8. Blood Chalice: a gold chalice filled with glowing red, 9. War God's Beads: gold prayer beads with a red sun bead.
```

## 8. 立ち絵（1枚。タップ詳細・図鑑で黒塗りで出す）
### 教皇
→ `ArtSource/raw/story/pope_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The pope of a war god religion: a towering, extremely muscular man in a white and gold open vestment, a tall golden papal crown with a sun, huge golden gauntlets, standing before a giant war god statue. Stern, overwhelming, righteous presence.
```

## 9. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch8.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a harsh desert theocracy of red rocks and sand under a blazing sun.
South: a rock-carved border gate in sandstone mountains.
South-west: a dry red canyon and a pilgrimage road with stone markers.
West: a temple of training on a rocky mountain.
Center: a sun-dried brick town with forges.
East: a sacred valley of giant beast skeletons.
North-east: a red spring in a rocky cave.
North: a huge white and gold cathedral with a giant war god statue.
A faint winding path connects them. Harsh, holy atmosphere: sand gold, rock red, white stone, blood red.
```

## 10. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch8_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch8_sand_gate`：Scene: a border gate carved into sandstone mountains.
2. `ch8_dry_canyon`：Scene: a dry red rock canyon road.
3. `ch8_pilgrim_road`（生き残る）：Scene: a pilgrimage road with stone markers in a sandstorm.
4. `ch8_training_temple`（中ボス：修練院の長）：Scene: a training temple built on a rocky mountain.
5. `ch8_rock_town`：Scene: a sun-dried brick town with awnings.
6. `ch8_forge_grounds`：Scene: temple forges and anvils with chains.
7. `ch8_bone_valley`（警鐘を壊す）：Scene: a sacred valley of giant beast skeletons with warning bells.
8. `ch8_cathedral_court`（中ボス：枢機卿）：Scene: a wide white stone cathedral forecourt.
9. `ch8_blood_spring`：Scene: a red spring in a rocky cave.
10. `ch8_chalice_hall`（聖杯の台を壊す）：Scene: a cave hall lined with chalice altars glowing red.
11. `ch8_cathedral_corridor`：Scene: a cathedral corridor lined with war god statues.
12. `ch8_war_god_hall`（ボス：教皇）：Scene: a grand hall before a giant war god statue.

