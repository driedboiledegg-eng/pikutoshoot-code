# 3章（ドワーフの鉱山）の生成プロンプト（2026-10-30 コピー用に書き直し）

計画は `docs/CHAPTER3_PLAN.md`。**どのプロンプトも、コードの枠の中をそのまま貼れば使える全文**です。できた絵は、見出しの置き場所に置いてもらえれば、こちらで切り出して取り込みます。

- 済み（2026-10-30 取り込み済み）：地図・ステージの詳細の絵12枚・武器11・スキルのアイコン10・置物とアクセサリ・王の立ち絵・岩とかげ・土竜・ドワーフ17人（E-1〜E-17）・からくりの番兵（E-19）・地面5種（下地と飾り。元の絵は `ArtSource/raw/ch3/`、取り込み先は `Assets/assets/ground_{canyon,mine,cave,forgetown,smelter}`）
- 残り：地上物（5枚）
- 1枚にまとめた物：武器11（1枚）、スキルのアイコン10（1枚）、アクセサリ2＋壊す置物・技の見た目（1枚）
- 敵の部品は、取り込みの仕組みが「1枚に1人」なので、1人ずつ別の画像です

## 作る順番（おすすめ）
1. 武器（1枚）・スキルのアイコン（1枚）・敵の部品（20枚）… これで仮の地面で3章を遊べる
2. 地面（10枚）・地上物（5枚）・置物とアクセサリ（1枚）
3. 王の立ち絵（1枚）

---

## 1. 武器（11個・1枚）
### 武器
→ `ArtSource/raw/ch3/weapons/sheet_a.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, 11 weapons in two rows (6 on top, 5 below), each weapon drawn upright (blade, head or tip pointing up), wide gaps between weapons so they never touch, no text, no hands.
Sturdy dwarven weapons, heavy and well-crafted, iron, bronze and dark wood, with hammer and mountain motifs:
1. pickaxe: a dwarven mining pickaxe with a sharp iron head and a short sturdy wooden handle bound with leather
2. war hammer: a heavy square-headed iron war hammer with bronze bands and a thick handle
3. double-bladed axe: a large double-bladed battle axe with two crescent iron blades and a bronze core
4. heavy crossbow: a compact heavy crossbow of dark wood and iron with a thick string and a loaded short bolt
5. blasting tube: a short iron tube packed with blasting powder, a fuse sticking out of the top, red warning bands
6. iron great shield: a tall rectangular iron tower shield with rivets and a hammer emblem
7. rune shield: a round dwarven stone-and-iron shield carved with glowing blue runes
8. earth breaker: a giant war hammer whose stone head is cracked with glowing orange lines, like a piece of the mountain
9. unbreakable shield: a massive round shield of dark polished steel with a gold rim and a central glowing forge emblem, flawless and heavy
10. king's twin axe: an ornate royal double-bladed axe of gold and dark iron, gems on the core, crown engraving
11. royal war banner: a tall battle standard on an iron pole with a pointed tip, a dark red banner with a gold crown-and-hammer emblem
```

## 2. スキルのアイコン（10個・1枚）
### スキルのアイコン
→ `ArtSource/raw/ch3/skills/sheet_a.png`
```
Pixel art skill icon sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp outlines, dynamic emblem-like icons without frames, 10 icons in two rows of 5, each about 70x70 pixels, wide gaps between icons so they never touch, no text.
1. Reforge: a glowing red-hot sword blade on an anvil with a hammer striking it, bright sparks
2. Ground Rumble: cracked ground with shockwave rings spreading out and shards of a broken armor plate
3. Rockfall: big boulders falling from a cracked cave ceiling onto a glowing target mark
4. Iron Wall: a thick iron shield with arrows bouncing back off it, a reflecting glint
5. Stout Ale: a foaming wooden tankard of ale with a fierce red aura and a small cracked shield beside it
6. Miner's Lamp: a warm glowing miner's lantern with light rays and small star sparkles
7. Great Cave-in: three huge boulders crashing down in a row, leaving a wall of stacked rocks
8. Quenching: a red-hot axe plunged into water with a burst of steam and glowing orange edges
9. Mountain's Guard: a golden mountain-shaped shield with a crown, a strong reflecting aura
10. All-Out Charge: a raised royal double axe with many weapons (axes, hammers, crossbows) flying forward together in a wave
```

## 3. 敵の部品（ドワーフ17人＋からくり1・1人1枚）
上の段に組み上げた見本、下の段に部品7つ（頭・胴・上腕2・手2・腰の小物）。顔は黒い空洞、武器は描かない。

### E-1 鉱夫（つるはし）
→ `ArtSource/raw/enemy_parts/dwarf_miner_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a leather miner's cap with a small candle lantern on top, brown braided beard
2. torso: a dirty brown work shirt with suspenders and a tool belt
3. upper arm (pointing down): rolled sleeve with a strong forearm
4. upper arm (mirror of 3)
5. hand: a thick leather glove, closed fist
6. hand (mirror of 5)
7. a small pouch of ore, to hang at the waist
```

### E-2 鍛冶屋（戦鎚）
→ `ArtSource/raw/enemy_parts/dwarf_smith_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: bald with a sweatband, black braided beard tied with iron rings
2. torso: a heavy leather apron over a bare stocky chest
3. upper arm (pointing down): bare muscular arm with soot
4. upper arm (mirror of 3)
5. hand: a heavy smith glove, closed fist
6. hand (mirror of 5)
7. a pair of tongs, to hang at the waist
```

### E-3 坑道の衛兵（鉄の大盾＋手斧）
→ `ArtSource/raw/enemy_parts/dwarf_tunnel_guard_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a round iron helmet with cheek guards, red braided beard
2. torso: chain mail with an iron breastplate and a hammer emblem
3. upper arm (pointing down): iron shoulder plate and armored sleeve
4. upper arm (mirror of 3)
5. hand: an iron gauntlet, closed fist
6. hand (mirror of 5)
7. a horn on a strap, to hang at the waist
```

### E-4 石弓兵（石弓）
→ `ArtSource/raw/enemy_parts/dwarf_crossbowman_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a leather cap with goggles pushed up, grey braided beard
2. torso: a padded jerkin with a bolt bandolier
3. upper arm (pointing down): padded sleeve
4. upper arm (mirror of 3)
5. hand: a fingerless glove, closed fist
6. hand (mirror of 5)
7. a quiver of short heavy bolts, to hang at the waist
```

### E-5 発破師（発破筒）
→ `ArtSource/raw/enemy_parts/dwarf_blaster_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a scorched leather hood with smoked goggles, singed beard
2. torso: a vest with rows of small explosive tubes (unlit)
3. upper arm (pointing down): scorched sleeve
4. upper arm (mirror of 3)
5. hand: a thick fireproof glove, closed fist
6. hand (mirror of 5)
7. a coil of fuse, to hang at the waist
```

### E-6 ルーン刻み（ルーンの盾＋宿木の杖）
→ `ArtSource/raw/enemy_parts/dwarf_runecarver_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a deep blue hood with glowing rune embroidery, white braided beard
2. torso: blue robes with a belt of rune stones
3. upper arm (pointing down): wide blue sleeve
4. upper arm (mirror of 3)
5. hand: a hand with glowing blue rune tattoos, closed fist
6. hand (mirror of 5)
7. a chisel and small hammer, to hang at the waist
```

### E-7 酒場の用心棒（両刃の大斧）
→ `ArtSource/raw/enemy_parts/dwarf_bouncer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: wild hair with a headband, huge braided ginger beard
2. torso: a sleeveless leather vest showing a huge chest
3. upper arm (pointing down): massive bare arm with bracers
4. upper arm (mirror of 3)
5. hand: a spiked leather glove, closed fist
6. hand (mirror of 5)
7. a beer mug on a chain, to hang at the waist
```

### E-8 近衛の重装兵（鉄の大盾＋戦鎚・とても硬い）
→ `ArtSource/raw/enemy_parts/dwarf_royal_guard_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a full gold-trimmed great helm with a crest, the black hole visible through the visor, beard braided with gold
2. torso: thick plate armor with gold trim and the royal crown-and-hammer emblem
3. upper arm (pointing down): huge pauldron and plate arm
4. upper arm (mirror of 3)
5. hand: a heavy plate gauntlet, closed fist
6. hand (mirror of 5)
7. a royal tabard flap, to hang at the waist
```

### E-9 炉の番人（鍛え直し）
→ `ArtSource/raw/enemy_parts/dwarf_furnace_keeper_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a soot-covered cap, beard with glowing ember sparks in it
2. torso: a heat-proof coat with a glowing orange coal pendant
3. upper arm (pointing down): thick sleeve
4. upper arm (mirror of 3)
5. hand: a glove with a faint orange glow, closed fist
6. hand (mirror of 5)
7. a small bag of coal, to hang at the waist
```

### E-10 酒樽運び（不屈の酒）
→ `ArtSource/raw/enemy_parts/dwarf_ale_carrier_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a cloth cap, bushy beard with foam
2. torso: an apron with a small keg strapped to the back
3. upper arm (pointing down): rolled sleeve
4. upper arm (mirror of 3)
5. hand: a bare hand, closed fist
6. hand (mirror of 5)
7. a tankard, to hang at the waist
```

### E-11 鉱山の呪い師（地鳴り）
→ `ArtSource/raw/enemy_parts/dwarf_hexer_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a hood of rough sackcloth with stone beads, long grey beard with stone charms
2. torso: a robe hung with bone and stone talismans
3. upper arm (pointing down): thin sleeve with beads
4. upper arm (mirror of 3)
5. hand: a bony hand with stone rings, closed fist
6. hand (mirror of 5)
7. a pouch of rune pebbles, to hang at the waist
```

### E-12 発破頭（落盤）
→ `ArtSource/raw/enemy_parts/dwarf_blast_chief_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a helmet with a big lamp and a red stripe, burly black beard
2. torso: a reinforced vest with a whistle and a red sash
3. upper arm (pointing down): armored sleeve
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a detonator box with a plunger, to hang at the waist
```

### E-13 古参の盾持ち（鉄壁）
→ `ArtSource/raw/enemy_parts/dwarf_veteran_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a dented old helmet, white braided beard, scars on the shell
2. torso: old battered armor with many repairs
3. upper arm (pointing down): scarred shoulder plate
4. upper arm (mirror of 3)
5. hand: a worn gauntlet, closed fist
6. hand (mirror of 5)
7. a medal on a ribbon, to hang at the waist
```

### E-14 坑道の案内人（坑夫の灯）
→ `ArtSource/raw/enemy_parts/dwarf_guide_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a cap with a large glowing lantern lens, short tidy beard
2. torso: a jacket with a map case and rope
3. upper arm (pointing down): sleeve with a compass strap
4. upper arm (mirror of 3)
5. hand: a glove, closed fist
6. hand (mirror of 5)
7. a lantern glowing warm yellow, to hang at the waist
```

### E-15 中ボス：鉱山の親方
→ `ArtSource/raw/enemy_parts/dwarf_mine_boss_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
A big, battle-hardened mine foreman, larger and more decorated than ordinary dwarves.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a huge iron mining helmet with two lamps, a wide braided brown beard
2. torso: a reinforced leather coat with iron plates and a foreman's badge
3. upper arm (pointing down): massive arm with an iron shoulder guard
4. upper arm (mirror of 3)
5. hand: a huge iron-knuckled glove, closed fist
6. hand (mirror of 5)
7. a ring of big keys, to hang at the waist
```

### E-16 中ボス：鍛冶の名工
→ `ArtSource/raw/enemy_parts/dwarf_master_smith_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
A legendary master blacksmith, proud, larger and more decorated than ordinary dwarves.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a fine leather cap with polished brass goggles, long silver beard braided with gold rings
2. torso: an embroidered master's apron over chain mail, a medal of the forge guild
3. upper arm (pointing down): arm with a glowing brass bracer
4. upper arm (mirror of 3)
5. hand: a fine smith glove with gold trim, closed fist
6. hand (mirror of 5)
7. a small golden hammer charm, to hang at the waist
```

### E-17 ボス：ドワーフの王
→ `ArtSource/raw/enemy_parts/dwarf_king_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text, no weapon in the hands.
The character is a short, stocky, broad-shouldered dwarf, but an empty hollow shell: where the face should be there is only a pitch-black empty hole, no eyes, no face, no skin. A thick braided beard hangs below the black hole (the beard is part of the shell).
The mighty king of the mountain, much larger than other dwarves, regal and fearsome.
Top row (centered): the fully assembled character, floating, arms slightly out to the sides, empty hands closed as if gripping something.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a heavy golden crown on an iron helmet, a magnificent long braided beard with gold clasps and gems
2. torso: ornate gold and dark iron plate armor with a fur mantle and the royal crown-and-hammer emblem
3. upper arm (pointing down): huge golden pauldron and armored arm
4. upper arm (mirror of 3)
5. hand: a massive gold-trimmed gauntlet, closed fist
6. hand (mirror of 5)
7. a royal seal ring on a chain, to hang at the waist
```

### E-19 からくりの番兵（10面・機械）
→ `ArtSource/raw/enemy_parts/clockwork_sentinel_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, front view slightly from above, no text.
A squat brass clockwork guardian robot built by dwarves, riveted plates, a round glass window in the chest showing a glowing orange power core, small pipes venting steam, no face (a dark slit visor).
Top row (centered): the fully assembled machine, floating, arms slightly out to the sides.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head: a brass dome with a dark slit visor
2. torso: riveted brass body with the glowing core window
3. upper arm (pointing down): brass piston arm
4. upper arm (mirror of 3)
5. hand: three-fingered brass claw
6. hand (mirror of 5)
7. a small gear on a chain, to hang at the waist
```

## 4. 動物（2匹・1匹1枚）
### F-1 岩とかげ（樹皮の構え）
→ `ArtSource/raw/enemy_parts/rock_lizard_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled animal: a big stocky lizard with a back covered in rough stone-like scales, grey and rust colors.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. body
3. front leg (lizard's left)
4. front leg (right)
5. hind leg (left)
6. hind leg (right)
7. thick tail
```

### F-2 土竜（落盤）
→ `ArtSource/raw/enemy_parts/mole_sheet.png`
```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, thick dark 1-pixel outlines, realistic wild animal (not cute, no big shiny eyes), slightly fierce, muted natural colors.
Viewed from high above at a steep angle: the animal walks straight toward the viewer, its face looking up at the viewer, the back and body seen from above as a rounded shape, legs sticking out at the sides of the body.
Top row (centered): the fully assembled animal: a large burrowing mole with huge digging claws, dark grey velvety fur, a pink pointed snout.
Bottom row, left to right, each part separated by wide gaps, parts must not touch:
1. head
2. round body
3. big front digging claw (mole's left)
4. big front digging claw (right)
5. small hind leg (left)
6. small hind leg (right)
7. short tail
```

## 5. 地面（5種類 × 下地1枚＋飾り1枚）
下地（L1）は不透明のシームレス（マゼンタは使わない）。飾り（L2〜L4）はマゼンタ背景のシート。

### 渓谷（1・2面）・下地（L1）
→ `ArtSource/raw/ground/ch3_canyon_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Dry red-brown canyon ground: packed reddish dirt and small gravel, a few flat layered rock patches, warm dusty colors, even and natural so it tiles without visible seams.
```

### 渓谷（1・2面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch3_canyon_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad irregular patches: darker red gravel, flat layered sandstone, dry cracked mud, pale dust.
Middle row: 4 tufts: dry desert grass tuft, a small thorny shrub, a cluster of red pebbles, a small succulent plant.
Bottom row: 6 small details: a few pebbles, an old bone, a rusty nail, a small animal skull, a broken pickaxe head, a crack in the rock.
```

### 鉱山（3・4・11面）・下地（L1）
→ `ArtSource/raw/ground/ch3_mine_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Dark grey mine tunnel floor: packed dark earth and crushed stone, scattered small coal bits, cool dim colors, even and natural so it tiles without visible seams.
```

### 鉱山（3・4・11面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch3_mine_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: a short straight section of mine-cart rails on wooden sleepers, a pile of loose gravel, a dark coal dust stain, wooden planks laid on the floor.
Middle row: 4 pieces: a small pile of ore with glints of metal, a coiled rope, a dropped shovel, a small heap of rubble.
Bottom row: 6 small details: coal lumps, a lantern on the floor, iron spikes, a glinting gold nugget, a wooden wedge, a dwarf boot print.
```

### 洞窟（5・6面）・下地（L1）
→ `ArtSource/raw/ground/ch3_cave_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Damp cave floor of smooth dark blue-grey rock with faint wet shine and tiny glittering mineral specks, even and natural so it tiles without visible seams.
```

### 洞窟（5・6面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch3_cave_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: a shallow clear underground puddle, smooth wet rock, a patch of pale cave moss, a field of tiny blue crystals.
Middle row: 4 pieces: a small cluster of glowing blue crystals, a stalagmite stump, glowing cave mushrooms, a carved rune stone slab.
Bottom row: 6 small details: a single small crystal, a water drip ripple, a pebble, a glowing spore, a crystal shard, a crack with blue light.
```

### 鍛冶の街（7・8・10面）・下地（L1）
→ `ArtSource/raw/ground/ch3_forge_town_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
A dwarven town street of large square grey stone paving slabs, slightly worn, with soot stains, even and natural so it tiles without visible seams.
```

### 鍛冶の街（7・8・10面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch3_forge_town_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: soot-blackened stones, a round iron drain cover with a hammer emblem, a mosaic of an anvil, scattered metal shavings.
Middle row: 4 pieces: a small pile of iron ingots, a dropped hammer, a bucket of water, a short stack of firewood.
Bottom row: 6 small details: glowing ember sparks, a horseshoe, a coin, an iron nail, a gear, a chip of coal.
```

### 溶鉱炉（9・12面）・下地（L1）
→ `ArtSource/raw/ground/ch3_smelter_l1.png`
```
Seamless tileable top-down ground texture in pixel art, viewed straight from above, 1254x1254 pixels where each pixel dot is about 10 pixels, opaque, no magenta, no objects, no shadows from above.
Black volcanic stone floor with thin cracks glowing dull orange from heat beneath, dark and hot, even and natural so it tiles without visible seams.
```

### 溶鉱炉（9・12面）・飾り（L2〜L4）
→ `ArtSource/raw/ground/ch3_smelter_sheet.png`
```
Top-down pixel art ground decal sheet on a flat magenta (#FF00FF) background, viewed straight from above, 16-bit, crisp, wide gaps between pieces so they never touch, no text.
Top row: 4 broad patches: a short channel of glowing molten iron, a cooled black slag puddle, hot glowing cracks, an iron grate floor.
Middle row: 4 pieces: a cooling ingot glowing red, a small slag heap, an iron crucible tipped over, a chain on the floor.
Bottom row: 6 small details: floating embers, a glowing drop of metal, a soot mark, a cracked brick, a tiny flame, a metal scrap.
```

## 6. 地上物（5枚）
### 渓谷の地上物
→ `ArtSource/raw/objects/ch3_canyon_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a red rock canyon: 1. a tall layered red rock pillar, 2. a large boulder, 3. a small rock, 4. a dead twisted tree, 5. a dwarven stone waymarker with a hammer carving, 6. a short rope bridge post with ropes, 7. a dry thorny bush.
```

### 鉱山の地上物
→ `ArtSource/raw/objects/ch3_mine_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a dwarven mine: 1. a wooden mine-cart full of ore on rails, 2. a timber support frame, 3. a hanging lantern on a post, 4. a stack of wooden crates, 5. a pile of ore rocks, 6. a wooden watch tower (big), 7. a wheelbarrow with a pickaxe.
```

### 洞窟の地上物
→ `ArtSource/raw/objects/ch3_cave_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a crystal cave: 1. a large cluster of glowing blue crystals, 2. a tall stalagmite, 3. a carved dwarven rune pillar, 4. a group of glowing mushrooms, 5. a rock with crystal veins, 6. a small underground pond, 7. a broken stone archway (big).
```

### 鍛冶の街の地上物
→ `ArtSource/raw/objects/ch3_forge_town_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a dwarven forge town: 1. a stone chimney with smoke, 2. an anvil on a stump, 3. a weapon rack with axes and hammers, 4. barrels of ale, 5. a stone lamp post, 6. a hanging banner with a hammer and crown emblem, 7. a small stone workshop house (big).
```

### 溶鉱炉の地上物
→ `ArtSource/raw/objects/ch3_smelter_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, wide gaps between objects so they never touch, no text.
Objects for a smelting hall: 1. a large glowing crucible on legs, 2. a stack of iron ingots, 3. a giant bellows, 4. a pile of black slag, 5. an iron chain hanging from a frame, 6. a carved stone dwarf statue (big), 7. a brazier with fire.
```

## 7. 壊す置物・技の見た目・アクセサリ（1枚にまとめた）
### 置物とアクセサリ
→ `ArtSource/raw/ch3/special_objects.png`
```
Pixel art game objects sprite sheet on a flat magenta (#FF00FF) background, 16-bit, crisp 1-pixel dark outlines, front view slightly from above, three rows, wide gaps between objects so they never touch, no text.
Row 1 (things to destroy, each drawn intact and then cracked next to it):
1. a wooden gunpowder barrel with red bands (intact), 2. the same barrel cracked and leaking black powder,
3. a big iron sluice-gate gear wheel on a stone frame (intact), 4. the same gear cracked and bent,
5. a brass clockwork power core: a glass sphere with a glowing orange core in a brass cage (intact), 6. the same core cracked with sparks.
Row 2 (skill and weapon effects):
7. a large fallen boulder, 8. a pile of 3 stacked boulders forming a short wall,
9. a long glowing crack in the ground (earth fissure) seen from above, 10. a dwarven blasting tube lying on the ground with a burning fuse,
11. a dark red royal battle banner planted in the ground.
Row 3 (small item icons, about 48x48 pixels each):
12. Ore Ring: a thick iron ring set with a rough glittering ore stone,
13. Heavy Bracelet: a massive iron bracelet with bronze bands and a small hanging weight.
```

## 8. ドワーフの王の立ち絵（1枚）
### 王の立ち絵（タップ詳細・図鑑で黒塗りで出す）
→ `ArtSource/raw/story/dwarf_king_portrait.png`
```
Pixel art character portrait, upper body, three-quarter view, on a flat magenta (#FF00FF) background, 16-bit era, detailed, crisp outlines, no text.
The mighty dwarf king of the mountain: a heavy golden crown on an iron helmet, a magnificent long braided beard with gold clasps and gems, ornate gold and dark iron plate armor with a fur mantle, resting both hands on a huge double-bladed axe planted in front of him, a royal battle banner behind his shoulder. Stern, proud, unshakable expression.
```

---

## 済み（記録）
### A. 地図（大陸の地図）　→ `ArtSource/raw/ui/map_ch3.png`
1章・2章の地図と同じ形の正方形。地図の上の印・道の点はコードで付ける。
```
Top-down fantasy continent map in detailed 16-bit pixel art, square image, framed by an old torn parchment border with ornate dark corners, no text, no letters, no labels.
The land is a rugged mountainous continent of the dwarves, surrounded by a dark grey sea.
South-west: deep red rock canyons with winding gorges and a rope bridge, a narrow river at the bottom.
Center: big grey mountains riddled with mine entrances, mine-cart rails and wooden scaffolding, piles of ore, glowing crystal caves.
East: a fortified dwarven forge town built into the mountainside, stone walls, many chimneys with smoke, a huge central furnace glowing orange.
North: the largest mountain with a giant carved stone gate leading deep underground to the dwarf king's throne, faint orange glow of molten metal inside.
A faint winding path connects the canyon, the mines, the forge town and the great mountain. Heavy, warm, industrious atmosphere: rust reds, stone greys, ember oranges.
```

---

### B. ステージの詳細の絵（12枚）　→ `ArtSource/raw/stages/ch3_<名前>.png`
2章と同じ、横長の小さな風景（ゲームでは約100x80ドット）。共通の書き出し：
```
Small landscape vignette in detailed 16-bit pixel art, wider than tall (5:4), on a flat magenta (#FF00FF) background, the scene has soft irregular edges like a cut-out, no text, no characters.
```
上の書き出しの後に、それぞれ次の1行を付ける：
1. `ch3_red_canyon`：Scene: the entrance of a deep red rock canyon, steep layered cliffs, a long rope bridge across the gorge, dust in warm sunlight.
2. `ch3_canyon_floor`：Scene: the bottom of a narrow canyon beside a small rushing river, fallen boulders, a dwarven stone path along the cliff.
3. `ch3_mine_entrance`（火薬の樽を壊す）：Scene: a mine entrance in a grey mountainside, wooden scaffolding and a watch tower, mine-cart rails leading into the dark, stacked gunpowder barrels marked with red bands.
4. `ch3_first_shaft`（中ボス：鉱山の親方）：Scene: a long mine tunnel lit by a row of warm hanging lanterns, timber supports, a cart full of ore, cracks in the ceiling with loose rocks.
5. `ch3_crystal_cave`：Scene: an underground cave full of large glowing blue and violet crystals, rune stones carved by dwarves, soft magical light.
6. `ch3_underground_river`（水門の歯車を壊す）：Scene: an underground river in a cavern, a huge wooden water wheel and an iron sluice gate with big gears, mist and dripping water.
7. `ch3_forge_gate`：Scene: a massive stone city gate built into the mountain, iron doors with hammer emblems, many chimneys with smoke rising behind.
8. `ch3_furnace_plaza`（中ボス：鍛冶の名工）：Scene: a wide stone plaza with a giant glowing furnace and a huge anvil in the center, sparks flying, tools hanging on racks.
9. `ch3_smelter`：Scene: a smelting workshop with channels of glowing molten iron flowing across a dark stone floor, big crucibles, heat haze.
10. `ch3_artisan_street`（動力炉を壊す）：Scene: a narrow street of dwarven workshops with shop signs shaped like tools (no text), carts of goods, and a strange brass clockwork machine with a glowing core in the middle.
11. `ch3_royal_shaft`：Scene: a deep royal mine tunnel decorated with gold trim and carved stone pillars, gold veins in the walls, banners with a crown and hammer emblem.
12. `ch3_mountain_throne`（ボス：ドワーフの王）：Scene: a colossal underground hall carved from the mountain, a stone throne on a high dais, rivers of molten metal glowing on both sides, giant carved dwarf statues.

---

