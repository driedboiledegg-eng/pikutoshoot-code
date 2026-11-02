# 7章（流刑の島）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER7_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

---

## 1. 武器（7個・1枚）
### 武器
→ `ArtSource/raw/ch7/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 7 weapons in one row, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Weapons of a harsh island of exiles and warrior tribes: wood, bone, stone, obsidian, feathers, rope, tribal paint:
1. demon-thorn club: a heavy wooden club studded with sharp black thorns and bone spikes
2. sling: a braided leather sling with a round stone in the pouch
3. mighty bow: a huge recurve war bow of dark wood and horn, very thick string
4. poison blowgun: a long bamboo blowgun with a small green-tipped dart
5. obsidian blood sword: a wooden sword lined with sharp black obsidian blades, glowing faint red
6. beast-bone hex shield: a round shield made from a huge animal skull painted with glowing purple curse marks
7. foresight twin blades: two light curved blades with feather tassels, one pointing up and one slightly crossed
```

## 2. スキルのアイコン（9個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch7/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 9 icons in two rows, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Poison Mist: a green toxic cloud with a skull-shaped swirl
2. Prison: a circle of iron bars rising from the ground
3. Ink Veil: a black ink cloud stopping arrows
4. Lava Pool: glowing lava bubbling in a ring
5. Execution Ground: a circle with a heavy axe falling
6. Mimicry: a lizard fading into the background pattern
7. Swallow Whole: huge crocodile jaws closing
8. Deadly Swamp: a purple swamp spreading with bubbles
9. Table of Equals: a round stone table with two seats facing each other and a balanced scale
```

## 3. 敵の部品（島の戦士・囚人）（8人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 棍棒の戦士
→ `ArtSource/raw/enemy_parts/c7_club_warrior_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a warrior of a harsh exile island tribe: tribal paint, bone and feather ornaments, rough leather, woven fiber.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a mane of wild hair with a bone headdress
2. torso: a bare chest with red tribal paint and a fur loincloth belt
3. upper arm (pointing down): muscular arm with bone bracelets
4. upper arm (mirror of 3)
5. hand: a wrapped fist
6. hand (mirror of 5)
7. a bone trophy
```

### E-2 投石の戦士
→ `ArtSource/raw/enemy_parts/c7_slinger_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a warrior of a harsh exile island tribe: tribal paint, bone and feather ornaments, rough leather, woven fiber.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a feather headband and braided hair
2. torso: a woven fiber vest with a pouch of stones
3. upper arm (pointing down): lean arm with paint lines
4. upper arm (mirror of 3)
5. hand: a wrapped hand, closed
6. hand (mirror of 5)
7. a pouch of round stones
```

### E-3 剛弓の戦士
→ `ArtSource/raw/enemy_parts/c7_mighty_archer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed as a warrior of a harsh exile island tribe: tribal paint, bone and feather ornaments, rough leather, woven fiber.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair with eagle feathers
2. torso: a leather chest guard with claw marks
3. upper arm (pointing down): strong arm with a bone arm guard
4. upper arm (mirror of 3)
5. hand: a leather glove, closed fist
6. hand (mirror of 5)
7. a quiver of long arrows
```

### E-4 吹き矢の狩人
→ `ArtSource/raw/enemy_parts/c7_blowgun_hunter_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a warrior of a harsh exile island tribe: tribal paint, bone and feather ornaments, rough leather, woven fiber.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a leaf mask headpiece with green paint
2. torso: a camouflage leaf cloak
3. upper arm (pointing down): thin arm with green paint
4. upper arm (mirror of 3)
5. hand: a wrapped hand, closed
6. hand (mirror of 5)
7. a pouch of darts
```

### E-5 黒曜の剣士
→ `ArtSource/raw/enemy_parts/c7_obsidian_swordsman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a warrior of a harsh exile island tribe: tribal paint, bone and feather ornaments, rough leather, woven fiber.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a black obsidian-studded headband, red paint
2. torso: a black leather harness with obsidian plates
3. upper arm (pointing down): arm with red blood-like paint
4. upper arm (mirror of 3)
5. hand: a wrapped fist
6. hand (mirror of 5)
7. an obsidian shard pendant
```

### E-6 骨盾の呪い師
→ `ArtSource/raw/enemy_parts/c7_hex_shaman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a warrior of a harsh exile island tribe: tribal paint, bone and feather ornaments, rough leather, woven fiber.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a horned skull mask headpiece, braided beard with beads
2. torso: a robe of furs covered with curse charms
3. upper arm (pointing down): arm with purple curse marks
4. upper arm (mirror of 3)
5. hand: a bony glove, closed fist
6. hand (mirror of 5)
7. a bundle of curse charms
```

### E-7 牢番の囚人
→ `ArtSource/raw/enemy_parts/c7_prison_warden_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a prisoner of an exile island: rough grey prison clothes, broken iron shackles still on the limbs.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a shaved head with an iron collar
2. torso: grey prison clothes with a big ring of jail keys
3. upper arm (pointing down): arm with a broken shackle
4. upper arm (mirror of 3)
5. hand: a rough hand, closed fist
6. hand (mirror of 5)
7. a ring of jail keys
```

### E-8 首切り役人の囚人
→ `ArtSource/raw/enemy_parts/c7_executioner_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a prisoner of an exile island: rough grey prison clothes, broken iron shackles still on the limbs.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a black executioner's hood, braided beard showing below
2. torso: a bare chest with a leather apron and chains
3. upper arm (pointing down): huge arm with a broken shackle
4. upper arm (mirror of 3)
5. hand: a thick hand, closed fist
6. hand (mirror of 5)
7. a heavy broken iron shackle
```

## 4. 原生生物（雑魚）（4体・1体1枚）
### F-1 毒沼の蛙（毒霧）
→ `ArtSource/raw/enemy_parts/c7_poison_frog_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a large warty swamp frog with bright purple and green warning colors.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. poison sac
```

### F-2 墨吐きの大蛸（墨の帳）
→ `ArtSource/raw/enemy_parts/c7_ink_octopus_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a big dark purple octopus crawling on land, ink dripping.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. tentacle 1
4. tentacle 2
5. tentacle 3
6. tentacle 4
7. ink sac
```

### F-3 火山とかげ（溶岩溜まり）
→ `ArtSource/raw/enemy_parts/c7_volcano_lizard_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a lizard with black rocky scales and glowing lava cracks.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. glowing tail
```

### F-4 擬態とかげ（擬態）
→ `ArtSource/raw/enemy_parts/c7_mimic_lizard_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a chameleon-like lizard whose skin copies the jungle leaves, half transparent at the edges.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. curled tail
```

## 5. 中ボス（原生生物・大きい絵）（2体・1体1枚）
### G-1 中ボス：大顎の主
→ `ArtSource/raw/enemy_parts/c7_great_jaw_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: a gigantic ancient crocodile with a huge jaw full of jagged teeth, armored back plates covered with moss.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head with huge open jaws
2. armored body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. massive tail
```

### G-2 中ボス：毒沼の女王
→ `ArtSource/raw/enemy_parts/c7_swamp_queen_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, a huge majestic creature (not cute, no big shiny eyes), detailed, muted natural colors.
Viewed from high above at a steep angle: the creature moves straight toward the viewer, its face looking up at the viewer, the back seen from above, limbs sticking out at the sides. It is drawn much larger than a normal enemy.
Top row (centered): the fully assembled creature: a gigantic serpent queen of the poison swamp, purple scales, a crown-like crest, dripping venom.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head with a crest
2. upper coil
3. middle coil
4. lower coil
5. tail tip
6. venom fang
7. crest frill
```

## 6. ボスの部品（1人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-9 ボス：島のリーダー
→ `ArtSource/raw/enemy_parts/c7_island_leader_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
The clever leader of the exile island, a negotiator rather than a brute: light practical clothes, a feathered cloak, many trade tokens from other continents.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: neat hair with a single long feather and a thin gold circlet
2. torso: a light leather coat with a feathered mantle and trade tokens
3. upper arm (pointing down): light sleeve with a bracer
4. upper arm (mirror of 3)
5. hand: a fingerless glove, closed fist
6. hand (mirror of 5)
7. a pouch of foreign coins
```

## 7. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 浜（1面）・下地（L1）
→ `ArtSource/raw/ground/ch7_beach_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Black volcanic sand beach with driftwood and foam at the edges, even so it tiles without visible seams.
```

### 浜（1面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch7_beach_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: wet black sand, foam, pebble beach, tide pool.
Middle row: 4 tufts: driftwood, seaweed, a beached rowboat end, a broken shackle.
Bottom row: 6 details: a shell, a crab, a bone, a rope end, a stone, a crack.
```

### 密林（2・4面）・下地（L1）
→ `ArtSource/raw/ground/ch7_jungle_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Dense jungle floor of giant fern leaves, roots and moss, even so it tiles without visible seams.
```

### 密林（2・4面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch7_jungle_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: moss, mud, fallen leaves, root tangle.
Middle row: 4 tufts: a fern, a mushroom cluster, a vine, a jungle flower.
Bottom row: 6 details: a beetle, a feather, a bone, a fruit, a stone, a crack.
```

### 毒沼（3・8面）・下地（L1）
→ `ArtSource/raw/ground/ch7_swamp_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Purple toxic swamp mud with bubbles and dead twigs, even so it tiles without visible seams.
```

### 毒沼（3・8面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch7_swamp_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: purple mud, toxic water, cracked dry mud, green slime.
Middle row: 4 tufts: a dead twig, swamp reeds, a toxic mushroom, a bubbling vent.
Bottom row: 6 details: a skull, a bubble, a bone, a dead leaf, a slime drop, a crack.
```

### 火山（6・7面）・下地（L1）
→ `ArtSource/raw/ground/ch7_volcano_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Black volcanic rock ground with thin glowing lava cracks and obsidian shards, even so it tiles without visible seams.
```

### 火山（6・7面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch7_volcano_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: lava crack, cooled black rock, ash, obsidian field.
Middle row: 4 tufts: a smoking vent, an obsidian cluster, a charred tree stump, a sulfur crystal.
Bottom row: 6 details: an ember, an obsidian shard, a bone, ash pile, a stone, a crack.
```

### 集落（5・9〜12面）・下地（L1）
→ `ArtSource/raw/ground/ch7_village_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Packed earth of a tribal village with stones and wooden stakes, even so it tiles without visible seams.
```

### 集落（5・9〜12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch7_village_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: packed earth, stone circle, campfire ash, quarry gravel.
Middle row: 4 tufts: a wooden stake, a pile of stones, a clay pot, a drum.
Bottom row: 6 details: a feather, a bead, a broken chain link, a bone, a stone tool, a crack.
```

## 8. 地上物（5枚）
### 浜の地上物
→ `ArtSource/raw/objects/ch7_beach_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for an exile island beach: 1. a wrecked exile ship (big), 2. driftwood, 3. a black rock, 4. a palm tree, 5. an iron cage, 6. a broken anchor, 7. a crate.
```

### 密林の地上物
→ `ArtSource/raw/objects/ch7_jungle_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a jungle: 1. a giant fern, 2. a huge tree with roots (big), 3. hanging vines, 4. a mossy rock, 5. a carnivorous plant, 6. a fallen log, 7. a bush.
```

### 毒沼の地上物
→ `ArtSource/raw/objects/ch7_swamp_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a poison swamp: 1. a dead twisted tree (big), 2. a toxic vent (intact), 3. swamp reeds, 4. a sunken totem, 5. a giant mushroom, 6. bones in mud, 7. a rotten log.
```

### 火山の地上物
→ `ArtSource/raw/objects/ch7_volcano_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a volcano foothill: 1. a smoking vent, 2. an obsidian spire (big), 3. a lava rock, 4. a charred tree, 5. a beacon tower made of wood, 6. a boulder, 7. a sulfur rock.
```

### 集落の地上物
→ `ArtSource/raw/objects/ch7_village_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a warrior tribe village and prison ruins: 1. a carved totem pole (big), 2. a straw hut, 3. a watchtower, 4. a big drum, 5. a broken prison wall, 6. a quarry stone block, 7. a round stone negotiation table.
```

## 9. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch7/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a toxic swamp vent puffing purple gas (intact), 2. the same vent collapsed,
3. a wooden signal beacon tower with a fire (intact), 4. the same beacon broken and smoking.
Row 2 (skill effects): 5. a circle of iron prison bars, 6. a black ink cloud, 7. a glowing lava pool ring, 8. a heavy executioner's axe stuck in the ground.
Row 3 (small item icons, about 48x48 pixels each):
9. Prisoner's Shackle: a broken iron shackle with a chain, 10. Venom Fang: a big curved purple fang.
```

## 10. 立ち絵（1枚。タップ詳細・図鑑で黒塗りで出す）
### 島のリーダー
→ `ArtSource/raw/story/island_leader_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The clever leader of an exile island: a lean man with a single long feather in neat hair, a thin gold circlet, a feathered cloak over light leather, trade tokens from many lands, holding two light curved blades loosely, a round stone table behind him. Calm, sharp, negotiating smile.
```

## 11. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch7.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a harsh volcanic island in a stormy dark sea, where exiles were sent.
South: a black sand beach with a wrecked exile ship.
South-west: a dense jungle with a big muddy river.
Center: a warrior tribe village with a watchtower and totems.
West: a purple poison swamp with dead trees.
East: black obsidian cliffs and a smoking volcano with lava rivers.
North: ruins of a stone prison and a quarry, and in the center of the island a plaza with a big round stone table.
A faint winding path connects them. Harsh, wild atmosphere: black sand, jungle green, poison purple, lava orange.
```

## 12. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch7_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch7_exile_beach`：Scene: a black sand beach with a wrecked exile ship and broken shackles.
2. `ch7_jungle_edge`：Scene: the edge of a jungle of giant ferns and huge trees.
3. `ch7_miasma_marsh`（噴き出し口を壊す）：Scene: a misty marsh with purple toxic vents puffing gas.
4. `ch7_great_jaw_river`（中ボス：大顎の主）：Scene: a wide muddy jungle river with huge crocodile tracks.
5. `ch7_warrior_village`：Scene: a tribal warrior village with a wooden fence and a watchtower.
6. `ch7_obsidian_cliff`：Scene: black glittering obsidian cliffs above a dark sea.
7. `ch7_volcano_foot`（狼煙台を壊す）：Scene: a volcano foothill with lava rivers and wooden beacon towers.
8. `ch7_deep_swamp`（中ボス：毒沼の女王）：Scene: a deep purple poison swamp with dead twisted trees.
9. `ch7_prison_quarry`：Scene: a stone quarry with chains and stone blocks worked by prisoners.
10. `ch7_prison_ruins`（生き残る）：Scene: ruined stone prison walls with broken cells.
11. `ch7_chief_plaza`：Scene: a plaza of carved totem poles.
12. `ch7_table_of_equals`（ボス：島のリーダー）：Scene: a huge round stone table at the center of the island under a stormy sky.

