# 10章（魔力の大陸）の生成プロンプト（2026-11-01。2026-11-02 に大陸と人工精霊を書き直した：朽ちた集落と魔力の森、人間のような体の人工精霊、白陽と褐羽）

計画は `docs/CHAPTER10_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります
- 武器（1）とスキルのアイコン（2）は 2026-11-01 の物のまま。3〜10 は 2026-11-02 に書き直した（生成したら `python3 Tools/import_chapter.py 10` で取り込み直す。地面のフォルダは ground_c10_forest などに変わる）

---

## 1. 武器（8個・1枚）
### 武器
→ `ArtSource/raw/ch10/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 8 weapons in two rows, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Weapons of artificial spirits on a continent of mana, themed on celestial bodies: crystal, light, blood-red glow, blue mana veins:
1. blood-mana greatsword: a greatsword with a crimson blade glowing with blue mana veins
2. blood chant grimoire: a red grimoire with glowing blood runes and a floating red orb
3. comet tail spear: a spear with a bright comet head and a long glowing tail
4. twin satellite orbs: two small glowing orbs orbiting a tiny planet core
5. azure sea trident: a deep blue trident with blood-red wave patterns
6. tilted ice ring: a large ring of ice tilted on its side, blood-red edges
7. gravity ring: a ring of floating rubble pieces orbiting a dark red core
8. solar greatsword: a radiant golden greatsword with a sun disc at the hilt and blood-red flames
```

## 2. スキルのアイコン（10個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch10/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 10 icons in two rows, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Magic Sword Flash: a glowing sword slashing in a line and back
2. Magic Bullet Downpour: a rain of glowing magic bolts falling in an area
3. Meteor Drop: a line of meteors falling one after another
4. Satellite Burst: three small orbs exploding in a ring
5. Mana Overload: a cracked crystal bursting with uncontrolled blue energy
6. Spirit Summon: a small fire spirit appearing from a magic circle
7. Blood to Mana: a blood drop turning into a blue mana orb in a cycle
8. Ebb and Flow: two halves of a circle, red and blue, swapping
9. Gravity Well: rubble and arrows pulled into a dark vortex
10. Noon Sunlight: a blazing sun at its zenith over burning ground
```

## 3. 敵の部品（人工精霊・研究者）（8人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。人工精霊は**人間のような体**（顔がある）で、天体の印と光る髪の先を持つ。

### E-1 剣の精霊兵
→ `ArtSource/raw/enemy_parts/c10_sword_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: meteor. A young spirit soldier with short dark red hair whose tips glow orange, a patched brown wool jacket with a torn red sash, red meteor markings on the cheeks.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a young face with short dark red hair glowing orange at the tips, red meteor markings on the cheeks
2. torso: a patched brown wool jacket with a torn red sash
3. upper arm (pointing down): a jacket sleeve with a glowing red line
4. upper arm (mirror of 3)
5. hand: a pale hand with glowing red markings, closed
6. hand (mirror of 5)
7. a small glowing meteor shard
```

### E-2 術の精霊
→ `ArtSource/raw/enemy_parts/c10_chant_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: a small star. A young spirit mage with long pale blue hair whose tips glow white, an old grey hooded robe with blue mended patches, star markings under the eyes, a floating blue rune near one hand.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a young face with long pale blue hair glowing white at the tips, star markings under the eyes, a grey hood
2. torso: an old grey robe with blue patches and a rope belt
3. upper arm (pointing down): a wide grey sleeve with a blue glow
4. upper arm (mirror of 3)
5. hand: a pale hand with a blue glowing palm, closed
6. hand (mirror of 5)
7. a small floating blue rune
```

### E-3 彗星の精霊
→ `ArtSource/raw/enemy_parts/c10_comet_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: comet. A quick spirit with a long white ponytail trailing like a comet tail glowing cyan at the end, a short patched travel cloak, a cyan comet marking on the forehead.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a young face with a long white ponytail glowing cyan at the end, a cyan comet marking on the forehead
2. torso: a short patched travel cloak over a worn tunic
3. upper arm (pointing down): a tunic sleeve with a cyan glowing band
4. upper arm (mirror of 3)
5. hand: a pale hand with cyan markings, closed
6. hand (mirror of 5)
7. a small comet charm on a string
```

### E-4 衛星の精霊
→ `ArtSource/raw/enemy_parts/c10_satellite_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: satellite (moonlet). A calm spirit with silver bob hair whose tips glow pale violet, a worn grey cardigan with wooden buttons, small orbiting dots of light marked on the cheeks, two tiny orbs floating near the shoulders.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a young face with silver bob hair glowing pale violet at the tips, small dot markings on the cheeks
2. torso: a worn grey cardigan with wooden buttons over a linen shirt
3. upper arm (pointing down): a cardigan sleeve with a violet glow
4. upper arm (mirror of 3)
5. hand: a pale hand with violet markings, closed
6. hand (mirror of 5)
7. a small orbiting orb of light
```

### E-5 血の術の精霊
→ `ArtSource/raw/enemy_parts/c10_blood_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: a red dwarf star. A spirit with dark hair whose tips glow deep red, a dark patched coat with red stitching, red glowing cracks on the neck, a bandaged arm.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a young face with dark hair glowing deep red at the tips, red cracks on the neck
2. torso: a dark patched coat with red stitching and a bandaged collar
3. upper arm (pointing down): a coat sleeve wrapped in bandages with a red glow
4. upper arm (mirror of 3)
5. hand: a pale hand with red glowing cracks, closed
6. hand (mirror of 5)
7. a small red blood crystal
```

### E-6 癒しの精霊
→ `ArtSource/raw/enemy_parts/c10_healing_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: a soft green star. A gentle spirit with wavy light brown hair whose tips glow soft green, a mended cream apron dress over a worn blouse, leaf-like green markings on the cheeks, a small glowing leaf.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a young face with wavy light brown hair glowing soft green at the tips, leaf markings on the cheeks
2. torso: a mended cream apron dress over a worn blouse
3. upper arm (pointing down): a blouse sleeve with a green glow
4. upper arm (mirror of 3)
5. hand: a pale hand with green markings, closed
6. hand (mirror of 5)
7. a small glowing leaf of light
```

### E-7 暴走の研究員
→ `ArtSource/raw/enemy_parts/c10_overload_researcher_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a former human researcher who stayed on the mana-flooded continent and was corrupted by its mana: gaunt, pale, dark rings under the eyes, cracked glowing veins on the skin, a tattered old coat over worn clothes, hair gone white at the ends.
This one is twitchy, with wild hair and cracked glowing blue veins creeping up the neck and face, a tattered white lab coat, glowing cracked crystals growing from one shoulder.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a gaunt face with wild hair, white at the ends, cracked glowing blue veins
2. torso: a tattered white lab coat over worn clothes, cracked crystals growing from one shoulder
3. upper arm (pointing down): a lab coat sleeve with glowing cracks
4. upper arm (mirror of 3)
5. hand: a gaunt hand with glowing blue cracks, closed
6. hand (mirror of 5)
7. a small cracked glowing crystal
```

### E-8 精霊の呼び手
→ `ArtSource/raw/enemy_parts/c10_spirit_caller_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a former human researcher who stayed on the mana-flooded continent and was corrupted by its mana: gaunt, pale, dark rings under the eyes, cracked glowing veins on the skin, a tattered old coat over worn clothes, hair gone white at the ends.
This one is a hooded, hunched figure with a dark tattered coat, a face half hidden, glowing violet veins, a glowing summoning crystal hanging from the belt.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a gaunt hooded face, half hidden, glowing violet veins
2. torso: a dark tattered coat with a rope belt
3. upper arm (pointing down): a coat sleeve with a violet glow
4. upper arm (mirror of 3)
5. hand: a gaunt hand with violet cracks, closed
6. hand (mirror of 5)
7. a small glowing summoning crystal on a cord
```

## 4. 中ボス・ボスの部品（惑星と太陽の精霊）（4人・1人1枚）
褐羽と白陽は、設定画（ベレー帽とチェックのジャンパースカート／クリーム色の上着と橙の襟）に合わせる。

### E-9 中ボス：海王星の精霊
→ `ArtSource/raw/enemy_parts/c10_neptune_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: Neptune. A tall, serious spirit with long deep blue hair whose tips glow sea-green, a worn navy long coat with white wave embroidery along the hem, wave markings under the eyes, a faint ring of water around the feet.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a serious face with long deep blue hair glowing sea-green at the tips, wave markings under the eyes
2. torso: a worn navy long coat with white wave embroidery
3. upper arm (pointing down): a navy coat sleeve with a sea-green glow
4. upper arm (mirror of 3)
5. hand: a pale hand with blue wave markings, closed
6. hand (mirror of 5)
7. a small wave charm
```

### E-10 中ボス：天王星の精霊
→ `ArtSource/raw/enemy_parts/c10_uranus_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: Uranus. A spirit who tilts the head sideways, pale cyan hair whose tips glow white-blue, a worn pale blue coat with a tilted ring of ice crystals around the waist, ice markings on the temples, frost on the shoulders.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a young face tilted slightly sideways, pale cyan hair glowing white-blue at the tips, ice markings on the temples
2. torso: a worn pale blue coat with a tilted ring of ice crystals around the waist
3. upper arm (pointing down): a pale blue sleeve with frost
4. upper arm (mirror of 3)
5. hand: a pale hand with ice markings, closed
6. hand (mirror of 5)
7. a small ice ring charm
```

### E-11 中ボス：褐羽（土星）
→ `ArtSource/raw/enemy_parts/c10_saturn_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: Saturn. Katsuha, a girl about 140cm with very long brown hair reaching past the knees, with orange and pale green strands, the tips glowing green; a brown beret with cross-stitch and buttons; a white blouse with a high collar and wide sleeves under a long brown plaid jumper skirt; brown boots. Calm, slightly worried expression. Four translucent pale green crystal swords float around her (draw them only in the assembled view, small, not in the hands).
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a girl's face with brown bangs, a brown beret with cross-stitch and buttons, hair falling at the sides
2. torso: a brown plaid jumper skirt over a white high-collar blouse, a cross-laced front, the long brown hair with orange and green strands flowing down the back
3. upper arm (pointing down): a wide white blouse sleeve with an orange pattern at the cuff
4. upper arm (mirror of 3)
5. hand: a small pale hand, closed
6. hand (mirror of 5)
7. a small translucent pale green crystal sword floating upright
```

### E-12 ボス：白陽（太陽）
→ `ArtSource/raw/enemy_parts/c10_sun_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit, a being halfway between a human and a spirit: a human-looking youth (teenage build, short) with pale skin, glowing celestial markings on the cheeks and the back of the hands, eyes with softly glowing pupils, and hair whose tips glow in the color of the motif. Clothes are old, patched garments salvaged from a ruined pre-war settlement (wool, linen, worn leather), not armor, not sci-fi. A faint aura of mana around the body.
Celestial motif: the sun. Hakuyo, the leader, a boy about 145cm with short tousled silver-white hair whose tips glow bright orange, sharp orange eyes, a sun marking on the forehead; a cream-white long jacket with wide sleeves and a bright orange lapel and a red-orange scarf tucked in, a dark high collar, a dark belt, long cream trousers fading to pink at the hem, dark shoes. Proud, hostile, radiant: a faint white-gold aura.
Top row (centered): the fully assembled character, standing, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a boy's face with short tousled silver-white hair glowing orange at the tips, sharp orange eyes, a sun marking on the forehead, a dark high collar
2. torso: a cream-white long jacket with an orange lapel, a red-orange scarf and a dark belt
3. upper arm (pointing down): a wide cream-white sleeve with a soft gold glow
4. upper arm (mirror of 3)
5. hand: a pale hand with a glowing sun marking, closed
6. hand (mirror of 5)
7. a small sun charm, white-gold
```

## 5. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 魔力の森（1・8・9面）・下地（L1）
→ `ArtSource/raw/ground/ch10_c10_forest_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Mana forest floor: glowing teal moss over dark soil, thick twisted roots crossing the ground, scattered glowing spores, eerie but soft, even so it tiles without visible seams.
```

### 魔力の森（1・8・9面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_c10_forest_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: glowing teal moss, dark soil with roots, a patch of glowing mushrooms, a mana puddle glowing violet.
Middle row: 4 tufts: a cluster of glowing mushrooms, a glowing fern, a twisted root knot, a crystal bloom.
Bottom row: 6 details: a glowing spore, a fallen leaf, a pebble, a bone, a root tip, a crack with violet light.
```

### 朽ちた集落（2・5面）・下地（L1）
→ `ArtSource/raw/ground/ch10_c10_village_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Ruined settlement ground: old cracked flagstones half covered with moss and creeping glowing roots, patches of bare earth, a few scattered boards, even so it tiles without visible seams.
```

### 朽ちた集落（2・5面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_c10_village_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: mossy flagstones, bare earth, flagstones with glowing roots, a patch of ash.
Middle row: 4 tufts: a weed clump, a glowing root creeping over stone, a broken board pile, a small mushroom cluster.
Bottom row: 6 details: a broken pot shard, a nail, a pebble, a glowing seed, a footprint, a crack.
```

### 根の洞（3・7・10面）・下地（L1）
→ `ArtSource/raw/ground/ch10_roots_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Hollow under giant roots: packed dark earth with thick glowing roots running through it like veins, violet light pulsing in the roots, bits of old stone floor, even so it tiles without visible seams.
```

### 根の洞（3・7・10面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_roots_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: dark packed earth, earth with a glowing root vein, old stone floor fragments, a patch of glowing fungus.
Middle row: 4 tufts: a root knot, a glowing fungus shelf, a crystal growth, a pile of old bricks.
Bottom row: 6 details: a root tip, a glowing drop, a pebble, a bolt, a crack, a shard of glass.
```

### 魔力の沼（4・6面）・下地（L1）
→ `ArtSource/raw/ground/ch10_marsh_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Mana marsh: dark mud and shallow water glowing pale violet and cyan, reeds, floating glowing lily pads, reflections of stars in the water, even so it tiles without visible seams.
```

### 魔力の沼（4・6面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_marsh_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: dark mud, glowing shallow water, a reed patch, a mud bank with roots.
Middle row: 4 tufts: a reed clump, a glowing lily pad, a mossy stump, a glowing bubble cluster.
Bottom row: 6 details: a ripple, a glowing fish, a pebble, a bone, a lily, a floating spore.
```

### 日の社（11・12面）・下地（L1）
→ `ArtSource/raw/ground/ch10_shrine_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Old sun shrine ground: pale worn flagstones with faded sun patterns, moss in the joints, fallen golden leaves, soft warm light, even so it tiles without visible seams.
```

### 日の社（11・12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_shrine_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: pale flagstones, flagstones with a faded sun pattern, mossy joints, a patch of fallen golden leaves.
Middle row: 4 tufts: a golden leaf pile, a small moss tuft, a cracked step, a glowing orange flower.
Bottom row: 6 details: a golden leaf, a pebble, a sun coin, a crack, a petal, a glowing ember.
```

## 6. 地上物（5枚）
### 魔力の森の地上物
→ `ArtSource/raw/objects/ch10_c10_forest_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a mana-grown forest: 1. a giant glowing tree with teal moss (big), 2. a cluster of huge glowing mushrooms, 3. a twisted root arch, 4. a crystal bloom growing from the ground, 5. a floating rock wrapped in glowing roots, 6. a glowing fern, 7. an old rotten signpost.
```

### 朽ちた集落の地上物
→ `ArtSource/raw/objects/ch10_c10_village_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a ruined pre-war settlement swallowed by mana: 1. a collapsed wooden hut with glowing roots growing through it (big), 2. an overgrown stone well, 3. a broken fence, 4. a mossy cart, 5. a leaning lantern post with a violet flame, 6. a stone hut half covered by roots (big), 7. a cracked stone oven.
```

### 根の洞の地上物
→ `ArtSource/raw/objects/ch10_roots_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a hollow under giant roots: 1. a giant root arch glowing violet (big), 2. a glowing spirit cocoon hanging from a root, 3. a thick glowing mana root running along the ground, 4. an old rusted furnace wrapped in roots, 5. a broken work table, 6. a crate of cracked crystals, 7. a torn blueprint stand.
```

### 魔力の沼の地上物
→ `ArtSource/raw/objects/ch10_marsh_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a mana marsh: 1. a dead tree with glowing moss (big), 2. a glowing mana pool, 3. a reed clump, 4. a sunken rotten boat, 5. a glowing giant lily, 6. a mossy rock, 7. a pile of old bones.
```

### 日の社の地上物
→ `ArtSource/raw/objects/ch10_shrine_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for an old sun shrine: 1. an old sun shrine with a faded golden sun disc (big), 2. an old stone gate covered with moss, 3. a stone lantern with a warm flame, 4. an offering stone, 5. a torn sun banner on a pole, 6. a mossy stone staircase, 7. a broken statue of a sun priest.
```

## 7. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch10/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a glowing spirit cocoon hanging from a root, with a faint figure inside (intact), 2. the same cocoon torn open and dark,
3. a thick glowing mana root running along the ground (intact), 4. the same root cut and leaking violet light.
Row 2 (effects): 5. a floating rubble chunk wrapped in glowing roots (for Saturn), 6. a ring of floating rubble, 7. a small fire spirit, 8. a blue mana orb above an enemy's head (a gauge).
Row 3 (small item icon, about 48x48 pixels):
9. Spirit Core: a glowing white-gold sphere with a small sun inside.
```

## 8. 立ち絵（2枚。タップ詳細・図鑑で黒塗りで出す）
### 白陽（太陽）
→ `ArtSource/raw/story/hakuyo_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
Hakuyo, the leader of the artificial spirits, a boy about 145cm who looks like a human teenager: short tousled silver-white hair with bright orange glowing tips, sharp orange eyes, a sun marking on the forehead, a cream-white long jacket with wide sleeves, a bright orange lapel, a red-orange scarf tucked in, a dark high collar. Proud, hostile, radiant, a faint white-gold aura and a pale sun behind him.
```

### 褐羽（土星）
→ `ArtSource/raw/story/katsuha_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
Katsuha, Hakuyo's aide, a girl about 140cm who looks like a human teenager: very long brown hair with orange and pale green strands glowing green at the tips, a brown beret with cross-stitch and buttons, a white high-collar blouse with wide sleeves under a brown plaid jumper skirt. Calm, a little worried, peace-loving. Two translucent pale green crystal swords float beside her, and a faint ringed planet glows behind her.
```

## 9. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch10.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a continent flooded with mana leaking from an ancient battlefield, where the ruins of a small pre-war settlement are swallowed by an eerie forest grown huge by mana.
South: the edge of a forest of giant glowing trees and mushrooms.
South-west: a ruined settlement of collapsed huts wrapped in glowing roots, and a hollow under giant roots with glowing cocoons.
West: two marshes side by side, one glowing deep blue and one frozen pale cyan.
Center: a starlit marsh, an old furnace swallowed by roots, and a round glade in the forest where rubble floats in the air.
East: the ruins of an old laboratory split by glowing roots.
North: a mossy stone path with fallen lanterns rising to an old sun shrine on a hill, with a large sun above it.
A faint winding path connects them. Eerie, overgrown, mystic atmosphere: teal and violet glow, dark soil, moss green, a warm gold only at the shrine.
```

## 10. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch10_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch10_mana_forest_edge`：Scene: the edge of a forest of giant glowing trees and huge mushrooms, teal moss, eerie violet light.
2. `ch10_ruined_hamlet`：Scene: the outskirts of a ruined settlement, collapsed huts swallowed by glowing roots and a broken fence.
3. `ch10_cocoon_hollow`（繭を壊す）：Scene: a hollow under giant roots where glowing spirit cocoons hang.
4. `ch10_twin_marsh`（中ボス：海王星・天王星）：Scene: a deep blue glowing marsh and a frozen pale cyan marsh side by side.
5. `ch10_hamlet_square`：Scene: a mossy village square with an overgrown stone well and a leaning lantern post.
6. `ch10_falling_star_marsh`（生き残る）：Scene: a marsh reflecting stars, with a meteor shower in the sky.
7. `ch10_root_furnace`：Scene: an old rusted furnace wrapped in glowing roots inside a root hollow.
8. `ch10_ring_glade`（中ボス：褐羽。時間内に倒す）：Scene: a round glade in the forest where rubble floats in rings in the air.
9. `ch10_star_path`：Scene: a forest path where glowing spores drift like stars.
10. `ch10_old_laboratory`（魔力の根を壊す）：Scene: the ruins of an old laboratory split open by thick glowing roots.
11. `ch10_sun_shrine_path`：Scene: a mossy stone stairway with fallen stone lanterns leading up to a shrine.
12. `ch10_sun_shrine`（ボス：白陽）：Scene: an old sun shrine on a hill with a faded golden sun disc and a large sun overhead.
