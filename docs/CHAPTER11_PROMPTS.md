# 11章（大戦跡地）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER11_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

---

## 1. 武器（6個・1枚）
### 武器
→ `ArtSource/raw/ch11/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 6 weapons in one row, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Weapons of an ancient great war: rusted steel, old stone, ghostly pale cyan light, faded heroic emblems:
1. unyielding spirit spear: an old rusted spear wrapped in pale cyan ghostly light
2. heroic spirit holy shield: an ancient round holy shield with a faded emblem, glowing pale cyan
3. chancellor's scepter: a royal scepter of black and gold with a crown top and a blood-red gem, faint purple aura
4. hero's round shield: a round shield of white steel with a gold rim and a sunburst emblem, made for throwing
5. sealing stone pillar: a cracked stone pillar carved with sealing runes and broken chains, used as a weapon
6. heroic elf leaf bow: an elegant ancient bow shaped like leaves, glowing green with floating leaves
```

## 2. スキルのアイコン（6個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch11/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 6 icons in two rows, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Soldiers of the Dead: skeleton hands rising from the ground with purple light
2. Curse: a dark purple mark jumping from one figure to another
3. Weakness: a broken sword with a downward arrow
4. Requiem Bell: a cracked bell ringing with ghostly waves
5. Blessing of Heroic Spirits: a pale cyan ghost rising from a fallen body
6. March of the Dead: an army of skeletons marching with purple light
```

## 3. 敵の部品（英霊＝水色の光をまとった骸骨）（10人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 英霊の槍兵
→ `ArtSource/raw/enemy_parts/c11_spirit_spearman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a skull with a dented old open helmet
2. torso: rusted chain mail and a torn tabard over the rib cage
3. upper arm (pointing down): bony arm with a rusted bracer
4. upper arm (mirror of 3)
5. hand: a bony hand, closed
6. hand (mirror of 5)
7. a rusted belt buckle
```

### E-2 英霊の聖騎士
→ `ArtSource/raw/enemy_parts/c11_spirit_paladin_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a skull in an old crested great helm
2. torso: faded holy plate armor over the rib cage
3. upper arm (pointing down): bony arm with plate
4. upper arm (mirror of 3)
5. hand: a bony gauntlet, closed
6. hand (mirror of 5)
7. a faded holy symbol
```

### E-3 英霊の弓兵
→ `ArtSource/raw/enemy_parts/c11_spirit_archer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a slender skeleton of an ancient elf warrior wrapped in a soft pale cyan ghostly glow: long thin bones, dark empty eye sockets, long pointed bone ears, old leaf-shaped ornaments and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a slender skull with long bone ears and a leaf circlet
2. torso: an old torn green cloak and quiver over the ribs
3. upper arm (pointing down): thin bony arm with a leather bracer
4. upper arm (mirror of 3)
5. hand: a thin bony hand, closed
6. hand (mirror of 5)
7. a leaf-shaped clasp
```

### E-4 英霊の重装兵
→ `ArtSource/raw/enemy_parts/c11_spirit_heavy_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stout, thick-boned skeleton of an ancient dwarf warrior wrapped in a soft pale cyan ghostly glow: dark empty eye sockets, remnants of a braided beard tied with rusted rings, old heavy armor from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a stout skull in a heavy horned helmet, beard remnants with rings
2. torso: thick old plate armor over the ribs
3. upper arm (pointing down): thick bony arm with plate
4. upper arm (mirror of 3)
5. hand: a thick bony gauntlet, closed
6. hand (mirror of 5)
7. a rusted ring of keys
```

### E-5 英霊の魔術師
→ `ArtSource/raw/enemy_parts/c11_spirit_mage_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a skull in an old pointed wizard hood
2. torso: a tattered ancient robe with faded runes
3. upper arm (pointing down): bony arm in a torn sleeve
4. upper arm (mirror of 3)
5. hand: a bony hand, closed
6. hand (mirror of 5)
7. an old cracked crystal
```

### E-6 墓守の英霊
→ `ArtSource/raw/enemy_parts/c11_spirit_gravekeeper_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stout, thick-boned skeleton of an ancient dwarf warrior wrapped in a soft pale cyan ghostly glow: dark empty eye sockets, remnants of a braided beard tied with rusted rings, old heavy armor from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a stout skull with a hooded cowl, beard remnants
2. torso: a ragged gravekeeper's coat with a lantern hook
3. upper arm (pointing down): thick bony arm
4. upper arm (mirror of 3)
5. hand: a thick bony hand, closed
6. hand (mirror of 5)
7. a small lantern
```

### E-7 呪術の亡霊
→ `ArtSource/raw/enemy_parts/c11_spirit_hexer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a slender skeleton of an ancient elf warrior wrapped in a soft pale cyan ghostly glow: long thin bones, dark empty eye sockets, long pointed bone ears, old leaf-shaped ornaments and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a slender skull with long bone ears and a dark veil
2. torso: a tattered dark robe with curse marks
3. upper arm (pointing down): thin bony arm with curse bands
4. upper arm (mirror of 3)
5. hand: a thin bony hand, closed
6. hand (mirror of 5)
7. a curse doll
```

### E-8 怨霊
→ `ArtSource/raw/enemy_parts/c11_spirit_wraith_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a cracked skull with a torn hood
2. torso: shredded rags hanging on the ribs
3. upper arm (pointing down): bony arm with shreds
4. upper arm (mirror of 3)
5. hand: a clawed bony hand, closed
6. hand (mirror of 5)
7. a broken locket
```

### E-9 鐘撞きの英霊
→ `ArtSource/raw/enemy_parts/c11_spirit_bellringer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stout, thick-boned skeleton of an ancient dwarf warrior wrapped in a soft pale cyan ghostly glow: dark empty eye sockets, remnants of a braided beard tied with rusted rings, old heavy armor from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a stout skull with a bell-shaped hat, beard remnants
2. torso: an old monk-like robe with a rope belt
3. upper arm (pointing down): thick bony arm
4. upper arm (mirror of 3)
5. hand: a thick bony hand, closed
6. hand (mirror of 5)
7. a small bell
```

### E-10 英霊の祈り手
→ `ArtSource/raw/enemy_parts/c11_spirit_prayer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a slender skeleton of an ancient elf warrior wrapped in a soft pale cyan ghostly glow: long thin bones, dark empty eye sockets, long pointed bone ears, old leaf-shaped ornaments and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a slender skull with long bone ears and a white veil
2. torso: a faded white prayer robe
3. upper arm (pointing down): thin bony arm
4. upper arm (mirror of 3)
5. hand: a thin bony hand, closed
6. hand (mirror of 5)
7. prayer beads
```

## 4. 中ボス・三英傑の部品（水色の光をまとった骸骨）（6人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-11 中ボス：英霊の将軍
→ `ArtSource/raw/enemy_parts/c11_spirit_general_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.
A towering general of the great war, larger and more decorated.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a skull in a grand crested general's helm
2. torso: ornate old general's armor with a torn cape
3. upper arm (pointing down): bony arm with ornate plate
4. upper arm (mirror of 3)
5. hand: a bony gauntlet, closed
6. hand (mirror of 5)
7. a general's medal
```

### E-12 中ボス：英霊の旗手
→ `ArtSource/raw/enemy_parts/c11_spirit_bannerman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.

Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a skull with a plumed helmet
2. torso: old armor with a banner harness on the back
3. upper arm (pointing down): bony arm
4. upper arm (mirror of 3)
5. hand: a bony hand, closed
6. hand (mirror of 5)
7. a small horn
```

### E-13 中ボス：大戦の大魔導士
→ `ArtSource/raw/enemy_parts/c11_spirit_archmage_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.
A legendary archmage of the great war, larger and more decorated.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a skull in a tall starry wizard hat
2. torso: a grand tattered star robe with glowing runes
3. upper arm (pointing down): bony arm in a wide sleeve
4. upper arm (mirror of 3)
5. hand: a bony hand with rings, closed
6. hand (mirror of 5)
7. a floating spellbook charm
```

### E-14 ボス戦：勇者（三英傑）
→ `ArtSource/raw/enemy_parts/c11_spirit_hero_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a skeleton of an ancient warrior wrapped in a soft pale cyan ghostly glow: bare bones with dark empty eye sockets, wearing old rusted armor and torn cloth from a war long ago.
The legendary human hero who sealed the demon lord long ago, the ancestor of the final boss.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a skull with a heroic winged circlet
2. torso: faded white and gold hero armor with a sunburst emblem and a torn blue cape
3. upper arm (pointing down): bony arm with a gold bracer
4. upper arm (mirror of 3)
5. hand: a bony gauntlet, closed
6. hand (mirror of 5)
7. a faded sun charm
```

### E-15 ボス戦：豪傑のドワーフ（三英傑）
→ `ArtSource/raw/enemy_parts/c11_spirit_dwarf_hero_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stout, thick-boned skeleton of an ancient dwarf warrior wrapped in a soft pale cyan ghostly glow: dark empty eye sockets, remnants of a braided beard tied with rusted rings, old heavy armor from a war long ago.
The legendary dwarf hero of the great war, very stout and mighty.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a stout skull in a massive crowned helmet, long beard remnants with gold rings
2. torso: massive old armor with sealing rune engravings
3. upper arm (pointing down): massive bony arm with plate
4. upper arm (mirror of 3)
5. hand: a massive bony gauntlet, closed
6. hand (mirror of 5)
7. a broken chain link
```

### E-16 ボス戦：英傑のエルフ（三英傑）
→ `ArtSource/raw/enemy_parts/c11_spirit_elf_hero_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a slender skeleton of an ancient elf warrior wrapped in a soft pale cyan ghostly glow: long thin bones, dark empty eye sockets, long pointed bone ears, old leaf-shaped ornaments and torn cloth from a war long ago.
The legendary elf hero of the great war, graceful.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a slender skull with long bone ears and a leaf crown
2. torso: an elegant old green and silver armor with leaf patterns
3. upper arm (pointing down): thin bony arm with a silver bracer
4. upper arm (mirror of 3)
5. hand: a thin bony hand, closed
6. hand (mirror of 5)
7. a leaf brooch
```

## 5. ボスの部品（生きた半魔族。骸骨にしない）（1人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-17 ボス：半魔族の宰相
→ `ArtSource/raw/enemy_parts/c11_chancellor_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Two short curved demon horns grow from the head.
The loyal chancellor of the royal kingdom (chapter 5), a half-demon necromancer: elegant dark noble clothes with the kingdom's colors, a purple necromantic aura.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: neat dark hair with short curved horns
2. torso: an elegant black and royal blue chancellor's coat with gold chains of office
3. upper arm (pointing down): dark sleeve with gold cuffs
4. upper arm (mirror of 3)
5. hand: a black glove, closed fist
6. hand (mirror of 5)
7. a small royal seal
```

## 6. 魂と骸骨の兵（2体・1体1枚）
### H-1 魂（倒れた英霊が残す光）
→ `ArtSource/raw/enemy_parts/c11_soul_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a small floating pale cyan soul flame with a faint skull shape.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. soul flame (bright)
2. soul flame (dim)
3. soul shattering into sparks
4. small spark
5. small spark
6. small spark
7. small spark
```

### H-2 骸骨の兵（死者の兵で起き上がる姿・紫の光）
→ `ArtSource/raw/enemy_parts/c11_skeleton_soldier_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a plain skeleton soldier wrapped in purple light (not cyan), rising from the ground.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. skull
2. rib cage
3. arm bone (left)
4. arm bone (right)
5. leg bone (left)
6. leg bone (right)
7. bony hand
```

## 7. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 戦跡の野（1・2・9面）・下地（L1）
→ `ArtSource/raw/ground/ch11_battlefield_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
An old battlefield of dead grass with rusted swords and armor pieces stuck in the ground, even so it tiles without visible seams.
```

### 戦跡の野（1・2・9面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch11_battlefield_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: dead grass, scorched earth, crater edge, ash.
Middle row: 4 tufts: a rusted sword stuck in the ground, a fallen helmet, a broken shield, a dead bush.
Bottom row: 6 details: a bone, an arrow, a rusted ring, a skull, a pebble, a crack.
```

### 砦（3・4・5面）・下地（L1）
→ `ArtSource/raw/ground/ch11_fort_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Ruined fort ground of earth and broken stone, with trenches and wooden stakes, even so it tiles without visible seams.
```

### 砦（3・4・5面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch11_fort_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: trench mud, broken stone, torn tent cloth, ash.
Middle row: 4 tufts: a wooden stake, a stone pile, a broken barrel, a torn flag.
Bottom row: 6 details: a bone, an arrow, a buckle, a skull, a nail, a crack.
```

### 墓地（6・10面）・下地（L1）
→ `ArtSource/raw/ground/ch11_graveyard_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Misty graveyard ground with cracked tombstones and dead grass, even so it tiles without visible seams.
```

### 墓地（6・10面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch11_graveyard_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: mist, dead grass, grave dirt, cracked stone path.
Middle row: 4 tufts: a small tombstone, a wilted flower, a candle, a dead bush.
Bottom row: 6 details: a bone, a skull, a candle stub, a ring, a petal, a crack.
```

### 廃墟（7・8面）・下地（L1）
→ `ArtSource/raw/ground/ch11_ruins_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Burned village ruins with collapsed houses and scorched earth, even so it tiles without visible seams.
```

### 廃墟（7・8面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch11_ruins_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: scorched earth, broken floorboards, rubble, ash.
Middle row: 4 tufts: a broken chair, a fallen beam, a burnt barrel, rubble pile.
Bottom row: 6 details: a broken cup, a doll, a nail, a bone, a pebble, a crack.
```

### 祭壇（11・12面）・下地（L1）
→ `ArtSource/raw/ground/ch11_altar_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Black stone altar floor with faint purple necromantic magic circles, even so it tiles without visible seams.
```

### 祭壇（11・12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch11_altar_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: purple magic circle, black stone, bone dust, candle light.
Middle row: 4 tufts: a candle cluster, a skull pile, a broken coffin lid, a black brazier base.
Bottom row: 6 details: a bone, a soul spark, a gem, a candle stub, a petal, a crack.
```

## 8. 地上物（5枚）
### 戦跡の野の地上物
→ `ArtSource/raw/objects/ch11_battlefield_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for an ancient battlefield: 1. a huge rusted greatsword stuck in the ground (big), 2. an empty suit of armor lying down, 3. a broken war banner, 4. a crater rock, 5. a dead tree, 6. a pile of shields, 7. a broken catapult.
```

### 砦の地上物
→ `ArtSource/raw/objects/ch11_fort_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a ruined fort: 1. a half-collapsed stone tower (big), 2. a torn command tent, 3. wooden stakes, 4. a broken wall, 5. a rusted cannon, 6. a weapon rack, 7. a lantern for calling the dead (intact).
```

### 墓地の地上物
→ `ArtSource/raw/objects/ch11_graveyard_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a misty graveyard: 1. a leaning bell tower with a cursed bell (big), 2. a tombstone, 3. a stone angel statue, 4. a dead tree, 5. an iron fence, 6. a crypt door, 7. candles.
```

### 廃墟の地上物
→ `ArtSource/raw/objects/ch11_ruins_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for burned village ruins: 1. a collapsed house (big), 2. a burnt well, 3. a broken fence, 4. a fallen cart, 5. a charred tree, 6. a broken magic tower base, 7. a barrier pillar (intact).
```

### 祭壇の地上物
→ `ArtSource/raw/objects/ch11_altar_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a necromantic altar of the great war: 1. a black stone altar with purple flames (big), 2. a stone coffin, 3. a skull pillar, 4. a black brazier, 5. a broken seal stone, 6. candles, 7. a hero statue with a broken sword.
```

## 9. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch11/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a lantern that calls the dead, glowing pale cyan (intact), 2. the same lantern broken,
3. a cursed bell glowing purple in a small frame (intact), 4. the same bell cracked and fallen,
5. a barrier pillar of the archmage glowing blue (intact), 6. the same pillar shattered.
Row 2 (effects): 7. a pale cyan soul flame, 8. a purple skeleton hand rising from the ground.
Row 3 (small item icon, about 48x48 pixels):
9. Heroic Spirit Medal: an old bronze medal glowing pale cyan.
```

## 10. 立ち絵（2枚。タップ詳細・図鑑で黒塗りで出す）
### 半魔族の宰相
→ `ArtSource/raw/story/chancellor_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
A half-demon chancellor of a royal kingdom: neat dark hair with short curved horns, an elegant black and royal blue coat with gold chains of office, holding a black and gold royal scepter with a blood-red gem, a purple necromantic aura and ghostly skeleton warriors behind him. Loyal, cold, determined expression.
```

### 勇者（三英傑）
→ `ArtSource/raw/story/ancient_hero_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The skeleton of a legendary human hero wrapped in pale cyan ghostly light: faded white and gold hero armor with a sunburst emblem, a torn blue cape, a heroic winged circlet on the skull, holding a round white shield, flanked by a stout dwarf skeleton and a slender elf skeleton. Noble, tragic atmosphere.
```

## 11. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch11.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is the ruined battlefield of an ancient great war where the hero sealed the demon lord, gloomy and grey.
South: a field of rusted swords and armor stuck in the ground, a plain of white bones.
West: a half-collapsed stone fort with trenches and a ruined general's camp.
Center: a misty graveyard, a burned village, and the ruins of a magic tower.
East: a huge crater battlefield and a leaning bell tower.
North: a hero's mausoleum and a black stone altar at the center of the great war.
A faint winding path connects them. Gloomy, sorrowful atmosphere: ash grey, rust brown, pale cyan ghost light, purple necromancy.
```

## 12. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch11_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch11_rusted_field`：Scene: a field of rusted swords and armor stuck in the ground.
2. `ch11_bone_plain`：Scene: a plain with white bones half buried.
3. `ch11_ruined_fort`（灯籠を壊す）：Scene: a half-collapsed stone fort with lanterns glowing pale cyan.
4. `ch11_general_camp`（中ボス：将軍と旗手）：Scene: a ruined war camp with torn tents and banners.
5. `ch11_old_trenches`：Scene: old earth trenches with wooden stakes.
6. `ch11_misty_graveyard`（生き残る）：Scene: a misty graveyard full of tombstones.
7. `ch11_ruined_village`：Scene: a burned village with collapsed houses.
8. `ch11_mage_tower_ruins`（中ボス：大魔導士）：Scene: the ruins of a collapsed magic tower with blue barrier pillars.
9. `ch11_sealing_battlefield`：Scene: a huge crater battlefield with countless fallen weapons.
10. `ch11_cursed_belfry`（鐘を壊す）：Scene: a leaning bell tower with cursed bells glowing purple.
11. `ch11_hero_mausoleum`：Scene: a mausoleum with stone coffins in rows.
12. `ch11_war_center_altar`（ボス：宰相と三英傑）：Scene: a black stone altar at the center of the great war, purple flames.

