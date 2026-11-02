# 6章（商人の大陸）の生成プロンプト（2026-11-01）

計画は `docs/CHAPTER6_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。`Tools/generate_art.py` でまとめて生成できます（README の「生成の自動化」）。

- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です
- 前の章の物を使い回す敵（武器・スキルだけ使い回す物も含む）でも、見た目が新しい敵は絵を作ります

---

## 1. 武器（12個・1枚）
### 武器
→ `ArtSource/raw/ch6/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 12 weapons in two rows, each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Weapons of a rich merchant continent and its mercenary companies: steel, brass, leather, gold coins, colored cloth:
1. twin swords: a pair of short curved swords crossed, simple and fast
2. iaito: a katana-like sword in a black lacquered scabbard, the blade half drawn
3. magic halberd: a halberd with an axe blade and spear tip glowing faint blue runes
4. parrying buckler: a small round steel buckler with a spiked center
5. coin bag: a fat leather pouch of gold coins tied with a cord, coins spilling
6. hidden dagger: a slim black throwing dagger with a curved hooked tip
7. binding chain: a heavy chain with a shackle at each end
8. long spear: a very long plain spear with a leaf-shaped steel tip and a red tassel
9. twin conqueror greatswords: two huge greatswords crossed, red hilts with fist emblems
10. shadow dagger: a black dagger trailing dark smoke, an eye emblem on the hilt
11. chains of judgment: heavy white chains with three shackles and a scale-of-justice lock
12. spiral spear: a spear with a twisted drill-like spiral tip and blue star emblem
```

## 2. スキルのアイコン（8個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch6/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 8 icons in two rows, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Hire Mercenaries: a hand dropping gold coins and two mercenary silhouettes appearing
2. Golden Shield: a shield made of stacked gold coins blocking a blow
3. Jackpot: a spinning gold coin with sparkles and doubled coins
4. Proof of Strength: a red fist emblem growing larger with each stack
5. Shadow Stitch: dark needles pinning a shadow to the ground
6. Execution of Justice: a white scale of justice tipping with a falling blade
7. Elite Few: three sharp blue stars in a tight formation
8. Lavish Feast: a gold coin rain over a banquet with raised goblets
```

## 3. 敵の部品（雑魚＝4つの傭兵団の団員）（10人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-1 実力主義の双剣の団員
→ `ArtSource/raw/enemy_parts/c6_red_twinblade_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are red with a clenched fist emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a red bandana and scarred bare head
2. torso: a red sleeveless vest with a fist emblem over bare arms
3. upper arm (pointing down): muscular bare arm with a red wrap
4. upper arm (mirror of 3)
5. hand: a wrapped fist
6. hand (mirror of 5)
7. a coin purse
```

### E-2 実力主義の博徒の団員
→ `ArtSource/raw/enemy_parts/c6_red_gambler_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are red with a clenched fist emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a red wide-brim hat with a playing card tucked in
2. torso: a flashy red coat with a fist emblem and dice charms
3. upper arm (pointing down): red sleeve with gold buttons
4. upper arm (mirror of 3)
5. hand: a ringed glove, closed fist
6. hand (mirror of 5)
7. a pair of dice
```

### E-3 実力主義の勧誘係
→ `ArtSource/raw/enemy_parts/c6_red_recruiter_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are red with a clenched fist emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a red cap with a feather
2. torso: a red waistcoat with a fist emblem and a rolled contract
3. upper arm (pointing down): red sleeve
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a rolled contract scroll
```

### E-4 少数精鋭の居合の団員
→ `ArtSource/raw/enemy_parts/c6_blue_iai_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are blue with a four-pointed star emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair tied high with a blue ribbon
2. torso: a blue fitted coat with a star emblem, calm and precise
3. upper arm (pointing down): blue sleeve with a wrist guard
4. upper arm (mirror of 3)
5. hand: a thin glove, closed fist
6. hand (mirror of 5)
7. a small whetstone
```

### E-5 少数精鋭の魔法剣士の団員
→ `ArtSource/raw/enemy_parts/c6_blue_spellblade_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are blue with a four-pointed star emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: short silver hair with a blue star hairpin
2. torso: a blue light armor coat with glowing star runes
3. upper arm (pointing down): rune sleeve
4. upper arm (mirror of 3)
5. hand: a blue glove, closed fist
6. hand (mirror of 5)
7. a rune charm
```

### E-6 隠密の掏摸の団員
→ `ArtSource/raw/enemy_parts/c6_black_pickpocket_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are black with a single open eye emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a black hood and mask with an eye emblem
2. torso: a black close-fitting jacket with many small pockets
3. upper arm (pointing down): black sleeve
4. upper arm (mirror of 3)
5. hand: a black glove, closed fist
6. hand (mirror of 5)
7. a stolen coin pouch
```

### E-7 隠密の短剣使いの団員
→ `ArtSource/raw/enemy_parts/c6_black_knifer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are black with a single open eye emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a black hood with a red eye emblem
2. torso: black leather armor with knife sheaths across the chest
3. upper arm (pointing down): black sleeve with straps
4. upper arm (mirror of 3)
5. hand: a black glove, closed fist
6. hand (mirror of 5)
7. a small smoke bomb
```

### E-8 正義の盾の団員
→ `ArtSource/raw/enemy_parts/c6_white_shield_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are white with a scale of justice emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white helmet with a scale emblem, a red braided beard
2. torso: white tabard over chain mail with a scale emblem
3. upper arm (pointing down): white sleeve with a steel cuff
4. upper arm (mirror of 3)
5. hand: a steel glove, closed fist
6. hand (mirror of 5)
7. a small prayer bead
```

### E-9 正義の金庫番の団員
→ `ArtSource/raw/enemy_parts/c6_white_vaultkeeper_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are white with a scale of justice emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white cap with a key emblem, a grey braided beard
2. torso: a heavy white coat with a huge ring of keys
3. upper arm (pointing down): thick sleeve
4. upper arm (mirror of 3)
5. hand: a heavy glove, closed fist
6. hand (mirror of 5)
7. a ledger book
```

### E-10 正義の鼓手の団員
→ `ArtSource/raw/enemy_parts/c6_white_drummer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are white with a scale of justice emblem.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white shako hat with a plume
2. torso: a white marching jacket with a scale emblem and a drum strap
3. upper arm (pointing down): white sleeve with braids
4. upper arm (mirror of 3)
5. hand: a white glove, closed fist
6. hand (mirror of 5)
7. drumsticks
```

## 4. 中ボス・ボスの部品（幹部4・団長4・会長）（9人・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。武器は描かない。

### E-11 中ボス：実力主義の幹部
→ `ArtSource/raw/enemy_parts/c6_red_officer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are red with a clenched fist emblem. A big muscular officer.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a red horned helmet, scarred
2. torso: a red heavy coat with a big fist emblem and fur collar
3. upper arm (pointing down): huge bare arm with red wraps
4. upper arm (mirror of 3)
5. hand: a huge wrapped fist
6. hand (mirror of 5)
7. a trophy belt
```

### E-12 中ボス：少数精鋭の幹部
→ `ArtSource/raw/enemy_parts/c6_blue_officer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are blue with a four-pointed star emblem. A cool, elegant officer.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long silver hair with a blue star circlet
2. torso: a blue long coat with silver star embroidery
3. upper arm (pointing down): elegant blue sleeve
4. upper arm (mirror of 3)
5. hand: a silver glove, closed fist
6. hand (mirror of 5)
7. a small hourglass
```

### E-13 中ボス：隠密の幹部
→ `ArtSource/raw/enemy_parts/c6_black_officer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are black with a single open eye emblem. A mysterious officer.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a black hood and a mask with a large eye emblem
2. torso: a black long coat lined with hidden knives
3. upper arm (pointing down): black sleeve with straps
4. upper arm (mirror of 3)
5. hand: a black glove, closed fist
6. hand (mirror of 5)
7. a ring of lock picks and keys
```

### E-14 中ボス：正義の幹部
→ `ArtSource/raw/enemy_parts/c6_white_officer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are white with a scale of justice emblem. A stern officer.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white great helm with a scale crest, a white braided beard
2. torso: white plate armor with a large scale emblem
3. upper arm (pointing down): white plated arm
4. upper arm (mirror of 3)
5. hand: a white gauntlet, closed fist
6. hand (mirror of 5)
7. a small mirror pendant
```

### E-15 ボス戦：実力主義の団長
→ `ArtSource/raw/enemy_parts/c6_red_leader_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are red with a clenched fist emblem. The towering leader of the company, more decorated than anyone in it.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a crowned red horned helmet
2. torso: red and gold heavy armor with a huge fist emblem and a fur mantle
3. upper arm (pointing down): massive red-armored arm
4. upper arm (mirror of 3)
5. hand: a huge gauntlet, closed fist
6. hand (mirror of 5)
7. a champion's belt
```

### E-16 ボス戦：隠密の団長
→ `ArtSource/raw/enemy_parts/c6_black_leader_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are black with a single open eye emblem. The shadowy leader of the company.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a black hood with a glowing eye emblem and a smoke-like scarf
2. torso: a black cloak that seems to melt into smoke
3. upper arm (pointing down): shadowy sleeve
4. upper arm (mirror of 3)
5. hand: a black clawed glove, closed fist
6. hand (mirror of 5)
7. a vial of black smoke
```

### E-17 ボス戦：正義の団長
→ `ArtSource/raw/enemy_parts/c6_white_leader_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are white with a scale of justice emblem. The grim leader of the company, with a twisted sense of justice.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a white executioner-like hood with a scale crest, a white braided beard
2. torso: white and gold armor with chains wrapped around
3. upper arm (pointing down): white plated arm with chains
4. upper arm (mirror of 3)
5. hand: a white gauntlet, closed fist
6. hand (mirror of 5)
7. a judge's gavel
```

### E-18 ボス戦：少数精鋭の団長
→ `ArtSource/raw/enemy_parts/c6_blue_leader_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. Long pointed elf ears stick out from the hair or hood.
Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel). The mercenary company colors are blue with a four-pointed star emblem. The calm master of the company.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: long hair with a blue star crown
2. torso: a blue and silver master's coat with a big star emblem
3. upper arm (pointing down): elegant sleeve with silver stars
4. upper arm (mirror of 3)
5. hand: a silver glove, closed fist
6. hand (mirror of 5)
7. a blue star medal
```

### E-19 ボス：商会の会長
→ `ArtSource/raw/enemy_parts/c6_guild_master_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin.
Dressed as the richest merchant of the continent: a plump figure in luxurious clothes, rings on every finger, a gold chain of office.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a tall velvet hat with a gold coin badge
2. torso: a purple and gold velvet coat with a fur collar and a heavy gold chain
3. upper arm (pointing down): velvet sleeve with gold cuffs
4. upper arm (mirror of 3)
5. hand: a ringed glove, closed fist
6. hand (mirror of 5)
7. a jeweled necklace
```

## 5. 動物（2体・1体1枚）
### F-1 港の番犬（遠吠え）
→ `ArtSource/raw/enemy_parts/c6_harbor_dog_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a big scruffy harbor guard dog with a spiked collar.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. tail
```

### F-2 かもめ（黒羽の群れ）
→ `ArtSource/raw/enemy_parts/c6_seagull_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled creature: a big white and grey seagull with spread wings.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. left wing
4. right wing
5. left foot
6. right foot
7. tail feathers
```

## 6. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 港（1面）・下地（L1）
→ `ArtSource/raw/ground/ch6_harbor_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Wooden harbor boardwalk planks over dark sea water at the edges, ropes and salt stains, even so it tiles without visible seams.
```

### 港（1面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch6_harbor_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: wet planks, sea water gap, coiled rope area, fishing net.
Middle row: 4 tufts: a crate, a pile of nets, a fish basket, a barrel.
Bottom row: 6 details: a fish, a shell, a rusty hook, a coin, a feather, a crack.
```

### 市場（2・3・4面）・下地（L1）
→ `ArtSource/raw/ground/ch6_market_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Busy market ground of packed dirt and stone with straw, even so it tiles without visible seams.
```

### 市場（2・3・4面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch6_market_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: straw, stone pavement, spilled grain, wet fish stall floor.
Middle row: 4 tufts: a sack of grain, a fruit crate, a pile of cabbages, a stack of baskets.
Bottom row: 6 details: an apple core, a coin, a broken pot shard, a ribbon, a nail, a crack.
```

### 運河（5・6面）・下地（L1）
→ `ArtSource/raw/ground/ch6_canal_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Stone streets beside narrow canals with water strips, even so it tiles without visible seams.
```

### 運河（5・6面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch6_canal_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: canal water, mossy stone edge, clean cobbles, bridge stones.
Middle row: 4 tufts: a mooring post, a flower box, a small boat end, a pile of crates.
Bottom row: 6 details: a lily pad, a coin, a rope end, a lost glove, a cork, a crack.
```

### 裏通り（7・8・9面）・下地（L1）
→ `ArtSource/raw/ground/ch6_backstreet_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Dark narrow backstreet cobbles with puddles and dim lantern light, even so it tiles without visible seams.
```

### 裏通り（7・8・9面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch6_backstreet_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: puddle, dark grime, lantern light pool, drain grate.
Middle row: 4 tufts: trash pile, broken barrel, rats' nest, empty bottles.
Bottom row: 6 details: a playing card, a dagger mark, a coin, a cigarette-like stick, a bone, a crack.
```

### 屋敷（10・11・12面）・下地（L1）
→ `ArtSource/raw/ground/ch6_mansion_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Luxurious mansion floor of polished marble with gold inlay and red carpet, even so it tiles without visible seams.
```

### 屋敷（10・11・12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch6_mansion_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 patches: red carpet, gold inlay marble, garden gravel, fountain water.
Middle row: 4 tufts: a potted plant, a gold vase, a trimmed hedge, a pile of treasure coins.
Bottom row: 6 details: a gem, a gold coin, a pearl, a rose petal, a key, a crack.
```

## 7. 地上物（5枚）
### 港の地上物
→ `ArtSource/raw/objects/ch6_harbor_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a merchant harbor: 1. a moored sailing ship bow (big), 2. a crane with a hanging crate, 3. stacked crates, 4. a lighthouse lamp post, 5. a mooring post with rope, 6. barrels, 7. a fishing net rack.
```

### 市場の地上物
→ `ArtSource/raw/objects/ch6_market_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a merchant market: 1. a fruit stall with an awning, 2. a fish stall, 3. a warehouse door, 4. a pile of sacks, 5. a scale for weighing goods, 6. a tavern building (big), 7. a hand cart.
```

### 運河の地上物
→ `ArtSource/raw/objects/ch6_canal_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a canal city: 1. a small stone bridge (big), 2. a gondola-like boat, 3. a money changer's booth, 4. a street lamp, 5. a flower box, 6. a tall narrow house, 7. a mooring post.
```

### 裏通りの地上物
→ `ArtSource/raw/objects/ch6_backstreet_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for dark backstreets: 1. a gallows frame (big), 2. a shady stall, 3. a broken cart, 4. a pile of trash, 5. a dim lantern, 6. a locked iron door, 7. barrels.
```

### 屋敷の地上物
→ `ArtSource/raw/objects/ch6_mansion_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a merchant mansion: 1. a fountain with a gold statue (big), 2. a trimmed hedge, 3. a treasure chest, 4. a gold statue, 5. a grand chandelier base, 6. a huge desk with ledgers, 7. a vase of flowers.
```

## 8. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch6/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, rows of objects, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a wooden smuggling crate with a black seal (intact), 2. the same crate broken with gold coins spilling,
3. a giant iron vault door safe with a dial (intact), 4. the same vault cracked open.
Row 2 (company emblems for decoration): 5. a red fist banner, 6. a blue star banner, 7. a black eye banner, 8. a white scale banner.
Row 3 (small item icons, about 48x48 pixels each):
9. Mercenary Medal: a bronze medal with crossed swords, 10. Hourglass: a small gold hourglass, 11. Key Ring: a ring of old keys,
12. Mirror Pendant: a round silver mirror on a chain, 13. Jeweled Necklace: a gold necklace with gems, 14. Contract: a rolled parchment with a red wax seal,
15. Merchant's Purse: a fat purple purse, 16. Lucky Coin: a shining gold coin with a four-leaf clover.
```

## 9. 立ち絵（1枚。タップ詳細・図鑑で黒塗りで出す）
### 商会の会長
→ `ArtSource/raw/story/guild_master_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The richest merchant of the continent: a plump man in a purple and gold velvet coat with a fur collar, a heavy gold chain of office, rings on every finger, sitting behind a huge desk piled with gold coins and ledgers, four mercenary leaders' banners behind him. Smiling, greedy, calculating atmosphere.
```

## 10. 地図（大陸の地図）
1〜4章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
### 地図
→ `ArtSource/raw/ui/map_ch6.png`
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a rich merchant continent on a sunny sea, with many harbors and ships.
South: a busy harbor with sailing ships, piers and a lighthouse, a fish market and warehouses.
Center-west: a big tavern town of mercenaries.
Center: a canal city with stone bridges and money changers.
Center-east: dark backstreets with a gallows square and a black market.
North: a huge luxurious merchant guild mansion with gardens, fountains and gold roofs.
A faint winding path connects the harbor, the canal city, the backstreets and the mansion. Wealthy, lively atmosphere: sea blue, gold, warm stone, colorful awnings.
```

## 11. ステージの詳細の絵（12枚）
→ `ArtSource/raw/stages/ch6_<名前>.png`
4章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch6_harbor_pier`：Scene: a wooden harbor pier with moored sailing ships and seagulls.
2. `ch6_fish_market`：Scene: a crowded fish market with awnings and baskets.
3. `ch6_warehouses`（木箱を壊す）：Scene: rows of warehouses with stacked smuggling crates sealed in black.
4. `ch6_mercenary_tavern`（中ボス：実力主義・少数精鋭の幹部）：Scene: a big mercenary tavern with long tables, barrels and red and blue banners.
5. `ch6_canal_city`：Scene: a canal city with stone bridges and narrow houses.
6. `ch6_money_street`：Scene: a street of money changers and lenders with gold signs (no text).
7. `ch6_vault_basement`（大金庫を壊す）：Scene: an underground vault room with a giant iron safe door.
8. `ch6_judgment_square`（中ボス：隠密・正義の幹部）：Scene: a night square with a gallows, white and black banners.
9. `ch6_black_market`：Scene: a dim black market in a backstreet with shady stalls.
10. `ch6_guild_garden`（生き残る）：Scene: a luxurious mansion garden with fountains and hedges, alarm bells ringing.
11. `ch6_treasure_corridor`：Scene: a corridor decorated with gold and silver treasures.
12. `ch6_grand_hall`（ボス：会長と団長）：Scene: a grand gold-decorated hall with a huge desk and four company banners.

