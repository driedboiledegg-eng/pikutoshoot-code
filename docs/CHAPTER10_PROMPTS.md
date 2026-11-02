# 10章（魔力の大陸）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER10_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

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
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 剣の精霊兵
→ `ArtSource/raw/enemy_parts/c10_sword_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. This one is a soldier spirit with a meteor motif.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a small meteor crest
2. torso: white plate body with red glowing lines
3. upper arm (pointing down): glowing plated arm
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. a small meteor shard
```

### E-2 術の精霊
→ `ArtSource/raw/enemy_parts/c10_chant_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. This one is a caster spirit with a small red star motif.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a red star circlet
2. torso: a flowing robe of light with red runes
3. upper arm (pointing down): sleeve of light
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. a floating rune
```

### E-3 彗星の精霊
→ `ArtSource/raw/enemy_parts/c10_comet_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. This one has a comet motif: a long glowing tail of hair.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a long comet-tail hair
2. torso: a slim white body with blue trails
3. upper arm (pointing down): slim glowing arm
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. a small comet charm
```

### E-4 衛星の精霊
→ `ArtSource/raw/enemy_parts/c10_satellite_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. This one has a satellite motif: small orbs orbit around it.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a ring of tiny orbs
2. torso: a round white body with a planet-like core
3. upper arm (pointing down): round glowing arm
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. a tiny orbiting orb
```

### E-5 血の術の精霊
→ `ArtSource/raw/enemy_parts/c10_blood_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. This one is a blood mage spirit with a red moon motif.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a red crescent
2. torso: a dark red robe of light with blood drops
3. upper arm (pointing down): red glowing sleeve
4. upper arm (mirror of 3)
5. hand: a red glowing hand, closed
6. hand (mirror of 5)
7. a blood crystal
```

### E-6 癒しの精霊
→ `ArtSource/raw/enemy_parts/c10_healing_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. This one is a healer spirit with a green aurora motif.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a green aurora veil
2. torso: a soft white robe with green light
3. upper arm (pointing down): soft glowing sleeve
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. a leaf of light
```

### E-7 暴走の研究員
→ `ArtSource/raw/enemy_parts/c10_overload_researcher_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
A human researcher who created artificial spirits: a lab coat scorched by experiments, crystal tools.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: goggles over the black hole, burnt hair
2. torso: a scorched white lab coat with cracked crystal vials
3. upper arm (pointing down): scorched sleeve
4. upper arm (mirror of 3)
5. hand: a thick glove, closed fist
6. hand (mirror of 5)
7. a cracked mana crystal
```

### E-8 精霊の呼び手
→ `ArtSource/raw/enemy_parts/c10_spirit_caller_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
A human researcher who calls artificial spirits: elegant robe, summoning circles.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a hood with a summoning circle emblem
2. torso: a long violet robe with glowing circle patterns
3. upper arm (pointing down): violet sleeve
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a summoning crystal
```

## 4. 中ボス・ボスの部品（惑星と太陽の精霊）（4人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-9 中ボス：海王星の精霊
→ `ArtSource/raw/enemy_parts/c10_neptune_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. A tall planet spirit with the motif of Neptune: deep blue body, waves, a trident crown.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a trident crown and wave hair
2. torso: deep blue body with swirling storm patterns
3. upper arm (pointing down): blue glowing arm
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. a wave-shaped charm
```

### E-10 中ボス：天王星の精霊
→ `ArtSource/raw/enemy_parts/c10_uranus_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. A planet spirit with the motif of Uranus: pale cyan ice body, a ring tilted on its side around it.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a tilted ring halo
2. torso: pale cyan ice body
3. upper arm (pointing down): icy arm
4. upper arm (mirror of 3)
5. hand: a glowing hand, closed
6. hand (mirror of 5)
7. an ice ring charm
```

### E-11 中ボス：土星の精霊
→ `ArtSource/raw/enemy_parts/c10_saturn_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. A heavy planet spirit with the motif of Saturn: golden-brown body, big rings of rubble around the waist.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank mask with a ringed crown
2. torso: golden-brown heavy body with a rubble ring
3. upper arm (pointing down): heavy glowing arm
4. upper arm (mirror of 3)
5. hand: a big glowing hand, closed
6. hand (mirror of 5)
7. a floating rubble piece
```

### E-12 ボス：太陽の精霊
→ `ArtSource/raw/enemy_parts/c10_sun_spirit_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
Each artificial spirit has a celestial motif. The male spirit of the sun, the strongest: a radiant golden body, a blazing sun crown, flowing flame-like hair and a red-gold mantle.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blank golden mask with a blazing sun crown
2. torso: radiant golden plate body with a sun disc on the chest
3. upper arm (pointing down): golden glowing arm with flames
4. upper arm (mirror of 3)
5. hand: a golden glowing hand, closed
6. hand (mirror of 5)
7. a small sun disc
```

## 5. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 平原（1・4面）・下地（L1）
→ `ArtSource/raw/ground/ch10_plain_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Plains of violet grass with small glowing mana crystals, even so it tiles without visible seams.
```

### 平原（1・4面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_plain_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: violet grass, crystal cluster ground, glowing mana puddle, blue lake edge.
Middle row: 4 tufts: a crystal shard cluster, a glowing flower, a floating stone base, a violet bush.
Bottom row: 6 details: a crystal chip, a glowing seed, a feather, a pebble, a rune stone, a crack.
```

### 都市（2・5面）・下地（L1）
→ `ArtSource/raw/ground/ch10_city_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Blue glowing stone streets of a magic city with magic circle lines, even so it tiles without visible seams.
```

### 都市（2・5面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_city_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: magic circle, blue cobbles, floating lamp light, water channel.
Middle row: 4 tufts: a lamp post base, a crystal planter, a pile of scrolls, a bench base.
Bottom row: 6 details: a rune chip, a coin, a lens, a feather, a glowing dust, a crack.
```

### 工房（3・7・10面）・下地（L1）
→ `ArtSource/raw/ground/ch10_workshop_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Metal workshop floor with glowing mana conduits and pipes, even so it tiles without visible seams.
```

### 工房（3・7・10面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_workshop_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: metal plate, glowing conduit, spilled mana, grate.
Middle row: 4 tufts: a cable coil, broken glass, a crystal crate, a toolbox.
Bottom row: 6 details: a screw, a vial, a crystal chip, a spark, a wire, a crack.
```

### 天文台（6・8・9面）・下地（L1）
→ `ArtSource/raw/ground/ch10_observatory_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Observatory floor with a star chart mosaic, even so it tiles without visible seams.
```

### 天文台（6・8・9面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_observatory_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: star chart, dark marble, floating rubble shadow, moonlight.
Middle row: 4 tufts: a telescope base, a pile of rubble, a globe stand, an astrolabe.
Bottom row: 6 details: a star chip, a lens, a gear, a rubble piece, a feather, a crack.
```

### 祭壇（11・12面）・下地（L1）
→ `ArtSource/raw/ground/ch10_altar_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Gold and white stone altar floor near the sky with sun patterns, even so it tiles without visible seams.
```

### 祭壇（11・12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch10_altar_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: gold sun mosaic, white stone, cloud mist, sunburst light.
Middle row: 4 tufts: a golden brazier base, a broken pillar piece, a cloud wisp, an offering bowl.
Bottom row: 6 details: a gold chip, a gem, an ember, a feather, a petal, a crack.
```

## 6. 地上物（5枚）
### 平原の地上物
→ `ArtSource/raw/objects/ch10_plain_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for mana plains: 1. a giant mana crystal (big), 2. a floating rock, 3. a glowing tree, 4. a crystal cluster, 5. a stone monolith with runes, 6. a lake rock, 7. a violet bush.
```

### 都市の地上物
→ `ArtSource/raw/objects/ch10_city_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a magic city: 1. a floating lamp, 2. a spire tower (big), 3. a magic fountain, 4. a crystal planter, 5. a bench, 6. a rune sign (no text), 7. a floating book stand.
```

### 工房の地上物
→ `ArtSource/raw/objects/ch10_workshop_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a spirit workshop: 1. a spirit incubation tank with a glowing figure (intact), 2. a mana conduit pipe junction (intact), 3. a big furnace (big), 4. a work table, 5. a crystal crate, 6. blueprint stand (no text), 7. a cable spool.
```

### 天文台の地上物
→ `ArtSource/raw/objects/ch10_observatory_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for an observatory: 1. a giant telescope (big), 2. an armillary sphere, 3. a globe, 4. floating rubble pieces, 5. a star chart stand, 6. a broken pillar, 7. a lens rack.
```

### 祭壇の地上物
→ `ArtSource/raw/objects/ch10_altar_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a sky altar of the sun: 1. a golden sun altar (big), 2. a white pillar, 3. a golden brazier, 4. a long white staircase piece, 5. a cloud bank, 6. an offering bowl, 7. a sun banner.
```

## 7. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch10/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a glass spirit incubation tank with a glowing figure inside (intact), 2. the same tank shattered,
3. a thick glowing mana conduit pipe (intact), 4. the same conduit broken and sparking.
Row 2 (effects): 5. a floating rubble chunk (for Saturn), 6. a ring of floating rubble, 7. a small fire spirit, 8. a blue mana orb above an enemy's head (a gauge).
Row 3 (small item icon, about 48x48 pixels):
9. Spirit Core: a glowing white-gold sphere with a small sun inside.
```

## 8. 立ち絵（1枚。タップ詳細・図鑑で黒塗りで出す）
### 太陽の精霊
→ `ArtSource/raw/story/sun_spirit_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The male artificial spirit of the sun: a radiant golden body of light and plates, a blazing sun crown, flowing flame-like hair, a red-gold mantle, a smooth blank golden mask, holding a radiant greatsword with a sun disc at the hilt, a huge sun behind him. Proud, blinding, overwhelming presence.
```

## 9. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch10.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a continent overflowing with mana where humans created artificial spirits.
South: plains of violet grass and glowing crystals.
South-west: a city of blue glowing stone with floating lamps, and a workshop with spirit tanks.
West: two lakes side by side, one deep blue and one frozen pale cyan.
Center: an observatory with a giant telescope, a mana furnace, and a round garden where rubble floats in the air.
East: a research tower.
North: a long white staircase rising toward the sky and a golden altar near the sun at the top.
A faint winding path connects them. Mystic, celestial atmosphere: violet, blue mana, star silver, sun gold.
```

## 10. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch10_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch10_mana_plain`：Scene: plains of violet grass and glowing crystals.
2. `ch10_city_outer_wall`：Scene: blue glowing city walls with floating lamps.
3. `ch10_spirit_workshop`（培養槽を壊す）：Scene: a workshop full of glass tanks with glowing spirits inside.
4. `ch10_twin_lakes`（中ボス：海王星・天王星）：Scene: a deep blue lake and a frozen pale cyan lake side by side.
5. `ch10_magic_avenue`：Scene: a main street with magic circles drawn on the ground.
6. `ch10_star_observatory`（生き残る）：Scene: an observatory with a giant telescope under a meteor shower.
7. `ch10_mana_furnace`：Scene: a room with a glowing mana furnace and conduits.
8. `ch10_ring_garden`（中ボス：土星。時間内に倒す）：Scene: a round garden where rubble floats in rings in the air.
9. `ch10_star_corridor`：Scene: a corridor with floating star charts.
10. `ch10_research_tower`（導管を壊す）：Scene: a tower with spirit blueprints and glowing conduits.
11. `ch10_sunrise_stairs`：Scene: a long white staircase at sunrise.
12. `ch10_zenith_altar`（ボス：太陽の精霊）：Scene: a golden altar near the sky with a blazing sun overhead.

