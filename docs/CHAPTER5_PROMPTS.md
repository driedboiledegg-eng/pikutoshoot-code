# 5章（学問の大陸）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER5_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

---

## 1. 武器（15個・1枚）
### 武器
→ `ArtSource/raw/ch5/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 15 weapons in two rows, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Fantasy kingdom weapons of a scholarly royal land: polished steel, white and blue cloth, gold trim, magic crystals:
1. fire staff: a student's wooden staff topped with a red crystal wrapped in a small flame
2. ice staff: a slender silver staff topped with a pale blue ice crystal and frost
3. beam staff: a straight white staff with a glowing lens at the tip that shoots light
4. orbiting star grimoire: an open spellbook with three small glowing orbs circling above it
5. lance: a long knight's jousting lance with a steel tip and a cone-shaped hand guard
6. monk's ringed staff: a priest's staff with metal rings on top and a small holy symbol
7. taunting great shield: a large kite shield painted with a bold red target emblem
8. barrier grimoire: a thick book with a glowing hexagon barrier panel floating above it
9. gale sword: a slim swift longsword with wind lines along the blade
10. inferno staff: an ornate staff with a large burning red crystal and fire spiraling around it
11. saint's ringed staff: a gold ringed staff with a halo-shaped top and a bright holy glow
12. immovable great shield: a huge tower shield of white steel with a gold anchor emblem
13. commander's lance: a royal lance with gold trim, a blue pennant and a crest on the guard
14. star-reading grimoire: a dark blue grimoire covered in constellations with six glowing orbs connected by lines
15. crimson great scythe: a huge scythe with a curved blood-red blade and a black handle, dripping red glow
```

## 2. スキルのアイコン（10個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch5/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 10 icons in two rows, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Silence: a closed mouth sealed with a glowing lock rune over a scroll
2. Dispel: a shattering magic circle with fragments flying away
3. Freezing Chant: a magic circle with ice crystals growing and a frozen figure
4. Double Chant: two identical magic circles stacked, one echoing the other
5. Chant Chain: a chain of small glowing runes linked in a loop
6. Mana Spring: a glowing blue fountain overflowing with sparkling mana
7. Mana Reflect: a glowing mirror bouncing a magic bolt back
8. Sword Volley: many swords striking forward together in a fan
9. Gun Volley: many arrows and bolts flying together in a wave
10. Waxing and Waning: a moon half full and half new, glowing silver and dark
```

## 3. 敵の部品（雑魚）（20人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 王国の兵（剣）
→ `ArtSource/raw/enemy_parts/c5_soldier_sword_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a round steel kettle helmet with a blue plume
2. torso: a blue tabard with a white tower emblem over chain mail
3. upper arm (pointing down): blue sleeve with a steel shoulder plate
4. upper arm (mirror of 3)
5. hand: a leather gauntlet, closed fist
6. hand (mirror of 5)
7. a small belt pouch
```

### E-2 王国の兵（槍）
→ `ArtSource/raw/enemy_parts/c5_soldier_spear_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: an open steel helmet with cheek guards
2. torso: a padded blue gambeson with a white tower emblem
3. upper arm (pointing down): padded sleeve
4. upper arm (mirror of 3)
5. hand: a leather glove, closed fist
6. hand (mirror of 5)
7. a water flask
```

### E-3 王国の兵（盾）
→ `ArtSource/raw/enemy_parts/c5_soldier_shield_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a full steel helmet with a narrow visor
2. torso: heavy plate breastplate with a blue sash
3. upper arm (pointing down): steel arm plate
4. upper arm (mirror of 3)
5. hand: a steel gauntlet, closed fist
6. hand (mirror of 5)
7. a small horn on a strap
```

### E-4 王国の兵（弓）
→ `ArtSource/raw/enemy_parts/c5_soldier_bow_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a blue feathered cap
2. torso: a light leather jerkin with a blue cape and a quiver strap
3. upper arm (pointing down): light sleeve with a bracer
4. upper arm (mirror of 3)
5. hand: a thin archer's glove, closed fist
6. hand (mirror of 5)
7. a bundle of arrows
```

### E-5 学院の学生（炎）
→ `ArtSource/raw/enemy_parts/c5_student_fire_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a short student's cap with a red tassel
2. torso: a red-trimmed academy robe with a crest
3. upper arm (pointing down): wide robe sleeve
4. upper arm (mirror of 3)
5. hand: a fingerless glove, closed fist
6. hand (mirror of 5)
7. a small book on a chain
```

### E-6 学院の学生（氷）
→ `ArtSource/raw/enemy_parts/c5_student_ice_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: silver hair in a braid with a blue student's cap
2. torso: a blue-trimmed academy robe with a snowflake pin
3. upper arm (pointing down): wide robe sleeve
4. upper arm (mirror of 3)
5. hand: a fingerless glove, closed fist
6. hand (mirror of 5)
7. a vial of frost
```

### E-7 学院の研究者
→ `ArtSource/raw/enemy_parts/c5_researcher_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: round spectacles-like lenses over the black hole, messy hair
2. torso: a long white lab robe over a vest, a pocket full of pens
3. upper arm (pointing down): rolled-up sleeve
4. upper arm (mirror of 3)
5. hand: a thin glove, closed fist
6. hand (mirror of 5)
7. a measuring compass
```

### E-8 上級の学生
→ `ArtSource/raw/enemy_parts/c5_senior_student_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair with a star-shaped hair clip
2. torso: an elegant navy academy robe with silver stars
3. upper arm (pointing down): star-embroidered sleeve
4. upper arm (mirror of 3)
5. hand: a silver glove, closed fist
6. hand (mirror of 5)
7. a tiny orrery charm
```

### E-9 学院の守衛
→ `ArtSource/raw/enemy_parts/c5_academy_guard_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a square helmet with the academy crest, grey braided beard
2. torso: heavy blue coat with brass buttons and a big key ring
3. upper arm (pointing down): thick sleeve
4. upper arm (mirror of 3)
5. hand: a heavy glove, closed fist
6. hand (mirror of 5)
7. a lantern
```

### E-10 騎士
→ `ArtSource/raw/enemy_parts/c5_knight_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a great helm with a blue crest plume
2. torso: full plate armor with a blue surcoat and a white tower emblem
3. upper arm (pointing down): plated arm
4. upper arm (mirror of 3)
5. hand: a plate gauntlet, closed fist
6. hand (mirror of 5)
7. a small shield emblem badge
```

### E-11 僧侶の冒険者
→ `ArtSource/raw/enemy_parts/c5_adventurer_priest_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white hood with a holy symbol
2. torso: a white priest robe with a travel cloak
3. upper arm (pointing down): robe sleeve
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. a small prayer book
```

### E-12 重装の冒険者
→ `ArtSource/raw/enemy_parts/c5_adventurer_tank_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a battered horned helmet, red braided beard
2. torso: dented mismatched plate armor with adventurer's straps
3. upper arm (pointing down): thick arm plate
4. upper arm (mirror of 3)
5. hand: a big iron gauntlet, closed fist
6. hand (mirror of 5)
7. a bedroll
```

### E-13 沈黙の司書
→ `ArtSource/raw/enemy_parts/c5_librarian_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a dark hood, a finger raised to the black hole as if to say hush
2. torso: a dark green librarian robe with many keys
3. upper arm (pointing down): robe sleeve
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a heavy chained book
```

### E-14 解呪師
→ `ArtSource/raw/enemy_parts/c5_dispeller_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a pointed grey hat with a broken-circle emblem
2. torso: a grey robe with talismans pinned on it
3. upper arm (pointing down): sleeve with talismans
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a pouch of salt
```

### E-15 氷結の術士
→ `ArtSource/raw/enemy_parts/c5_frost_mage_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white hood rimmed with frost
2. torso: a pale blue robe with ice crystal patterns
3. upper arm (pointing down): frosted sleeve
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. an ice crystal pendant
```

### E-16 詠唱の研究者
→ `ArtSource/raw/enemy_parts/c5_chant_researcher_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a tall hat with two small magic circles floating around it
2. torso: a purple robe covered with written runes
3. upper arm (pointing down): rune sleeve
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a scroll case
```

### E-17 魔力の研究者
→ `ArtSource/raw/enemy_parts/c5_mana_researcher_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair with a small glowing blue crystal circlet
2. torso: a blue robe with a bubbling mana flask holder
3. upper arm (pointing down): sleeve with flask straps
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a glowing mana flask
```

### E-18 反射の研究者
→ `ArtSource/raw/enemy_parts/c5_reflect_researcher_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a mirror-like visor over the black hole
2. torso: a silver robe with small round mirrors sewn on
3. upper arm (pointing down): mirrored sleeve
4. upper arm (mirror of 3)
5. hand: a silver glove, closed fist
6. hand (mirror of 5)
7. a hand mirror
```

### E-19 剣術の門下生
→ `ArtSource/raw/enemy_parts/c5_sword_pupil_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a headband with the academy crest
2. torso: a white training gi-like tunic with a blue sash
3. upper arm (pointing down): bare forearm with wraps
4. upper arm (mirror of 3)
5. hand: a wrapped fist
6. hand (mirror of 5)
7. a wooden practice sword charm
```

### E-20 射撃の門下生
→ `ArtSource/raw/enemy_parts/c5_shooting_pupil_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a short cap with goggles
2. torso: a fitted blue shooting jacket with a quiver
3. upper arm (pointing down): sleeve with an arm guard
4. upper arm (mirror of 3)
5. hand: a shooting glove, closed fist
6. hand (mirror of 5)
7. a bundle of bolts
```

## 4. 中ボス・ボスの部品（5人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-21 中ボス：冒険者パーティの剣士
→ `ArtSource/raw/enemy_parts/c5_party_swordsman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim). A confident hero-like adventurer, more decorated than ordinary soldiers.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: windswept hair with a red headband
2. torso: a light blue breastplate over a red scarf and travel coat
3. upper arm (pointing down): sleeve with a steel vambrace
4. upper arm (mirror of 3)
5. hand: a fingerless leather glove, closed fist
6. hand (mirror of 5)
7. a small adventurer's guild badge
```

### E-22 中ボス：冒険者パーティの魔法使い
→ `ArtSource/raw/enemy_parts/c5_party_mage_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim). A proud adventurer mage.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a big pointed witch hat with a red ribbon
2. torso: a deep red robe with gold embroidery and round glasses hanging on a chain
3. upper arm (pointing down): wide red sleeve
4. upper arm (mirror of 3)
5. hand: a red glove, closed fist
6. hand (mirror of 5)
7. a pair of wise-looking spectacles
```

### E-23 中ボス：冒険者パーティの僧侶
→ `ArtSource/raw/enemy_parts/c5_party_priest_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim). A gentle adventurer cleric.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white and gold mitre-like hood
2. torso: a white and gold cleric robe with a large holy symbol
3. upper arm (pointing down): gold-trimmed sleeve
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. a censer
```

### E-24 中ボス：冒険者パーティの重装
→ `ArtSource/raw/enemy_parts/c5_party_tank_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim). A giant veteran adventurer tank.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a massive full helmet with an anchor crest, a huge braided beard
2. torso: enormous white steel plate armor
3. upper arm (pointing down): huge arm plate
4. upper arm (mirror of 3)
5. hand: a huge gauntlet, closed fist
6. hand (mirror of 5)
7. a big tankard
```

### E-25 中ボス：騎士団長
→ `ArtSource/raw/enemy_parts/c5_knight_commander_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim). The proud commander of the royal knights, larger and more decorated than ordinary knights.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a gold-crested great helm with a long blue plume
2. torso: ornate blue and gold plate armor with a royal cape
3. upper arm (pointing down): gold-trimmed plated arm
4. upper arm (mirror of 3)
5. hand: a gold-trimmed gauntlet, closed fist
6. hand (mirror of 5)
7. a commander's medal
```

## 5. ボス：人工精霊の少女（2枚）（2人・1人1枚）
少女は第1段階と第2段階で別の絵。第2段階は片腕を失った姿（部品の4と6は、折れた肩の付け根だけにする）。

### E-26 ボス：人工精霊の少女（第1段階）
→ `ArtSource/raw/enemy_parts/c5_moon_girl_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
A small girl-shaped artificial spirit with the motif of the moon: silver-white glowing body, long silver hair, a crescent moon halo, a flowing dark blue dress with star patterns.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: silver hair with a crescent moon halo, a blank faceless mask
2. torso: a dark blue starry dress top with a glowing crescent on the chest
3. upper arm (pointing down): slender glowing arm
4. upper arm (mirror of 3)
5. hand: small glowing hand, closed
6. hand (mirror of 5)
7. a tiny moon charm
```

### E-27 ボス：人工精霊の少女（第2段階・片腕を失った姿）
→ `ArtSource/raw/enemy_parts/c5_moon_girl_broken_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an artificial spirit: a humanoid made of glowing light and smooth porcelain-like plates, with a smooth blank faceless mask instead of a face (no eyes, no mouth), a soft glow at the joints.
The same moon spirit girl after a fierce battle: her left arm is lost at the shoulder (only a broken glowing stump with cracks of red light), the dress torn, the halo cracked and tinted crimson.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: silver hair with a cracked crimson crescent halo, a cracked blank mask
2. torso: a torn dark blue dress top with the left shoulder broken and red cracks
3. upper arm (pointing down): the remaining right arm, glowing
4. upper arm (mirror of 3)
5. hand: small glowing hand, closed
6. hand (mirror of 5)
7. a broken moon charm (the left arm part is missing, draw only one arm for parts 3 and 5; for parts 4 and 6 draw a broken shoulder stump and nothing)
```

## 6. 動物（1体・1体1枚）
### F-1 使い魔の梟（小さな灯）
→ `ArtSource/raw/enemy_parts/c5_familiar_owl_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a wise grey owl with a tiny glowing lantern charm around its neck, wings spread.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. left wing
4. right wing
5. left foot
6. right foot
7. tail feathers
```

## 7. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 街道（1・2・5・8面）・下地（L1）
→ `ArtSource/raw/ground/ch5_road_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
A stone road through golden wheat fields seen from above: worn flagstones, wheat at the edges, even so it tiles without visible seams.
```

### 街道（1・2・5・8面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch5_road_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: wheat field, packed dirt, worn flagstones, sandy training ground.
Middle row: 4 tufts: wheat sheaf, wildflowers, a small stone, a cart rut.
Bottom row: 6 details: a horseshoe, a dropped arrow, a coin, a feather, a milestone chip, a puddle.
```

### 町（3・4面）・下地（L1）
→ `ArtSource/raw/ground/ch5_town_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Dirt streets and wooden boardwalks of a lively town seen from above, even so it tiles without visible seams.
```

### 町（3・4面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch5_town_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: wooden boardwalk, muddy street, straw, lantern light pool.
Middle row: 4 tufts: a small crate, a hay pile, a barrel lid, flowers in a pot.
Bottom row: 6 details: a dropped mug, a playing card, a nail, a cork, a coin, a crack.
```

### 学院（6・7面）・下地（L1）
→ `ArtSource/raw/ground/ch5_academy_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Academy courtyard stone tiles with faint glowing magic circle lines, even so it tiles without visible seams.
```

### 学院（6・7面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch5_academy_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: faint magic circle, mossy tiles, polished marble, spilled ink.
Middle row: 4 tufts: a stack of books, a broken staff, a potted magic plant, crystal shards.
Bottom row: 6 details: a quill, a torn page (no text), a lens, a chalk mark, a candle stub, a rune stone.
```

### 城下町（9・10面）・下地（L1）
→ `ArtSource/raw/ground/ch5_capital_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
White stone streets of a royal capital with blue banners' shadows, even so it tiles without visible seams.
```

### 城下町（9・10面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch5_capital_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: white cobblestones, market awning shade, flower bed, fountain water.
Middle row: 4 tufts: a fruit basket, a flower pot, a small statue base, a pile of sacks.
Bottom row: 6 details: an apple, a ribbon, a coin, a dropped glove, a petal, a crack.
```

### 王城（11・12面）・下地（L1）
→ `ArtSource/raw/ground/ch5_castle_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Royal castle floor of polished marble with a red carpet strip, even so it tiles without visible seams.
```

### 王城（11・12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch5_castle_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: red carpet, marble with gold inlay, moonlit window light, dark stone.
Middle row: 4 tufts: a candelabra base, a fallen banner, a vase, a suit-of-armor base.
Bottom row: 6 details: a gold thread, a gem, a broken glass, a rose petal, a key, a crack.
```

## 8. 地上物（5枚）
### 街道の地上物
→ `ArtSource/raw/objects/ch5_road_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a kingdom road: 1. a milestone, 2. a wheat sheaf stack, 3. a wooden signpost (no text), 4. a stone bridge rail, 5. a watchtower (big), 6. an oak tree, 7. a broken cart.
```

### 町の地上物
→ `ArtSource/raw/objects/ch5_town_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for an adventurer town: 1. a tavern sign (no text), 2. a hay cart, 3. a well, 4. barrels, 5. a quest board with blank papers, 6. a timber house (big), 7. a lantern post.
```

### 学院の地上物
→ `ArtSource/raw/objects/ch5_academy_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a magic academy: 1. a tall bookshelf, 2. a fountain with a magic crystal, 3. a lecture podium, 4. a telescope, 5. a statue of a scholar, 6. an academy tower (big), 7. a floating rune stone.
```

### 城下町の地上物
→ `ArtSource/raw/objects/ch5_capital_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a royal capital: 1. a market stall with fruit, 2. a flower cart, 3. a lamp post with a blue banner, 4. a stone fountain, 5. a bench, 6. a white townhouse (big), 7. a royal guard post.
```

### 王城の地上物
→ `ArtSource/raw/objects/ch5_castle_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a royal castle: 1. a suit of armor on a stand, 2. a tall candelabra, 3. a portrait frame (blank), 4. a throne-like chair, 5. a pillar with a blue banner, 6. a castle gate portcullis (big), 7. a vase of roses.
```

## 9. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch5/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a tall forbidden bookshelf chained shut with glowing purple runes (intact), 2. the same bookshelf broken with scattered books,
3. a portcullis winch: a big wooden wheel with chains on a stone frame (intact), 4. the same winch smashed.
Row 2 (skill and weapon effects):
5. a floating hexagon barrier panel of light, 6. a glowing red-and-dark crescent moon emblem, 7. three small glowing star orbs linked by lines.
Row 3 (small item icons, about 48x48 pixels each):
8. Sage's Spectacles: round gold spectacles with a small blue gem,
9. Mana Crystal: a glowing blue crystal on a silver chain.
```

## 10. 立ち絵（2枚。タップ詳細・図鑑で黒塗りで出す）
### 人工精霊の少女
→ `ArtSource/raw/story/moon_girl_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
A small artificial spirit girl with the motif of the moon: silver-white glowing body, long silver hair, a crescent moon halo, a dark blue starry dress, a smooth blank faceless mask, holding a dark blue grimoire with six glowing orbs around her. Quiet, cold, lonely atmosphere.
```

### 騎士団長
→ `ArtSource/raw/story/knight_commander_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The proud commander of the royal knights: ornate blue and gold plate armor, a royal cape, a gold-crested great helm held under one arm (the face hidden in shadow), a long lance planted beside him. Noble, stern atmosphere.
```

## 11. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch5.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a green royal kingdom of scholars and knights, surrounded by a calm blue sea.
South: golden wheat fields crossed by a stone road, a border checkpoint with a watchtower.
South-west: a lively adventurer town with a wooden arena.
Center: a white walled royal capital with blue banners, and beside it a magic academy with many towers and a tall library tower.
Center-east: a sandy knights' training ground with flags.
North: a white royal castle on a hill with a very tall moon-viewing tower under a big full moon.
A faint winding path connects the fields, the town, the capital, the academy and the castle. Bright, noble atmosphere: wheat gold, royal blue, white stone, silver moonlight.
```

## 12. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch5_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch5_royal_road`：Scene: a stone road between golden wheat fields, a milestone and distant white walls.
2. `ch5_border_gate`：Scene: a stone border checkpoint with a watchtower and a lowered barrier.
3. `ch5_night_inn_town`（生き残る）：Scene: a small inn town at night with warm lanterns and shadows of attackers.
4. `ch5_guild_arena`（中ボス：冒険者パーティ）：Scene: a wooden-fenced adventurer guild arena with banners and cheering stands.
5. `ch5_capital_wall`：Scene: tall white city walls with a drawbridge and blue banners.
6. `ch5_academy_gate`：Scene: the gate of a magic academy with many towers and a fountain.
7. `ch5_library_tower`（書架を壊す）：Scene: a tall library tower full of bookshelves and chained forbidden books glowing purple.
8. `ch5_training_ground`（中ボス：騎士団長）：Scene: a sandy knights' training ground with flags, practice dummies and lances on racks.
9. `ch5_capital_street`：Scene: a white stone main street with market stalls and blue banners.
10. `ch5_castle_gate`（巻き上げ機を壊す）：Scene: the huge royal castle gate with a lowered portcullis and big winches.
11. `ch5_castle_corridor`：Scene: a royal corridor with a red carpet, portraits and suits of armor.
12. `ch5_moon_tower`（ボス：人工精霊の少女）：Scene: the top of a tall castle tower under a huge full moon and stars.

